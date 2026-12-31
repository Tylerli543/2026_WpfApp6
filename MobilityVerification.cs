using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using _2026_WpfApp6.Services;

namespace _2026_WpfApp6;
public partial class MainWindow
{
    async Task CaptureMobilityOverlay(string folder)
    {
        async Task Draw()
        {
            UpdateLayout();
            await Dispatcher.InvokeAsync(()=>{},DispatcherPriority.ApplicationIdle);
        }
        async Task Click(MapMarker marker)
        {
            marker=mapRows.Single(r=>r.Id==marker.Id);
            MapGrid.UnselectAll();
            MapView.SelectStation(null);
            await Draw();
            var location=MapView.MarkerPosition(marker);
            for(int attempt=0;attempt<mapRows.Count;attempt++){
                if(!MapView.SelectAt(location))break;
                if(MapGrid.SelectedItem is MapMarker clicked && clicked.Id==marker.Id && MapDetail.Text==marker.Details){
                    await Draw();
                    return;
                }
            }
            throw new InvalidOperationException("施工周邊標記未連動詳情："+marker.LayerName);
        }
        static double DistanceSquared(MapMarker a, MapMarker b)
        {
            double dx=(a.Longitude!.Value-b.Longitude!.Value)*0.91,dy=a.Latitude!.Value-b.Latitude!.Value;
            return dx*dx+dy*dy;
        }
        Tabs.SelectedIndex=4;
        MapLayerChoice.SelectedIndex=(int)MapLayer.Comparison;
        OverlayAir.IsChecked=OverlayWind.IsChecked=OverlayFire.IsChecked=false;
        OverlayConstruction.IsChecked=OverlayTraffic.IsChecked=OverlayParking.IsChecked=true;
        var lots=mapRows.Where(r=>r.Located&&r.Layer==MapLayer.Parking).ToList();
        var detectors=mapRows.Where(r=>r.Located&&r.Layer==MapLayer.Traffic).ToList();
        // Pick a real construction report near both data types, independent of today's feed order.
        var nearby=mapRows.Where(r=>r.Located&&r.Layer==MapLayer.Construction)
            .Select(site=>{
                var lot=lots.MinBy(p=>DistanceSquared(site,p))!;
                var detector=detectors.MinBy(p=>DistanceSquared(site,p))!;
                return (site,lot,detector,score:Math.Max(DistanceSquared(site,lot),DistanceSquared(site,detector)));
            }).OrderBy(row=>Math.Min(DistanceSquared(row.site,row.lot),
                Math.Min(DistanceSquared(row.site,row.detector),DistanceSquared(row.lot,row.detector)))<0.000006)
            .ThenBy(row=>row.score).First();
        MapLayerChoice.SelectedIndex=(int)MapLayer.Construction;
        MapSearch.Text=nearby.site.Id;
        MapGrid.SelectedItem=mapRows.Single(r=>r.Id==nearby.site.Id);
        if(MapNearbyButton.Visibility!=Visibility.Visible)throw new InvalidOperationException("施工周邊按鈕未出現");
        MapNearbyButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        await Draw();
        if(nearbySite==null || !Comparing || MapSearch.Text!="" || mapRegion!="全部" || EnabledComparisonLayers.Count!=3 ||
           MapGrid.SelectedItem is not MapMarker chosen || chosen.Id!=nearby.site.Id ||
           MapView.Viewport.Longitude!=chosen.Longitude || MapView.Viewport.Latitude!=chosen.Latitude)
            throw new InvalidOperationException("施工定位、縣市或三層勾選不正確");
        int previousCount=0;
        foreach(int radius in new[]{1,3,5}){
            RadiusChoice.SelectedItem=radius;await Draw();
            var distances=mapRows.Where(r=>r.Layer==MapLayer.Parking).Select(r=>r.DistanceKm!.Value).ToList();
            if(mapRows.Count(r=>r.Layer==MapLayer.Construction)!=1 || mapRows.Any(r=>r.DistanceKm==null||r.DistanceKm>radius+1e-9)
                || !distances.SequenceEqual(distances.OrderBy(d=>d)) || mapRows.Count<previousCount)
                throw new InvalidOperationException("半徑切換或停車排序錯誤");
            previousCount=mapRows.Count;
            SaveScreenshot(Path.Combine(folder,$"radius-{radius}km.png"));
        }
        var outerLot=mapRows.FirstOrDefault(r=>r.Layer==MapLayer.Parking && r.DistanceKm>1);
        if(outerLot!=null){
            MapGrid.SelectedItem=outerLot;
            RadiusChoice.SelectedItem=1;await Draw();
            if(MapGrid.SelectedItem!=null || SelectedMapDestination!=null || MapNavigateButton.IsVisible)
                throw new InvalidOperationException("縮小半徑後仍保留範圍外的導航目的地");
        }
        RadiusChoice.SelectedItem=3;await Draw();
        await Click(nearby.site);
        SaveScreenshot(Path.Combine(folder,"nearby-construction.png"));
        await Click(nearby.detector);
        if(SelectedMapDestination!=null || MapNavigateButton.IsVisible)throw new InvalidOperationException("車流選取仍殘留停車導航");
        SaveScreenshot(Path.Combine(folder,"nearby-traffic.png"));
        await Click(nearby.lot);
        var destination=ParkingNavigation.Destination(nearby.lot.Longitude,nearby.lot.Latitude);
        if(destination==null || destination!=SelectedMapDestination || !MapNavigateButton.IsVisible || !MapNavigateButton.IsEnabled)
            throw new InvalidOperationException("疊圖中的停車標記無法導航至選取座標");
        SaveScreenshot(Path.Combine(folder,"nearby-parking.png"));
        ExportService.WriteMap(Path.Combine(folder,"mobility-selection.json"),mapRows.Where(r=>r.Id==nearby.site.Id||r.Id==nearby.detector.Id||r.Id==nearby.lot.Id).ToList());
        var camera=MapView.Viewport;
        OverlayParking.IsChecked=false;
        if(SelectedMapDestination!=null || MapNavigateButton.IsVisible || mapRows.Any(r=>r.Layer==MapLayer.Parking) || MapView.Viewport!=camera)
            throw new InvalidOperationException("關閉停車圖層後導航、標記或視角未同步");
        ExitNearby_Click(this,new RoutedEventArgs());
        if(nearbySite!=null||DistanceColumn.Visibility!=Visibility.Collapsed||mapRows.Any(r=>r.DistanceKm!=null))throw new InvalidOperationException("離開工區後仍殘留距離篩選");
        OverlayAir.IsChecked=OverlayWind.IsChecked=OverlayFire.IsChecked=OverlayParking.IsChecked=true;
        if(EnabledComparisonLayers.Count!=6)throw new InvalidOperationException("六層無法同時勾選");
        MapGroup.SelectedItem=MapComparison.Region(nearby.lot);
        if(mapRows.Any(r=>MapComparison.Region(r)!=mapRegion) || !mapRows.Any(r=>r.Id==nearby.lot.Id))
            throw new InvalidOperationException("疊圖的縣市過濾錯誤");
        OverlayConstruction.IsChecked=OverlayTraffic.IsChecked=OverlayParking.IsChecked=false;
        MapLayerChoice.SelectedIndex=(int)MapLayer.Air;
        File.WriteAllText(Path.Combine(folder,"ver15-verification.txt"),
            "PASS: 1/3/5 km selection, geodesic cutoff, ascending parking distances, exit and reset, real WPF construction shortcut, cleared search, six independent layers, county scope, preserved camera, hit-tested construction/traffic/parking details, selected lot Google directions URL, removed navigation after hiding parking, per-row mixed export. No external navigation was launched during capture.");
    }
}
