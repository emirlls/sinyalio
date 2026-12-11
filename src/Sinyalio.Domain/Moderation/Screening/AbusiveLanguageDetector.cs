using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

namespace Sinyalio.Moderation.Screening;

/// <summary>
/// Finds abusive words in report text. A listed word matches at the start of a word and may carry
/// Turkish suffixes ("salakça"), but never inside another word ("salamura").
/// </summary>
public class AbusiveLanguageDetector
{
    private const string ResourceSuffix = "abusive-words.tr.txt";

    private static readonly Lazy<AbusiveLanguageDetector> Embedded = new(LoadEmbedded);

    private readonly Regex? _pattern;

    public AbusiveLanguageDetector(IEnumerable<string> words)
    {
        var stems = words
            .Select(TurkishText.Normalize)
            .Where(w => w.Length > 0)
            .Distinct()
            .Select(Regex.Escape)
            .ToArray();

        if (stems.Length > 0)
        {
            _pattern = new Regex(
                $@"(?<![\p{{L}}\d])({string.Join('|', stems)})\p{{L}}*",
                RegexOptions.Compiled | RegexOptions.CultureInvariant);
        }
    }

    /// <summary>The detector over the starting word list shipped with the application.</summary>
    public static AbusiveLanguageDetector FromEmbeddedList() => Embedded.Value;

    public bool Contains(string text) =>
        _pattern is not null && !string.IsNullOrWhiteSpace(text) && _pattern.IsMatch(TurkishText.Normalize(text));

    private static AbusiveLanguageDetector LoadEmbedded()
    {
        var assembly = typeof(AbusiveLanguageDetector).Assembly;
        var name = assembly.GetManifestResourceNames().Single(n => n.EndsWith(ResourceSuffix, StringComparison.Ordinal));
        using var stream = assembly.GetManifestResourceStream(name)!;
        using var reader = new StreamReader(stream);
        var words = reader.ReadToEnd()
            .Split('\n')
            .Select(line => line.Trim())
            .Where(line => line.Length > 0 && !line.StartsWith('#'));
        return new AbusiveLanguageDetector(words);
    }
}
