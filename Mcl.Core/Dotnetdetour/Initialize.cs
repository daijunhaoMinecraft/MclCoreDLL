using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Mcl.Core.Dotnetdetour;
using Mcl.Core.Dotnetdetour.Settings;
using Mcl.Core.DotNetTranstor;
using Microsoft.VisualBasic.Logging;
using NLog;
using NLog.Config;
using NLog.Targets;

namespace System.Runtime.CompilerServices
{
    [AttributeUsage(AttributeTargets.Method, Inherited = false)]
    public sealed class ModuleInitializerAttribute : Attribute
    {
    }
}

namespace Mcl.Core // 替换为你的项目命名空间
{
    // 2. 编写启动器类
    public static class HookBootstrapper
    {
        public delegate bool ConsoleCtrlDelegate(int ctrlType);

        // 控制台事件类型枚举
        public const int CTRL_C_EVENT = 0;
        public const int CTRL_BREAK_EVENT = 1;
        public const int CTRL_CLOSE_EVENT = 2; // 点击 "X" 按钮
        public const int CTRL_LOGOFF_EVENT = 5;

        public const int CTRL_SHUTDOWN_EVENT = 6;

        // 导入 AllocConsole 函数
        [DllImport("kernel32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool AllocConsole();

        [DllImport("kernel32.dll")]
        private static extern bool SetConsoleOutputCP(uint wCodePageID);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool SetConsoleCtrlHandler(ConsoleCtrlDelegate handler, bool add);

        // private static ConsoleCtrlDelegate _consoleHandler;

        // private static bool ConsoleHandlerRoutine(int ctrlType)
        // {
        //     // 如果用户点了控制台的 X 按钮
        //     if (ctrlType == CTRL_CLOSE_EVENT)
        //     {
        //         Console.WriteLine("控制台被关闭...");
        //         Environment.Exit(0);
        //         return true; 
        //     }
        //     Environment.Exit(0);
        //     return true;
        // }

        // 标记为 ModuleInitializer
        [ModuleInitializer]
        internal static void InitializeOnLoad()
        {
            if (!File.Exists("DisableConsole"))
            {
                // 分配一个新的控制台
                AllocConsole();

                const uint CP_GBK = 936;

                // 1. 强制设置控制台输出代码页为 936 (GBK)
                SetConsoleOutputCP(CP_GBK);

                // 2. 设置 .NET 控制台输出编码为 GBK
                Console.OutputEncoding = Encoding.GetEncoding(936);

                // 3. 重定向输出流，并显式指定编码！
                var writer = new StreamWriter(
                    Console.OpenStandardOutput(),
                    Console.OutputEncoding // 👈 关键：使用一致的编码
                );
                writer.AutoFlush = true;
                Console.SetOut(writer);
                Console.CursorVisible = false;

                // 注册控制台事件处理器
                // _consoleHandler = new ConsoleCtrlDelegate(ConsoleHandlerRoutine);
                // SetConsoleCtrlHandler(_consoleHandler, true);
            }
            Console.WriteLine("制作作者: Daijunhao (QQ: 3352133106), QQ群交流: 905626649\n严禁倒卖\n当前版本: 1.0.0-DLL-Beta-Public");

            var currentConfig = LogManager.Configuration;
            if (currentConfig != null)
            {
                // 1. 设置控制台输出 Target
                var consoleTarget = new ColoredConsoleTarget("detourConsole")
                {
                    Layout = "${date:format=HH\\:mm\\:ss.fff} | ${level} | ${message} | ${exception:format=tostring}"
                };
                currentConfig.AddTarget(consoleTarget);

                // 拦截所有级别的日志到控制台
                currentConfig.LoggingRules.Add(new LoggingRule("*", LogLevel.Trace, consoleTarget));

                // 2. 设置本地文件输出 Target
                var fileTarget = new FileTarget("detourFile")
                {
                    // NLog 会自动在当前运行目录创建 Logs 文件夹
                    FileName = "${basedir}/Logs/log_${shortdate}.txt",
                    Layout = "${date:format=HH\\:mm\\:ss.fff} | ${level} | ${message} | ${exception:format=tostring}",
                    KeepFileOpen = true,
                    ConcurrentWrites = false
                };
                currentConfig.AddTarget(fileTarget);

                // 拦截所有级别的日志到文件
                currentConfig.LoggingRules.Add(new LoggingRule("*", LogLevel.Trace, fileTarget));
                // 手动重新赋值一次，这会立刻触发你刚刚设置的 Hooked_SetConfiguration
                LogManager.Configuration = currentConfig;
            }

            try
            {
                MethodHook.Install();
            }
            catch (ReflectionTypeLoadException ex)
            {
                Console.WriteLine("=== ReflectionTypeLoadException: 部分类型加载失败 ===");

                // 输出成功加载的类型（可选）
                if (ex.Types != null)
                {
                    var loadedTypes = ex.Types.Where(t => t != null).ToArray();
                    Console.WriteLine($"成功加载 {loadedTypes.Length} 个类型:");
                    foreach (var type in loadedTypes) Console.WriteLine($"  ✔ {type?.FullName}");
                }

                // 输出加载失败的异常信息
                Console.WriteLine($"\n失败的加载异常 ({ex.LoaderExceptions.Length} 个):");
                for (var i = 0; i < ex.LoaderExceptions.Length; i++)
                {
                    var loaderEx = ex.LoaderExceptions[i];
                    Console.WriteLine($"--- 加载异常 #{i + 1} ---");
                    Console.WriteLine(loaderEx.Message);

                    // 如果是文件找不到，输出更详细信息
                    if (loaderEx is FileNotFoundException fileEx && !string.IsNullOrEmpty(fileEx.FileName))
                        Console.WriteLine($"缺少程序集: {fileEx.FileName}");

                    // 输出完整堆栈（可选）
                    Console.WriteLine(loaderEx.StackTrace);
                }
            }
            catch (Exception ex)
            {
                // 其他非 ReflectionTypeLoadException 的异常
                Console.WriteLine("=== 未处理异常 ===");
                Console.WriteLine(ex);
            }

            // 1. 初始化加载
            ConfigManager.Load();
            // 2. 交互逻辑
            if (File.Exists("config.json"))
            {
                var res = MessageBox.Show(
                    "检测到配置文件，是否直接加载运行？\n\n选择【是】直接加载\n选择【否】进入设置",
                    "启动选择",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Question);

                if (res != MessageBoxResult.Yes) ShowConfigWindow();
            }
            else
            {
                ShowConfigWindow();
            }

            using (var md5 = MD5.Create())
            {
                var inputBytes = Encoding.UTF8.GetBytes(WpfConfig.FakeCheckInfo.ExeContent);
                var hashBytes = md5.ComputeHash(inputBytes);

                // 将 byte 数组转换为全小写的 32 位 MD5 字符串
                WpfConfig.FakeCheckInfo.ExeMd5 = BitConverter.ToString(hashBytes).Replace("-", "").ToLower();

                Console.WriteLine(
                    $"[+] FakeCheckInfo 初始化完成: ExeContent='{WpfConfig.FakeCheckInfo.ExeContent}', 自动计算 ExeMd5='{WpfConfig.FakeCheckInfo.ExeMd5}'");
            }

            WpfConfig.FakeCheckInfo.Url += WpfConfig.FakeCheckInfo.Version;
        }

        private static void ShowConfigWindow()
        {
            var win = new Window
            {
                Title = "设置",
                Width = 420, Height = 600,
                WindowStartupLocation = WindowStartupLocation.CenterScreen,
                Background = Brushes.White,
                FontFamily = new FontFamily("Segoe UI, Microsoft YaHei"),
                ResizeMode = ResizeMode.NoResize,
                WindowStyle = WindowStyle.SingleBorderWindow
            };

            var mainGrid = new Grid();
            mainGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            mainGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(70) });

            var scroll = new ScrollViewer
                { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Padding = new Thickness(20, 10, 20, 10) };
            var container = new StackPanel();
            scroll.Content = container;
            Grid.SetRow(scroll, 0);
            var controlMap = new Dictionary<string, FrameworkElement>();
            var categories = ConfigManager.Registry.Select(x => x.Category).Distinct();

            foreach (var cat in categories)
            {
                // 分类标题
                container.Children.Add(new TextBlock
                {
                    Text = cat,
                    FontSize = 14,
                    FontWeight = FontWeights.Bold,
                    Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#444")),
                    Margin = new Thickness(0, 15, 0, 8)
                });

                // 分类卡片区域 (简洁线条风格)
                var card = new Border
                {
                    BorderBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#EEE")),
                    BorderThickness = new Thickness(1),
                    CornerRadius = new CornerRadius(6),
                    Padding = new Thickness(12),
                    Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FAFAFA")),
                    Margin = new Thickness(0, 0, 0, 10)
                };

                var cardContent = new StackPanel();
                foreach (var item in ConfigManager.Registry.Where(x => x.Category == cat))
                {
                    var field = typeof(WpfConfig).GetField(item.Key);
                    var val = field.GetValue(null);

                    if (item.FieldType == typeof(bool))
                    {
                        var cb = new CheckBox
                        {
                            Content = item.Description,
                            IsChecked = (bool)val,
                            Margin = new Thickness(0, 6, 0, 6),
                            FontSize = 13
                        };
                        cardContent.Children.Add(cb);
                        controlMap[item.Key] = cb;
                    }
                    else
                    {
                        var sp = new StackPanel { Margin = new Thickness(0, 6, 0, 6) };
                        sp.Children.Add(new TextBlock
                        {
                            Text = item.Description, FontSize = 12, Foreground = Brushes.Gray,
                            Margin = new Thickness(0, 0, 0, 4)
                        });
                        var tb = new TextBox
                        {
                            Text = val?.ToString(),
                            Height = 28,
                            VerticalContentAlignment = VerticalAlignment.Center,
                            Padding = new Thickness(5, 0, 5, 0),
                            Background = Brushes.White,
                            BorderBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#DDD"))
                        };
                        sp.Children.Add(tb);
                        cardContent.Children.Add(sp);
                        controlMap[item.Key] = tb;
                    }
                }

                card.Child = cardContent;
                container.Children.Add(card);
            }

            // 底部保存按钮区
            var footer = new Border
            {
                Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#F3F3F3")),
                BorderBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#EEE")),
                BorderThickness = new Thickness(0, 1, 0, 0)
            };
            var btnSave = new Button
            {
                Content = "保存并应用配置",
                Width = 160, Height = 36,
                Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#0078D4")), // Windows 蓝色
                Foreground = Brushes.White,
                BorderThickness = new Thickness(0),
                FontWeight = FontWeights.SemiBold
            };

            // 悬停变色
            btnSave.MouseEnter += (s, e) =>
                btnSave.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#005A9E"));
            btnSave.MouseLeave += (s, e) =>
                btnSave.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#0078D4"));

            btnSave.Click += (s, e) =>
            {
                foreach (var item in ConfigManager.Registry)
                {
                    var field = typeof(WpfConfig).GetField(item.Key);
                    var ctrl = controlMap[item.Key];
                    if (ctrl is CheckBox cb) field.SetValue(null, cb.IsChecked);
                    else if (ctrl is TextBox tb) field.SetValue(null, Convert.ChangeType(tb.Text, item.FieldType));
                }

                var error = false;
                // 检查基岩版路径合法性
                try
                {
                    Path.GetFullPath(WpfConfig.BedrockPath);
                }
                catch (Exception)
                {
                    MessageBox.Show("请输入正确的基岩版路径!", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
                    error = true;
                }

                try
                {
                    WpfConfig.ServerListUri = new Uri(WpfConfig.ServerListUrl);
                }
                catch (Exception)
                {
                    MessageBox.Show("请输入正确的网易服务器地址", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
                }

                if (!error)
                {
                    ConfigManager.Save();
                    win.Close();
                }
            };

            footer.Child = btnSave;
            Grid.SetRow(footer, 1);

            mainGrid.Children.Add(scroll);
            mainGrid.Children.Add(footer);
            win.Content = mainGrid;
            win.ShowDialog();
        }
    }
}