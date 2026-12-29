using System;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace _2026_WpfApp6.Services;
public record TileResult(byte[]? Bytes,bool Stale,string? Error);
public sealed class StreetTileCache : IDisposable
{
    public const string Attribution = "© OpenStreetMap contributors";
    public const string TileUrl = "https://tile.openstreetmap.org/{0}/{1}/{2}.png";
    readonly HttpClient http;
    readonly string folder;
    readonly SemaphoreSlim slots=new(4,4);
    public sealed record Metadata(DateTimeOffset FreshUntil,string? ETag,DateTimeOffset? Modified);
    public StreetTileCache(string? cacheFolder=null,HttpMessageHandler? handler=null) {
        folder=cacheFolder??Path.Combine(OpenDataService.LocalFolder,"osm-tiles");
        http=handler==null?new HttpClient():new HttpClient(handler);
        http.Timeout=TimeSpan.FromSeconds(12);
        http.DefaultRequestHeaders.UserAgent.ParseAdd("CityLens/11.0 (+https://github.com/Tylerli543/2026_WpfApp6)");
    }
    public static bool IsPng(byte[] data) => data.Length>8 && data[0]==137 && data[1]==80 && data[2]==78 && data[3]==71 &&
        data[4]==13 && data[5]==10 && data[6]==26 && data[7]==10;
    public async Task<TileResult> Get(int z,int x,int y,CancellationToken ct) {
        if(z<0||z>19||x<0||y<0||x>=Math.Pow(2,z)||y>=Math.Pow(2,z)) return new(null,false,"圖磚範圍錯誤");
        await slots.WaitAsync(ct);
        byte[]? cached=null;Metadata? meta=null;
        string path=Path.Combine(folder,$"{z}-{x}-{y}.png");
        try {
            try {
                if(File.Exists(path)) {
                    cached=await File.ReadAllBytesAsync(path,ct);
                    if(!IsPng(cached)) cached=null;
                    if(File.Exists(path+".json")) meta=JsonSerializer.Deserialize<Metadata>(await File.ReadAllTextAsync(path+".json",ct));
                    if(cached!=null && meta?.FreshUntil>DateTimeOffset.UtcNow) return new(cached,false,null);
                }
            } catch(Exception ex) when(ex is IOException or JsonException or UnauthorizedAccessException) {}
            using var request=new HttpRequestMessage(HttpMethod.Get,string.Format(TileUrl,z,x,y));
            if(cached!=null && meta!=null) {
                if(meta.ETag!=null) request.Headers.TryAddWithoutValidation("If-None-Match",meta.ETag);
                request.Headers.IfModifiedSince=meta.Modified;
            }
            using var response=await http.SendAsync(request,ct);
            if(response.StatusCode!=HttpStatusCode.NotModified) response.EnsureSuccessStatusCode();
            var bytes=response.StatusCode==HttpStatusCode.NotModified?cached:await response.Content.ReadAsByteArrayAsync(ct);
            if(bytes==null || !IsPng(bytes)) throw new InvalidDataException("道路底圖不是 PNG 圖片");
            // Keep a minimum seven-day cache. Revalidate expired entries; never send no-cache.
            var lifetime=response.Headers.CacheControl?.MaxAge ?? (response.Content.Headers.Expires-DateTimeOffset.UtcNow) ?? TimeSpan.FromDays(7);
            if(lifetime<TimeSpan.FromDays(7)) lifetime=TimeSpan.FromDays(7);
            var next=new Metadata(DateTimeOffset.UtcNow+lifetime,response.Headers.ETag?.ToString()??meta?.ETag,response.Content.Headers.LastModified??meta?.Modified);
            try {
                Directory.CreateDirectory(folder);
                await File.WriteAllBytesAsync(path,bytes,ct);
                await File.WriteAllTextAsync(path+".json",JsonSerializer.Serialize(next),ct);
            } catch(Exception ex) when(ex is IOException or UnauthorizedAccessException) {}
            return new(bytes,false,null);
        } catch(Exception ex) when(ex is HttpRequestException or IOException or InvalidDataException or TaskCanceledException) {
            if(ct.IsCancellationRequested) throw new OperationCanceledException(ct);
            return new(cached,cached!=null,ex is HttpRequestException h && h.StatusCode.HasValue?$"HTTP {(int)h.StatusCode}":"網路逾時或底圖不可用");
        } finally {slots.Release();}
    }
    public void Dispose()=>http.Dispose();
}
