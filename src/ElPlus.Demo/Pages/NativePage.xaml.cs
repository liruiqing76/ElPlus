using System.Windows;
using System.Windows.Controls;

namespace ElPlus.Demo.Pages;

public partial class NativePage : UserControl
{
    private ElWindow? _demoWindow;

    public NativePage()
    {
        InitializeComponent();
    }

    private void OnOpenWindowClick(object sender, RoutedEventArgs e)
    {
        _demoWindow?.Close();
        var owner = Window.GetWindow(this);
        _demoWindow = ElWindowService.Create(new ElWindowOptions
        {
            Title = "ElWindow · 独立窗口",
            Width = 420,
            Height = 260,
            Owner = owner,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            Size = ElSize.Default,
        });
        _demoWindow.Content = BuildWindowContent("这是一个独立的 WPF 顶层窗口，不经过 OverlayManager。", _demoWindow, modal: false);
        _demoWindow.Show();
        WindowStatus.Text = "已打开普通窗口（独立 HWND）";
    }

    private void OnOpenDialogClick(object sender, RoutedEventArgs e)
    {
        var owner = Window.GetWindow(this);
        var dialog = ElWindowService.Create(new ElWindowOptions
        {
            Title = "ElWindow · 模态窗口",
            Width = 360,
            Height = 200,
            Owner = owner,
            ShowInTaskbar = false,
            ResizeMode = ResizeMode.NoResize,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
        });
        dialog.Content = BuildWindowContent("这是模态窗口：关闭前父窗口不可交互。", dialog, modal: true);
        var result = dialog.ShowDialog();
        WindowStatus.Text = result == true ? "模态窗口返回 true" : "模态窗口已关闭";
    }

    private static FrameworkElement BuildWindowContent(string message, ElWindow window, bool modal)
    {
        var panel = new StackPanel { Margin = new Thickness(20) };
        panel.Children.Add(new TextBlock
        {
            Text = message,
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(0, 0, 0, 18),
        });

        var close = new ElButton
        {
            Content = "关闭窗口",
            Type = ElButtonType.Primary,
            HorizontalAlignment = HorizontalAlignment.Right,
        };
        close.Click += (_, _) =>
        {
            if (modal)
            {
                window.DialogResult = true;
            }
            else
            {
                window.Close();
            }
        };
        panel.Children.Add(close);
        return panel;
    }

    private void OnSystemInfoClick(object sender, RoutedEventArgs e)
    {
        var result = ElSystemMessage.Show("操作已完成。", "ElPlus 系统消息", ElSystemMessageIcon.Information, ElSystemMessageButtons.Ok, Window.GetWindow(this));
        MessageStatus.Text = $"系统消息返回：{result}";
    }

    private void OnSystemWarningClick(object sender, RoutedEventArgs e)
    {
        var result = ElSystemMessage.Show("当前配置可能不完整，是否继续？", "ElPlus 系统消息", ElSystemMessageIcon.Warning, ElSystemMessageButtons.OkCancel, Window.GetWindow(this));
        MessageStatus.Text = $"系统消息返回：{result}";
    }

    private void OnSystemErrorClick(object sender, RoutedEventArgs e)
    {
        var result = ElSystemMessage.Show("操作失败，请检查输入后重试。", "ElPlus 系统消息", ElSystemMessageIcon.Error, ElSystemMessageButtons.RetryCancel, Window.GetWindow(this));
        MessageStatus.Text = $"系统消息返回：{result}";
    }

    private void OnSystemConfirmClick(object sender, RoutedEventArgs e)
    {
        var result = ElSystemMessage.Show("确定要执行此操作吗？", "ElPlus 系统消息", ElSystemMessageIcon.Question, ElSystemMessageButtons.YesNo, Window.GetWindow(this));
        MessageStatus.Text = $"系统消息返回：{result}";
    }

    private void OnNotifyClick(object sender, RoutedEventArgs e)
    {
        ElSystemNotification.Show(
            "这是一条 Windows 系统通知（任务栏托盘气泡 / 通知中心）。",
            "ElPlus",
            ElSystemNotificationIcon.Information,
            TimeSpan.FromSeconds(5));
        NotifyStatus.Text = "已发送系统通知（点击或超时后自动关闭）";
    }

    private void OnDismissNotifyClick(object sender, RoutedEventArgs e)
    {
        ElSystemNotification.Dismiss();
        NotifyStatus.Text = "已关闭系统通知";
    }
}
