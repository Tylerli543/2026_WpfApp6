using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;

namespace _2026_WpfApp6.Services;
public record DistrictPoint(string District,string Code,double Longitude,double Latitude);
public static class DistrictLocations
{
    public const string Source="https://data.gov.tw/dataset/7441";
    public const string Edition="TOWN_MOI_1140318";
    public static Dictionary<string,DistrictPoint> Load(string path)
    {
        try {
            using var document=JsonDocument.Parse(File.ReadAllText(path));
            var points=JsonSerializer.Deserialize<List<DistrictPoint>>(document.RootElement.GetProperty("Points").GetRawText())??new();
            return points.Where(p=>!string.IsNullOrWhiteSpace(p.District)&&p.Longitude is >=120 and <=121&&p.Latitude is >=22.8 and <=23.6)
                .GroupBy(p=>p.District).ToDictionary(g=>g.Key,g=>g.First());
        } catch(Exception ex) when(ex is IOException or UnauthorizedAccessException or JsonException or KeyNotFoundException or InvalidOperationException) {return new();}
    }
}
