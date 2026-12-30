using System;
using System.IO;
using System.Threading.Tasks;
using System.Windows;
using _2026_WpfApp6.Services;
namespace _2026_WpfApp6;
public partial class MainWindow
{
    ApiKeyStore tdxKeyStore=null!;
    bool tdxTesting,tdxSettingsReady;
    int tdxRevision;
    void InitializeTdxKeys()
    {
        tdxKeyStore=new(Path.Combine(CaptureMode?Path.Combine(Directory.GetCurrentDirectory(),"tmp","tdx-test",Guid.NewGuid().ToString("N")):OpenDataService.LocalFolder,"tdx-keys.dpapi"));
        var saved=tdxKeyStore.Load();TdxId.Password=saved.Keys?.Air??"";TdxSecret.Password=saved.Keys?.Weather??"";
        RememberTdx.IsChecked=saved.Keys!=null;TdxStorageStatus.Text=saved.Error??(saved.Keys==null?"未儲存 TDX 金鑰。":"已載入 TDX 金鑰。");tdxSettingsReady=true;
    }
    void TdxChanged(object sender,RoutedEventArgs e){tdxRevision++;if(TdxTestStatus!=null)TdxTestStatus.Text="TDX：尚未測試目前輸入。";}
    async void TestTdx_Click(object sender,RoutedEventArgs e)
    {
        if(tdxTesting)return;tdxTesting=true;TestTdxButton.IsEnabled=false;int revision=tdxRevision;TdxTestStatus.Text="TDX 授權測試中…";
        try{var result=await nationalParking.Test(TdxId.Password,TdxSecret.Password,lifetime.Token);if(revision==tdxRevision)TdxTestStatus.Text=result.Message;}
        finally{tdxTesting=false;TestTdxButton.IsEnabled=true;}
    }
    void SaveTdx_Click(object sender,RoutedEventArgs e){
        try{
            if(RememberTdx.IsChecked==true)tdxKeyStore.Save(new(TdxId.Password,TdxSecret.Password));else tdxKeyStore.Clear();
            TdxStorageStatus.Text=RememberTdx.IsChecked==true?"已加密儲存 TDX 金鑰。":"未記住；金鑰僅供本次使用。";
        }catch(Exception ex) when(ex is IOException or UnauthorizedAccessException or System.Security.Cryptography.CryptographicException){TdxStorageStatus.Text="TDX 金鑰儲存失敗；本次輸入仍保留。";}
    }
    void RememberTdx_Changed(object sender,RoutedEventArgs e){if(tdxSettingsReady&&RememberTdx.IsChecked!=true)SaveTdx_Click(sender,e);}
    void ClearTdx_Click(object sender,RoutedEventArgs e){
        try{tdxKeyStore.Clear();tdxSettingsReady=false;RememberTdx.IsChecked=false;tdxSettingsReady=true;TdxId.Clear();TdxSecret.Clear();TdxStorageStatus.Text="已清除 TDX 金鑰。";}
        catch(Exception ex) when(ex is IOException or UnauthorizedAccessException){TdxStorageStatus.Text="無法清除 TDX 金鑰，請檢查資料夾權限。";}
    }
}
