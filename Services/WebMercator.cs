using System;
namespace _2026_WpfApp6.Services;
// EPSG:3857 slippy-map pixels. Both tile placement and government markers use this transform.
public static class WebMercator
{
    public const int TileSize = 256;
    public static double WorldSize(int zoom) => TileSize * Math.Pow(2,zoom);
    public static (double X,double Y) Project(double longitude,double latitude,int zoom) {
        double lat=Math.Clamp(latitude,-85.05112878,85.05112878)*Math.PI/180;
        double size=WorldSize(zoom);
        return ((longitude+180)/360*size,(1-Math.Log(Math.Tan(lat)+1/Math.Cos(lat))/Math.PI)/2*size);
    }
    public static (double Longitude,double Latitude) Unproject(double x,double y,int zoom) {
        double size=WorldSize(zoom);
        return (x/size*360-180,Math.Atan(Math.Sinh(Math.PI*(1-2*y/size)))*180/Math.PI);
    }
}
