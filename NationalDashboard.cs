using System;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using _2026_WpfApp6.Models;
using _2026_WpfApp6.Services;
namespace _2026_WpfApp6;
public partial class MainWindow
{
    readonly HttpClient nationalHttp=new(){Timeout=TimeSpan.FromSeconds(25)};
    readonly CountyBoundaries countyBoundaries=new(Path.Combine(AppContext.BaseDirectory,"Assets","taiwan-county-areas.json"));
    NationalParkingService nationalParking=null!;
    NationalFireService nationalFire=null!;
    Snapshot<ConstructionRow>? construction;
    bool CaptureMode=>Environment.GetCommandLineArgs().Contains("--capture-report");
    string NationalFolder=>CaptureMode?Path.Combine(Directory.GetCurrentDirectory(),"tmp","national-capture"):Path.Combine(OpenDataService.LocalFolder,"national");
    void InitializeNational()
    {
        nationalHttp.DefaultRequestHeaders.UserAgent.ParseAdd("CityLens/15.0");
        nationalParking=new(nationalHttp,NationalFolder);nationalFire=new(nationalHttp,NationalFolder,districtLocations);
        ParkingCounty.ItemsSource=new[]{"全臺"}.Concat(CityCatalog.All.Select(c=>c.Name));ParkingCounty.SelectedIndex=0;
        ConstructionCounty.ItemsSource=new[]{"全臺","縣市未提供"}.Concat(CityCatalog.All.Select(c=>c.Name));ConstructionCounty.SelectedIndex=0;
        Closed+=(_,_)=>nationalHttp.Dispose();
    }
    async Task<Snapshot<ParkingRow>> LoadNationalParking()
    {
        var result=await nationalParking.Load(TdxId.Password,TdxSecret.Password,new Progress<string>(s=>ParkingStatus.Text=s),lifetime.Token);
        if(result.Rows.Count>0) LocalSnapshot.Save(Path.Combine(NationalFolder,"parking-national.json"),result);
        UpdateCoverage();return result;
    }
    async Task<Snapshot<FireRow>> LoadNationalFire(){var result=await nationalFire.Load(lifetime.Token);if(nationalFire.Coverage.Any(c=>c.Status.StartsWith("取得成功"))) LocalSnapshot.Save(Path.Combine(NationalFolder,"fire-national.json"),result);UpdateCoverage();return result;}
    async Task<Snapshot<ConstructionRow>> LoadConstruction()
    {
        string json=await nationalHttp.GetStringAsync("https://rtr.pbs.gov.tw/NMP103_PbsWS/resources/roadData/opendata",lifetime.Token);
        var snapshot=new Snapshot<ConstructionRow>(NationalParsers.Construction(json,countyBoundaries),"警廣道路施工通報（非所有工地）",DateTimeOffset.Now,"https://data.gov.tw/dataset/15221");
        LocalSnapshot.Save(Path.Combine(NationalFolder,"construction.json"),snapshot);return snapshot;
    }
    void UpdateCoverage(){CoverageGrid.ItemsSource=nationalParking.Coverage.Concat(nationalFire.Coverage).ToList();}
    string ParkingStamp(Snapshot<ParkingRow> s)=>$"{s.Mode} · {s.Rows.Count} 場／{s.Rows.Select(r=>r.County).Distinct().Count()} 縣市 · 自小客車剩餘位有效 {s.Rows.Count(r=>r.Available.HasValue)} 場\n各地涵蓋及失敗原因請見齒輪→資料來源；灰色未知不等於已滿。";
    string FireStamp(Snapshot<FireRow> s)=>$"{s.Mode} · {s.Rows.Count} 筆／{s.Rows.Select(r=>r.County).Distinct().Count()} 縣市有資料\n已接入 {NationalFireService.Providers.Length}/22 縣市來源；各地取得狀態見齒輪。公開清單非完整出勤統計，無資料不代表無火災。";
    void RenderConstruction()
    {
        var rows=(construction?.Rows??new()).Where(r=>(ConstructionCounty.SelectedIndex==0||r.County==ConstructionCounty.SelectedItem as string)&&Contains(r.Road+r.Area+r.Description,ConstructionSearch.Text)).ToList();
        ConstructionGrid.ItemsSource=rows;
        ConstructionPlot.Model=Bars("道路施工通報 · 縣市筆數（非工地總數）","筆",rows.GroupBy(r=>r.County).Select(g=>(g.Key,(double)g.Count())).OrderByDescending(x=>x.Item2).Take(12),"#C98735");
    }
    void ShowCoverage_Click(object sender,RoutedEventArgs e){SettingsTabs.SelectedIndex=2;OpenDisplaySettings_Click(sender,e);CoverageGrid.BringIntoView();}
}
