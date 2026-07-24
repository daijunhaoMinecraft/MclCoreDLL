using System;
using System.IO;
using System.Text;
using Mcl.Core.Tools;
using Newtonsoft.Json.Linq;
using File = Pri.LongPath.File;

namespace Mcl.Core.Dotnetdetour.HookList;

public class FileIo : IMethodHook
{
    [OriginalMethod]
    public static string ReadAllText(string path, Encoding encoding)
    {
        return "";
    }

    [HookMethod(typeof(File), "ReadAllText", "ReadAllText")]
    public static string ReadAllTextHook(string path, Encoding encoding)
    {
        var result = "";
        try
        {
            if (path.EndsWith(".checkInfo") && WpfConfig.BypassBedrockUpdate)
            {
                result =
                    $"{{\"Version\":\"{WpfConfig.FakeCheckInfo.Version}\",\"Md5\":\"{WpfConfig.FakeCheckInfo.Md5}\",\"Url\":\"{WpfConfig.FakeCheckInfo.Url}\",\"ExeMd5\":\"{WpfConfig.FakeCheckInfo.ExeMd5}\"}}";
                // WpfConfig.DefaultLogger.Info($"Fake CheckInfo: {result}");
                return result.Sign();
            }

            if (path.EndsWith("patch.json") && WpfConfig.BypassBedrockUpdate)
            {
                result = $"{{\"dirs\":[], \"md5\":{{\"Minecraft.Windows.exe\":\"{WpfConfig.FakeCheckInfo.ExeMd5}\"}}}}";
                WpfConfig.DefaultLogger.Info($"Fake PatchInfo: {result}");
                return result.Sign();
            }
        }
        catch (Exception e)
        {
            WpfConfig.DefaultLogger.Error(e);
            return "";
        }

        result = ReadAllText(path, encoding);
        try
        {
            if (path.EndsWith("app.conf") && result.IsSigned())
            {
                var decryptResult = result.Decrypt();
                var conf = JObject.Parse(decryptResult);
                conf["EnvSdkTimeout"] = 0;
                conf["EnableCppGameDebug"] = true;

                // NotShowA50Tips 保持关闭
                conf["NotShowA50Tips"] = true;

                // 日志相关全部打开
                conf["EnableEnvSdkLog"] = true;
                conf["EnableH5Log"] = true;
                conf["EnableLanGameLog"] = true;
                conf["EnableMcDataLog"] = true;
                conf["EnableCCLog"] = true;
                conf["EnableWebDeveloperTool"] = true;
                System.IO.File.WriteAllText(path, conf.ToString());
                WpfConfig.DefaultLogger.Info("更新App.conf");
                result = conf.ToString().Sign();
            }
        }
        catch (Exception e)
        {
            WpfConfig.DefaultLogger.Error(e);
        }

        return result;
    }

    [OriginalMethod]
    public static bool Exists(string path)
    {
        return true;
    }

    [HookMethod(typeof(File), "Exists", "Exists")]
    public static bool ExistsHook(string path)
    {
        var result = Exists(path);
        if (path.EndsWith(".checkInfo") && WpfConfig.BypassBedrockUpdate) return true;

        if (path.EndsWith("patch.json") && WpfConfig.BypassBedrockUpdate) return true;
        return result;
    }

    // 占位符：必须保留 [OriginalMethod]
    [OriginalMethod]
    public static FileStream Open(string path, FileMode mode, FileAccess access, FileShare share)
    {
        return null;
    }

    // 拦截 System.IO.File.Open 的 4 参数重载
    [HookMethod("System.IO.File", "Open", "Open")]
    public static FileStream OpenHook(string path, FileMode mode, FileAccess access, FileShare share)
    {
        // 忽略为空的路径，防止崩溃
        if (string.IsNullOrEmpty(path)) return Open(path, mode, access, share);

        // 判断是否在读取 Minecraft.Windows.exe
        if (path.EndsWith("Minecraft.Windows.exe", StringComparison.OrdinalIgnoreCase) && WpfConfig.BypassBedrockUpdate)
        {
            Console.WriteLine($"\n[+] 拦截到启动器正在读取: {Path.GetFileName(path)}");
            Console.WriteLine("[+] 正在进行底层 Stream 掉包欺骗...");

            // 在 Temp 目录下创建一个专门用来伪装的临时文件
            var tempFakeFile = Path.Combine(Path.GetTempPath(), "Fake_Minecraft_Windows.tmp");

            System.IO.File.WriteAllText(tempFakeFile, WpfConfig.FakeCheckInfo.ExeContent);

            // 返回这个临时文件的 FileStream 给启动器！
            // 不管启动器传进来什么 mode 和 access，我们只给它 Read 权限，因为只是用来算 MD5
            return new FileStream(tempFakeFile, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
        }

        // 非目标文件，直接放行，执行原来的 Open 逻辑
        return Open(path, mode, access, share);
    }
}