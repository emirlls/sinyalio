namespace Sinyalio.Enums;

/// <summary>Why a moderator rejected a report or asked for changes; shown to its owner.</summary>
public enum ModerationReason
{
    Spam = 0,
    PersonalData = 1,
    Offensive = 2,
    Duplicate = 3,
    WrongCategory = 4,
    InsufficientDetail = 5,
    OutOfScope = 6,
    Other = 7
}
