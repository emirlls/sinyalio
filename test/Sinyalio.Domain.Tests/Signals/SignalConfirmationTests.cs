using System;
using Shouldly;
using Sinyalio.Constants;
using Sinyalio.Entities.Signals;
using Sinyalio.Enums;
using Xunit;

namespace Sinyalio.Signals;

public class SignalConfirmationTests
{
    private static readonly DateTime Now = new(2026, 12, 10, 12, 0, 0, DateTimeKind.Utc);

    private static SignalConfirmation New(string? comment) =>
        new(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), ConfirmationType.Experiencing, comment, Now);

    [Fact]
    public void An_empty_comment_is_stored_as_none()
    {
        New("   ").Comment.ShouldBeNull();
    }

    [Fact]
    public void A_too_long_comment_is_refused()
    {
        Should.Throw<ArgumentException>(() => New(new string('a', SignalConstants.ConfirmationCommentMaxLength + 1)));
    }

    [Fact]
    public void A_change_replaces_the_answer()
    {
        var confirmation = New("lamba yanmıyor");

        confirmation.Change(ConfirmationType.Resolved, null, Now.AddDays(1), Now.AddDays(1));

        (confirmation.Type, confirmation.Comment, confirmation.ObservedAt, confirmation.LastModificationTime)
            .ShouldBe((ConfirmationType.Resolved, (string?)null, Now.AddDays(1), (DateTime?)Now.AddDays(1)));
    }
}
