using System.Text.Json;
using _2026_WpfApp6.Models;
using _2026_WpfApp6.Services;

static class Ver10Tests
{
    public static void Run(Action<bool,string> check,string root,string output)
    {
        var points=DistrictLocations.Load(Path.Combine(root,"Assets/tainan-district-points.json"));
        check(points.Count==37&&points.Keys.Contains("安平區")&&points.Keys.Contains("南化區"),"37 official Tainan district representative points loaded");
        check(points.Values.All(p=>p.Code.StartsWith("670")&&p.Longitude is >120 and <121&&p.Latitude is >22.8 and <23.6),"District identifiers and geographic bounds valid");
        check(DistrictLocations.Load(Path.Combine(output,"no-points.json")).Count==0,"Missing coordinate file safely leaves fire rows unlocated");
        var invalidPath=Path.Combine(output,"bad-points.json");File.WriteAllText(invalidPath,"{}");
        check(DistrictLocations.Load(invalidPath).Count==0,"Malformed coordinate file handled without startup crash");
        foreach(var (angle,x,y) in new[]{(0d,0d,1d),(90d,-1d,0d),(180d,0d,-1d),(270d,1d,0d),(360d,0d,1d)}) {
            var vector=WindDisplay.Arrow(angle,3)!.Value;
            check(Math.Abs(vector.X-x)<1e-9&&Math.Abs(vector.Y-y)<1e-9,$"Wind FROM {angle} degrees points toward correct screen direction");
        }
        check(WindDisplay.Arrow(45,3) is var ne&&ne!.Value.X<0&&ne.Value.Y>0,"Northeast wind arrow points southwest");
        check(WindDisplay.Arrow(45,0)==null&&WindDisplay.Arrow(45,null)==null&&WindDisplay.Arrow(null,3)==null,"Calm and missing fields do not invent direction arrow");
        check(WindDisplay.Arrow(double.NaN,3)==null&&WindDisplay.Arrow(361,3)==null&&WindDisplay.Arrow(90,double.PositiveInfinity)==null,"Non-finite wind vectors rejected");
        check(WindDisplay.Direction(360).StartsWith("北風")&&WindDisplay.Direction(225).StartsWith("西南風")&&WindDisplay.Direction(null)=="風向未知","Wind labels describe origin and distinguish unknown");
        var now=DateTimeOffset.Now;
        AirRow row=new("臺南市","風測站",21,40,"普通",now.ToString("o"),120.2,23,3,45);
        var wind=MapData.Wind(new(new(){row,row with{Published=now.AddHours(-1).ToString("o"),WindSpeed=1}},"test wind",now,"wind-source"));
        check(wind.Count==1&&wind[0].DirectionDegrees==45&&wind[0].Value==3&&wind[0].Unit=="m/s","Wind map deduplicates latest station and exposes speed/direction");
        check(wind[0].Details.Contains("東北風")&&wind[0].Details.Contains("風吹去")&&wind[0].Details.Contains("wind-source"),"Wind details include direction semantics and provenance");
        var missing=MapData.Wind(new(new(){row with{WindSpeed=null,WindDirection=null,Longitude=null}},"test",now,"source"))[0];
        check(!missing.Located&&missing.Value==null&&missing.Color==MapData.Unknown,"Missing wind and coordinates remain unknown, not zero");
        check(MapData.Color(MapLayer.Wind,0)!=MapData.Color(MapLayer.Wind,null)&&MapData.Color(MapLayer.Wind,2)!=MapData.Color(MapLayer.Wind,1.9),"Wind speed legend handles zero, boundaries and missing");
        var events=new Snapshot<FireRow>(new(){
            new("A","2026/12/30 10:00:00","火災","安平區","已返隊"),
            new("B","2026/12/30 11:00:00","冒煙","安平區","已出動"),
            new("C","2026/12/30 12:00:00","緊急救護","東區","已到院"),
            new("D","2026/12/30 09:00:00","火災","行政區未知","返隊中")},"test fire",now,"fire-source");
        var fire=MapData.Fire(events,points,true);var district=fire.Single(p=>p.Group=="安平區");
        check(fire.Count==2&&district.Value==2&&district.Unit=="筆","Smoke-related fire records aggregate per district");
        check(district.Approximate&&district.LocationStatus.Contains("非現場")&&district.LocationSource==DistrictLocations.Source,"Approximate coordinate provenance carried in marker and exports");
        check(district.Located&&district.Longitude==points["安平區"].Longitude&&district.Latitude==points["安平區"].Latitude,"Fire map uses official polygon representative point");
        check(district.Details.Contains("案件 A")&&district.Details.Contains("案件 B")&&district.Details.Contains("已返隊")&&district.Published=="2026/12/30 11:00:00","District details include all cases, statuses and latest acceptance time");
        check(!fire.Single(p=>p.Group=="行政區未知").Located,"Unknown district retained in list without invented location");
        check(MapData.Fire(events,points,false).Count==3,"All-cases switch includes ambulance district");
        check(MapData.Fire(events,new Dictionary<string,DistrictPoint>(),true).All(p=>!p.Located),"Missing district lookup does not drop cases");
        check(MapData.Fire(null,points,true).Count==0&&MapData.Wind(null).Count==0,"Missing snapshots produce empty layers safely");
        var duplicates=events with{Rows=events.Rows.Concat(new[]{events.Rows[0]}).ToList()};
        check(MapData.Fire(duplicates,points,true).Single(p=>p.Group=="安平區").Value==2,"Repeated source case not double-counted");
        check(Enum.GetValues<MapLayer>().Length==7&&MapData.Title(MapLayer.Fire).Contains("非事故現場")&&MapData.Legend(MapLayer.Wind).Length==4,"Six single layers plus comparison retain separate titles and legends");
        string file=Path.Combine(output,"ver10-fire-map.json");
        ExportService.Write(file,new(){district},district.Source,district.Mode,district.Retrieved);
        using var doc=JsonDocument.Parse(File.ReadAllText(file));var exported=doc.RootElement.GetProperty("Rows")[0];
        check(exported.GetProperty("Approximate").GetBoolean()&&exported.GetProperty("LocationSource").GetString()==DistrictLocations.Source&&exported.GetProperty("Details").GetString()!.Contains("案件 B"),"Selected district export preserves approximation and full case details");
        ExportService.Write(Path.Combine(output,"ver10-wind-map.json"),new(){wind[0]},wind[0].Source,wind[0].Mode,wind[0].Retrieved);
        using var windExport=JsonDocument.Parse(File.ReadAllText(Path.Combine(output,"ver10-wind-map.json")));
        check(windExport.RootElement.GetProperty("Rows")[0].GetProperty("DirectionDegrees").GetDouble()==45,"Selected wind export includes numeric direction");
    }
}
