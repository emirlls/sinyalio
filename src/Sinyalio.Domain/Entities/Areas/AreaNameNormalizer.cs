using System.Globalization;
using System.Linq;
using System.Text;

namespace Sinyalio.Entities.Areas;

/// <summary>
/// The form names are searched in: Turkish lower case with the Turkish letters folded to ASCII (ç→c, ğ→g, ı→i,
/// ö→o, ş→s, ü→u, â→a) and single spaces, so "KADIKÖY", "Kadıköy" and "kadikoy" all meet.
/// </summary>
public static class AreaNameNormalizer
{
    private static readonly TextInfo TurkishText = CultureInfo.GetCultureInfo("tr-TR").TextInfo;

    public static string Normalize(string text)
    {
        var lower = TurkishText.ToLower(text).Replace('ı', 'i');
        var folded = new string(lower.Normalize(NormalizationForm.FormD)
            .Where(c => CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
            .ToArray());
        return string.Join(' ', folded.Split(' ', System.StringSplitOptions.RemoveEmptyEntries));
    }
}
