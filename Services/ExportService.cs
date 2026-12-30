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
    public static void WriteMap(string path,List<MapMarker> rows)
    {
        if(rows.Count==0)throw new InvalidOperationException("請先選取要匯出的資料列。");
        if(Path.GetExtension(path).Equals(".json",StringComparison.OrdinalIgnoreCase)) {
            var sources=rows.Select(r=>new{r.LayerName,r.Source,r.Mode,r.Retrieved}).Distinct().ToList();
            File.WriteAllText(path,JsonSerializer.Serialize(new{Mode="地圖選取列（來源與時間逐列保留）",ExportedAt=DateTimeOffset.Now,Count=rows.Count,Sources=sources,Rows=rows},OpenDataService.JsonOptions),new UTF8Encoding(true));
            return;
        }
        var properties=typeof(MapMarker).GetProperties();
        var sb=new StringBuilder();sb.AppendLine(string.Join(",",properties.Select(p=>CsvCell(p.Name))));
        foreach(var row in rows)sb.AppendLine(string.Join(",",properties.Select(p=>CsvCell(p.GetValue(row)))));
        File.WriteAllText(path,sb.ToString(),new UTF8Encoding(true));
    }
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
        var metadata = properties.Any(p=>p.Name=="Source") ? new[] {"CollectionSource","CollectionMode","RetrievedAt"} : new[] {"Source","Mode","RetrievedAt"};
        var sb = new StringBuilder();
        sb.AppendLine(string.Join(",", properties.Select(p => CsvCell(p.Name)).Concat(metadata.Select(CsvCell))));
        foreach (var row in rows)
            sb.AppendLine(string.Join(",", properties.Select(p => CsvCell(p.GetValue(row))).Concat(new[] { CsvCell(source), CsvCell(mode), CsvCell(retrieved) })));
        File.WriteAllText(path, sb.ToString(), new UTF8Encoding(true));
    }
}
