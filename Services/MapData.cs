using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using _2026_WpfApp6.Models;

namespace _2026_WpfApp6.Services;
public enum MapLayer { Air, Weather, Traffic, Parking, Wind, Fire, Comparison, Construction }
public record MapMarker(string Id, string Group, string Name, double? Value, string Unit,
    double? Longitude, double? Latitude, string Published, string Details, string Color,
    string Source, string Mode, DateTimeOffset Retrieved, double? DirectionDegrees=null, bool Approximate=false, string? LocationSource=null, MapLayer Layer=MapLayer.Air,string County="",double? DistanceKm=null,string? ConstructionId=null)
{
    public bool Located => Longitude is >=117.5 and <=123 && Latitude is >=21 and <=27;
    public string LocationStatus => Located ? (Approximate?"行政區代表點（非現場）":"可定位") : "無有效座標";
    public string LayerName => MapData.LayerName(Layer);
}
public static partial class MapData
{
    public const string Unknown = "#8995A3";
    public static string N(double? value) => value?.ToString("0.#",CultureInfo.InvariantCulture) ?? "未知";
    static string Coordinate(double? value) => value?.ToString("0.000000",CultureInfo.InvariantCulture) ?? "未知";
    static string Text(string value) => string.IsNullOrWhiteSpace(value) ? "來源未提供" : value;
    public static string LayerName(MapLayer layer)=>layer switch{MapLayer.Air=>"空氣品質",MapLayer.Weather=>"天氣預報",MapLayer.Traffic=>"道路車流",MapLayer.Parking=>"全臺停車場",MapLayer.Wind=>"風向風速",MapLayer.Fire=>"各地消防",MapLayer.Construction=>"道路施工",_=>"多圖層對照"};
    public static string Title(MapLayer layer) => layer switch {
        MapLayer.Construction => "全臺道路施工 · 警廣通報", MapLayer.Comparison => "多圖層對照 · 環境與交通",
        MapLayer.Weather => "縣市天氣預報 · 平均溫度 °C", MapLayer.Traffic => "道路車流 · 色彩依車道均速 km/h",
        MapLayer.Parking => "全臺停車場 · 一般小型車剩餘格位",
        MapLayer.Wind => "測站風場 · m/s · 箭頭指向風吹去方向",
        MapLayer.Fire => "各地消防 · 行政區代表點（非事故現場）", _ => "空品測站 · PM2.5 μg/m³" };
    public static (string Label,string Color)[] Legend(MapLayer layer) => layer switch {
        MapLayer.Construction => new[]{("施工通報","#D68035")},
        MapLayer.Weather => new[]{("<15","#437CA7"),("15–<25","#168F80"),("25–<30","#E5A83E"),("≥30","#C65755"),("未知",Unknown)},
        MapLayer.Traffic => new[]{("<40","#C65755"),("40–<80","#E5A83E"),("≥80","#168F80"),("未知",Unknown)},
        MapLayer.Parking => new[]{("0 格","#C65755"),("1–9 格","#E5A83E"),("≥10 格","#168F80"),("未知",Unknown)},
        MapLayer.Wind => new[]{("<2 m/s","#168F80"),("2–<5 m/s","#437CA7"),("≥5 m/s","#C87540"),("未知",Unknown)},
        MapLayer.Fire => new[]{("1 筆","#E5A83E"),("2–4 筆","#C87540"),("≥5 筆","#C65755"),("未知",Unknown)},
        _ => new[]{("<10","#57C6BA"),("10–<25","#168F80"),("25–<50","#E5A83E"),("≥50","#C65755"),("未知",Unknown)}
    };
    public static string Color(MapLayer layer,double? value) {
        if(value==null)return Unknown;
        int index=layer switch {
            MapLayer.Weather=>value<15?0:value<25?1:value<30?2:3,
            MapLayer.Traffic=>value<40?0:value<80?1:2,
            MapLayer.Parking=>value==0?0:value<10?1:2,
            MapLayer.Wind=>value<2?0:value<5?1:2,
            MapLayer.Fire=>value<2?0:value<5?1:2,
            _=>value<10?0:value<25?1:value<50?2:3
        };
        return Legend(layer)[index].Color;
    }
    static MapMarker Marker<T>(Snapshot<T> s,string id,string group,string name,double? value,string unit,
        double? lon,double? lat,string published,string detail,MapLayer layer,double? colorValue) =>
        new(id,group,name,value,unit,lon,lat,published,
            $"【{LayerName(layer)}】\n"+detail+$"\n來源模式：{s.Mode}\n取得：{s.Retrieved:yyyy/MM/dd HH:mm zzz}\n資料來源：{s.Source}\n座標：{Coordinate(lon)}, {Coordinate(lat)}",
            Color(layer,colorValue),s.Source,s.Mode,s.Retrieved,Layer:layer);
    public static List<MapMarker> Air(Snapshot<AirRow>? s) => s?.Rows.Select(r=>Marker(s,
        $"air:{r.County}:{r.Station}",r.County,r.Station,r.Pm25,"μg/m³",r.Longitude,r.Latitude,r.Published,
        $"{r.County} / {r.Station}\nPM2.5：{N(r.Pm25)} μg/m³\nAQI：{N(r.Aqi)}\n空品狀態：{Text(r.Status)}\n發布：{r.Published}\n{DataTime.Freshness(r.Published,TimeSpan.FromHours(3))}",MapLayer.Air,r.Pm25)).ToList() ?? new();
    public static List<MapMarker> Weather(Snapshot<WeatherRow>? s,DateTimeOffset? start) =>
        s?.Rows.Where(r=>start.HasValue && r.Start==start.Value).Select(r=>Marker(s,
        $"weather:{r.County}:{r.Start:O}",r.County,r.County,r.Temperature,"°C",r.Longitude,r.Latitude,$"{r.Start:MM/dd HH:mm}–{r.End:MM/dd HH:mm}",
        $"{r.County} · 縣市代表點預報\n有效期間：{r.Start:yyyy/MM/dd HH:mm}–{r.End:MM/dd HH:mm} (+08:00)\n平均溫度：{N(r.Temperature)} °C\n平均濕度：{N(r.Humidity)} %\n降雨機率：{N(r.Rain)} %\n{Text(r.Description)}\n{(r.End<DateTimeOffset.Now?"此預報已過期":"預報資料，非當下觀測")}",
        MapLayer.Weather,r.Temperature)).ToList() ?? new();
    public static List<MapMarker> Traffic(Snapshot<TrafficRow>? s, CountyBoundaries? boundaries=null) => s?.Rows.Select(r=>Marker(s with {Source=string.IsNullOrWhiteSpace(r.Source)?s.Source:r.Source},
        "traffic:"+r.Id,r.Road,$"{r.Road} {r.Direction} {r.Mile}",r.Volume,"輛/分",r.Longitude,r.Latitude,r.Published,
        $"{r.Road} / {r.Direction} / {r.Mile}\n偵測器：{r.Id}\n車流：{N(r.Volume)} 輛/分\n車道均速：{N(r.Speed)} km/h\n狀態：{r.Status}\n資料時間：{r.Published}\n{DataTime.Freshness(r.Published,TimeSpan.FromMinutes(10))}",
        MapLayer.Traffic,r.Speed) with {County=boundaries?.Find(r.Longitude,r.Latitude)??"縣市未提供"}).ToList() ?? new();
    public static List<MapMarker> Construction(Snapshot<ConstructionRow>? s)=>s?.Rows.Select(r=>Marker(s,"work:"+r.Id,r.County,string.IsNullOrWhiteSpace(r.Road)?r.Area+" 施工":r.Road,1,"筆",r.Longitude,r.Latitude,r.Published,$"{r.County}（{r.CountyBasis}）\n{r.Area} {r.Road} {r.Direction}\n{r.Description}\n發生：{r.Occurred}\n更新：{r.Published}\n通報：{r.Reporter}",MapLayer.Construction,1) with {County=r.County}).ToList()??new();
    public static List<MapMarker> Parking(Snapshot<ParkingRow>? s) => s?.Rows.Select(r=>Marker(s with{Source=string.IsNullOrEmpty(r.Source)?s.Source:r.Source,Mode=string.IsNullOrEmpty(r.Mode)?s.Mode:r.Mode,Retrieved=r.Retrieved??s.Retrieved},
        "parking:"+r.Id,r.District,r.Name,r.Available,"格",r.Longitude,r.Latitude,r.Published,
        $"{r.County} {r.Name} / {r.District}\n代碼：{r.Id}\n剩餘一般小型車位：{N(r.Available)} 格\n一般小型車總格位：{N(r.Capacity)} 格\n地址：{Text(r.Address)}\n收費：{Text(r.Fee)}\n營業時間：{Text(r.Hours)}\n資料時間：{r.Published}\n{r.Freshness}\n{r.AvailabilityNote}",
        MapLayer.Parking,r.Available) with {County=r.County}).ToList() ?? new();
}

