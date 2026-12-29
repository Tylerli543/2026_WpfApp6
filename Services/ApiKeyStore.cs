using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace _2026_WpfApp6.Services;
public sealed record ApiKeys(string Air,string Weather);
public sealed record ApiKeyLoad(ApiKeys? Keys,string? Error);
public sealed class ApiKeyStore
{
    static readonly byte[] Entropy=Encoding.UTF8.GetBytes("CityLens.ApiKeys.v1");
    readonly string path;
    sealed record Envelope(int Version,string Air,string Weather);
    public ApiKeyStore(string? filePath=null) => path=filePath??Path.Combine(OpenDataService.LocalFolder,"api-keys.dpapi");
    public ApiKeyLoad Load()
    {
        byte[]? plain=null;
        try {
            var encrypted=File.ReadAllBytes(path);
            plain=ProtectedData.Unprotect(encrypted,Entropy,DataProtectionScope.CurrentUser);
            var data=JsonSerializer.Deserialize<Envelope>(plain);
            if(data?.Version!=1 || data.Air==null || data.Weather==null) return new(null,"已儲存金鑰格式不符；請重新輸入並儲存，或清除。");
            return new(new(data.Air,data.Weather),null);
        } catch(Exception ex) when(ex is FileNotFoundException or DirectoryNotFoundException) {return new(null,null);}
        catch(Exception ex) when(ex is IOException or UnauthorizedAccessException or CryptographicException or JsonException) {
            return new(null,"無法讀取已儲存金鑰；請以原 Windows 帳戶開啟，或重新輸入並儲存／清除。");
        } finally {if(plain!=null)CryptographicOperations.ZeroMemory(plain);}
    }
    public void Save(ApiKeys keys)
    {
        if(string.IsNullOrWhiteSpace(keys.Air) && string.IsNullOrWhiteSpace(keys.Weather)){Clear();return;}
        byte[] plain=JsonSerializer.SerializeToUtf8Bytes(new Envelope(1,keys.Air.Trim(),keys.Weather.Trim()));
        string temporary=path+"."+Guid.NewGuid().ToString("N")+".tmp";
        try {
            var encrypted=ProtectedData.Protect(plain,Entropy,DataProtectionScope.CurrentUser);
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
            // Only encrypted bytes reach disk, including the atomic-replacement staging file.
            File.WriteAllBytes(temporary,encrypted);
            File.Move(temporary,path,true);
        } finally {
            CryptographicOperations.ZeroMemory(plain);
            try{File.Delete(temporary);}catch(Exception ex) when(ex is IOException or UnauthorizedAccessException){}
        }
    }
    public void Clear() => File.Delete(path);
    public static ApiKeys StartupKeys(ApiKeyLoad saved,string? airEnvironment,string? weatherEnvironment) =>
        saved.Keys??new(airEnvironment??"",weatherEnvironment??"");
}
