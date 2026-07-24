using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Forms;
using System.Windows.Media;
using System.Windows.Media.Effects;
using Mcl.Core.Dotnetdetour;
using Mcl.Core.Dotnetdetour.Settings;
using Newtonsoft.Json;
using Application = System.Windows.Application;
using Button = System.Windows.Controls.Button;
using CheckBox = System.Windows.Controls.CheckBox;
using HorizontalAlignment = System.Windows.HorizontalAlignment;
using ListBox = System.Windows.Controls.ListBox;
using MessageBox = System.Windows.MessageBox;
using TextBox = System.Windows.Controls.TextBox;

namespace MicrosoftTranslator.DotNetTranstor.Hookevent
{
    // ==========================================
    // 1. 现代化基岩版路径选择窗口 (UI 重构)
    // ==========================================
    public class BedrockPathWindow_Select : Window
    {
        private TextBox _pathTextBox;
        private ListBox _versionListBox;
        private string _selectedPath;
        private readonly Action<string> _onVersionSelected;

        public BedrockPathWindow_Select(Action<string> onVersionSelected)
        {
            _onVersionSelected = onVersionSelected;
            InitializeWindow();
            LoadSavedPath();
            ScanVersions();
        }

        private void InitializeWindow()
        {
            Title = "选择基岩版路径";
            Width = 560;
            Height = 480;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            ResizeMode = ResizeMode.NoResize;
            WindowStyle = WindowStyle.None;
            AllowsTransparency = true;
            Background = Brushes.Transparent;

            var themeBrush = new SolidColorBrush(Color.FromRgb(0, 120, 215));

            var mainBorder = new Border
            {
                Background = Brushes.White,
                CornerRadius = new CornerRadius(12),
                Margin = new Thickness(15),
                Effect = new DropShadowEffect { BlurRadius = 15, ShadowDepth = 2, Opacity = 0.2, Color = Colors.Black }
            };

            var rootGrid = new Grid { Margin = new Thickness(20) };
            rootGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // 标题栏
            rootGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // 路径显示/修改
            rootGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) }); // 列表

            // 1. 标题栏 (支持拖动)
            var titlePanel = new DockPanel { Margin = new Thickness(0, 0, 0, 20), Background = Brushes.Transparent, LastChildFill = false };
            titlePanel.MouseLeftButtonDown += (s, e) => DragMove();
            
            var titleText = new TextBlock { Text = "基岩版路径选择", FontSize = 20, FontWeight = FontWeights.Bold, Foreground = themeBrush, VerticalAlignment = VerticalAlignment.Center };
            DockPanel.SetDock(titleText, Dock.Left);
            titlePanel.Children.Add(titleText);

            Grid.SetRow(titlePanel, 0); rootGrid.Children.Add(titlePanel);

            // 2. 路径操作区
            var pathGrid = new Grid { Margin = new Thickness(0, 0, 0, 15) };
            pathGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            pathGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            pathGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var pathLabel = new TextBlock { Text = "当前路径:", VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 10, 0), Foreground = Brushes.Gray, FontWeight = FontWeights.Bold };
            Grid.SetColumn(pathLabel, 0); pathGrid.Children.Add(pathLabel);

            _pathTextBox = new TextBox { IsReadOnly = true, Height = 32, VerticalContentAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 10, 0), BorderBrush = Brushes.LightGray };
            Grid.SetColumn(_pathTextBox, 1); pathGrid.Children.Add(_pathTextBox);

            var selectBtn = CreateStyledButton("修改路径", themeBrush, Brushes.White, SelectButton_Click);
            Grid.SetColumn(selectBtn, 2); pathGrid.Children.Add(selectBtn);

            Grid.SetRow(pathGrid, 1); rootGrid.Children.Add(pathGrid);

            // 3. 版本列表区
            var listPanel = new DockPanel();
            listPanel.Children.Add(new TextBlock { Text = "可用版本:", FontWeight = FontWeights.Bold, Foreground = Brushes.Gray, Margin = new Thickness(0, 0, 0, 5) });
            DockPanel.SetDock(listPanel.Children[0], Dock.Top);

            _versionListBox = new ListBox 
            { 
                Background = Brushes.White, BorderBrush = Brushes.LightGray, BorderThickness = new Thickness(1), 
                HorizontalContentAlignment = HorizontalAlignment.Stretch 
            };
            _versionListBox.SelectionChanged += VersionListBox_SelectionChanged;
            listPanel.Children.Add(_versionListBox);

            Grid.SetRow(listPanel, 2); rootGrid.Children.Add(listPanel);

            mainBorder.Child = rootGrid;
            Content = mainBorder;
        }

        private void LoadSavedPath()
        {
            if (Directory.Exists(WpfConfig.BedrockPath))
            {
                _pathTextBox.Text = WpfConfig.BedrockPath;
                _selectedPath = WpfConfig.BedrockPath;
                ScanVersions();
            }
        }

        private void SelectButton_Click(object sender, RoutedEventArgs e)
        {
            using (var dialog = new FolderBrowserDialog { Description = "请选择基岩版安装路径" })
            {
                if (dialog.ShowDialog() == System.Windows.Forms.DialogResult.OK)
                {
                    _selectedPath = dialog.SelectedPath;
                    _pathTextBox.Text = _selectedPath;
                    
                    try
                    {
                        WpfConfig.BedrockPath = _selectedPath;
                        ConfigManager.Save();
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show($"保存路径时出错: {ex.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
                    }
                    
                    ScanVersions();
                }
            }
        }

        private void ScanVersions()
        {
            _versionListBox.Items.Clear();
            if (string.IsNullOrEmpty(_selectedPath) || !Directory.Exists(_selectedPath)) return;

            try
            {
                foreach (var dir in Directory.GetDirectories(_selectedPath))
                {
                    if (File.Exists(Path.Combine(dir, "Minecraft.Windows.exe")))
                    {
                        _versionListBox.Items.Add(CreateVersionCard(dir));
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"扫描版本时出错: {ex.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private Border CreateVersionCard(string path)
        {
            var card = new Border
            {
                Background = new SolidColorBrush(Color.FromRgb(250, 250, 250)),
                BorderBrush = Brushes.LightGray,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(6),
                Margin = new Thickness(5, 5, 5, 5),
                Padding = new Thickness(12),
                Cursor = System.Windows.Input.Cursors.Hand
            };

            var panel = new StackPanel();
            panel.Children.Add(new TextBlock { Text = Path.GetFileName(path), FontWeight = FontWeights.Bold, FontSize = 14, Foreground = Brushes.Black, Margin = new Thickness(0, 0, 0, 4) });
            panel.Children.Add(new TextBlock { Text = path, FontSize = 12, Foreground = Brushes.Gray, TextWrapping = TextWrapping.Wrap });

            card.Child = panel;
            card.Tag = path;
            return card;
        }

        private void VersionListBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_versionListBox.SelectedItem is Border selectedCard && selectedCard.Tag is string selectedPath)
            {
                _onVersionSelected?.Invoke(selectedPath);
                DialogResult = true;
                Close();
            }
        }

        private Button CreateStyledButton(string text, Brush bg, Brush fg, RoutedEventHandler onClick)
        {
            var btn = new Button { Content = text, Background = bg, Foreground = fg, Width = 90, Height = 32, Cursor = System.Windows.Input.Cursors.Hand, BorderThickness = new Thickness(0) };
            var template = new ControlTemplate(typeof(Button));
            var border = new FrameworkElementFactory(typeof(Border));
            border.SetValue(Border.CornerRadiusProperty, new CornerRadius(6));
            border.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Button.BackgroundProperty));
            var presenter = new FrameworkElementFactory(typeof(ContentPresenter));
            presenter.SetValue(HorizontalAlignmentProperty, HorizontalAlignment.Center);
            presenter.SetValue(VerticalAlignmentProperty, VerticalAlignment.Center);
            border.AppendChild(presenter);
            template.VisualTree = border;
            btn.Template = template;
            btn.Click += onClick;
            return btn;
        }
    }
    
    public class ProcessCreateWindow : IMethodHook
    {
        [OriginalMethod]
        private static StringBuilder BuildCommandLineOriginal(string executableFileName, string arguments)
        {
            return new StringBuilder();
        }

        // 拦截 System.Diagnostics.Process 类的无参 Start() 实例方法
        [HookMethod(typeof(Process), "BuildCommandLine", "BuildCommandLineOriginal")]
        private static StringBuilder BuildCommandLine(string executableFileName, string arguments)
        {
            try
            {
                if (executableFileName != null)
                {
                    if (!string.IsNullOrEmpty(executableFileName) && 
                        executableFileName.EndsWith("Minecraft.Windows.exe", StringComparison.OrdinalIgnoreCase))
                    {
                        // 确保在主线程弹出 UI
                        Application.Current.Dispatcher.Invoke(() =>
                        {
                            var window = new BedrockPathWindow_Select(selectedPath =>
                            {
                                if (!string.IsNullOrEmpty(selectedPath))
                                {
                                    executableFileName = Path.Combine(selectedPath, "Minecraft.Windows.exe");
                                }
                            });
                            
                            // 置顶并在中央显示
                            window.Topmost = true;
                            window.ShowDialog();
                        });
            
                        WpfConfig.DefaultLogger.Info($"[SelectBedrock] 底层 Process.BuildCommandLine 拦截成功, 最终启动路径: {executableFileName}");
                    }
                }
            }
            catch (Exception ex)
            {
                // 最终保险：即便这里出错，也只会打印日志，绝不会导致游戏启动崩溃
                Console.WriteLine($"[Hook Error] 拦截逻辑发生异常: {ex}");
            }
            return BuildCommandLineOriginal(executableFileName, arguments);
        }
    }
}