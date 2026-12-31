using _2026_WpfApp6.Models;
using _2026_WpfApp6.Services;

static class Ver15Tests
{
    public static void Run(Action<bool,string> check,string output)
    {
        var now=DateTimeOffset.Now;
        var site=new MapMarker("site","臺北市","工程",1,"筆",121,24,"","工程","#ffffff","工地","線上",now,Layer:MapLayer.Construction);
        MapMarker At(string id,MapLayer layer,double distance)=>site with{Id=id,Layer=layer,Latitude=24+distance/ConstructionNearby.EarthRadiusKm*180/Math.PI};
        var markers=new[]{At("park-5",MapLayer.Parking,5),At("vd-0",MapLayer.Traffic,0),At("park-1",MapLayer.Parking,1),
            At("vd-edge",MapLayer.Traffic,3),At("over",MapLayer.Parking,5.002),site with{Id="no-gps",Layer=MapLayer.Parking,Latitude=null},At("other-site",MapLayer.Construction,0.1)};
        foreach(int radius in new[]{1,3,5}){
            var selected=ConstructionNearby.Filter(site,markers,radius);
            check(selected.Count==(radius==1?3:radius==3?4:5)&&selected.First().Id=="site"&&selected.All(x=>x.ConstructionId=="site"),"Inclusive radius and anchor "+radius);
            var lots=selected.Where(x=>x.Layer==MapLayer.Parking).ToList();
            check(lots[0].Id=="park-1" && lots.All(x=>x.DistanceKm<=radius+1e-9) && !selected.Any(x=>x.Id is "over" or "no-gps" or "other-site"),"Sorted located lots only "+radius);
        }
        check(ConstructionNearby.Filter(site,Array.Empty<MapMarker>(),1).Single().DistanceKm==0,"No results retains only work anchor");
        check(Math.Abs(ConstructionNearby.DistanceKm(121,24,121.01,24)-1.016)<0.002,"Longitude distance accounts for latitude");
        check(!ConstructionNearby.ValidRadius(2),"Reject unsupported nearby radius");
        var store=new MapPreferenceStore(Path.Combine(output,"ver15-radius.json"));
        store.Save(new MapPreferences{RadiusKm=5});check(store.Load().Settings.RadiusKm==5 && !new MapPreferences{RadiusKm=7}.Valid,"Radius preference validation and reload");
        var taipei=CityCatalog.All.Single(x=>x.Code=="Taipei");
        string meta="<DATA><PARK><ID>001</ID><NAME>A</NAME><TW97X>302800</TW97X><TW97Y>2771988</TW97Y></PARK><PARK><ID>002</ID><NAME>B</NAME></PARK></DATA>";
        string live="<DATA><UPDATETIME>Thu Dec 31 07:25:00 CST 2026</UPDATETIME><PARK><ID>002</ID><AVAILABLECAR>-9</AVAILABLECAR></PARK><PARK><ID>001</ID><AVAILABLECAR>0</AVAILABLECAR></PARK></DATA>";
        var tp=LocalParkingApi.Parse(taipei,meta,live,now,"test");
        check(tp[0].Available==0 && tp[0].Longitude is >121 and <122 && tp[1].Available==null && tp[0].Published.Contains("+08:00"),"Taipei static/live ID join, projection, local time and sentinel");
        check(LocalParkingApi.Parse(taipei,meta,null,now,"無動態").All(x=>x.Available==null),"Static-only Taipei remains usable");
        var tc=LocalParkingApi.Parse(CityCatalog.All.Single(x=>x.Code=="Taichung"),"""[{"ID":"01","Position":"西區-範例","Lng":120.66,"Lat":24.13,"TotalCar":15,"AvailableCarRGB":"R"}]""",null,now,"測試").Single();
        check(tc.Available==null && tc.Capacity==15 && tc.AvailabilityNote.Contains("紅"),"Taichung occupancy light retains unknown count");
        var ty=LocalParkingApi.Parse(CityCatalog.All.Single(x=>x.Code=="Taoyuan"),"<parkingLots><parkingLot><parkId>p</parkId><parkName>場</parkName><wgsY>121.3</wgsY><wgsX>24.95</wgsX><surplusSpace>4</surplusSpace></parkingLot></parkingLots>",null,now,"").Single();
        check(ty.Longitude==121.3&&ty.Latitude==24.95&&ty.Available==4,"Taoyuan uses published axis order");
        var h=LocalParkingApi.Parse(CityCatalog.All.Single(x=>x.Code=="Hsinchu"),"""[{"PARKNO":"1","PARKINGNAME":"停車場","FREEQUANTITY":7,"FREEQUANTITYMOT":55,"LATITUDE":24.8,"LONGITUDE":120.9}]""",null,now,"").Single();
        check(h.Available==7,"Hsinchu uses car count independently of motorcycle spaces");
        var basic=new List<ParkingRow>{new("Taipei:X","","場",null,null,"","","","",null,null,"臺北市")};
        var hours=TdxParkingDetails.Apply(basic,taipei,"ParkingServiceTime",NationalParsers.RootArray("""[{"CarParkID":"X","OpeningHours":[{"StartTime":"07:00","EndTime":"19:00","ServiceDay":{"Monday":1,"Sunday":0}}]}]"""));
        check(hours[0].Hours.Contains("一 07:00–19:00"),"TDX separate opening-hours schedule");
        var enriched=TdxParkingDetails.Apply(hours,taipei,"ParkingSpace",NationalParsers.RootArray("""[{"CarParkID":"X","TotalSpaces":99,"Spaces":[{"SpaceType":1,"NumberOfSpaces":8},{"SpaceType":2,"NumberOfSpaces":91}]}]"""));
        check(enriched[0].Capacity==8&&enriched[0].Available==null,"TDX private-car capacity never creates availability");
        var fees=TdxParkingDetails.Apply(enriched,taipei,"ParkingRate",NationalParsers.RootArray("""[{"CarParkID":"X","Description":"每時 30 元"}]"""));
        check(fees[0].Fee=="每時 30 元","TDX dedicated rate description");
        var plan=TdxParkingDetails.Apply(basic,taipei,"ParkingRate",NationalParsers.RootArray("""[{"CarParkID":"X","HourlyRates":[{"RateName":"夜間","RateDescription":"22 至 6 時每小時 20 元"}]}]"""));
        check(plan[0].Fee.Contains("夜間 22 至 6 時每小時 20 元"),"TDX preserves a named fee plan with published conditions");
        var entrances=TdxParkingDetails.Apply(fees,taipei,"ParkingEntranceExit",NationalParsers.RootArray("""[{"CarParkID":"X","Entrances":[{"Position":{"PositionLon":121.5,"PositionLat":25.1}}]}]"""));
        check(entrances[0].Longitude==121.5&&entrances[0].AvailabilityNote.Contains("入口"),"Missing location supplemented with official entrance");
        check(TdxParkingDetails.Needed(CityCatalog.All.Single(c=>c.Code=="PenghuCounty"),basic).SequenceEqual(new[]{"ParkingSpace"}),"Request only endpoints supporting the county");
        string vd="<VDList><VD><VDID>A</VDID><RoadName>市區路</RoadName><PositionLon>121.3</PositionLon><PositionLat>25</PositionLat></VD></VDList>";
        string Lane(string type,int volume,string time)=>$"<VDLive><VDID>A</VDID><LinkID>B</LinkID><LaneID>1</LaneID><VehicleType>{type}</VehicleType><Volume>{volume}</Volume><LaneSpeed>20</LaneSpeed><Status>0</Status><DataCollectTime>{time}</DataCollectTime></VDLive>";
        var row=MunicipalTraffic.Parse("<VDLiveList>"+Lane("M",3,"2026/01/01 12:00")+Lane("S",2,"2026/01/01 12:00")+Lane("M",99,"2026/01/01 11:59")+"</VDLiveList>",vd).Single();
        check(row.Volume==5&&row.Speed==20&&row.Road=="市區路"&&row.Source==MunicipalTraffic.Source,"Municipal detector joins newest sample per link and distinct lane/type");
    }
}
