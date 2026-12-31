using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using _2026_WpfApp6.Models;
using _2026_WpfApp6.Services;

namespace _2026_WpfApp6;
public partial class MainWindow
{
    Uri? SelectedParkingDestination => ParkingGrid.SelectedItem is ParkingRow row
        ? ParkingNavigation.Destination(row.Longitude,row.Latitude) : null;
    Uri? SelectedMapDestination => (ActiveLayer==MapLayer.Parking || Comparing) && MapGrid.SelectedItem is MapMarker {Layer:MapLayer.Parking} row
        ? ParkingNavigation.Destination(row.Longitude,row.Latitude) : null;
    void ParkingSelection_Changed(object sender,SelectionChangedEventArgs e) => UpdateNavigation();
    void UpdateNavigation()
    {
        if(ParkingNavigateButton==null || MapNavigateButton==null || MapNearbyButton==null)return;
        MapNearbyButton.Visibility=nearbySite==null && MapGrid.SelectedItem is MapMarker {Layer:MapLayer.Construction,Located:true}
            ?Visibility.Visible:Visibility.Collapsed;
        ParkingNavigateButton.IsEnabled=SelectedParkingDestination!=null;
        MapNavigateButton.Visibility=(ActiveLayer==MapLayer.Parking || (Comparing && MapGrid.SelectedItem is MapMarker {Layer:MapLayer.Parking}))?Visibility.Visible:Visibility.Collapsed;
        MapNavigateButton.IsEnabled=SelectedMapDestination!=null;
        MapStreetButton.IsEnabled=MapGrid.SelectedItem is MapMarker {Located:true,Approximate:false};
        ParkingNavigateButton.ToolTip=ParkingGrid.SelectedItem is ParkingRow p && SelectedParkingDestination!=null
            ? $"開啟 Google 地圖：{p.Name}" : "請選取有有效座標的停車場";
        MapNavigateButton.ToolTip=MapGrid.SelectedItem is MapMarker m && SelectedMapDestination!=null
            ? $"開啟 Google 地圖：{m.Name}" : "請選取有有效座標的停車場";
    }
    void ParkingNavigate_Click(object sender,RoutedEventArgs e) => OpenParkingNavigation(SelectedParkingDestination);
    void MapNavigate_Click(object sender,RoutedEventArgs e) => OpenParkingNavigation(SelectedMapDestination);
    void OpenParkingNavigation(Uri? destination)
    {
        if(destination==null){StatusText.Text="請先選取有有效座標的停車場。";return;}
        try {
            Process.Start(new ProcessStartInfo(destination.AbsoluteUri){UseShellExecute=true});
            StatusText.Text="已開啟 Google 地圖；請在 Google 地圖確認起點與停車場入口。";
        } catch(Exception ex) when(ex is Win32Exception or InvalidOperationException) {
            StatusText.Text="無法開啟預設瀏覽器，請確認 Windows 預設瀏覽器設定後再試。";
        }
    }
}
