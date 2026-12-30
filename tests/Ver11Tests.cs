using System.Text.Json;
using _2026_WpfApp6.Models;
using _2026_WpfApp6.Services;

static class Ver11Tests
{
    public static void Run(Action<bool,string> check,string output)
    {
        var time=new DateTimeOffset(2026,12,30,10,0,0,TimeSpan.FromHours(8));
        var air=new Snapshot<AirRow>(new(){new("臺南市","南站",20,45,"普通",time.ToString("o"),120.2,23,3,45),new("臺北市","北站",10,30,"良好",time.ToString("o"),121.5,25,1,0)},"offline air",time.AddHours(-1),"air-source");
        var fires=new Snapshot<FireRow>(new(){new("A",time.ToString("o"),"火災","安平區","已返隊")},"live fire",time,"fire-source");
        var places=new Dictionary<string,DistrictPoint>{{"安平區",new("安平區","67000360",120.16,23)}};
        var all=MapData.Air(air).Concat(MapData.Wind(air)).Concat(MapData.Fire(fires,places,true)).ToList();
        check(all.Select(r=>r.Id).Distinct().Count()==5,"Overlay co-located air/wind retain distinct identities");
        check(all.All(r=>r.Details.StartsWith($"【{r.LayerName}】")),"Every map detail begins with explicit layer label");
        for(int mask=0;mask<8;mask++) {
            var enabled=MapComparison.Layers.Where((_,i)=>(mask&(1<<i))!=0).ToList();
            var combined=MapComparison.Combine(enabled,layer=>all.Where(r=>r.Layer==layer));
            int expected=(enabled.Contains(MapLayer.Air)?2:0)+(enabled.Contains(MapLayer.Wind)?2:0)+(enabled.Contains(MapLayer.Fire)?1:0);
            check(combined.Count==expected&&combined.All(r=>enabled.Contains(r.Layer)),"Checkbox subset "+mask+" includes only enabled layers");
        }
        var tainan=MapComparison.Filter(all,"臺南市","");
        check(tainan.Count==3&&tainan.Select(r=>r.Layer).Distinct().Count()==3,"County filter combines Tainan station and district fire records");
        check(MapComparison.Filter(all,"臺北市","").Count==2,"Other county does not inherit Tainan fire markers");
        check(MapComparison.Filter(all,"全部","安平").Single().Layer==MapLayer.Fire,"Search can identify fire district in overlay");
        check(MapComparison.Filter(all,"全部","__none__").Count==0,"No-match overlay filter stays empty");
        var wind=tainan.Single(r=>r.Layer==MapLayer.Wind);var station=tainan.Single(r=>r.Layer==MapLayer.Air);
        check(MapComparison.Offset(wind,true)==(18,-18)&&MapComparison.Offset(station,true)==(0,0)&&MapComparison.Offset(wind,false)==(0,0),"Only overlay wind symbol offset, single layer stays exact");
        check(wind.Longitude==station.Longitude&&wind.Latitude==station.Latitude,"Visual offset never changes station coordinate data");
        string json=Path.Combine(output,"ver11-overlay.json");ExportService.WriteMap(json,tainan);
        using var document=JsonDocument.Parse(File.ReadAllText(json));var root=document.RootElement;
        check(root.GetProperty("Count").GetInt32()==3&&root.GetProperty("Sources").GetArrayLength()==3,"Mixed JSON export identifies all selected layer/source combinations");
        check(!root.TryGetProperty("Source",out _),"Mixed export does not mislabel all rows with first source");
        var rows=root.GetProperty("Rows").EnumerateArray().ToArray();
        check(rows[0].GetProperty("Mode").GetString()=="offline air"&&rows[2].GetProperty("Mode").GetString()=="live fire","Per-row source modes preserved across offline/live layers");
        check(rows[0].GetProperty("Retrieved").GetString()!=rows[2].GetProperty("Retrieved").GetString(),"Mixed acquisition times not silently synchronized");
        check(rows[2].GetProperty("Approximate").GetBoolean()&&rows[1].GetProperty("DirectionDegrees").GetDouble()==45,"Overlay export retains fire approximation and numeric wind direction");
        string csv=Path.Combine(output,"ver11-overlay.csv");ExportService.WriteMap(csv,tainan);
        var header=File.ReadLines(csv).First().Split(',');
        check(header.Distinct().Count()==header.Length&&header.Contains("\"LayerName\"")&&header.Contains("\"Source\""),"Map CSV has unique headers and layer/source columns");
        check(File.ReadAllBytes(csv).Take(3).SequenceEqual(new byte[]{239,187,191})&&File.ReadAllText(csv).Contains("fire-source"),"Mixed CSV remains UTF-8 BOM and retains fire provenance");
        bool rejected=false;try{ExportService.WriteMap(Path.Combine(output,"empty-overlay.json"),new());}catch(InvalidOperationException){rejected=true;}
        check(rejected,"All-off empty selection cannot silently export data");
    }
}
