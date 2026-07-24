using NLog;
using NLog.Config;
using NLog.Targets;

namespace Mcl.Core.Dotnetdetour.HookList;

public class NLogConfigHook : IMethodHook
{
    // Hook NLog.LogManager 的静态属性 Configuration 的 Setter 方法
    [HookMethod("NLog.LogManager", "set_Configuration")]
    public static void Hooked_SetConfiguration(LoggingConfiguration config)
    {
        // 如果目标程序传入了有效的配置对象，我们在应用前对其进行修改
        if (config != null)
        {
            // 1. 设置控制台输出 Target
            var consoleTarget = new ColoredConsoleTarget("detourConsole")
            {
                Layout = "${date:format=HH\\:mm\\:ss.fff} | ${level} | ${message} | ${exception:format=tostring}"
            };
            config.AddTarget(consoleTarget);

            // 拦截所有级别的日志到控制台
            config.LoggingRules.Add(new LoggingRule("*", LogLevel.Trace, consoleTarget));

            // 2. 设置本地文件输出 Target
            var fileTarget = new FileTarget("detourFile")
            {
                // NLog 会自动在当前运行目录创建 Logs 文件夹
                FileName = "${basedir}/Logs/log_${shortdate}.txt",
                Layout = "${date:format=HH\\:mm\\:ss.fff} | ${level} | ${message} | ${exception:format=tostring}",
                KeepFileOpen = true,
                ConcurrentWrites = false
            };
            config.AddTarget(fileTarget);

            // 拦截所有级别的日志到文件
            config.LoggingRules.Add(new LoggingRule("*", LogLevel.Trace, fileTarget));
        }

        // 3. 调用 NLog 原本的 set_Configuration 方法，让修改后的配置生效
        Original_SetConfiguration(config);
    }

    [OriginalMethod]
    public static void Original_SetConfiguration(LoggingConfiguration config)
    {
        // DotNetDetour 会自动在这里填入原方法的调用逻辑
    }
}