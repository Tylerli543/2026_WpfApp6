using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using System.Xml.Linq;
using _2026_WpfApp6.Models;
using static _2026_WpfApp6.Services.DataParser;

namespace _2026_WpfApp6.Services;

public static class LocalParkingApi
{
    public static string? Source(string code)=>code switch {
        "Taipei"=>"https://data.gov.tw/dataset/128435","Taoyuan"=>"https://data.gov.tw/dataset/25940",
        "Taichung"=>"https://data.gov.tw/dataset/83931","Hsinchu"=>"https://data.gov.tw/dataset/129136",_=>null};
    const string TaipeiBase="https://tcgbusfs.blob.core.windows.net/blobtcmsv/TCMSV_";
    public static async Task<List<ParkingRow>> Load(HttpClient http,City city,CancellationToken ct)
    {
        string note="市府路外停車資料";string? dynamic=null;
        string url=city.Code switch {
            "Taipei"=>TaipeiBase+"alldesc.xml",
            "Taoyuan"=>"https://opendata.tycg.gov.tw/api/dataset/f4cc0b12-86ac-40f9-8745-885bddc18f79/resource/0daad6e6-0632-44f5-bd25-5e1de1e9146f/download",
            "Taichung"=>"https://motoretag.taichung.gov.tw/DataAPI/api/ParkingAPIV2/Opendata",
            "Hsinchu"=>"https://hisparkweb.hccg.gov.tw/OpenData/GetParkInfo",_=>throw new ArgumentException(nameof(city))};
        string data=await http.GetStringAsync(url,ct);
        if(city.Code=="Taipei"){
            try{dynamic=await http.GetStringAsync(TaipeiBase+"allavailable.xml",ct);}
            catch(Exception ex) when(ex is HttpRequestException or OperationCanceledException){
                ct.ThrowIfCancellationRequested();note+="；空位端點"+NetworkMessage.For(ex);
            }
        }
        return Parse(city,data,dynamic,DateTimeOffset.Now,note);
    }

    public static List<ParkingRow> Parse(City city,string data,string? live,DateTimeOffset now,string note)
    {
        var result=new List<ParkingRow>();
        void Add(string id,string district,string name,string capacity,string free,string address,string fee,string hours,
            string time,double? lon,double? lat,string reason){
            if(id==""||name=="")throw new InvalidDataException("地方停車來源缺少場站代碼或名稱。");
            result.Add(new(city.Code+":local:"+id,district,name,Number(capacity),Number(free),address,fee,hours,time,
                lon,lat,city.Name,Source(city.Code)!,city.Name+"官方 API",now,note+"；"+reason));
        }
        if(city.Code is "Taipei" or "Taoyuan"){
            var root=XElement.Parse(data);
            if(city.Code=="Taipei"){
                var dynamicRoot=live==null?null:XElement.Parse(live);
                if(root.Name!="DATA"||dynamicRoot!=null&&dynamicRoot.Name!="DATA")throw new InvalidDataException("臺北停車欄位不符");
                var free=(dynamicRoot?.Elements("PARK")??Enumerable.Empty<XElement>()).ToLookup(x=>(string?)x.Element("ID"));
                string stamp=(string?)dynamicRoot?.Element("UPDATETIME")??"";
                if(DateTimeOffset.TryParseExact(stamp.Replace(" CST "," +08:00 "),"ddd MMM d HH:mm:ss zzz yyyy",CultureInfo.InvariantCulture,DateTimeStyles.AllowWhiteSpaces,out var parsed))stamp=parsed.ToString("o");
                foreach(var x in root.Elements("PARK")){
                    string V(string k)=>(string?)x.Element(k)??"";
                    var point=TaiwanProjection.Tm2(Number(V("TW97X")),Number(V("TW97Y")));
                    var count=(string?)free[V("ID")].FirstOrDefault()?.Element("AVAILABLECAR")??"";
                    Add(V("ID"),V("AREA"),V("NAME"),V("TOTALCAR"),count,V("ADDRESS"),V("PAYEX"),V("SERVICETIME"),stamp,
                        point.Longitude,point.Latitude, Number(count)==null?"動態未配對或未回報有效格數":"依場站 ID 配對基本檔與動態檔");
                }
            }else{
                foreach(var x in root.Elements("parkingLot")){
                    string V(string k)=>(string?)x.Element(k)??"";
                    Add(V("parkId"),V("areaName"),V("parkName"),V("totalSpace"),V("surplusSpace"),V("address"),V("payGuide"),"",
                        (string?)root.Attribute("updatetime")??"",Number(V("wgsY"),117.5,123),Number(V("wgsX"),21,27),"採用小型車剩餘位");
                }
            }
        }else{
            foreach(var x in NationalParsers.RootArray(data)){
                string V(string k)=>Text(x,k);
                if(city.Code=="Taichung"){
                    string name=V("Position"),district=name.Split('-')[0];
                    string light=V("AvailableCarRGB") switch {"R"=>"紅","Y"=>"黃","G"=>"綠","B"=>"B（原始代碼）",_=>"未知"};
                    Add(V("ID"),district.EndsWith("區")?district:"",name,V("TotalCar"),"","","","","",
                        Number(V("Lng"),117.5,123),Number(V("Lat"),21,27),"汽車滿車率燈號："+light+"；未發布精確空位格數及時間");
                }else if(city.Code=="Hsinchu"){
                    string name=V("PARKINGNAME"),address=V("ADDRESS");
                    if(name.Contains("路邊"))continue;
                    string district=new[]{"東區","北區","香山區"}.FirstOrDefault(address.Contains)??"";
                    Add(V("PARKNO"),district,name,V("TOTALQUANTITY"),V("FREEQUANTITY"),address,V("WEEKDAYS")+"／"+V("HOLIDAY"),V("BUSINESSHOURS"),
                        V("UPDATETIME"),Number(V("LONGITUDE"),117.5,123),Number(V("LATITUDE"),21,27),"採用汽車欄位，特殊車種另計");
                }
            }
        }
        if(result.Count==0)throw new InvalidDataException("地方停車資料未提供可識別的場站。");
        return result.DistinctBy(r=>r.Id).ToList();
    }
}
