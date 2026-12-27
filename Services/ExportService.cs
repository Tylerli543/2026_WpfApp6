using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
namespace _2026_WpfApp6.Services;
public static class ExportService
{
    public static string CsvCell(object? value)
    {
        var text = value is IFormattable f ? f.ToString(null, CultureInfo.InvariantCulture) : value?.ToString() ?? "";
        if (text.TrimStart().StartsWith('=') || text.TrimStart().StartsWith('+') || text.TrimStart().StartsWith('@') ||
            (text.TrimStart().StartsWith('-') && value is string)) text = "'" + text;
        return "\"" + text.Replace("\"", "\"\"") + "\"";
    }
    public static void Write(string path, List<object> rows, string source, string mode, DateTimeOffset? retrieved)
    {
        if (rows.Count == 0) throw new InvalidOperationException("請先選取要匯出的資料列。");
        if (Path.GetExtension(path).Equals(".json", StringComparison.OrdinalIgnoreCase))
        {
            File.WriteAllText(path, JsonSerializer.Serialize(new { Source = source, Mode = mode, RetrievedAt = retrieved,
                ExportedAt = DateTimeOffset.Now, Count = rows.Count, Rows = rows }, OpenDataService.JsonOptions), new UTF8Encoding(true));
            return;
        }
        var properties = rows[0].GetType().GetProperties();
        var sb = new StringBuilder();
        sb.AppendLine(string.Join(",", properties.Select(p => CsvCell(p.Name)).Concat(new[] { "Source", "Mode", "RetrievedAt" }.Select(CsvCell))));
        foreach (var row in rows)
            sb.AppendLine(string.Join(",", properties.Select(p => CsvCell(p.GetValue(row))).Concat(new[] { CsvCell(source), CsvCell(mode), CsvCell(retrieved) })));
        File.WriteAllText(path, sb.ToString(), new UTF8Encoding(true));
    }
}
