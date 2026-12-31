using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using _2026_WpfApp6.Services;
using _2026_WpfApp6.Models;

namespace _2026_WpfApp6;
public partial class MainWindow
{
    record ForecastOption(DateTimeOffset Start) { public string Label => Start.ToString("MM/dd HH:mm") + " 起 (+08)"; }
    bool mapReady, mapUpdating;
    MapMarker? nearbySite;
    int NearbyRadius=>RadiusChoice.SelectedItem is int radius?radius:ConstructionNearby.DefaultRadiusKm;
    void RadiusChanged(object sender,SelectionChangedEventArgs e){
        if(!mapReady||mapUpdating||nearbySite==null)return;
        RenderMap();if(nearbySite!=null)MapView.FrameNearby(nearbySite,NearbyRadius);
        QueueMapSave();
    }
    void ExitNearby_Click(object sender,RoutedEventArgs e){
        nearbySite=null;RenderMap();
        StatusText.Text="已返回多圖層對照。";
    }
    MapLayer ActiveLayer => (MapLayer)Math.Max(0,MapLayerChoice.SelectedIndex);
    bool Comparing=>ActiveLayer==MapLayer.Comparison;
    List<MapLayer> EnabledComparisonLayers => MapComparison.Layers.Where(layer => (layer switch {
        MapLayer.Air => OverlayAir, MapLayer.Wind => OverlayWind, MapLayer.Fire => OverlayFire,
        MapLayer.Construction => OverlayConstruction, MapLayer.Traffic => OverlayTraffic, MapLayer.Parking => OverlayParking,
        _ => throw new ArgumentOutOfRangeException(nameof(layer))
    }).IsChecked==true).ToList();

    Snapshot<TrafficRow>? mappedTraffic;
    List<MapMarker> trafficMarkers=new();
    List<MapMarker> TrafficMarkers()
    {
        if(!ReferenceEquals(traffic,mappedTraffic)){
            trafficMarkers=MapData.Traffic(traffic,countyBoundaries);
            mappedTraffic=traffic;
        }
        return trafficMarkers;
    }
    Snapshot<ParkingRow>? mappedParking;
    List<MapMarker> parkingMarkers=new();
    List<MapMarker> ParkingMarkers()
    {
        if(!ReferenceEquals(parking,mappedParking)){
            parkingMarkers=MapData.Parking(parking);
            mappedParking=parking;
        }
        return parkingMarkers;
    }
    List<MapMarker> LayerMarkers(MapLayer layer,DateTimeOffset? forecastStart) => layer switch {
        MapLayer.Construction => MapData.Construction(construction),
        MapLayer.Weather => MapData.Weather(weather,forecastStart),
        MapLayer.Traffic => TrafficMarkers(),
        MapLayer.Parking => ParkingMarkers(),
        MapLayer.Wind => MapData.Wind(air),
        MapLayer.Fire => MapData.Fire(fire,districtLocations,MapFireSmokeOnly.IsChecked==true),
        MapLayer.Air => MapData.Air(air),
        _ => throw new ArgumentOutOfRangeException(nameof(layer))
    };
    List<MapMarker> mapRows=new();
    readonly Dictionary<string,DistrictPoint> districtLocations=DistrictLocations.LoadNational(Path.Combine(AppContext.BaseDirectory,"Assets","taiwan-district-points.json"));
    void InitializeMap() {
        RadiusChoice.ItemsSource=new[]{1,3,5};
        InitializeMapPersistence();
        mapReady=true;
        Closed+=(_,_)=>MapView.Close();
        MapView.MarkerSelected+=marker=>{
            MapGrid.SelectedItem=marker;MapGrid.ScrollIntoView(marker);
            MapDetail.Text=marker.Details;MapDetailScroll.ScrollToTop();
        };
        MapGrid.SelectionChanged+=(_,_)=>{
            if(MapGrid.SelectedItem is MapMarker marker) {if(!mapUpdating)MapView.Focus(marker);MapDetail.Text=marker.Details;MapDetailScroll.ScrollToTop();}
            UpdateNavigation();
        };
        RenderMap();
    }
    void MapLayer_Changed(object sender,SelectionChangedEventArgs e) {
        if(!mapReady || mapUpdating)return;
        nearbySite=null;
        mapUpdating=true;mapRegion="全部";MapGroup.SelectedIndex=-1;MapSearch.Text="";mapUpdating=false;
        RenderMap();MapView.Reset();
        if(ActiveLayer is MapLayer.Parking or MapLayer.Fire or MapLayer.Comparison or MapLayer.Construction) {MapView.UpdateLayout();MapView.FitRows();}
    }
    void ShowConstructionNearby_Click(object sender,RoutedEventArgs e)
    {
        if(MapGrid.SelectedItem is not MapMarker {Layer:MapLayer.Construction,Located:true} site)return;
        // A site-name or county filter would otherwise hide nearby lots and detectors across county lines.
        mapUpdating=true;
        try {
            nearbySite=site;
            MapLayerChoice.SelectedIndex=(int)MapLayer.Comparison;
            OverlayConstruction.IsChecked=OverlayTraffic.IsChecked=OverlayParking.IsChecked=true;
            mapRegion="全部";MapSearch.Clear();
        } finally {mapUpdating=false;}
        RenderMap();
        MapGrid.SelectedItem=mapRows.FirstOrDefault(r=>r.Id==site.Id);
        MapView.FrameNearby(site,NearbyRadius);
        QueueMapSave();
        StatusText.Text="施工周邊依直線距離篩選；選取停車場可開啟導航。";
    }
    void OverlayLayer_Changed(object sender,RoutedEventArgs e){if(mapReady&&!mapUpdating){RenderMap();QueueMapSave();}}
    void MapFireFilter_Changed(object sender,RoutedEventArgs e){if(mapReady&&!mapUpdating){RenderMap();QueueMapSave();}}
    void MapFilter_Changed(object sender,SelectionChangedEventArgs e) {
        if(!mapReady||mapUpdating)return;
        if(sender==MapGroup&&MapGroup.SelectedItem is string selectedRegion){mapRegion=selectedRegion;QueueMapSave();}
        RenderMap();
    }
    void MapSearch_Changed(object sender,TextChangedEventArgs e) {if(mapReady && !mapUpdating)RenderMap();}
    void MapZoomIn_Click(object sender,RoutedEventArgs e)=>MapView.ZoomBy(1);
    void MapZoomOut_Click(object sender,RoutedEventArgs e)=>MapView.ZoomBy(-1);
    void StreetView_Click(object sender,RoutedEventArgs e) {
        if(MapGrid.SelectedItem is MapMarker {Approximate:true}) {
            StatusText.Text="消防只有行政區代表點，不提供事故現場街道定位。";return;
        }
        if(MapGrid.SelectedItem is not MapMarker marker || !marker.Located) {
            StatusText.Text="請先點選有有效座標的標記或列表列，再查看街道。"; return;
        }
        StreetToggle.IsChecked=true;
        MapView.ShowStreet(marker);
        StatusText.Text="已放大所選位置；道路與街道名稱由 OpenStreetMap 提供。";
    }
    void StreetToggle_Changed(object sender,RoutedEventArgs e) {if(mapReady){MapView.StreetsEnabled=StreetToggle.IsChecked==true;QueueMapSave();}}
    void RetryTiles_Click(object sender,RoutedEventArgs e)=>MapView.RetryTiles();
    void FitMap_Click(object sender,RoutedEventArgs e)=>MapView.FitRows();
    void RenderMap() {
        if(!mapReady || mapUpdating)return;
        mapUpdating=true;
        try {
            string? selectedId=(MapGrid.SelectedItem as MapMarker)?.Id;
            var starts=(weather?.Rows.Select(r=>r.Start)??Enumerable.Empty<DateTimeOffset>()).Distinct().OrderBy(x=>x).ToList();
            var previous=(MapTime.SelectedItem as ForecastOption)?.Start;
            var initial=weather?.Rows.Where(r=>r.End>DateTimeOffset.Now).OrderBy(r=>r.Start).FirstOrDefault()?.Start;
            MapTime.ItemsSource=starts.Select(s=>new ForecastOption(s)).ToList();
            MapTime.SelectedItem=MapTime.Items.Cast<ForecastOption>().FirstOrDefault(o=>o.Start==(previous??initial))??MapTime.Items.Cast<ForecastOption>().FirstOrDefault();
            MapTime.IsEnabled=ActiveLayer==MapLayer.Weather;
            MapTime.Visibility=ActiveLayer==MapLayer.Weather?Visibility.Visible:Visibility.Collapsed;
            MapOverlayControls.Visibility=Comparing?Visibility.Visible:Visibility.Collapsed;
            MapFireSmokeOnly.Visibility=ActiveLayer==MapLayer.Fire||(Comparing&&OverlayFire.IsChecked==true)?Visibility.Visible:Visibility.Collapsed;
            var start=(MapTime.SelectedItem as ForecastOption)?.Start;
            var enabled=EnabledComparisonLayers;
            if(nearbySite!=null){
                var latest=MapData.Construction(construction).FirstOrDefault(r=>r.Id==nearbySite.Id && r.Located);
                if(latest==null)StatusText.Text="此通報已移除或失去定位，已結束施工周邊查詢。";
                nearbySite=latest;
            }
            bool nearby=nearbySite!=null;
            if(nearby)enabled=enabled.Where(l=>l is MapLayer.Parking or MapLayer.Traffic).Prepend(MapLayer.Construction).ToList();
            NearbyControls.Visibility=nearby?Visibility.Visible:Visibility.Collapsed;
            foreach(var control in new FrameworkElement[]{OverlayAir,OverlayWind,OverlayFire,OverlayConstruction,MapGroup,MapSearch})
                control.Visibility=nearby?Visibility.Collapsed:Visibility.Visible;
            if(nearby)MapFireSmokeOnly.Visibility=Visibility.Collapsed;
            DistanceColumn.Visibility=nearby?Visibility.Visible:Visibility.Collapsed;
            MapGrid.CanUserSortColumns=!nearby;
            var all=Comparing ? MapComparison.Combine(enabled,layer=>LayerMarkers(layer,start)) : LayerMarkers(ActiveLayer,start);
            // Keep the chosen region even before data arrives, during outages or with every layer off.
            var regionNames=all.Select(r=>Comparing?MapComparison.Region(r):r.Group);
            if(ActiveLayer is MapLayer.Parking or MapLayer.Fire)regionNames=regionNames.Concat(all.Select(r=>r.County));
            var groups=new[]{"全部"}.Concat(regionNames.Append(mapRegion).Where(r=>r!="全部" && MapPreferences.ValidRegion(r)).Distinct().OrderBy(x=>x)).ToList();
            MapGroup.ItemsSource=groups;MapGroup.SelectedItem=mapRegion;
            string group=(string)MapGroup.SelectedItem;
            mapRows=Comparing?MapComparison.Filter(all,group,MapSearch.Text):all.Where(r=>(group=="全部"||r.Group==group||r.County==group)&&Contains(r.Name+" "+r.Id+" "+r.Details,MapSearch.Text)).ToList();
            if(nearby){
                mapRows=ConstructionNearby.Filter(nearbySite!,mapRows,NearbyRadius);
                NearbyTitle.Text=nearbySite!.Name;
            }
            MapView.SetNearby(nearbySite,NearbyRadius);
            MapView.SetRows(mapRows,ActiveLayer,Comparing?enabled:null);
            MapGrid.ItemsSource=mapRows;
            var sourceStatus=ActiveLayer switch{MapLayer.Construction=>ConstructionStatus.Text,MapLayer.Weather=>WeatherStatus.Text,MapLayer.Traffic=>TrafficStatus.Text,MapLayer.Parking=>ParkingStatus.Text,MapLayer.Fire=>FireStatus.Text,_=>AirStatus.Text};
            MapStatus.Text=$"{sourceStatus}\n篩選 {mapRows.Count} 筆；無有效座標 {mapRows.Count(r=>!r.Located)} 筆（僅列於表格）。色階為專題視覺分組。";
            if(ActiveLayer==MapLayer.Fire)MapStatus.Text=$"{sourceStatus.Split('\n')[0]}\n彙整 {mapRows.Count} 區／{mapRows.Sum(r=>r.Value??0)} 筆案件；無代表點 {mapRows.Count(r=>!r.Located)} 區。\n菱形為行政區代表點，非事故現場。筆數非災情等級；點選查看案件，詳細區可捲動。";
            if(ActiveLayer==MapLayer.Wind)MapStatus.Text+="\n風速以色彩分組；箭頭指向風吹去方向。圓點為靜風或方向資料不足；舊資料請看發布時間。";
            if(Comparing) {
                var lines=new List<string>();
                if(enabled.Contains(MapLayer.Air)||enabled.Contains(MapLayer.Wind))lines.Add("空品／風場："+AirStatus.Text.Split('\n')[0]);
                if(enabled.Contains(MapLayer.Fire))lines.Add("消防："+FireStatus.Text.Split('\n')[0]);
                if(enabled.Contains(MapLayer.Construction))lines.Add("施工："+ConstructionStatus.Text.Split('\n')[0]);
                if(enabled.Contains(MapLayer.Traffic))lines.Add("道路車流："+TrafficStatus.Text.Split('\n')[0]);
                if(enabled.Contains(MapLayer.Parking))lines.Add("停車："+ParkingStatus.Text.Split('\n')[0]);
                lines.Add(enabled.Count==0?"尚未勾選圖層；請勾選要對照的資料。":string.Join(" · ",enabled.Select(l=>$"{MapData.LayerName(l)} {mapRows.Count(r=>r.Layer==l)} 筆"))+$" · 無座標 {mapRows.Count(r=>!r.Located)} 筆");
                if(enabled.Contains(MapLayer.Fire)||enabled.Contains(MapLayer.Wind))lines.Add("不同時間資料僅供對照，不代表污染因果；消防為行政區代表點。風標記右上微移並連回測站，匯出座標不變。");
                MapStatus.Text=string.Join("\n",lines);
            }
            if(nearby){
                int parkingCount=mapRows.Count(r=>r.Layer==MapLayer.Parking),trafficCount=mapRows.Count(r=>r.Layer==MapLayer.Traffic);
                MapStatus.Text=$"工區直線 {NearbyRadius} 公里內　停車場 {parkingCount} 處　車流 {trafficCount} 站\n停車場依距離由近至遠；無座標資料無法計算。";
                if(parkingCount+trafficCount==0)MapStatus.Text+="\n目前可用來源在此範圍無結果。可調大半徑，或在齒輪查看來源狀態。";
            }
            MapGrid.SelectedItem=mapRows.FirstOrDefault(r=>r.Id==selectedId);
            MapView.SelectStation((MapGrid.SelectedItem as MapMarker)?.Id);
            MapDetail.Text=(MapGrid.SelectedItem as MapMarker)?.Details ??
                (mapRows.Count==0?(Comparing&&EnabledComparisonLayers.Count==0?"未勾選任何圖層。":"尚無符合資料。請更新來源、設定 API 金鑰或調整篩選。"):"點選地圖標記或列表列查看詳細資料。\n滾輪縮放、左鍵拖曳；重疊標記可連續點選輪替，或由列表選取。");
        } finally {mapUpdating=false;UpdateNavigation();}
    }
}

