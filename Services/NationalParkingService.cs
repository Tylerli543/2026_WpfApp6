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
public sealed class NationalParkingService(HttpClient http,string folder)
{
    readonly TdxClient tdx=new(http,TimeSpan.FromMilliseconds(1200));
    public List<SourceCoverage> Coverage {get;private set;}=new();
    public async Task<ConnectionResult> Test(string id,string secret,CancellationToken ct)
    {
        if(string.IsNullOrWhiteSpace(id)||string.IsNullOrWhiteSpace(secret))return new(false,"請先輸入 TDX Client ID 與 Client Secret。");
        try{await tdx.Token(id,secret,ct,forceRefresh:true);return new(true,"TDX 授權成功；實際 API 使用仍受方案與額度限制。");}
        catch(Exception ex) when(ex is HttpRequestException or IOException or InvalidDataException or JsonException or OperationCanceledException){return new(false,NetworkMessage.For(ex));}
    }
    async Task<List<JsonElement>> NtpcPages(string dataset,CancellationToken ct)
    {
        var output=new List<JsonElement>();
        for(int page=0;page<30;page++){
            string json=await http.GetStringAsync($"https://data.ntpc.gov.tw/api/datasets/{dataset}/json?page={page}&size=1000",ct);
            var rows=NationalParsers.RootArray(json);output.AddRange(rows);if(rows.Count<1000)return output;
        }
        throw new InvalidDataException("新北停車資料超過分頁上限。");
    }
    public async Task<Snapshot<ParkingRow>> Load(string id,string secret,IProgress<string>? progress,CancellationToken ct)
    {
        var output=new List<ParkingRow>();var coverage=new List<SourceCoverage>();
        bool hasKey=!string.IsNullOrWhiteSpace(id)&&!string.IsNullOrWhiteSpace(secret),tdxUnavailable=false;
        foreach(var city in CityCatalog.All.OrderBy(c=>c.Code is "Tainan" or "NewTaipei"?0:1)){
            ct.ThrowIfCancellationRequested();progress?.Report($"停車資料：{city.Name}（{coverage.Count+1}/22）…");
            string path=Path.Combine(folder,"parking-"+city.Code+".json");var old=LocalSnapshot.Read<ParkingRow>(path);
            string source=city.Code=="Tainan"?OpenDataService.ParkingSource:city.Code=="NewTaipei"?"https://data.gov.tw/dataset/122955":"https://data.gov.tw/dataset/161174";
            try{
                List<ParkingRow> rows;var now=DateTimeOffset.Now;string note="取得成功";
                if(city.Code=="Tainan"){
                    string text=await http.GetStringAsync("https://soa.tainan.gov.tw/Api/Service/Get/91073f40-d251-42cc-9f4c-88e8937c9911",ct);
                    rows=DataParser.Parking(text).Select(r=>r with{Id="Tainan:"+r.Id,County=city.Name,Source=source,Mode="臺南官方 API 線上取得",Retrieved=now}).ToList();
                }else{
                    if(city.Code!="NewTaipei"&&(!hasKey||tdxUnavailable))throw new InvalidOperationException(!hasKey?"尚未設定 TDX 金鑰":"TDX 授權或額度受限，稍後重試");
                    string metaPath=Path.Combine(folder,"parking-meta-"+city.Code+".json");var cached=LocalSnapshot.Read<JsonElement>(metaPath);
                    var metadata=cached!=null&&now-cached.Retrieved<TimeSpan.FromHours(4)?cached.Rows:
                        city.Code=="NewTaipei"?await NtpcPages("b1464ef0-9c7c-4a6f-abf7-6bdf32847e68",ct):await tdx.Pages("CarPark",city,id,secret,ct);
                    if(cached==null||now-cached.Retrieved>=TimeSpan.FromHours(4))LocalSnapshot.Save(metaPath,new Snapshot<JsonElement>(metadata,"停車基本資料快取（4 小時）",now,source));
                    List<JsonElement>? live=null;
                    if(city.ParkingLive||city.Code=="NewTaipei"){
                        try{live=city.Code=="NewTaipei"?await NtpcPages("e09b35a5-a738-48cc-b0f5-570b67ad9c78",ct):await tdx.Pages("ParkingAvailability",city,id,secret,ct);}
                        catch(Exception ex) when(ex is HttpRequestException or IOException or InvalidDataException or JsonException or OperationCanceledException){ct.ThrowIfCancellationRequested();note="基本資料可用；動態"+NetworkMessage.For(ex);}
                    }else note="僅基本資料；TDX 此縣市未提供動態 API";
                    rows=city.Code=="NewTaipei"?NationalParsers.NewTaipei(metadata,live,now,note):NationalParsers.TdxParking(metadata,live,city,now,note);
                    // Do not promote stale counts to fresh. Keep their original timestamps and label them explicitly.
                    if(live==null&&old!=null){
                        var previous=old.Rows.GroupBy(r=>r.Id).ToDictionary(g=>g.Key,g=>g.First());
                        rows=rows.Select(r=>previous.TryGetValue(r.Id,out var prior)&&prior.Available.HasValue?r with{Available=prior.Available,Capacity=prior.Capacity,Published=prior.Published,Retrieved=prior.Retrieved,Mode="動態更新失敗／未提供，保留舊資料",AvailabilityNote=note}:r).ToList();
                    }
                }
                var snapshot=new Snapshot<ParkingRow>(rows,note,now,source);LocalSnapshot.Save(path,snapshot);output.AddRange(rows);
                coverage.Add(new("停車",city.Name,note,rows.Count,now,source));
            }catch(Exception ex) when(ex is HttpRequestException or IOException or InvalidDataException or JsonException or OperationCanceledException or InvalidOperationException){
                ct.ThrowIfCancellationRequested();
                if(city.Code is not ("Tainan" or "NewTaipei") && ex is HttpRequestException h && h.StatusCode is (System.Net.HttpStatusCode.Unauthorized or System.Net.HttpStatusCode.Forbidden or System.Net.HttpStatusCode.TooManyRequests))tdxUnavailable=true;
                if(old!=null)output.AddRange(old.Rows.Select(r=>r with{Mode="更新失敗，保留舊資料"}));
                coverage.Add(new("停車",city.Name,(ex is InvalidOperationException?ex.Message:NetworkMessage.For(ex))+(old==null?"；未取得":"；保留舊資料"),old?.Rows.Count??0,old?.Retrieved,source));
            }
        }
        Coverage=coverage.OrderBy(r=>r.County).ToList();
        return new(output,"全臺來源彙整；可用範圍見來源狀態",DateTimeOffset.Now,"TDX 及新北／臺南官方 API；逐列保留來源");
    }
}
