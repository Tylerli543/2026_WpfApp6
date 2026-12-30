using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Threading;
using _2026_WpfApp6.Models;
using _2026_WpfApp6.Services;

namespace _2026_WpfApp6;
public partial class MainWindow
{
    async Task CaptureVer13(string folder)
    {
        async Task Capture(string file)
        {
            UpdateLayout();
            await Dispatcher.InvokeAsync(()=>{},DispatcherPriority.ApplicationIdle);
            SaveScreenshot(Path.Combine(folder,file));
        }
        int theme=ThemeChoice.SelectedIndex;
        Tabs.SelectedIndex=5;
        ThemeChoice.SelectedIndex=1;
        if(darkTheme || ConstructionGrid.Items.Count==0)
            throw new InvalidOperationException("未取得可供驗證的線上施工資料："+ConstructionStatus.Text);
        ConstructionGrid.SelectedIndex=0;
        await Capture("construction-light.png");
        ThemeChoice.SelectedIndex=2;
        if(!darkTheme)throw new InvalidOperationException("深色主題未套用");
        await Capture("construction-dark.png");
        Tabs.SelectedIndex=4;
        MapLayerChoice.SelectedIndex=(int)MapLayer.Construction;
        MapGroup.SelectedItem=mapRows.Where(r=>r.Located&&r.Group!="縣市未提供").GroupBy(r=>r.Group).OrderByDescending(g=>g.Count()).First().Key;
        UpdateLayout();
        await Dispatcher.InvokeAsync(()=>{},DispatcherPriority.ApplicationIdle);
        var road=mapRows.First(r=>r.Located);
        MapView.FitRows();UpdateLayout();
        MapView.Focus(road);MapGrid.UnselectAll();UpdateLayout();
        await Dispatcher.InvokeAsync(()=>{},DispatcherPriority.ApplicationIdle);
        if(!MapView.SelectAt(MapView.MarkerPosition(road)) || MapGrid.SelectedItem is not MapMarker selected || MapDetail.Text!=selected.Details)
            throw new InvalidOperationException("施工點選詳情未連動");
        await Capture("construction-map.png");
        ThemeChoice.SelectedIndex=1;
        Tabs.SelectedIndex=3;ParkingCounty.SelectedItem="新北市";
        if(ParkingGrid.Items.Count==0 || ParkingGrid.Items.Cast<ParkingRow>().Any(r=>r.County!="新北市"))
            throw new InvalidOperationException("未取得新北停車資料或縣市篩選失敗："+nationalParking.Coverage.First(r=>r.County=="新北市").Status);
        ParkingGrid.SelectedItem=ParkingGrid.Items.Cast<ParkingRow>().First(r=>r.Longitude.HasValue&&r.Latitude.HasValue);
        if(!ParkingNavigateButton.IsEnabled || SelectedParkingDestination==null)
            throw new InvalidOperationException("新北停車場導航驗證失敗");
        await Capture("parking-national.png");
        ParkingGrid.UnselectAll();ParkingCounty.SelectedIndex=0;
        if(CoverageGrid.Items.Count!=44)throw new InvalidOperationException("停車及消防縣市狀態不完整");
        OpenDisplaySettings_Click(this,new RoutedEventArgs());SettingsTabs.SelectedIndex=2;
        await Capture("national-sources.png");
        if(!nationalFire.Coverage.Any(r=>r.County!="臺南市"&&r.Count>0&&r.Status.StartsWith("取得成功")))
            throw new InvalidOperationException("未能驗證臺南以外的官方消防來源");
        File.WriteAllText(Path.Combine(folder,"national-coverage.json"),
            JsonSerializer.Serialize(new {Construction=construction!.Rows.Count, Parking=nationalParking.Coverage, Fire=nationalFire.Coverage},OpenDataService.JsonOptions));
        CloseDisplaySettings_Click(this,new RoutedEventArgs());SettingsTabs.SelectedIndex=0;
        ThemeChoice.SelectedIndex=theme;MapLayerChoice.SelectedIndex=0;Tabs.SelectedIndex=0;
    }
}
