# CityLens 城市觀測站 · ver14

一個 Windows 桌面程式，把出門前會查的空品、天氣、國道、停車與道路施工放在同一張臺灣地圖上。可以從測站異常值往下查看當地風場與官方公開消防事件，或從施工通報找到附近停車場，開啟 Google 地圖導航。

![施工周邊的國道車流與停車場導航](docs/screenshots-ver14/nearby-parking.png)

[期末專題報告 PDF](docs/CityLens-ver14-report.pdf) · [完整程式碼附錄 PDF](docs/CityLens-ver14-source.pdf) · [實際操作截圖](docs/screenshots-ver14) · [此次各地來源狀態](docs/screenshots-ver14/national-coverage.json)

## 開始使用

Windows 10 或 11、.NET 8 SDK，或使用 Visual Studio 開啟專案檔。執行已發佈的程式只需要 .NET 8 Desktop Runtime。

```powershell
git clone --branch ver14 https://github.com/Tylerli543/2026_WpfApp6.git
cd 2026_WpfApp6
dotnet run --project 2026_WpfApp6.csproj
```

1. 啟動後自動讀取官方資料。可按「更新全部資料」，或開啟每 5 分鐘更新。
2. 右上齒輪的「API 金鑰」可輸入環境部金鑰、氣象署授權碼與 TDX Client ID／Secret，分別測試後按「套用並更新」。勾選記住即可在目前 Windows 帳戶用 DPAPI 儲存，也可個別清除 TDX 或清除空品、天氣金鑰。
3. 「資料來源」列出停車與消防各 22 個縣市的取得狀態、筆數、時間及來源。遇到缺少授權、來源格式變更或連線中斷，可在此確認實際涵蓋。
4. 在「版面與顯示」選擇跟隨 Windows、淺色或深色，調整圖表與表格的配置、介面縮放及輸出 DPI。一般設定、地圖視角與金鑰分開保存。

## 查看施工附近的車流與停車場

1. 在「臺灣資訊地圖」的「檢視」選「多圖層對照」，勾選「道路施工」、「國道車流」及「全臺停車場」。三者也可和空氣品質、風向風速、消防同時顯示。
2. 點施工三角形，或選擇施工列表列，再按「查看施工周邊」。地圖將以通報座標為中心放大，自動開啟這三層並清除搜尋與地區篩選，方便查看縣市交界兩側。可再以滾輪調整範圍。
3. 點國道車流短條可查車流量、均速、方向、里程與資料時間。點帶 P 的停車場方塊可查空位與地址，再按「Google 地圖導航」。按鈕使用所選停車場的座標。
4. 離開前的六個勾選、地區、地圖中心與縮放會保留。從 ver13 升級會還原原有三層勾選，新增三層預設關閉。

## 查詢與資料範圍

| 主題 | 操作與資料範圍 |
| --- | --- |
| 空品與風場 | 全臺測站 PM2.5、AQI、縣市測站平均與風向風速。空品因素面板依有效測站計算偏東北風、偏西南風與弱風比例。占比用來描述測站條件，無法量化污染成因。 |
| 天氣 | 各縣市預報時段、平均溫度、相對濕度與降雨機率。從地圖切換時段後點選預報點。 |
| 車流 | 高速公路局國道 VD 偵測器，按路線或里程查流量與速度。涵蓋國道及來源收錄的部分快速公路路段。個別路段以偵測器標示的道路名稱為準。 |
| 路外停車 | 涵蓋 22 縣市的來源設定。新北與臺南可直接取得，另 20 縣市使用 TDX。各地提供的基本資料、動態剩餘位有別。選縣市／行政區或輸入地址，選列後可開啟 Google 地圖導航。缺值顯示未知，0 格表示來源回報已滿。 |
| 道路施工 | 全臺警廣即時路況中分類為「道路施工」的通報，可依縣市與文字篩選、檢視縣市筆數及點選地圖詳情。優先採來源地區，缺縣市時以通報座標與簡化縣市界推估。跨界路段歸到通報點，無法定位的資料保留於列表。涵蓋範圍為道路施工通報。 |
| 消防 | 接入 15 個縣市消防機關公開來源。可切換煙火相關／全部案類，只保留行政區與執行狀況等欄位，地圖以區內代表點彙整。同名行政區依縣市區分。每次更新會列出取得成功、未介接、失敗或沿用快取的狀態。 |

**地圖與存檔**　地圖有七種單一圖層，以及可以獨立勾選六種資料的多圖層對照模式。點標記或列表看詳情，放大可載入 OpenStreetMap 道路名稱。下次啟動還原地區、圖層、中心與縮放。按 Ctrl 或 Shift 選取資料列即可另存 UTF-8 CSV 或 JSON。混合地圖匯出保留各列來源與時間。一般畫面可輸出 PNG。

## 資料與第三方元件

- [環境部空氣品質指標](https://data.gov.tw/dataset/40448)、[氣象署縣市預報](https://opendata.cwa.gov.tw/dataset/forecast/F-D0047-091)、[高速公路局交通偵測器](https://data.gov.tw/dataset/37662)
- [交通部 TDX 路外停車](https://data.gov.tw/dataset/161174)、[新北停車場](https://data.gov.tw/dataset/122955)、[臺南停車場](https://data.gov.tw/dataset/102772)
- [警廣即時路況](https://data.gov.tw/dataset/15221)、[內政部鄉鎮市區界線](https://data.gov.tw/dataset/7441)、[消防來源清單](Services/NationalFireService.cs)
- OxyPlot.Wpf 繪圖、Html Agility Pack 解析消防公開頁、ProjNET 轉換新北停車座標。[授權與署名](docs/THIRD_PARTY_NOTICES.md)

## 重現驗證

```powershell
dotnet build 2026_WpfApp6.csproj -c Release
dotnet run --project tests/CityLens.Tests.csproj -c Release
dotnet run --project 2026_WpfApp6.csproj -- --capture-report
python tools/build_report.py
```

最後兩步在 Windows 專案目錄執行。截圖驗證需要網路與可顯示 WPF 的桌面。報告產生器需要 Python、ReportLab 與微軟正黑體。截圖使用隔離金鑰與地圖設定，空品採有標示的 ver1 歷史快照，天氣使用合成測試資料。TDX 授權與分頁以模擬回應驗證，使用者可在齒輪測試自己的授權。重新截圖時資料筆數會隨官方來源改變。

前一版的操作紀錄可在 [ver13 分支](https://github.com/Tylerli543/2026_WpfApp6/tree/ver13) 查閱。
