using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Text.Json;
using HtmlAgilityPack;
using _2026_WpfApp6.Models;
using static _2026_WpfApp6.Services.DataParser;
namespace _2026_WpfApp6.Services;
public static class PublicFireParser
{
    static string Clean(HtmlNode node)=>WebUtility.HtmlDecode(node.InnerText).Trim();
    static bool HasClass(HtmlNode node,string name)=>node.GetAttributeValue("class","").Split(' ',StringSplitOptions.RemoveEmptyEntries).Contains(name);
    static string Label(string text)=>string.Concat(text.Where(c=>!char.IsWhiteSpace(c))).Trim('：',':');
    static string Time(string value)
    {
        if(long.TryParse(value,out var epoch)&&epoch is >1000000000000 and <253402286399999)return DateTimeOffset.FromUnixTimeMilliseconds(epoch).ToOffset(TimeSpan.FromHours(8)).ToString("o");
        if(DataTime.Parse(value) is DateTimeOffset time)return time.ToString("o");
        if(DateTime.TryParse(value,CultureInfo.GetCultureInfo("zh-TW"),DateTimeStyles.None,out var local))return new DateTimeOffset(DateTime.SpecifyKind(local,DateTimeKind.Unspecified),TimeSpan.FromHours(8)).ToString("o");
        throw new InvalidDataException("消防受理時間格式已變更。");
    }
    public static List<FireRow> Parse(string content,string county,string source,DateTimeOffset now,IReadOnlyDictionary<string,DistrictPoint> points,bool json=false)
    {
        var result=new List<FireRow>();
        void Add(string id,string accepted,string category,string address,string status){
            if(string.IsNullOrWhiteSpace(status))status="來源未提供執行狀況";
            if(string.IsNullOrWhiteSpace(category))throw new InvalidDataException("消防必要欄位缺漏。");
            var actual=CityCatalog.CountyIn(address);if(actual=="縣市未提供")actual=county;
            var district=points.Values.Where(p=>p.County==actual).OrderByDescending(p=>p.District.Length).FirstOrDefault(p=>address.Replace('台','臺').Contains(p.District))?.District??"行政區未知";
            result.Add(new(county+":"+id,Time(accepted),category,district,status,actual,source,"官方公開案件",now));
        }
        if(json){
            var rows=NationalParsers.Array(content,"rows");int i=0;
            foreach(var r in rows)Add((++i).ToString(),Text(r,"inTime"),Text(r,"csKindName"),Text(r,"csPlaceFuzzy"),Text(r,"caseStatus"));
            return result;
        }
        if(content.Length>2000000)throw new InvalidDataException("消防頁內容異常。");
        var doc=new HtmlDocument();doc.LoadHtml(content);
        foreach(var node in doc.DocumentNode.Descendants().Where(n=>n.NodeType==HtmlNodeType.Comment||n.Name is "script" or "style" or "button" or "iframe"||HasClass(n,"sr-only")||HasClass(n,"title")).ToList())node.Remove();
        var table=doc.DocumentNode.Descendants("table").FirstOrDefault(t=>t.Descendants("th").Any(n=>Clean(n).Contains("受理")));
        if(table!=null){
            var headers=table.Descendants("th").Select(n=>Label(Clean(n))).ToArray();
            int time=Array.FindIndex(headers,h=>h.Contains("受理")),kind=Array.IndexOf(headers,"案類"),place=Array.IndexOf(headers,"發生地點"),state=Array.IndexOf(headers,"執行狀況"),id=Array.IndexOf(headers,"編號");
            if(new[]{time,kind,place,state}.Any(i=>i<0))throw new InvalidDataException("消防頁欄位已變更。");
            int i=0;
            foreach(var tr in table.Descendants("tr")){
                var cells=tr.Elements("td").Select(Clean).ToArray();if(cells.Length==0)continue;
                if(cells.Length==1&&(cells[0].Contains("無案件")||cells[0].Contains("無資料")))continue;
                if(cells.Length!=headers.Length)throw new InvalidDataException("消防表格列格式不符。");
                Add(id<0?(++i).ToString():cells[id],cells[time],cells[kind],cells[place],cells[state]);
            }
            return result.DistinctBy(r=>(r.Id,r.Accepted)).ToList();
        }
        if(county=="桃園市"){
            var rows=doc.DocumentNode.Descendants("div").Where(n=>HasClass(n,"tr")).ToList();
            if(!doc.DocumentNode.InnerText.Contains("案件狀態"))throw new InvalidDataException("消防頁欄位已變更。");
            foreach(var row in rows){
                var cells=row.Elements("div").Where(n=>HasClass(n,"td")).Select(Clean).ToArray();if(cells.Length==0)continue;
                if(cells.Length!=6)throw new InvalidDataException("消防表格列格式不符。");
                Add((result.Count+1).ToString(),cells[0],cells[1]+"／"+cells[2],cells[3],cells[5]);
            }
            return result;
        }
        if(county is "臺中市" or "彰化縣"){
            if(!content.Contains("data-th=\"受理時間"))throw new InvalidDataException("消防頁欄位已變更。");
            foreach(var row in doc.DocumentNode.Descendants("li")){
                var cells=row.Descendants("span").Where(n=>n.Attributes["data-th"]!=null).GroupBy(n=>Label(n.GetAttributeValue("data-th",""))).ToDictionary(g=>g.Key,g=>Clean(g.First()));
                if(!cells.ContainsKey("受理時間"))continue;
                if(!new[]{"案類","發生地點","執行狀況"}.All(cells.ContainsKey))throw new InvalidDataException("消防列表欄位不符。");
                Add((result.Count+1).ToString(),cells["受理時間"],cells["案類"]+"／"+cells.GetValueOrDefault("案別",""),cells["發生地點"],cells["執行狀況"]);
            }
            return result;
        }
        throw new InvalidDataException("消防公開頁格式不符，未將解析失敗視為零案件。");
    }
}
