using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace Sinyalio.Organizations;

/// <summary>RFC 4180 CSV that spreadsheet programs open safely.</summary>
public static class CsvWriter
{
    private static readonly char[] FormulaStarts = ['=', '+', '-', '@', '\t', '\r'];

    public static string Write(IEnumerable<string> header, IEnumerable<IEnumerable<string?>> rows)
    {
        var text = new StringBuilder();
        AppendRow(text, header);
        foreach (var row in rows)
        {
            AppendRow(text, row);
        }

        return text.ToString();
    }

    private static void AppendRow(StringBuilder text, IEnumerable<string?> cells)
    {
        text.Append(string.Join(',', cells.Select(Escape))).Append("\r\n");
    }

    /// <summary>Quotes when needed; a cell a spreadsheet would run as a formula is prefixed with an apostrophe.</summary>
    public static string Escape(string? cell)
    {
        var value = cell ?? "";
        if (value.Length > 0 && FormulaStarts.Contains(value[0]))
        {
            value = "'" + value;
        }

        return value.IndexOfAny([',', '"', '\n', '\r']) >= 0 ? $"\"{value.Replace("\"", "\"\"")}\"" : value;
    }
}
