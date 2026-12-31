using Microsoft.Win32;
using OxyPlot;
using OxyPlot.Axes;
using OxyPlot.Series;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using _2026_WpfApp6.Models;
using _2026_WpfApp6.Services;

namespace _2026_WpfApp6;

public partial class MainWindow : Window
{
    readonly OpenDataService service = new();
    readonly CancellationTokenSource lifetime = new();
    readonly DispatcherTimer timer = new() { Interval = TimeSpan.FromMinutes(5) };
    Snapshot<AirRow>? air;
    Snapshot<WeatherRow>? weather;
    Snapshot<TrafficRow>? traffic;
    Snapshot<ParkingRow>? parking;
    bool ready, busy;
    readonly string[] counties = { "臺北市", "新北市", "桃園市", "臺中市", "臺南市", "高雄市", "基隆市", "新竹市", "新竹縣", "苗栗縣", "彰化縣", "南投縣", "雲林縣", "嘉義市", "嘉義縣", "屏東縣", "宜蘭縣", "花蓮縣", "臺東縣", "澎湖縣", "金門縣", "連江縣" };

    public MainWindow():this(null,false) { }
    internal MainWindow(string? mapPreferencesPath,bool skipRefresh)
    {
        mapPreferencesOverride=mapPreferencesPath;skipInitialRefresh=skipRefresh;
        InitializeComponent();
        InitializeApiKeys();InitializeNational();InitializeTdxKeys();
        AirCounty.ItemsSource = new[] { "全部縣市" }.Concat(counties);
        AirCounty.SelectedIndex = 0;
        WeatherCounty.ItemsSource = counties;
        WeatherCounty.SelectedItem = "臺南市";
        Road.ItemsSource = new[] { "全部道路" }; Road.SelectedIndex = 0;
        District.ItemsSource = new[] { "全部行政區" }; District.SelectedIndex = 0;
        ready = true;
        InitializeDisplay();InitializeTheme();
        timer.Tick += async (_, _) => { if (AutoRefresh.IsChecked == true) await RefreshAll(); };
        Closed += (_, _) => { timer.Stop(); lifetime.Cancel(); service.Dispose(); };
        RenderAll();
    }
    async void Window_Loaded(object sender, RoutedEventArgs e)
    {
        if(skipInitialRefresh)return;
        timer.Start();
        // Reproducible report capture: screenshots are rendered from the real WPF controls.
        if (Environment.GetCommandLineArgs().Contains("--capture-report"))
        {
            try { await CaptureReport(); }
            catch (Exception ex) {
                Directory.CreateDirectory("tmp");
                File.WriteAllText("tmp/capture-ver15-error.txt", ex.ToString());
                Application.Current.Shutdown(1);
                return;
            }
            Close();
            return;
        }
        await RefreshAll();
    }
    async void Refresh_Click(object sender, RoutedEventArgs e) => await RefreshAll();
    async Task RefreshAll()
    {
        if (busy) return;
        busy = true;
        RefreshButton.IsEnabled = OfflineButton.IsEnabled = ApplyKeysButton.IsEnabled = false;
        StatusText.Text = "各資料來源更新中…";
        var airKey = AirKey.Password; var weatherKey = WeatherKey.Password;
        try
        {
            await Task.WhenAll(
                Load(() => service.Air(airKey, lifetime.Token), s => air = s, AirStatus, "空品", s => Stamp(s, s.Rows.Select(r => r.Published), TimeSpan.FromHours(3))),
                Load(() => service.Weather(weatherKey, lifetime.Token), s => weather = s, WeatherStatus, "天氣", WeatherStamp),
                Load(() => service.Traffic(lifetime.Token), s => traffic = s, TrafficStatus, "道路車流", s => Stamp(s, s.Rows.Select(r => r.Published), TimeSpan.FromMinutes(10))),
                Load(LoadNationalParking, s => parking = s, ParkingStatus, "停車", ParkingStamp),
                Load(LoadConstruction, s=>construction=s, ConstructionStatus, "道路施工", s=>$"{s.Mode} · {s.Rows.Count} 筆 · 取得 {s.Retrieved:MM/dd HH:mm}"),
                Load(LoadNationalFire, s => fire = s, FireStatus, "消防", FireStamp));
            PopulateFilters();
            RenderAll();
            StatusText.Text = "更新完成；請查看各分頁來源狀態。Ctrl / Shift 可複選列後匯出。";
        }
        finally { busy = false; RefreshButton.IsEnabled = OfflineButton.IsEnabled = ApplyKeysButton.IsEnabled = true; }
    }
    async Task Load<T>(Func<Task<Snapshot<T>>> get, Action<Snapshot<T>> set, TextBlock label, string name, Func<Snapshot<T>, string> stamp)
    {
        var old = label.Text;
        label.Text = name + "：讀取中…";
        try { var result = await get(); set(result); label.Text = stamp(result); }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            var reason = ex switch {
                HttpRequestException h => h.StatusCode.HasValue ? $"HTTP {(int)h.StatusCode.Value}；請檢查授權碼或稍後重試。" : "無法連線；請檢查網路。",
                OperationCanceledException => "連線逾時或已取消。",
                System.Text.Json.JsonException => "JSON 格式不符或 API 回傳錯誤。",
                _ => ex.Message
            };
            label.Text = $"{name}更新失敗：{reason}  畫面若有資料為上次取得，非本次更新。";
            if (old.Contains("取得") || old.Contains("快照")) label.Text += "\n上次狀態：" + old.Split('\n')[0];
        }
    }
    static string Stamp<T>(Snapshot<T> s, IEnumerable<string> times, TimeSpan threshold)
    {
        var list = times.ToList();
        int stale = list.Count(t => DataTime.Freshness(t, threshold) == "來源資料偏舊");
        int unknown = list.Count(t => DataTime.Parse(t) == null);
        var valid = list.Select(DataTime.Parse).Where(t => t.HasValue).Select(t => t!.Value).ToList();
        var range = valid.Count == 0 ? "未知" : $"{valid.Min():MM/dd HH:mm} ~ {valid.Max():MM/dd HH:mm}";
        return $"{s.Mode} · {s.Rows.Count} 筆 · 取得 {s.Retrieved:MM/dd HH:mm} · 來源時間 {range} (+08:00) · 偏舊 {stale} / 時間未知 {unknown}";
    }
    static string WeatherStamp(Snapshot<WeatherRow> s) =>
        $"{s.Mode} · {s.Rows.Count} 筆 · 取得 {s.Retrieved:MM/dd HH:mm} · 預報有效期間 {s.Rows.Min(r => r.Start):MM/dd HH:mm} ~ {s.Rows.Max(r => r.End):MM/dd HH:mm} (+08:00)" +
        (s.Rows.Max(r => r.End) < DateTimeOffset.Now ? " · 所有預報已過期" : "");
    void PopulateFilters()
    {
        ready = false;
        SetOptions(Road, "全部道路", traffic?.Rows.Select(r => r.Road) ?? Array.Empty<string>());
        SetOptions(District, "全部行政區", parking?.Rows.Where(r=>ParkingCounty.SelectedIndex==0||r.County==ParkingCounty.SelectedItem as string).Select(r => r.District) ?? Array.Empty<string>());
        ready = true;
    }
    static void SetOptions(ComboBox box, string all, IEnumerable<string> values)
    {
        var previous = box.SelectedItem as string;
        var options = new[] { all }.Concat(values.Where(v => v != "").Distinct().OrderBy(v => v)).ToList();
        box.ItemsSource = options; box.SelectedItem = previous != null && options.Contains(previous) ? previous : all;
    }
    void ParkingCounty_Changed(object sender,SelectionChangedEventArgs e){if(ready){PopulateFilters();RenderAll();}}
    void Filter_Changed(object sender, SelectionChangedEventArgs e) { if (ready) RenderAll(); }
    void Search_Changed(object sender, TextChangedEventArgs e) { if (ready) RenderAll(); }
    void Available_Changed(object sender, RoutedEventArgs e) { if (ready) RenderAll(); }
    void Tab_Changed(object sender, SelectionChangedEventArgs e)
    {
        if (ready && e.Source == Tabs) StatusText.Text = "Ctrl / Shift 可複選資料列；匯出只包含選取列。圖表可滾輪縮放、滑鼠右鍵拖曳。";
    }
    static bool Contains(string text, string search) => text.Contains(search.Trim(), StringComparison.OrdinalIgnoreCase);
    void RenderAll()
    {
        if (!ready) return;
        var a = (air?.Rows ?? new()).Where(r => (AirCounty.SelectedIndex == 0 || r.County == AirCounty.SelectedItem as string) && Contains(r.Station, AirSearch.Text)).ToList();
        var w = (weather?.Rows ?? new()).Where(r => r.County == WeatherCounty.SelectedItem as string).OrderBy(r => r.Start).ToList();
        var t = (traffic?.Rows ?? new()).Where(r => (Road.SelectedIndex == 0 || r.Road == Road.SelectedItem as string) && Contains(r.Id + r.Mile, TrafficSearch.Text)).ToList();
        var p = (parking?.Rows ?? new()).Where(r => (ParkingCounty.SelectedIndex==0||r.County==ParkingCounty.SelectedItem as string) && (District.SelectedIndex == 0 || r.District == District.SelectedItem as string) && Contains(r.Name + r.Address, ParkingSearch.Text) && (AvailableOnly.IsChecked != true || r.Available > 0)).ToList();
        RenderMap();
        RenderContext();RenderConstruction();
        AirGrid.ItemsSource = a; WeatherGrid.ItemsSource = w; TrafficGrid.ItemsSource = t; ParkingGrid.ItemsSource = p;
        var average = a.Select(r => r.Pm25).Where(n => n.HasValue).ToList();
        AirKpi.Text = average.Count > 0 ? $"{average.Average():F1} μg/m³" : "尚無有效值";
        if (air != null && air.Mode != "線上取得") AirKpi.Text += " · 離線";
        var next = w.FirstOrDefault(r => r.End > DateTimeOffset.Now);
        WeatherKpi.Text = next?.Temperature is double temp ? $"{temp:F0} °C · {next.County}" : "尚無有效預報";
        if (weather?.Mode.Contains("合成") == true) WeatherKpi.Text = next?.Temperature is double synthetic ? $"{synthetic:F0} °C · 合成測試" : "合成測試 · 已過期";
        TrafficKpi.Text = $"{t.Count(r => r.Volume.HasValue):N0} 個偵測器";
        ParkingKpi.Text = p.Any(r => r.Available.HasValue) ? $"{p.Sum(r => r.Available ?? 0):N0} 格" : "尚無有效值";
        AirPlot.Model = Bars("測站 PM2.5 · 最高 12 站", "μg/m³", a.Where(r => r.Pm25.HasValue).OrderByDescending(r => r.Pm25).Take(12).Select(r => (r.Station, r.Pm25!.Value)), "#168F80");
        var regions = a.Where(r => r.Pm25.HasValue).GroupBy(r => r.County).Select(g => (g.Key, g.Average(r => r.Pm25!.Value))).OrderByDescending(r => r.Item2);
        RegionPlot.Model = Bars("縣市測站平均 · 最高 12 縣市", "μg/m³", regions.Take(12), "#437CA7");
        TrafficPlot.Model = Bars("車流最高 12 個偵測器 · 目前篩選結果", "輛 / 分鐘", t.Where(r => r.Volume.HasValue).OrderByDescending(r => r.Volume).Take(12).Select(r => ($"{r.Road} {r.Direction} {r.Mile}", r.Volume!.Value)), "#437CA7");
        ParkingPlot.Model = Bars("剩餘車位最多 12 場 · 一般小型車", "格", p.Where(r => r.Available.HasValue).OrderByDescending(r => r.Available).Take(12).Select(r => (r.Name, r.Available!.Value)), "#168F80");
        WeatherPlot.Model = WeatherChart(w);
    }
    PlotModel Model(string title) => new() { Title = title, TitleFontSize = 15, DefaultFont = "Microsoft JhengHei", DefaultFontSize = 11, TextColor = OxyColor.Parse(darkTheme?"#FFF2CF":"#292037"), PlotAreaBorderColor = OxyColor.Parse(darkTheme?"#59516C":"#AD9B90"), Background = OxyColor.Parse(darkTheme?"#242438":"#FFFAEB") };
    PlotModel Bars(string title, string unit, IEnumerable<(string Label, double Value)> values, string color)
    {
        var rows = values.Reverse().ToList();
        var model = Model(title);
        if (rows.Count == 0) model.Subtitle = "尚無有效資料；請更新、設定金鑰或調整篩選。";
        var categories = new CategoryAxis { Position = AxisPosition.Left, FontSize = 10 };
        categories.Labels.AddRange(rows.Select(r => r.Label));
        model.Axes.Add(categories);
        model.Axes.Add(new LinearAxis { Position = AxisPosition.Bottom, Title = unit, Minimum = 0, Maximum = rows.Count == 0 ? 10 : Math.Max(1, rows.Max(r => r.Value) * 1.15), MajorGridlineStyle = LineStyle.Dot });
        var bars = new BarSeries { FillColor = OxyColor.Parse(color), LabelPlacement = LabelPlacement.Outside, LabelFormatString = "{0:0.#}" };
        foreach (var row in rows) bars.Items.Add(new BarItem(row.Value));
        model.Series.Add(bars);
        return model;
    }
    PlotModel WeatherChart(List<WeatherRow> rows)
    {
        var model = Model("溫度與相對濕度 · 預報時序");
        if (rows.Count == 0) model.Subtitle = "請在設定填入氣象署 API 授權碼，再按更新。";
        model.Axes.Add(new DateTimeAxis { Position = AxisPosition.Bottom, StringFormat = "MM/dd", IntervalType = DateTimeIntervalType.Days, MajorStep = 1, Title = "預報日期（臺灣；每 12 小時一點）" });
        model.Axes.Add(new LinearAxis { Position = AxisPosition.Left, Title = "平均溫度 °C", Key = "temp", MajorGridlineStyle = LineStyle.Dot });
        model.Axes.Add(new LinearAxis { Position = AxisPosition.Right, Title = "平均相對濕度 %", Key = "rh", Minimum = 0, Maximum = 100 });
        var temp = new LineSeries { Title = "溫度 °C", YAxisKey = "temp", Color = OxyColor.Parse("#D68A39"), MarkerType = MarkerType.Circle, MarkerSize = 3 };
        var rh = new LineSeries { Title = "相對濕度 %", YAxisKey = "rh", Color = OxyColor.Parse("#437CA7"), LineStyle = LineStyle.Dash };
        foreach (var r in rows)
        {
            double x = DateTimeAxis.ToDouble(r.Start.DateTime);
            temp.Points.Add(new DataPoint(x, r.Temperature ?? double.NaN));
            rh.Points.Add(new DataPoint(x, r.Humidity ?? double.NaN));
        }
        model.Series.Add(temp); model.Series.Add(rh);
        return model;
    }
    void Offline_Click(object sender, RoutedEventArgs e)
    {
        if (busy) return;
        try
        {
            air = OpenDataService.Cache<AirRow>("air") ?? new Snapshot<AirRow>(
                DataParser.Air(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "data.json"))),
                "ver1 離線快照（非即時）", new DateTimeOffset(File.GetLastWriteTime(Path.Combine(AppContext.BaseDirectory, "data.json"))), OpenDataService.AirSource);
            weather = OpenDataService.Cache<WeatherRow>("weather") ?? weather;
            traffic = OpenDataService.Cache<TrafficRow>("traffic") ?? traffic;
            var offlineParking = LocalSnapshot.Read<ParkingRow>(Path.Combine(NationalFolder,"parking-national.json"));
            if (offlineParking != null) parking = offlineParking with { Mode="離線停車快取", Rows=offlineParking.Rows.Select(r=>r with{Mode="離線快取 · "+r.Mode}).ToList() };
            else parking ??= OpenDataService.Cache<ParkingRow>("parking");
            var offlineFire = LocalSnapshot.Read<FireRow>(Path.Combine(NationalFolder,"fire-national.json"));
            if (offlineFire != null) {
                fire=offlineFire with {Mode="離線消防快取",Rows=offlineFire.Rows.Select(r=>r with{Mode="離線快取 · "+r.Mode}).ToList()};
                FireStatus.Text=FireStamp(fire);
            }
            AirStatus.Text = Stamp(air, air.Rows.Select(r => r.Published), TimeSpan.FromHours(3));
            if (weather != null) WeatherStatus.Text = WeatherStamp(weather);
            if (traffic != null) TrafficStatus.Text = Stamp(traffic, traffic.Rows.Select(r => r.Published), TimeSpan.FromMinutes(10));
            if (parking != null) ParkingStatus.Text = ParkingStamp(parking);
            var storedConstruction=LocalSnapshot.Read<ConstructionRow>(Path.Combine(NationalFolder,"construction.json"));if(storedConstruction!=null){construction=storedConstruction with{Mode="離線施工快取"};ConstructionStatus.Text=$"離線施工快取 · 取得 {construction.Retrieved:g}";}
            PopulateFilters(); RenderAll();
            StatusText.Text = "已載入可用離線資料；各分頁標示來源模式及原始時間。";
        }
        catch (Exception ex) { StatusText.Text = "離線資料無法讀取：" + ex.Message; }
    }
    DataGrid? CurrentGrid => Tabs.SelectedIndex switch { 0 => AirGrid, 1 => WeatherGrid, 2 => TrafficGrid, 3 => ParkingGrid, 4 => MapGrid, 5 => ConstructionGrid, _ => null };
    void SelectAll_Click(object sender, RoutedEventArgs e) => CurrentGrid?.SelectAll();
    void Export_Click(object sender, RoutedEventArgs e)
    {
        var rows = CurrentGrid?.SelectedItems.Cast<object>().ToList() ?? new();
        if (rows.Count == 0) { StatusText.Text = "請先在資料表選取一列或多列；未選取時不會自動匯出全部。"; return; }
        var dialog = new SaveFileDialog { Filter = "CSV 檔案 (*.csv)|*.csv|JSON 檔案 (*.json)|*.json", FileName = $"CityLens-{DateTime.Now:yyyyMMdd-HHmm}", AddExtension = true };
        if (dialog.ShowDialog(this) != true) return;
        try
        {
            if(Tabs.SelectedIndex==4) {
                ExportService.WriteMap(dialog.FileName,rows.Cast<MapMarker>().ToList());
                StatusText.Text=$"已匯出 {rows.Count} 筆地圖資料，各列保留自己的圖層、來源與時間。";return;
            }
            var (source, mode, retrieved) = Tabs.SelectedIndex switch {
                0 => (air!.Source, air.Mode, air.Retrieved),
                1 => (weather!.Source, weather.Mode, weather.Retrieved),
                5 => (construction!.Source,construction.Mode,construction.Retrieved),
                2 => (traffic!.Source, traffic.Mode, traffic.Retrieved),
                _ => (parking!.Source, parking.Mode, parking.Retrieved)
            };
            ExportService.Write(dialog.FileName, rows, source, mode, retrieved);
            StatusText.Text = $"已匯出 {rows.Count} 筆至 {dialog.FileName}";
        }
        catch (Exception ex) { StatusText.Text = "匯出失敗：" + ex.Message; }
    }
    void OpenLink_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: string url })
            try { Process.Start(new ProcessStartInfo(url) { UseShellExecute = true }); }
            catch (Exception ex) { StatusText.Text = "無法開啟連結：" + ex.Message; }
    }
    void Screenshot_Click(object sender, RoutedEventArgs e)
    {
        if (!CanCaptureCurrentView) { StatusText.Text = "API 金鑰頁不提供程式內截圖，請切換設定分頁或關閉設定。"; return; }
        var dialog = new SaveFileDialog { Filter = "PNG 圖片 (*.png)|*.png", FileName = $"CityLens-{Tabs.SelectedIndex + 1}.png" };
        if (dialog.ShowDialog(this) != true) return;
        try { SaveScreenshot(dialog.FileName); StatusText.Text = "畫面已儲存：" + dialog.FileName; }
        catch (Exception ex) { StatusText.Text = "儲存畫面失敗：" + ex.Message; }
    }
    void SaveScreenshot(string path)
    {
        if(!CanCaptureCurrentView) throw new InvalidOperationException("API 金鑰頁不提供程式內截圖。");
        var visual = DisplayOverlay.Visibility==Visibility.Visible || ContextOverlay.Visibility==Visibility.Visible ? WindowRoot : DashboardRoot;
        visual.UpdateLayout();
        double dpi = preferences.ExportDpi;
        var bmp = new RenderTargetBitmap((int)Math.Ceiling(visual.ActualWidth*dpi/96), (int)Math.Ceiling(visual.ActualHeight*dpi/96), dpi, dpi, PixelFormats.Pbgra32);
        var drawing = new DrawingVisual();
        using (var dc = drawing.RenderOpen())
        {
            var bounds = new Rect(0, 0, visual.ActualWidth, visual.ActualHeight);
            dc.DrawRectangle(new SolidColorBrush(Color.FromRgb(242, 245, 248)), null, bounds);
            dc.DrawRectangle(new VisualBrush(visual), null, bounds);
        }
        bmp.Render(drawing);
        var encoder = new PngBitmapEncoder(); encoder.Frames.Add(BitmapFrame.Create(bmp));
        using var stream = File.Create(path); encoder.Save(stream);
    }
    async Task CaptureReport()
    {
        await RefreshAll();
        // The bundled ver1 snapshot is explicitly labelled; weather is a clearly marked synthetic fixture.
        if (air == null) {
            air = new(DataParser.Air(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "data.json"))), "ver1 離線快照（非即時）", DateTimeOffset.Now, OpenDataService.AirSource);
            AirStatus.Text = Stamp(air, air.Rows.Select(r => r.Published), TimeSpan.FromHours(3));
        }
        if (weather == null) {
            var fixture = Path.Combine(AppContext.BaseDirectory, "samples", "weather-fixture.json");
            if (File.Exists(fixture)) {
                weather = new(DataParser.Weather(File.ReadAllText(fixture)), "合成測試資料（非實際天氣預報）", DateTimeOffset.Now, "samples/weather-fixture.json");
                WeatherStatus.Text = WeatherStamp(weather);
            }
        }
        PopulateFilters(); RenderAll();
        var folder = Path.Combine(Directory.GetCurrentDirectory(), "docs", "screenshots-ver15");
        Directory.CreateDirectory(folder);
        if(DisplayOverlay.Visibility!=Visibility.Collapsed || LayoutChoice.IsVisible) throw new InvalidOperationException("顯示設定應預設收合");
        if(Tabs.Items.Count!=6 || SettingsTabs.Items.Count!=3) throw new InvalidOperationException("主頁及齒輪分頁數量錯誤");
        if(AirKey.IsVisible || WeatherKey.IsVisible || OfflineButton.IsVisible) throw new InvalidOperationException("設定控制項不應顯示於主頁");
        AirCounty.SelectedItem = "臺南市";
        if (AirGrid.Items.Cast<AirRow>().Any(r => r.County != "臺南市")) throw new InvalidOperationException("縣市篩選驗證失敗");
        AirCounty.SelectedIndex = 0;
        ParkingSearch.Text = "海安";
        if (ParkingGrid.Items.Cast<ParkingRow>().Any(r => !Contains(r.Name + r.Address, "海安"))) throw new InvalidOperationException("停車搜尋驗證失敗");
        ParkingSearch.Text = "";
        if (parking?.Rows.Count >= 2)
        {
            var selected = parking.Rows.Take(2).Cast<object>().ToList();
            var exportFolder = Path.Combine(Directory.GetCurrentDirectory(), "docs", "export-examples");
            Directory.CreateDirectory(exportFolder);
            ExportService.Write(Path.Combine(exportFolder, "selected-parking.csv"), selected, parking.Source, parking.Mode, parking.Retrieved);
            ExportService.Write(Path.Combine(exportFolder, "selected-parking.json"), selected, parking.Source, parking.Mode, parking.Retrieved);
        }
        await CaptureVer13(folder);
        await CaptureMobilityOverlay(folder);
        for (int i = 0; i < 5; i++) {
            Tabs.SelectedIndex = i; UpdateLayout();
            if (i == 3 && ParkingGrid.Items.Count >= 2) { ParkingGrid.SelectedItems.Add(ParkingGrid.Items[0]); ParkingGrid.SelectedItems.Add(ParkingGrid.Items[1]); }
            await Dispatcher.InvokeAsync(() => { }, DispatcherPriority.ApplicationIdle);
            await Task.Delay(500);
            SaveScreenshot(Path.Combine(folder, $"{i + 1}.png"));
        }
        Tabs.SelectedIndex=4;
        for(int layer=0;layer<4;layer++) {
            MapLayerChoice.SelectedIndex=layer;UpdateLayout();
            await Dispatcher.InvokeAsync(()=>{},DispatcherPriority.ApplicationIdle);
            if(mapRows.Count==0) throw new InvalidOperationException("圖層測試沒有資料："+layer);
            var first=mapRows.FirstOrDefault(r=>r.Located)??mapRows[0];
            MapGrid.SelectedItem=first;
            if(MapDetail.Text != first.Details) throw new InvalidOperationException("詳細資料未連動");
            if(MapNavigateButton.IsEnabled!=(layer==3 && first.Located)) throw new InvalidOperationException("導航按鈕圖層狀態錯誤");
            if(layer==3 && SelectedMapDestination!=ParkingNavigation.Destination(first.Longitude,first.Latitude)) throw new InvalidOperationException("地圖導航目的地錯誤");
            if(first.Located) {
                if(!MapView.ShowStreet(first) || MapView.ZoomLevel!=17) throw new InvalidOperationException("街道定位縮放失敗");
                MapView.ZoomBy(20);
                if(MapView.ZoomLevel!=19) throw new InvalidOperationException("縮放上限失敗");
                MapView.ZoomBy(-30);
                if(MapView.ZoomLevel!=5) throw new InvalidOperationException("縮放下限失敗");
                MapView.Reset();
            }
            if(layer==3) MapView.FitRows();
            await Task.Delay(200);
            SaveScreenshot(Path.Combine(folder,$"map-{layer}.png"));
            ExportService.Write(Path.Combine(folder,$"map-{layer}.json"),new List<object>{first},first.Source,first.Mode,first.Retrieved);
        }
        await CaptureVer10Maps(folder);
        await CaptureVer11Overlay(folder);
        await CaptureVer12Persistence(folder);
        MapLayerChoice.SelectedIndex=0;
        if(MapNavigateButton.Visibility!=Visibility.Collapsed || SelectedMapDestination!=null) throw new InvalidOperationException("非停車圖層不應導航");
        Tabs.SelectedIndex=3; ParkingGrid.SelectedItem=parking!.Rows.First(r=>ParkingNavigation.Destination(r.Longitude,r.Latitude)!=null);
        if(!ParkingNavigateButton.IsEnabled || SelectedParkingDestination==null) throw new InvalidOperationException("停車列表導航未啟用");
        ParkingGrid.UnselectAll();
        if(ParkingNavigateButton.IsEnabled || SelectedParkingDestination!=null) throw new InvalidOperationException("取消選取後仍能導航");
        var saved = JsonSerializer.Serialize(preferences);
        Tabs.SelectedIndex=0; LayoutChoice.SelectedIndex=1;
        UpdateLayout(); await Task.Delay(250);
        if(panes.Any(p=>p.Host.ColumnDefinitions.Count!=3)) throw new InvalidOperationException("左右版面驗證失敗");
        SaveScreenshot(Path.Combine(folder,"6-layout.png"));
        LayoutChoice.SelectedIndex=2; UpdateLayout();
        if(panes.Any(p=>p.Host.RowDefinitions.Count!=3)) throw new InvalidOperationException("圖表優先版面驗證失敗");
        ScaleChoice.SelectedItem=150; Tabs.SelectedIndex=4; UpdateLayout();
        if(DashboardRoot.LayoutTransform is not ScaleTransform st || st.ScaleX!=1.5) throw new InvalidOperationException("縮放驗證失敗");
        SaveScreenshot(Path.Combine(folder,"7-scale150.png"));
        ScaleChoice.SelectedItem=100; UpdateLayout();
        foreach(int dpi in new[]{96,192,300}) {
            DpiChoice.SelectedItem=dpi; UpdateLayout();
            string imagePath=Path.Combine(folder,$"dpi-{dpi}.png"); SaveScreenshot(imagePath);
            using var stream=File.OpenRead(imagePath);
            var frame=BitmapDecoder.Create(stream,BitmapCreateOptions.None,BitmapCacheOption.OnLoad).Frames[0];
            if(frame.PixelWidth!=(int)Math.Ceiling(DashboardRoot.ActualWidth*dpi/96) || Math.Abs(frame.DpiX-dpi)>1)
                throw new InvalidOperationException("DPI 輸出驗證失敗");
        }
        preferences=JsonSerializer.Deserialize<DisplayPreferences>(saved)!;
        displayReady=false; LayoutChoice.SelectedIndex=preferences.Layout;ScaleChoice.SelectedItem=preferences.Scale;DpiChoice.SelectedItem=preferences.ExportDpi;
        displayReady=true;ApplyDisplay();SaveDisplay();
        Tabs.SelectedIndex=0;
        await CaptureContextReport(folder);
        OpenDisplaySettings_Click(this,new RoutedEventArgs());UpdateLayout();
        if(!LayoutChoice.IsVisible || DisplayOverlay.Visibility!=Visibility.Visible) throw new InvalidOperationException("齒輪設定未開啟");
        SaveScreenshot(Path.Combine(folder,"settings-panel.png"));
        SettingsTabs.SelectedIndex=1;UpdateLayout();
        if(!AirKey.IsVisible || !WeatherKey.IsVisible || !ApplyKeysButton.IsVisible || CanCaptureCurrentView || SettingsScreenshotButton.IsEnabled)
            throw new InvalidOperationException("API 分頁或截圖保護失敗");
        bool blocked=false;
        string blockedPath=Path.Combine(folder,"api-must-not-exist.png");
        try {SaveScreenshot(blockedPath);}catch(InvalidOperationException){blocked=true;}
        if(!blocked || File.Exists(blockedPath)) throw new InvalidOperationException("API 頁面意外輸出圖片");
        await Task.WhenAll(TestApiKey(ApiProvider.Air),TestApiKey(ApiProvider.Weather));
        if(!AirTestStatus.Text.Contains("請先輸入")||!WeatherTestStatus.Text.Contains("請先輸入")||!TestAirButton.IsEnabled||!TestWeatherButton.IsEnabled)
            throw new InvalidOperationException("空白金鑰測試或按鈕狀態錯誤");
        // Local-only placeholder values: never call the update handler with these values.
        string savedAirKey=AirKey.Password,savedWeatherKey=WeatherKey.Password;
        int oldAirRevision=airRevision,oldWeatherRevision=weatherRevision;
        AirKey.Password="LOCAL-TEST-AIR";WeatherKey.Password="LOCAL-TEST-WEATHER";
        ShowKeyTestResult(ApiProvider.Air,oldAirRevision,new(true,"舊輸入的結果不應顯示"));
        ShowKeyTestResult(ApiProvider.Weather,oldWeatherRevision,new(true,"舊輸入的結果不應顯示"));
        if(!AirTestStatus.Text.Contains("尚未測試")||!WeatherTestStatus.Text.Contains("尚未測試"))throw new InvalidOperationException("修改金鑰未清除舊測試結果");
        CloseDisplaySettings_Click(this,new RoutedEventArgs());
        OpenDisplaySettings_Click(this,new RoutedEventArgs());
        if(AirKey.Password!="LOCAL-TEST-AIR" || WeatherKey.Password!="LOCAL-TEST-WEATHER") throw new InvalidOperationException("關閉設定遺失本次金鑰");
        SaveDisplay();
        if(File.ReadAllText(preferencesPath).Contains("LOCAL-TEST")) throw new InvalidOperationException("顯示設定不應保存金鑰");
        RememberApiKeys.IsChecked=true;
        SaveApiKeys_Click(this,new RoutedEventArgs());
        if(keyStore.Load().Keys!=new ApiKeys("LOCAL-TEST-AIR","LOCAL-TEST-WEATHER")) throw new InvalidOperationException("記住金鑰未儲存");
        AirKey.Clear();WeatherKey.Clear();LoadApiKeys(false);
        if(AirKey.Password!="LOCAL-TEST-AIR" || WeatherKey.Password!="LOCAL-TEST-WEATHER" || RememberApiKeys.IsChecked!=true)
            throw new InvalidOperationException("儲存的金鑰未自動載入");
        RememberApiKeys.IsChecked=false;
        if(keyStore.Load().Keys!=null || AirKey.Password!="LOCAL-TEST-AIR") throw new InvalidOperationException("取消記住未清除儲存或遺失本次輸入");
        RememberApiKeys.IsChecked=true;SaveApiKeys_Click(this,new RoutedEventArgs());
        ClearApiKeys_Click(this,new RoutedEventArgs());
        if(keyStore.Load().Keys!=null || AirKey.Password!="" || WeatherKey.Password!="" || RememberApiKeys.IsChecked==true)
            throw new InvalidOperationException("清除金鑰失敗");
        AirKey.Password=savedAirKey;WeatherKey.Password=savedWeatherKey;
        SettingsTabs.SelectedIndex=2;UpdateLayout();
        if(!OfflineButton.IsVisible || AirKey.IsVisible || !CanCaptureCurrentView || !SettingsScreenshotButton.IsEnabled)
            throw new InvalidOperationException("資料來源分頁或截圖狀態錯誤");
        SaveScreenshot(Path.Combine(folder,"settings-sources.png"));
        CloseDisplaySettings_Click(this,new RoutedEventArgs());
        if(LayoutChoice.IsVisible || DisplayOverlay.Visibility!=Visibility.Collapsed) throw new InvalidOperationException("設定未關閉");
        var restored=JsonSerializer.Deserialize<DisplayPreferences>(File.ReadAllText(preferencesPath))!;
        if(restored.Scale!=preferences.Scale || restored.ExportDpi!=preferences.ExportDpi || restored.Layout!=preferences.Layout) throw new InvalidOperationException("版面儲存驗證失敗");
        if(MapView.LoadedTileCount!=0) throw new InvalidOperationException("自動測試不應下載道路圖磚");
        File.WriteAllText(Path.Combine(folder,"ver12-verification.txt"),"PASS: independent blank-key tests without network, button recovery, changed-input result invalidation, late result rejected; API screenshots still blocked; context open/close; default smoke filter and all-cases switch; synthetic wind 33.3% display with explicit synthetic label; selected fire export with district only; existing regression verification in verification.txt.");
        File.WriteAllText(Path.Combine(folder,"verification.txt"),"PASS: isolated synthetic-key save, startup reload, uncheck-forget and clear button; no real stored/environment keys used by capture; six data/map main tabs and three gear settings tabs; settings hidden on main page; API fields/apply button in gear; API screenshot blocked before writing file; keys retained in memory across closing/reopening and excluded from display preferences; sources/offline button accessible; safe settings screenshots; navigation destination and button state for parking table/map; disabled after deselection and hidden for non-parking layers; gear settings hidden/open/close; original four map layers, detail selection and per-layer export; street focus z17 and zoom limits 5-19; no automatic tile downloads; map data/filter; horizontal/chart-first layouts; 150% scale; 96/192/300 DPI dimensions and metadata; preferences round-trip. Browser launch is not invoked by automation.");
    }
}
