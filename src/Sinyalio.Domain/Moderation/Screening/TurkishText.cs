using System.Globalization;
using System.Text.RegularExpressions;

namespace Sinyalio.Moderation.Screening;

/// <summary>Brings text to the form screening rules match against: Turkish lower case, single spaces.</summary>
public static partial class TurkishText
{
    private static readonly CultureInfo Turkish = CultureInfo.GetCultureInfo("tr-TR");

    public static string Normalize(string text) =>
        Whitespace().Replace(text.ToLower(Turkish), " ").Trim();

    [GeneratedRegex(@"\s+")]
    private static partial Regex Whitespace();
}
