# CityLens 城市觀測站 · ver15

一個 Windows 桌面程式，把出門前會查的空品、天氣、道路車流、停車與道路施工放在同一張臺灣地圖上。可以從測站異常值往下查看當地風場與官方公開消防事件，或從施工通報找到附近停車場，開啟 Google 地圖導航。

![工區周邊距離與停車場導航](docs/screenshots-ver15/nearby-parking.png)

[期末專題報告 PDF](docs/CityLens-ver15-report.pdf) · [完整程式碼附錄 PDF](docs/CityLens-ver15-source.pdf) · [實際操作截圖](docs/screenshots-ver15) · [此次各地來源狀態](docs/screenshots-ver15/national-coverage.json)

## 開始使用

Windows 10 或 11、.NET 8 SDK，或使用 Visual Studio 開啟專案檔。執行已發佈的程式只需要 .NET 8 Desktop Runtime。

```powershell
git clone --branch ver15 https://github.com/Tylerli543/2026_WpfApp6.git
cd 2026_WpfApp6
dotnet run --project 2026_WpfApp6.csproj
```

1. 啟動後自動讀取官方資料。可按「更新全部資料」，或開啟每 5 分鐘更新。
2. 右上齒輪的「API 金鑰」可輸入環境部金鑰、氣象署授權碼與 TDX Client ID／Secret，分別測試後按「套用並更新」。勾選記住即可在目前 Windows 帳戶用 DPAPI 儲存，也可個別清除 TDX 或清除空品、天氣金鑰。
3. 「資料來源」列出停車與消防各 22 個縣市的取得狀態、筆數、時間及來源。遇到缺少授權、來源格式變更或連線中斷，可在此確認實際涵蓋。
4. 在「版面與顯示」選擇跟隨 Windows、淺色或深色，調整圖表與表格的配置、介面縮放及輸出 DPI。一般設定、地圖視角與金鑰分開保存。

## 查看施工附近的車流與停車場

1. 開啟「臺灣資訊地圖」，選「道路施工」或在「多圖層對照」勾選施工圖標。點選有座標的施工三角形或施工列表列，按「查看施工周邊」。
2. 工區半徑可點選 **1、3 或 5 公里**，首次使用預設 3 公里。地圖虛線圈以施工通報座標為圓心。圈內可分別開關道路車流、停車場，查詢涵蓋縣市交界兩側。滾輪只改變視角，距離篩選由半徑選項控制。
3. 右表第一列是工區，接著是由近至遠的停車場，再列出車流偵測器。距離是兩點間的直線公里數。點選 P 圖標或停車列，可查空位、地址與來源，再按「Google 地圖導航」規劃實際開車路線。縮小半徑會清除已超出範圍的導航選取。
4. 按「結束周邊查詢」回到多圖層對照。下次啟動會記住最近半徑、地區、一般圖層勾選、地圖中心與縮放；再次選取施工通報即可使用上次半徑。

復古未來風格使用暖象牙色／炭紫色底、青綠儀表與地平線圖案。分頁、地圖圖層、設定、匯出與導航選項均保留文字，搭配向量圖標辨識。齒輪可切換淺色、深色或跟隨 Windows。

## 查詢與資料範圍

| 主題 | 操作與資料範圍 |
| --- | --- |
| 空品與風場 | 全臺測站 PM2.5、AQI、縣市測站平均與風向風速。空品因素面板依有效測站計算偏東北風、偏西南風與弱風比例。占比用來描述測站條件，無法量化污染成因。 |
| 天氣 | 各縣市預報時段、平均溫度、相對濕度與降雨機率。從地圖切換時段後點選預報點。 |
| 車流 | 高速公路局國道及部分交流道／快速公路，另串接桃園市區 VD 的位置與即時車流。可按道路查流量與均速，各站保留資料時間與來源；未設偵測器的路段無流量讀數。 |
| 路外停車 | 涵蓋 22 縣市的來源設定。臺北、新北、桃園、臺中、臺南與新竹市有免 TDX 金鑰的地方來源，其餘 16 個縣市需 TDX 授權。基本資料、剩餘位與費率依各地發布情況顯示。選縣市／行政區或輸入地址，選列後可開啟 Google 地圖導航。缺值顯示未知，0 格表示來源回報已滿。 |
| 道路施工 | 全臺警廣即時路況中分類為「道路施工」的通報，可依縣市與文字篩選、檢視縣市筆數及點選地圖詳情。優先採來源地區，缺縣市時以通報座標與簡化縣市界推估。跨界路段歸到通報點，無法定位的資料保留於列表。涵蓋範圍為道路施工通報。 |
| 消防 | 接入 15 個縣市消防機關公開來源。可切換煙火相關／全部案類，只保留行政區與執行狀況等欄位，地圖以區內代表點彙整。同名行政區依縣市區分。每次更新會列出取得成功、未介接、失敗或沿用快取的狀態。 |

**地圖與存檔**　地圖有七種單一圖層，以及可以獨立勾選六種資料的多圖層對照模式。點標記或列表看詳情，放大可載入 OpenStreetMap 道路名稱。下次啟動還原地區、圖層、中心與縮放。按 Ctrl 或 Shift 選取資料列即可另存 UTF-8 CSV 或 JSON。混合地圖匯出保留各列來源與時間。一般畫面可輸出 PNG。

## 欄位缺漏時，程式會查哪些資料

| 情況 | ver15 的處理 |
| --- | --- |
| 臺北停車基本檔沒有空位 | 使用場站 ID 對應獨立的剩餘車位 XML；基本檔使用 TWD97 座標，程式轉為地圖座標。來源的負值或缺少配對顯示未知。 |
| 桃園、臺中、新竹市的地方資料 | 桃園採汽車剩餘格數，新竹市分開汽機車欄位。臺中該來源僅發布汽車滿車率燈號，程式保留原燈號，精確格數顯示未知。 |
| TDX 場站只有部分欄位 | 有授權時依縣市及缺欄位查詢車位配置、營業時間、費率與出入口 API，按縣市及場站 ID 配對。找不到座標的場站仍可在資料分頁查閱。 |
| 不同地區更新進度不同 | 齒輪「資料來源」可查看逐縣市狀態與取得時間；保留的舊資料有標示。消防僅展示可介接官方來源，其他縣市列出未介接狀態。新北另提供官方民眾查詢入口。 |

## 資料與第三方元件

- [環境部空氣品質指標](https://data.gov.tw/dataset/40448)、[氣象署縣市預報](https://opendata.cwa.gov.tw/dataset/forecast/F-D0047-091)、[高速公路局交通偵測器](https://data.gov.tw/dataset/37662)
- [交通部 TDX 路外停車](https://data.gov.tw/dataset/161174)、[新北停車場](https://data.gov.tw/dataset/122955)、[臺南停車場](https://data.gov.tw/dataset/102772)
- [臺北停車](https://data.gov.tw/dataset/128435)、[桃園停車](https://data.gov.tw/dataset/25940)、[臺中滿車率燈號](https://data.gov.tw/dataset/83931)、[新竹市停車](https://data.gov.tw/dataset/129136)
- [桃園市區 VD 車流](https://data.gov.tw/dataset/139406)、[偵測器位置](https://data.gov.tw/dataset/139410)、[TDX 路外停車 API 規格](https://tdx.transportdata.tw/webapi/File/Swagger/basic/945f57da-f29d-4dfd-94ec-c35d9f62be7d)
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

前一版的操作紀錄可在 [ver14 分支](https://github.com/Tylerli543/2026_WpfApp6/tree/ver14) 查閱。
