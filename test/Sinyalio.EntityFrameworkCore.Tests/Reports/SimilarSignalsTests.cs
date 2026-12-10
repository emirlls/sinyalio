using System;
using System.Linq;
using System.Threading.Tasks;
using Shouldly;
using Sinyalio.Security;
using Sinyalio.Services.Reports;
using Volo.Abp.Domain.Entities;
using Xunit;

namespace Sinyalio.Signals;

public class SimilarSignalsTests : SignalIntegrationTestBase
{
    public SimilarSignalsTests(PostgisFixture database) : base(database)
    {
    }

    private IMyReportAppService MyReports => GetRequiredService<IMyReportAppService>();

    private static TestUser Person(Guid id) => new(id, "kisi" + id.ToString("N")[..6], "Kişi", "Bir");

    private async Task<Guid> DraftAsync(Arranged data, Guid owner) =>
        (await WithUnitOfWorkAsync(() => ReportManager.CreateDraftAsync(owner, new Managers.Reports.ReportDraftInput(
            "Sokak lambası yanmıyor", "Akşamları karanlık.", data.Lighting.Id, null, DateTime.UtcNow.AddHours(-2),
            Enums.ReportVisibility.Public, data.City.Latitude, data.City.Longitude)))).Id;

    [Fact]
    public async Task A_draft_is_shown_signals_that_look_like_it()
    {
        var data = await ArrangeAsync();
        var published = await SubmittedAsync(data, northMeters: 0);
        await ApproveAsync(published);
        var owner = Guid.NewGuid();
        var draft = await DraftAsync(data, owner);

        var similar = await AsUserAsync(Person(owner), () => MyReports.GetSimilarSignalsAsync(draft));

        var signal = similar.Items.Single();
        signal.Id.ShouldBe((await SignalOfAsync(published)).Id);
        (signal.DistanceMeters % 50).ShouldBe(0);
        signal.DistanceMeters.ShouldBeGreaterThanOrEqualTo(50);
    }

    [Fact]
    public async Task Similar_signals_of_another_person_s_report_are_not_found()
    {
        var data = await ArrangeAsync();
        var draft = await DraftAsync(data, Guid.NewGuid());

        await Should.ThrowAsync<EntityNotFoundException>(() =>
            AsUserAsync(Person(Guid.NewGuid()), () => MyReports.GetSimilarSignalsAsync(draft)));
    }

    [Fact]
    public async Task Unpublished_signals_are_not_offered_to_the_reporter()
    {
        var data = await ArrangeAsync();
        var published = await SubmittedAsync(data, northMeters: 40);
        await ApproveAsync(published);
        await WithUnitOfWorkAsync(async () => await Moderation.UnpublishAsync(await Reports.GetAsync(published.Id), Moderator,
            Enums.ModerationReason.Spam, null));
        var owner = Guid.NewGuid();
        var draft = await DraftAsync(data, owner);

        var similar = await AsUserAsync(Person(owner), () => MyReports.GetSimilarSignalsAsync(draft));

        similar.Items.ShouldBeEmpty();
    }
}
