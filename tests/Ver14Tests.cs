using _2026_WpfApp6.Models;
using _2026_WpfApp6.Services;

static class Ver14Tests
{
    public static void Run(Action<bool,string> check,string root,string output)
    {
        var all=new[]{MapLayer.Air,MapLayer.Wind,MapLayer.Fire,MapLayer.Construction,MapLayer.Traffic,MapLayer.Parking};
        check(MapComparison.Layers.SequenceEqual(all),"Six independent environment and mobility layer choices");
        var now=DateTimeOffset.Now;
        var bounds=new CountyBoundaries(Path.Combine(root,"Assets","taiwan-county-areas.json"));
        var roads=MapData.Traffic(new(new(){new("VD","國道1號","北","示例",40,68,now.ToString("o"),"正常",121.5654,25.033),
            new("NO-GPS","國道1號","南","示例",3,null,"","未知")},"車流快照",now,"交通來源"),bounds);
        var lots=MapData.Parking(new(new(){new("P","信義區","測試場",50,0,"地址","","","",121.56,25.03,"臺北市")},"停車快照",now,"停車來源"));
        var sites=MapData.Construction(new(new(){new("C","臺北市","臺北市","工區","南","通報","","","",121.564,25.034)},"施工快照",now,"施工來源"));
        var traffic=roads[0];
        var markers=new[]{traffic with {Layer=MapLayer.Air,Id="air:test",Group="臺北市"},
            traffic with {Layer=MapLayer.Wind,Id="wind:test",Group="臺北市"},
            traffic with {Layer=MapLayer.Fire,Id="fire:test",Approximate=true},sites[0],traffic,lots[0]};
        for(int mask=0;mask<(1<<all.Length);mask++){
            var enabled=all.Where((layer,index)=>(mask&(1<<index))!=0).ToList();
            var requested=new List<MapLayer>();
            var result=MapComparison.Combine(enabled,layer=>{
                requested.Add(layer);
                return markers.Where(marker=>marker.Layer==layer);
            });
            check(requested.SequenceEqual(enabled)&&result.Select(r=>r.Layer).SequenceEqual(enabled),"Build only visible layers for six-checkbox mask "+mask);
        }
        check(traffic.Group=="國道1號" && MapComparison.Region(traffic)=="臺北市","Detector keeps road group while overlay uses geographic county");
        check(MapComparison.Region(roads[1])=="縣市未提供" && !roads[1].Located,"Unlocated traffic is retained without inventing county");
        var nearby=sites.Concat(roads).Concat(lots).ToList();
        check(sites[0].County=="臺北市" && MapComparison.Filter(nearby,"臺北市","").Count==3 && MapComparison.Filter(nearby,"臺北市","信義").Single().Id==lots[0].Id,
            "Cross-layer county includes lot district and freeway detector");
        check(MapComparison.Filter(nearby,"全部","").Count==4 && MapComparison.Filter(nearby,"縣市未提供","").Single()==roads[1],
            "All-region and unknown-county filters keep missing coordinates accessible");
        var storePath=Path.Combine(output,"ver14-map-settings.json");
        File.WriteAllText(storePath,"""{"Version":1,"Air":false,"Wind":true,"Fire":false,"Region":"臺南市","Viewport":{"Longitude":120.2,"Latitude":23,"Zoom":14}}""");
        var store=new MapPreferenceStore(storePath);
        var old=store.Load();
        check(old.Restored && !old.Settings.Air && old.Settings.Wind && !old.Settings.Fire && !old.Settings.Parking &&
            !old.Settings.Traffic && !old.Settings.Construction && old.Settings.Region=="臺南市" && old.Settings.Viewport.Zoom==14,
            "Existing ver13 file restores original choices and leaves new layers off");
        var wanted=old.Settings with {Parking=true,Construction=true,Traffic=true};
        store.Save(wanted);
        check(new MapPreferenceStore(storePath).Load().Settings==wanted,"Three new overlay choices survive restart");
    }
}
