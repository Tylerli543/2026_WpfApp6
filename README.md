# CityLens 城市觀測站 — ver11

由 ver10 新增「空品因素疊圖」，以勾選框同時顯示空品、風場與消防，保留六個單一圖層與點選詳情。保留兩組 API 連線測試、消防列表及風場測站占比。保留 Windows DPAPI 加密記住／清除金鑰。主畫面維持五個資料／地圖分頁，齒輪集中管理顯示、API 金鑰與資料來源。

以 [ver1 AQI 範例](https://github.com/Tylerli543/2026_WpfApp6/tree/ver1) 為基礎的 WPF 期末專題。
整合 **全臺 PM2.5 / AQI、縣市溫濕度預報、國道車流與臺南市停車資訊**。

![整合齒輪設定](docs/screenshots-ver11/settings-panel.png)

## 快速開始

需要 Windows 10/11、.NET 8 SDK（或支援 .NET 8 WPF 的 Visual Studio）。

```powershell
git clone --branch ver11 https://github.com/Tylerli543/2026_WpfApp6.git
cd 2026_WpfApp6
dotnet restore 2026_WpfApp6.csproj
dotnet run --project 2026_WpfApp6.csproj
```

Visual Studio 可直接開啟 `2026_WpfApp6.csproj`；舊版 Visual Studio 若不支援 .slnx，仍可開啟 csproj。

1. 程式啟動會讀取國道與臺南停車資料。
2. 點右上角 ⚙ →「API 金鑰」，填入環境部及氣象署個人金鑰，按「套用並更新」。
3. 未勾選記住時，金鑰只保留本次執行；勾選後按「儲存金鑰」或「套用並更新」會加密保存。也支援自行設定 `MOENV_API_KEY`、`CWA_API_KEY` 環境變數；不要把金鑰提交至 GitHub。
4. 空品沒有金鑰時，可由 ⚙ →「資料來源」按「載入上次快取／ver1 空品快照」觀看原專案離線資料，畫面會清楚標示非即時。
5. 天氣沒有授權碼時正常程式不載入假資料；報告中的天氣畫面是明確標示的合成測試。

## 功能與作業要求

| 作業要求 | ver11 實作 |
|---|---|
| 政府開放資料即時讀取 | 四個來源獨立非同步連線；手動更新、選用每 5 分鐘自動更新 |
| 第三方元件 | OxyPlot.Wpf 2.2.0（MIT）橫條圖與雙軸折線圖 |
| 選取部分資料存檔 | Ctrl/Shift 多列選取，匯出 UTF-8 BOM CSV 或含來源資訊的 JSON |
| 自行擴增 | 縣市、行政區、道路篩選與搜尋；空品地區排行；溫濕度預報；車流與停車排行 |
| 完整程式碼 | MainWindow、Models、Services、tests 與建置專案 |
| PDF 與畫面截圖 | [專題報告](docs/CityLens-ver11-report.pdf)、[程式碼附錄](docs/CityLens-ver11-source.pdf)、[原始截圖](docs/screenshots-ver11/) |

資料表保留全部篩選結果；排行圖顯示最高 12 筆，圖表可縮放。縣市圖使用目前篩選資料的測站算術平均，
另提供 OpenStreetMap 道路底圖與 Natural Earth 離線海岸輪廓，也不將站點平均視為人口加權暴露量。AQI 與 PM2.5 保持分開單位。

## 資料來源

| 資料 | 官方入口 | 授權／範圍 |
|---|---|---|
| AQI、PM2.5 | [政府資料集 40448](https://data.gov.tw/dataset/40448) / [環境部](https://data.moenv.gov.tw/) | 全臺測站；需個人 API 金鑰 |
| 縣市一週天氣 | [氣象署 F-D0047-091](https://opendata.cwa.gov.tw/dataset/forecast/F-D0047-091) | 全臺縣市，逐 12 小時；需 CWA 授權碼 |
| 國道車流 | [VD 動態 37662](https://data.gov.tw/dataset/37662)、[靜態 37661](https://data.gov.tw/dataset/37661) | 全臺國道；免金鑰 |
| 停車場 | [臺南市 102772](https://data.gov.tw/dataset/102772) | 臺南路外停車場一般小型車格位；免金鑰 |

資料依政府資料開放授權條款第 1 版；數值、場站範圍與更新頻率以各機關實際提供為準。
API URL 與解析程式集中在 `Services/OpenDataService.cs`、`Services/DataParser.cs`。
氣象資料格式參考：[官方產品說明](https://opendata.cwa.gov.tw/opendatadoc/Forecast/F-D0047-001_093.pdf)。

## 資料品質與計算

- 空白、負值哨兵及非數字視為未知（null）；合法 0 保留。表格顯示「—」，JSON 是 null，CSV 空欄位。
- PM2.5 平均只納入有效站點；圖表不把缺測值當成 0。
- 天氣是預報，左軸 °C、右軸 %；降雨機率未提供的時段留空。
- 車流將同一 VD 的所有車道／車種 Volume 合計（輛/分）；任一車種缺值時，合計為未知。
- 異常 VD 不納入車流及速度；車道均速為有效車道速度的算術平均，並非車流加權速度。
- 停車是「一般小型車」剩餘格位，未合併身障、婦幼、機車格位。費率與營業時間空白代表來源未提供，非免費或全天營業。
- 空品逾 3 小時、國道逾 10 分鐘、停車逾 30 分鐘標為偏舊；門檻是本專題自訂提示。資料可能在一次下載中同時包含新舊紀錄。
- 更新失敗保留上次畫面並標示失敗；不自動將快取冒充即時資料。
- 政府資料與道路快取位於 `%LOCALAPPDATA%/CityLensVer2/`，快取內容不含金鑰；記住金鑰另存為加密檔。政府資料快取需手動點擊載入；道路圖磚依有效期限自動重用。
- CSV 每個欄位加引號並跳脫引號／換行，公式樣式外部文字加前置單引號。

## 匯出與截圖

在任一資料分頁選取資料列（Ctrl / Shift），按「匯出選取列 CSV / JSON」。
「全選篩選結果」只選取目前可見的篩選資料。
未選取任何列會提示，不會默認匯出全量資料。

一般資料匯出包含 Source、Mode、RetrievedAt；JSON 另有 ExportedAt、Count。地圖匯出逐列保留 Source、Mode、Retrieved 與 LayerName；JSON 以 Sources 彙列各來源，避免混合圖層時誤用單一來源。
[兩筆臺南停車 CSV 範例](docs/export-examples/selected-parking.csv) 與
[JSON 範例](docs/export-examples/selected-parking.json) 為實際 API 回應快照。

「儲存畫面 PNG」保存當前資料分頁；齒輪的 API 金鑰分頁禁止程式內截圖；其他設定分頁可以截圖。

## 驗證

```powershell
dotnet build 2026_WpfApp6.csproj
dotnet run --project tests/CityLens.Tests.csproj
dotnet publish 2026_WpfApp6.csproj -c Release -o artifacts/app
```

本次主程式編譯 0 警告、0 錯誤。測試工具完成 164 項檢查（含本機 tmp 的實際來源回應）；
乾淨 clone 沒有 tmp 時執行 160 項離線檢查。測試還原曾出現 NU1900（NuGet 弱點清單連線失敗），不影響測試結果，亦不代表完成套件弱點稽核。

**實際連線狀態：** 國道、臺南停車及消防已成功。ver9 已用無效測試字串確認環境部失效回應及氣象署 HTTP 401；未取得個人有效金鑰，正向授權測試仍須由使用者確認。
天氣無個人授權碼，僅完成官方欄位格式的合成資料解析與畫面測試，尚未完成實際授權連線驗證。
報告截圖中的空品為 ver1 快照、天氣為合成測試，國道與停車為此次線上回應；每張圖均有標示。

## 專案結構

- `MainWindow.xaml / .cs`：WPF 介面、篩選、圖表、選取匯出、更新排程。
- `Models/DashboardModels.cs`：五種資料列、快照與臺灣時間處理。
- `Services/DataParser.cs`：JSON/XML 解析、缺值處理與統計。
- `Services/OpenDataService.cs`：政府 HTTP API 與成功資料快取。
- `Services/ExportService.cs`：選取列 CSV / JSON 匯出。
- `data.json`：繼承自 ver1 的空品歷史快照。
- `samples/weather-fixture.json`：合成解析測試；正常啟動不載入。
- `tests/`：不依賴額外測試套件的驗證工具。
- `docs/`：報告、程式碼 PDF、實際畫面與匯出範例。
- `tools/build_report.py`：可重新產生 PDF 的報告原始碼。

報告截圖重建：建置後在專案根目錄執行
`bin/Debug/net8.0-windows/2026_WpfApp6.exe --capture-report`。
此模式不下載道路圖磚，地圖截圖明示為輪廓模式；街道實際畫面需正常啟動後使用「儲存畫面 PNG」。此模式會在必要時載入標示為離線／合成的測試資料，保存截圖後結束；一般啟動不會自動載入合成天氣。

## 版本差異

ver11 保留原專案的 WPF、.NET 8 與 AQI JSON 工作流程，將單一空品視窗擴充為四主題。
舊 LiveCharts 0.9.7 改為 OxyPlot 2.2.0；舊 AQIdata 類別改為可空數值的 AirRow。
移除原程式內嵌金鑰，並以明確的離線模式取代無聲降級。

## 地圖、版面與 DPI 操作

- 「臺灣資訊地圖」依真實測站經緯度呈現；點選圓點可選取右側資料列，表格選取也會標示地圖測站。右表可 Ctrl/Shift 複選並匯出。
- 滾輪縮放、按住左鍵拖曳平移，「地圖全覽」恢復初始視角；地圖具有獨立分組與關鍵字篩選。資料來源模式／時間保留顯示，離線資料不標成即時。
- PM2.5 色階為專題視覺分組（<10、10–<25、25–<50、≥50 μg/m³），不是官方 AQI 健康分級；未知值為灰色。
- 海岸輪廓：Natural Earth 1:10m admin_0_countries 的 TWN feature，公有領域；不是行政區界線或導航圖。來源及授權見 Assets/README.md。
- 點右上角齒輪，在面板選擇上下分割、左右並排、圖表優先；前四頁圖表／表格之間的藍灰色分隔線可拖曳，比例會保存。地圖頁也可拖曳左右分隔線（本版地圖比例不保存）。
- 介面縮放提供 80 / 100 / 125 / 150 / 175 / 200%；空間不足時出現捲軸，不會改動 Windows 全域顯示設定。
- 程式宣告 PerMonitorV2，跟隨 Windows 螢幕 DPI；齒輪面板顯示當前偵測值。介面縮放是額外的閱讀偏好。
- PNG DPI 可選 96 / 144 / 192 / 300，實際改變輸出像素與 DPI metadata；例如 192 DPI 的像素寬度約為 96 DPI 的兩倍。截圖以版面邏輯尺寸輸出，不再重複乘上螢幕 DPI。
- 設定儲存在 %LOCALAPPDATA%/CityLensVer2/display-ver11.json（沿用 ver2 資料目錄）；包含版面、四分頁比例、縮放與 PNG DPI，不含 API 金鑰。「還原版面」重設為上下分割、100%、144 DPI。
- 測試通過：原 24 項資料檢查、左右／圖表優先配置、150% LayoutTransform、96/192/300 DPI 實際 PNG 尺寸與 metadata、設定檔讀寫還原。當前單螢幕偵測為 216 DPI；尚未實際在不同 DPI 的雙螢幕之間拖曳驗證。

![臺灣測站地圖](docs/screenshots-ver11/5.png)
![左右並排版面](docs/screenshots-ver11/6-layout.png)


## 六個單一圖層與空品因素疊圖

到「臺灣資訊地圖」，使用「圖層」選單切換：

| 圖層 | 標記／數值 | 詳細資料 | 分組與時間 |
|---|---|---|---|
| 空氣品質 | PM2.5 μg/m³；濃度分色 | PM2.5、AQI、狀態、發布時間 | 縣市 |
| 天氣預報 | 縣市代表點溫度 °C；溫度分色 | 溫度、濕度、降雨機率、預報描述及有效期間 | 縣市、預報起始時段 |
| 國道車流 | 偵測器車流輛/分；顏色依車道均速 | 道路、方向、里程、VD 編號、車流、速度、狀態及時間 | 國道 |
| 臺南停車場 | 一般小型車剩餘格位；依空位分色 | 名稱、行政區、總格位、剩餘格位、地址、費率、營業時間及更新時間 | 行政區 |
| 風向風速 | 箭頭指向風吹去方向；風速 m/s 分色 | 來向角度、風速、PM2.5、AQI、發布時間 | 縣市 |
| 臺南消防 | 行政區代表點菱形；數字為案件筆數 | 該區案件編號、受理時間、案類、執行狀況 | 行政區、火災／燃燒／冒煙或全部案類 |

點選標記或列表列，右側詳細資料會同步更新；內容較長時可捲動。切換圖層會清除前一圖層搜尋與選取，避免帶入不相干條件。
使用「縮放至篩選結果」檢視一個道路或行政區；停車與消防圖層首次切換會自動聚焦臺南。密集或重疊標記可放大，亦可用列表搜尋／選取。

天氣圖層只顯示選定起始時段；初始選擇尚有效的最早時段。若全部過期，仍可檢視歷史預報，但詳細資料明示已過期。
實際天氣仍需 CWA_API_KEY；本次報告天氣圖層使用明確標示的合成測試，未冒充實際預報。

座標處理：CWA 的 Longitude / Latitude；高速公路靜態 VD 的 PositionLon / PositionLat 依 VDID 對應；臺南 lnglat 實際為緯度、經度，亦容許可明確判定的反序。
無座標、非數字或不在臺灣概覽範圍的點不繪製，但保留在表格並顯示無有效座標，供詳細資料查看與匯出。舊版快取沒有新座標欄位時，請按更新重新取得。

地圖匯出採統一 MapMarker 欄位，含名稱、分組、數值、單位、座標、時間、Details、Source、Mode、Retrieved，以及 DirectionDegrees、Approximate 與 LocationSource。匯出只包含所選列；可混合圖層，每列保留各自來源，JSON 的 Sources 列出所有來源組合。
所有圖層詳細資料均保留取得時間、來源模式與原始資料時間／預報期間。色階為本專題視覺分組，並非官方健康或交通壅塞分級。

新增程式：Services/MapData.cs 將五種來源轉成六類地圖標記；MapDashboard.cs 管理圖層、時間、篩選、詳細資料；TaiwanMap.cs 負責定位、繪製與點選。
驗證：164 項資料／座標／圖層／匯出檢查通過（乾淨 clone 160 項），另完成六圖層 WPF 畫面與詳細資料選取、每圖層匯出、版面及 DPI 冒煙測試。

![國道車流地圖](docs/screenshots-ver11/map-2.png)
![臺南停車場地圖](docs/screenshots-ver11/map-3.png)


## ver11 街道底圖操作與驗證

1. 開啟「臺灣資訊地圖」，切換「臺南停車場」。
2. 用行政區或名稱／地址搜尋停車場，點選地圖標記或列表列。
3. 按「查看所選位置街道」直接定位到 z17，查看周邊道路與街道名稱。
4. 滾輪或 ＋／－ 縮放（z5 至 z19），按住左鍵拖曳；「臺灣全覽」或「縮放至篩選結果」回到較大範圍。
5. 六種圖層均能使用道路底圖、點選詳細資料、篩選與匯出。道路名稱由圖資提供，不是另外生成的標籤。

- 道路底圖需要網路；免地圖 API 金鑰。地圖只顯示場站來源座標，不代表停車場車輛入口，可透過按鈕交由 Google 地圖規劃路線。
- 「道路底圖」取消勾選可使用輪廓模式；部分圖磚失敗會顯示載入狀態，按「重試底圖」可重新嘗試。政府資料與底圖各自更新。
- 使用 Web Mercator（EPSG:3857）統一圖磚與標記定位。六位小數經緯度保留在詳細資料，匯出保留原值。
- 圖資與署名：[© OpenStreetMap contributors](https://www.openstreetmap.org/copyright)；服務政策：[OSM tile usage policy](https://operations.osmfoundation.org/policies/tiles/)。底圖為第三方公共服務，不保證持續可用。
- 只載入目前可見畫面圖磚，220ms 防抖、最多 4 個並行請求；移動／切頁取消舊請求。不預抓、不批次下載、不製作離線地圖包。
- 圖磚存在 `%LOCALAPPDATA%/CityLensVer2/osm-tiles/`，最少快取 7 天，過期採 ETag／Last-Modified 條件請求。斷線可顯示已快取圖磚；過期快取顯示舊快取提示，未快取區域顯示輪廓。
- `Services/WebMercator.cs` 負責座標；`Services/StreetTileCache.cs` 負責 HTTP 與快取；`TaiwanMap.cs` 負責可視範圍、縮放與標記。
- 底圖延續 16 項離線測試，使用模擬 HTTP 回應檢查投影、快取命中、七天期限、304、斷線、錯誤圖片與取消。測試不連線 OSM。
- 實際互動驗證：海安路地下停車場定位 z17，可見海安路、民生路等街道名稱，右側顯示地址、格位及來源時間。街道實際畫面見 [ver6 互動截圖](docs/screenshots-ver6/street-parking.png)；ver11 延續同一底圖功能。
- 自動 WPF 驗證：六圖層、所選資料詳情及匯出、z17 定位與 z5／z19 邊界、DPI／縮放／配置設定。詳見 `docs/screenshots-ver11/verification.txt`。自動截圖不下載道路圖磚，因此其餘地圖圖例為輪廓；不應拿來當道路連線驗證。


## ver11 停車導航與齒輪設定

- 在「臺南停車場」資料表選取一列，按「Google 地圖導航」；或在「臺灣資訊地圖」切換臺南停車圖層，點選標記／列表列，再按詳細資料下方的導航按鈕。
- 導航依目前選取列的經緯度設定目的地；不使用剩餘格位最多的場站或其他列。多選時仍以目前焦點選取列（SelectedItem）為目的地，按鈕提示會顯示名稱。
- 無有效座標或未選取時按鈕停用；切換非停車圖層時隱藏地圖導航按鈕，不會沿用上一次目的地。
- 使用官方 Google Maps URLs、駕車模式，免 Google API 金鑰。點按後才開啟 Windows 預設瀏覽器。程式只傳目的地，不讀取使用者目前定位；起點由 Google 地圖處理，也可自行填入。
- Windows 瀏覽器通常顯示路線預覽；是否提供逐向導航依裝置與 Google 地圖功能而定。停車場資料座標不一定等於出入口，出發前請確認入口與路線。[Google 官方 URL 文件](https://developers.google.com/maps/documentation/urls/get-started)
- 右上角 **⚙** 開啟「設定」後選擇「版面與顯示」，包含上下／左右／圖表優先、80–200% 縮放、96／144／192／300 PNG DPI、當前螢幕 DPI 與還原版面。主頁平時不顯示這些選項。
- 變更立即套用並保存；按「完成」、✕ 或 Esc 關閉。設定面板不跟隨內容縮放，放大內容時仍能調整設定。
- 新增 7 項導航測試，驗證座標順序、URL 編碼、不同小數文化、缺值／非法座標與不帶起點／金鑰。合計本機 164 項、乾淨 clone 160 項。
- WPF 自動測試涵蓋兩個導航入口的啟用／停用、切換圖層清除導航、齒輪面板預設收合／開啟／關閉及原版面 DPI 檢查。測試不會自動啟動瀏覽器。
- ver6 實際互動已確認海安路地下停車場導航按鈕開啟 Microsoft Edge 的 Google 地圖路線頁，也確認齒輪與 Esc 關閉；未進行實際行車導航。

![齒輪設定面板](docs/screenshots-ver11/settings-panel.png)


## ver11 整合設定入口

主畫面僅保留「空品與地區分布」「溫濕度與天氣」「國道車流」「臺南停車場」「臺灣資訊地圖」。原本的「設定與資料來源」主分頁已移除。

點右上角 **⚙**，在設定面板切換：

| 設定分頁 | 內容 |
|---|---|
| 版面與顯示 | 版面配置、介面縮放、PNG DPI、螢幕 DPI、還原版面 |
| API 金鑰 | 環境部／氣象署密碼欄位、記住／儲存／清除、金鑰申請連結、套用並更新 |
| 資料來源 | 四個政府資料集、OpenStreetMap／Natural Earth 來源、資料解讀、離線載入及匯出說明 |

設定面板可捲動，底部直接顯示更新／載入狀態；「完成」、✕ 或 Esc 關閉後回到原本資料頁。關閉、重開或切換設定分頁不會清空本次金鑰。未記住的金鑰只保留在記憶體；記住的金鑰另以 DPAPI 加密檔保存，顯示偏好存於 `display-ver11.json`。

API 分頁停用面板的截圖按鈕，內部輸出函式亦會拒絕產生 API 頁面圖片。這只限制程式自己的 PNG 功能，不會封鎖作業系統截圖。

驗證：主程式建置成功；本次 164 項資料／圖磚／導航／金鑰測試通過。WPF 另驗證五個主分頁、三個設定分頁、API 控制項可見性、金鑰關閉重開保留、金鑰不寫入顯示設定、API 圖片輸出拒絕、資料來源與離線入口，以及原有六圖層、匯出、導航、版面與 DPI 回歸檢查。實際授權 API 連線仍須個人金鑰。

![齒輪資料來源](docs/screenshots-ver11/settings-sources.png)


## ver11 記住與清除 API 金鑰

1. 點 **⚙ → API 金鑰**，輸入環境部及／或氣象署金鑰。
2. 勾選「記住 API 金鑰（此 Windows 帳戶）」，按「儲存金鑰」；按「套用並更新」也會依勾選狀態保存並更新資料。
3. 下次啟動自動讀取已儲存內容並更新資料，不用重新輸入。勾選本身不會立即保存；需按上述其中一個按鈕。
4. 取消勾選會移除已儲存檔，保留目前輸入供本次使用。按「清除已儲存金鑰」會移除儲存檔、清空兩個欄位並取消勾選。
5. 兩欄均空白再儲存也會移除儲存檔；只填其中一欄時，另一欄保持空白。

儲存位置：`%LOCALAPPDATA%/CityLensVer2/api-keys.dpapi`。使用 Windows DPAPI `CurrentUser`，不以明文 JSON 保存，也不將加密檔放入 GitHub／發佈包。寫入先產生加密暫存檔，再替換原檔；無法儲存或清除會明示失敗，不顯示金鑰內容。顯示偏好與政府資料快取仍不含金鑰。

啟動優先順序：有可讀的儲存檔時，使用整份已儲存內容；沒有或無法讀取時才讀取 `MOENV_API_KEY`／`CWA_API_KEY`。清除功能不修改 Windows 環境變數，所以如果你另設環境變數，下次仍可能從環境變數載入。

保護範圍是 Windows 使用者帳戶，不代表同帳戶的其他程式無法讀取，也不應將此檔當成可攜式備份。官方參考：[Microsoft ProtectedData](https://learn.microsoft.com/en-us/dotnet/api/system.security.cryptography.protecteddata)、[DataProtectionScope](https://learn.microsoft.com/en-us/dotnet/api/system.security.cryptography.dataprotectionscope)。API 分頁維持程式內截圖保護。

驗證新增 14 項金鑰保存檢查，使用合成值與獨立暫存目錄，包括另一個程序重新載入、內容替換、空欄位、環境變數優先順序、清除、讀取損壞檔及寫入失敗。合計本機 164 項、乾淨 clone 160 項；測試專案需 Windows 與 .NET 8 Desktop Runtime。WPF 另外確認記住、儲存、自動載入、取消記住及清除按鈕的行為。

`--capture-report` 使用獨立金鑰測試檔，忽略實際儲存金鑰與環境變數，不會覆寫個人金鑰。空品／天氣截圖仍為清楚標示的歷史／合成資料。來源 API 的有效金鑰驗證需自行完成。


## ver11 測試連線

齒輪 → API 金鑰，在各欄位下按「測試連線 · 環境部」或「測試連線 · 氣象署」，各自顯示時間及結果。

- 只有讀到此專題資料集的正確格式才顯示有效；空白欄位不呼叫網路。
- 環境部可能用 HTTP 200 回傳「該 API KEY 不存在或已失效。」，本版已實測並辨識；氣象署無效授權碼實測回傳 HTTP 401。
- 403 提示存取／權限限制；429 提示額度；5xx 提示官方服務異常。網路、逾時、非預期格式顯示「無法判定」，不直接判定金鑰無效。
- 測試不儲存金鑰、不更新主畫面與快取。兩組獨立防止重複請求；修改輸入立即作廢舊結果，舊請求完成也不覆蓋新欄位狀態。
- 不顯示原始回應、帶金鑰的 URL 或例外全文；API 頁仍禁止程式內 PNG 截圖。
- 可選的真實負向測試：`dotnet run --project tests/CityLens.Tests.csproj -- --live-api-smoke`。只送固定無效字串，不讀取使用者金鑰；一般測試不呼叫外部 API。

## ver11 風場與臺南消防

在空品分頁按「風場與消防 · 空品因素」，主畫面仍保留五個資料／地圖分頁。

風場採[環境部 AQI 的 WIND_SPEED / WIND_DIREC](https://data.moenv.gov.tw/dataset/detail/AQX_P_432)，沿用縣市及測站篩選，同站取最新紀錄。只計來源時間 3 小時內且不超前 10 分鐘的測站；過期、未知、缺值不當成零。

| 指標 | 分子 | 分母 |
| --- | --- | --- |
| 偏東北風 | 22.5° ≤ 風向 < 67.5° | 有風向且風速 > 0 的有效站 |
| 偏西南風 | 202.5° ≤ 風向 < 247.5° | 有風向且風速 > 0 的有效站 |
| 弱風 | 風速 < 2 m/s（專題門檻） | 有效風速站，含零風速 |

**百分比是測站占比，非空污成因貢獻率。** 分子 ÷ 分母 × 100%；無分母顯示無可用資料。弱風與風向組別可重疊，不應加總。測站風向不等同判定東北季風／西南氣流，本版提供觀察與科普說明，不診斷當次天氣系統或污染因果。依環境部說明，季風影響會因迎／背風、降雨與污染傳輸而不同：[東北季風](https://airtw.moenv.gov.tw/cht/Encyclopedia/pedia02/pedia2_1.aspx)、[西南季風](https://airtw.moenv.gov.tw/cht/Encyclopedia/pedia02/pedia2_4.aspx)。

消防即時讀取[臺南消防局公開列表](https://119dts.tncfd.gov.tw/DTS/caselist/html)，為四類政府開放資料 API 以外的額外官方網頁來源。預設篩選火災／燃燒／冒煙案類，也可查看全部案類；只保存受理時間、案件編號、行政區、案類及執行狀況，不保存門牌或派遣分隊。Ctrl / Shift 複選後按「匯出選取案件」保存 JSON / CSV。

受理時間不是資料更新時間；已返隊或舊案件不能解讀為仍在燃燒。公開頁不是完整歷史統計，無案件不代表無火災；僅以行政區代表點彙整於地圖，未將事件精確定位或與測站做因果配對。消防取用時間獨立顯示，頁面格式變更／斷線時保留舊列表並明示更新失敗。消防不寫入自動磁碟快取。

[EMIC 開放資料](https://data.gov.tw/dataset/12851)僅提供應變中心開設期間的部分案件，因此本版未用它冒充日常消防出勤。

![消防與風場觀察](docs/screenshots-ver11/air-context.png)

![合成風場比例驗證，非實際觀測](docs/screenshots-ver11/air-context-synthetic.png)

新增原始碼：`Services/ApiConnectionTester.cs`（連線與安全錯誤分類）、`Services/AirContext.cs`（風場統計及消防 HTML 解析）、`ContextDashboard.cs`（面板與選取匯出）、`tests/Ver9Tests.cs`（36 項新檢查，其中 1 項為可選本機消防回應）。
WPF 額外驗證記錄：`docs/screenshots-ver11/ver11-verification.txt`。消防取得與風場合成測試都由真實 WPF 控制項輸出圖片，非手繪介面。


## ver11 風場與消防地圖

在「臺灣資訊地圖」選擇「風向風速」或「臺南消防」。兩者皆支援地圖點選、列表選取、地區／關鍵字篩選、選取匯出與 PNG 截圖。

### 風向風速

- 使用環境部空品測站座標與風場欄位；同測站取最新一筆，詳情保留發布時間與過期提示。
- 來源風向是**風吹來的方向**，箭頭表示**風吹去的方向**：北風（0°／360°）箭頭朝南，東北風（45°）朝西南。[氣象署風向說明](https://edu.cwa.gov.tw/PopularScience/wt/wt_7.html)
- 色彩依風速 `<2`、`2–<5`、`≥5 m/s` 分組，屬專題視覺分組，非風力警報級別。靜風或缺少方向／風速時只畫圓點，未知值不當成零。
- 右側可查看風速、方位／角度、PM2.5、AQI、來源與時間。歷史快照的風場會標明偏舊；最新觀測需要環境部個人金鑰。

### 臺南消防

- 依行政區彙整符合篩選的案件；一個菱形代表一區，數字是案件筆數，點選顯示該區每筆案件的編號、受理時間、案類與執行狀況。
- 預設只看火災／燃燒／冒煙，可取消以查看全部案類。消防地圖與空品因素面板的篩選各自獨立。
- **菱形是行政區代表點，非事故現場。** 由[國土測繪中心官方區界](https://data.gov.tw/dataset/7441) `TOWN_MOI_1140318` 以 `representative_point()` 產生，37 點均檢查在所屬區界內。它也不是區公所、消防分隊或幾何中心。
- 「查看所選位置街道」在消防圖層停用，也不提供消防導航；仍可手動縮放底圖。未知行政區保留列表與匯出，沒有虛構定位。
- 匯出選取的行政區列會包含該區符合篩選的全部案件詳情，以及 `Approximate=true`、`LocationSource`。若要逐案選取，請使用空品因素面板的消防列表匯出。
- 來源查無案件或讀取失敗不代表沒有火災；已返隊及舊案件不等於正在燃燒，圖上筆數不代表災情等級或污染成因占比。

![風向風速地圖：歷史快照，非即時](docs/screenshots-ver11/map-4.png)

![臺南消防：行政區代表點，非現場](docs/screenshots-ver11/map-5.png)

新增 29 項測試涵蓋箭頭方位、0／360°、靜風與缺值、站點去重、37 區座標、消防分組與篩選、未知行政區、匯出定位標示；WPF 另驗證地圖實際命中測試、詳情連動及控制項切換。記錄見 `docs/screenshots-ver11/ver10-map-verification.txt`。自動截圖仍停用道路下載，底圖為輪廓模式。

新增檔案：`Services/ContextMapData.cs`、`Services/WindDisplay.cs`、`Services/DistrictLocations.cs`、`MapVerification.cs`、`tests/Ver10Tests.cs`、`Assets/tainan-district-points.json`。座標來源與重建方式詳見 `Assets/README.md`；Python 地理工具僅用於座標重建，執行 WPF 不需安裝。


## ver11 空品因素疊圖

進入「臺灣資訊地圖」預設使用「空品因素疊圖」，可獨立勾選 **空氣品質、風向風速、臺南消防**。原本六個單一圖層仍在檢視選單中。

- 三層任意組合都能顯示；全關閉時清空標記、列表、詳情與可點選區域，提示尚未勾選。
- 地區下拉選單在疊圖模式按縣市篩選，例如「臺南市」會同時顯示該市測站及各區消防；搜尋套用於已勾選資料。消防案類勾選只影響消防層。
- 空品用圓點、風場用箭頭、消防用菱形。每層有獨立單位與圖例；列表增加「圖層」欄，詳情開頭也標明圖層。
- 同一測站的風標記往畫面右上微移 18 個 WPF 單位，細線連回來源座標，避免遮住空品圓點；這只是視覺偏移，匯出座標保持不變。靜風／缺風向仍以圓點表示，依連線及圖層欄辨識。
- 點選不同符號或列表列查看各自詳情；重疊標記可連點輪替。取消勾選所選圖層時清除舊詳情。開關圖層不改變縮放與中心位置，包括先前選取已在畫面外的情況。
- 切到單一圖層再回疊圖保留本次勾選；重新啟動恢復三層勾選，不另寫入偏好檔。
- 空品／風場與消防分別顯示來源取得時間及失敗狀態，不將不同時間資料視為同步觀測；接近的標記或風向相似不等於因果證據。
- 消防仍為行政區代表點，非事故現場；選取消防時不能跳轉現場街道或導航。

### 混合圖層存檔

在列表用 Ctrl / Shift 選取不同圖層，再按匯出。JSON 的 `Sources` 包含各圖層、來源、模式及時間組合，`Rows` 每列也完整保留 `LayerName`、`Source`、`Mode`、`Retrieved`、`Published`、`DirectionDegrees`、`Approximate` 與 `LocationSource`。CSV 保留同樣的逐列資訊，欄名不重複。

![三層同時顯示，空品與風場為歷史快照](docs/screenshots-ver11/map-overlay.png)

![點選風場查看圖層與資料時間](docs/screenshots-ver11/overlay-detail-Wind.png)

新增 24 項檢查，涵蓋 8 種勾選組合、縣市篩選、相同測站的不同圖層身分、視覺偏移、混合來源時間及 CSV / JSON 匯出。本機總計 164 項，乾淨 clone 為 160 項（不含 4 項本機來源回應檢查）。
WPF 實際點選、全關閉、選取清除、視角保留與模式切換記錄見 `docs/screenshots-ver11/ver11-overlay-verification.txt`。

新增：`Services/MapComparison.cs`、`OverlayVerification.cs`、`tests/Ver11Tests.cs`。地圖 CSV / JSON 存檔集中在 `ExportService.WriteMap`；四類資料分頁與消防逐案匯出沿用原格式。
