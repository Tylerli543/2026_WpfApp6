using System;
using System.Collections.Generic;
using System.IO;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
namespace _2026_WpfApp6.Services;
public sealed class TdxClient(HttpClient http,TimeSpan delay)
{
    public const string TokenUrl="https://tdx.transportdata.tw/auth/realms/TDXConnect/protocol/openid-connect/token";
    string? token,lastId,lastSecret;
    DateTimeOffset expiry,nextRequest;
    readonly SemaphoreSlim gate=new(1);
    public async Task<string> Token(string id,string secret,CancellationToken ct,bool forceRefresh=false)
    {
        if(string.IsNullOrWhiteSpace(id)||string.IsNullOrWhiteSpace(secret))throw new InvalidOperationException("請在齒輪設定填入 TDX Client ID 與 Client Secret。");
        if(!forceRefresh&&token!=null&&id==lastId&&secret==lastSecret&&DateTimeOffset.UtcNow<expiry)return token;
        using var form=new FormUrlEncodedContent(new Dictionary<string,string>{{"grant_type","client_credentials"},{"client_id",id.Trim()},{"client_secret",secret.Trim()}});
        using var response=await http.PostAsync(TokenUrl,form,ct);
        response.EnsureSuccessStatusCode();using var doc=JsonDocument.Parse(await response.Content.ReadAsStringAsync(ct));
        string value=DataParser.Text(doc.RootElement,"access_token");
        if(value.Length<10)throw new InvalidDataException("TDX 未回傳有效授權結果。");
        token=value;lastId=id;lastSecret=secret;expiry=DateTimeOffset.UtcNow.AddSeconds(Math.Clamp(DataParser.Number(DataParser.Text(doc.RootElement,"expires_in"))??60,30,86400)-20);return token;
    }
    public async Task<List<JsonElement>> Pages(string kind,City city,string id,string secret,CancellationToken ct)
    {
        string array=kind switch{
            "CarPark"=>"CarParks","ParkingAvailability"=>"ParkingAvailabilities","ParkingServiceTime"=>"ServiceTimes",
            "ParkingSpace"=>"ParkingSpaces","ParkingRate"=>"ParkingRates","ParkingEntranceExit"=>"ParkingEntranceExits",
            _=>throw new ArgumentException(nameof(kind))};
        var result=new List<JsonElement>();
        for(int page=0;page<30;page++){
            await gate.WaitAsync(ct);
            try{
                var pause=nextRequest-DateTimeOffset.UtcNow;if(pause>TimeSpan.Zero)await Task.Delay(pause,ct);
                var access=await Token(id,secret,ct);
                using var request=new HttpRequestMessage(HttpMethod.Get,$"https://tdx.transportdata.tw/api/basic/v1/Parking/OffStreet/{kind}/City/{city.Code}?$format=JSON&$top=1000&$skip={page*1000}");
                request.Headers.Authorization=new AuthenticationHeaderValue("Bearer",access);
                using var response=await http.SendAsync(request,ct);nextRequest=DateTimeOffset.UtcNow+delay;
                if(response.StatusCode==System.Net.HttpStatusCode.Unauthorized)token=null;
                response.EnsureSuccessStatusCode();var rows=NationalParsers.Array(await response.Content.ReadAsStringAsync(ct),array);
                result.AddRange(rows);if(rows.Count<1000)return result;
            }finally{gate.Release();}
        }
        throw new InvalidDataException("停車資料超過分頁上限，未將截斷資料標示為完整。");
    }
}
