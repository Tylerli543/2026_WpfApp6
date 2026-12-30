using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;

namespace _2026_WpfApp6.Services;
public sealed class CountyBoundaries
{
    sealed record Area(string County, double[][][] Rings)
    {
        readonly double minX=Rings[0].Min(p=>p[0]),maxX=Rings[0].Max(p=>p[0]);
        readonly double minY=Rings[0].Min(p=>p[1]),maxY=Rings[0].Max(p=>p[1]);
        public bool Contains(double x,double y)
        {
            if(x<minX||x>maxX||y<minY||y>maxY)return false;
            bool inside=false;
            foreach(var ring in Rings)
            {
                // Even-odd ray casting handles interior holes as well as outer rings.
                var a=ring[^1];
                foreach(var b in ring)
                {
                    if((a[1]>y)!=(b[1]>y) && x<(b[0]-a[0])*(y-a[1])/(b[1]-a[1])+a[0])inside=!inside;
                    a=b;
                }
            }
            return inside;
        }
    }

    readonly List<Area> areas;
    public CountyBoundaries(string path) => areas=JsonSerializer.Deserialize<List<Area>>(File.ReadAllText(path))??new();
    public string? Find(double? longitude,double? latitude) =>
        longitude is double x && latitude is double y ? areas.FirstOrDefault(a=>a.Contains(x,y))?.County : null;
}
