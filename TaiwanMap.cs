using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using _2026_WpfApp6.Models;

namespace _2026_WpfApp6;

// Geographic coordinates are projected with longitude compressed at latitude 24 degrees.
// Natural Earth coastline is an overview, not a navigation/administrative-boundary map.
public sealed class TaiwanMap : FrameworkElement
{
    readonly List<List<Point>> rings = new();
    readonly List<(Point Point, AirRow Row)> hits = new();
    List<AirRow> rows = new();
    double zoom = 1;
    Vector pan;
    Point down, last;
    bool dragging;
    string? selected;
    public event Action<AirRow>? StationSelected;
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
            zoom=Math.Clamp(zoom*(e.Delta>0?1.2:1/1.2),1,8);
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
            if((pos-down).Length<5) {
                var closest=hits.OrderBy(h=>(h.Point-pos).Length).FirstOrDefault();
                if(closest.Row!=null && (closest.Point-pos).Length<14){selected=closest.Row.Station;StationSelected?.Invoke(closest.Row);InvalidateVisual();}
            }
        };
        LostMouseCapture += (_,_)=>dragging=false;
        SizeChanged += (_,_)=>InvalidateVisual();
    }
    void ReadPolygon(JsonElement polygon) {
        foreach(var ring in polygon.EnumerateArray())
            rings.Add(ring.EnumerateArray().Select(p=>new Point(p[0].GetDouble(),p[1].GetDouble())).ToList());
    }
    public void SetRows(IEnumerable<AirRow> values){rows=values.ToList();InvalidateVisual();}
    public void Reset(){zoom=1;pan=new Vector();InvalidateVisual();}
    public void SelectStation(string? station){selected=station;InvalidateVisual();}
    Point Project(double lon,double lat) {
        double scale=Math.Max(1,Math.Min((ActualWidth-55)/4.7,(ActualHeight-100)/5.2))*zoom;
        return new Point(ActualWidth/2+(lon-120.1)*0.914*scale+pan.X,ActualHeight/2-(lat-24.15)*scale+pan.Y);
    }
    static Brush ColorFor(double? pm) => new SolidColorBrush((Color)ColorConverter.ConvertFromString(
        pm==null?"#8995A3":pm<10?"#57C6BA":pm<25?"#168F80":pm<50?"#E5A83E":"#C65755"));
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
        foreach(var row in rows.Where(r=>r.Longitude is >=117.5 and <=123 && r.Latitude is >=21 and <=27)) {
            var p=Project(row.Longitude!.Value,row.Latitude!.Value);
            dc.DrawEllipse(ColorFor(row.Pm25),new Pen(row.Station==selected?Brushes.Black:Brushes.White,row.Station==selected?3:1.3),p,6,6);
            hits.Add((p,row));
        }
        dc.DrawRectangle(new SolidColorBrush(Color.FromArgb(235,255,255,255)),null,new Rect(0,0,ActualWidth,48));
        Text(dc,"臺灣測站分布 · PM2.5 (μg/m³)",new Point(12,7),Brushes.DarkSlateGray,15);
        Text(dc,rows.Count==0?"尚無資料：請更新空品或手動載入離線快照。":$"可定位 {hits.Count} / {rows.Count} 站 · 輪廓非行政區邊界",new Point(12,28),Brushes.SlateGray,11);
        dc.DrawRectangle(Brushes.White,null,new Rect(0,Math.Max(0,ActualHeight-52),ActualWidth,52));
        double x=12;
        foreach(var entry in new (string,double?)[]{("<10",5),("10–<25",15),("25–<50",35),("≥50",60),("未知",null)}) {
            dc.DrawEllipse(ColorFor(entry.Item2),null,new Point(x+4,ActualHeight-34),4,4);
            Text(dc,entry.Item1,new Point(x+13,ActualHeight-42),Brushes.DarkSlateGray,10);x+=75;
        }
        Text(dc,"Made with Natural Earth · 離島位置依來源，非導航用途",new Point(12,ActualHeight-20),Brushes.SlateGray,10);
    }
}
