using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Effects;
using Mcl.Core.Tools.Login;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Mcl.Core.Dotnetdetour.Dialogs.Login;

public class AddAccountDialog : Window
{
    private TextBox _aliasTextBox; // 账号名称设置
    private ComboBox _typeComboBox;
    private StackPanel _sauthPanel, _4399Panel, _phonePanel;
    private TextBox _sauthTextBox, _username4399Box, _password4399Box, _apiKeyBox, _phoneTextBox;
    private Button _fetchApiButton;
    private TextBlock _apiMessageBlock;
    private readonly string ApiKeySavePath = System.IO.Path.Combine(Environment.CurrentDirectory, "4399_apikey.txt");

    public AccountItem AddedAccount { get; private set; }

    public AddAccountDialog()
    {
        Title = "添加账号";
        Width = 420; Height = 560; // 保持 560 高度，内部启用滚动
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        ResizeMode = ResizeMode.NoResize; WindowStyle = WindowStyle.None;
        AllowsTransparency = true; Background = Brushes.Transparent;
        BuildUI();
    }

    private void BuildUI()
    {
        var themeBrush = new SolidColorBrush(Color.FromRgb(0, 120, 215));
        var mainBorder = new Border
        {
            Background = Brushes.White, CornerRadius = new CornerRadius(12), Margin = new Thickness(15),
            Effect = new DropShadowEffect { BlurRadius = 15, ShadowDepth = 2, Opacity = 0.2 }
        };

        var rootGrid = new Grid { Margin = new Thickness(20) };
        rootGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // 标题栏
        rootGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) }); // 滚动区 (Star确保占用剩余空间并激活滚动)
        rootGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // 底部按钮

        // 1. 标题栏 (修复重叠问题)
        var titlePanel = new DockPanel { Margin = new Thickness(0, 0, 0, 15), Background = Brushes.Transparent, LastChildFill = false };
        titlePanel.MouseLeftButtonDown += (s, e) => DragMove();
        
        var titleText = new TextBlock { Text = "添加新账号", FontSize = 18, FontWeight = FontWeights.Bold, Foreground = themeBrush, VerticalAlignment = VerticalAlignment.Center };
        DockPanel.SetDock(titleText, Dock.Left);
        titlePanel.Children.Add(titleText);

        var closeBtn = new Button { Content = "✕", Cursor = Cursors.Hand, Background = Brushes.Transparent, BorderThickness = new Thickness(0), Foreground = Brushes.Gray, FontSize = 16, VerticalAlignment = VerticalAlignment.Center };
        closeBtn.Click += (s, e) => Close();
        DockPanel.SetDock(closeBtn, Dock.Right);
        titlePanel.Children.Add(closeBtn);
        
        Grid.SetRow(titlePanel, 0); rootGrid.Children.Add(titlePanel);

        // 2. 包含全部内容的滚动查看器
        var scrollViewer = new ScrollViewer 
        { 
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto, 
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
            Margin = new Thickness(0, 0, 0, 15) // 底部保留间距，防止与按钮粘连
        };
        var scrollContent = new StackPanel { Margin = new Thickness(0, 0, 5, 0) }; // 右侧留点间距给滚动条

        // 账号名称 (别名)
        scrollContent.Children.Add(new TextBlock { Text = "账号名称 (可选, 留空自动生成):", Foreground = Brushes.Gray, Margin = new Thickness(0, 0, 0, 5) });
        _aliasTextBox = new TextBox { Height = 30, Margin = new Thickness(0, 0, 0, 15), VerticalContentAlignment = VerticalAlignment.Center };
        scrollContent.Children.Add(_aliasTextBox);

        // 类型选择
        scrollContent.Children.Add(new TextBlock { Text = "账号类型:", Foreground = Brushes.Gray, Margin = new Thickness(0, 0, 0, 5) });
        _typeComboBox = new ComboBox { Height = 32, FontSize = 14, Margin = new Thickness(0, 0, 0, 15), VerticalContentAlignment = VerticalAlignment.Center };
        _typeComboBox.Items.Add(new ComboBoxItem { Content = "1. SauthJson 凭证直接导入", Tag = AccountType.SauthJson });
        _typeComboBox.Items.Add(new ComboBoxItem { Content = "2. 4399 账号登录", Tag = AccountType.Netease4399 });
        _typeComboBox.Items.Add(new ComboBoxItem { Content = "3. 手机号快捷登录", Tag = AccountType.Phone });
        _typeComboBox.SelectedIndex = 0;
        _typeComboBox.SelectionChanged += OnTypeSelectionChanged;
        scrollContent.Children.Add(_typeComboBox);

        // 动态内容容器
        var dynamicGrid = new Grid();
        BuildSauthPanel(dynamicGrid);
        Build4399Panel(dynamicGrid);
        BuildPhonePanel(dynamicGrid);
        scrollContent.Children.Add(dynamicGrid);

        scrollViewer.Content = scrollContent;
        Grid.SetRow(scrollViewer, 1); rootGrid.Children.Add(scrollViewer);

        // 3. 底部按钮
        var btnPanel = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
        btnPanel.Children.Add(CreateButton("取消", Brushes.LightGray, Brushes.Black, (s, e) => Close()));
        btnPanel.Children.Add(CreateButton("保存账号", themeBrush, Brushes.White, SaveBtn_Click));
        Grid.SetRow(btnPanel, 2); rootGrid.Children.Add(btnPanel);

        mainBorder.Child = rootGrid;
        Content = mainBorder;
        UpdatePanelVisibility();
    }

    private void BuildSauthPanel(Grid parent)
    {
        _sauthPanel = new StackPanel { Visibility = Visibility.Collapsed };
        _sauthPanel.Children.Add(new TextBlock { Text = "SauthJson 内容:", Foreground = Brushes.Gray, Margin = new Thickness(0, 0, 0, 2) });
        
        // 增加 JSON 格式提示
        _sauthPanel.Children.Add(new TextBlock { 
            Text = "必须包含 sauth_json 字段，格式例如:\n{\"sauth_json\":\"...\"}", 
            Foreground = new SolidColorBrush(Color.FromRgb(217, 119, 6)), // 橘黄色警告
            FontSize = 12, 
            Margin = new Thickness(0, 0, 0, 5), 
            TextWrapping = TextWrapping.Wrap 
        });

        _sauthTextBox = new TextBox { Height = 140, TextWrapping = TextWrapping.Wrap, AcceptsReturn = true, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
        _sauthPanel.Children.Add(_sauthTextBox);
        parent.Children.Add(_sauthPanel);
    }

    private void Build4399Panel(Grid parent)
    {
        _4399Panel = new StackPanel { Visibility = Visibility.Collapsed };
        
        _4399Panel.Children.Add(new TextBlock { Text = "账号:", Foreground = Brushes.Gray, Margin = new Thickness(0, 0, 0, 5) });
        _username4399Box = new TextBox { Height = 30, Margin = new Thickness(0, 0, 0, 10), VerticalContentAlignment = VerticalAlignment.Center };
        _4399Panel.Children.Add(_username4399Box);
        
        _4399Panel.Children.Add(new TextBlock { Text = "密码:", Foreground = Brushes.Gray, Margin = new Thickness(0, 0, 0, 5) });
        _password4399Box = new TextBox { Height = 30, Margin = new Thickness(0, 0, 0, 15), VerticalContentAlignment = VerticalAlignment.Center };
        _4399Panel.Children.Add(_password4399Box);

        var apiBorder = new Border { BorderBrush = Brushes.LightGray, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(6), Padding = new Thickness(12) };
        var apiStack = new StackPanel();
        apiStack.Children.Add(new TextBlock { Text = "自动获取 4399 小号 (可选)", FontWeight = FontWeights.Bold, Margin = new Thickness(0, 0, 0, 5) });

        var linkText = new TextBlock { FontSize = 12, Margin = new Thickness(0, 0, 0, 10), TextWrapping = TextWrapping.Wrap };
        linkText.Inlines.Add("没有 API Key？前往 ");
        var hyperLink = new Hyperlink(new Run("https://4399.nekoinsi.de/profile")) { NavigateUri = new Uri("https://4399.nekoinsi.de/profile") };
        hyperLink.RequestNavigate += (s, e) => AltAccountApi.OpenUrl(e.Uri.AbsoluteUri);
        linkText.Inlines.Add(hyperLink);
        linkText.Inlines.Add(" 获取 (提醒: 仅供测试/小号用途)");
        apiStack.Children.Add(linkText);

        apiStack.Children.Add(new TextBlock { Text = "API Key:", FontSize = 12, Foreground = Brushes.Gray, Margin = new Thickness(0,0,0,3) });
        _apiKeyBox = new TextBox { Height = 30, Margin = new Thickness(0, 0, 0, 10), VerticalContentAlignment = VerticalAlignment.Center };
        
        if (System.IO.File.Exists(ApiKeySavePath))
        {
            try { _apiKeyBox.Text = System.IO.File.ReadAllText(ApiKeySavePath).Trim(); } catch { }
        }
        
        apiStack.Children.Add(_apiKeyBox);

        _fetchApiButton = CreateButton("一键获取并填充", new SolidColorBrush(Color.FromRgb(40, 167, 69)), Brushes.White, FetchApiBtn_Click);
        _fetchApiButton.Margin = new Thickness(0, 5, 0, 0); // 覆盖原有向右Margin，保证在StackPanel居中对齐
        _fetchApiButton.Width = 140; // 给定固定宽度，防止自适应切断
        _fetchApiButton.HorizontalAlignment = HorizontalAlignment.Left;
        apiStack.Children.Add(_fetchApiButton);

        _apiMessageBlock = new TextBlock { Foreground = Brushes.Red, FontSize = 12, Margin = new Thickness(0, 8, 0, 0), Visibility = Visibility.Collapsed, TextWrapping = TextWrapping.Wrap };
        apiStack.Children.Add(_apiMessageBlock);

        apiBorder.Child = apiStack;
        _4399Panel.Children.Add(apiBorder);
        parent.Children.Add(_4399Panel);
    }

    private void BuildPhonePanel(Grid parent)
    {
        _phonePanel = new StackPanel { Visibility = Visibility.Collapsed };
        _phonePanel.Children.Add(new TextBlock { Text = "手机号:", Foreground = Brushes.Gray, Margin = new Thickness(0, 0, 0, 5) });
        _phoneTextBox = new TextBox { Height = 30, MaxLength = 11, VerticalContentAlignment = VerticalAlignment.Center };
        _phoneTextBox.PreviewTextInput += (s, e) => e.Handled = !int.TryParse(e.Text, out _);
        _phonePanel.Children.Add(_phoneTextBox);
        _phonePanel.Children.Add(new TextBlock { Text = "添加后，登录时将自动发送验证码进行验证。", Foreground = Brushes.Gray, FontSize = 12, Margin = new Thickness(0, 10, 0, 0), TextWrapping = TextWrapping.Wrap });
        parent.Children.Add(_phonePanel);
    }

    private void OnTypeSelectionChanged(object sender, SelectionChangedEventArgs e) => UpdatePanelVisibility();

    private void UpdatePanelVisibility()
    {
        if (_sauthPanel == null) return;
        _sauthPanel.Visibility = _4399Panel.Visibility = _phonePanel.Visibility = Visibility.Collapsed;

        var selectedType = (AccountType)((ComboBoxItem)_typeComboBox.SelectedItem).Tag;
        if (selectedType == AccountType.SauthJson) _sauthPanel.Visibility = Visibility.Visible;
        else if (selectedType == AccountType.Netease4399) _4399Panel.Visibility = Visibility.Visible;
        else if (selectedType == AccountType.Phone) _phonePanel.Visibility = Visibility.Visible;
    }

    private async void FetchApiBtn_Click(object sender, RoutedEventArgs e)
    {
        var key = _apiKeyBox.Text?.Trim();
        if (string.IsNullOrEmpty(key)) { ShowApiMessage("请输入 API Key", true); return; }

        _fetchApiButton.IsEnabled = false;
        _fetchApiButton.Content = "获取中...";
        ShowApiMessage("正在请求 API...", false);

        var res = await AltAccountApi.FetchAltAccountAsync(key);

        if (res.Success)
        {
            _username4399Box.Text = res.Username;
            _password4399Box.Text = res.Password;
            ShowApiMessage("获取成功！已自动填充。", false, Brushes.Green);
            try { System.IO.File.WriteAllText(ApiKeySavePath, key); } catch { }
        }
        else ShowApiMessage($"获取失败: {res.ErrorMessage}", true);

        _fetchApiButton.IsEnabled = true;
        _fetchApiButton.Content = "一键获取并填充";
    }

    private void ShowApiMessage(string msg, bool isError, Brush color = null)
    {
        _apiMessageBlock.Text = msg;
        _apiMessageBlock.Foreground = color ?? (isError ? Brushes.Red : Brushes.Gray);
        _apiMessageBlock.Visibility = Visibility.Visible;
    }

    private void SaveBtn_Click(object sender, RoutedEventArgs e)
    {
        var selectedType = (AccountType)((ComboBoxItem)_typeComboBox.SelectedItem).Tag;
        var account = new AccountItem { Type = selectedType, Alias = _aliasTextBox.Text?.Trim() };

        if (selectedType == AccountType.SauthJson)
        {
            var json = _sauthTextBox.Text?.Trim();
            if (string.IsNullOrEmpty(json)) { MessageBox.Show("请输入 SauthJson", "提示"); return; }
            
            // ================= 新增校验逻辑 =================
            try
            {
                var parsedJson = JObject.Parse(json);
                if (parsedJson["sauth_json"] == null)
                {
                    MessageBox.Show("验证失败：您输入的 JSON 中不存在 'sauth_json' 字段，请检查内容是否完整。", "格式错误");
                    return;
                }
            }
            catch (JsonException)
            {
                MessageBox.Show("验证失败：输入的内容不是合法的 JSON 格式，请检查标点符号或括号是否正确。", "格式错误");
                return;
            }
            // ================================================

            account.Data = json;
        }
        else if (selectedType == AccountType.Netease4399)
        {
            var user = _username4399Box.Text?.Trim();
            var pass = _password4399Box.Text?.Trim();
            if (string.IsNullOrEmpty(user) || string.IsNullOrEmpty(pass)) { MessageBox.Show("请输入账号和密码", "提示"); return; }
            account.Username = user;
            account.Data = pass;
        }
        else if (selectedType == AccountType.Phone)
        {
            var phone = _phoneTextBox.Text?.Trim();
            if (string.IsNullOrEmpty(phone) || phone.Length < 11) { MessageBox.Show("请输入正确的手机号", "提示"); return; }
            account.Username = phone;
            account.Data = ""; 
        }

        AddedAccount = account;
        DialogResult = true;
        Close();
    }

    private Button CreateButton(string text, Brush bg, Brush fg, RoutedEventHandler onClick)
    {
        var btn = new Button { Content = text, Background = bg, Foreground = fg, Width = 100, Height = 32, Margin = new Thickness(10, 0, 0, 0), Cursor = Cursors.Hand, BorderThickness = new Thickness(0) };
        var template = new ControlTemplate(typeof(Button));
        var border = new FrameworkElementFactory(typeof(Border));
        border.SetValue(Border.CornerRadiusProperty, new CornerRadius(6));
        border.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Button.BackgroundProperty));
        var presenter = new FrameworkElementFactory(typeof(ContentPresenter));
        presenter.SetValue(HorizontalAlignmentProperty, HorizontalAlignment.Center);
        presenter.SetValue(VerticalAlignmentProperty, VerticalAlignment.Center);
        border.AppendChild(presenter);
        template.VisualTree = border;
        btn.Click += onClick;
        return btn;
    }
}

public static class WpfExtensions
{
    public static T Apply<T>(this T obj, Action<T> action) { action(obj); return obj; }
}