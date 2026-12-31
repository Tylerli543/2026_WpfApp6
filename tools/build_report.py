"""Generate the project report and complete application source appendix.
Requires Python + reportlab; uses Windows Microsoft JhengHei fonts.
Run from any directory: python tools/build_report.py
"""
from pathlib import Path
from xml.sax.saxutils import escape
import json
from reportlab.pdfgen import canvas
from reportlab.lib.pagesizes import A4
from reportlab.lib.colors import HexColor, white
from reportlab.pdfbase import pdfmetrics
from reportlab.pdfbase.ttfonts import TTFont
from reportlab.platypus import Paragraph
from reportlab.lib.styles import ParagraphStyle
from reportlab.lib.utils import ImageReader

ROOT = Path(__file__).resolve().parents[1]
DOCS = ROOT / "docs"
DOCS.mkdir(exist_ok=True)
pdfmetrics.registerFont(TTFont("JhengHei", "C:/Windows/Fonts/msjh.ttc"))
pdfmetrics.registerFont(TTFont("JhengHeiBold", "C:/Windows/Fonts/msjhbd.ttc"))
W, H = A4
INK, TEAL, MUTED = "#33283E", "#136467", "#645668"
style = ParagraphStyle("body", fontName="JhengHei", fontSize=10.5, leading=18, textColor=HexColor(INK), wordWrap="CJK")
c = canvas.Canvas(str(DOCS / "CityLens-ver15-report.pdf"), pagesize=A4)
c.setTitle("CityLens 城市觀測站 ver15 - 期末專題報告")
c.setAuthor("Tylerli543")
page = 0

def base(title, eyebrow="CITYLENS / WPF FINAL PROJECT"):
    global page
    page += 1
    c.setFillColor(HexColor(INK)); c.rect(0, H-112, W, 112, fill=1, stroke=0)
    c.setFillColor(HexColor("#8BD9CB")); c.setFont("JhengHei", 9); c.drawString(42,H-34,eyebrow)
    c.setFillColor(white); c.setFont("JhengHeiBold", 22); c.drawString(42,H-74,title)
    c.setFillColor(HexColor(MUTED)); c.setFont("JhengHei",8)
    c.drawString(42,25,"2026_WpfApp6 / ver15 · 政府開放資料應用")
    c.drawRightString(W-42,25,str(page))
    return H-142

def para(text,y,size=10.5):
    p=Paragraph(escape(text).replace("\n","<br/>"), ParagraphStyle("p",parent=style,fontSize=size,leading=size*1.75))
    _, height=p.wrap(W-84,H)
    p.drawOn(c,42,y-height)
    return y-height-13

def section(title, text, y):
    c.setFillColor(HexColor(TEAL)); c.setFont("JhengHeiBold",13); c.drawString(42,y,title)
    return para(text,y-17)

def end(): c.showPage()


CAPTURES=DOCS/"screenshots-ver15"
coverage=json.loads((CAPTURES/"national-coverage.json").read_text(encoding="utf-8-sig"))
parking=[r for r in coverage["Parking"] if r["Status"].startswith("取得成功")]
fire=[r for r in coverage["Fire"] if r["Status"].startswith("取得成功")]
unavailable=[r["County"] for r in coverage["Fire"] if not r["Status"].startswith(("取得成功","尚未介接"))]
selection=json.loads((CAPTURES/"mobility-selection.json").read_text(encoding="utf-8-sig"))["Rows"]
example_lot=next(r for r in selection if r["LayerName"]=="全臺停車場")
example_traffic=next(r for r in selection if r["LayerName"]=="道路車流")
day=next(r["Retrieved"][:10] for r in parking)
y=base("全臺環境與交通","CITYLENS   /   VER 15   /   期末專題")
y=para("把空品、天氣與出行資訊放進同一張臺灣地圖",y,17)
y=section("使用情境","出門前先查看所在地的 PM2.5 與未來溫濕度，再查看道路車流、施工通報與目的地停車場。遇到空品變化時，可以疊上風場與消防公開案件，對照同一地區各來源的資料時間。",y)
y=section("本版改動","以施工通報為中心，切換 1、3、5 公里，對照圈內車流與由近至遠的停車場，並開啟 Google 地圖導航。新增四個市府停車來源、桃園市區車流，以及復古未來風格與圖標。",y)
y=section("作業實作","以 AQI 範例 6 為起點，使用 C#、.NET 8 WPF 與 OxyPlot.Wpf。資料來自政府開放資料及各縣市消防機關。第三方元件也用於座標轉換與 HTML 解析。",y)
y=section("交付","GitHub：Tylerli543 / 2026_WpfApp6 / ver15\n專題報告含操作說明、資料範圍及實際畫面，完整應用程式、測試與建置工具另附程式碼 PDF。\n本次實機截圖日期："+day,y)
end()

def screenshot(title,image,caption,sections):
    y=base(title)
    y=para(caption,y)
    img=ImageReader(str(CAPTURES/image))
    iw,ih=img.getSize()
    height=(W-84)*ih/iw
    c.drawImage(img,42,y-height,width=W-84,height=height)
    y-=height+22
    for name,body in sections:
        y=section(name,body,y)
    if y<32: raise ValueError("Report text overflow: "+title)
    end()

screenshot("01 / 一鍵查看施工周邊","nearby-construction.png",
    "選一個有座標的施工通報，按「查看施工周邊」。地圖移到工區，保留工區及半徑內已勾選的道路車流與停車場。",
    [("辨識標記",f"三角形為施工，短條為道路偵測器，帶 P 的方塊為停車場。本次選取的停車場距工區 {example_lot['DistanceKm']:.2f} 公里，偵測器相距 {example_traffic['DistanceKm']:.2f} 公里。"),
     ("篩選與縮放","跨縣市計算到工區的直線距離，首次預設 3 公里。調整半徑會更新地圖與列表；拖曳與滾輪只調整視角。有效座標不足或發布來源中斷會影響結果。")])

screenshot("02 / 將查詢縮小到 1 公里","radius-1km.png",
    "在同一工區點選 1 公里。地圖顯示範圍圈，列表的「距工區 km」欄可直接比較各停車場的遠近。",
    [("排序","工區列固定在最前面，其後先列停車場，再列車流偵測站。兩組各依直線距離排序；相同距離依識別碼排序。邊界以完整精度判定，畫面顯示至小數點後兩位。"),
     ("避免帶錯目的地","縮小半徑會取消超出範圍的選取。點圈內有座標的停車場後，導航才會使用新選取的目的地。")])

screenshot("03 / 擴大至 5 公里","radius-5km.png",
    "點選 5 公里可搜尋更遠的場站，亦可關閉任一圖層。無座標的來源資料仍可在原始資料分頁查閱。",
    [("解析地方 API","臺北以場站 ID 串接基本及剩餘位 XML；桃園使用官方座標欄位順序，新竹市取汽車剩餘位。臺中免金鑰端點只提供滿車率燈號，保留燈號且將精確空位留為未知。"),
     ("全臺欄位補查","有 TDX 授權時，依來源實際支援縣市查詢格位配置、營業時間、費率及出入口，以同縣市場站 ID 配對。無有效金鑰或所在地未發布的欄位可到齒輪核對。")])

screenshot("04 / 在疊圖中選取停車場","nearby-parking.png",
    "點選帶 P 的停車場方塊，右側顯示停車詳情與「Google 地圖導航」。施工及車流標記繼續顯示。",
    [("導航目的地","按下按鈕，以停車場經緯度建立 Google 地圖開車路線。點其他圖層或關閉停車後，再次選取有座標的停車場即可導航。"),
     ("保存與匯出","六個勾選、縣市和視角會在下次啟動時還原。可複選不同圖層的列表列，將施工通報、車流及停車資料一起匯出。")])

screenshot("05 / 讀取鄰近道路車流","nearby-traffic.png",
    "同一視角切換至準備查詢的偵測器，可從詳情辨識道路、距工區幾公里，以及來源發布的流量與速度。",
    [("數值單位","列表顯示流量（輛／分），標記色階依車道均速（km/h）。每個偵測器保留原始發布時間，資料不足時呈現未知。"),
     ("地區對照","單一車流圖層以道路分組；在疊圖中以偵測器座標與縣市界線推估縣市，讓三種來源能用相同縣市篩選。")])

screenshot("06 / 施工通報的地區分布","construction-light.png",
    "每根橫條代表目前篩選結果的通報筆數。下方可核對縣市、來源地區、道路、說明與更新時間。",
    [("資料範圍",f"警廣即時路況此次讀到 {coverage['Construction']} 筆道路施工通報。資料反映警廣已發布的路況，長期通報可能持續出現在清單中。"),
     ("找一條路","先選縣市，或輸入道路、地區、施工說明關鍵字。來源未明列縣市時，以通報座標與簡化行政界線推估。跨縣市路段以通報點歸屬，位置不足的紀錄仍保留。")])

screenshot("07 / 點選施工位置","construction-map.png",
    "在臺灣資訊地圖選「道路施工」並縮小查詢範圍。地圖標記與右方列表同步選取。",
    [("解讀詳情","所選通報顯示方向、施工措施、發生與更新時間、來源及縣市判定依據。點選同一位置可輪替重疊標記。"),
     ("道路與離線使用","一般操作會依可視範圍載入 OpenStreetMap 道路圖磚，放大可見街名。自動化截圖停用圖磚下載，保留海岸輪廓、標記與來源署名。")])

screenshot("08 / 從停車場開啟導航","parking-national.png",
    "先選縣市，再按行政區、地址、場名或有無剩餘車位查詢。圖示為新北市官方資料。",
    [("涵蓋與驗證","22 個縣市都有來源設定。六個縣市有免 TDX 金鑰地方來源，其他縣市需 TDX 帳戶。此次市府資料共取得"+ "、".join(r['County']+f" {r['Count']:,} 場" for r in parking)+"。"),
     ("剩餘位與導航","只加總可辨識的一般小型車資料。來源回報的 0、缺值及舊快取分別顯示。選擇有有效座標的停車場，按 Google 地圖導航即可由外部瀏覽器或裝置處理起點與路線。")])

screenshot("09 / 消防公開案件","map-5.png",
    "菱形表示一個行政區。公開案件只以行政區代表點定位，右側可查受理時間、案類與執行狀況。",
    [("官方來源",f"程式接入 15 個縣市消防來源，此次成功取得 {len(fire)} 個。其餘七縣市標為尚未介接。公開清單可能有回程、已返隊、資料缺漏或零筆。"),
     ("空品對照","可從全部案類切換至火災、燃燒或冒煙案件。縣市和行政區共同分組，避免不同縣市的同名行政區混在一起。只輸出行政區，沒有個別案件門牌。")])

screenshot("10 / 同時對照空品、風場與消防","map-overlay.png",
    "圖中勾選空品、風場與消防，其他三層可獨立開關。範例空品與風場採歷史快照，消防為截圖時取得的官方公開資料。",
    [("閱讀地圖","圓點為 PM2.5、風場箭頭指向風吹去方向、消防菱形顯示該區案件筆數。各圖層的數值有自己的單位和資料時間。"),
     ("記住視角","地區、圖層、模式、道路底圖、案類條件、縮放與中心會存於本機。即使來源暫時沒有資料，還原的地區與視角仍會保留。")])

screenshot("11 / 空品與風場指標","air-context.png",
    "空品分頁可切換測站排行與地區平均。因素面板依所選縣市彙整測站與官方消防案件。",
    [("比例的分母","偏東北／偏西南風採具有效方向的測站數作分母，弱風採具有效風速的測站數。排除超過三小時的舊資料，沒有有效分母時顯示資料不足。"),
     ("時間差","空品濃度、風場與消防案件各自有發布、受理或取得時間。這些畫面可比較觀測條件，污染源占比需要另有排放、傳輸與氣象分析。")])

screenshot("12 / 縣市天氣與道路車流","2.png",
    "溫度與相對濕度採雙軸顯示，表格列出時段與降雨機率。這張截圖使用合成預報測試資料。",
    [("天氣資料","氣象署 F-D0047-091 回傳各縣市預報。選擇地區與有效時段，可在天氣圖層查看預報代表點、溫濕度與描述。"),
     ("道路車流","整合高速公路局與桃園市區 VD 的動態及定位檔，以來源與偵測器識別碼區別各站。可看道路、方向、流量、車速與時間；資料涵蓋取決於官方設站。")])

screenshot("13 / 深色外觀與版面","construction-dark.png",
    "復古未來儀表介面以炭紫、青綠與琥珀色呈現。文字搭配分頁圖標、圖層符號與操作按鈕；淺色模式切換為暖象牙底。",
    [("外觀","齒輪的「版面與顯示」可切換淺色、深色或跟隨 Windows。選擇跟隨時，程式會在收到系統個人化設定變更後重新讀取外觀。"),
     ("佈局與輸出","五個圖表頁均可切換上下、左右或圖表優先，亦可拖動分隔線。輸出 PNG 可設定 DPI。切換 API 設定時停用程式內截圖功能。")])

screenshot("14 / 資料來源與匯出","national-sources.png",
    "齒輪集中管理顯示、API 金鑰與資料來源。來源表共 44 列，可分別核對每個縣市的停車與消防狀態。",
    [("金鑰與快取","環境部、氣象署與 TDX 可個別測試授權。勾選記住後加密儲存於目前 Windows 帳戶，也可清除。逐縣市保留來源與取得時間，更新失敗時標記舊資料。"),
     ("交付選取資料","用 Ctrl／Shift 複選資料表中的列再匯出 CSV 或 JSON。混合圖層逐列攜帶自己的來源與時間；未選資料會提示先選取。")])

y=base("15 / 驗證與重現")
y=section("建置與啟動","Windows + .NET 8 SDK，執行 dotnet run --project 2026_WpfApp6.csproj。發佈包適用於已安裝 .NET 8 Desktop Runtime 的 Windows。",y)
y=section("自動檢查","本次本機 307 項檢查通過，涵蓋工區半徑邊界、距離排序、地方 API、專項資料補查、六層共 64 種勾選、縣市篩選、舊版設定還原、選取匯出、API 狀態、地圖設定保存、22 縣市、TWD97 座標、縣市界線、TDX 欄位及跨頁、同名行政區和缺值。部分檢查依本機是否有既有官方樣本執行。",y)
y=section("實機檢查","使用 --capture-report 啟動實際 WPF 視窗。測試 1、3、5 公里、範圍變更、工區與場站點選、導航目的地、深淺色、44 列來源狀態、地圖設定還原、選取匯出及輸出 DPI。自動化驗證導航網址，未向 Google 發送導航要求。",y)
y=section("本次連線","成功讀取警廣及 "+str(len(parking))+" 個縣市停車；消防來源失敗縣市："+("、".join(unavailable) or "無")+"。齒輪可查看各地失敗原因。"+ " 空品歷史資料與合成天氣均在畫面標示；本次沒有以有效 TDX 金鑰完成線上授權，多縣市停車的授權與分頁採模擬回應測試。",y)
y=section("程式與資料出處","GitHub：github.com/Tylerli543/2026_WpfApp6/tree/ver15\n政府資料集（data.gov.tw/dataset/）：40448、37661、37662、161174、122955、102772、128435、25940、83931、129136、139406、139410、15221、7441。氣象署 F-D0047-091。各消防機關原始網址見來源表與 NationalFireService.cs。",y)
if y<32: raise ValueError("Verification page overflow")
end()
c.save()

files=sorted({str(p.relative_to(ROOT)).replace(chr(92),"/") for pattern in
    ("*.cs","*.xaml","*.csproj","*.slnx","*.manifest","Properties/*.cs","Models/*.cs","Services/*.cs","tests/*.cs","tests/*.csproj","tools/*.py",".github/workflows/build.yml")
    for p in ROOT.glob(pattern)})
s=canvas.Canvas(str(DOCS/"CityLens-ver15-source.pdf"),pagesize=A4)
s.setTitle("CityLens ver15 - 完整程式碼附錄"); s.setAuthor("Tylerli543")
page_num=0
def source_page(name):
    global page_num
    page_num+=1
    s.setFillColor(HexColor(INK));s.setFont("JhengHeiBold",12);s.drawString(36,H-35,"CityLens ver15 / 完整程式碼")
    s.setFont("JhengHei",9);s.drawString(36,H-53,name)
    s.setFillColor(HexColor(MUTED));s.setFont("JhengHei",8);s.drawRightString(W-36,22,str(page_num))
    s.setFillColor(HexColor(INK));s.setFont("JhengHei",7.1)
    return H-73
def wrapped(text,width):
    out=[];part=""
    for ch in text:
        if pdfmetrics.stringWidth(part+ch,"JhengHei",7.1)>width:
            out.append(part);part="    "+ch
        else:part+=ch
    out.append(part)
    return out
for name in files:
    y=source_page(name)
    for number,line in enumerate((ROOT/name).read_text(encoding="utf-8-sig").splitlines(),1):
        for part in wrapped(f"{number:04}  "+line.expandtabs(4),W-72):
            if y<42:
                s.showPage();y=source_page(name+" (續)")
            s.drawString(36,y,part);y-=10.5
    s.showPage()
s.save()
print("Report pages:",page,"Source appendix pages:",page_num)
