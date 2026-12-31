using System.Text;
using System.Text.Json;
using _2026_WpfApp6.Models;
using _2026_WpfApp6.Services;

if(args.Length==3&&args[0]=="--verify-map-reload") {
    var loaded=new MapPreferenceStore(args[1]).Load();
    Environment.ExitCode=loaded.Restored&&loaded.Settings==JsonSerializer.Deserialize<MapPreferences>(args[2])?0:1;
    return;
}
if(args.Contains("--live-api-smoke")) {
    using var client=new System.Net.Http.HttpClient{Timeout=TimeSpan.FromSeconds(25)};
    var tester=new ApiConnectionTester(client);
    foreach(var provider in new[]{ApiProvider.Air,ApiProvider.Weather}) {
        var result=await tester.Test(provider,"CITYLENS-INVALID-TEST",default);
        Console.WriteLine($"{provider}: {result.Message}");
        if(result.Valid!=false)Environment.ExitCode=1;
    }
    return;
}
if(args.Length==2 && args[0]=="--verify-credential-reload") {
    var loaded=new ApiKeyStore(args[1]).Load();
    Environment.ExitCode=loaded.Keys==new ApiKeys("SYNTHETIC-AIR-NOT-A-REAL-KEY","SYNTHETIC-WEATHER-NOT-A-REAL-KEY")?0:1;
    return; // Never print credential values, even synthetic ones.
}
int count = 0;
void Check(bool condition, string name) { if (!condition) throw new Exception("FAIL " + name); Console.WriteLine("PASS " + name); count++; }
var root = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../"));
Check(DataParser.Number("") == null && DataParser.Number("-99") == null, "Missing / negative sentinel is not zero");
Check(DataParser.Number("0") == 0 && DataParser.Number("3.5") == 3.5, "Zero and decimals retained");
Check(DataParser.Number("NaN") == null && DataParser.Number("Infinity") == null, "Non-finite values excluded");
Check(DataTime.Parse("2026-12-27 23:50:00")?.Offset == TimeSpan.FromHours(8), "Taiwan timezone for offset-free dates");
Check(DataTime.Freshness("2000-01-01", TimeSpan.FromMinutes(30)) == "來源資料偏舊", "Old records flagged");
Check(DataTime.Freshness("bad date", TimeSpan.FromMinutes(30)) == "時間未知", "Unknown time not marked fresh");
var oldAir = DataParser.Air(File.ReadAllText(Path.Combine(root, "data.json")));
Check(oldAir.Count > 50, "Existing ver1 air snapshot remains compatible");
var air = DataParser.Air("{\"records\":[{\"sitename\":\"A\",\"pm2.5\":\"-\",\"aqi\":12},{\"sitename\":\"B\",\"pm2.5\":\"0\"}]}");
Check(air[0].Pm25 == null && air[1].Pm25 == 0 && air[0].Aqi == 12, "AQI records envelope / number and string handling");
bool rejected = false; try { DataParser.Air("{\"error\":\"quota\"}"); } catch (InvalidDataException) { rejected = true; }
Check(rejected, "Quota/error object cannot become successful empty data");
var parking = DataParser.Parking("{\"data\":[{\"name\":\"A,停車場\",\"car\":-1,\"car_total\":30},{\"name\":\"B\",\"car\":0}]}");
Check(parking[0].Available == null && parking[1].Available == 0, "Unavailable parking distinguished from full parking");
var weather = DataParser.Weather(File.ReadAllText(Path.Combine(root, "samples/weather-fixture.json")));
Check(weather.Count == 14 && weather[0].Temperature == 22 && weather[0].Humidity == 75, "Current CWA schema parses 12-hour temperature/humidity");
Check(weather[7].Rain == null, "Unpublished rain forecast remains null");
Check(weather[0].Start.Offset == TimeSpan.FromHours(8), "Weather retains Taiwan timezone");
var metadata = "<VDList xmlns='urn:test'><VD><VDID>A</VDID><RoadName>國道1號</RoadName><LocationMile>1K</LocationMile><DetectionLink><RoadDirection>N</RoadDirection></DetectionLink></VD></VDList>";
var live = "<VDLiveList xmlns='urn:test'><VDLive><VDID>A</VDID><Status>0</Status><LinkFlows><Lane><Speed>60</Speed><Vehicle><Volume>4</Volume></Vehicle><Vehicle><Volume>2</Volume></Vehicle></Lane><Lane><Speed>80</Speed><Vehicle><Volume>3</Volume></Vehicle></Lane></LinkFlows></VDLive></VDLiveList>";
var traffic = DataParser.Traffic(live, metadata)[0];
Check(traffic.Volume == 9 && traffic.Speed == 70 && traffic.Road == "國道1號", "Namespace XML / join / vehicle sum / lane mean");
Check(DataParser.Traffic(live.Replace("<Status>0", "<Status>1"), metadata)[0].Volume == null, "Faulty detector excluded");
Check(DataParser.Traffic(live.Replace("<Volume>4", "<Volume>-99"), metadata)[0].Volume == null, "Partial invalid vehicle totals excluded");
Check(ExportService.CsvCell("A,\"B\"\nC") == "\"A,\"\"B\"\"\nC\"", "CSV comma quote newline escaping");
Check(ExportService.CsvCell("=1+1").StartsWith("\"'="), "CSV formula-like content neutralized");
var output = Path.Combine(root, "tmp", "tests"); Directory.CreateDirectory(output);
var selected = new List<object> { oldAir[0], oldAir[2] };
var csv = Path.Combine(output, "selection.csv"); var json = Path.Combine(output, "selection.json");
ExportService.Write(csv, selected, OpenDataService.AirSource, "test snapshot", DateTimeOffset.Now);
ExportService.Write(json, selected, OpenDataService.AirSource, "test snapshot", DateTimeOffset.Now);
Check(File.ReadAllBytes(csv).Take(3).SequenceEqual(new byte[] { 239, 187, 191 }), "CSV UTF-8 BOM for Excel");
using var doc = JsonDocument.Parse(File.ReadAllText(json));
Check(doc.RootElement.GetProperty("Count").GetInt32() == 2 && doc.RootElement.GetProperty("Rows").GetArrayLength() == 2, "Only two selected rows exported");
Check(doc.RootElement.GetProperty("Rows")[1].GetProperty("Station").GetString() == oldAir[2].Station, "Selected row identity retained");
Check(doc.RootElement.GetProperty("Mode").GetString() == "test snapshot", "Export includes source mode provenance");
if (File.Exists(Path.Combine(root, "tmp/tainan.json"))) Check(DataParser.Parking(File.ReadAllText(Path.Combine(root, "tmp/tainan.json"))).Count > 100, "Actual Tainan government response");
if (File.Exists(Path.Combine(root, "tmp/vdlive.xml"))) Check(DataParser.Traffic(File.ReadAllText(Path.Combine(root, "tmp/vdlive.xml")), File.ReadAllText(Path.Combine(root, "tmp/vd.xml"))).Count > 100, "Actual freeway XML responses");
// ver4 coordinate and layer regressions.
Check(DataParser.ParkingCoordinate("22.991501,120.195621")== (120.195621,22.991501), "Tainan actual latitude-longitude order");
Check(DataParser.ParkingCoordinate("120.195621，22.991501")== (120.195621,22.991501), "Reverse coordinate order and fullwidth comma");
Check(DataParser.ParkingCoordinate("0,0").Longitude==null && DataParser.ParkingCoordinate("bad").Latitude==null, "Invalid coordinates are not plotted");
Check(weather[0].Longitude==120.2 && weather[0].Latitude==23, "CWA representative point retained");
var vdCoordinates=metadata.Replace("<RoadName>","<PositionLon>120.3</PositionLon><PositionLat>23.2</PositionLat><RoadName>");
Check(DataParser.Traffic(live,vdCoordinates)[0].Longitude==120.3, "Traffic static VD coordinate joined");
var capture=DateTimeOffset.Now;
var ws=new Snapshot<WeatherRow>(weather,"synthetic",capture,"fixture-weather");
var wm=MapData.Weather(ws,weather[0].Start);
Check(wm.Count==1 && wm[0].Located && wm[0].Value==22, "Only chosen forecast interval plotted");
Check(MapData.Weather(ws,weather[0].Start.AddYears(1)).Count==0, "Unmatched forecast period stays empty");
Check(wm[0].Details.Contains("75") && wm[0].Details.Contains("synthetic"), "Weather popup includes humidity and provenance");
var ps=new Snapshot<ParkingRow>(parking,"test parking",capture,"parking-source");
var pm=MapData.Parking(ps);
Check(pm.Count==2 && !pm[0].Located && pm[0].Value==null && pm[1].Value==0, "Unlocated parking retained in table; missing differs from zero");
Check(MapData.Color(MapLayer.Parking,0)!=MapData.Color(MapLayer.Parking,null), "Full parking and missing value use different colors");
var tm=MapData.Traffic(new Snapshot<TrafficRow>(new(){DataParser.Traffic(live,vdCoordinates)[0]},"live",capture,"traffic-source"));
Check(tm[0].Unit=="輛/分" && tm[0].Color==MapData.Color(MapLayer.Traffic,70) && tm[0].Located, "Traffic shows volume but colors by speed");
Check(tm[0].Details.Contains("A") && tm[0].Details.Contains("70"), "Traffic popup includes detector and speed");
ExportService.Write(Path.Combine(output,"map-selection.json"),new List<object>{tm[0]},tm[0].Source,tm[0].Mode,tm[0].Retrieved);
using var mapExport=JsonDocument.Parse(File.ReadAllText(Path.Combine(output,"map-selection.json")));
Check(mapExport.RootElement.GetProperty("Source").GetString()=="traffic-source" && mapExport.RootElement.GetProperty("Rows")[0].GetProperty("Unit").GetString()=="輛/分", "Layer export uses active source and correct unit");
if(File.Exists(Path.Combine(root,"tmp/tainan.json"))) {
 var actual=DataParser.Parking(File.ReadAllText(Path.Combine(root,"tmp/tainan.json")));
 Check(actual.Count(r=>r.Longitude.HasValue)>100 && actual[0].Latitude==22.991501, "Actual Tainan coordinates correctly located");
}
await TileTests.Run(Check,output);
var directions=ParkingNavigation.Destination(120.195621,22.991501)!;
Check(directions.AbsoluteUri=="https://www.google.com/maps/dir/?api=1&destination=22.991501%2C120.195621&travelmode=driving&dir_action=navigate", "Google driving directions encode latitude before longitude");
var culture=System.Globalization.CultureInfo.CurrentCulture;
try {
    System.Globalization.CultureInfo.CurrentCulture=System.Globalization.CultureInfo.GetCultureInfo("fr-FR");
    Check(ParkingNavigation.Destination(120.195621,22.991501)==directions,"Navigation independent of decimal-comma locale");
} finally {System.Globalization.CultureInfo.CurrentCulture=culture;}
Check(ParkingNavigation.Destination(null,23)==null && ParkingNavigation.Destination(120,null)==null,"Missing coordinates cannot navigate");
Check(ParkingNavigation.Destination(double.NaN,23)==null && ParkingNavigation.Destination(120,double.PositiveInfinity)==null,"Non-finite navigation coordinates rejected");
Check(ParkingNavigation.Destination(22.991501,120.195621)==null,"Swapped navigation coordinates rejected");
Check(ParkingNavigation.Destination(0,0)==null && ParkingNavigation.Destination(125,23)==null,"Out-of-range navigation coordinates rejected");
Check(!directions.Query.Contains("origin") && !directions.Query.Contains("key="),"Navigation leaves origin to Google and includes no API secret");
ApiKeyTests.Run(Check,output);
await Ver9Tests.Run(Check,root);
Ver10Tests.Run(Check,root,output);
Ver11Tests.Run(Check,output);
Ver12Tests.Run(Check,output);
await Ver13Tests.Run(Check,root,output);
Ver14Tests.Run(Check,root,output);
Ver15Tests.Run(Check,output);
Console.WriteLine($"All {count} checks passed.");
