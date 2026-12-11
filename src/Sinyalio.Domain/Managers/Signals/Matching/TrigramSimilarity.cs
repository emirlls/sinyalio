using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Sinyalio.Managers.Signals.Matching;

/// <summary>
/// Title similarity as PostgreSQL's pg_trgm computes it: each word, lower-cased and padded (two spaces before, one
/// after), is cut into three-character pieces; similarity is the shared pieces over all pieces. Explainable and cheap
/// for the few nearby signals a report is compared with.
/// </summary>
public static class TrigramSimilarity
{
    private static readonly CultureInfo Turkish = CultureInfo.GetCultureInfo("tr-TR");

    /// <returns>0 (nothing shared, or no letters or digits) to 1 (the same words).</returns>
    public static double Of(string? first, string? second)
    {
        var a = Trigrams(first);
        var b = Trigrams(second);
        if (a.Count == 0 || b.Count == 0)
        {
            return 0;
        }

        var shared = 0;
        foreach (var trigram in a)
        {
            if (b.Contains(trigram))
            {
                shared++;
            }
        }

        return (double)shared / (a.Count + b.Count - shared);
    }

    private static HashSet<string> Trigrams(string? text)
    {
        var trigrams = new HashSet<string>(StringComparer.Ordinal);
        if (string.IsNullOrEmpty(text))
        {
            return trigrams;
        }

        var word = new StringBuilder();
        foreach (var character in text.ToLower(Turkish) + " ")
        {
            if (char.IsLetterOrDigit(character))
            {
                word.Append(character);
                continue;
            }

            if (word.Length == 0)
            {
                continue;
            }

            var padded = "  " + word + " ";
            for (var i = 0; i + 3 <= padded.Length; i++)
            {
                trigrams.Add(padded.Substring(i, 3));
            }

            word.Clear();
        }

        return trigrams;
    }
}
