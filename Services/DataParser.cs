using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Xml.Linq;
using _2026_WpfApp6.Models;

namespace _2026_WpfApp6.Services;

public static class DataParser
{
    public static JsonElement Field(JsonElement value, string name) => value.ValueKind == JsonValueKind.Object
        ? value.EnumerateObject().FirstOrDefault(p => p.Name.Equals(name, StringComparison.OrdinalIgnoreCase)).Value : default;
    public static string Text(JsonElement value, string name) => Field(value, name).ToString();
    public static IEnumerable<JsonElement> Items(JsonElement value) => value.ValueKind == JsonValueKind.Array
        ? value.EnumerateArray() : Enumerable.Empty<JsonElement>();
    public static double? Number(string? value, double min = 0, double max = double.MaxValue) =>
        double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out var n) && double.IsFinite(n) && n >= min && n <= max ? n : null;
    static List<T> Require<T>(List<T> rows) => rows.Count > 0 ? rows : throw new InvalidDataException("資料為空或格式已變更。");

    public static List<AirRow> Air(string json)
    {
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;
        var items = root.ValueKind == JsonValueKind.Array ? root : Field(root, "records");
        return Require(Items(items).Where(x => Text(x, "sitename") != "").Select(x => new AirRow(
            Text(x, "county"), Text(x, "sitename"), Number(Text(x, "pm2.5")), Number(Text(x, "aqi")),
            Text(x, "status"), Text(x, "publishtime"), Number(Text(x, "longitude"), -180, 180), Number(Text(x, "latitude"), -90, 90),
            Number(Text(x,"wind_speed"),0,150),Number(Text(x,"wind_direc"),0,360))).ToList());
    }

    // Tainan field is named lnglat, but actual payload is latitude,longitude.
    // Accept either order only when the pair is unambiguously in the Taiwan area.
    public static (double? Longitude, double? Latitude) ParkingCoordinate(string value)
    {
        var parts = value.Replace('，', ',').Split(',', StringSplitOptions.TrimEntries);
        if(parts.Length != 2) return (null, null);
        var a = Number(parts[0]); var b = Number(parts[1]);
        if(a is >=21 and <=27 && b is >=117.5 and <=123) return (b,a);
        if(b is >=21 and <=27 && a is >=117.5 and <=123) return (a,b);
        return (null,null);
    }

    public static List<ParkingRow> Parking(string json)
    {
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;
        var items = root.ValueKind == JsonValueKind.Array ? root : Field(root, "data");
        return Require(Items(items).Where(x => Text(x, "name") != "").Select(x => new ParkingRow(
            Text(x, "code"), Text(x, "zone"), Text(x, "name"), Number(Text(x, "car_total")),
            Number(Text(x, "car")), Text(x, "address"), Text(x, "chargeFee"), Text(x, "chargeTime"), Text(x, "update_time"), ParkingCoordinate(Text(x, "lnglat")).Longitude, ParkingCoordinate(Text(x, "lnglat")).Latitude)).ToList());
    }

    public static List<WeatherRow> Weather(string json)
    {
        using var doc = JsonDocument.Parse(json);
        var records = Field(doc.RootElement, "records");
        var groups = Field(records, "Locations");
        var output = new List<WeatherRow>();
        foreach (var group in Items(groups))
        foreach (var location in Items(Field(group, "Location")))
        {
            var elements = Items(Field(location, "WeatherElement")).ToList();
            var temp = elements.FirstOrDefault(x => Text(x, "ElementName") is "平均溫度" or "T");
            foreach (var time in Items(Field(temp, "Time")))
            {
                var start = DataTime.Parse(Text(time, "StartTime"));
                var end = DataTime.Parse(Text(time, "EndTime"));
                if (start == null || end == null) continue;
                string Read(string name, string legacyName, string key)
                {
                    var element = elements.FirstOrDefault(x => Text(x, "ElementName") == name || Text(x, "ElementName") == legacyName);
                    var matching = Items(Field(element, "Time")).FirstOrDefault(t =>
                        DataTime.Parse(Text(t, "StartTime")) <= start && DataTime.Parse(Text(t, "EndTime")) >= end);
                    var value = Items(Field(matching, "ElementValue")).FirstOrDefault();
                    var result = Text(value, key);
                    return result != "" ? result : Text(value, "value");
                }
                output.Add(new WeatherRow(Text(location, "LocationName"), start.Value, end.Value,
                    Number(Read("平均溫度", "T", "Temperature"), -80, 70),
                    Number(Read("平均相對濕度", "RH", "RelativeHumidity"), 0, 100),
                    Number(Read("12小時降雨機率", "PoP12h", "ProbabilityOfPrecipitation"), 0, 100),
                    Read("天氣預報綜合描述", "WeatherDescription", "WeatherDescription"), Number(Text(location, "Longitude"), -180, 180), Number(Text(location, "Latitude"), -90, 90)));
            }
        }
        return Require(output);
    }

    static IEnumerable<XElement> Desc(XContainer x, string name) => x.Descendants().Where(e => e.Name.LocalName == name);
    static string Xml(XElement x, string name) => x.Elements().FirstOrDefault(e => e.Name.LocalName == name)?.Value ?? "";
    public static List<TrafficRow> Traffic(string live, string metadata)
    {
        var details = Desc(XDocument.Parse(metadata), "VD").GroupBy(x => Xml(x, "VDID")).ToDictionary(g => g.Key, g => g.First());
        return Require(Desc(XDocument.Parse(live), "VDLive").Select(x =>
        {
            var id = Xml(x, "VDID");
            details.TryGetValue(id, out var info);
            var valid = Xml(x, "Status") == "0";
            var volumes = Desc(x, "Vehicle").Select(v => Number(Xml(v, "Volume"))).ToList();
            var lanes = Desc(x, "Lane").Select(l => Number(Xml(l, "Speed"))).Where(n => n.HasValue).ToList();
            // Unknown lane/category volume makes the whole detector total unknown; never turn -99 into zero.
            double? volume = valid && volumes.Count > 0 && volumes.All(v => v.HasValue) ? volumes.Sum(v => v!.Value) : null;
            return new TrafficRow(id, info == null ? "未對應道路" : Xml(info, "RoadName"),
                info == null ? "" : Desc(info, "RoadDirection").FirstOrDefault()?.Value ?? "",
                info == null ? "" : Xml(info, "LocationMile"), volume,
                valid && lanes.Count > 0 ? lanes.Average() : null, Xml(x, "DataCollectTime"), valid ? "正常" : "偵測器異常",
                info == null ? null : Number(Xml(info, "PositionLon"), -180, 180),
                info == null ? null : Number(Xml(info, "PositionLat"), -90, 90));
        }).ToList());
    }
}
