using System;
using System.IO;
using System.Linq;
using System.Windows.Threading;
using _2026_WpfApp6.Services;

namespace _2026_WpfApp6;
public partial class MainWindow
{
    readonly string? mapPreferencesOverride;
    readonly bool skipInitialRefresh;
    MapPreferenceStore mapPreferenceStore=null!;
    readonly DispatcherTimer mapSaveTimer=new(){Interval=TimeSpan.FromMilliseconds(500)};
    string mapRegion="全部";
    MapPreferences? lastSavedMap;
    bool mapPersistenceReady;
    void InitializeMapPersistence()
    {
        string path=mapPreferencesOverride??(Environment.GetCommandLineArgs().Contains("--capture-report")
            ?Path.Combine(Directory.GetCurrentDirectory(),"tmp","capture-map-ver12.json")
            :Path.Combine(OpenDataService.LocalFolder,"map-settings.json"));
        mapPreferenceStore=new(path);
        var loaded=mapPreferencesOverride==null&&Environment.GetCommandLineArgs().Contains("--capture-report")
            ?new MapPreferenceLoad(new(),false,null):mapPreferenceStore.Load();
        var settings=loaded.Settings;
        MapLayerChoice.SelectedIndex=(int)settings.Layer;
        OverlayAir.IsChecked=settings.Air;OverlayWind.IsChecked=settings.Wind;OverlayFire.IsChecked=settings.Fire;
        OverlayConstruction.IsChecked=settings.Construction;OverlayTraffic.IsChecked=settings.Traffic;OverlayParking.IsChecked=settings.Parking;
        RadiusChoice.SelectedItem=settings.RadiusKm;
        mapRegion=settings.Region;MapFireSmokeOnly.IsChecked=settings.SmokeOnly;
        StreetToggle.IsChecked=settings.Streets;MapView.StreetsEnabled=settings.Streets;
        MapView.RestoreViewport(settings.Viewport);
        // Do not overwrite an unreadable file just because the map was loaded or resized.
        // A real user change can replace it; keep the explanation visible until then.
        lastSavedMap=settings;
        MapPreferenceStatus.Text=loaded.Error??(loaded.Restored?"地圖設定已還原 · 調整後自動儲存":"地圖設定會自動儲存，下次開啟時還原。");
        mapSaveTimer.Tick+=(_,_)=>SaveMapPreferences();
        MapView.ViewportChanged+=QueueMapSave;
        mapPersistenceReady=true;
        Closed+=(_,_)=>{mapSaveTimer.Stop();SaveMapPreferences();mapPersistenceReady=false;};
    }
    MapPreferences CurrentMapPreferences()=>new(){Layer=ActiveLayer,Air=OverlayAir.IsChecked==true,
        Wind=OverlayWind.IsChecked==true,Fire=OverlayFire.IsChecked==true,Region=mapRegion,RadiusKm=NearbyRadius,
        Construction=OverlayConstruction.IsChecked==true,Traffic=OverlayTraffic.IsChecked==true,Parking=OverlayParking.IsChecked==true,
        SmokeOnly=MapFireSmokeOnly.IsChecked==true,Streets=StreetToggle.IsChecked==true,Viewport=MapView.Viewport};
    void QueueMapSave()
    {
        if(!mapPersistenceReady||mapUpdating)return;
        mapSaveTimer.Stop();mapSaveTimer.Start();
    }
    void SaveMapPreferences()
    {
        mapSaveTimer.Stop();if(!mapPersistenceReady)return;
        var settings=CurrentMapPreferences();if(settings==lastSavedMap)return;
        try {mapPreferenceStore.Save(settings);lastSavedMap=settings;MapPreferenceStatus.Text="地圖設定已儲存 · 下次開啟時還原";}
        catch(Exception ex) when(ex is IOException or UnauthorizedAccessException){MapPreferenceStatus.Text="地圖設定無法儲存；本次調整仍生效，下次開啟可能無法還原。";}
    }
}
