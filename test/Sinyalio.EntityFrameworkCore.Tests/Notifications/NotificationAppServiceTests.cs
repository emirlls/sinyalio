using System;
using System.Linq;
using System.Threading.Tasks;
using Shouldly;
using Sinyalio.Constants;
using Sinyalio.Dtos.Notifications;
using Sinyalio.Entities.Notifications;
using Sinyalio.Enums;
using Sinyalio.Security;
using Sinyalio.Services.Notifications;
using Volo.Abp;
using Volo.Abp.Domain.Repositories;
using Xunit;

namespace Sinyalio.Notifications;

public class NotificationAppServiceTests : SinyalioIntegrationTestBase
{
    public NotificationAppServiceTests(PostgisFixture database) : base(database)
    {
    }

    private INotificationAppService Service => GetRequiredService<INotificationAppService>();

    private static TestUser NewUser() => new(Guid.NewGuid(), "reader", "Okur", "Kişi");

    private Task<Notification> NotifyAsync(Guid userId) => WithUnitOfWorkAsync(() =>
        GetRequiredService<IRepository<Notification, Guid>>().InsertAsync(new Notification(Guid.NewGuid(), userId,
            NotificationType.ReportApproved, Guid.NewGuid(), "Cadde lambaları yanmıyor", Guid.NewGuid(), null, false), autoSave: true));

    [Fact]
    public async Task Notifications_are_only_ever_the_current_users()
    {
        var me = NewUser();
        var mine = await NotifyAsync(me.Id);
        var theirs = await NotifyAsync(Guid.NewGuid());

        var list = await AsUserAsync(me, () => Service.GetListAsync());
        var error = await Should.ThrowAsync<BusinessException>(() => AsUserAsync(me, () => Service.MarkReadAsync(theirs.Id)));

        list.Items.Select(n => n.Id).ShouldBe([mine.Id]);
        error.Code.ShouldBe(ExceptionCodes.Notification.NotFound);
    }

    [Fact]
    public async Task Marking_all_read_clears_the_unread_count()
    {
        var me = NewUser();
        await NotifyAsync(me.Id);
        var second = await NotifyAsync(me.Id);
        await AsUserAsync(me, () => Service.MarkReadAsync(second.Id));
        (await AsUserAsync(me, () => Service.GetUnreadCountAsync())).ShouldBe(1);

        await AsUserAsync(me, () => Service.MarkAllReadAsync());

        (await AsUserAsync(me, () => Service.GetUnreadCountAsync())).ShouldBe(0);
        (await AsUserAsync(me, () => Service.GetListAsync())).Items.ShouldAllBe(n => n.IsRead);
    }

    [Fact]
    public async Task The_mail_preference_is_saved()
    {
        var me = NewUser();
        (await AsUserAsync(me, () => Service.GetPreferenceAsync())).EmailEnabled.ShouldBeTrue();

        await AsUserAsync(me, () => Service.UpdatePreferenceAsync(new NotificationPreferenceDto { EmailEnabled = false }));

        (await AsUserAsync(me, () => Service.GetPreferenceAsync())).EmailEnabled.ShouldBeFalse();
    }
}
