using System;
using System.Collections.Generic;
using System.Linq;

namespace _2026_WpfApp6.Services;
public static class MapComparison
{
    public static readonly MapLayer[] Layers={MapLayer.Air,MapLayer.Wind,MapLayer.Fire,MapLayer.Construction,MapLayer.Traffic,MapLayer.Parking};
    public static string Region(MapMarker row)=>row.Layer switch {
        MapLayer.Fire => row.County==""?"臺南市":row.County,
        MapLayer.Traffic or MapLayer.Parking => row.County==""?"縣市未提供":row.County,
        _ => row.Group
    };
    public static List<MapMarker> Combine(IEnumerable<MapLayer> enabled,Func<MapLayer,IEnumerable<MapMarker>> loadLayer)=>
        Layers.Where(enabled.Contains).SelectMany(loadLayer).ToList();
    public static List<MapMarker> Filter(IEnumerable<MapMarker> rows,string region,string search)=>rows.Where(r=>
        (region=="全部"||Region(r)==region)&&
        (r.Name+" "+r.Id+" "+r.Group+" "+r.Details).Contains(search.Trim(),StringComparison.OrdinalIgnoreCase)).ToList();
    public static (double X,double Y) Offset(MapMarker row,bool comparison)=>
        comparison&&row.Layer==MapLayer.Wind?(18,-18):(0,0);
}
