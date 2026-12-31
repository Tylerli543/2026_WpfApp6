using System;
using System.Collections.Generic;

namespace _2026_WpfApp6.Models;

public record AirRow(string County, string Station, double? Pm25, double? Aqi,
    string Status, string Published, double? Longitude, double? Latitude, double? WindSpeed = null, double? WindDirection = null);
public record FireRow(string Id,string Accepted,string Category,string District,string Status,string County="臺南市",string Source="",string Mode="",DateTimeOffset? Retrieved=null)
{
    public bool SmokeRelated => Category.Contains("火災") || Category.Contains("燃燒") || Category.Contains("冒煙");
}
public record WeatherRow(string County, DateTimeOffset Start, DateTimeOffset End,
    double? Temperature, double? Humidity, double? Rain, string Description, double? Longitude = null, double? Latitude = null);
public record TrafficRow(string Id, string Road, string Direction, string Mile,
    double? Volume, double? Speed, string Published, string Status, double? Longitude = null, double? Latitude = null,string Source="");
public record ParkingRow(string Id, string District, string Name, double? Capacity,
    double? Available, string Address, string Fee, string Hours, string Published, double? Longitude = null, double? Latitude = null,
    string County="臺南市",string Source="",string Mode="",DateTimeOffset? Retrieved=null,string AvailabilityNote="")
{
    public string Freshness => DataTime.Freshness(Published, TimeSpan.FromMinutes(30));
}
public record Snapshot<T>(List<T> Rows, string Mode, DateTimeOffset Retrieved, string Source);
public record ConstructionRow(string Id,string County,string Area,string Road,string Direction,string Description,string Published,
    string Occurred,string Reporter,double? Longitude,double? Latitude,string CountyBasis="來源地區");
public record SourceCoverage(string Topic,string County,string Status,int Count,DateTimeOffset? Retrieved,string Source);

public static class DataTime
{
    public static DateTimeOffset? Parse(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return null;
        // Government timestamps without offsets are Taiwan local time, irrespective of PC timezone.
        if (System.Text.RegularExpressions.Regex.IsMatch(text, @"(Z|[+-]\d{2}:?\d{2})$"))
            return DateTimeOffset.TryParse(text, out var offset) ? offset.ToOffset(TimeSpan.FromHours(8)) : null;
        return DateTime.TryParse(text, out var local)
            ? new DateTimeOffset(DateTime.SpecifyKind(local, DateTimeKind.Unspecified), TimeSpan.FromHours(8)) : null;
    }
    public static string Freshness(string? text, TimeSpan limit)
    {
        var time = Parse(text);
        if (time is null) return "時間未知";
        return DateTimeOffset.UtcNow - time > limit ? "來源資料偏舊" : "來源時間正常";
    }
}
