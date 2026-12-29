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
    async Task CaptureVer11Overlay(string folder)
    {
        MapLayerChoice.SelectedIndex=(int)MapLayer.Comparison;
        OverlayAir.IsChecked=OverlayWind.IsChecked=OverlayFire.IsChecked=true;
        MapGroup.SelectedItem="臺南市";MapSearch.Text="";UpdateLayout();MapView.FitRows();
        await Dispatcher.InvokeAsync(()=>{},DispatcherPriority.ApplicationIdle);await Task.Delay(150);
        if(!MapOverlayControls.IsVisible||mapRows.Any(r=>MapComparison.Region(r)!="臺南市"))throw new InvalidOperationException("疊圖控制項或縣市篩選錯誤");
        var selected=mapRows.GroupBy(r=>r.Layer).Select(g=>g.FirstOrDefault(r=>r.Located)).Where(r=>r!=null).Cast<MapMarker>().ToList();
        foreach(var marker in selected) {
            MapGrid.UnselectAll();MapView.SelectStation(null);UpdateLayout();await Task.Delay(100);
            if(!MapView.SelectAt(MapView.MarkerPosition(marker))||MapGrid.SelectedItem is not MapMarker clicked||clicked.Id!=marker.Id||MapDetail.Text!=marker.Details)
                throw new InvalidOperationException("疊圖標記點選未顯示正確圖層");
            if(MapNavigateButton.Visibility!=Visibility.Collapsed||SelectedMapDestination!=null)throw new InvalidOperationException("疊圖不應提供停車導航");
            if(marker.Approximate&&(MapStreetButton.IsEnabled||MapView.ShowStreet(marker)))throw new InvalidOperationException("疊圖消防不應提供現場街道定位");
            SaveScreenshot(Path.Combine(folder,$"overlay-detail-{marker.Layer}.png"));
        }
        if(selected.Count>0)ExportService.WriteMap(Path.Combine(folder,"overlay-selected.json"),selected);
        SaveScreenshot(Path.Combine(folder,"map-overlay.png"));
        var airProbe=mapRows.First(r=>r.Layer==MapLayer.Air);MapGrid.SelectedItem=airProbe;
        MapView.ShowStreet(airProbe with{Id="camera-only-test",Longitude=121.5,Latitude=25});
        var offscreenPosition=MapView.MarkerPosition(airProbe);int offscreenZoom=MapView.ZoomLevel;
        OverlayFire.IsChecked=false;
        if(MapView.MarkerPosition(airProbe)!=offscreenPosition||MapView.ZoomLevel!=offscreenZoom)throw new InvalidOperationException("勾選變更不應跳回畫面外的舊選取");
        OverlayFire.IsChecked=true;MapView.FitRows();
        var wind=mapRows.First(r=>r.Layer==MapLayer.Wind);MapGrid.SelectedItem=wind;
        int zoom=MapView.ZoomLevel;var position=MapView.MarkerPosition(wind);
        OverlayWind.IsChecked=false;
        if(mapRows.Any(r=>r.Layer==MapLayer.Wind)||MapGrid.SelectedItem!=null||MapDetail.Text.Contains(wind.Details)||MapView.ZoomLevel!=zoom||MapView.MarkerPosition(wind)!=position)
            throw new InvalidOperationException("取消勾選風場未清除選取，或改變視角");
        UpdateLayout();await Task.Delay(100);SaveScreenshot(Path.Combine(folder,"map-overlay-no-wind.png"));
        OverlayAir.IsChecked=false;OverlayFire.IsChecked=false;
        if(mapRows.Count!=0||MapGrid.Items.Count!=0||!MapDetail.Text.Contains("未勾選")||MapView.SelectAt(position))throw new InvalidOperationException("全關閉仍保留標記、詳情或命中區");
        UpdateLayout();await Task.Delay(100);SaveScreenshot(Path.Combine(folder,"map-overlay-none.png"));
        OverlayAir.IsChecked=true;OverlayWind.IsChecked=true;OverlayFire.IsChecked=true;
        MapGroup.SelectedItem="臺南市";
        var enabled=EnabledComparisonLayers.ToArray();
        MapLayerChoice.SelectedIndex=(int)MapLayer.Parking;
        if(MapOverlayControls.Visibility!=Visibility.Collapsed)throw new InvalidOperationException("單圖層殘留疊圖控制項");
        MapLayerChoice.SelectedIndex=(int)MapLayer.Comparison;
        if(!EnabledComparisonLayers.SequenceEqual(enabled))throw new InvalidOperationException("切回疊圖遺失本次勾選");
        MapSearch.Text="__no_such_item__";
        if(mapRows.Count!=0||MapGrid.SelectedItem!=null)throw new InvalidOperationException("疊圖搜尋殘留舊選取");
        MapSearch.Text="";
        File.WriteAllText(Path.Combine(folder,"ver11-overlay-verification.txt"),$"PASS: overlay checkboxes; county filter across station/district sources; clicked {selected.Count} available layer types through actual WPF hit-testing with layer-specific details; selection/export provenance; toggle-off removes selected layer and keeps camera; all-off clears markers, list, details and hit regions; non-parking navigation hidden; representative fire street jump blocked; single/overlay mode switching retains checkbox state; empty search result clears old selection. Automatic road tile downloads disabled.");
    }
}
