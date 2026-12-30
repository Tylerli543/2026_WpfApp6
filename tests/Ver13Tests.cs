using System.Net;
using System.Text;
using System.Text.Json;
using _2026_WpfApp6.Models;
using _2026_WpfApp6.Services;

static class Ver13Tests
{
    sealed class MockTdx : HttpMessageHandler
    {
        public int Tokens,Pages;
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,CancellationToken cancellationToken)
        {
            string json;
            if(request.RequestUri!.AbsoluteUri==TdxClient.TokenUrl)
            {
                Tokens++;
                json="""{"access_token":"example-test-only","expires_in":3600}""";
            }
            else
            {
                if(request.Headers.Authorization?.Parameter!="example-test-only" || !request.RequestUri.AbsolutePath.EndsWith("/CarPark/City/Taipei"))
                    throw new InvalidOperationException("Unexpected TDX request");
                Pages++;
                var page=request.RequestUri.Query.Contains("$skip=1000")?new[]{1000}:Enumerable.Range(0,1000);
                json=JsonSerializer.Serialize(new {CarParks=page.Select(i=>new {CarParkID=i.ToString()})});
            }
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK){Content=new StringContent(json,Encoding.UTF8,"application/json")});
        }
    }
    public static async Task Run(Action<bool,string> check,string root,string output)
    {
        var cities=CityCatalog.All;
        check(cities.Length==22 && cities.Select(c=>c.Code).Distinct().Count()==22,"22 unique parking jurisdictions");
        var bounds=new CountyBoundaries(Path.Combine(root,"Assets","taiwan-county-areas.json"));
        check(bounds.Find(121.5654,25.0330)=="臺北市"&&bounds.Find(118.317,24.434)=="金門縣","Construction lookup covers mainland and Kinmen");
        check(bounds.Find(null,25)==null&&bounds.Find(119,24)==null,"Offshore or unknown points stay unassigned");
        var work=NationalParsers.Construction("""{"result":[{"UID":"A","roadtype":"道路施工","areaNm":"台北市","x1":0},{"UID":"B","roadtype":"道路施工","areaNm":"省道","x1":121.5654,"y1":25.033},{"UID":"C","roadtype":"事故"}]}""",bounds);
        check(work.Count==2 && work[0].Longitude==null && work[0].County=="臺北市","Construction filters source category, retains unlocated reports");
        check(work[1].County=="臺北市"&&work[1].CountyBasis.Contains("推估"),"Coordinate-inferred county labelled");
        var now=DateTimeOffset.Now;
        var meta=NationalParsers.RootArray("""[{"CarParkID":"P","CarParkName":{"Zh_tw":"測試場"},"TownName":"信義區","CarParkPosition":{"PositionLon":121.56,"PositionLat":25.03}}]""");
        var live=NationalParsers.RootArray("""[{"CarParkID":"P","ServiceStatus":1,"AvailableSpaces":100,"Availabilities":[{"SpaceType":1,"AvailableSpaces":0,"NumberOfSpaces":12},{"SpaceType":2,"AvailableSpaces":100,"NumberOfSpaces":100}]}]""");
        var city=cities.First(c=>c.Code=="Taipei");
        var lot=NationalParsers.TdxParking(meta,live,city,now,"測試").Single();
        check(lot.Id=="Taipei:P"&&lot.Available==0&&lot.Capacity==12&&lot.County=="臺北市","TDX joins city-scoped IDs and private-car spaces");
        check(NationalParsers.TdxParking(meta,null,city,now,"無動態")[0].Available==null,"Unavailable TDX counts remain unknown");
        var ntpc=NationalParsers.NewTaipei(NationalParsers.RootArray("""[{"ID":"P","NAME":"測試場","TW97X":"296000","TW97Y":"2767000"}]"""),NationalParsers.RootArray("""[{"ID":"P","AVAILABLECAR":"-1"}]"""),now,"測試")[0];
        check(ntpc.Longitude is >121.44 and <121.47 && ntpc.Latitude is >25 and <25.04 && ntpc.Available==null,"TWD97 projection and negative availability sentinel");
        var points=DistrictLocations.LoadNational(Path.Combine(root,"Assets","taiwan-district-points.json"));
        check(points.Values.DistinctBy(p=>p.Code).Count()==368,"368 official district representative points");
        var events=PublicFireParser.Parse("""{"rows":[{"inTime":"2026/01/01 12:34:00","csKindName":"火災","csPlaceFuzzy":"臺北市中正區測試路100號","caseStatus":"已返隊"}]}""","臺北市","official test",now,points,true);
        check(events[0].District=="中正區"&&!events[0].ToString().Contains("測試路"),"Fire detail retains district only");
        var markers=MapData.Fire(new(events.Concat(new[]{events[0] with{County="基隆市"}}).ToList(),"test",now,"test"),points,true);
        check(markers.Count==2&&markers.All(r=>r.Located&&r.Approximate)&&markers[0].Longitude!=markers[1].Longitude,"Same district name in two cities stays distinct");
        var handler=new MockTdx();
        using var http=new HttpClient(handler);
        var client=new TdxClient(http,TimeSpan.Zero);
        var paged=await client.Pages("CarPark",city,"test-id","test-secret",default);
        check(paged.Count==1001&&handler.Pages==2&&handler.Tokens==1,"TDX OAuth bearer token and two-page official envelope");
        string csv=Path.Combine(output,"national-lot.csv");
        ExportService.Write(csv,new(){lot},"彙整","測試",now);
        var columns=File.ReadLines(csv).First().Split(',');
        check(columns.Length==columns.Distinct().Count()&&columns.Contains("\"CollectionSource\""),"National CSV has distinct row and collection provenance");
    }
}
