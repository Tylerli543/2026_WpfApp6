using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml.Linq;
using _2026_WpfApp6.Models;
using static _2026_WpfApp6.Services.DataParser;

namespace _2026_WpfApp6.Services;

public static class MunicipalTraffic
{
    public const string Source="https://data.gov.tw/dataset/139406";
    public const string MetadataUrl="https://opendata.tycg.gov.tw/api/dataset/eee1cc30-aa46-4420-b099-5cd51fc0f1a4/resource/4cdc358d-dd7b-4087-83c5-46e4f3323036/download";
    public const string LiveUrl="https://opendata.tycg.gov.tw/api/dataset/6449c1a9-f99b-4c66-8498-062e159641d6/resource/c7ea1c3a-05ab-4ddd-b601-07d74f10f5b7/download";

    public static List<TrafficRow> Parse(string live,string metadata)
    {
        static string FieldValue(XElement? x,string key)=>(string?)x?.Element(key)??"";
        var meta=XElement.Parse(metadata).Elements("VD").ToLookup(x=>FieldValue(x,"VDID"));
        var groups=XElement.Parse(live).Elements("VDLive").GroupBy(x=>(Id:FieldValue(x,"VDID"),Link:FieldValue(x,"LinkID")));
        var result=new List<TrafficRow>();
        foreach(var group in groups){
            if(group.Key.Id=="")throw new InvalidDataException("桃園車流缺少設備代碼");
            var info=meta[group.Key.Id].FirstOrDefault();
            var sample=group.GroupBy(x=>FieldValue(x,"DataCollectTime")).OrderByDescending(g=>DataTime.Parse(g.Key)).First();
            var rows=sample.DistinctBy(x=>(FieldValue(x,"LaneID"),FieldValue(x,"VehicleType"))).ToList();
            bool valid=rows.All(x=>FieldValue(x,"Status")=="0");
            var volumes=rows.Select(x=>Number(FieldValue(x,"Volume"))).ToList();
            var speeds=rows.GroupBy(x=>FieldValue(x,"LaneID")).Select(g=>g.Select(x=>Number(FieldValue(x,"LaneSpeed"))).FirstOrDefault(s=>s.HasValue)).Where(s=>s.HasValue).ToList();
            result.Add(new("Taoyuan:"+group.Key.Id+":"+group.Key.Link,FieldValue(info,"RoadName"),"","",
                valid&&volumes.All(v=>v!=null)?volumes.Sum(v=>v!.Value):null,valid&&speeds.Count>0?speeds.Average():null,
                sample.Key,valid?"正常":"偵測器異常",Number(FieldValue(info,"PositionLon"),117.5,123),Number(FieldValue(info,"PositionLat"),21,27),Source));
        }
        if(result.Count==0||!meta.Any())throw new InvalidDataException("桃園車流欄位不符");
        return result;
    }
}
