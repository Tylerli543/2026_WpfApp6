using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Input;
using _2026_WpfApp6.Services;

namespace _2026_WpfApp6;
public partial class MainWindow
{
    sealed class DisplayPreferences {
        public int Theme {get;set;}
        public int Layout {get;set;}
        public int Scale {get;set;}=100;
        public int ExportDpi {get;set;}=144;
        public double[] Ratios {get;set;}=new[]{0.55,0.55,0.55,0.55};
    }
    DisplayPreferences preferences=new();
    readonly List<(Grid Host,ContentControl Chart,DataGrid Table,GridSplitter Split)> panes=new();
    bool displayReady;
    string preferencesPath=>mapPreferencesOverride!=null?mapPreferencesOverride+".display.json":
        Environment.GetCommandLineArgs().Contains("--capture-report")?Path.Combine(Directory.GetCurrentDirectory(),"tmp","capture-display-ver12.json"):
        Path.Combine(OpenDataService.LocalFolder,"display-ver11.json");
    void InitializeDisplay()
    {
        try {preferences=JsonSerializer.Deserialize<DisplayPreferences>(File.ReadAllText(preferencesPath))??new();}
        catch(Exception ex) when(ex is IOException or JsonException or UnauthorizedAccessException){ }
        int[] chartTabs={0,1,2,3,5};
        preferences.Ratios=(preferences.Ratios??Array.Empty<double>()).Concat(Enumerable.Repeat(0.55,chartTabs.Length)).Take(chartTabs.Length).ToArray();
        for(int i=0;i<chartTabs.Length;i++) {
            var parent=(Grid)((TabItem)Tabs.Items[chartTabs[i]]).Content;
            var chart=parent.Children.OfType<ContentControl>().First();
            var table=parent.Children.OfType<DataGrid>().First();
            parent.Children.Remove(chart);parent.Children.Remove(table);
            parent.RowDefinitions[2].Height=new GridLength(1,GridUnitType.Star);
            parent.RowDefinitions[3].Height=new GridLength(0);
            var host=new Grid();
            var split=new GridSplitter{Background=new SolidColorBrush(Color.FromRgb(205,219,228))};
            host.Children.Add(chart);host.Children.Add(table);host.Children.Add(split);
            parent.Children.Add(host);Grid.SetRow(host,2);
            panes.Add((host,chart,table,split));
            int index=i;
            split.DragCompleted+=(_,_)=>{
                var pane=panes[index];
                double total=preferences.Layout==1?pane.Host.ActualWidth-8:pane.Host.ActualHeight-8;
                double value=preferences.Layout==1?pane.Chart.ActualWidth:pane.Chart.ActualHeight;
                if(total>0)preferences.Ratios[index]=Math.Clamp(value/total,0.15,0.85);
                SaveDisplay();
            };
        }
        ScaleChoice.ItemsSource=new[]{80,100,125,150,175,200};
        DpiChoice.ItemsSource=new[]{96,144,192,300};
        LayoutChoice.SelectedIndex=Math.Clamp(preferences.Layout,0,2);
        ScaleChoice.SelectedItem=new[]{80,100,125,150,175,200}.Contains(preferences.Scale)?preferences.Scale:100;
        DpiChoice.SelectedItem=new[]{96,144,192,300}.Contains(preferences.ExportDpi)?preferences.ExportDpi:144;
        displayReady=true;
        ApplyDisplay();
        SizeChanged+=(_,_)=>ResizeDashboard();
        DpiChanged+=(_,_)=>ResizeDashboard();
        Closed+=(_,_)=>SaveDisplay();
        InitializeMap();
    }
    void OpenDisplaySettings_Click(object sender,RoutedEventArgs e) {
        DisplayOverlay.Visibility=Visibility.Visible;
        // Keep keyboard navigation inside the settings panel until it closes.
        KeyboardNavigation.SetTabNavigation(DisplayOverlay,KeyboardNavigationMode.Cycle);
        UpdateLayout();
        (SettingsTabs.SelectedItem as TabItem)?.Focus();
    }
    bool CanCaptureCurrentView => DisplayOverlay.Visibility!=Visibility.Visible || SettingsTabs.SelectedIndex!=1;
    void SettingsTab_Changed(object sender,SelectionChangedEventArgs e) {
        if(SettingsScreenshotButton==null || e.Source!=SettingsTabs)return;
        SettingsScreenshotButton.IsEnabled=CanCaptureCurrentView;
        SettingsScreenshotButton.ToolTip=CanCaptureCurrentView?"儲存目前畫面":"API 金鑰頁不提供程式內截圖";
    }
    void CloseDisplaySettings_Click(object sender,RoutedEventArgs e) {
        DisplayOverlay.Visibility=Visibility.Collapsed;
        DisplaySettingsButton.Focus();
    }
    void Window_PreviewKeyDown(object sender,KeyEventArgs e) {
        if(e.Key==Key.Escape && ContextOverlay.Visibility==Visibility.Visible) {
            CloseContext_Click(sender,new RoutedEventArgs());e.Handled=true;return;
        }
        if(e.Key==Key.Escape && DisplayOverlay.Visibility==Visibility.Visible) {
            CloseDisplaySettings_Click(sender,new RoutedEventArgs());e.Handled=true;
        }
    }
    void DisplayOptions_Changed(object sender,SelectionChangedEventArgs e) {
        if(!displayReady)return;
        if(preferences.Layout!=LayoutChoice.SelectedIndex) preferences.Ratios=Enumerable.Repeat(LayoutChoice.SelectedIndex==2?0.72:0.55,panes.Count).ToArray();
        ApplyDisplay();SaveDisplay();
    }
    void ApplyDisplay() {
        preferences.Layout=LayoutChoice.SelectedIndex;
        preferences.Scale=(int)(ScaleChoice.SelectedItem??100);
        preferences.ExportDpi=(int)(DpiChoice.SelectedItem??144);
        DashboardRoot.LayoutTransform=new ScaleTransform(preferences.Scale/100.0,preferences.Scale/100.0);
        for(int i=0;i<panes.Count;i++){
            var (host,chart,table,split)=panes[i];
            host.RowDefinitions.Clear();host.ColumnDefinitions.Clear();
            Grid.SetRow(chart,0);Grid.SetColumn(chart,0);
            double ratio=double.IsFinite(preferences.Ratios[i])?Math.Clamp(preferences.Ratios[i],0.15,0.85):0.55;
            if(preferences.Layout==1){
                host.ColumnDefinitions.Add(new(){Width=new(ratio,GridUnitType.Star),MinWidth=200});
                host.ColumnDefinitions.Add(new(){Width=new(8)});
                host.ColumnDefinitions.Add(new(){Width=new(1-ratio,GridUnitType.Star),MinWidth=200});
                Grid.SetRow(table,0);Grid.SetColumn(table,2);Grid.SetRow(split,0);Grid.SetColumn(split,1);
                split.ResizeDirection=GridResizeDirection.Columns;
            } else {
                host.RowDefinitions.Add(new(){Height=new(ratio,GridUnitType.Star),MinHeight=100});
                host.RowDefinitions.Add(new(){Height=new(8)});
                host.RowDefinitions.Add(new(){Height=new(1-ratio,GridUnitType.Star),MinHeight=90});
                Grid.SetRow(table,2);Grid.SetColumn(table,0);Grid.SetRow(split,1);Grid.SetColumn(split,0);
                split.ResizeDirection=GridResizeDirection.Rows;
            }
            split.HorizontalAlignment=HorizontalAlignment.Stretch;split.VerticalAlignment=VerticalAlignment.Stretch;
            split.ResizeBehavior=GridResizeBehavior.PreviousAndNext;
        }
        ResizeDashboard();
    }
    void ResizeDashboard(){
        if(!displayReady)return;
        double scale=preferences.Scale/100.0;
        DashboardRoot.Width=Math.Max(1060,(ActualWidth-70)/scale);
        DashboardRoot.Height=Math.Max(720,(ActualHeight-90)/scale);
        var dpi=VisualTreeHelper.GetDpi(this);
        DpiInfo.Text=$"螢幕 {dpi.PixelsPerInchX:0} DPI · 縮放 {preferences.Scale}%";
    }
    void SaveDisplay(){
        try {Directory.CreateDirectory(Path.GetDirectoryName(preferencesPath)!);File.WriteAllText(preferencesPath,JsonSerializer.Serialize(preferences));}
        catch(Exception ex) when(ex is IOException or UnauthorizedAccessException){StatusText.Text="版面設定無法儲存；本次調整仍生效。";}
    }
    void ResetLayout_Click(object sender,RoutedEventArgs e){
        displayReady=false; preferences=new();
        LayoutChoice.SelectedIndex=0;ScaleChoice.SelectedItem=100;DpiChoice.SelectedItem=144;
        displayReady=true;ApplyDisplay();MapView.Reset();SaveDisplay();
    }
    void ResetMap_Click(object sender,RoutedEventArgs e)=>MapView.Reset();
}
