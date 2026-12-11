using System.Linq;
using System.Text.RegularExpressions;

namespace Sinyalio.Moderation.Screening;

/// <summary>
/// Finds personal data a report should not publish: phone numbers, e-mail addresses,
/// Turkish ID numbers (only with a valid checksum) and vehicle plates.
/// </summary>
public static partial class PersonalDataDetector
{
    private const int MaxPhoneLength = 13;

    public static bool Contains(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return false;
        }

        return Email().IsMatch(text)
            || ContainsPhoneNumber(text)
            || ContainsIdentityNumber(text)
            || Plate().IsMatch(TurkishText.Normalize(text));
    }

    /// <summary>
    /// A phone number may be written in groups ("0532 123 45 67", "+90 (532) 123-45-67"); consecutive
    /// groups of a digit run are joined and tested as a whole, so neighbouring numbers do not hide one.
    /// </summary>
    private static bool ContainsPhoneNumber(string text)
    {
        foreach (Match run in DigitRun().Matches(text))
        {
            var groups = GroupSeparator().Split(run.Value).Where(g => g.Length > 0).ToArray();
            for (var start = 0; start < groups.Length; start++)
            {
                var candidate = string.Empty;
                for (var end = start; end < groups.Length && candidate.Length <= MaxPhoneLength; end++)
                {
                    candidate += groups[end];
                    if (Phone().IsMatch(candidate))
                    {
                        return true;
                    }
                }
            }
        }

        return false;
    }

    private static bool ContainsIdentityNumber(string text) =>
        ElevenDigits().Matches(text).Any(m => HasValidIdentityChecksum(m.Value));

    private static bool HasValidIdentityChecksum(string number)
    {
        var d = number.Select(c => c - '0').ToArray();
        if (d[0] == 0)
        {
            return false;
        }

        var odd = d[0] + d[2] + d[4] + d[6] + d[8];
        var even = d[1] + d[3] + d[5] + d[7];
        var tenth = ((odd * 7 - even) % 10 + 10) % 10;
        var eleventh = d.Take(10).Sum() % 10;
        return d[9] == tenth && d[10] == eleventh;
    }

    [GeneratedRegex(@"[\w.+-]+@[\w-]+(\.[\w-]+)+")]
    private static partial Regex Email();

    [GeneratedRegex(@"\+?\d[\d\s().\-]*\d")]
    private static partial Regex DigitRun();

    [GeneratedRegex(@"[^\d+]+")]
    private static partial Regex GroupSeparator();

    [GeneratedRegex(@"^(\+?90|0)?[2-5]\d{9}$")]
    private static partial Regex Phone();

    [GeneratedRegex(@"(?<!\d)\d{11}(?!\d)")]
    private static partial Regex ElevenDigits();

    [GeneratedRegex(@"(?<![\p{L}\d])(0[1-9]|[1-7]\d|8[01])\s?[a-zçğıöşü]{1,3}\s?\d{2,4}(?![\p{L}\d])")]
    private static partial Regex Plate();
}
