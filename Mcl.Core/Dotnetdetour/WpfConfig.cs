using System;
using System.IO;
using Mcl.Core.Manager;
using Mcl.Core.Utils;
using Newtonsoft.Json.Linq;
using NLog;

namespace Mcl.Core.Dotnetdetour;

public class WpfConfig
{
    // === 新增：多线程下载配置 ===
    public static bool EnableMultiThreadDownload = false; // 默认关闭
    public static int DownloadThreadCount = 8; // 默认8线程
    public static int MultiThreadDownloadThresholdMB = 30; // 默认30MB触发多线程

    public static bool EnableCustomLogin = false;
    public static bool EnableCustomStartBedrock = false;

    public static string BedrockPath = "";
    public static int LobbyGameRoomGetTotal = 16;
    public static string ServerListUrl = "https://x19.update.netease.com/serverlist/release.json";
    public static Uri ServerListUri = new(ServerListUrl);
    public static JObject ServerList = new();
    public static string DownloadPath = PathManager.GetOrInitializeDownloadPath();
    public static bool BypassBedrockUpdate = false;
    public static Logger DefaultLogger = LogManager.GetCurrentClassLogger();

    public static bool CheckPermission(string directory)
    {
        DefaultLogger.Info($"开始检查目录状态: \"{directory}\"");

        // 1. 检查路径字符串是否为空
        if (string.IsNullOrWhiteSpace(directory))
        {
            DefaultLogger.Error("检查失败: 传入的路径为空或全是空格。");
            return false;
        }

        try
        {
            // 2. 检查路径是否正常（格式是否合法）
            var fullPath = Path.GetFullPath(directory);
            DefaultLogger.Info($"路径格式验证通过，绝对路径为: {fullPath}");

            // 3. 检查目录是否存在
            if (!Directory.Exists(fullPath))
            {
                DefaultLogger.Warn($"目录不存在: {fullPath}");
                return false;
            }

            DefaultLogger.Info("目录存在，准备检查访问权限...");

            // 4. 检查是否可访问 (尝试读取目录信息)
            Directory.GetDirectories(fullPath);
            DefaultLogger.Info("目录读取权限正常，准备检查写入权限...");

            // 5. 检查是否可写入 (尝试创建并删除临时文件)
            var tempFilePath = Path.Combine(fullPath, Guid.NewGuid().ToString("N") + ".tmp");
            using (var fs = new FileStream(tempFilePath, FileMode.CreateNew, FileAccess.Write, FileShare.None, 4096,
                       FileOptions.DeleteOnClose))
            {
                fs.WriteByte(0);
            }

            // 全通过
            DefaultLogger.Info("检查完成！该目录状态正常，允许访问及写入。");
            return true;
        }
        catch (UnauthorizedAccessException ex)
        {
            DefaultLogger.Error($"权限不足，拒绝访问 (请检查是否需要管理员权限): {ex.Message}");
            return false;
        }
        catch (PathTooLongException)
        {
            DefaultLogger.Error("路径字符串太长，系统无法处理。");
            return false;
        }
        catch (DirectoryNotFoundException)
        {
            DefaultLogger.Error("找不到该驱动器或路径中的某一层文件夹。");
            return false;
        }
        catch (NotSupportedException)
        {
            DefaultLogger.Error("路径格式不受支持 (可能包含了无效的驱动器盘符)。");
            return false;
        }
        catch (IOException ex)
        {
            DefaultLogger.Error($"发生 IO 错误 (可能是磁盘已满，或网络共享断开): {ex.Message}");
            return false;
        }
        catch (ArgumentException)
        {
            DefaultLogger.Error("路径包含非法字符 (例如 < > | 等)。");
            return false;
        }
        catch (Exception ex)
        {
            DefaultLogger.Error($"发生未知异常: {ex.Message}");
            return false;
        }
    }

    private static string GetBedrockPath()
    {
        var result = "";
        var regGetPath = RegistryHelper.GetValue("MinecraftBENeteasePath");
        var userSelectPath = BedrockPath;
        var checkResultUserSelectPath = CheckPermission(userSelectPath);
        var checkResultRegGetPath = CheckPermission(regGetPath);
        result = userSelectPath;
        if (!checkResultUserSelectPath && !checkResultRegGetPath)
        {
            DefaultLogger.Error($"MinecraftBENeteasePath not valid permission: {regGetPath} | {userSelectPath}");
            result = Path.Combine(DownloadPath, "MinecraftBENeteasePath");
            RegistryHelper.SetValue("MinecraftBENeteasePath", result);
        }

        if (!checkResultUserSelectPath) result = regGetPath;

        BedrockPath = result;
        return result;
    }

    public class FakeCheckInfo
    {
        public static string Version = "1.14.514";
        public static string ExeMd5 = "";
        public static string Md5 = "Fuck Netease";

        public static string Url = "https://baidu.com/";

        // 我们想让启动器读到的伪造内容
        public static string ExeContent = "114514";
    }
}