using System;
using System.Threading.Tasks;
using Shouldly;
using Sinyalio.Constants;
using Sinyalio.Entities.Moderation;
using Sinyalio.Enums;
using Sinyalio.Managers.Moderation;
using Sinyalio.Repositories.Moderation;
using Sinyalio.Signals;
using Volo.Abp;
using Volo.Abp.Domain.Repositories;
using Xunit;

namespace Sinyalio.Moderation;

/// <summary>Citizens flag published reports; several people's flags hide one until a moderator decides.</summary>
public class ReportFlagTests : SignalIntegrationTestBase
{
    protected override bool ScreeningHoldsEveryReport => false;

    public ReportFlagTests(PostgisFixture database) : base(database)
    {
    }

    private ReportFlagManager Flags => GetRequiredService<ReportFlagManager>();

    private Task FlagAsync(Guid reportId, Guid userId) =>
        WithUnitOfWorkAsync(() => Flags.FlagAsync(reportId, userId, FlagReason.Abusive, null));

    private Task<ModerationCase?> OpenCaseAsync(Guid reportId) =>
        WithUnitOfWorkAsync(() => GetRequiredService<IModerationCaseRepository>().FindOpenByReportAsync(reportId));

    [Fact]
    public async Task One_flag_opens_a_low_priority_case_and_keeps_the_report_public()
    {
        var data = await ArrangeAsync();
        var report = await SubmittedAsync(data);

        await FlagAsync(report.Id, Guid.NewGuid());

        var flagged = (await OpenCaseAsync(report.Id)).ShouldNotBeNull();
        (flagged.Reasons, flagged.FlagCount, flagged.Priority).ShouldBe((ScreeningFlag.Flagged, 1, ModerationCasePriority.Low));
        (await WithUnitOfWorkAsync(() => Signals.FindActiveLinkAsync(report.Id))).ShouldNotBeNull();
    }

    [Fact]
    public async Task Three_people_flagging_hide_the_report()
    {
        var data = await ArrangeAsync();
        var report = await SubmittedAsync(data);

        for (var i = 0; i < 3; i++)
        {
            await FlagAsync(report.Id, Guid.NewGuid());
        }

        (await WithUnitOfWorkAsync(() => Signals.FindActiveLinkAsync(report.Id))).ShouldBeNull();
        var flagged = (await OpenCaseAsync(report.Id)).ShouldNotBeNull();
        (flagged.FlagCount, flagged.Priority).ShouldBe((3, ModerationCasePriority.Normal));
    }

    [Fact]
    public async Task Flagging_twice_counts_once()
    {
        var data = await ArrangeAsync();
        var report = await SubmittedAsync(data);
        var citizen = Guid.NewGuid();
        await FlagAsync(report.Id, citizen);

        var error = await Should.ThrowAsync<BusinessException>(() => FlagAsync(report.Id, citizen));

        error.Code.ShouldBe(ExceptionCodes.Moderation.AlreadyFlagged);
        (await OpenCaseAsync(report.Id)).ShouldNotBeNull().FlagCount.ShouldBe(1);
    }

    [Fact]
    public async Task A_person_cannot_flag_their_own_report()
    {
        var data = await ArrangeAsync();
        var owner = Guid.NewGuid();
        var report = await SubmittedAsync(data, owner);

        (await Should.ThrowAsync<BusinessException>(() => FlagAsync(report.Id, owner))).Code.ShouldBe(ExceptionCodes.Moderation.OwnReport);
    }

    [Fact]
    public async Task A_report_waiting_for_a_moderator_cannot_be_flagged()
    {
        var data = await ArrangeAsync();
        var report = await SubmittedAsync(data, description: "Arayın: 0532 123 45 67");

        (await Should.ThrowAsync<BusinessException>(() => FlagAsync(report.Id, Guid.NewGuid()))).Code.ShouldBe(ExceptionCodes.Moderation.NotPublished);
    }

    [Fact]
    public async Task A_decision_clears_the_flags()
    {
        var data = await ArrangeAsync();
        var report = await SubmittedAsync(data);
        for (var i = 0; i < 3; i++)
        {
            await FlagAsync(report.Id, Guid.NewGuid());
        }

        await WithUnitOfWorkAsync(async () => await Moderation.ReviseAsync(await Reports.GetAsync(report.Id), Moderator, new ModerationRevision(true)));

        (await WithUnitOfWorkAsync(() => GetRequiredService<IRepository<ReportFlag, Guid>>().CountAsync(f => f.ReportId == report.Id))).ShouldBe(0);
        (await WithUnitOfWorkAsync(() => Signals.FindActiveLinkAsync(report.Id))).ShouldNotBeNull();
        await FlagAsync(report.Id, Guid.NewGuid());
        (await OpenCaseAsync(report.Id)).ShouldNotBeNull().FlagCount.ShouldBe(1);
    }
}
