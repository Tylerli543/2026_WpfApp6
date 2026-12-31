using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using _2026_WpfApp6.Models;
namespace _2026_WpfApp6.Services;

public sealed class OpenDataService : IDisposable
{
    public const string AirSource = "https://data.gov.tw/dataset/40448";
    public const string WeatherSource = "https://opendata.cwa.gov.tw/dataset/forecast/F-D0047-091";
    public const string TrafficSource = "https://data.gov.tw/dataset/37662";
    public const string ParkingSource = "https://data.gov.tw/dataset/102772";
    public const string FireSource = "https://119dts.tncfd.gov.tw/DTS/caselist/html";
    readonly HttpClient http = new() { Timeout = TimeSpan.FromSeconds(25) };
    public static readonly string LocalFolder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "CityLensVer2");
    public static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true, Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping };
    public Task<ConnectionResult> TestKey(ApiProvider provider,string key,CancellationToken ct) => new ApiConnectionTester(http).Test(provider,key,ct);
    public async Task<Snapshot<FireRow>> Fire(CancellationToken ct)
    {
        var html=await http.GetStringAsync(FireSource,ct);
        return new(AirContext.ParseFire(html),"官方公開頁擷取",DateTimeOffset.Now,FireSource);
    }
    public async Task<Snapshot<AirRow>> Air(string key, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(key)) throw new InvalidOperationException("請在設定填入環境部 API 金鑰，或手動載入 ver1 離線快照。");
        var text = await http.GetStringAsync($"https://data.moenv.gov.tw/api/v2/aqx_p_432?api_key={Uri.EscapeDataString(key.Trim())}&limit=1000&format=JSON", ct);
        if (!text.TrimStart().StartsWith("[") && !text.TrimStart().StartsWith("{"))
            throw new InvalidDataException("空品 API 回傳非 JSON，可能已達每日額度；請稍後再試或更換個人金鑰。");
        return await Save("air", DataParser.Air(text), AirSource, ct);
    }
    public async Task<Snapshot<WeatherRow>> Weather(string key, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(key)) throw new InvalidOperationException("請在設定填入中央氣象署 API 授權碼。");
        var text = await http.GetStringAsync($"https://opendata.cwa.gov.tw/api/v1/rest/datastore/F-D0047-091?Authorization={Uri.EscapeDataString(key.Trim())}&format=JSON", ct);
        return await Save("weather", DataParser.Weather(text), WeatherSource, ct);
    }
    public async Task<Snapshot<TrafficRow>> Traffic(CancellationToken ct)
    {
        async Task<(List<TrafficRow> Rows,string Status)> Read(string name,string liveUrl,string infoUrl,Func<string,string,List<TrafficRow>> parse){
            try{
                var live=http.GetStringAsync(liveUrl,ct);var info=http.GetStringAsync(infoUrl,ct);
                await Task.WhenAll(live,info);
                var rows=parse(await live,await info);
                return (rows,$"{name} {rows.Count} 筆");
            }catch(Exception ex) when(ex is HttpRequestException or OperationCanceledException or IOException or InvalidDataException or System.Xml.XmlException){
                ct.ThrowIfCancellationRequested();return(new(),name+" "+NetworkMessage.For(ex));
            }
        }
        var reports=await Task.WhenAll(Read("高公局","https://tisvcloud.freeway.gov.tw/history/motc20/VDLive.xml",
            "https://tisvcloud.freeway.gov.tw/history/motc20/VD.xml",(live,info)=>DataParser.Traffic(live,info).Select(r=>r with{Source=TrafficSource}).ToList()),
            Read("桃園市",MunicipalTraffic.LiveUrl,MunicipalTraffic.MetadataUrl,MunicipalTraffic.Parse));
        var rows=reports.SelectMany(r=>r.Rows).ToList();string mode=string.Join("；",reports.Select(r=>r.Status));
        if(rows.Count==0)throw new InvalidDataException(mode);
        return await Save("traffic",rows,"高公局與桃園市；逐列保留來源",ct,mode);
    }
    public async Task<Snapshot<ParkingRow>> Parking(CancellationToken ct)
    {
        var text = await http.GetStringAsync("https://soa.tainan.gov.tw/Api/Service/Get/91073f40-d251-42cc-9f4c-88e8937c9911", ct);
        return await Save("parking", DataParser.Parking(text), ParkingSource, ct);
    }
    static async Task<Snapshot<T>> Save<T>(string name, List<T> rows, string source, CancellationToken ct,string mode="線上取得")
    {
        var snapshot = new Snapshot<T>(rows, mode, DateTimeOffset.Now, source);
        try
        {
            Directory.CreateDirectory(LocalFolder);
            var path = Path.Combine(LocalFolder, name + ".json");
            await File.WriteAllTextAsync(path + ".tmp", JsonSerializer.Serialize(snapshot, JsonOptions), ct);
            File.Move(path + ".tmp", path, true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
        return snapshot;
    }
    public static Snapshot<T>? Cache<T>(string name)
    {
        try
        {
            var saved = JsonSerializer.Deserialize<Snapshot<T>>(File.ReadAllText(Path.Combine(LocalFolder, name + ".json")));
            return saved is null ? null : saved with { Mode = "離線快取（非即時）" };
        }
        catch (Exception ex) when (ex is IOException or JsonException or UnauthorizedAccessException) { return null; }
    }
    public void Dispose() => http.Dispose();
}
