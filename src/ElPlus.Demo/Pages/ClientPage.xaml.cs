using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace ElPlus.Demo.Pages;

public partial class ClientPage : UserControl
{
    public ClientPage()
    {
        InitializeComponent();

        DemoSearch.Search += (_, text) => SearchResultText.Text = $"搜索结果：{text}";
        DemoSearch.Text = "文件";

        DemoList.ItemsSource = new[] { "会话：产品设计群", "会话：文件传输助手", "会话：前端小组" };
        var menu = new[]
        {
            new ElDropdownItem { Text = "置顶", Command = "pin" },
            new ElDropdownItem { Text = "标为未读", Command = "unread" },
            new ElDropdownItem { Text = "删除", Command = "delete", Divided = true },
        };
        ElContextMenu.SetItemsSource(DemoList, menu);
        ElContextMenu.SetCommand(DemoList, new RelayCommand(p =>
        {
            if (p is ElContextMenuClickArgs args)
            {
                SearchResultText.Text = $"菜单动作：{args.Command} / {args.Parameter}";
            }
        }));

        DemoPalette.ItemsSource = new[]
        {
            new ElCommandPaletteItem { Title = "打开设置", Description = "跳转到设置页面", Shortcut = "Ctrl+,", Group = "应用" },
            new ElCommandPaletteItem { Title = "新建会话", Description = "创建一个新的会话", Shortcut = "Ctrl+N", Group = "会话" },
            new ElCommandPaletteItem { Title = "搜索文件", Description = "在当前项目中搜索", Shortcut = "Ctrl+P", Group = "会话" },
            new ElCommandPaletteItem { Title = "切换主题", Description = "浅色 / 深色主题", Group = "外观" },
        };
        DemoPalette.Executed += (_, e) => SearchResultText.Text = $"命令：{e.Item.Title}（最近 {DemoPalette.RecentItems.Count} 项）";

        DemoNotice.Add(new ElNotificationItem { Title = "构建完成", Message = "ElPlus.sln 构建通过", Time = "刚刚" });
        DemoNotice.Add(new ElNotificationItem { Title = "测试通过", Message = "新增组件测试已通过", Time = "1 分钟前" });

        DemoCropper.Source = CreateSampleBitmap();
        DemoCropper.CropRect = new Int32Rect(20, 15, 120, 80);
    }

    private void OnToolbarNew(object sender, RoutedEventArgs e)
    {
        ClientStatusText.Text = "工具栏：新建会话";
    }

    private void OnToolbarRefresh(object sender, RoutedEventArgs e)
    {
        ClientStatusText.Text = $"工具栏：已刷新列表（{DateTime.Now:HH:mm:ss}）";
        SearchResultText.Text = "列表已刷新";
    }

    private void OnToggleSidePanel(object sender, RoutedEventArgs e)
    {
        DemoSidePanel.IsOpen = !DemoSidePanel.IsOpen;
        ClientStatusText.Text = DemoSidePanel.IsOpen ? "侧栏面板已展开" : "侧栏面板已收起";
    }

    private void OnSidePanelClosed(object sender, RoutedEventArgs e)
    {
        ClientStatusText.Text = "侧栏面板已关闭";
    }

    private void OnOpenPalette(object sender, RoutedEventArgs e) => DemoPalette.Open();

    private void OnAddNotice(object sender, RoutedEventArgs e) =>
        DemoNotice.Add(new ElNotificationItem { Title = "新通知", Message = "这是一条演示通知", Time = DateTime.Now.ToString("HH:mm:ss") });

    private void OnReadNotice(object sender, RoutedEventArgs e) => DemoNotice.MarkAllRead();

    private void OnClearNotice(object sender, RoutedEventArgs e) => DemoNotice.Clear();

    private void OnCrop(object sender, RoutedEventArgs e)
    {
        var bmp = DemoCropper.Crop();
        CropResultText.Text = bmp == null ? "裁剪结果：无" : $"裁剪结果：{bmp.PixelWidth}x{bmp.PixelHeight}";
    }

    private static BitmapSource CreateSampleBitmap()
    {
        var dv = new DrawingVisual();
        using (var dc = dv.RenderOpen())
        {
            dc.DrawRectangle(new SolidColorBrush(Color.FromRgb(240, 242, 245)), null, new Rect(0, 0, 200, 120));
            dc.DrawRectangle(new SolidColorBrush(Color.FromRgb(64, 158, 255)), null, new Rect(20, 15, 120, 80));
            dc.DrawEllipse(new SolidColorBrush(Color.FromRgb(103, 194, 58)), null, new Point(130, 65), 28, 28);
        }
        var bmp = new RenderTargetBitmap(200, 120, 96, 96, PixelFormats.Pbgra32);
        bmp.Render(dv);
        bmp.Freeze();
        return bmp;
    }

    private sealed class RelayCommand : System.Windows.Input.ICommand
    {
        private readonly Action<object?> _execute;
        public RelayCommand(Action<object?> execute) => _execute = execute;
        public event EventHandler? CanExecuteChanged { add { } remove { } }
        public bool CanExecute(object? parameter) => true;
        public void Execute(object? parameter) => _execute(parameter);
    }
}
