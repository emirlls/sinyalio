using System;

namespace Sinyalio.Enums;

/// <summary>Why screening held a report for a moderator instead of publishing it; several may apply.</summary>
[Flags]
public enum ScreeningFlag
{
    None = 0,
    PersonalData = 1,
    AbusiveLanguage = 2,
    Burst = 4,
    Probation = 8,
    Flagged = 16
}
