using System;
using System.Globalization;

namespace _2026_WpfApp6.Services;
public static class ParkingNavigation
{
    // Government coordinates are longitude/latitude; Google destination is latitude,longitude.
    public static Uri? Destination(double? longitude,double? latitude)
    {
        if(longitude is not (>=117.5 and <=123) || latitude is not (>=21 and <=27)) return null;
        string point=latitude.Value.ToString("0.######",CultureInfo.InvariantCulture)+","+
            longitude.Value.ToString("0.######",CultureInfo.InvariantCulture);
        return new Uri("https://www.google.com/maps/dir/?api=1&destination="+
            Uri.EscapeDataString(point)+"&travelmode=driving&dir_action=navigate");
    }
}
