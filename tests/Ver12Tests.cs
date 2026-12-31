using _2026_WpfApp6.Services;
using System.Text.Json;

static class Ver12Tests
{
    public static void Run(Action<bool,string> check,string output)
    {
        string folder=Path.Combine(output,"map-preferences-"+Guid.NewGuid().ToString("N"));
        string path=Path.Combine(folder,"map-settings.json");var store=new MapPreferenceStore(path);
        check(store.Load() is {Restored:false,Error:null}&&store.Load().Settings==new MapPreferences(),"Missing map preferences use defaults without error");
        var expected=new MapPreferences{Layer=MapLayer.Comparison,Air=false,Wind=true,Fire=false,Region="臺南市",SmokeOnly=false,Streets=false,Viewport=new(120.185,22.995,15)};
        store.Save(expected);
        check(new MapPreferenceStore(path).Load().Settings==expected,"Fresh store restores checkbox, region, mode and exact camera values");
        check(store.Load() is {Restored:true,Error:null},"Successful load reports restored state");
        var start=new System.Diagnostics.ProcessStartInfo(Environment.ProcessPath!){UseShellExecute=false,CreateNoWindow=true};
        if(string.Equals(Path.GetFileNameWithoutExtension(Environment.ProcessPath),"dotnet",StringComparison.OrdinalIgnoreCase))
            start.ArgumentList.Add(System.Reflection.Assembly.GetExecutingAssembly().Location);
        start.ArgumentList.Add("--verify-map-reload");start.ArgumentList.Add(path);start.ArgumentList.Add(JsonSerializer.Serialize(expected));
        using(var child=System.Diagnostics.Process.Start(start)!) {
            bool finished=child.WaitForExit(15000);if(!finished)child.Kill();
            check(finished&&child.ExitCode==0,"Separate process restores exact saved map preferences");
        }
        for(int mask=0;mask<8;mask++){
            var state=expected with{Air=(mask&1)!=0,Wind=(mask&2)!=0,Fire=(mask&4)!=0};store.Save(state);
            check(store.Load().Settings==state,"Persist overlay checkbox combination "+mask);
        }
        foreach(var layer in Enum.GetValues<MapLayer>()){
            var state=expected with{Layer=layer,Region="安平區"};store.Save(state);
            check(store.Load().Settings==state,"Restore single/overlay mode "+layer);
        }
        foreach(var value in new[]{"{broken","null","{\"Version\":99}","{\"Layer\":999}","{\"Region\":null}","{\"Region\":\"\"}","{\"Viewport\":null}","{\"Viewport\":{\"Zoom\":20}}","{\"Viewport\":{\"Latitude\":91}}","{\"Viewport\":{\"Longitude\":181}}"}){
            File.WriteAllText(path,value);var loaded=store.Load();
            check(!loaded.Restored&&loaded.Error!=null&&loaded.Settings==new MapPreferences(),"Invalid preferences safely fall back: "+value);
        }
        check(!(expected with{Viewport=new(double.NaN,23,10)}).Valid&&!(expected with{Viewport=new(120,double.PositiveInfinity,10)}).Valid,"Non-finite camera values rejected before save");
        check(!(expected with{Region="臺南市\n"}).Valid&&!(expected with{Region=new string('x',81)}).Valid,"Control characters and oversized region names rejected");
        File.WriteAllText(path,new string('x',16385));check(store.Load().Error!=null,"Oversized preferences file safely rejected");
        store.Save(expected);bool rejected=false;
        try{store.Save(expected with{Version=2});}catch(ArgumentException){rejected=true;}
        check(rejected&&store.Load().Settings==expected,"Rejected save preserves existing valid file");
        var changed=expected with{Viewport=new(-179.99,-85,5),Region="全部"};store.Save(changed);
        check(store.Load().Settings==changed&&Directory.GetFiles(folder,"*.tmp").Length==0,"Atomic replacement saves camera boundaries and leaves no staging file");
        using var json=JsonDocument.Parse(File.ReadAllText(path));
        check(json.RootElement.EnumerateObject().All(p=>p.Name is "Version" or "Layer" or "Air" or "Wind" or "Fire" or "Region" or "SmokeOnly" or "Streets" or "Viewport" or "Traffic" or "Construction" or "Parking" or "RadiusKm"),"Preference file only contains allowlisted display settings");
        string blocked=Path.Combine(folder,"blocked");Directory.CreateDirectory(blocked);bool failed=false;
        try{new MapPreferenceStore(blocked).Save(expected);}catch(Exception ex) when(ex is IOException or UnauthorizedAccessException){failed=true;}
        check(failed&&Directory.GetFiles(folder,"*.tmp").Length==0,"Unwritable target surfaces failure and removes staging file");
    }
}
