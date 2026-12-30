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
        Resources["CanvasBrush"]=BrushFor("#EDF3F5","#0C1924");
        Resources["SurfaceBrush"]=BrushFor("#FFFFFF","#182735");
        Resources["InkBrush"]=BrushFor("#142D3B","#E1ECF0");
        Resources["MutedBrush"]=BrushFor("#496473","#B1C4CE");
        Resources["TintBrush"]=BrushFor("#DDEFEA","#20413F");
        Resources["AccentBrush"]=BrushFor("#096252","#98E5CD");
        Resources["EdgeBrush"]=BrushFor("#C9D9DE","#354D5B");
        Resources["AltBrush"]=BrushFor("#F5F9FA","#1D3040");
        Resources["HoverBrush"]=BrushFor("#C6E8DB","#315D59");
        Resources["HeroBrush"]=new LinearGradientBrush(
            (Color)ColorConverter.ConvertFromString(darkTheme?"#182E46":"#203F55"),
            (Color)ColorConverter.ConvertFromString(darkTheme?"#13433F":"#18675E"),15);
        MapView.DarkTheme=darkTheme;MapView.InvalidateVisual();
        RenderAll();
    }
}
