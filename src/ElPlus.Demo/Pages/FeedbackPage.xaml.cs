using System.Windows;
using System.Windows.Controls;

namespace ElPlus.Demo.Pages;

public partial class FeedbackPage : UserControl
{
    public FeedbackPage()
    {
        InitializeComponent();
        DemoDropdown.ItemsSource = new List<ElDropdownItem>
        {
            new() { Text = "新建项目", Command = "create", Icon = ElPlus.Icons.ElIcons.Document },
            new() { Text = "编辑详情", Command = "edit", Icon = ElPlus.Icons.ElIcons.Edit },
            new() { Text = "复制链接", Command = "copy", Divided = true, Icon = ElPlus.Icons.ElIcons.CopyDocument },
            new() { Text = "删除（不可用）", Command = "delete", Disabled = true, Icon = ElPlus.Icons.ElIcons.Delete },
        };
    }

    // ── 截图脚本驱动 ─────────────────────────────────────────────

    /// <summary>展示 Tooltip 打开态（截图脚本使用）。</summary>
    public void ShowTooltipDemo() => DemoTooltip.IsOpen = true;

    /// <summary>展示 Popover 打开态（截图脚本使用）。</summary>
    public void ShowPopoverDemo() => DemoPopover.IsOpen = true;

    /// <summary>展示 Dropdown 展开态（截图脚本使用）。</summary>
    public void ShowDropdownDemo() => DemoDropdown.IsOpen = true;

    /// <summary>展示 Dialog 打开态（截图脚本使用）。</summary>
    public void OpenDialogDemo() => DemoDialog.IsOpen = true;

    /// <summary>展示 Drawer 打开态（截图脚本使用）。</summary>
    public void OpenDrawerDemo() => DemoDrawer.IsOpen = true;

    /// <summary>展示 MessageBox 确认框（截图脚本使用）。</summary>
    public void ShowMessageBoxDemo()
    {
        var window = Window.GetWindow(this);
        if (window is not null)
        {
            _ = ElMessageBox.ConfirmAsync("确定要删除这条记录吗？此操作不可撤销。", "确认删除", new ElMessageBoxOptions
            {
                Owner = window,
                Type = ElMessageType.Warning,
            });
        }
    }

    /// <summary>展示 Message 成功提示（截图脚本使用）。</summary>
    public void ShowMessageDemo()
    {
        var window = Window.GetWindow(this);
        if (window is not null)
        {
            ElMessage.Show(new ElMessageOptions
            {
                Text = "保存成功",
                Type = ElMessageType.Success,
                Duration = 0,
                ShowClose = true,
                Owner = window,
            });
        }
    }

    /// <summary>展示 Notification 成功通知（截图脚本使用）。</summary>
    public void ShowNotificationDemo()
    {
        var window = Window.GetWindow(this);
        if (window is not null)
        {
            ElNotification.Show(new ElNotificationOptions
            {
                Title = "提交成功",
                Message = "数据已同步到服务器，可在通知中心查看详情。",
                Type = ElMessageType.Success,
                Duration = 0,
                Owner = window,
            });
        }
    }

    /// <summary>展示元素级 Loading（截图脚本使用）。</summary>
    public void ShowLoadingDemo() => ElLoading.SetIsLoading(LoadingTarget, true);

    /// <summary>重置所有演示浮层与反馈（截图脚本在每步之间调用）。</summary>
    public void ResetDemos()
    {
        DemoTooltip.IsOpen = false;
        DemoPopover.IsOpen = false;
        DemoDropdown.IsOpen = false;
        DemoDialog.IsOpen = false;
        DemoDrawer.IsOpen = false;
        ElLoading.SetIsLoading(LoadingTarget, false);
        ElLoading.Hide();
        ElMessage.CloseAll();
        ElNotification.CloseAll();
        if (Window.GetWindow(this) is { } window)
        {
            OverlayManager.CloseAll(window);
        }
    }

    // ── 交互事件 ─────────────────────────────────────────────────

    private void OnDropdownCommand(object? sender, ElDropdownCommandEventArgs e)
    {
        DropdownText.Text = $"Command = \"{e.Command}\"（{e.Text}）";
    }

    private void OnOpenDialog(object sender, RoutedEventArgs e) => DemoDialog.IsOpen = true;

    private void OnCloseDialog(object sender, RoutedEventArgs e) => DemoDialog.IsOpen = false;

    private void OnOpenDrawer(object sender, RoutedEventArgs e) => DemoDrawer.IsOpen = true;

    private void OnCloseDrawer(object sender, RoutedEventArgs e) => DemoDrawer.IsOpen = false;

    private async void OnAlertBox(object sender, RoutedEventArgs e)
    {
        var window = Window.GetWindow(this);
        if (window is null)
        {
            return;
        }

        var ok = await ElMessageBox.AlertAsync("操作已完成，这是一条提示信息。", "提示", new ElMessageBoxOptions
        {
            Owner = window,
            Type = ElMessageType.Success,
        });
        MessageBoxText.Text = $"Alert 结果：{ok}";
    }

    private async void OnConfirmBox(object sender, RoutedEventArgs e)
    {
        var window = Window.GetWindow(this);
        if (window is null)
        {
            return;
        }

        var ok = await ElMessageBox.ConfirmAsync("确定要删除这条记录吗？此操作不可撤销。", "确认删除", new ElMessageBoxOptions
        {
            Owner = window,
            Type = ElMessageType.Warning,
        });
        MessageBoxText.Text = $"Confirm 结果：{ok}";
    }

    private async void OnPromptBox(object sender, RoutedEventArgs e)
    {
        var window = Window.GetWindow(this);
        if (window is null)
        {
            return;
        }

        var value = await ElMessageBox.PromptAsync("请输入新的项目名称", "重命名", new ElMessageBoxOptions
        {
            Owner = window,
            InputValue = "ElPlus Demo",
            InputPlaceholder = "请输入名称",
        });
        MessageBoxText.Text = value is null ? "Prompt 结果：已取消" : $"Prompt 结果：{value}";
    }

    private void OnMessageClick(object sender, RoutedEventArgs e)
    {
        var window = Window.GetWindow(this);
        if (window is null || sender is not Button { Tag: string tag })
        {
            return;
        }

        var options = new ElMessageOptions
        {
            Owner = window,
            Duration = 3000,
            ShowClose = tag == "Close",
        };
        switch (tag)
        {
            case "Success":
                options.Text = "保存成功";
                options.Type = ElMessageType.Success;
                break;
            case "Warning":
                options.Text = "库存不足，请及时补货";
                options.Type = ElMessageType.Warning;
                break;
            case "Error":
                options.Text = "提交失败，请稍后重试";
                options.Type = ElMessageType.Error;
                break;
            case "Close":
                options.Text = "可手动关闭的消息";
                options.Type = ElMessageType.Info;
                break;
            default:
                options.Text = "这是一条普通消息";
                options.Type = ElMessageType.Info;
                break;
        }

        ElMessage.Show(options);
    }

    private void OnNotificationClick(object sender, RoutedEventArgs e)
    {
        var window = Window.GetWindow(this);
        if (window is null || sender is not Button { Tag: string tag })
        {
            return;
        }

        var options = new ElNotificationOptions
        {
            Owner = window,
            Duration = 4500,
            Title = "系统通知",
            Message = "数据已同步到服务器，可在通知中心查看详情。",
            Type = ElMessageType.Info,
            Position = ElNotificationPosition.TopRight,
        };
        switch (tag)
        {
            case "Success":
                options.Title = "提交成功";
                options.Message = "数据已同步到服务器，可在通知中心查看详情。";
                options.Type = ElMessageType.Success;
                break;
            case "TopLeft":
                options.Title = "库存预警";
                options.Message = "有 3 个商品库存低于安全阈值。";
                options.Type = ElMessageType.Warning;
                options.Position = ElNotificationPosition.TopLeft;
                break;
            case "BottomLeft":
                options.Title = "后台任务完成";
                options.Message = "报表导出已完成，共 1,286 行。";
                options.Position = ElNotificationPosition.BottomLeft;
                break;
        }

        ElNotification.Show(options);
    }

    private void OnStartCardLoading(object sender, RoutedEventArgs e) => ElLoading.SetIsLoading(LoadingTarget, true);

    private void OnStopCardLoading(object sender, RoutedEventArgs e) => ElLoading.SetIsLoading(LoadingTarget, false);

    private void OnWindowLoading(object sender, RoutedEventArgs e)
    {
        var window = Window.GetWindow(this);
        if (window is null)
        {
            return;
        }

        var handle = ElLoading.Show(window, "加载中…");
        var timer = new System.Windows.Threading.DispatcherTimer
        {
            Interval = TimeSpan.FromMilliseconds(1600),
        };
        timer.Tick += (_, _) =>
        {
            timer.Stop();
            handle.Close();
        };
        timer.Start();
    }
}
