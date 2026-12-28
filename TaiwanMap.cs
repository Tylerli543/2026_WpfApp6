using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using _2026_WpfApp6.Services;

namespace _2026_WpfApp6;

// Geographic coordinates are projected with longitude compressed at latitude 24 degrees.
// Natural Earth coastline is an overview, not a navigation/administrative-boundary map.
public sealed class TaiwanMap : FrameworkElement
{
    readonly List<List<Point>> rings = new();
    readonly List<(Point Point, MapMarker Row)> hits = new();
    List<MapMarker> rows = new();
    MapLayer layer;
    double zoom = 1;
    Vector pan;
    Point down, last;
    bool dragging;
    string? selected;
    public event Action<MapMarker>? MarkerSelected;
    public TaiwanMap()
    {
        ClipToBounds = true;
        Cursor = Cursors.Hand;
        try {
            using var doc = JsonDocument.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory,"Assets","taiwan.geojson")));
            foreach(var feature in doc.RootElement.GetProperty("features").EnumerateArray()) {
                var geometry = feature.GetProperty("geometry");
                var coordinates = geometry.GetProperty("coordinates");
                if (geometry.GetProperty("type").GetString() == "MultiPolygon")
                    foreach(var polygon in coordinates.EnumerateArray()) ReadPolygon(polygon);
                else ReadPolygon(coordinates);
            }
        } catch (Exception ex) when (ex is IOException or JsonException) { ToolTip = "底圖讀取失敗："+ex.Message; }
        MouseWheel += (_, e) => {
            var point=e.GetPosition(this); var old=zoom;
            zoom=Math.Clamp(zoom*(e.Delta>0?1.2:1/1.2),1,100);
            var center=new Point(ActualWidth/2,ActualHeight/2);
            pan=(point-center)-(point-center-pan)*(zoom/old);
            if(zoom==1) pan=new Vector();
            InvalidateVisual();e.Handled=true;
        };
        MouseLeftButtonDown += (_, e) => {down=last=e.GetPosition(this);dragging=true;CaptureMouse();e.Handled=true;};
        MouseMove += (_, e) => {if(dragging){var pos=e.GetPosition(this);pan+=pos-last;last=pos;InvalidateVisual();}};
        MouseLeftButtonUp += (_, e) => {
            if(!dragging)return; dragging=false;ReleaseMouseCapture();
            var pos=e.GetPosition(this);
            if((pos-down).Length<5 && pos.Y>48 && pos.Y<ActualHeight-52) {
                var close=hits.Where(h=>(h.Point-pos).Length<14).OrderBy(h=>(h.Point-pos).Length).ToList();
                var closest=close.FirstOrDefault();
                if(close.Count>1 && close[0].Row.Id==selected) closest=close[1];
                if(closest.Row!=null && (closest.Point-pos).Length<14){selected=closest.Row.Id;MarkerSelected?.Invoke(closest.Row);InvalidateVisual();}
            }
        };
        LostMouseCapture += (_,_)=>dragging=false;
        SizeChanged += (_,_)=>InvalidateVisual();
    }
    void ReadPolygon(JsonElement polygon) {
        foreach(var ring in polygon.EnumerateArray())
            rings.Add(ring.EnumerateArray().Select(p=>new Point(p[0].GetDouble(),p[1].GetDouble())).ToList());
    }
    public void SetRows(IEnumerable<MapMarker> values, MapLayer selectedLayer){rows=values.ToList();layer=selectedLayer;InvalidateVisual();}
    public void Reset(){zoom=1;pan=new Vector();InvalidateVisual();}
    public void SelectStation(string? station){selected=station;InvalidateVisual();}
    Point Project(double lon,double lat) {
        double scale=Math.Max(1,Math.Min((ActualWidth-55)/4.7,(ActualHeight-100)/5.2))*zoom;
        return new Point(ActualWidth/2+(lon-120.1)*0.914*scale+pan.X,ActualHeight/2-(lat-24.15)*scale+pan.Y);
    }
    public void FitRows() {
        var points=rows.Where(r=>r.Located).ToList();
        Reset(); if(points.Count==0)return;
        double lon=(points.Min(r=>r.Longitude!.Value)+points.Max(r=>r.Longitude!.Value))/2;
        double lat=(points.Min(r=>r.Latitude!.Value)+points.Max(r=>r.Latitude!.Value))/2;
        var a=Project(points.Min(r=>r.Longitude!.Value),points.Min(r=>r.Latitude!.Value));
        var b=Project(points.Max(r=>r.Longitude!.Value),points.Max(r=>r.Latitude!.Value));
        zoom=Math.Clamp(Math.Min((ActualWidth-90)/Math.Max(20,Math.Abs(a.X-b.X)),(ActualHeight-160)/Math.Max(20,Math.Abs(a.Y-b.Y))),1,100);
        pan=new Point(ActualWidth/2,ActualHeight/2)-Project(lon,lat);InvalidateVisual();
    }
    public void Focus(MapMarker marker) {
        selected=marker.Id;
        if(marker.Located) {
            var point=Project(marker.Longitude!.Value,marker.Latitude!.Value);
            if(point.X<20 || point.X>ActualWidth-20 || point.Y<65 || point.Y>ActualHeight-65)
                pan+=new Point(ActualWidth/2,ActualHeight/2)-point;
        }
        InvalidateVisual();
    }
    void Text(DrawingContext dc,string text,Point p,Brush color,double size=12) =>
        dc.DrawText(new FormattedText(text,CultureInfo.GetCultureInfo("zh-TW"),FlowDirection.LeftToRight,
            new Typeface("Microsoft JhengHei"),size,color,VisualTreeHelper.GetDpi(this).PixelsPerDip),p);
    protected override void OnRender(DrawingContext dc)
    {
        base.OnRender(dc);
        dc.DrawRectangle(new SolidColorBrush(Color.FromRgb(230,242,248)),null,new Rect(RenderSize));
        foreach(var ring in rings) {
            if(ring.Count<3)continue;
            var geometry=new StreamGeometry();
            using(var g=geometry.Open()){g.BeginFigure(Project(ring[0].X,ring[0].Y),true,true);g.PolyLineTo(ring.Skip(1).Select(p=>Project(p.X,p.Y)).ToArray(),true,false);}
            dc.DrawGeometry(new SolidColorBrush(Color.FromRgb(248,250,241)),new Pen(Brushes.SlateGray,0.7),geometry);
        }
        foreach(var label in new[]{("臺北",121.56,25.1),("臺中",120.67,24.15),("臺南",120.2,23.0),("高雄",120.3,22.63),("花蓮",121.60,23.99),("臺東",121.15,22.75),("澎湖",119.57,23.57),("金門",118.32,24.43),("馬祖",119.95,26.16)})
            Text(dc,label.Item1,Project(label.Item2,label.Item3)+new Vector(10,-18),Brushes.DarkSlateGray);
        hits.Clear();
        foreach(var row in rows.Where(r=>r.Located).OrderBy(r=>r.Id==selected)) {
            var p=Project(row.Longitude!.Value,row.Latitude!.Value);
            if(p.X<0 || p.X>ActualWidth || p.Y<48 || p.Y>ActualHeight-52) continue;
            dc.DrawEllipse(new SolidColorBrush((Color)ColorConverter.ConvertFromString(row.Color)),new Pen(row.Id==selected?Brushes.Black:Brushes.White,row.Id==selected?3:1.3),p,layer==MapLayer.Traffic?4:6,layer==MapLayer.Traffic?4:6);
            hits.Add((p,row));
        }
        dc.DrawRectangle(new SolidColorBrush(Color.FromArgb(235,255,255,255)),null,new Rect(0,0,ActualWidth,48));
        Text(dc,MapData.Title(layer),new Point(12,7),Brushes.DarkSlateGray,15);
        Text(dc,rows.Count==0?"尚無符合資料：請更新來源、設定金鑰或調整篩選。":$"可定位 {rows.Count(r=>r.Located)} / {rows.Count} 筆 · 點選標記查看詳細資料",new Point(12,28),Brushes.SlateGray,11);
        dc.DrawRectangle(Brushes.White,null,new Rect(0,Math.Max(0,ActualHeight-52),ActualWidth,52));
        double x=12;
        foreach(var entry in MapData.Legend(layer)) {
            dc.DrawEllipse(new SolidColorBrush((Color)ColorConverter.ConvertFromString(entry.Color)),null,new Point(x+4,ActualHeight-34),4,4);
            Text(dc,entry.Label,new Point(x+13,ActualHeight-42),Brushes.DarkSlateGray,10);x+=75;
        }
        Text(dc,"Made with Natural Earth · 離島位置依來源，非導航用途",new Point(12,ActualHeight-20),Brushes.SlateGray,10);
    }
}
