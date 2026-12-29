using System;
using System.IO;
using System.Net.Http;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace _2026_WpfApp6.Services;
public enum ApiProvider { Air, Weather }
public record ConnectionResult(bool? Valid, string Message);

// Results never contain the request URI, response body or exception message (may echo a key).
public sealed class ApiConnectionTester
{
    readonly HttpClient http;
    public ApiConnectionTester(HttpClient http) => this.http=http;
    public async Task<ConnectionResult> Test(ApiProvider provider,string key,CancellationToken ct)
    {
        if(string.IsNullOrWhiteSpace(key))return new(null,"未測試：請先輸入金鑰。");
        var encoded=Uri.EscapeDataString(key.Trim());
        var url=provider==ApiProvider.Air
            ? $"https://data.moenv.gov.tw/api/v2/aqx_p_432?api_key={encoded}&limit=1&format=JSON"
            : $"https://opendata.cwa.gov.tw/api/v1/rest/datastore/F-D0047-091?Authorization={encoded}&format=JSON&LocationName={Uri.EscapeDataString("臺南市")}";
        try {
            using var response=await http.GetAsync(url,ct);
            return Evaluate(provider,(int)response.StatusCode,await response.Content.ReadAsStringAsync(ct));
        } catch(OperationCanceledException) {return new(null,ct.IsCancellationRequested?"測試已取消。":"連線逾時：請稍後重試；尚無法判定金鑰有效性。");}
        catch(HttpRequestException) {return new(null,"網路、DNS 或 TLS 連線失敗；請確認網路後重試，尚無法判定金鑰有效性。");}
    }
    public static ConnectionResult Evaluate(ApiProvider provider,int status,string body)
    {
        if(status==401)return new(false,"驗證未通過（HTTP 401）：請檢查金鑰是否完整、已更新或失效。");
        if(status==403)return new(null,"存取遭拒（HTTP 403）：可能為權限或服務限制，請到官方帳戶確認；尚無法判定金鑰有效性。");
        if(status==429)return new(null,"已達流量／額度限制（HTTP 429）：稍後重試，尚無法判定金鑰有效性。");
        if(status>=500)return new(null,$"官方服務暫時異常（HTTP {status}）：請稍後重試。");
        if(status<200||status>=300)return new(null,$"請求失敗（HTTP {status}）：請檢查服務狀態與資料集介面。");
        // Known text responses may use HTTP 200. Only classify; never display arbitrary server text.
        if(provider==ApiProvider.Air && body.Trim()=="該 API KEY 不存在或已失效。")
            return new(false,"金鑰無效：環境部回報 API KEY 不存在或已失效，請重新確認個人金鑰。");
        if(body.Contains("每日",StringComparison.OrdinalIgnoreCase)&&body.Contains("限") ||
           body.Contains("quota",StringComparison.OrdinalIgnoreCase)||body.Contains("rate limit",StringComparison.OrdinalIgnoreCase))
            return new(null,"來源回報使用額度限制；稍後重試，尚無法判定金鑰有效性。");
        try {
            if(provider==ApiProvider.Air)DataParser.Air(body);
            else {
                using var doc=JsonDocument.Parse(body);
                if(DataParser.Text(doc.RootElement,"success").Equals("false",StringComparison.OrdinalIgnoreCase))
                    return new(null,"氣象署回報請求失敗：請確認授權碼及帳戶狀態；未回傳可用預報資料。");
                DataParser.Weather(body);
            }
            return new(true,"有效：成功讀取此專題使用的資料集。僅代表本次測試結果。");
        } catch(Exception ex) when(ex is JsonException or InvalidDataException) {
            return new(null,"回應為空、格式變更或來源錯誤訊息；未取得可用資料，尚無法判定金鑰有效性。");
        }
    }
}
