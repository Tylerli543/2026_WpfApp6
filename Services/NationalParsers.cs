using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using _2026_WpfApp6.Models;
using static _2026_WpfApp6.Services.DataParser;
namespace _2026_WpfApp6.Services;
public static class NationalParsers
{
    public static List<JsonElement> RootArray(string json)
    {
        using var doc=JsonDocument.Parse(json);
        if(doc.RootElement.ValueKind!=JsonValueKind.Array)throw new InvalidDataException("來源資料格式已變更。");
        return doc.RootElement.EnumerateArray().Select(x=>x.Clone()).ToList();
    }
    public static List<ParkingRow> NewTaipei(List<JsonElement> metadata,List<JsonElement>? live,DateTimeOffset now,string note)
    {
        if(metadata.Any(r=>Text(r,"ID")==""||Text(r,"NAME")==""))throw new InvalidDataException("新北停車欄位不符。");
        var free=(live??new()).GroupBy(r=>Text(r,"ID")).ToDictionary(g=>g.Key,g=>g.First());
        return metadata.DistinctBy(r=>Text(r,"ID")).Select(r=>{
            var id=Text(r,"ID");free.TryGetValue(id,out var a);
            var p=TaiwanProjection.Tm2(Number(Text(r,"TW97X")),Number(Text(r,"TW97Y")));
            return new ParkingRow("NewTaipei:"+id,Text(r,"AREA"),Text(r,"NAME"),Number(Text(r,"TOTALCAR")),Number(Text(a,"AVAILABLECAR")),
                Text(r,"ADDRESS"),Text(r,"PAYEX"),Text(r,"SERVICETIME"),"",p.Longitude,p.Latitude,"新北市",
                "https://data.gov.tw/dataset/122955","新北官方 API 線上取得",now,note+"；來源未提供發布時間，取得時間不等於更新時間");
        }).ToList();
    }
    public static List<JsonElement> Array(string json,string name)
    {
        using var doc=JsonDocument.Parse(json);var items=Field(doc.RootElement,name);
        if(items.ValueKind!=JsonValueKind.Array)throw new InvalidDataException("來源資料格式已變更。");
        return items.EnumerateArray().Select(x=>x.Clone()).ToList();
    }
    public static List<ConstructionRow> Construction(string json,CountyBoundaries? boundaries=null)
    {
        var rows=Array(json,"result");
        if(rows.Any(r=>Text(r,"UID")==""||Text(r,"roadtype")==""))throw new InvalidDataException("警廣欄位不符。");
        return rows.Where(r=>Text(r,"roadtype")=="道路施工").Select(r=>{
            string area=Text(r,"areaNm"),road=Text(r,"road"),description=Text(r,"comment");
            var lon=Number(Text(r,"x1"),117.5,123);var lat=Number(Text(r,"y1"),21,27);
            var county=CityCatalog.CountyIn(area);string basis="來源地區";
            if(county=="縣市未提供"){
                county=boundaries?.Find(lon,lat)??"縣市未提供";
                basis=county=="縣市未提供"?"無法判定":"依通報點與簡化縣市界推估";
            }
            return new ConstructionRow(Text(r,"UID"),county,area,road,Text(r,"direction"),description,
                Text(r,"modDttm"),Text(r,"happendate")+" "+Text(r,"happentime"),Text(r,"srcdetail"),
                lon,lat,basis);
        }).DistinctBy(r=>r.Id).ToList();
    }
    public static List<ParkingRow> TdxParking(List<JsonElement> metadata,List<JsonElement>? live,City city,DateTimeOffset now,string note)
    {
        if(metadata.Any(r=>Text(r,"CarParkID")==""||Text(Field(r,"CarParkName"),"Zh_tw")==""))throw new InvalidDataException("停車場基本欄位不符。");
        if(live?.Any(r=>Text(r,"CarParkID")=="")==true)throw new InvalidDataException("停車動態欄位不符。");
        var available=(live??new()).GroupBy(r=>Text(r,"CarParkID")).ToDictionary(g=>g.Key,g=>g.OrderByDescending(r=>DataTime.Parse(Text(r,"DataCollectTime"))).First());
        return metadata.DistinctBy(r=>Text(r,"CarParkID")).Select(r=>{
            var id=Text(r,"CarParkID");available.TryGetValue(id,out var a);
            // TotalSpaces/AvailableSpaces may include motorcycles: use explicit private-car type only.
            var spaces=Items(Field(a,"Availabilities")).Where(x=>Text(x,"SpaceType")=="1").ToList();
            double? sum(string field)=>spaces.Count>0&&spaces.All(x=>Number(Text(x,field)).HasValue)?spaces.Sum(x=>Number(Text(x,field))!.Value):null;
            var position=Field(r,"CarParkPosition");
            string state=Text(a,"ServiceStatus");
            return new ParkingRow(city.Code+":"+id,Text(r,"TownName"),Text(Field(r,"CarParkName"),"Zh_tw"),sum("NumberOfSpaces"),
                state=="1"?sum("AvailableSpaces"):null,Text(r,"Address"),Text(r,"FareDescription"),"來源未提供，請確認現場",Text(a,"DataCollectTime"),
                Number(Text(position,"PositionLon"),117.5,123),Number(Text(position,"PositionLat"),21,27),city.Name,
                "https://data.gov.tw/dataset/161174","TDX 線上取得",now,
                note+(spaces.Count==0?"；未提供自小客車分類剩餘位":"")+(state!="1"?"；營業狀態非營業中或未知":""));
        }).ToList();
    }
}
