using System;
namespace _2026_WpfApp6.Services;
public static class WindDisplay
{
    static readonly string[] Names={"北","北北東","東北","東北東","東","東南東","東南","南南東","南","南南西","西南","西南西","西","西北西","西北","北北西"};
    public static string Direction(double? direction) => direction is >=0 and <=360
        ? $"{Names[(int)Math.Floor((direction.Value+11.25)/22.5)%16]}風（來向 {MapData.N(direction)}°）" : "風向未知";
    public static (double X,double Y)? Arrow(double? direction,double? speed)
    {
        if(direction is not (>=0 and <=360)||speed is not (>0 and <=150))return null;
        double radians=direction.Value*Math.PI/180;
        // Wind direction is FROM; the on-screen arrow points TO (screen y grows downward).
        return (-Math.Sin(radians),Math.Cos(radians));
    }
}
