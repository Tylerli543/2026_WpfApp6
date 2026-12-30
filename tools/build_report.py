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
INK, TEAL, MUTED = "#13384B", "#168F80", "#587084"
style = ParagraphStyle("body", fontName="JhengHei", fontSize=10.5, leading=18, textColor=HexColor(INK), wordWrap="CJK")
c = canvas.Canvas(str(DOCS / "CityLens-ver12-report.pdf"), pagesize=A4)
c.setTitle("CityLens 城市觀測站 ver12 - 期末專題報告")
c.setAuthor("Tylerli543")
page = 0

def base(title, eyebrow="CITYLENS / WPF FINAL PROJECT"):
    global page
    page += 1
    c.setFillColor(HexColor(INK)); c.rect(0, H-112, W, 112, fill=1, stroke=0)
    c.setFillColor(HexColor("#8BD9CB")); c.setFont("JhengHei", 9); c.drawString(42,H-34,eyebrow)
    c.setFillColor(white); c.setFont("JhengHeiBold", 22); c.drawString(42,H-74,title)
    c.setFillColor(HexColor(MUTED)); c.setFont("JhengHei",8)
    c.drawString(42,25,"2026_WpfApp6 / ver12 · 政府開放資料應用")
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

y=base("城市觀測站", "CITYLENS / ver12")
y=para("全臺空品 × 溫濕度預報 × 國道車流 × 臺南停車",y,17)
y=para("視窗化程式設計 · 期末專題報告",y,13)
y=section("專題目標","延續範例 6 的 WPF 空氣品質查詢，將出門前常分散於不同網站的資訊整合在同一個桌面視窗。使用者能先看空品與天氣，再查看國道車流及臺南停車場，並保存自己選取的資料。",y)
y=section("交付內容","完整 WPF 原始碼、四主題圖表與資料表、部分資料 CSV / JSON 存檔、實際程式截圖、操作文件、測試工具與本報告。程式碼全文另附 CityLens-ver12-source.pdf。",y)
y=section("版本與作者","GitHub：Tylerli543 / 2026_WpfApp6\n分支：ver12（由 ver1 延伸）\n驗證及截圖日期：2026-12-30（臺灣時間）\n繳交前請自行補上課程要求的姓名、學號與班級。",y)
y=section("驗證狀態摘要","國道、臺南停車及消防已完成實際連線。空品個人金鑰與天氣授權碼仍須由使用者填入；報告空品截圖為 ver1 歷史快照，天氣為明確標示的合成測試。未將它們當成本次即時資訊。",y)
end()

y=base("01 / 作業要求與功能")
for title,text in [
("即時讀取政府資料","四個 API 加上一個消防公開頁獨立更新；其中國道與臺南停車免金鑰。API 可手動更新，亦可勾選每 5 分鐘更新。使用 async / await，避免等待網路時鎖住視窗。"),
("第三方圖表元件","使用 OxyPlot.Wpf 2.2.0（MIT）：空品測站與縣市平均橫條圖、天氣溫濕度雙軸折線圖、國道車流排行、臺南停車剩餘車位排行。"),
("選擇部分資料存檔","資料表支援 Ctrl / Shift 多列選取。CSV 與 JSON 僅匯出所選資料，附來源、取得時間及模式。沒有選取列時只提示，不擅自匯出所有資料。"),
("自行擴充","增加縣市／道路／行政區篩選、測站與停車場關鍵字搜尋、有剩餘車位篩選、成功資料快取、資料過期提示、PNG 畫面儲存。"),
("與 ver1 的關係","沿用 .NET 8 WPF 專案及既有 AQI JSON 快照，將單一空品頁擴充成四主題。舊 LiveCharts 0.9.7 改為 OxyPlot；原字串數值改為可空型別，未知值不再當成零。"),
("涵蓋範圍","空品、天氣涵蓋來源所提供的全臺縣市；車流是國道偵測器，不涵蓋全部市區道路；停車場依使用者指定採臺南市。地區分布以縣市平均圖呈現，提供六圖層道路地圖；離線輪廓不是行政區界線。")]:
    y=section(title,text,y)
end()

y=base("02 / 系統架構")
for title,text in [
("介面層 · MainWindow.xaml / .cs","WPF 分頁、資料表、圖表、輸入欄位、檔案對話框及 DispatcherTimer。五份資料快照各自保存；同次更新禁止重入，切換篩選不重新呼叫 API。"),
("資料層 · Models","AirRow、WeatherRow、TrafficRow、ParkingRow 使用可空數值，FireRow 保存消防公開案件。Snapshot 記錄 Rows、Mode、Retrieved、Source；DataTime 將未附時區的政府時間解讀為臺灣 +08:00。"),
("服務層 · OpenDataService","共用 HttpClient，25 秒逾時。獨立請求五類資料，國道靜態與動態資料共同讀取。四類 API 成功後將標準化快照保存在 LocalAppData，消防僅保存在本次記憶體，失敗不覆寫成功快取。"),
("解析層 · DataParser","環境部 JSON 支援陣列與 records 包裝；臺南 JSON 讀取 data；氣象署依縣市及預報時間區間整合溫濕度；國道 XML 以 VDID 對應道路與里程。"),
("輸出層 · ExportService","CSV UTF-8 BOM、引號及換行跳脫；外部資料若看似試算表公式，加單引號處理。JSON 保留 null 與完整來源模式。"),
("執行流程","啟動 → 獨立讀取來源 → 解析及驗證 → 更新快照 → 篩選資料 → 重畫圖表 → 選取列 → 存檔。API 失敗則顯示原因與舊資料提示；離線資料僅由使用者手動載入。")]:
    y=section(title,text,y)
end()

y=base("03 / 資料來源與解讀")
for title,text in [
("環境部 AQI / PM2.5","https://data.gov.tw/dataset/40448\n端點資料代碼 aqx_p_432。採測站、縣市、PM2.5、AQI、發布時間及座標。PM2.5 單位 μg/m³；AQI 是另外一個指標，不相加或共用濃度單位。"),
("中央氣象署縣市一週預報","https://opendata.cwa.gov.tw/dataset/forecast/F-D0047-091\n採平均溫度、平均相對濕度、12 小時降雨機率及綜合描述。以預報區間配對；缺少降雨機率的時段保持空白。"),
("高速公路局車輛偵測器","https://data.gov.tw/dataset/37662（動態）\nhttps://data.gov.tw/dataset/37661（靜態）\n依 VDID 連接道路名稱、方向及里程。車流為該偵測器各車道／車種 Volume 合計；不同 VD 車流不可相加當成全國獨立車輛數。"),
("臺南市停車場剩餘車位","https://data.gov.tw/dataset/102772\n採一般小型車總格位 car_total、剩餘 car、行政區、名稱、地址、費率及 update_time。未把身障、婦幼、機車等不同車種相加。"),
("來源授權與限制","政府資料依政府資料開放授權條款第 1 版。來源欄位可能改版；更新成功只代表下載完成，不保證每筆紀錄都新鮮。停車費率空白表示來源未提供，不表示免費。")]:
    y=section(title,text,y)
end()

screens=[
("04 / 空品與地區分布","1.png","ver1 歷史快照，非本次即時空品。","左圖比較目前篩選資料的 PM2.5 最高 12 個測站；右圖為縣市測站算術平均最高 12 縣市。下方資料表保留所有符合篩選的測站。","以縣市下拉選單縮小範圍，輸入測站名稱搜尋。PM2.5 缺值不納入平均。原始發布時間與偏舊筆數放在圖表上方；卡片亦標示離線。"),
("05 / 溫濕度與天氣","2.png","合成測試資料，非氣象署實際預報。","左軸橘線為平均溫度 °C，右軸藍色虛線為相對濕度 %。資料點依預報開始時間排列，每個區間 12 小時。","輸入個人 CWA 授權碼後可取得實際預報。正常啟動不會自動載入合成資料；本圖只驗證解析、表格及雙軸圖。資料表列出區間、降雨機率與描述，未提供的時段留空。"),
("06 / 國道車流","3.png","此次實際連線回應；狀態列記錄取得及來源時間。","排行圖呈現篩選結果中車流最高的 12 個偵測器。表格顯示道路、方向、里程、輛/分、車道均速與偵測器狀態。","道路選單及編號／里程搜尋可篩選來源資料。偵測器異常時，車流及速度顯示未知；任一車種 Volume 缺失時，合計亦為未知。速度為有效車道的算術平均。"),
("07 / 臺南停車場","4.png","此次實際連線回應；含來源偏舊的個別場站。","行政區選單、名稱／地址搜尋、有剩餘車位勾選可快速縮小範圍。排行圖顯示一般小型車剩餘格位；資料表包含地址與收費方式。","圖中選取兩列，示範匯出部分資料。每筆依 update_time 判斷時效。負值表示未知，合法的 0 表示沒有剩餘車位；整體摘要的格數包含篩選結果中有效但可能偏舊的數值。")
]
screens.extend([
("ver12 / 初始疊圖概覽","5.png","空品／風場為 ver1 歷史快照，消防為本次公開頁；自動截圖僅顯示輪廓。","預設顯示空品因素疊圖，以三個勾選框控制空品、風場與消防。同站風標記右上微移，消防為行政區代表點；圖例分別使用濃度、風速及案件數單位。","滾輪縮放、左鍵拖曳平移、點選標記聯動詳情；可選臺南市並按縮放至篩選結果比較局部。地圖全覽重設視角，右表可複選不同圖層後匯出。"),
("ver12 / 版面與 DPI","6-layout.png","實際 WPF 左右並排畫面。","右上角齒輪面板提供上下分割、左右並排、圖表優先。拖曳前四頁分隔線調整比例，設定自動儲存。另提供 80% 至 200% 介面縮放；不足空間可捲動。","PerMonitorV2 跟隨螢幕 DPI；PNG 輸出可選 96/144/192/300 DPI，會改變實際像素與檔案 DPI。已驗證 96/192/300 輸出與 150% 縮放、設定還原；尚未驗證跨雙螢幕切換。")])
screens.extend([
("ver12 / 天氣地圖","map-1.png","本頁使用合成測試預報，非氣象署實際資料。","以來源縣市代表點呈現選定預報時段。標記顏色表示平均溫度，右側詳細資料含溫度、濕度、降雨機率、描述及有效期間。","選擇天氣預報圖層，再選縣市與起始時段。沒有授權碼時須先設定 CWA 金鑰；正常程式不自動載入合成天氣。"),
("ver12 / 國道車流地圖","map-2.png","國道 API 實際回應；顏色為均速視覺分組。","以靜態 VD 座標與動態車流依 VDID 對應。列表主數值為輛/分，顏色依均速；灰色為未知。點選標記或列表，顯示道路、方向、里程、編號、車流及速度。","可依國道與關鍵字篩選；縮放至篩選結果可檢視局部範圍。無效座標保留列表、不繪製；密集標記可放大或用列表選取。"),
("ver12 / 臺南停車地圖","map-3.png","臺南 API 實際回應；逐筆保留來源時效提示。","切換後自動聚焦臺南，以剩餘一般小型車格位分色。右側詳細資料包含名稱、地址、容量、空位、收費、營業時間及原始更新時間。","臺南 lnglat 實際為緯度、經度，已校正；無效座標不顯示在地圖。費率空白表示來源未提供，不是免費。匯出地圖所選列會使用當前圖層來源與單位。")])
screens.append(("ver12 / 齒輪顯示設定","settings-panel.png",
"主畫面僅五個資料／地圖分頁；所有設定整合至右上角齒輪。",
"設定面板分成版面與顯示、API 金鑰、資料來源。顯示分頁集中調整版面配置、介面縮放與 PNG DPI；修改立即生效並保存。按完成、關閉或 Esc 收起，保留原資料分頁。",
"保留上下分割、左右並排、圖表優先，以及 80–200% 介面縮放、96/144/192/300 DPI 輸出。設定存於 display-ver11.json，不會變更 Windows 的全域顯示設定。"))
screens.append(("ver12 / API 與資料來源","settings-sources.png",
"資料來源、離線載入與操作說明集中在齒輪；面板內容可捲動。",
"API 金鑰分頁保留環境部、氣象署密碼欄位、申請連結與套用更新。資料來源分頁包含四個政府資料集、道路與海岸輪廓來源、資料解讀、離線載入與匯出說明。底部顯示更新狀態。",
"可勾選記住金鑰並加密保存，下次啟動載入；亦可清除。金鑰不寫入顯示偏好。API 分頁不提供程式內截圖，因此本報告展示資料來源分頁。關閉設定後仍能正常保存資料頁 PNG。"))
for title,file,caption,body,detail in screens:
    y=base(title)
    img=ImageReader(str(DOCS/"screenshots-ver12"/file)); iw,ih=img.getSize()
    width=W-60; height=width*ih/iw
    c.drawImage(img,30,y-height,width,height)
    y-=height+17
    y=para(caption,y,10)
    y=section("功能說明",body,y)
    y=section("操作與資料注意事項",detail,y)
    end()

y=base("ver12 / 底圖技術與限制")
for title,text in [
("圖資與座標","OpenStreetMap 標準道路圖磚：https://tile.openstreetmap.org/{z}/{x}/{y}.png。以 Web Mercator 統一圖磚與政府資料座標。畫面保留 © OpenStreetMap contributors 署名，齒輪的資料來源分頁提供授權連結。"),
("可見範圍下載","只請求目前視窗所需圖磚；220ms 防抖、最多 4 個並行請求，移動與切換分頁取消舊請求。不預抓圖磚，也不提供整區離線下載。應用程式送出可辨識的 CityLens/8.0 User-Agent。"),
("快取與離線","圖磚在 LocalAppData/CityLensVer2/osm-tiles，最少保留 7 天有效期，過期以 ETag／Last-Modified 條件更新。斷線可使用已有快取；過期標為舊快取，未快取區域回到海岸輪廓。按「重試底圖」重新嘗試，或取消「道路底圖」使用輪廓。"),
("驗證方式","沿用 16 項模擬 HTTP／投影測試，涵蓋七天快取、304、斷線、錯誤 PNG、取消及座標往返。道路連線在 ver6 正常互動程式完成驗證，ver12 延續同一底圖；歷史街道截圖保留在 screenshots-ver6。其餘自動截圖刻意停用圖磚下載，並在畫面註明輪廓模式。"),
("服務及授權","底圖須網路且不保證持續可用；政府數值與底圖為獨立來源。署名與授權：https://www.openstreetmap.org/copyright\n圖磚政策：https://operations.osmfoundation.org/policies/tiles/\n快取圖磚不隨原始碼或發佈包分送。")]:
    y=section(title,text,y)
end()

y=base("ver12 / Google 地圖導航")
for title,text in [
("兩個操作入口","臺南停車場資料頁選取一列後，按上方「Google 地圖導航」。或到資訊地圖切換臺南停車場，點選標記或列表，再按詳細資料下方的導航按鈕。按鈕提示顯示目前目的地名稱。"),
("目的地與起點","使用來源經緯度，Google URL 的 destination 順序是緯度、經度；以固定小數點格式與 URL 編碼處理。採駕車模式，不設定 origin，起點由 Google 地圖使用可用位置或讓使用者填入。程式不讀取目前定位。"),
("開啟方式與限制","點按後才以 Windows 預設瀏覽器開啟 Google 地圖，不需要 Google API 金鑰。Windows 通常顯示路線預覽；逐向導航依 Google 地圖與裝置支援。資料座標不一定等於車輛入口，需自行確認。"),
("選取狀態","未選取或無有效座標時停用；非停車圖層隱藏導航入口，避免沿用舊目的地。多選仍以 SelectedItem 為導航目標，不會一次開啟多個瀏覽器。瀏覽器啟動失敗會顯示提示。"),
("本次驗證","沿用 7 項 URL／座標驗證。WPF 檢查停車表格與地圖導航狀態、清除選取及圖層切換。ver6 實際點選海安路地下停車場，確認 Microsoft Edge 開啟 Google 地圖路線頁；ver12 回歸測試導航目的地與按鈕狀態，未測試實際行車導航。"),
("官方參考","Google Maps URLs：https://developers.google.com/maps/documentation/urls/get-started\n使用 api=1、destination、travelmode=driving、dir_action=navigate；程式不包含使用者起點或 API 金鑰。")]:
    y=section(title,text,y)
end()

y=base("ver12 / 記住與清除金鑰")
for title,text in [
("操作步驟","右上角齒輪 → API 金鑰 → 輸入金鑰 → 勾選「記住 API 金鑰」→ 按儲存金鑰，或套用並更新。下次開啟會自動載入。僅勾選而未按儲存，不會寫入檔案。"),
("清除與本次使用","取消勾選會刪除儲存檔，保留本次欄位。按清除已儲存金鑰會刪除儲存檔、清空兩個欄位並取消勾選。兩欄空白再儲存也會清除；單一欄位空白可正常保存。"),
("Windows 加密保存","使用系統 ProtectedData / DPAPI CurrentUser，檔案位置為 %LOCALAPPDATA%/CityLensVer2/api-keys.dpapi。只有加密資料寫入磁碟；先寫加密暫存檔，再替換原檔。金鑰不進入顯示偏好、GitHub 或發佈壓縮檔。"),
("載入順序與失敗","有可讀的儲存檔時採整份儲存內容；否則讀取環境變數。清除不修改環境變數。檔案無法讀取、保存或清除時顯示提示；錯誤訊息不輸出金鑰。需以對應的 Windows 帳戶使用。"),
("驗證與範圍","新增 14 項測試，使用合成金鑰與獨立目錄，包括跨程序重新載入、替換、清除、空欄、損壞檔、寫入失敗及環境變數順序。WPF 檢查記住／儲存／載入／取消／清除。報告模式不讀寫真實儲存金鑰，也忽略環境變數。"),
("保護範圍與參考","保護範圍是 Windows 帳戶，不保證同帳戶其他程式無法讀取，也不適合作為可攜式備份。官方說明：https://learn.microsoft.com/en-us/dotnet/api/system.security.cryptography.protecteddata\nAPI 分頁維持程式內截圖限制，因此未加入金鑰畫面。")]:
    y=section(title,text,y)
end()

y=base("08 / 選取資料存檔")
for title,text in [
("操作步驟","1. 在任一資料分頁完成篩選。\n2. 按住 Ctrl 選取不連續列，或 Shift 選取連續列。\n3. 按「匯出選取列 CSV / JSON」。\n4. 在檔案對話框選擇格式及路徑，完成後查看狀態列筆數。"),
("CSV","使用 UTF-8 BOM，Excel 可顯示繁體中文。所有欄位以雙引號包覆；欄位內的引號加倍。未知數值保留空欄位。一般列附 Source、Mode、RetrievedAt；地圖列為 Source、Mode、Retrieved 與 LayerName，不重複欄名。"),
("JSON","一般資料附 Source、Mode、RetrievedAt、ExportedAt、Count 與 Rows。地圖採 Sources 與 Rows，各列保留個別來源及時間。數值缺失為 null，便於後續程式辨識未知與零的差異。"),
("實際匯出範例","docs/export-examples/selected-parking.csv\ndocs/export-examples/selected-parking.json\n範例包含海安路地下停車場與東光路地下停車場兩筆實際來源資料。檔案紀錄當時取得時間，不能作為稍後的即時車位保證。"),
("PNG 畫面","「儲存畫面 PNG」將目前資料分頁完整輸出。齒輪的 API 金鑰分頁不提供程式內截圖，其他設定分頁可截圖。原始截圖保存在 docs/screenshots-ver12/。")]:
    y=section(title,text,y)
end()

y=base("09 / 驗證與已知限制")
for title,text in [
("建置與自動檢查","主程式 Debug / Release 建置成功，0 警告、0 錯誤。測試程式本次 200 項通過，含實際臺南停車 JSON、國道 XML 及消防 HTML。乾淨 clone 沒有 tmp 回應檔時，執行 196 項離線檢查。"),
("重點測試","空白／負值哨兵、合法零、NaN、臺灣時間、過期提示、環境部 records 包裝、API 錯誤物件、CWA 時段配對、XML namespace、異常 VD、CSV 引號／換行、公式樣式文字、UTF-8 BOM、只匯出兩筆及列身分一致性。"),
("實際畫面測試","透過 WPF 本身啟動、佈局及 RenderTargetBitmap 輸出，不是手繪 UI 模型。截圖模式檢查五個主分頁、三個齒輪分頁、API 截圖拒絕、金鑰關閉重開保留且不寫入設定、離線入口、六圖層、導航與 DPI，執行正常結束。"),
("尚未完成的外部驗證","環境部既有／共用金鑰碰到每日額度限制，需使用者填個人金鑰再驗證。氣象署未提供授權碼，因此尚未完成實際 API 授權連線，僅有官方欄位格式的合成測試。"),
("套件檢查限制","測試專案還原曾顯示 NU1900，表示 NuGet 弱點清單連線失敗。這不影響 200 項功能檢查，但不代表已完成第三方套件弱點稽核。"),
("後續擴充","可增加臺南市區車流、長期歷史趨勢與收藏場站。本版沒有將即時快照推論為空污與車流的因果關係，也未實作以上延伸功能。")]:
    y=section(title,text,y)
end()

y=base("10 / 安裝、重現與繳交")
for title,text in [
("執行環境","Windows 10 / 11、.NET 8 SDK；若只執行發佈資料夾，需要 .NET 8 Desktop Runtime。Visual Studio 可直接開啟 2026_WpfApp6.csproj。"),
("下載與啟動","git clone --branch ver12 https://github.com/Tylerli543/2026_WpfApp6.git\ncd 2026_WpfApp6\ndotnet restore 2026_WpfApp6.csproj\ndotnet run --project 2026_WpfApp6.csproj"),
("設定金鑰","環境部：https://data.moenv.gov.tw/\n氣象署：https://opendata.cwa.gov.tw/\n在右上角齒輪 → API 金鑰分頁貼上個人金鑰後按「套用並更新」。未記住時金鑰僅保留在記憶體；勾選後儲存為 DPAPI 加密檔。不要將金鑰放入 GitHub 或聊天訊息。"),
("測試與發佈","dotnet run --project tests/CityLens.Tests.csproj\ndotnet publish 2026_WpfApp6.csproj -c Release -o artifacts/app\n快取：%LOCALAPPDATA%/CityLensVer2/"),
("繳交清單","GitHub ver12 分支完整原始碼；本報告 PDF；程式碼全文 PDF；四個分頁 PNG；CSV／JSON 匯出範例。請在課程要求欄位補姓名、學號及班級，並以自己的金鑰完成空品與天氣實際連線確認。"),
("文件與官方參考","README.md 為完整操作說明，tools/build_report.py 為報告重建原始碼。\n氣象署格式文件：https://opendata.cwa.gov.tw/opendatadoc/Forecast/F-D0047-001_093.pdf\nOxyPlot：https://github.com/oxyplot/oxyplot")]:
    y=section(title,text,y)
end()
y=base("11 / ver12 金鑰測試連線")
for title,text in [
("操作位置","右上齒輪 → API 金鑰；環境部與氣象署欄位下方各有「測試連線」按鈕及獨立結果。測試目前輸入，無須先儲存，也不會覆寫主畫面或成功快取。"),
("結果與失敗原因","讀到正確的空品／預報資料才顯示有效。HTTP 401 或環境部已確認的失效文字顯示驗證未通過；403 顯示權限／存取限制；429 顯示額度限制；5xx 顯示官方服務異常。逾時、網路失敗、格式錯誤均表示無法判定，不把它們誤當成失效金鑰。"),
("非同步與資料保護","兩個按鈕各自防止重複測試。修改或清除輸入即清除舊結果；進行中的舊請求完成後也不能覆蓋新輸入狀態。畫面不顯示原始回應、請求 URL 或例外全文，避免服務錯誤訊息回傳金鑰。API 頁仍禁止程式內 PNG 截圖，因此本報告用操作文字記錄此功能。"),
("外部實測","用明確無效字串實際呼叫兩個官方 API：環境部 HTTP 200 但回覆金鑰不存在／已失效；氣象署 HTTP 401。兩者已對應到驗證失敗。未使用或要求提供個人金鑰；有效金鑰的正向連線仍須使用者自行確認。"),
("回歸測試","本機 200 項檢查通過；乾淨 clone 為 196 項（其餘 4 項使用本機下載的交通、停車及消防回應）。WPF 截圖模式另驗證按鈕、空白輸入、過期測試結果排除、消防篩選及合成風場比例。")]:
    y=section(title,text,y)
end()
y=base("12 / 風場與消防：計算與界限")
for title,text in [
("風場觀察","空品分頁新增「風場與消防 · 空品因素」。使用環境部 WIND_SPEED（m/s）、WIND_DIREC（度）；沿用縣市／測站篩選，同站保留最新時間資料。只計入來源 3 小時內、未超前 10 分鐘的觀測，缺值或過期資料不當成 0。"),
("比例公式","比例 = 符合條件站數 / 有效站數 × 100%。偏東北風為 [22.5°,67.5°)，偏西南風為 [202.5°,247.5°)，分母只計風速大於 0 且有風向的測站。弱風為風速小於 2 m/s（本專題門檻），分母為有效風速測站。弱風與風向組別可重疊，不能加總為污染貢獻率。"),
("天氣與空品解讀","依環境部科普：東北風可能夾帶境外污染，迎風區也可能有較好擴散；西南季風常伴水氣與降雨，下風區仍可能累積。單一測站風向不能診斷東北季風／西南氣流，也不能確定目前污染原因。本版不建立污染來源百分比或天氣系統預測模型。"),
("消防範圍","即時讀取臺南消防局公開 HTML 列表，預設只看火災／燃燒／冒煙案類，可切換全部案類。保留受理時間、行政區、案類與執行狀況；不保存門牌、派遣分隊或精確座標。Ctrl / Shift 複選後可匯出 JSON / CSV。已返隊與舊案件不等同正在燃燒；公開頁不是完整歷史出勤統計。"),
("來源與限制","消防：https://119dts.tncfd.gov.tw/DTS/caselist/html\n風場：https://data.moenv.gov.tw/dataset/detail/AQX_P_432\n東北季風：https://airtw.moenv.gov.tw/cht/Encyclopedia/pedia02/pedia2_1.aspx\n西南季風：https://airtw.moenv.gov.tw/cht/Encyclopedia/pedia02/pedia2_4.aspx\n消防是額外官方網頁來源，版面可能變更；欄位不符即顯示失敗並保留上次列表。未採用僅在應變中心開設期間更新的 EMIC 當日常出勤資料。")]:
    y=section(title,text,y)
end()
for title,filename,caption in [
("13 / 空品因素：實際消防列表","air-context.png","消防來自本次公開頁擷取；空品為 ver1 歷史快照，因此過期風場不參與比例，顯示無可用資料。"),
("14 / 百分比介面驗證","air-context-synthetic.png","左側為明確標示的三站合成風場，非實際觀測；各組 1/3 = 33.3%。右側仍為本次官方消防列表。")]:
    y=base(title);y=para(caption,y)
    img=ImageReader(str(DOCS/"screenshots-ver12"/filename));iw,ih=img.getSize();height=(W-84)*ih/iw
    c.drawImage(img,42,y-height,width=W-84,height=height);y-=height+22
    y=section("操作說明","可查看風場分母、資料時間與解讀說明；右側可切換消防案類、複選匯出並開啟官方頁。面板內可更新全部資料、儲存 PNG，按 Esc 關閉。",y)
    end()
y=base("15 / ver12 六圖層地圖")
for title,text in [
("切換與操作","在臺灣資訊地圖的圖層選單，保留空品、天氣、車流、停車，再加入風向風速與臺南消防。點選地圖標記或列表會同步顯示詳情，支援分組、搜尋、選取匯出與 PNG。消防切換時自動聚焦臺南，地圖圖層不增加主畫面分頁數。"),
("風向風速","使用環境部測站座標及 WIND_SPEED / WIND_DIREC。風速以 m/s 顯示及分色；箭頭表示風吹去方向，資料角度則是風吹來方向，例如北風箭頭朝南。靜風、風向缺值或風速缺值只畫圓點，不假造方向。詳情含風速、風向、PM2.5、AQI、發布時間與來源。"),
("消防行政區彙整","同一行政區的案件合成一個菱形，數字代表符合案類篩選的案件筆數；點選後列出各案件編號、受理時間、案類及執行狀況。預設只看火災／燃燒／冒煙，也可切換全部案類，再以行政區或關鍵字篩選。"),
("代表點與位置限制","座標由國土測繪中心 TOWN_MOI_1140318 官方區界，以 Shapely representative_point 取區內點，全部 37 區均驗證點在區界內。它不是事故現場、區公所、消防分隊或幾何中心。畫面及匯出皆註明代表點；消防不提供事故街道跳轉與導航。未知行政區留在列表，不強塞座標。"),
("驗證及參考","新增 29 項離線檢查，本機總計 200 項；乾淨 clone 196 項。WPF 另驗證六圖層、實際標記命中測試、詳情連動、消防分組／案類切換、搜尋空結果清除舊詳情，以及定位限制。\n區界來源：https://data.gov.tw/dataset/7441\n風向定義：https://edu.cwa.gov.tw/PopularScience/wt/wt_7.html\n重建座標工具：tools/build_district_points.py；WPF 執行不需要 Python。")]:
    y=section(title,text,y)
end()
for title,filename,caption,description in [
("16 / 風向風速地圖","map-4.png","ver1 歷史空品快照所附風場，明示離線與偏舊；不是本次即時觀測。","箭頭依測站風向繪製，指向風吹去方向。點選測站後，右側顯示來向角度、風速及發布時間；可依縣市篩選或搜尋測站。最新資料需個人環境部金鑰。"),
("17 / 臺南消防地圖","map-5.png","消防為本次官方公開頁擷取；菱形為行政區代表點，不是事故現場。","地圖依行政區彙整符合篩選的案件；右側詳情優先顯示案件及執行狀態。取消只看火災／燃燒／冒煙可納入其他案類。已返隊與舊案件不能視為正在燃燒。"),
("18 / 消防分組與篩選測試","map-fire-synthetic.png","明確標示的合成案件，用於驗證兩案同區、一般救護與未知行政區處理，非實際災情。","安平區兩筆合成案件彙整成一點；篩選後數字為 2。未知行政區保留於列表；匯出包含 Approximate、LocationSource 與完整案件 Details，避免將代表點誤用為事故座標。")]:
    y=base(title);y=para(caption,y)
    img=ImageReader(str(DOCS/"screenshots-ver12"/filename));iw,ih=img.getSize();height=(W-84)*ih/iw
    c.drawImage(img,42,y-height,width=W-84,height=height);y-=height+22
    y=section("操作與資料解讀",description,y)
    end()
y=base("19 / ver12 空品因素疊圖")
for title,text in [
("使用方式","臺灣資訊地圖首次啟動預設開啟「空品因素疊圖」，同時勾選空氣品質、風向風速與臺南消防。可以任意開關三個圖層；全關閉時清空標記、列表與詳情。原本六個單一圖層仍可從檢視選單切換；切回疊圖保留本次勾選，下次啟動也會還原勾選、地區與視角。"),
("辨識與點選","圓點是 PM2.5，箭頭是風場，菱形是消防行政區案件彙整；三列圖例各自使用正確單位與色階。為方便選取同站空品與風場，風標記固定往畫面右上微移 18 個 WPF 單位，細線連回測站；原始座標與匯出內容不變。詳情與列表均標示圖層名稱。"),
("篩選與視角","疊圖的地區選單使用縣市；選臺南市會同時保留臺南測站與各區消防代表點。搜尋會作用於已勾選圖層，消防案類篩選僅作用於消防。勾選不重設地圖縮放或中心；取消所選圖層會清除舊詳情。可按縮放至篩選結果重新取景。"),
("多來源匯出","可複選不同圖層的列表列一起輸出。JSON 包含 Sources、Count、Rows、ExportedAt；各列保留 LayerName、Source、Mode、Retrieved、Published、DirectionDegrees、Approximate 與 LocationSource。CSV 每個欄名僅出現一次，不把第一列來源套用到全部資料。"),
("對照限制與驗證","不同來源的時間不一定一致；畫面分開顯示空品／風場與消防的來源狀態。代表點不是火場位置，畫面接近或風向一致都不能直接證明污染因果。新增 24 項檢查，本機總計 200 項、乾淨 clone 196 項；WPF 另驗證三層點選、取消勾選清除舊內容、全關閉清空命中區、保留視角、跨模式及混合匯出。")]:
    y=section(title,text,y)
end()
for title,filename,caption,description in [
("20 / 三層同時對照","map-overlay.png","空品與風場使用 ver1 歷史快照（非即時），消防為本次官方公開頁；資料時間分開顯示。","三個勾選框同時開啟，篩選臺南市；點選消防菱形時，右側顯示所屬圖層及該區案件詳情。圖例分開列出空品 μg/m³、風場 m/s 與消防筆數。"),
("21 / 點選風場箭頭","overlay-detail-Wind.png","風場來自明確標示的歷史測站快照；不代表本次即時觀測或污染傳播預測。","同站空品圓點與風場標記可分別點選。箭頭指向風吹去方向，詳情列出風吹來的角度、風速、PM2.5、AQI 與發布時間；右上微移只影響繪圖，不改座標。"),
("22 / 全部關閉的狀態","map-overlay-none.png","取消三個勾選後不再繪製資料標記，底圖及圖例保留，清楚提示未勾選圖層。","無資料的狀態不等於空氣良好或無火災。重新勾選即可顯示已載入資料，不需要重新下載 API。關閉圖層後，其舊選取與可點選區也同步移除。")]:
    y=base(title);y=para(caption,y)
    img=ImageReader(str(DOCS/"screenshots-ver12"/filename));iw,ih=img.getSize();height=(W-84)*ih/iw
    c.drawImage(img,42,y-height,width=W-84,height=height);y-=height+22
    y=section("操作說明",description,y)
    end()
y=base("23 / ver12 地圖設定記憶")
for title,text in [
("操作方式","調整地圖後不必另外按儲存。停止操作約 0.5 秒自動保存；正常關閉視窗時再立即保存最後變更。下次進入臺灣資訊地圖會還原，右側顯示已還原／已儲存或失敗訊息。"),
("記住的項目","空品、風場、消防三個勾選框（含全關閉）、最後檢視模式與地區、地圖中心經緯度及縮放級別，也保留道路底圖與消防案類選項。搜尋字詞、天氣時段、選取列及主分頁不儲存；啟動仍從資料首頁開始。"),
("載入期間保護","還原在 API 資料載入前執行。尚無資料、連線失敗、無案件或關閉全部圖層時，地區不退回全部。資料到達只更新標記，不重設視角。切換主分頁再回地圖也保留中心與縮放。"),
("保存方式與例外","設定位於 %LOCALAPPDATA%/CityLensVer2/map-settings.json，版本 1 格式，暫存後替換；不含 API 金鑰或資料快照。損毀、過大、不支援版本與無效座標採預設並顯示原因；寫入失敗保留本次操作但提示下次可能無法還原。版面與 DPI 沿用 display-ver11.json。"),
("驗證","新增 36 項檢查，含另開程序讀回設定、8 種勾選、7 種模式、無效檔案與寫入失敗；本機 200 項通過，乾淨 clone 196 項。WPF 建立五個新視窗，驗證自動保存、關閉前最後變更、還原後載入資料、分頁切換、全關閉、單一停車模式與詳情。測試設定隔離在 tmp 目錄。")]:
    y=section(title,text,y)
end()
for title,filename,caption,description in [
("24 / 關閉前的設定","map-settings-before.png","空品／風場為歷史快照；本頁取消消防與道路底圖，選擇臺南市，縮放至 z10。","圖層與地區調整後自動儲存，右側顯示已儲存。測試在關閉前再微移中心位置，確認最後一刻的變更也會寫入。"),
("25 / 新視窗還原","map-settings-restored.png","重新建立 WPF 視窗，從隔離設定檔還原；資料載入後仍保留相同勾選、地區與 z10。","驗證已還原狀態、中心經緯度及縮放完全一致。切換分頁再回來不跳回全臺；點選恢復後的測站，右側仍可查看詳情與原始資料時間。")]:
    y=base(title);y=para(caption,y)
    img=ImageReader(str(DOCS/"screenshots-ver12"/filename));iw,ih=img.getSize();height=(W-84)*ih/iw
    c.drawImage(img,42,y-height,width=W-84,height=height);y-=height+22
    y=section("操作說明",description,y)
    end()
c.save()

# Source appendix: all application code, project configuration, tests and report generator.
files=["2026_WpfApp6.csproj","2026_WpfApp6.slnx","App.xaml","App.xaml.cs","Properties/AssemblyInfo.cs","Services/MapPreferenceStore.cs","MapPersistence.cs","MapPersistenceVerification.cs","tests/Ver12Tests.cs",
       "Models/DashboardModels.cs","Services/DataParser.cs","Services/OpenDataService.cs","Services/ContextMapData.cs","Services/DistrictLocations.cs","Services/WindDisplay.cs","MapVerification.cs","tests/Ver10Tests.cs","Services/MapComparison.cs","OverlayVerification.cs","tests/Ver11Tests.cs","tools/build_district_points.py","Assets/tainan-district-points.json","Assets/README.md",
       "Services/ExportService.cs","MainWindow.xaml","MainWindow.xaml.cs","ContextDashboard.cs","Services/AirContext.cs","Services/ApiConnectionTester.cs","tests/Ver9Tests.cs",
       "Services/MapData.cs","Services/WebMercator.cs","Services/StreetTileCache.cs","Services/ParkingNavigation.cs","NavigationDashboard.cs","ApiKeySettings.cs","Services/ApiKeyStore.cs","MapDashboard.cs","TaiwanMap.cs","DisplayLayout.cs","app.manifest","tests/CityLens.Tests.csproj","tests/Program.cs","tests/TileTests.cs","tests/ApiKeyTests.cs","tools/build_report.py"]
s=canvas.Canvas(str(DOCS/"CityLens-ver12-source.pdf"),pagesize=A4)
s.setTitle("CityLens ver12 - 完整程式碼附錄"); s.setAuthor("Tylerli543")
page_num=0
def source_page(name):
    global page_num
    page_num+=1
    s.setFillColor(HexColor(INK));s.setFont("JhengHeiBold",12);s.drawString(36,H-35,"CityLens ver12 / 完整程式碼")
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
