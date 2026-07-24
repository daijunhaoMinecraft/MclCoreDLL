using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Mcl.Core.Tools.Login;

public enum AccountType
{
    SauthJson,
    Netease4399,
    Phone
}

public class AccountItem
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string Alias { get; set; } // 账号名称/备注设置
    public string Username { get; set; } // 真实的账号(4399用户名、手机号)
    public AccountType Type { get; set; }
    public string Data { get; set; } // 密码或SauthJson
    public DateTime LastUsed { get; set; } = DateTime.MinValue;

    [JsonIgnore]
    public string DisplayName => string.IsNullOrWhiteSpace(Alias) ? DefaultName : Alias;

    [JsonIgnore]
    private string DefaultName => Type switch
    {
        AccountType.SauthJson => "Sauth凭证账号",
        AccountType.Netease4399 => "4399账号",
        AccountType.Phone => "手机号登录",
        _ => "未知账号"
    };

    [JsonIgnore]
    public string DetailText => Type switch
    {
        AccountType.SauthJson => $"凭证: {MaskSauth(Data)}",
        AccountType.Netease4399 => $"账号: {Mask4399(Username)}",
        AccountType.Phone => $"手机号: {MaskPhone(Username)}",
        _ => ""
    };

    [JsonIgnore]
    public string TypeText => Type switch
    {
        AccountType.SauthJson => "SauthJson",
        AccountType.Netease4399 => "4399",
        AccountType.Phone => "Phone",
        _ => "Unknown"
    };

    [JsonIgnore]
    public string LastUsedText => LastUsed == DateTime.MinValue 
        ? "从未登录" 
        : LastUsed.ToString("yyyy-MM-dd HH:mm:ss");

    // 掩码处理方法
    private string MaskPhone(string p) => 
        !string.IsNullOrEmpty(p) && p.Length >= 11 ? $"{p.Substring(0, 3)}****{p.Substring(p.Length - 4)}" : p;

    private string Mask4399(string u) => 
        !string.IsNullOrEmpty(u) && u.Length > 4 ? $"{u.Substring(0, 4)}..." : u;

    private string MaskSauth(string d) => 
        !string.IsNullOrEmpty(d) && d.Length > 20 ? $"{d.Substring(0, 20)}..." : d;
}

public static class AccountManager
{
    private static readonly string SavePath = Path.Combine(Environment.CurrentDirectory, "accounts.json");
    public static List<AccountItem> Accounts { get; private set; } = new();

    static AccountManager() { Load(); }

    public static void Load()
    {
        if (File.Exists(SavePath))
        {
            try
            {
                var json = File.ReadAllText(SavePath);
                Accounts = JsonConvert.DeserializeObject<List<AccountItem>>(json) ?? new List<AccountItem>();
                Accounts = Accounts.OrderByDescending(a => a.LastUsed).ToList();
            }
            catch { Accounts = new List<AccountItem>(); }
        }
    }

    public static void Save()
    {
        try
        {
            File.WriteAllText(SavePath, JsonConvert.SerializeObject(Accounts, Formatting.Indented));
        }
        catch (Exception ex) { Console.WriteLine($"[AccountManager] 保存失败: {ex.Message}"); }
    }

    public static void AddOrUpdateAccount(AccountItem newAccount)
    {
        Accounts.Add(newAccount);
        Save();
    }

    public static void RemoveAccount(AccountItem item)
    {
        Accounts.Remove(item);
        Save();
    }

    public static void UpdateLastUsed(string id)
    {
        var account = Accounts.FirstOrDefault(a => a.Id == id);
        if (account != null)
        {
            account.LastUsed = DateTime.Now;
            Accounts = Accounts.OrderByDescending(x => x.LastUsed).ToList();
            Save();
        }
    }
}

// (保留原有的 AltAccountResult 和 AltAccountApi 类不动，代码省略以节省长度...)
public class AltAccountResult
{
    public bool Success { get; private set; }
    public string Username { get; private set; }
    public string Password { get; private set; }
    public string RawAccount { get; private set; }
    public string ErrorMessage { get; private set; }

    public static AltAccountResult Ok(string username, string password, string raw) => 
        new() { Success = true, Username = username, Password = password, RawAccount = raw };
    public static AltAccountResult Fail(string error) => 
        new() { Success = false, ErrorMessage = error };
}

public static class AltAccountApi
{
    private static readonly HttpClient _client = new HttpClient { Timeout = TimeSpan.FromSeconds(10) };

    public static async Task<AltAccountResult> FetchAltAccountAsync(string apiKey)
    {
        try
        {
            var request = new HttpRequestMessage(HttpMethod.Get, "https://4399.nekoinsi.de/api/alt");
            request.Headers.Add("Authorization", $"Ciallo {apiKey}");
            var response = await _client.SendAsync(request);
            var body = await response.Content.ReadAsStringAsync();

            JObject json;
            try { json = JObject.Parse(body); }
            catch { return AltAccountResult.Fail($"API返回内容解析失败: HTTP {(int)response.StatusCode}"); }

            int code = json["code"]?.Value<int>() ?? -1;
            string message = json["message"]?.ToString() ?? "未知错误";
            if (code != 0) return AltAccountResult.Fail(message);

            var data = json["data"] as JArray;
            string rawAccount = data != null && data.Count > 0 ? data[0]?.ToString() : null;
            if (string.IsNullOrWhiteSpace(rawAccount)) return AltAccountResult.Fail("API未返回可用小号");

            int separatorIndex = rawAccount.IndexOf("----", StringComparison.Ordinal);
            if (separatorIndex <= 0 || separatorIndex + 4 >= rawAccount.Length) return AltAccountResult.Fail("API返回的小号格式无效");

            return AltAccountResult.Ok(rawAccount.Substring(0, separatorIndex), rawAccount.Substring(separatorIndex + 4), rawAccount);
        }
        catch (Exception ex) { return AltAccountResult.Fail($"网络请求异常: {ex.Message}"); }
    }
    
    public static void OpenUrl(string url)
    {
        try { Process.Start(new ProcessStartInfo(url) { UseShellExecute = true }); } catch { }
    }
}