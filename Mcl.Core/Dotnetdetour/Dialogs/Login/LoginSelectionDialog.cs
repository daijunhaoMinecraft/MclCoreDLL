using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Effects;
using Mcl.Core.Dotnetdetour.Modules;

namespace Mcl.Core.Dotnetdetour.Dialogs.Login;

public class LoginSelectionDialog : Window
{
    public BetterLogin.LoginSelectionOption? SelectedOption { get; private set; }

    private LoginSelectionDialog(string message, string title)
    {
        // 1. 窗口基础设置
        Title = title;
        Width = 380;
        Height = 220;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        ResizeMode = ResizeMode.NoResize;
        ShowInTaskbar = false;
        WindowStyle = WindowStyle.None;
        AllowsTransparency = true;
        Background = Brushes.Transparent;

        // 2. 构建 UI
        BuildUI(message, title);
    }

    private void BuildUI(string message, string title)
    {
        var mainBorder = new Border
        {
            Background = Brushes.White,
            CornerRadius = new CornerRadius(12),
            Margin = new Thickness(15),
            Effect = new DropShadowEffect { BlurRadius = 15, ShadowDepth = 2, Opacity = 0.2, Color = Colors.Black }
        };

        var grid = new Grid { Margin = new Thickness(20) };
        grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // 标题
        grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) }); // 消息区
        grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // 按钮组

        // 拖拽标题栏
        var titleText = new TextBlock { Text = title, FontSize = 16, FontWeight = FontWeights.Bold, Foreground = new SolidColorBrush(Color.FromRgb(50, 50, 50)), Margin = new Thickness(0, 0, 0, 15) };
        titleText.MouseLeftButtonDown += (s, e) => DragMove();
        Grid.SetRow(titleText, 0);
        grid.Children.Add(titleText);

        // 消息与图标
        var msgPanel = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        
        var iconBorder = new Border { Width = 40, Height = 40, CornerRadius = new CornerRadius(20), Background = new SolidColorBrush(Color.FromRgb(230, 240, 255)), Margin = new Thickness(0, 0, 15, 0) };
        var iconText = new TextBlock { Text = "?", FontSize = 24, FontWeight = FontWeights.Bold, Foreground = new SolidColorBrush(Color.FromRgb(0, 120, 215)), HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
        iconBorder.Child = iconText;

        var msgText = new TextBlock { Text = message, TextWrapping = TextWrapping.Wrap, FontSize = 14, VerticalAlignment = VerticalAlignment.Center, Foreground = Brushes.DarkGray, MaxWidth = 240 };
        
        msgPanel.Children.Add(iconBorder);
        msgPanel.Children.Add(msgText);
        Grid.SetRow(msgPanel, 1);
        grid.Children.Add(msgPanel);

        // 按钮组
        var btnPanel = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 15, 0, 0) };
        
        var originalBtn = CreateStyledButton("原号登录", true);
        originalBtn.Click += (s, e) => { SelectedOption = BetterLogin.LoginSelectionOption.OriginalAccount; DialogResult = true; Close(); };
        
        var customBtn = CreateStyledButton("自定义登录", false);
        customBtn.Click += (s, e) => { SelectedOption = BetterLogin.LoginSelectionOption.CustomLogin; DialogResult = true; Close(); };

        btnPanel.Children.Add(originalBtn);
        btnPanel.Children.Add(customBtn);
        Grid.SetRow(btnPanel, 2);
        grid.Children.Add(btnPanel);

        mainBorder.Child = grid;
        Content = mainBorder;
    }

    private Button CreateStyledButton(string text, bool isPrimary)
    {
        var btn = new Button { Content = text, Width = 110, Height = 34, Margin = new Thickness(10, 0, 0, 0), Cursor = Cursors.Hand, BorderThickness = new Thickness(0) };
        btn.Background = isPrimary ? new SolidColorBrush(Color.FromRgb(0, 120, 215)) : new SolidColorBrush(Color.FromRgb(230, 230, 230));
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

    public static BetterLogin.LoginSelectionOption? Show(string message, string title)
    {
        var dialog = new LoginSelectionDialog(message, title) { Owner = Application.Current?.MainWindow };
        return dialog.ShowDialog() == true ? dialog.SelectedOption : null;
    }
}