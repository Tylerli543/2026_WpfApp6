using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Threading;
using _2026_WpfApp6.Services;

namespace _2026_WpfApp6;
public partial class MainWindow
{
    async Task CaptureVer12Persistence(string folder)
    {
        string path=Path.Combine(Directory.GetCurrentDirectory(),"tmp","map-restart-"+Guid.NewGuid().ToString("N"),"map-settings.json");
        MainWindow Open(bool data){
            var window=new MainWindow(path,true){Width=1440,Height=960,ShowActivated=false};
            if(data)CopyData(window);
            window.Tabs.SelectedIndex=4;window.Show();window.UpdateLayout();return window;
        }
        void CopyData(MainWindow window){
            window.air=air;window.weather=weather;window.traffic=traffic;window.parking=parking;window.fire=fire;window.construction=construction;
            window.AirStatus.Text=AirStatus.Text;window.WeatherStatus.Text=WeatherStatus.Text;
            window.TrafficStatus.Text=TrafficStatus.Text;window.ParkingStatus.Text=ParkingStatus.Text;window.FireStatus.Text=FireStatus.Text;
            window.PopulateFilters();window.RenderAll();
        }
        var first=Open(true);MapPreferences expected;
        try{
            first.MapLayerChoice.SelectedIndex=(int)MapLayer.Comparison;
            first.OverlayAir.IsChecked=true;first.OverlayWind.IsChecked=true;first.OverlayFire.IsChecked=false;
            first.MapGroup.SelectedItem="臺南市";first.MapFireSmokeOnly.IsChecked=false;first.StreetToggle.IsChecked=false;
            first.MapView.RestoreViewport(new(120.23,23.03,10));
            first.OverlayTraffic.IsChecked=true;first.OverlayConstruction.IsChecked=true;first.OverlayParking.IsChecked=true;
            expected=first.CurrentMapPreferences();
            await Task.Delay(650);
            if(new MapPreferenceStore(path).Load().Settings!=expected)throw new InvalidOperationException("地圖變更未自動儲存");
            first.UpdateLayout();first.SaveScreenshot(Path.Combine(folder,"map-settings-before.png"));
            // A final change immediately before close must bypass the debounce delay.
            first.MapView.RestoreViewport(new(120.235,23.035,10));expected=first.CurrentMapPreferences();
        }finally{first.Close();}
        if(new MapPreferenceStore(path).Load().Settings!=expected)throw new InvalidOperationException("關閉視窗未儲存最後視角");
        var second=Open(false);
        try{
            if(second.CurrentMapPreferences()!=expected||!second.MapPreferenceStatus.Text.Contains("已還原")||second.MapGroup.SelectedItem as string!="臺南市")
                throw new InvalidOperationException("新視窗未在資料載入前還原地區、勾選或視角");
            CopyData(second);await Dispatcher.InvokeAsync(()=>{},DispatcherPriority.ApplicationIdle);
            if(second.CurrentMapPreferences()!=expected||second.mapRows.Any(r=>r.Layer==MapLayer.Fire||MapComparison.Region(r)!="臺南市"))throw new InvalidOperationException("資料載入覆蓋已還原設定");
            second.Tabs.SelectedIndex=0;second.UpdateLayout();second.Tabs.SelectedIndex=4;second.UpdateLayout();
            await Task.Delay(120);
            if(second.MapView.Viewport!=expected.Viewport)throw new InvalidOperationException("分頁重載重設已還原視角");
            var marker=second.mapRows.First(r=>r.Located&&second.MapView.MarkerPosition(r) is var p&&p.X>=20&&p.X<=second.MapView.ActualWidth-20&&p.Y>=65&&p.Y<=second.MapView.ActualHeight-133);
            second.MapGrid.SelectedItem=marker;
            if(second.MapDetail.Text!=marker.Details)throw new InvalidOperationException("還原後無法顯示詳細資料");
            if(second.MapView.Viewport!=expected.Viewport)throw new InvalidOperationException("點選可見標記不應改變還原視角");
            second.SaveScreenshot(Path.Combine(folder,"map-settings-restored.png"));
            second.OverlayTraffic.IsChecked=second.OverlayConstruction.IsChecked=second.OverlayParking.IsChecked=false;
            second.OverlayAir.IsChecked=false;second.OverlayWind.IsChecked=false;second.OverlayFire.IsChecked=false;
            expected=second.CurrentMapPreferences();
        }finally{second.Close();}
        var third=Open(true);
        try{
            if(third.CurrentMapPreferences()!=expected||third.mapRows.Count!=0||third.MapGroup.SelectedItem as string!="臺南市")throw new InvalidOperationException("全關閉或無資料地區未保留");
            third.MapLayerChoice.SelectedIndex=(int)MapLayer.Parking;third.MapView.RestoreViewport(new(120.19,22.99,17));
            if(third.MapGroup.Items.Cast<string>().Any(r=>!MapPreferences.ValidRegion(r)))throw new InvalidOperationException("地區選單包含無法保存的名稱");
            var district=third.MapGroup.Items.Cast<string>().First(r=>r!="全部");third.MapGroup.SelectedItem=district;
            expected=third.CurrentMapPreferences();
        }finally{third.Close();}
        var fourth=Open(false);
        try{
            if(fourth.CurrentMapPreferences()!=expected||fourth.MapLayerChoice.SelectedIndex!=(int)MapLayer.Parking)throw new InvalidOperationException("單圖層模式與行政區未還原");
            CopyData(fourth);
            if(fourth.CurrentMapPreferences()!=expected)throw new InvalidOperationException("停車資料載入重設街道視角");
        }finally{fourth.Close();}
        File.WriteAllText(path,"{broken");var fifth=Open(false);
        try{
            await Task.Delay(650);
            if(!fifth.MapPreferenceStatus.Text.Contains("無法讀取")||File.ReadAllText(path)!="{broken"||fifth.CurrentMapPreferences()!=new MapPreferences())
                throw new InvalidOperationException("損毀設定的預設值或持續提示不正確");
            fifth.OverlayFire.IsChecked=false;await Task.Delay(650);
            if(!new MapPreferenceStore(path).Load().Restored||!fifth.MapPreferenceStatus.Text.Contains("已儲存"))throw new InvalidOperationException("使用者調整後未修復損毀設定");
        }finally{fifth.Close();}
        File.WriteAllText(Path.Combine(folder,"ver12-persistence-verification.txt"),"PASS: five newly created WPF windows; 500 ms automatic save; immediate close flush; exact center/zoom, selected mode, checkbox subset, region, smoke and street options restored before source loading; source arrival and tab unload/reload preserve settings; restored details work without moving visible marker; all-off with retained region; single parking layer and district restored; corrupt settings use defaults, retain error until user changes and can be replaced by a successful save. Isolated temporary preference files; no personal map/display preferences read or written. Road tile downloads disabled.");
    }
}
