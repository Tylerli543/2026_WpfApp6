using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using _2026_WpfApp6.Services;

static class TileTests
{
    public static async Task Run(Action<bool,string> check,string output)
    {
        var origin=WebMercator.Project(0,0,0);
        check(origin==(128,128),"Mercator origin matches slippy tile center");
        var point=WebMercator.Project(120.195621,22.991501,17);
        var roundtrip=WebMercator.Unproject(point.X,point.Y,17);
        check(Math.Abs(roundtrip.Longitude-120.195621)<1e-9 && Math.Abs(roundtrip.Latitude-22.991501)<1e-9,"Parking street coordinate round-trip");
        var doubled=WebMercator.Project(120.195621,22.991501,18);
        check(doubled.X==2*point.X && doubled.Y==2*point.Y,"Zoom preserves tile and marker alignment");
        check(double.IsFinite(WebMercator.Project(0,90,19).Y),"Mercator polar latitude clamped");
        string folder=Path.Combine(output,"tiles-"+Guid.NewGuid());
        byte[] png=Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mP8/x8AAwMCAO+jRZkAAAAASUVORK5CYII=");
        var handler=new FakeHandler();
        handler.Respond=request=> {
            check(request.RequestUri!.AbsoluteUri=="https://tile.openstreetmap.org/17/109298/56930.png","OSM exact HTTPS tile endpoint");
            check(request.Headers.UserAgent.ToString().Contains("CityLens/15.0") && request.Headers.Referrer==null && request.Headers.CacheControl==null,"Native app identity and cache-friendly headers");
            var response=new HttpResponseMessage(HttpStatusCode.OK){Content=new ByteArrayContent(png)};
            response.Headers.ETag=new EntityTagHeaderValue("\"tile-v1\"");
            response.Headers.CacheControl=new CacheControlHeaderValue{MaxAge=TimeSpan.FromHours(1)};
            return response;
        };
        using var cache=new StreetTileCache(folder,handler);
        var first=await cache.Get(17,109298,56930,default);
        check(first.Bytes!.SequenceEqual(png) && !first.Stale,"Network PNG accepted");
        string metaPath=Path.Combine(folder,"17-109298-56930.png.json");
        var meta=JsonSerializer.Deserialize<StreetTileCache.Metadata>(File.ReadAllText(metaPath))!;
        check(meta.FreshUntil>DateTimeOffset.UtcNow.AddDays(6.99),"Minimum seven-day disk cache");
        await cache.Get(17,109298,56930,default);
        check(handler.Count==1,"Fresh disk cache avoids network request");
        void Expire()=>File.WriteAllText(metaPath,JsonSerializer.Serialize(meta with{FreshUntil=DateTimeOffset.UtcNow.AddDays(-1)}));
        Expire();
        handler.Respond=request=> {
            check(request.Headers.IfNoneMatch.Single().Tag=="\"tile-v1\"","Expired cache sends conditional ETag");
            return new HttpResponseMessage(HttpStatusCode.NotModified);
        };
        var revalidated=await cache.Get(17,109298,56930,default);
        check(revalidated.Bytes!.SequenceEqual(png) && !revalidated.Stale,"304 reuses cached PNG");
        Expire(); handler.Respond=_=>throw new HttpRequestException("offline");
        var offline=await cache.Get(17,109298,56930,default);
        check(offline.Stale && offline.Bytes!.SequenceEqual(png) && offline.Error!=null,"Offline expired cache marked stale");
        var missing=await cache.Get(17,109299,56930,default);
        check(missing.Bytes==null && missing.Error!=null,"Offline missing tile leaves fallback available");
        handler.Respond=_=>new HttpResponseMessage(HttpStatusCode.OK){Content=new StringContent("not a PNG")};
        var invalid=await cache.Get(17,109299,56930,default);
        check(invalid.Bytes==null && invalid.Error!=null,"Invalid image response rejected");
        int before=handler.Count;
        await cache.Get(20,0,0,default); await cache.Get(1,2,0,default);
        check(handler.Count==before,"Out-of-range tile cannot trigger request");
        using var cancel=new CancellationTokenSource();cancel.Cancel();
        bool cancelled=false;
        try{await cache.Get(17,109299,56930,cancel.Token);}catch(OperationCanceledException){cancelled=true;}
        check(cancelled,"Viewport cancellation propagated");
    }
    sealed class FakeHandler : HttpMessageHandler
    {
        public int Count;
        public Func<HttpRequestMessage,HttpResponseMessage> Respond=null!;
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,CancellationToken ct)
        {ct.ThrowIfCancellationRequested();Count++;return Task.FromResult(Respond(request));}
    }
}
