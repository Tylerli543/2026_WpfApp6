using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Text.RegularExpressions;
using _2026_WpfApp6.Models;

namespace _2026_WpfApp6.Services;
public record WindSummary(int Total,int Fresh,int DirectionCount,int SpeedCount,int NorthEast,int SouthWest,int Weak)
{
    public static string Ratio(int count,int denominator) => denominator==0?"無可用資料":$"{100.0*count/denominator:F1}%（{count}/{denominator} 站）";
    public string Description => $"篩選 {Total} 站；時間有效 {Fresh} 站\n偏東北風：{Ratio(NorthEast,DirectionCount)}\n偏西南風：{Ratio(SouthWest,DirectionCount)}\n弱風：{Ratio(Weak,SpeedCount)}";
}
public static class AirContext
{
    public static WindSummary Summarize(IEnumerable<AirRow> rows,DateTimeOffset now)
    {
        var all=rows.GroupBy(r=>(r.County,r.Station)).Select(g=>g.OrderByDescending(r=>DataTime.Parse(r.Published)).First()).ToList();
        var fresh=all.Where(r=>DataTime.Parse(r.Published) is DateTimeOffset time && time<=now.AddMinutes(10) && now-time<=TimeSpan.FromHours(3)).ToList();
        var directions=fresh.Where(r=>r.WindSpeed is >0 && r.WindDirection is >=0 and <=360).ToList();
        var speeds=fresh.Where(r=>r.WindSpeed is >=0).ToList();
        return new(all.Count,fresh.Count,directions.Count,speeds.Count,
            directions.Count(r=>r.WindDirection is >=22.5 and <67.5),
            directions.Count(r=>r.WindDirection is >=202.5 and <247.5),speeds.Count(r=>r.WindSpeed<2));
    }
    static string Replace(string input,string pattern,string replacement) => Regex.Replace(input,pattern,replacement,RegexOptions.Singleline|RegexOptions.IgnoreCase,TimeSpan.FromSeconds(1));
    static MatchCollection Matches(string input,string pattern) => Regex.Matches(input,pattern,RegexOptions.Singleline|RegexOptions.IgnoreCase,TimeSpan.FromSeconds(1));
    public static List<FireRow> ParseFire(string html)
    {
        html=Replace(html,@"<!--.*?-->","");
        var tables=Matches(html,@"<table\b[^>]*\bid\s*=\s*[""']dataTable[""'][^>]*>(.*?)</table>");
        if(tables.Count!=1)throw new InvalidDataException("消防頁格式已變更，請開啟官方即時災情頁確認。");
        var table=tables[0].Groups[1].Value;
        var headers=Matches(table,@"<th\b[^>]*>(.*?)</th>").Select(m=>Clean(m.Groups[1].Value)).ToArray();
        if(!headers.SequenceEqual(new[]{"序號","編號","受理時間","案類","發生地點","派遣分隊","執行狀況"}))
            throw new InvalidDataException("消防頁欄位已變更，請開啟官方即時災情頁確認。");
        var rows=new List<FireRow>();
        foreach(Match tr in Matches(table,@"<tr\b[^>]*>(.*?)</tr>")) {
            var cells=Matches(tr.Groups[1].Value,@"<td\b[^>]*>(.*?)</td>").Select(m=>Clean(m.Groups[1].Value)).ToArray();
            if(cells.Length==0)continue;
            if(cells.Length!=7||DataTime.Parse(cells[2])==null)throw new InvalidDataException("消防資料列格式或時間異常，請開啟官方頁確認。");
            // Preserve only district, category, time and status; never infer exact fire locations.
            var district=Regex.Match(cells[4],@"(?:臺南市|台南市)([^區]{1,6}區)",RegexOptions.None,TimeSpan.FromSeconds(1));
            rows.Add(new(cells[1],cells[2],cells[3],district.Success?district.Groups[1].Value:"行政區未知",cells[6]));
        }
        return rows.DistinctBy(r=>(r.Id,r.Accepted)).ToList();
    }
    static string Clean(string text)=>WebUtility.HtmlDecode(Replace(text,@"<[^>]+>","")).Trim();
}
