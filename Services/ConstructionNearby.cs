using System;
using System.Collections.Generic;
using System.Linq;

namespace _2026_WpfApp6.Services;

public static class ConstructionNearby
{
    public const int DefaultRadiusKm=3;
    public const double EarthRadiusKm=6371.0088;
    public static bool ValidRadius(int km)=>km is 1 or 3 or 5;

    public static double DistanceKm(double lon1,double lat1,double lon2,double lat2)
    {
        const double rad=Math.PI/180;
        double dLat=Math.Sin((lat2-lat1)*rad/2), dLon=Math.Sin((lon2-lon1)*rad/2);
        double a=dLat*dLat+Math.Cos(lat1*rad)*Math.Cos(lat2*rad)*dLon*dLon;
        return 2*EarthRadiusKm*Math.Asin(Math.Sqrt(Math.Clamp(a,0,1)));
    }

    public static List<MapMarker> Filter(MapMarker site,IEnumerable<MapMarker> candidates,int km)
    {
        if(site.Layer!=MapLayer.Construction||!site.Located||!ValidRadius(km))
            throw new ArgumentException("請選擇有座標的施工通報與有效半徑。");
        var result=new List<MapMarker>{site with {DistanceKm=0,ConstructionId=site.Id}};
        var eligible=candidates.Where(r=>r.Located && r.Layer is MapLayer.Parking or MapLayer.Traffic)
            .Select(r=>(row:r,distance:DistanceKm(site.Longitude!.Value,site.Latitude!.Value,r.Longitude!.Value,r.Latitude!.Value)))
            .Where(x=>x.distance<=km+1e-9)
            .OrderBy(x=>x.row.Layer==MapLayer.Parking?0:1).ThenBy(x=>x.distance).ThenBy(x=>x.row.Id,StringComparer.Ordinal);
        foreach(var x in eligible)
            result.Add(x.row with {DistanceKm=x.distance,ConstructionId=site.Id,
                Details=$"距工區 {x.distance:0.00} 公里（直線）\n"+x.row.Details});
        return result;
    }
}
