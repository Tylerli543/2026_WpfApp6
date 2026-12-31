using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using _2026_WpfApp6.Models;
using static _2026_WpfApp6.Services.DataParser;

namespace _2026_WpfApp6.Services;

public static class TdxParkingDetails
{
    public static IEnumerable<string> Needed(City city,List<ParkingRow> rows)
    {
        if(rows.Any(r=>r.Capacity==null))yield return "ParkingSpace";
        // TDX publishes a different city enumeration for these three detail endpoints.
        if(city.Code is "ChanghuaCounty" or "YilanCounty" or "PenghuCounty")yield break;
        if(rows.Any(r=>string.IsNullOrWhiteSpace(r.Hours)))yield return "ParkingServiceTime";
        if(rows.Any(r=>string.IsNullOrWhiteSpace(r.Fee)))yield return "ParkingRate";
        if(rows.Any(r=>r.Longitude==null||r.Latitude==null))yield return "ParkingEntranceExit";
    }
    static string Hours(JsonElement record)
    {
        string[] keys={"Monday","Tuesday","Wednesday","Thursday","Friday","Saturday","Sunday","NationalHolidays"};
        string[] names={"一","二","三","四","五","六","日","國定假日"};
        return string.Join("；",Items(Field(record,"OpeningHours")).Select(x=>{
            var day=Field(x,"ServiceDay");
            string days=string.Join("、",names.Where((_,i)=>Text(day,keys[i])=="1"));
            string start=Text(x,"StartTime"),end=Text(x,"EndTime");
            return string.Join(" ",new[]{Text(x,"Description"),days,start!=""&&end!=""?start+"–"+end:""}.Where(t=>t!=""));
        }).Where(t=>t!="").Distinct());
    }
    static string Fee(JsonElement record)
    {
        string summary=Text(record,"Description");
        if(!string.IsNullOrWhiteSpace(summary))return summary;
        string[] plans={"FreeRates","FlatRates","HourlyRates","ProgressiveRates","BandRates","RentRates"};
        var descriptions=plans.SelectMany(plan=>Items(Field(record,plan)))
            .Where(rate=>!string.IsNullOrWhiteSpace(Text(rate,"RateDescription")))
            .Select(rate=>string.Join(" ",new[]{Text(rate,"RateName"),Text(rate,"RateDescription")}.Where(s=>s!="")));
        return string.Join("；",descriptions.Distinct());
    }
    public static List<ParkingRow> Apply(List<ParkingRow> rows,City city,string kind,IEnumerable<JsonElement> details)
    {
        var map=details.ToLookup(r=>city.Code+":"+Text(r,"CarParkID"));
        return rows.Select(row=>{
            var record=map[row.Id].FirstOrDefault();
            if(record.ValueKind!=JsonValueKind.Object)return row;
            switch(kind){
                case "ParkingSpace" when row.Capacity==null:
                    var counts=Items(Field(record,"Spaces")).Where(s=>Text(s,"SpaceType")=="1").Select(s=>Number(Text(s,"NumberOfSpaces"))).ToList();
                    if(counts.Count>0&&counts.All(n=>n.HasValue))return row with{Capacity=counts.Sum(n=>n!.Value)};
                    break;
                case "ParkingServiceTime" when string.IsNullOrWhiteSpace(row.Hours):
                    return row with{Hours=Hours(record)};
                case "ParkingRate" when string.IsNullOrWhiteSpace(row.Fee):
                    return row with{Fee=Fee(record)};
                case "ParkingEntranceExit" when row.Longitude==null||row.Latitude==null:
                    foreach(var entry in Items(Field(record,"Entrances")).Concat(Items(Field(record,"EntranceExits")))){
                        var position=Field(entry,"Position");
                        var lon=Number(Text(position,"PositionLon"),117.5,123);
                        var lat=Number(Text(position,"PositionLat"),21,27);
                        if(lon!=null&&lat!=null)return row with{Longitude=lon,Latitude=lat,AvailabilityNote=row.AvailabilityNote+"；定位採官方入口座標"};
                    }
                    break;
            }
            return row;
        }).ToList();
    }
}
