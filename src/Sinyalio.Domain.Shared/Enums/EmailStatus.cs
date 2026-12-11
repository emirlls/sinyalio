namespace Sinyalio.Enums;

/// <summary>Where the mail of a notification stands; the mail worker sends the pending ones.</summary>
public enum EmailStatus
{
    /// <summary>The person turned mails off.</summary>
    None = 0,
    Pending = 1,
    Sent = 2,

    /// <summary>Given up after the last attempt.</summary>
    Failed = 3
}
