using System;
using System.Linq;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.IO;
using System.Threading.Tasks;
using Microsoft.Win32;
using _2026_WpfApp6.Models;
using _2026_WpfApp6.Services;

namespace _2026_WpfApp6;
public partial class MainWindow
{
    Snapshot<FireRow>? fire;
    async Task CaptureContextReport(string folder)
    {
        OpenContext_Click(this,new RoutedEventArgs());UpdateLayout();await Task.Delay(200);
        if(!ContextOverlay.IsVisible||FireGrid.Items.Cast<FireRow>().Any(r=>!r.SmokeRelated))throw new InvalidOperationException("空品因素面板或消防預設篩選錯誤");
        SaveScreenshot(Path.Combine(folder,"air-context.png"));
        SmokeOnly.IsChecked=false;
        if(FireGrid.Items.Count!=(fire?.Rows.Count??0))throw new InvalidOperationException("消防全部案件篩選錯誤");
        SmokeOnly.IsChecked=true;
        if(fire?.Rows.Count>0)ExportService.Write(Path.Combine(folder,"fire-selected.json"),fire.Rows.Take(1).Cast<object>().ToList(),fire.Source,fire.Mode,fire.Retrieved);
        var previous=air;
        air=new(new(){
            new("臺南市","合成 A",20,45,"合成測試",DateTimeOffset.Now.ToString("o"),120.2,23,1,45),
            new("臺南市","合成 B",30,50,"合成測試",DateTimeOffset.Now.ToString("o"),120.3,23.1,3,225),
            new("臺南市","合成 C",15,40,"合成測試",DateTimeOffset.Now.ToString("o"),120.4,23.2,2,90)
        },"合成風場測試（非實際觀測）",DateTimeOffset.Now,"local synthetic UI verification");
        RenderContext();UpdateLayout();await Task.Delay(200);
        if(!WindSummaryText.Text.Contains("33.3%"))throw new InvalidOperationException("風場百分比未顯示");
        SaveScreenshot(Path.Combine(folder,"air-context-synthetic.png"));
        air=previous;RenderContext();CloseContext_Click(this,new RoutedEventArgs());
    }
    void OpenContext_Click(object sender,RoutedEventArgs e)
    {
        RenderContext();ContextOverlay.Visibility=Visibility.Visible;
        System.Windows.Input.KeyboardNavigation.SetTabNavigation(ContextOverlay,System.Windows.Input.KeyboardNavigationMode.Cycle);
        ContextCloseButton.Focus();
    }
    void CloseContext_Click(object sender,RoutedEventArgs e){ContextOverlay.Visibility=Visibility.Collapsed;ContextButton.Focus();}
    void FireFilter_Changed(object sender,RoutedEventArgs e){if(ready)RenderContext();}
    void RenderContext()
    {
        var rows=(air?.Rows??new()).Where(r=>(AirCounty.SelectedIndex==0||r.County==AirCounty.SelectedItem as string)&&Contains(r.Station,AirSearch.Text)).ToList();
        var summary=AirContext.Summarize(rows,DateTimeOffset.Now);
        WindSummaryText.Text=summary.Description;
        WindDataStatus.Text=$"範圍：{AirCounty.SelectedItem}／測站搜尋「{AirSearch.Text}」\n{(air==null?"尚無空品資料":$"{air.Mode} · 取得 {air.Retrieved:MM/dd HH:mm}")}\n僅計入來源時間 3 小時內的測站；未知、過期與未來異常時間排除。";
        var bars=new List<(string,double)>();
        if(summary.DirectionCount>0){bars.Add(("偏東北風",100.0*summary.NorthEast/summary.DirectionCount));bars.Add(("偏西南風",100.0*summary.SouthWest/summary.DirectionCount));}
        if(summary.SpeedCount>0)bars.Add(("弱風",100.0*summary.Weak/summary.SpeedCount));
        WindPlot.Model=Bars("測站占比（非污染貢獻率）","%",bars,"#168F80");
        WindPlot.Model.Axes.OfType<OxyPlot.Axes.LinearAxis>().First().Maximum=100;
        var events=(fire?.Rows??new()).Where(r=>(AirCounty.SelectedIndex==0||r.County==AirCounty.SelectedItem as string)&&(SmokeOnly.IsChecked!=true||r.SmokeRelated)).OrderByDescending(r=>DataTime.Parse(r.Accepted)).ToList();
        FireGrid.ItemsSource=events;
        FireCount.Text=$"顯示 {events.Count} 筆／公開頁 {fire?.Rows.Count??0} 筆；僅供事件對照，無法推算煙霧排放量或污染占比。";
    }
    void ExportFire_Click(object sender,RoutedEventArgs e)
    {
        var selected=FireGrid.SelectedItems.Cast<object>().ToList();
        if(selected.Count==0||fire==null){ContextActionStatus.Text="請先在消防列表選取資料列（Ctrl / Shift 可複選）。";return;}
        var dialog=new SaveFileDialog{Filter="JSON|*.json|CSV|*.csv",FileName="CityLens-fire-selected"};
        if(dialog.ShowDialog(this)!=true)return;
        try{ExportService.Write(dialog.FileName,selected,fire.Source,fire.Mode,fire.Retrieved);ContextActionStatus.Text=$"已匯出 {selected.Count} 筆。";}
        catch(Exception ex) when(ex is System.IO.IOException or UnauthorizedAccessException){ContextActionStatus.Text="無法寫入檔案，請確認路徑與存取權。";}
    }
}
