namespace Sinyalio.Dtos.Notifications;

public class NotificationPreferenceDto
{
    /// <summary>Also send notifications by mail; in-app notifications always arrive.</summary>
    public bool EmailEnabled { get; set; }
}
