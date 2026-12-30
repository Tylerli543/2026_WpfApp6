using System;
using System.Collections.Generic;
using System.Linq;

namespace _2026_WpfApp6.Services;
public static class MapComparison
{
    public static readonly MapLayer[] Layers={MapLayer.Air,MapLayer.Wind,MapLayer.Fire};
    public static string Region(MapMarker row)=>row.Layer==MapLayer.Fire?(row.County==""?"臺南市":row.County):row.Group;
    public static List<MapMarker> Combine(IEnumerable<MapMarker> rows,IEnumerable<MapLayer> enabled)=>
        rows.Where(r=>Layers.Contains(r.Layer)&&enabled.Contains(r.Layer)).ToList();
    public static List<MapMarker> Filter(IEnumerable<MapMarker> rows,string region,string search)=>rows.Where(r=>
        (region=="全部"||Region(r)==region)&&
        (r.Name+" "+r.Id+" "+r.Group+" "+r.Details).Contains(search.Trim(),StringComparison.OrdinalIgnoreCase)).ToList();
    public static (double X,double Y) Offset(MapMarker row,bool comparison)=>
        comparison&&row.Layer==MapLayer.Wind?(18,-18):(0,0);
}
