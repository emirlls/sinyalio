using System;
using System.Collections.Concurrent;
using System.Threading;
using System.Threading.Tasks;
using Sinyalio.Notifications;

namespace Sinyalio.Emailing;

/// <summary>Notifications whose mail should fail, as if the mail server were down.</summary>
public class MailFailures
{
    public ConcurrentDictionary<Guid, int> FailFor { get; } = new();

    /// <summary>Runs before a notification's mail goes out, e.g. to change the database mid-pass.</summary>
    public ConcurrentDictionary<Guid, Func<Task>> BeforeSend { get; } = new();
}

/// <summary>The host's mailer, unless a test asked for a notification's mail to fail.</summary>
public class ControllableNotificationMailer : INotificationMailer
{
    private readonly NotificationMailer _inner;
    private readonly MailFailures _failures;

    public ControllableNotificationMailer(NotificationMailer inner, MailFailures failures)
    {
        _inner = inner;
        _failures = failures;
    }

    public async Task SendAsync(NotificationMail mail, CancellationToken cancellationToken = default)
    {
        if (_failures.BeforeSend.TryRemove(mail.NotificationId, out var before))
        {
            await before();
        }

        if (_failures.FailFor.ContainsKey(mail.NotificationId))
        {
            throw new InvalidOperationException("The mail server is down.");
        }

        await _inner.SendAsync(mail, cancellationToken);
    }
}
