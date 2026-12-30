using System;
using System.Collections.Generic;
using System.Linq;
using _2026_WpfApp6.Models;

namespace _2026_WpfApp6.Services;
public static partial class MapData
{
    public static List<MapMarker> Wind(Snapshot<AirRow>? s) => s?.Rows
        .GroupBy(r=>(r.County,r.Station)).Select(g=>g.OrderByDescending(r=>DataTime.Parse(r.Published)).First())
        .Select(r=>Marker(s,$"wind:{r.County}:{r.Station}",r.County,r.Station,r.WindSpeed,"m/s",r.Longitude,r.Latitude,r.Published,
            $"{r.County} / {r.Station}\n風速：{N(r.WindSpeed)} m/s\n風向：{(r.WindSpeed==0?"靜風；不顯示方向箭頭":WindDisplay.Direction(r.WindDirection))}\nPM2.5：{N(r.Pm25)} μg/m³\nAQI：{N(r.Aqi)}\n發布：{r.Published}\n{DataTime.Freshness(r.Published,TimeSpan.FromHours(3))}\n箭頭指向風吹去方向，風向角度表示來向。缺風速／風向時只顯示圓點。測站風場不是季風判定或污染傳播預測。",
            MapLayer.Wind,r.WindSpeed) with {DirectionDegrees=r.WindDirection}).ToList()??new();

    public static List<MapMarker> Fire(Snapshot<FireRow>? s,IReadOnlyDictionary<string,DistrictPoint> locations,bool smokeOnly)
    {
        if(s==null)return new();
        return s.Rows.Where(r=>!smokeOnly||r.SmokeRelated).DistinctBy(r=>(r.County,r.Id,r.Accepted))
            .GroupBy(r=>(r.County,r.District)).OrderBy(g=>g.Key).Select(g=>{
                locations.TryGetValue(g.Key.County+g.Key.District,out var point);
                if(point==null&&g.Key.County=="臺南市")locations.TryGetValue(g.Key.District,out point);
                var cases=g.OrderByDescending(r=>DataTime.Parse(r.Accepted)).ToList();
                string details=$"{g.Key.County} / {g.Key.District} · {cases.Count} 筆公開案件\n行政區代表點（非事故現場）· {(smokeOnly?"火災／燃燒／冒煙":"全部案類")}\n\n"+
                    string.Join("\n\n",cases.Select(r=>$"案件 {r.Id} · {r.Category}\n受理：{r.Accepted} (+08:00)\n執行：{r.Status}"))+
                    $"\n\n定位：行政區內代表點，非事故現場；不是區公所或消防分隊位置。\n受理時間非更新時間，已返隊及舊案不等於仍在燃燒。公開頁非完整出勤統計；筆數非災情等級或污染貢獻。\n代表點來源：{DistrictLocations.Source}（{DistrictLocations.Edition} 區界內取點）";
                var first=cases[0];
                return Marker(s with{Source=string.IsNullOrEmpty(first.Source)?s.Source:first.Source,Mode=string.IsNullOrEmpty(first.Mode)?s.Mode:first.Mode,Retrieved=first.Retrieved??s.Retrieved},"fire:"+g.Key.County+g.Key.District,g.Key.District,g.Key.County+g.Key.District+" · 行政區彙整",cases.Count,"筆",point?.Longitude,point?.Latitude,
                    cases[0].Accepted,details,MapLayer.Fire,cases.Count) with {County=g.Key.County,Approximate=true,LocationSource=DistrictLocations.Source};
            }).ToList();
    }
}
