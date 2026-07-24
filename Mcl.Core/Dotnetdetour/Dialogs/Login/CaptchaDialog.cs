using System;
using System.IO;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;

namespace Mcl.Core.Dotnetdetour.Dialogs.Login;

public class CaptchaDialog : Window
{
    private readonly Func<string> _onRefresh;
    private Image _captchaImage;
    private TextBox _captchaTextBox;
    private Button _refreshButton;
    private Button _okButton;

    public string CaptchaText { get; private set; }

    private CaptchaDialog(string initialBase64, Func<string> onRefresh)
    {
        _onRefresh = onRefresh;
        
        // 1. 窗口基础设置 (现代化无边框)
        Title = "验证码输入";
        Width = 340;
        Height = 290;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        ResizeMode = ResizeMode.NoResize;
        ShowInTaskbar = false;
        WindowStyle = WindowStyle.None;
        AllowsTransparency = true;
        Background = Brushes.Transparent;

        // 2. 构建 UI
        BuildUI();

        // 3. 初始逻辑
        if (!string.IsNullOrEmpty(initialBase64))
            SetCaptchaImage(initialBase64);
        else
            _ = RefreshCaptcha();

        Closing += (s, e) =>
        {
            if (DialogResult != true) CaptchaText = null;
        };
    }

    private void BuildUI()
    {
        var mainBorder = new Border
        {
            Background = Brushes.White,
            CornerRadius = new CornerRadius(12),
            Margin = new Thickness(15),
            Effect = new DropShadowEffect { BlurRadius = 15, ShadowDepth = 2, Opacity = 0.2, Color = Colors.Black }
        };

        var grid = new Grid { Margin = new Thickness(20) };
        grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // 标题栏
        grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // 图片
        grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // 刷新按钮
        grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // 输入框
        grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) }); // 按钮组

        // 标题栏 (可拖拽)
        var titleBar = new DockPanel { Background = Brushes.Transparent, Margin = new Thickness(0, 0, 0, 15) };
        titleBar.MouseLeftButtonDown += (s, e) => DragMove();
        var titleText = new TextBlock { Text = "安全验证", FontSize = 16, FontWeight = FontWeights.Bold, Foreground = new SolidColorBrush(Color.FromRgb(0, 120, 215)) };
        DockPanel.SetDock(titleText, Dock.Left);
        titleBar.Children.Add(titleText);
        Grid.SetRow(titleBar, 0);
        grid.Children.Add(titleBar);

        // 验证码图片
        _captchaImage = new Image { Width = 150, Height = 50, Stretch = Stretch.Uniform, Margin = new Thickness(0, 0, 0, 10), HorizontalAlignment = HorizontalAlignment.Center };
        Grid.SetRow(_captchaImage, 1);
        grid.Children.Add(_captchaImage);

        // 刷新按钮
        _refreshButton = CreateStyledButton("刷新验证码", false);
        _refreshButton.Width = 100; _refreshButton.Height = 26;
        _refreshButton.Margin = new Thickness(0, 0, 0, 15);
        _refreshButton.Click += async (s, e) => await RefreshCaptcha();
        Grid.SetRow(_refreshButton, 2);
        grid.Children.Add(_refreshButton);

        // 输入框
        _captchaTextBox = new TextBox
        {
            Height = 36, MaxLength = 10, FontSize = 16,
            VerticalContentAlignment = VerticalAlignment.Center,
            HorizontalContentAlignment = HorizontalAlignment.Center,
            Margin = new Thickness(30, 0, 30, 15),
            Style = null, // 清除默认样式，使用更干净的外观
            BorderBrush = new SolidColorBrush(Color.FromRgb(200, 200, 200))
        };
        Grid.SetRow(_captchaTextBox, 3);
        grid.Children.Add(_captchaTextBox);

        // 底部按钮组
        var btnPanel = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Bottom };
        
        _okButton = CreateStyledButton("确定", true);
        _okButton.Width = 90; _okButton.Height = 32; _okButton.Margin = new Thickness(5, 0, 5, 0);
        _okButton.Click += OkButton_Click;

        var cancelBtn = CreateStyledButton("取消", false);
        cancelBtn.Width = 90; cancelBtn.Height = 32; cancelBtn.Margin = new Thickness(5, 0, 5, 0);
        cancelBtn.Click += (s, e) => { CaptchaText = null; DialogResult = false; Close(); };

        btnPanel.Children.Add(_okButton);
        btnPanel.Children.Add(cancelBtn);
        Grid.SetRow(btnPanel, 4);
        grid.Children.Add(btnPanel);

        mainBorder.Child = grid;
        Content = mainBorder;
    }

    private Button CreateStyledButton(string text, bool isPrimary)
    {
        var btn = new Button { Content = text, Cursor = Cursors.Hand, BorderThickness = new Thickness(0) };
        btn.Background = isPrimary ? new SolidColorBrush(Color.FromRgb(0, 120, 215)) : new SolidColorBrush(Color.FromRgb(225, 225, 225));
        btn.Foreground = isPrimary ? Brushes.White : Brushes.Black;
        btn.FontWeight = isPrimary ? FontWeights.Bold : FontWeights.Normal;

        // 使用 ControlTemplate 实现圆角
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

        return btn;
    }

    private void SetCaptchaImage(string base64)
    {
        try
        {
            var imageBytes = Convert.FromBase64String(base64);
            using var ms = new MemoryStream(imageBytes);
            var bitmap = new BitmapImage();
            bitmap.BeginInit();
            bitmap.CacheOption = BitmapCacheOption.OnLoad;
            bitmap.StreamSource = ms;
            bitmap.EndInit();
            bitmap.Freeze();
            _captchaImage.Source = bitmap;
        }
        catch (Exception ex)
        {
            MessageBox.Show("验证码图片加载失败: " + ex.Message, "错误", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private async Task RefreshCaptcha()
    {
        _refreshButton.IsEnabled = false;
        _captchaTextBox.Clear();
        try
        {
            var newBase64 = await Task.Run(() => _onRefresh?.Invoke());
            if (!string.IsNullOrEmpty(newBase64)) SetCaptchaImage(newBase64);
            else MessageBox.Show("获取验证码失败，请稍后重试。", "提示", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
        catch (Exception ex) { MessageBox.Show("刷新出错: " + ex.Message, "错误", MessageBoxButton.OK, MessageBoxImage.Error); }
        finally { _refreshButton.IsEnabled = true; }
    }

    private void OkButton_Click(object sender, RoutedEventArgs e)
    {
        var input = _captchaTextBox.Text?.Trim();
        if (string.IsNullOrEmpty(input)) { MessageBox.Show("请输入验证码", "提示", MessageBoxButton.OK, MessageBoxImage.Warning); return; }
        CaptchaText = input;
        DialogResult = true;
        Close();
    }

    public static string Show(string initialBase64, Func<string> onRefresh)
    {
        string result = null;

        // 创建一个全新的、独立的 STA 线程专门用于显示窗口，彻底避开死锁
        var thread = new System.Threading.Thread(() =>
        {
            var dialog = new CaptchaDialog(initialBase64, onRefresh)
            {
                // 注意：跨线程不能设置 Owner=MainWindow，改用屏幕居中和置顶
                WindowStartupLocation = WindowStartupLocation.CenterScreen,
                Topmost = true 
            };
            
            if (dialog.ShowDialog() == true)
            {
                result = dialog.CaptchaText;
            }
            
            // 窗口关闭后，关闭该独立线程的调度器
            System.Windows.Threading.Dispatcher.CurrentDispatcher.InvokeShutdown();
        });

        thread.SetApartmentState(System.Threading.ApartmentState.STA); // 必须是 STA 才能跑 WPF 窗口
        thread.IsBackground = true;
        thread.Start();
        thread.Join(); // 阻塞当前的后台网络请求，直到用户输完验证码关掉窗口

        return result;
    }
}