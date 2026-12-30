using System;
using System.Linq;
namespace _2026_WpfApp6.Services;
public record City(string Name,string Code,bool ParkingLive=false);
public static class CityCatalog
{
    public static readonly City[] All={new("臺北市","Taipei",true),new("新北市","NewTaipei"),new("桃園市","Taoyuan",true),
        new("臺中市","Taichung",true),new("臺南市","Tainan",true),new("高雄市","Kaohsiung",true),new("基隆市","Keelung",true),
        new("新竹市","Hsinchu"),new("新竹縣","HsinchuCounty"),new("苗栗縣","MiaoliCounty"),new("彰化縣","ChanghuaCounty",true),
        new("南投縣","NantouCounty"),new("雲林縣","YunlinCounty",true),new("嘉義市","Chiayi"),new("嘉義縣","ChiayiCounty"),
        new("屏東縣","PingtungCounty",true),new("宜蘭縣","YilanCounty",true),new("花蓮縣","HualienCounty",true),
        new("臺東縣","TaitungCounty"),new("澎湖縣","PenghuCounty"),new("金門縣","KinmenCounty",true),new("連江縣","LienchiangCounty")};
    public static string CountyIn(string value)=>All.FirstOrDefault(c=>value.Replace('台','臺').Contains(c.Name,StringComparison.Ordinal))?.Name??"縣市未提供";
}
