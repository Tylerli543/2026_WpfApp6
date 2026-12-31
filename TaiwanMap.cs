using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using _2026_WpfApp6.Services;

namespace _2026_WpfApp6;
public sealed class TaiwanMap : FrameworkElement
{
    readonly List<List<Point>> rings=new();
    readonly List<(Point Point,MapMarker Row)> hits=new();
    record TileImage(BitmapSource Bitmap,bool Stale,DateTimeOffset Loaded);
    readonly Dictionary<string,TileImage> images=new();
    readonly StreetTileCache tileCache=new();
    readonly DispatcherTimer debounce=new(){Interval=TimeSpan.FromMilliseconds(220)};
    CancellationTokenSource? request;
    List<MapMarker> rows=new();
    MapLayer layer;
    HashSet<MapLayer> visibleLayers=new();
    const double LegendLineHeight=18;
    int LegendRows=>ActualWidth>=760?3:6;
    double BottomInset=>layer==MapLayer.Comparison?49+LegendLineHeight*LegendRows:68;
    FormattedText? parkingGlyph;
    double parkingGlyphDpi;
    readonly Dictionary<string,SolidColorBrush> markerBrushes=new();
    SolidColorBrush MarkerBrush(string color)
    {
        if(!markerBrushes.TryGetValue(color,out var brush)){
            brush=new SolidColorBrush((Color)ColorConverter.ConvertFromString(color));
            brush.Freeze();markerBrushes[color]=brush;
        }
        return brush;
    }
    int zoom=7,generation;
    double centerLon=120.2,centerLat=24.1;
    Point down,last;
    bool dragging,closed,viewportInitialized;
    string? selected;
    bool streetsEnabled=true;
    string tileStatus="道路底圖：等待載入";
    readonly bool captureMode=Environment.GetCommandLineArgs().Contains("--capture-report");
    public event Action<MapMarker>? MarkerSelected;
    public event Action? ViewportChanged;
    public MapViewport Viewport=>new(centerLon,centerLat,zoom);
    public void RestoreViewport(MapViewport value){
        if(!value.Valid)throw new ArgumentException("無效的地圖視角。",nameof(value));
        viewportInitialized=true;centerLon=value.Longitude;centerLat=value.Latitude;zoom=value.Zoom;ViewChanged();
    }
    public bool StreetsEnabled {get=>streetsEnabled;set{streetsEnabled=value;images.Clear();ViewChanged();}}
    public int ZoomLevel=>zoom;
    public int LoadedTileCount=>images.Count;
    public string TileStatus=>tileStatus;
    Point ScreenCenter=>new(ActualWidth/2,(48+ActualHeight-BottomInset)/2);
    public TaiwanMap() {
        ClipToBounds=true;Cursor=Cursors.Hand;
        try {
            using var doc=JsonDocument.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory,"Assets","taiwan.geojson")));
            foreach(var feature in doc.RootElement.GetProperty("features").EnumerateArray()) {
                var g=feature.GetProperty("geometry");var coords=g.GetProperty("coordinates");
                if(g.GetProperty("type").GetString()=="MultiPolygon") foreach(var polygon in coords.EnumerateArray()) ReadPolygon(polygon);
                else ReadPolygon(coords);
            }
        } catch(Exception ex) when(ex is IOException or JsonException){tileStatus="輪廓載入失敗";}
        debounce.Tick+=async(_,_)=>{debounce.Stop();await LoadVisibleTiles();};
        Loaded+=(_,_)=>{if(!viewportInitialized){viewportInitialized=true;Reset();}else ViewChanged();};
        IsVisibleChanged+=(_,_)=>{if(IsVisible)ViewChanged();else{debounce.Stop();request?.Cancel();}};
        Unloaded+=(_,_)=>{debounce.Stop();request?.Cancel();};
        SizeChanged+=(_,_)=>ViewChanged();
        MouseWheel+=(_,e)=>{ZoomAt(e.Delta>0?1:-1,e.GetPosition(this));e.Handled=true;};
        MouseLeftButtonDown+=(_,e)=>{
            down=last=e.GetPosition(this);if(down.Y<48||down.Y>ActualHeight-BottomInset)return;
            dragging=true;request?.Cancel();debounce.Stop();CaptureMouse();e.Handled=true;
        };
        MouseMove+=(_,e)=>{if(dragging){
            var pos=e.GetPosition(this);var center=WebMercator.Project(centerLon,centerLat,zoom);
            SetCenter(center.X-(pos.X-last.X),center.Y-(pos.Y-last.Y));last=pos;InvalidateVisual();
        }};
        MouseLeftButtonUp+=(_,e)=>{
            if(!dragging)return;dragging=false;ReleaseMouseCapture();
            var pos=e.GetPosition(this);
            if((pos-down).Length<5 && pos.Y>48 && pos.Y<ActualHeight-BottomInset) {
                SelectAt(pos);
            }
            ViewChanged();
        };
        LostMouseCapture+=(_,_)=>{if(dragging){dragging=false;ViewChanged();}};
    }
    public void Close(){closed=true;debounce.Stop();request?.Cancel();tileCache.Dispose();}
    void ReadPolygon(JsonElement polygon){
        foreach(var ring in polygon.EnumerateArray())rings.Add(ring.EnumerateArray().Select(p=>new Point(p[0].GetDouble(),p[1].GetDouble())).ToList());
    }
    public void SetRows(IEnumerable<MapMarker> values,MapLayer selectedLayer,IEnumerable<MapLayer>? enabled=null){rows=values.ToList();layer=selectedLayer;visibleLayers=(enabled??new[]{selectedLayer}).ToHashSet();hits.Clear();InvalidateVisual();}
    public void SelectStation(string? id){selected=id;InvalidateVisual();}
    internal Point MarkerPosition(MapMarker marker){var offset=MapComparison.Offset(marker,layer==MapLayer.Comparison);return Project(marker.Longitude!.Value,marker.Latitude!.Value)+new Vector(offset.X,offset.Y);}
    internal bool SelectAt(Point position){
        var close=hits.Where(h=>(h.Point-position).Length<16).OrderBy(h=>(h.Point-position).Length).ThenBy(h=>h.Row.Id,StringComparer.Ordinal).ToList();
        if(close.Count==0)return false;
        int current=close.FindIndex(h=>h.Row.Id==selected);
        var next=close.Count>1&&current>=0?close[(current+1)%close.Count]:close[0];
        selected=next.Row.Id;MarkerSelected?.Invoke(next.Row);InvalidateVisual();return true;
    }
    public void Reset(){
        centerLon=120.2;centerLat=24.1;
        zoom=ActualHeight<500?6:7;ViewChanged();
    }
    void SetCenter(double x,double y){
        var p=WebMercator.Unproject(x,y,zoom);
        centerLon=Math.Clamp(p.Longitude,-179.99,179.99);centerLat=Math.Clamp(p.Latitude,-85,85);
    }
    Point Project(double lon,double lat){
        var p=WebMercator.Project(lon,lat,zoom);var c=WebMercator.Project(centerLon,centerLat,zoom);
        return new Point(p.X-c.X+ScreenCenter.X,p.Y-c.Y+ScreenCenter.Y);
    }
    public void ZoomBy(int delta)=>ZoomAt(delta,ScreenCenter);
    void ZoomAt(int delta,Point anchor){
        int next=Math.Clamp(zoom+delta,5,19);if(next==zoom)return;
        var old=WebMercator.Project(centerLon,centerLat,zoom);
        double factor=Math.Pow(2,next-zoom);
        zoom=next;
        SetCenter((old.X+anchor.X-ScreenCenter.X)*factor-anchor.X+ScreenCenter.X,(old.Y+anchor.Y-ScreenCenter.Y)*factor-anchor.Y+ScreenCenter.Y);
        ViewChanged();
    }
    MapMarker? rangeSite;
    int rangeKm;
    public void SetNearby(MapMarker? site,int km){rangeSite=site;rangeKm=km;}
    double RangePixels(MapMarker site,int km,int z)=>km/(2*Math.PI*ConstructionNearby.EarthRadiusKm*Math.Cos(site.Latitude!.Value*Math.PI/180))*256*Math.Pow(2,z);
    public void FrameNearby(MapMarker site,int km){
        UpdateLayout();
        double half=Math.Max(50,Math.Min(ActualWidth-40,ActualHeight-BottomInset-66)/2);
        int z=Math.Clamp((int)Math.Floor(Math.Log2(half/RangePixels(site,km,0))),5,19);
        RestoreViewport(new(site.Longitude!.Value,site.Latitude!.Value,z));
    }
    public void FitRows(){
        var pts=rows.Where(r=>r.Located).Select(r=>WebMercator.Project(r.Longitude!.Value,r.Latitude!.Value,0)).ToList();
        if(pts.Count==0){Reset();return;}
        double x=(pts.Min(p=>p.X)+pts.Max(p=>p.X))/2,y=(pts.Min(p=>p.Y)+pts.Max(p=>p.Y))/2;
        double scale=Math.Min(Math.Max(100,ActualWidth-100)/Math.Max(0.002,pts.Max(p=>p.X)-pts.Min(p=>p.X)),Math.Max(100,ActualHeight-BottomInset-122)/Math.Max(0.002,pts.Max(p=>p.Y)-pts.Min(p=>p.Y)));
        zoom=Math.Clamp((int)Math.Floor(Math.Log2(scale)),5,rows.Any(r=>r.Approximate)?11:17);
        SetCenter(x*Math.Pow(2,zoom),y*Math.Pow(2,zoom));ViewChanged();
    }
    public void Focus(MapMarker marker){
        selected=marker.Id;
        if(marker.Located){
            var p=MarkerPosition(marker);
            if(p.X<20||p.X>ActualWidth-20||p.Y<65||p.Y>ActualHeight-BottomInset-17){centerLon=marker.Longitude!.Value;centerLat=marker.Latitude!.Value;ViewChanged();}
        }
        InvalidateVisual();
    }
    public bool ShowStreet(MapMarker? marker){
        if(marker?.Located!=true||marker.Approximate)return false;
        selected=marker.Id;centerLon=marker.Longitude!.Value;centerLat=marker.Latitude!.Value;zoom=17;ViewChanged();return true;
    }
    record VisibleTile(int Z,int X,int Y,double Left,double Top){public string Key=>$"{Z}-{X}-{Y}";}
    List<VisibleTile> VisibleTiles(){
        var list=new List<VisibleTile>();if(ActualWidth<1||ActualHeight<120)return list;
        var c=WebMercator.Project(centerLon,centerLat,zoom);
        double left=c.X-ScreenCenter.X,top=c.Y-ScreenCenter.Y;
        int n=1<<zoom;
        for(int y=Math.Max(0,(int)Math.Floor((top+48)/256));y<=Math.Min(n-1,(int)Math.Floor((top+ActualHeight-BottomInset)/256));y++)
        for(int x=Math.Max(0,(int)Math.Floor(left/256));x<=Math.Min(n-1,(int)Math.Floor((left+ActualWidth)/256));x++)
            list.Add(new(zoom,x,y,x*256-left,y*256-top));
        return list;
    }
    void ViewChanged(){
        if(closed)return;
        ViewportChanged?.Invoke();
        generation++;request?.Cancel();debounce.Stop();
        if(!streetsEnabled)tileStatus="輪廓模式 · 開啟道路底圖可查看街道名稱";
        else if(captureMode)tileStatus="自動測試：停用道路下載（此畫面僅為輪廓）";
        else if(IsVisible){tileStatus="道路底圖載入中…";debounce.Start();}
        InvalidateVisual();
    }
    async Task LoadVisibleTiles(){
        if(closed||!IsVisible||!streetsEnabled||captureMode)return;
        int revision=generation;
        request?.Dispose();request=new();var ct=request.Token;
        var visible=VisibleTiles();
        // Bound memory without preloading. Disk cache is retained at least seven days.
        if(images.Count>192){var keys=visible.Select(t=>t.Key).ToHashSet();foreach(var k in images.Keys.Where(k=>!keys.Contains(k)).ToList())images.Remove(k);}
        int errors=0,stale=0;
        try{
            await Task.WhenAll(visible.Select(async t=>{
                if(images.TryGetValue(t.Key,out var existing) && existing.Loaded>DateTimeOffset.UtcNow.AddDays(-7)) {
                    if(existing.Stale){stale++;errors++;}return;
                }
                var result=await tileCache.Get(t.Z,t.X,t.Y,ct);
                if(ct.IsCancellationRequested||closed||revision!=generation)return;
                if(result.Stale)stale++;
                if(result.Error!=null)errors++;
                if(result.Bytes!=null){
                    try{
                        using var stream=new MemoryStream(result.Bytes);
                        var bitmap=new BitmapImage();bitmap.BeginInit();bitmap.CacheOption=BitmapCacheOption.OnLoad;bitmap.StreamSource=stream;bitmap.EndInit();bitmap.Freeze();
                        images[t.Key]=new(bitmap,result.Stale,DateTimeOffset.UtcNow);
                    }catch(Exception ex) when(ex is IOException or FormatException or NotSupportedException or System.Runtime.InteropServices.COMException){errors++;}
                }
                InvalidateVisual();
            }));
            if(revision==generation){
                int loaded=visible.Count(t=>images.ContainsKey(t.Key));
                tileStatus=errors>0?$"道路底圖部分不可用（{loaded}/{visible.Count}；舊快取 {stale}）· 可重試":$"道路底圖已載入 · z{zoom} · 放大可見街道名稱";
                InvalidateVisual();
            }
        }catch(OperationCanceledException){}
    }
    public void RetryTiles(){images.Clear();ViewChanged();}
    void Text(DrawingContext dc,string text,Point p,Brush color,double size=12)=>
        dc.DrawText(new FormattedText(text,CultureInfo.GetCultureInfo("zh-TW"),FlowDirection.LeftToRight,new Typeface("Microsoft JhengHei"),size,(DarkTheme&&color==Brushes.DarkSlateGray)?Brushes.WhiteSmoke:(DarkTheme&&color==Brushes.SlateGray)?Brushes.LightGray:color,VisualTreeHelper.GetDpi(this).PixelsPerDip),p);
    public bool DarkTheme {get;set;}
    protected override void OnRender(DrawingContext dc){
        base.OnRender(dc);
        dc.DrawRectangle(new SolidColorBrush(DarkTheme?Color.FromRgb(21,44,59):Color.FromRgb(230,242,248)),null,new Rect(RenderSize));
        dc.PushClip(new RectangleGeometry(new Rect(0,48,ActualWidth,Math.Max(0,ActualHeight-BottomInset-48))));
        foreach(var ring in rings){
            if(ring.Count<3)continue;
            var geometry=new StreamGeometry();
            using(var g=geometry.Open()){g.BeginFigure(Project(ring[0].X,ring[0].Y),true,true);g.PolyLineTo(ring.Skip(1).Select(p=>Project(p.X,p.Y)).ToArray(),true,false);}
            dc.DrawGeometry(new SolidColorBrush(DarkTheme?Color.FromRgb(43,66,67):Color.FromRgb(248,250,241)),new Pen(Brushes.SlateGray,0.7),geometry);
        }
        if(streetsEnabled)foreach(var tile in VisibleTiles())if(images.TryGetValue(tile.Key,out var image))dc.DrawImage(image.Bitmap,new Rect(tile.Left,tile.Top,256,256));
        if(rangeSite is {Located:true} center){
            var point=Project(center.Longitude!.Value,center.Latitude!.Value);
            var radius=RangePixels(center,rangeKm,zoom);
            dc.DrawEllipse(new SolidColorBrush(Color.FromArgb(28,20,180,169)),new Pen(DarkTheme?Brushes.Turquoise:Brushes.Teal,2){DashStyle=DashStyles.Dash},point,radius,radius);
        }
        hits.Clear();
        double dpi=VisualTreeHelper.GetDpi(this).PixelsPerDip;
        if(visibleLayers.Contains(MapLayer.Parking) && (parkingGlyph==null || parkingGlyphDpi!=dpi)){
            parkingGlyphDpi=dpi;
            parkingGlyph=new FormattedText("P",CultureInfo.InvariantCulture,FlowDirection.LeftToRight,
                new Typeface("Microsoft JhengHei"),10,Brushes.Black,dpi);
        }
        var normalPen=new Pen(Brushes.White,1.3);
        var selectedPen=new Pen(Brushes.Black,3);
        foreach(var row in rows.Where(r=>r.Located).OrderBy(r=>r.Id==selected?2:layer==MapLayer.Comparison&&r.Layer==MapLayer.Construction?1:0)){
            var p=MarkerPosition(row);
            if(p.X<0||p.X>ActualWidth||p.Y<48||p.Y>ActualHeight-BottomInset)continue;
            if(layer==MapLayer.Comparison&&row.Layer==MapLayer.Wind)dc.DrawLine(new Pen(Brushes.SlateGray,0.8),Project(row.Longitude!.Value,row.Latitude!.Value),p);
            double radius=row.Id==selected?8:row.Layer==MapLayer.Traffic?4:6;
            var fill=MarkerBrush(row.Color);
            var outline=row.Id==selected?selectedPen:normalPen;
            if(row.Layer==MapLayer.Wind && WindDisplay.Arrow(row.DirectionDegrees,row.Value) is var arrow && arrow.HasValue){
                var v=new Vector(arrow.Value.X,arrow.Value.Y);var side=new Vector(-v.Y,v.X);
                var geometry=new StreamGeometry();
                using(var g=geometry.Open()){
                    g.BeginFigure(p+v*13,true,true);
                    g.PolyLineTo(new[]{p+v*3+side*6,p+v*3+side*2,p-v*10+side*2,p-v*10-side*2,p+v*3-side*2,p+v*3-side*6},true,false);
                }
                dc.DrawGeometry(fill,outline,geometry);
            } else if(row.Layer==MapLayer.Fire){
                var geometry=new StreamGeometry();
                using(var g=geometry.Open()){g.BeginFigure(new Point(p.X,p.Y-11),true,true);g.PolyLineTo(new[]{new Point(p.X+11,p.Y),new Point(p.X,p.Y+11),new Point(p.X-11,p.Y)},true,false);}
                dc.DrawGeometry(fill,outline,geometry);
                Text(dc,MapData.N(row.Value),new Point(p.X-(row.Value>=10?6:3),p.Y-6),Brushes.Black,9);
            } else if(layer==MapLayer.Comparison && row.Layer==MapLayer.Construction){
                var triangle=new StreamGeometry();
                using(var g=triangle.Open()){
                    g.BeginFigure(new Point(p.X,p.Y-radius-2),true,true);
                    g.LineTo(new Point(p.X+radius+2,p.Y+radius),true,false);
                    g.LineTo(new Point(p.X-radius-2,p.Y+radius),true,false);
                }
                dc.DrawGeometry(fill,outline,triangle);
            } else if(layer==MapLayer.Comparison && row.Layer==MapLayer.Parking){
                dc.DrawRoundedRectangle(fill,outline,new Rect(p.X-radius-1,p.Y-radius-1,2*radius+2,2*radius+2),2,2);
                dc.DrawText(parkingGlyph!,new Point(p.X-3.4,p.Y-7));
            } else if(layer==MapLayer.Comparison && row.Layer==MapLayer.Traffic){
                dc.DrawRoundedRectangle(fill,outline,new Rect(p.X-radius-3,p.Y-radius,2*radius+6,2*radius),radius,radius);
            } else dc.DrawEllipse(fill,outline,p,radius,radius);
            hits.Add((p,row));
            if(row.Id==selected && zoom>=(row.Layer==MapLayer.Fire?9:15)){
                var label=new Point(Math.Clamp(p.X+12,0,Math.Max(0,ActualWidth-230)),Math.Max(50,p.Y-25));
                dc.DrawRectangle(Brushes.White,new Pen(Brushes.LightGray,1),new Rect(label.X-3,label.Y-2,Math.Min(230,ActualWidth),24));
                Text(dc,row.Name.Length>18?row.Name[..18]+"…":row.Name,label,Brushes.Black,12);
            }
        }
        dc.Pop();
        dc.DrawRectangle(DarkTheme?Brushes.DarkSlateGray:Brushes.White,null,new Rect(0,0,ActualWidth,48));
        Text(dc,MapData.Title(layer),new Point(12,6),Brushes.DarkSlateGray,15);
        Text(dc,$"可定位 {rows.Count(r=>r.Located)} / {rows.Count} 筆 · z{zoom} · 點選標記查看詳細",new Point(12,28),Brushes.SlateGray,11);
        dc.DrawRectangle(DarkTheme?Brushes.DarkSlateGray:Brushes.White,null,new Rect(0,Math.Max(0,ActualHeight-BottomInset),ActualWidth,BottomInset));
        if(layer==MapLayer.Comparison){
            int i=0;
            foreach(var entryLayer in MapComparison.Layers){
                int column=i/LegendRows;
                double width=LegendRows==3?ActualWidth/2:ActualWidth;
                double left=column*width;
                double y=ActualHeight-BottomInset+4+(i++%LegendRows)*LegendLineHeight;
                string label=entryLayer switch {
                    MapLayer.Air=>"● 空品 μg/m³", MapLayer.Wind=>"➜ 風場 m/s", MapLayer.Fire=>"◆ 消防案件",
                    MapLayer.Construction=>"▲ 道路施工", MapLayer.Traffic=>"▬ 道路均速 km/h", MapLayer.Parking=>"▣ 停車場 P",
                    _=>MapData.LayerName(entryLayer)
                };
                bool enabled=visibleLayers.Contains(entryLayer);
                Text(dc,label,new Point(left+10,y),enabled?Brushes.DarkSlateGray:Brushes.Gray,10);
                double x=left+103;
                if(!enabled){Text(dc,"未勾選",new Point(x,y),Brushes.Gray,10);continue;}
                var legend=MapData.Legend(entryLayer);
                double step=Math.Clamp((width-107)/legend.Length,44,76);
                foreach(var entry in legend){
                    dc.DrawEllipse(MarkerBrush(entry.Color),null,new Point(x+4,y+7),4,4);
                    Text(dc,entry.Label,new Point(x+12,y),Brushes.DarkSlateGray,10);x+=step;
                }
            }
        } else {
            double x=12;
            foreach(var entry in MapData.Legend(layer)){
                dc.DrawEllipse(new SolidColorBrush((Color)ColorConverter.ConvertFromString(entry.Color)),null,new Point(x+4,ActualHeight-53),4,4);
                Text(dc,entry.Label,new Point(x+13,ActualHeight-61),Brushes.DarkSlateGray,10);x+=75;
            }
        }
        Text(dc,tileStatus,new Point(12,ActualHeight-39),Brushes.SlateGray,10);
        Text(dc,"© OpenStreetMap contributors · openstreetmap.org/copyright",new Point(12,ActualHeight-21),Brushes.DarkSlateGray,10);
    }
}
