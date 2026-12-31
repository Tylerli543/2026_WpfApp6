using System;
using System.IO;
using System.Text.Json;

namespace _2026_WpfApp6.Services;
public sealed record MapViewport(double Longitude=120.2,double Latitude=24.1,int Zoom=6)
{
    public bool Valid => double.IsFinite(Longitude)&&double.IsFinite(Latitude)&&
        Longitude is >=-179.99 and <=179.99&&Latitude is >=-85 and <=85&&Zoom is >=5 and <=19;
}
public sealed record MapPreferences
{
    public int Version {get;init;}=1;
    public MapLayer Layer {get;init;}=MapLayer.Comparison;
    public bool Air {get;init;}=true;
    public bool Wind {get;init;}=true;
    public bool Fire {get;init;}=true;
    public int RadiusKm {get;init;}=ConstructionNearby.DefaultRadiusKm;
    public bool Construction {get;init;}
    public bool Traffic {get;init;}
    public bool Parking {get;init;}
    public string Region {get;init;}="全部";
    public bool SmokeOnly {get;init;}=true;
    public bool Streets {get;init;}=true;
    public MapViewport Viewport {get;init;}=new();
    public static bool ValidRegion(string? value)=>!string.IsNullOrWhiteSpace(value)&&value.Length<=80&&!System.Linq.Enumerable.Any(value,char.IsControl);
    public bool Valid => Version==1&&ConstructionNearby.ValidRadius(RadiusKm)&&Enum.IsDefined(Layer)&&Viewport is {Valid:true}&&
        ValidRegion(Region);
}
public sealed record MapPreferenceLoad(MapPreferences Settings,bool Restored,string? Error);
public sealed class MapPreferenceStore(string path)
{
    public MapPreferenceLoad Load()
    {
        try {
            if(new FileInfo(path).Length>16384)return new(new(),false,"地圖設定檔過大，已使用預設設定。");
            var settings=JsonSerializer.Deserialize<MapPreferences>(File.ReadAllText(path));
            return settings is {Valid:true}?new(settings,true,null):new(new(),false,"地圖設定格式不符，已使用預設設定。");
        } catch(Exception ex) when(ex is FileNotFoundException or DirectoryNotFoundException){return new(new(),false,null);}
        catch(Exception ex) when(ex is IOException or UnauthorizedAccessException or JsonException){return new(new(),false,"無法讀取地圖設定，已使用預設設定。");}
    }
    public void Save(MapPreferences settings)
    {
        if(!settings.Valid)throw new ArgumentException("無效的地圖設定。",nameof(settings));
        string temporary=path+"."+Guid.NewGuid().ToString("N")+".tmp";
        try {
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
            File.WriteAllText(temporary,JsonSerializer.Serialize(settings,new JsonSerializerOptions{WriteIndented=true,IgnoreReadOnlyProperties=true}));
            File.Move(temporary,path,true);
        } finally {
            try{File.Delete(temporary);}catch(Exception ex) when(ex is IOException or UnauthorizedAccessException){}
        }
    }
}
