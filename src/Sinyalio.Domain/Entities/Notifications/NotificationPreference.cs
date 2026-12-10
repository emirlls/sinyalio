using System;
using Volo.Abp.Domain.Entities;

namespace Sinyalio.Entities.Notifications;

/// <summary>A person's choice about notification mails; its id is the user's. No row means mails are wanted.</summary>
public class NotificationPreference : Entity<Guid>
{
    public bool EmailEnabled { get; private set; } = true;

    protected NotificationPreference()
    {
    }

    public NotificationPreference(Guid userId, bool emailEnabled) : base(userId)
    {
        EmailEnabled = emailEnabled;
    }

    public void SetEmail(bool enabled)
    {
        EmailEnabled = enabled;
    }
}
