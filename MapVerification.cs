using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Threading;
using _2026_WpfApp6.Services;
using _2026_WpfApp6.Models;

namespace _2026_WpfApp6;
public partial class MainWindow
{
    async Task CaptureVer10Maps(string folder)
    {
        if(MapLayerChoice.Items.Count!=6)throw new InvalidOperationException("應有六個地圖圖層");
        foreach(var layer in new[]{MapLayer.Wind,MapLayer.Fire}) {
            MapLayerChoice.SelectedIndex=(int)layer;UpdateLayout();
            MapView.FitRows();
            var first=mapRows.FirstOrDefault(r=>r.Located);
            if(first!=null) {
                MapGrid.SelectedItem=first;UpdateLayout();
                await Dispatcher.InvokeAsync(()=>{},DispatcherPriority.ApplicationIdle);await Task.Delay(200);
                MapGrid.UnselectAll();MapView.SelectStation(null);
                if(!MapView.SelectAt(MapView.MarkerPosition(first))||MapGrid.SelectedItem is not MapMarker clicked||MapDetail.Text!=clicked.Details)
                    throw new InvalidOperationException("新圖層標記點選未連動詳情");
                if(SelectedMapDestination!=null||MapNavigateButton.IsEnabled||MapNavigateButton.Visibility!=Visibility.Collapsed)
                    throw new InvalidOperationException("新圖層不應提供停車導航");
                if(layer==MapLayer.Fire&&(MapView.ShowStreet(first)||MapStreetButton.IsEnabled))throw new InvalidOperationException("消防代表點不應當成事故街道位置");
                ExportService.Write(Path.Combine(folder,$"map-{(int)layer}.json"),new(){clicked},clicked.Source,clicked.Mode,clicked.Retrieved);
            }
            await Task.Delay(100);SaveScreenshot(Path.Combine(folder,$"map-{(int)layer}.png"));
        }
        // Explicit synthetic cases exercise empty districts and non-fire cases, independent of today's source contents.
        var original=fire;var originalStatus=FireStatus.Text;
        fire=new(new(){new("DEMO-A","2026/12/30 10:00:00","火災","安平區","已返隊"),
            new("DEMO-B","2026/12/30 11:00:00","冒煙","安平區","已出動"),
            new("DEMO-C","2026/12/30 12:00:00","緊急救護","東區","已到院"),
            new("DEMO-D","2026/12/30 09:00:00","火災","行政區未知","返隊中")},"合成消防地圖測試（非實際案件）",DateTimeOffset.Now,"local synthetic map verification");
        FireStatus.Text=fire.Mode;MapFireSmokeOnly.IsChecked=true;RenderMap();
        if(mapRows.Count!=2||mapRows.Count(r=>!r.Located)!=1)throw new InvalidOperationException("消防分組／未知位置處理失敗");
        MapFireSmokeOnly.IsChecked=false;
        if(mapRows.Count!=3)throw new InvalidOperationException("消防全部案類切換失敗");
        MapGroup.SelectedItem="安平區";
        if(mapRows.Count!=1||mapRows[0].Value!=2)throw new InvalidOperationException("消防行政區篩選失敗");
        MapGrid.SelectedItem=mapRows[0];MapView.FitRows();UpdateLayout();await Task.Delay(150);
        SaveScreenshot(Path.Combine(folder,"map-fire-synthetic.png"));
        MapSearch.Text="__not_found__";
        if(mapRows.Count!=0||MapGrid.SelectedItem!=null||!MapDetail.Text.Contains("尚無符合"))throw new InvalidOperationException("空篩選結果仍殘留舊詳情");
        MapSearch.Text="";MapGroup.SelectedItem="全部";MapFireSmokeOnly.IsChecked=true;
        fire=original;FireStatus.Text=originalStatus;RenderMap();
        MapLayerChoice.SelectedIndex=(int)MapLayer.Wind;
        if(MapFireSmokeOnly.Visibility!=Visibility.Collapsed||!MapStreetButton.IsEnabled||MapTime.Visibility!=Visibility.Collapsed)
            throw new InvalidOperationException("切換風場後仍殘留消防或天氣控制項");
        File.WriteAllText(Path.Combine(folder,"ver10-map-verification.txt"),"PASS: six layers; wind/fire actual map marker hit-testing updates list and details; selected exports; non-parking navigation hidden; fire street jump blocked; synthetic district aggregation, smoke/all-cases switch, unknown district preserved, group/search filtering and stale-detail clearing; layer-specific controls restored. Road tile downloading remains disabled during capture.");
    }
}
