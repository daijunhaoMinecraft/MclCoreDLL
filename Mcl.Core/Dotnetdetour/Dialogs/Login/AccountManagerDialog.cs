using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Effects;
using Mcl.Core.Tools.Login;

namespace Mcl.Core.Dotnetdetour.Dialogs.Login;

public class AccountManagerDialog : Window
{
    private ListBox _accountList;
    public AccountItem SelectedLoginAccount { get; private set; }

    public AccountManagerDialog()
    {
        Title = "账号管理器";
        Width = 500; Height = 400;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        ResizeMode = ResizeMode.NoResize; WindowStyle = WindowStyle.None;
        AllowsTransparency = true; Background = Brushes.Transparent;
        BuildUI();
        RefreshList();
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
        rootGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); 
        rootGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) }); 
        rootGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); 

        var titlePanel = new DockPanel { Margin = new Thickness(0, 0, 0, 15), Background = Brushes.Transparent };
        titlePanel.MouseLeftButtonDown += (s, e) => DragMove();
        titlePanel.Children.Add(new Button { Content = "✕", Cursor = Cursors.Hand, Background = Brushes.Transparent, BorderThickness = new Thickness(0), HorizontalAlignment = HorizontalAlignment.Right, FontSize = 16 }.Apply(b => b.Click += (s,e) => Close()));
        titlePanel.Children.Add(new TextBlock { Text = "多账号管理器", FontSize = 18, FontWeight = FontWeights.Bold, Foreground = themeBrush });
        Grid.SetRow(titlePanel, 0); rootGrid.Children.Add(titlePanel);

        _accountList = new ListBox 
        { 
            BorderThickness = new Thickness(1), BorderBrush = Brushes.LightGray,
            ItemTemplate = CreateListItemTemplate(),
            HorizontalContentAlignment = HorizontalAlignment.Stretch
        };
        // 添加鼠标双击事件
        _accountList.MouseDoubleClick += (s, e) => {
            if (_accountList.SelectedItem is AccountItem item)
            {
                SelectedLoginAccount = item;
                DialogResult = true;
                Close();
            }
        };
        Grid.SetRow(_accountList, 1); rootGrid.Children.Add(_accountList);

        var btnPanel = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 15, 0, 0) };
        btnPanel.Children.Add(CreateButton("添加账号", new SolidColorBrush(Color.FromRgb(40, 167, 69)), Brushes.White, (s, e) => 
        {
            var addDialog = new AddAccountDialog { Owner = this };
            if (addDialog.ShowDialog() == true && addDialog.AddedAccount != null)
            {
                AccountManager.AddOrUpdateAccount(addDialog.AddedAccount);
                RefreshList();
            }
        }));
        
        btnPanel.Children.Add(CreateButton("删除选中", Brushes.DarkGray, Brushes.White, (s, e) => 
        {
            if (_accountList.SelectedItem is AccountItem item)
            {
                AccountManager.RemoveAccount(item);
                RefreshList();
            }
        }));

        btnPanel.Children.Add(CreateButton("立即登录", themeBrush, Brushes.White, (s, e) => 
        {
            if (_accountList.SelectedItem is AccountItem item)
            {
                SelectedLoginAccount = item;
                DialogResult = true;
                Close();
            }
            else MessageBox.Show("请先选择一个账号", "提示");
        }));

        Grid.SetRow(btnPanel, 2); rootGrid.Children.Add(btnPanel);
        mainBorder.Child = rootGrid;
        Content = mainBorder;
    }

    private void RefreshList()
    {
        _accountList.ItemsSource = null;
        _accountList.ItemsSource = AccountManager.Accounts;
    }

    private DataTemplate CreateListItemTemplate()
    {
        var template = new DataTemplate(typeof(AccountItem));
        var border = new FrameworkElementFactory(typeof(Border));
        border.SetValue(Border.PaddingProperty, new Thickness(10));
        border.SetValue(Border.BorderBrushProperty, Brushes.LightGray);
        border.SetValue(Border.BorderThicknessProperty, new Thickness(0, 0, 0, 1));
        var stack = new FrameworkElementFactory(typeof(StackPanel));
        
        var nameTxt = new FrameworkElementFactory(typeof(TextBlock));
        nameTxt.SetBinding(TextBlock.TextProperty, new Binding("DisplayName"));
        nameTxt.SetValue(TextBlock.FontWeightProperty, FontWeights.Bold);
        nameTxt.SetValue(TextBlock.FontSizeProperty, 14.0);
        stack.AppendChild(nameTxt);

        var detailTxt = new FrameworkElementFactory(typeof(TextBlock));
        detailTxt.SetBinding(TextBlock.TextProperty, new Binding("DetailText"));
        detailTxt.SetValue(TextBlock.ForegroundProperty, Brushes.Gray);
        detailTxt.SetValue(TextBlock.FontSizeProperty, 12.0);
        detailTxt.SetValue(TextBlock.MarginProperty, new Thickness(0, 2, 0, 0));
        stack.AppendChild(detailTxt);

        var infoStack = new FrameworkElementFactory(typeof(StackPanel));
        infoStack.SetValue(StackPanel.OrientationProperty, Orientation.Horizontal);
        infoStack.SetValue(StackPanel.MarginProperty, new Thickness(0, 5, 0, 0));

        var typeTxt = new FrameworkElementFactory(typeof(TextBlock));
        typeTxt.SetBinding(TextBlock.TextProperty, new Binding("TypeText"));
        typeTxt.SetValue(TextBlock.ForegroundProperty, new SolidColorBrush(Color.FromRgb(0, 120, 215)));
        typeTxt.SetValue(TextBlock.FontSizeProperty, 12.0);
        typeTxt.SetValue(TextBlock.MarginProperty, new Thickness(0, 0, 15, 0));
        infoStack.AppendChild(typeTxt);

        var timeTxt = new FrameworkElementFactory(typeof(TextBlock));
        timeTxt.SetBinding(TextBlock.TextProperty, new Binding("LastUsedText") { StringFormat = "上次使用: {0}" });
        timeTxt.SetValue(TextBlock.ForegroundProperty, Brushes.Gray);
        timeTxt.SetValue(TextBlock.FontSizeProperty, 12.0);
        infoStack.AppendChild(timeTxt);

        stack.AppendChild(infoStack);
        border.AppendChild(stack);
        template.VisualTree = border;
        return template;
    }

    private Button CreateButton(string text, Brush bg, Brush fg, RoutedEventHandler onClick)
    {
        var btn = new Button { Content = text, Background = bg, Foreground = fg, Width = 90, Height = 32, Margin = new Thickness(10, 0, 0, 0), Cursor = Cursors.Hand, BorderThickness = new Thickness(0) };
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