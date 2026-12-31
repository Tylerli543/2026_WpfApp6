using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Microsoft.Win32;

namespace _2026_WpfApp6;
public partial class MainWindow
{
    bool themeReady, darkTheme;
    void InitializeTheme()
    {
        ThemeChoice.SelectedIndex=Math.Clamp(preferences.Theme,0,2);
        themeReady=true;
        ApplyTheme();
        SystemEvents.UserPreferenceChanged+=WindowsPreferenceChanged;
        Closed+=(_,_)=>SystemEvents.UserPreferenceChanged-=WindowsPreferenceChanged;
    }
    void WindowsPreferenceChanged(object sender,UserPreferenceChangedEventArgs e)
    {
        if(!Dispatcher.HasShutdownStarted)Dispatcher.BeginInvoke(new Action(()=>{
            if(ThemeChoice.SelectedIndex==0)ApplyTheme();
        }));
    }
    void ThemeChanged(object sender,SelectionChangedEventArgs e)
    {
        if(!themeReady)return;
        preferences.Theme=ThemeChoice.SelectedIndex;
        ApplyTheme();SaveDisplay();
    }
    static bool WindowsDark()
    {
        try{return Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize","AppsUseLightTheme",1) is int light && light==0;}
        catch(Exception ex) when(ex is System.Security.SecurityException or UnauthorizedAccessException or System.IO.IOException){return false;}
    }
    void ApplyTheme()
    {
        darkTheme=ThemeChoice.SelectedIndex==2||(ThemeChoice.SelectedIndex==0&&WindowsDark());
        Brush BrushFor(string light,string dark)=>new SolidColorBrush((Color)ColorConverter.ConvertFromString(darkTheme?dark:light));
        Resources["CanvasBrush"]=BrushFor("#F3EBD8","#141421");
        Resources["SurfaceBrush"]=BrushFor("#FFFAEB","#242438");
        Resources["InkBrush"]=BrushFor("#292037","#FFF2CF");
        Resources["MutedBrush"]=BrushFor("#665469","#CABBD0");
        Resources["TintBrush"]=BrushFor("#DCEBE2","#243E44");
        Resources["AccentBrush"]=BrushFor("#105D61","#8BE7D5");
        Resources["EdgeBrush"]=BrushFor("#AD9B90","#59516C");
        Resources["AltBrush"]=BrushFor("#F5EFDF","#29283B");
        Resources["HoverBrush"]=BrushFor("#F2D8AA","#43405C");
        Resources["HeroBrush"]=new LinearGradientBrush(
            (Color)ColorConverter.ConvertFromString(darkTheme?"#211831":"#33243F"),
            (Color)ColorConverter.ConvertFromString(darkTheme?"#183944":"#224853"),15);
        MapView.DarkTheme=darkTheme;MapView.InvalidateVisual();
        RenderAll();
    }
}
