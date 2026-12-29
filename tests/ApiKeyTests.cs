using System.Text;
using _2026_WpfApp6.Services;

static class ApiKeyTests
{
    public static void Run(Action<bool,string> check,string output)
    {
        // Synthetic values and isolated files; never use the real credential store.
        string folder=Path.Combine(output,"credentials-"+Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(folder);
        string path=Path.Combine(folder,"api-keys.dpapi");
        var store=new ApiKeyStore(path);
        check(store.Load() is {Keys:null,Error:null},"No credential file is a normal first launch");
        check(ApiKeyStore.StartupKeys(store.Load(),"TEST-ENV-AIR","TEST-ENV-WEATHER")==new ApiKeys("TEST-ENV-AIR","TEST-ENV-WEATHER"),"Environment fallback without stored keys");
        var keys=new ApiKeys("SYNTHETIC-AIR-NOT-A-REAL-KEY","SYNTHETIC-WEATHER-NOT-A-REAL-KEY");
        store.Save(keys);
        check(new ApiKeyStore(path).Load().Keys==keys,"Windows DPAPI save and reload by fresh store instance");
        var start=new System.Diagnostics.ProcessStartInfo(Environment.ProcessPath!){UseShellExecute=false,CreateNoWindow=true};
        if(string.Equals(Path.GetFileNameWithoutExtension(Environment.ProcessPath),"dotnet",StringComparison.OrdinalIgnoreCase))
            start.ArgumentList.Add(System.Reflection.Assembly.GetExecutingAssembly().Location);
        start.ArgumentList.Add("--verify-credential-reload");start.ArgumentList.Add(path);
        using(var child=System.Diagnostics.Process.Start(start)!) {
            bool finished=child.WaitForExit(15000);
            if(!finished)child.Kill();
            check(finished && child.ExitCode==0,"Separate process restores encrypted credentials for next-launch behavior");
        }
        byte[] bytes=File.ReadAllBytes(path);
        check(!Encoding.UTF8.GetString(bytes).Contains(keys.Air) && !Encoding.UTF8.GetString(bytes).Contains(keys.Weather),"Credential file excludes plaintext test keys");
        check(Directory.GetFiles(folder,"*.tmp").Length==0,"Encrypted replacement leaves no staging file");
        store.Save(new(" TEST-REPLACEMENT ",""));
        check(new ApiKeyStore(path).Load().Keys==new ApiKeys("TEST-REPLACEMENT",""),"Replacing stored keys trims input and retains an intentionally empty field");
        check(ApiKeyStore.StartupKeys(store.Load(),"ENV-A","ENV-W")==new ApiKeys("TEST-REPLACEMENT",""),"Saved record takes priority over environment variables");
        store.Clear();
        check(!File.Exists(path) && new ApiKeyStore(path).Load().Keys==null,"Clear removes keys for the next launch");
        store.Clear();check(store.Load().Error==null,"Repeated clear is harmless");
        store.Save(keys);store.Save(new(" ",""));
        check(!File.Exists(path),"Saving both empty fields removes remembered keys");
        File.WriteAllBytes(path,new byte[]{1,2,3});
        var damaged=store.Load();
        check(damaged.Keys==null && damaged.Error!=null && !damaged.Error.Contains(keys.Air),"Unreadable credential file returns safe status without secrets");
        store.Save(keys);
        check(store.Load().Keys==keys,"Explicit save replaces unreadable credential file");
        store.Clear();
        string blocker=Path.Combine(folder,"not-a-directory");File.WriteAllText(blocker,"test");
        bool failed=false;
        try{new ApiKeyStore(Path.Combine(blocker,"keys.dpapi")).Save(keys);}catch(IOException){failed=true;}
        check(failed && File.ReadAllText(blocker)=="test","Save failure is reported and leaves unrelated file intact");
    }
}
