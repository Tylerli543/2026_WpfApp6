using System;
using System.IO;
using System.Security.Cryptography;
using System.Windows;
using System.Threading.Tasks;
using System.Windows.Controls;
using _2026_WpfApp6.Services;

namespace _2026_WpfApp6;
public partial class MainWindow
{
    ApiKeyStore keyStore=new();
    bool keySettingsReady;
    bool testingAir,testingWeather;
    int airRevision,weatherRevision;
    void ApiKey_Changed(object sender,RoutedEventArgs e)
    {
        if(ReferenceEquals(sender,AirKey)){airRevision++;if(AirTestStatus!=null)AirTestStatus.Text="環境部：尚未測試目前輸入。";}
        else {weatherRevision++;if(WeatherTestStatus!=null)WeatherTestStatus.Text="氣象署：尚未測試目前輸入。";}
    }
    async void TestAirKey_Click(object sender,RoutedEventArgs e)=>await TestApiKey(ApiProvider.Air);
    async void TestWeatherKey_Click(object sender,RoutedEventArgs e)=>await TestApiKey(ApiProvider.Weather);
    async Task TestApiKey(ApiProvider provider)
    {
        bool isAir=provider==ApiProvider.Air;
        if(isAir?testingAir:testingWeather)return;
        if(isAir)testingAir=true;else testingWeather=true;
        var label=isAir?AirTestStatus:WeatherTestStatus;
        var button=isAir?TestAirButton:TestWeatherButton;
        var revision=isAir?airRevision:weatherRevision;
        var key=isAir?AirKey.Password:WeatherKey.Password;
        button.IsEnabled=false;label.Text="測試中…";
        try {
            var result=await service.TestKey(provider,key,lifetime.Token);
            ShowKeyTestResult(provider,revision,result);
        } finally {if(isAir)testingAir=false;else testingWeather=false;button.IsEnabled=true;}
    }
    void ShowKeyTestResult(ApiProvider provider,int revision,ConnectionResult result)
    {
        bool isAir=provider==ApiProvider.Air;
        if(revision!=(isAir?airRevision:weatherRevision))return;
        (isAir?AirTestStatus:WeatherTestStatus).Text=$"{(isAir?"環境部":"氣象署")} · {DateTime.Now:HH:mm:ss}\n{result.Message}";
    }
    void InitializeApiKeys()
    {
        bool capture=Array.Exists(Environment.GetCommandLineArgs(),a=>a=="--capture-report");
        if(capture) keyStore=new(Path.Combine(Directory.GetCurrentDirectory(),"tmp","key-smoke",Guid.NewGuid().ToString("N"),"api-keys.dpapi"));
        LoadApiKeys(!capture);
    }
    void LoadApiKeys(bool useEnvironment)
    {
        keySettingsReady=false;
        var saved=keyStore.Load();
        var keys=ApiKeyStore.StartupKeys(saved,useEnvironment?Environment.GetEnvironmentVariable("MOENV_API_KEY"):null,useEnvironment?Environment.GetEnvironmentVariable("CWA_API_KEY"):null);
        AirKey.Password=keys.Air;WeatherKey.Password=keys.Weather;
        RememberApiKeys.IsChecked=saved.Keys!=null;
        SaveApiKeysButton.IsEnabled=RememberApiKeys.IsChecked==true;
        KeyStorageStatus.Text=saved.Error??(saved.Keys!=null?"已載入這個 Windows 帳戶儲存的金鑰。":"尚未儲存金鑰；勾選記住後按儲存，或套用並更新。");
        keySettingsReady=true;
    }
    bool PersistApiKeyChoice()
    {
        try {
            if(RememberApiKeys.IsChecked==true) {
                var keys=new ApiKeys(AirKey.Password,WeatherKey.Password);
                keyStore.Save(keys);
                bool empty=string.IsNullOrWhiteSpace(keys.Air)&&string.IsNullOrWhiteSpace(keys.Weather);
                if(empty){keySettingsReady=false;RememberApiKeys.IsChecked=false;SaveApiKeysButton.IsEnabled=false;keySettingsReady=true;}
                KeyStorageStatus.Text=empty?"欄位皆空白，已清除儲存的金鑰。":"已加密儲存；下次開啟會自動載入。";
            } else {
                keyStore.Clear();KeyStorageStatus.Text="未記住金鑰；目前輸入僅供本次執行使用。";
            }
            return true;
        } catch(Exception ex) when(ex is IOException or UnauthorizedAccessException or CryptographicException) {
            KeyStorageStatus.Text="無法儲存或清除金鑰，請確認資料夾存取權後重試；本次輸入仍保留。";return false;
        }
    }
    void SaveApiKeys_Click(object sender,RoutedEventArgs e) => PersistApiKeyChoice();
    async void ApplyApiKeys_Click(object sender,RoutedEventArgs e) {if(PersistApiKeyChoice()){SaveTdx_Click(sender,e);await RefreshAll();}}
    void RememberApiKeys_Changed(object sender,RoutedEventArgs e)
    {
        if(!keySettingsReady)return;
        SaveApiKeysButton.IsEnabled=RememberApiKeys.IsChecked==true;
        if(RememberApiKeys.IsChecked==true){KeyStorageStatus.Text="按「儲存金鑰」或「套用並更新」保存目前輸入。";return;}
        if(!PersistApiKeyChoice()) {
            keySettingsReady=false;RememberApiKeys.IsChecked=true;SaveApiKeysButton.IsEnabled=true;keySettingsReady=true;
        }
    }
    void ClearApiKeys_Click(object sender,RoutedEventArgs e)
    {
        try {
            keyStore.Clear();
            keySettingsReady=false;RememberApiKeys.IsChecked=false;SaveApiKeysButton.IsEnabled=false;keySettingsReady=true;
            AirKey.Clear();WeatherKey.Clear();
            KeyStorageStatus.Text="已清除本機儲存及目前欄位；若另設環境變數，下次仍會從環境變數載入。";
        } catch(Exception ex) when(ex is IOException or UnauthorizedAccessException) {
            KeyStorageStatus.Text="無法清除儲存的金鑰，請確認資料夾存取權後重試。";
        }
    }
}
