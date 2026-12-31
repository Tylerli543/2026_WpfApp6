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
public record FireProvider(string County,string Url,bool Json=false);
public sealed class NationalFireService(HttpClient http,string cacheFolder,IReadOnlyDictionary<string,DistrictPoint> points)
{
    public static readonly FireProvider[] Providers={
        new("基隆市","https://klc-dt.klfd.klcg.gov.tw/DTS/caselist/html"),
        new("臺北市","https://service119.119.gov.taipei/service119/citizenCase/caseList",true),
        new("桃園市","https://www.tyfd.gov.tw/cht/index.php?act=caselist"),new("新竹縣","https://119.hcfd.gov.tw/DTS/caselist/html"),
        new("苗栗縣","https://119mlfire.mlfd.gov.tw/DTS/caselist/html"),new("臺中市","https://www.fire.taichung.gov.tw/caselist/index.asp?Parser=99,8,226"),
        new("彰化縣","https://www.chfd.gov.tw/RealInfo/index.aspx?Parser=99,3,29"),new("南投縣","https://www.ntfd.gov.tw/index.php?act=caselist"),
        new("雲林縣","https://119.ylfire.gov.tw/DTS/caselist/html"),new("臺南市",OpenDataService.FireSource),new("高雄市","https://119dts.fdkc.gov.tw/DTS/caselist/html"),
        new("屏東縣","https://ptloc119.ptfire.gov.tw/DTS/caselist/html"),new("宜蘭縣","https://nfa119.e-land.gov.tw/DTS/caselist/html"),
        new("臺東縣","https://dt.ttfd.gov.tw/DTS/caselist/html"),new("澎湖縣","https://119dts.phfd.gov.tw/DTS/caselist/html")};
    public List<SourceCoverage> Coverage {get;private set;}=new();
    public async Task<Snapshot<FireRow>> Load(CancellationToken ct)
    {
        using var gate=new SemaphoreSlim(4);
        var results=await Task.WhenAll(Providers.Select(async provider=>{
            await gate.WaitAsync(ct);
            string path=Path.Combine(cacheFolder,"fire-"+CityCatalog.All.First(c=>c.Name==provider.County).Code+".json");
            try{
                using var response=provider.Json?await http.PostAsync(provider.Url,new FormUrlEncodedContent(new Dictionary<string,string>{{"rows","300"},{"page","1"}}),ct):await http.GetAsync(provider.Url,ct);
                response.EnsureSuccessStatusCode();var text=await response.Content.ReadAsStringAsync(ct);var now=DateTimeOffset.Now;
                var rows=PublicFireParser.Parse(text,provider.County,provider.Url,now,points,provider.Json);
                var snapshot=new Snapshot<FireRow>(rows,"官方公開案件",now,provider.Url);LocalSnapshot.Save(path,snapshot);
                return (snapshot,new SourceCoverage("消防",provider.County,"取得成功；僅公開清單",rows.Count,now,provider.Url));
            }catch(Exception ex) when(ex is HttpRequestException or IOException or InvalidDataException or JsonException or OperationCanceledException){
                ct.ThrowIfCancellationRequested();var old=LocalSnapshot.Read<FireRow>(path);
                var snapshot=old==null?new Snapshot<FireRow>(new(),"未取得",DateTimeOffset.Now,provider.Url):old with{Mode="更新失敗，保留舊資料",Rows=old.Rows.Select(r=>r with{Mode="更新失敗，保留舊資料"}).ToList()};
                return (snapshot,new SourceCoverage("消防",provider.County,NetworkMessage.For(ex)+(old==null?"；無資料":"；保留舊資料"),snapshot.Rows.Count,old?.Retrieved,provider.Url));
            }finally{gate.Release();}
        }));
        Coverage=results.Select(r=>r.Item2).Concat(CityCatalog.All.Where(c=>!Providers.Any(p=>p.County==c.Name)).Select(c=>new SourceCoverage("消防",c.Name,c.Code=="NewTaipei"?"尚未介接逐案 API；可至官方災訊 E 點通查閱":"尚未介接可驗證公開案件；不代表無火災",0,null,c.Code=="NewTaipei"?"https://e.ntpc.gov.tw/":""))).OrderBy(r=>r.County).ToList();
        return new(results.SelectMany(r=>r.snapshot.Rows).ToList(),"多縣市公開資料；來源狀態逐列保留",DateTimeOffset.Now,"各縣市消防局公開案件；詳見各列來源");
    }
}
public static class LocalSnapshot
{
    public static Snapshot<T>? Read<T>(string path){try{return JsonSerializer.Deserialize<Snapshot<T>>(File.ReadAllText(path));}catch(Exception ex) when(ex is IOException or UnauthorizedAccessException or JsonException){return null;}}
    public static void Save<T>(string path,Snapshot<T> value){
        try{Directory.CreateDirectory(Path.GetDirectoryName(path)!);File.WriteAllText(path+".tmp",JsonSerializer.Serialize(value,OpenDataService.JsonOptions));File.Move(path+".tmp",path,true);}
        catch(Exception ex) when(ex is IOException or UnauthorizedAccessException){}
    }
}
public static class NetworkMessage
{
    public static string For(Exception ex)=>ex switch{
        HttpRequestException h when h.StatusCode.HasValue=>$"HTTP {(int)h.StatusCode.Value}；請確認服務、授權或額度",
        HttpRequestException=>"連線或憑證驗證失敗",OperationCanceledException=>"連線逾時",JsonException or InvalidDataException=>"資料格式不符",_=>"讀取或解析失敗"};
}
