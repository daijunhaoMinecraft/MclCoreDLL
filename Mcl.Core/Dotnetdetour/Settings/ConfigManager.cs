using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Newtonsoft.Json;

namespace Mcl.Core.Dotnetdetour.Settings;

public class ConfigEntry
{
    public string Key { get; set; } // 必须对应 Path_Bool 里的静态字段名
    public string Description { get; set; } // UI 上显示的中文名
    public Type FieldType { get; set; } // 变量类型
    public string Category { get; set; } // 新增：分类 (如 "基础", "联机", "高级")
}

public static class ConfigManager
{
    private const string CONFIG_FILE = "config.json";

    public static readonly List<ConfigEntry> Registry = new()
    {
        new ConfigEntry
            { Key = "BypassBedrockUpdate", Description = "绕过基岩版更新", FieldType = typeof(bool), Category = "基础设置" },
        new ConfigEntry
        {
            Key = "LobbyGameRoomGetTotal", Description = "联机大厅房间单次获取数量最大上限", FieldType = typeof(int), Category = "基础设置"
        },
        new ConfigEntry { Key = "BedrockPath", Description = "基岩版目录", FieldType = typeof(string), Category = "基础设置" },

        new ConfigEntry
        {
            Key = "EnableCustomLogin", Description = "启用自定义登录(如SauthJson/4399等)", FieldType = typeof(bool),
            Category = "自定义设置"
        },
        new ConfigEntry()
        {
            Key = "EnableCustomStartBedrock", Description = "启用自定义基岩版客户端", FieldType = typeof(bool),
            Category = "自定义设置"
        },

        new ConfigEntry
            { Key = "ServerListUrl", Description = "服务器列表获取链接", FieldType = typeof(string), Category = "高级设置" },
        new ConfigEntry
        {
            Key = "EnableMultiThreadDownload", Description = "启用多线程下载引擎", FieldType = typeof(bool), Category = "高级设置"
        },
        new ConfigEntry
            { Key = "DownloadThreadCount", Description = "多线程并发数", FieldType = typeof(int), Category = "高级设置" },
        new ConfigEntry
        {
            Key = "MultiThreadDownloadThresholdMB", Description = "多线程阈值(MB)", FieldType = typeof(int),
            Category = "高级设置"
        }
    };

    // 自动保存 Path_Bool 里的值到 JSON
    public static void Save()
    {
        var data = new Dictionary<string, object>();
        foreach (var item in Registry)
        {
            var field = typeof(WpfConfig).GetField(item.Key, BindingFlags.Public | BindingFlags.Static);
            if (field != null) data[item.Key] = field.GetValue(null);
        }

        File.WriteAllText(CONFIG_FILE, JsonConvert.SerializeObject(data, Formatting.Indented));
        Console.WriteLine("[Config] 配置已保存到 JSON");
    }

    // 自动从 JSON 加载值到 Path_Bool
    public static void Load()
    {
        if (!File.Exists(CONFIG_FILE)) return;
        try
        {
            var json = File.ReadAllText(CONFIG_FILE);
            var data = JsonConvert.DeserializeObject<Dictionary<string, object>>(json);
            foreach (var item in Registry)
                if (data.TryGetValue(item.Key, out var val))
                {
                    var field = typeof(WpfConfig).GetField(item.Key, BindingFlags.Public | BindingFlags.Static);
                    if (field != null)
                    {
                        // 自动处理 Json 反序列化时的类型转换
                        var convertedVal = Convert.ChangeType(val, item.FieldType);
                        field.SetValue(null, convertedVal);
                    }
                }

            try
            {
                WpfConfig.ServerListUri = new Uri(WpfConfig.ServerListUrl);
            }
            catch (Exception e)
            {
                Console.WriteLine(e);
            }

            Console.WriteLine("[Config] 配置加载成功");
        }
        catch (Exception ex)
        {
            Console.WriteLine("[Config] 加载失败: " + ex.Message);
        }
    }

    // 获取当前所有配置的值 (用于 /config/get)
    public static Dictionary<string, object> GetCurrentConfigValues()
    {
        var data = new Dictionary<string, object>();
        foreach (var item in Registry)
        {
            var field = typeof(WpfConfig).GetField(item.Key, BindingFlags.Public | BindingFlags.Static);
            if (field != null) data[item.Key] = field.GetValue(null);
        }

        return data;
    }

    // 获取设置的元数据 (用于 /config/settingslist)
    // 返回格式: { Key: { desc: "中文名", type: "Boolean/Int32/String" } }
    public static Dictionary<string, object> GetMetadata()
    {
        return Registry.ToDictionary(
            x => x.Key,
            x => (object)new { desc = x.Description, type = x.FieldType.Name }
        );
    }

    // 从 JSON 字符串批量更新 Path_Bool (用于 Web 保存)
    public static void UpdateFromJson(string json)
    {
        var updates = JsonConvert.DeserializeObject<Dictionary<string, object>>(json);
        foreach (var key in updates.Keys)
        {
            var field = typeof(WpfConfig).GetField(key, BindingFlags.Public | BindingFlags.Static);
            var registryItem = Registry.FirstOrDefault(x => x.Key == key);
            if (field != null && registryItem != null)
                field.SetValue(null, Convert.ChangeType(updates[key], registryItem.FieldType));
        }

        Save(); // 保存到文件
    }
}