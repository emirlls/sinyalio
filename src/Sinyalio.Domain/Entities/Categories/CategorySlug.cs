using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using Sinyalio.Constants;

namespace Sinyalio.Entities.Categories;

/// <summary>Makes a category's slug from its Turkish name: "Çöp toplanmaması" → "cop-toplanmamasi".</summary>
public static partial class CategorySlug
{
    public static string From(string name)
    {
        var ascii = new string(name.Trim().ToLower(new CultureInfo("tr-TR"))
            .Replace('ı', 'i')
            .Normalize(NormalizationForm.FormD)
            .Where(c => CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
            .ToArray());
        var slug = NonWord().Replace(ascii, "-").Trim('-');
        return slug.Length > CategoryConstants.SlugMaxLength ? slug[..CategoryConstants.SlugMaxLength].TrimEnd('-') : slug;
    }

    [GeneratedRegex("[^a-z0-9]+")]
    private static partial Regex NonWord();
}
