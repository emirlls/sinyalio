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

    public Task SendAsync(NotificationMail mail, CancellationToken cancellationToken = default) =>
        _failures.FailFor.ContainsKey(mail.NotificationId)
            ? throw new InvalidOperationException("The mail server is down.")
            : _inner.SendAsync(mail, cancellationToken);
}
