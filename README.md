# CityLens 城市觀測站 — ver3

新增臺灣互動地圖、可拖曳分割版面與 DPI / 縮放設定。由 ver2 延伸；ver1、ver2 分支保留。

以 [ver1 AQI 範例](https://github.com/Tylerli543/2026_WpfApp6/tree/ver1) 為基礎的 WPF 期末專題。
整合 **全臺 PM2.5 / AQI、縣市溫濕度預報、國道車流與臺南市停車資訊**。

![臺南停車場畫面](docs/screenshots-ver3/4.png)

## 快速開始

需要 Windows 10/11、.NET 8 SDK（或支援 .NET 8 WPF 的 Visual Studio）。

```powershell
git clone --branch ver3 https://github.com/Tylerli543/2026_WpfApp6.git
cd 2026_WpfApp6
dotnet restore 2026_WpfApp6.csproj
dotnet run --project 2026_WpfApp6.csproj
```

Visual Studio 可直接開啟 `2026_WpfApp6.csproj`；舊版 Visual Studio 若不支援 .slnx，仍可開啟 csproj。

1. 程式啟動會讀取國道與臺南停車資料。
2. 到「設定與資料來源」填入環境部及氣象署個人金鑰，按「套用並更新」。
3. 金鑰只保留本次執行，不寫入檔案。也支援自行設定 `MOENV_API_KEY`、`CWA_API_KEY` 環境變數；不要把金鑰提交至 GitHub。
4. 空品沒有金鑰時，可按「載入上次快取／ver1 空品快照」觀看原專案離線資料，畫面會清楚標示非即時。
5. 天氣沒有授權碼時正常程式不載入假資料；報告中的天氣畫面是明確標示的合成測試。

## 功能與作業要求

| 作業要求 | ver3 實作 |
|---|---|
| 政府開放資料即時讀取 | 四個來源獨立非同步連線；手動更新、選用每 5 分鐘自動更新 |
| 第三方元件 | OxyPlot.Wpf 2.2.0（MIT）橫條圖與雙軸折線圖 |
| 選取部分資料存檔 | Ctrl/Shift 多列選取，匯出 UTF-8 BOM CSV 或含來源資訊的 JSON |
| 自行擴增 | 縣市、行政區、道路篩選與搜尋；空品地區排行；溫濕度預報；車流與停車排行 |
| 完整程式碼 | MainWindow、Models、Services、tests 與建置專案 |
| PDF 與畫面截圖 | [專題報告](docs/CityLens-ver3-report.pdf)、[程式碼附錄](docs/CityLens-ver3-source.pdf)、[原始截圖](docs/screenshots-ver3/) |

資料表保留全部篩選結果；排行圖顯示最高 12 筆，圖表可縮放。縣市圖使用目前篩選資料的測站算術平均，
另提供 Natural Earth 海岸輪廓測站地圖（非行政區邊界），也不將站點平均視為人口加權暴露量。AQI 與 PM2.5 保持分開單位。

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
- 快取位於 `%LOCALAPPDATA%/CityLensVer2/`，不含金鑰。需手動點擊載入。
- CSV 每個欄位加引號並跳脫引號／換行，公式樣式外部文字加前置單引號。

## 匯出與截圖

在任一資料分頁選取資料列（Ctrl / Shift），按「匯出選取列 CSV / JSON」。
「全選篩選結果」只選取目前可見的篩選資料。
未選取任何列會提示，不會默認匯出全量資料。

匯出包含 Source、Mode、RetrievedAt；JSON 另有 ExportedAt、Count。
[兩筆臺南停車 CSV 範例](docs/export-examples/selected-parking.csv) 與
[JSON 範例](docs/export-examples/selected-parking.json) 為實際 API 回應快照。

「儲存畫面 PNG」保存當前資料分頁；設定頁禁止截圖，避免帶出金鑰欄位。

## 驗證

```powershell
dotnet build 2026_WpfApp6.csproj
dotnet run --project tests/CityLens.Tests.csproj
dotnet publish 2026_WpfApp6.csproj -c Release -o artifacts/app
```

本次主程式編譯 0 警告、0 錯誤。測試工具完成 24 項檢查（含本機 tmp 的實際來源回應）；
乾淨 clone 沒有 tmp 時執行 22 項離線檢查。測試還原曾出現 NU1900（NuGet 弱點清單連線失敗），不影響測試結果，亦不代表完成套件弱點稽核。

**實際連線狀態：** 國道與臺南停車已成功。環境部 ver1 既有與政府共用金鑰均回傳每日額度限制，因此改為個人金鑰。
天氣無個人授權碼，僅完成官方欄位格式的合成資料解析與畫面測試，尚未完成實際授權連線驗證。
報告截圖中的空品為 ver1 快照、天氣為合成測試，國道與停車為此次線上回應；每張圖均有標示。

## 專案結構

- `MainWindow.xaml / .cs`：WPF 介面、篩選、圖表、選取匯出、更新排程。
- `Models/DashboardModels.cs`：四種資料列、快照與臺灣時間處理。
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
此模式會在必要時載入標示為離線／合成的測試資料，保存截圖後結束；一般啟動不會自動載入合成天氣。

## 版本差異

ver3 保留原專案的 WPF、.NET 8 與 AQI JSON 工作流程，將單一空品視窗擴充為四主題。
舊 LiveCharts 0.9.7 改為 OxyPlot 2.2.0；舊 AQIdata 類別改為可空數值的 AirRow。
移除原程式內嵌金鑰，並以明確的離線模式取代無聲降級。

## ver3 地圖、版面與 DPI 操作

- 「臺灣空品地圖」依真實測站經緯度呈現；點選圓點可選取右側資料列，表格選取也會標示地圖測站。右表可 Ctrl/Shift 複選並匯出。
- 滾輪縮放、按住左鍵拖曳平移，「地圖全覽」恢復初始視角；縣市選單與空品分頁連動。資料來源模式／時間保留顯示，離線資料不標成即時。
- PM2.5 色階為專題視覺分組（<10、10–<25、25–<50、≥50 μg/m³），不是官方 AQI 健康分級；未知值為灰色。
- 海岸輪廓：Natural Earth 1:10m admin_0_countries 的 TWN feature，公有領域；不是行政區界線或導航圖。來源及授權見 Assets/README.md。
- 工具列選擇上下分割、左右並排、圖表優先；前四頁圖表／表格之間的藍灰色分隔線可拖曳，比例會保存。地圖頁也可拖曳左右分隔線（本版地圖比例不保存）。
- 介面縮放提供 80 / 100 / 125 / 150 / 175 / 200%；空間不足時出現捲軸，不會改動 Windows 全域顯示設定。
- 程式宣告 PerMonitorV2，跟隨 Windows 螢幕 DPI；工具列顯示當前偵測值。介面縮放是額外的閱讀偏好。
- PNG DPI 可選 96 / 144 / 192 / 300，實際改變輸出像素與 DPI metadata；例如 192 DPI 的像素寬度約為 96 DPI 的兩倍。截圖以版面邏輯尺寸輸出，不再重複乘上螢幕 DPI。
- 設定儲存在 %LOCALAPPDATA%/CityLensVer2/display-ver3.json（沿用 ver2 資料目錄）；包含版面、四分頁比例、縮放與 PNG DPI，不含 API 金鑰。「還原版面」重設為上下分割、100%、144 DPI。
- 測試通過：原 24 項資料檢查、左右／圖表優先配置、150% LayoutTransform、96/192/300 DPI 實際 PNG 尺寸與 metadata、設定檔讀寫還原。當前單螢幕偵測為 216 DPI；尚未實際在不同 DPI 的雙螢幕之間拖曳驗證。

![臺灣測站地圖](docs/screenshots-ver3/5.png)
![左右並排版面](docs/screenshots-ver3/6-layout.png)
