using System.Net;
using _2026_WpfApp6.Models;
using _2026_WpfApp6.Services;

static class Ver9Tests
{
    sealed class Handler(Func<HttpRequestMessage,CancellationToken,Task<HttpResponseMessage>> send):HttpMessageHandler
    {protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage r,CancellationToken ct)=>send(r,ct);}
    public static async Task Run(Action<bool,string> check,string root)
    {
        string air="{\"records\":[{\"sitename\":\"測試站\",\"wind_speed\":\"1.5\",\"wind_direc\":\"45\"}]}";
        check(DataParser.Air(air)[0] is {WindSpeed:1.5,WindDirection:45},"Wind fields parse with units retained");
        var invalidWind=DataParser.Air(air.Replace("1.5","-99").Replace("45","361"))[0];
        check(invalidWind.WindSpeed==null&&invalidWind.WindDirection==null,"Invalid wind sentinels excluded");
        check(ApiConnectionTester.Evaluate(ApiProvider.Air,200,air).Valid==true,"Air test validates real data schema");
        check(ApiConnectionTester.Evaluate(ApiProvider.Weather,200,File.ReadAllText(Path.Combine(root,"samples/weather-fixture.json"))).Valid==true,"Weather test validates forecast schema");
        check(ApiConnectionTester.Evaluate(ApiProvider.Air,200,"該 API KEY 不存在或已失效。").Valid==false,"Observed MOENV HTTP 200 invalid-key response recognized");
        check(ApiConnectionTester.Evaluate(ApiProvider.Weather,401,"secret").Valid==false,"Unauthorized correctly reports failed authentication");
        foreach(int status in new[]{403,429,500,502,404,302})check(ApiConnectionTester.Evaluate(ApiProvider.Air,status,"secret").Valid==null,$"HTTP {status} does not falsely invalidate key");
        check(ApiConnectionTester.Evaluate(ApiProvider.Air,200,"每日使用量已達上限").Message.Contains("額度"),"Text quota response explained");
        foreach(string body in new[]{"<html>secret</html>","{}","[]","{\"error\":\"secret\"}","{\"success\":false}"}) {
            var result=ApiConnectionTester.Evaluate(ApiProvider.Weather,200,body);
            check(result.Valid==null&&!result.Message.Contains("secret"),"Malformed / error response cannot succeed or leak body");
        }
        int requests=0;
        using var http=new HttpClient(new Handler((r,ct)=>{
            requests++;
            check(r.RequestUri!.Scheme=="https"&&r.RequestUri.Query.Contains("a%26b%3F"),"Test key is URI-escaped over HTTPS");
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK){Content=new StringContent(air)});
        }));
        var tester=new ApiConnectionTester(http);
        check((await tester.Test(ApiProvider.Air," ",default)).Valid==null&&requests==0,"Blank key does not access network");
        check((await tester.Test(ApiProvider.Air," a&b? ",default)).Valid==true&&requests==1,"Each test makes one request");
        using var failHttp=new HttpClient(new Handler((r,ct)=>throw new HttpRequestException("secret URL")));
        var failed=await new ApiConnectionTester(failHttp).Test(ApiProvider.Weather,"secret",default);
        check(failed.Valid==null&&failed.Message.Contains("網路")&&!failed.Message.Contains("secret"),"Network failure cannot leak URI or invalidate key");
        using var timeoutHttp=new HttpClient(new Handler((r,ct)=>throw new TaskCanceledException("secret")));
        check((await new ApiConnectionTester(timeoutHttp).Test(ApiProvider.Air,"secret",default)).Message.Contains("逾時"),"Timeout gets actionable reason");
        using var cancelled=new CancellationTokenSource();cancelled.Cancel();
        check((await new ApiConnectionTester(timeoutHttp).Test(ApiProvider.Air,"secret",cancelled.Token)).Message.Contains("取消"),"Cancellation distinguished from timeout");
        var now=new DateTimeOffset(2026,12,29,12,0,0,TimeSpan.FromHours(8));
        AirRow Row(string name,double? speed,double? direction,DateTimeOffset? time=null)=>new("臺南市",name,20,45,"普通",(time??now).ToString("o"),120.2,23,speed,direction);
        var summary=AirContext.Summarize(new[]{Row("A",1,22.5),Row("B",2,67.5),Row("C",3,202.5),Row("D",0,45),Row("E",null,45),Row("F",2,null),Row("old",1,45,now.AddHours(-4)),Row("future",1,45,now.AddHours(1))},now);
        check(summary==new WindSummary(8,6,3,5,1,1,2),"Wind coverage, calm, missing, stale and future denominators");
        check(WindSummary.Ratio(1,3).Contains("33.3%")&&WindSummary.Ratio(0,0)=="無可用資料","Percent rounding and no-data do not fabricate zero");
        check(AirContext.Summarize(new[]{Row("A",1,45,now.AddMinutes(-30)),Row("A",3,225)},now) is {Total:1,SouthWest:1,NorthEast:0},"Duplicate station uses latest observation");
        check(AirContext.Summarize(new[]{Row("N",1,360),Row("S",1,247.5)},now) is {DirectionCount:2,NorthEast:0,SouthWest:0},"Sector upper boundaries excluded");
        string header="<table id='dataTable'><tr><th>序號</th><th>編號</th><th>受理時間</th><th>案類</th><th>發生地點</th><th>派遣分隊</th><th>執行狀況</th></tr>";
        string row="<tr><td>1</td><!-- <td>ignore</td> --><td>A</td><td>2026/12/29 10:00:00</td><td>火災</td><td>台南市南區私人路123號</td><td>分隊</td><td>已返隊</td></tr>";
        var fire=AirContext.ParseFire(header+row+row+"</table>");
        check(fire.Count==1&&fire[0].District=="南區"&&fire[0].SmokeRelated,"Fire parser drops comments, deduplicates and retains district only");
        check(!System.Text.Json.JsonSerializer.Serialize(fire).Contains("私人路"),"Precise addresses are not retained or exported");
        check(AirContext.ParseFire(header+"</table>").Count==0,"Validated empty fire table is legitimate");
        check(!new FireRow("1","","緊急救護","","已返隊").SmokeRelated&&!new FireRow("2","","災害搶救","","").SmokeRelated,"Ambulance and unspecified rescue excluded from smoke filter");
        foreach(string html in new[]{"<html>Error</html>",header.Replace("案類","變更")+row+"</table>",header+row.Replace("2026/12/29 10:00:00","bad")+"</table>"}) {
            bool rejected=false;try{AirContext.ParseFire(html);}catch(InvalidDataException){rejected=true;}
            check(rejected,"Fire schema/time changes fail visibly instead of empty success");
        }
        if(File.Exists(Path.Combine(root,"tmp/fire-live.html")))check(AirContext.ParseFire(File.ReadAllText(Path.Combine(root,"tmp/fire-live.html"))).Count>0,"Actual Tainan fire HTML parses");
    }
}
