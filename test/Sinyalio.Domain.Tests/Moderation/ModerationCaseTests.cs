using System;
using Shouldly;
using Sinyalio.Constants;
using Sinyalio.Entities.Moderation;
using Sinyalio.Enums;
using Volo.Abp;
using Xunit;

namespace Sinyalio.Moderation;

public class ModerationCaseTests
{
    private static readonly DateTime Now = new(2026, 12, 10, 12, 0, 0, DateTimeKind.Utc);
    private static readonly Guid Moderator = Guid.NewGuid();

    private static ModerationCase OpenCase() => new(Guid.NewGuid(), Guid.NewGuid());

    [Fact]
    public void A_case_opens_waiting_for_a_decision()
    {
        var moderationCase = OpenCase();

        moderationCase.Status.ShouldBe(ModerationCaseStatus.Open);
        moderationCase.Decision.ShouldBeNull();
    }

    [Fact]
    public void Resolving_records_who_decided_what_and_why()
    {
        var moderationCase = OpenCase();

        moderationCase.Resolve(ModerationDecision.Rejected, ModerationReason.Spam, "  reklam  ", Moderator, Now);

        moderationCase.Status.ShouldBe(ModerationCaseStatus.Resolved);
        moderationCase.Decision.ShouldBe(ModerationDecision.Rejected);
        moderationCase.Reason.ShouldBe(ModerationReason.Spam);
        moderationCase.Note.ShouldBe("reklam");
        moderationCase.ResolvedBy.ShouldBe(Moderator);
        moderationCase.ResolvedAt.ShouldBe(Now);
    }

    [Fact]
    public void A_case_is_decided_only_once()
    {
        var moderationCase = OpenCase();
        moderationCase.Resolve(ModerationDecision.Approved, null, null, Moderator, Now);

        Should.Throw<BusinessException>(() => moderationCase.Resolve(ModerationDecision.Rejected, ModerationReason.Spam, null, Moderator, Now))
            .Code.ShouldBe(ExceptionCodes.Moderation.NotPending);
    }

    [Fact]
    public void A_cancelled_case_cannot_be_decided()
    {
        var moderationCase = OpenCase();
        moderationCase.Cancel(Now);

        moderationCase.Status.ShouldBe(ModerationCaseStatus.Cancelled);
        Should.Throw<BusinessException>(() => moderationCase.Resolve(ModerationDecision.Approved, null, null, Moderator, Now))
            .Code.ShouldBe(ExceptionCodes.Moderation.NotPending);
    }
}
