using System;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Effects;
using Mcl.Core.Tools.Login;

namespace Mcl.Core.Dotnetdetour.Dialogs.Login;

public class PhoneVerifyDialog : Window
{
    private readonly string _phoneNumber;
    private readonly SmsResult _smsResult;

    // UI 控制件引用
    private StackPanel _normalPanel, _upstreamPanel;
    private TextBox _codeTextBox;
    private TextBlock _errorTextBlock, _progressTextBlock;
    private Button _verifyButton, _retryButton;

    public string Ticket { get; private set; }

    public PhoneVerifyDialog(string phoneNumber, SmsResult smsResult)
    {
        _phoneNumber = phoneNumber;
        _smsResult = smsResult;
        
        Width = 460;
        Height = 360;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        ResizeMode = ResizeMode.NoResize;
        WindowStyle = WindowStyle.None;
        AllowsTransparency = true;
        Background = Brushes.Transparent;

        BuildUI();
        SetupUIMode();
    }

    private void BuildUI()
    {
        var themeColor = Color.FromRgb(0, 120, 215);
        var themeBrush = new SolidColorBrush(themeColor);
        
        var mainBorder = new Border
        {
            Background = new SolidColorBrush(Color.FromRgb(245, 245, 245)),
            CornerRadius = new CornerRadius(12),
            Margin = new Thickness(15),
            Effect = new DropShadowEffect { BlurRadius = 15, ShadowDepth = 2, Opacity = 0.2, Color = Colors.Black }
        };

        var grid = new Grid { Margin = new Thickness(25) };
        for (int i = 0; i < 7; i++) grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) }); // 弹簧
        grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // 按钮

        // 0. 标题栏
        var titlePanel = new DockPanel { Margin = new Thickness(0, 0, 0, 15), Background = Brushes.Transparent };
        titlePanel.MouseLeftButtonDown += (s, e) => DragMove();
        
        var titleText = new TextBlock { Text = _smsResult.Status == SmsStatus.UpstreamRequired ? "需要上行短信验证" : "请输入短信验证码", FontSize = 18, FontWeight = FontWeights.Bold, Foreground = themeBrush, VerticalAlignment = VerticalAlignment.Center };
        var closeBtn = new Button { Content = "✕", FontSize = 16, Foreground = Brushes.Gray, Background = Brushes.Transparent, BorderThickness = new Thickness(0), Cursor = Cursors.Hand, HorizontalAlignment = HorizontalAlignment.Right };
        closeBtn.Click += (s, e) => { DialogResult = false; Close(); };
        
        DockPanel.SetDock(titleText, Dock.Left);
        titlePanel.Children.Add(closeBtn); // Dock Right
        titlePanel.Children.Add(titleText);
        Grid.SetRow(titlePanel, 0); grid.Children.Add(titlePanel);

        // 1. 手机号显示
        var phonePanel = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 15) };
        phonePanel.Children.Add(new TextBlock { Text = "手机号: ", Foreground = Brushes.Gray, FontSize = 14 });
        phonePanel.Children.Add(new TextBlock { Text = _phoneNumber, Foreground = Brushes.Black, FontSize = 14, FontWeight = FontWeights.Bold });
        Grid.SetRow(phonePanel, 1); grid.Children.Add(phonePanel);

        // 2. 正常短信面板
        _normalPanel = new StackPanel { Visibility = Visibility.Collapsed, Margin = new Thickness(0, 0, 0, 15) };
        _normalPanel.Children.Add(new TextBlock { Text = "验证码已发送至您的手机，请在下方输入:", FontSize = 13, Foreground = Brushes.Gray, Margin = new Thickness(0, 0, 0, 8) });
        _codeTextBox = new TextBox { FontSize = 20, TextAlignment = TextAlignment.Center, MaxLength = 10, Height = 40, Style = null, BorderBrush = Brushes.LightGray };
        _codeTextBox.PreviewTextInput += (s, e) => e.Handled = !int.TryParse(e.Text, out _);
        _normalPanel.Children.Add(_codeTextBox);
        Grid.SetRow(_normalPanel, 2); grid.Children.Add(_normalPanel);

        // 3. 上行短信面板
        _upstreamPanel = new StackPanel { Visibility = Visibility.Collapsed, Margin = new Thickness(0, 0, 0, 15) };
        _upstreamPanel.Children.Add(new TextBlock { Text = "触发上行短信验证", FontSize = 14, FontWeight = FontWeights.Bold, Foreground = new SolidColorBrush(Color.FromRgb(180, 100, 0)), Margin = new Thickness(0, 0, 0, 8) });
        
        var upInstructions = new TextBlock { FontSize = 13, Foreground = Brushes.DarkGray, TextWrapping = TextWrapping.Wrap };
        upInstructions.Inlines.Add("请使用手机 ");
        upInstructions.Inlines.Add(new Run(_phoneNumber) { FontWeight = FontWeights.Bold, Foreground = Brushes.Black });
        upInstructions.Inlines.Add(" 发送短信：\n\n内容: ");
        upInstructions.Inlines.Add(new Run(_smsResult.UpstreamContent ?? "") { FontWeight = FontWeights.Bold, Foreground = Brushes.Black });
        upInstructions.Inlines.Add("\n发送至: ");
        upInstructions.Inlines.Add(new Run(_smsResult.UpstreamNumber ?? "") { FontWeight = FontWeights.Bold, Foreground = Brushes.Black });
        upInstructions.Inlines.Add("\n\n发送完成后，请点击下方按钮检查验证状态。");
        _upstreamPanel.Children.Add(upInstructions);
        Grid.SetRow(_upstreamPanel, 3); grid.Children.Add(_upstreamPanel);

        // 4. 错误 & 进度信息
        _errorTextBlock = new TextBlock { Foreground = new SolidColorBrush(Color.FromRgb(209, 52, 56)), FontSize = 12, TextWrapping = TextWrapping.Wrap, Visibility = Visibility.Collapsed, Margin = new Thickness(0, 0, 0, 10) };
        Grid.SetRow(_errorTextBlock, 4); grid.Children.Add(_errorTextBlock);
        
        _progressTextBlock = new TextBlock { Text = "处理中，请稍候...", Foreground = themeBrush, FontSize = 12, Visibility = Visibility.Collapsed, Margin = new Thickness(0, 0, 0, 10) };
        Grid.SetRow(_progressTextBlock, 5); grid.Children.Add(_progressTextBlock);

        // 5. 底部按钮
        var btnPanel = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Bottom };
        
        _retryButton = CreateStyledButton("重新发送", false);
        _retryButton.Click += RetryButton_Click;

        var cancelBtn = CreateStyledButton("取消", false);
        cancelBtn.Click += (s, e) => { DialogResult = false; Close(); };

        _verifyButton = CreateStyledButton("验证", true);
        _verifyButton.Click += VerifyButton_Click;

        btnPanel.Children.Add(_retryButton);
        btnPanel.Children.Add(cancelBtn);
        btnPanel.Children.Add(_verifyButton);
        Grid.SetRow(btnPanel, 8); grid.Children.Add(btnPanel);

        mainBorder.Child = grid;
        Content = mainBorder;
    }

    private Button CreateStyledButton(string text, bool isPrimary)
    {
        var btn = new Button { Content = text, Width = 95, Height = 34, Margin = new Thickness(10, 0, 0, 0), Cursor = Cursors.Hand, BorderThickness = new Thickness(0) };
        btn.Background = isPrimary ? new SolidColorBrush(Color.FromRgb(0, 120, 215)) : new SolidColorBrush(Color.FromRgb(210, 210, 210));
        btn.Foreground = isPrimary ? Brushes.White : Brushes.Black;
        btn.FontWeight = isPrimary ? FontWeights.Bold : FontWeights.Normal;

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

    private void SetupUIMode()
    {
        if (_smsResult.Status == SmsStatus.UpstreamRequired)
        {
            _normalPanel.Visibility = Visibility.Collapsed;
            _upstreamPanel.Visibility = Visibility.Visible;
            _verifyButton.Content = "检查状态";
            _retryButton.Visibility = Visibility.Collapsed;
        }
        else
        {
            _normalPanel.Visibility = Visibility.Visible;
            _upstreamPanel.Visibility = Visibility.Collapsed;
            _verifyButton.Content = "验证";
            _retryButton.Visibility = Visibility.Visible;
        }
    }

    private async void VerifyButton_Click(object sender, RoutedEventArgs e)
    {
        _errorTextBlock.Visibility = Visibility.Collapsed;
        _verifyButton.IsEnabled = false;
        _progressTextBlock.Visibility = Visibility.Visible;

        var code = "";
        if (_smsResult.Status != SmsStatus.UpstreamRequired)
        {
            code = _codeTextBox.Text?.Trim();
            if (string.IsNullOrEmpty(code))
            {
                ShowError("请输入验证码");
                ResetButtonState();
                return;
            }
        }

        try
        {
            var upContent = _smsResult.Status == SmsStatus.UpstreamRequired ? (_smsResult.UpstreamContent ?? "") : "";
            var result = await Task.Run(() => MpayPhoneLogin.VerifySms(_phoneNumber, code, upContent));

            if (result.Success)
            {
                Ticket = result.Ticket;
                Console.WriteLine("[MpayPhone] 验证成功!");
                DialogResult = true;
                Close();
            }
            else
            {
                ShowError($"验证失败: {result.ErrorMessage}\n请重试或点击取消");
                _codeTextBox.Focus(); _codeTextBox.SelectAll();
            }
        }
        catch (Exception ex) { ShowError($"发生错误: {ex.Message}"); }
        finally { ResetButtonState(); }
    }

    private void ResetButtonState()
    {
        _verifyButton.IsEnabled = true;
        _progressTextBlock.Visibility = Visibility.Collapsed;
    }

    private async void RetryButton_Click(object sender, RoutedEventArgs e)
    {
        _errorTextBlock.Visibility = Visibility.Collapsed;
        _retryButton.IsEnabled = false;
        _retryButton.Content = "发送中...";
        _progressTextBlock.Visibility = Visibility.Visible;

        try
        {
            var result = await Task.Run(() => MpayPhoneLogin.SendSms(_phoneNumber));
            if (result.Status == SmsStatus.Success) Console.WriteLine("[MpayPhone] 验证码已重新发送");
            else ShowError($"重新发送失败: {result.ErrorMessage}");
        }
        catch (Exception ex) { ShowError($"重新发送异常: {ex.Message}"); }
        finally
        {
            _retryButton.IsEnabled = true;
            _retryButton.Content = "重新发送";
            _progressTextBlock.Visibility = Visibility.Collapsed;
        }
    }

    private void ShowError(string message)
    {
        _errorTextBlock.Text = message;
        _errorTextBlock.Visibility = Visibility.Visible;
    }
}