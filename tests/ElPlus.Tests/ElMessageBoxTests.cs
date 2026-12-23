using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Shapes;

namespace ElPlus.Tests;

public class ElMessageBoxTests
{
    [Fact]
    public void Alert_Confirm_ReturnsTrue_AndClosesOverlay()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            using var host = new OverlayTestHost();
            var task = ElMessageBox.AlertAsync("操作已完成", "提示", new ElMessageBoxOptions { Owner = host.Window });
            host.Pump();

            var surface = host.OverlayContents.Single();
            var confirm = OverlayTestUtil.FindByName<ButtonBase>(surface, "PART_Confirm");
            Assert.NotNull(confirm);
            OverlayTestUtil.Click(confirm!);
            host.Pump();

            Assert.True(task.IsCompletedSuccessfully);
            Assert.True(task.Result);
            Assert.Empty(host.OverlayContents);
        });
    }

    [Fact]
    public void Alert_HidesCancelButton_AndInput()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            using var host = new OverlayTestHost();
            _ = ElMessageBox.AlertAsync("正文", null, new ElMessageBoxOptions { Owner = host.Window });
            host.Pump();

            var surface = host.OverlayContents.Single();
            var cancel = OverlayTestUtil.FindByName<ButtonBase>(surface, "PART_Cancel");
            var input = OverlayTestUtil.FindByName<ElInput>(surface, "PART_Input");
            Assert.Equal(Visibility.Collapsed, cancel!.Visibility);
            Assert.Equal(Visibility.Collapsed, input!.Visibility);
        });
    }

    [Fact]
    public void Confirm_Confirm_ReturnsTrue()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            using var host = new OverlayTestHost();
            var task = ElMessageBox.ConfirmAsync("确定删除吗？", "确认", new ElMessageBoxOptions { Owner = host.Window });
            host.Pump();

            var confirm = OverlayTestUtil.FindByName<ButtonBase>(host.OverlayContents.Single(), "PART_Confirm");
            OverlayTestUtil.Click(confirm!);
            host.Pump();

            Assert.True(task.Result);
        });
    }

    [Fact]
    public void Confirm_Cancel_ReturnsFalse()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            using var host = new OverlayTestHost();
            var task = ElMessageBox.ConfirmAsync("确定删除吗？", "确认", new ElMessageBoxOptions { Owner = host.Window });
            host.Pump();

            var cancel = OverlayTestUtil.FindByName<ButtonBase>(host.OverlayContents.Single(), "PART_Cancel");
            OverlayTestUtil.Click(cancel!);
            host.Pump();

            Assert.True(task.IsCompletedSuccessfully);
            Assert.False(task.Result);
            Assert.Empty(host.OverlayContents);
        });
    }

    [Fact]
    public void Confirm_CloseButton_ReturnsFalse()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            using var host = new OverlayTestHost();
            var task = ElMessageBox.ConfirmAsync("确定吗？", "确认", new ElMessageBoxOptions { Owner = host.Window });
            host.Pump();

            var close = OverlayTestUtil.FindByName<ButtonBase>(host.OverlayContents.Single(), "PART_Close");
            OverlayTestUtil.Click(close!);
            host.Pump();

            Assert.False(task.Result);
        });
    }

    [Fact]
    public void Confirm_Escape_ReturnsFalse()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            using var host = new OverlayTestHost();
            var task = ElMessageBox.ConfirmAsync("确定吗？", "确认", new ElMessageBoxOptions { Owner = host.Window });
            host.Pump();

            host.RaiseEscape();
            host.Pump();

            Assert.True(task.IsCompletedSuccessfully);
            Assert.False(task.Result);
            Assert.Equal(0, OverlayManager.GetOpenCount(host.Window));
        });
    }

    [Fact]
    public void Confirm_MaskClick_ReturnsFalse()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            using var host = new OverlayTestHost();
            var task = ElMessageBox.ConfirmAsync("确定吗？", "确认", new ElMessageBoxOptions { Owner = host.Window });
            host.Pump();

            var mask = Assert.IsType<Rectangle>(host.MaskCanvas.Children[0]);
            OverlayTestUtil.RaiseMouseDown(mask);
            host.Pump();

            Assert.False(task.Result);
        });
    }

    [Fact]
    public void Confirm_CloseOnClickModalFalse_MaskClickKeepsOpen()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            using var host = new OverlayTestHost();
            var task = ElMessageBox.ConfirmAsync("确定吗？", "确认", new ElMessageBoxOptions
            {
                Owner = host.Window,
                CloseOnClickModal = false,
            });
            host.Pump();

            var mask = Assert.IsType<Rectangle>(host.MaskCanvas.Children[0]);
            OverlayTestUtil.RaiseMouseDown(mask);
            host.Pump();
            Assert.False(task.IsCompleted);
            Assert.Single(host.OverlayContents);

            var cancel = OverlayTestUtil.FindByName<ButtonBase>(host.OverlayContents.Single(), "PART_Cancel");
            OverlayTestUtil.Click(cancel!);
            host.Pump();
            Assert.False(task.Result);
        });
    }

    [Fact]
    public void Confirm_CloseOnPressEscapeFalse_EscapeKeepsOpen()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            using var host = new OverlayTestHost();
            var task = ElMessageBox.ConfirmAsync("确定吗？", "确认", new ElMessageBoxOptions
            {
                Owner = host.Window,
                CloseOnPressEscape = false,
            });
            host.Pump();

            host.RaiseEscape();
            host.Pump();
            Assert.False(task.IsCompleted);

            var confirm = OverlayTestUtil.FindByName<ButtonBase>(host.OverlayContents.Single(), "PART_Confirm");
            OverlayTestUtil.Click(confirm!);
            host.Pump();
            Assert.True(task.Result);
        });
    }

    [Fact]
    public void Prompt_Confirm_ReturnsInputText()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            using var host = new OverlayTestHost();
            var task = ElMessageBox.PromptAsync("请输入名称", "重命名", new ElMessageBoxOptions { Owner = host.Window });
            host.Pump();

            var surface = host.OverlayContents.Single();
            var input = OverlayTestUtil.FindByName<ElInput>(surface, "PART_Input");
            Assert.Equal(Visibility.Visible, input!.Visibility);
            input.Text = "新名称";

            var confirm = OverlayTestUtil.FindByName<ButtonBase>(surface, "PART_Confirm");
            OverlayTestUtil.Click(confirm!);
            host.Pump();

            Assert.True(task.IsCompletedSuccessfully);
            Assert.Equal("新名称", task.Result);
        });
    }

    [Fact]
    public void Prompt_Cancel_ReturnsNull()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            using var host = new OverlayTestHost();
            var task = ElMessageBox.PromptAsync("请输入名称", "重命名", new ElMessageBoxOptions { Owner = host.Window });
            host.Pump();

            var cancel = OverlayTestUtil.FindByName<ButtonBase>(host.OverlayContents.Single(), "PART_Cancel");
            OverlayTestUtil.Click(cancel!);
            host.Pump();

            Assert.True(task.IsCompletedSuccessfully);
            Assert.Null(task.Result);
        });
    }

    [Fact]
    public void Prompt_InitialValueAndPlaceholder_AreApplied()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            using var host = new OverlayTestHost();
            _ = ElMessageBox.PromptAsync("请输入名称", "重命名", new ElMessageBoxOptions
            {
                Owner = host.Window,
                InputValue = "初始值",
                InputPlaceholder = "请输入",
            });
            host.Pump();

            var input = OverlayTestUtil.FindByName<ElInput>(host.OverlayContents.Single(), "PART_Input");
            Assert.Equal("初始值", input!.Text);
            Assert.Equal("请输入", input.Placeholder);
        });
    }

    [Fact]
    public void CustomButtonTexts_AreRendered()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            using var host = new OverlayTestHost();
            _ = ElMessageBox.ConfirmAsync("正文", "标题", new ElMessageBoxOptions
            {
                Owner = host.Window,
                ConfirmButtonText = "好的",
                CancelButtonText = "算了",
            });
            host.Pump();

            var surface = host.OverlayContents.Single();
            var confirm = OverlayTestUtil.FindByName<ButtonBase>(surface, "PART_Confirm");
            var cancel = OverlayTestUtil.FindByName<ButtonBase>(surface, "PART_Cancel");
            Assert.Equal("好的", confirm!.Content);
            Assert.Equal("算了", cancel!.Content);
        });
    }

    [Fact]
    public void EmptyTitle_CollapsesTitle()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            using var host = new OverlayTestHost();
            _ = ElMessageBox.AlertAsync("正文", null, new ElMessageBoxOptions { Owner = host.Window });
            host.Pump();

            var title = OverlayTestUtil.FindByName<TextBlock>(host.OverlayContents.Single(), "PART_Title");
            Assert.Equal(Visibility.Collapsed, title!.Visibility);
        });
    }

    [Fact]
    public void ErrorType_UsesDangerIconColor()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            using var host = new OverlayTestHost();
            _ = ElMessageBox.AlertAsync("出错了", "错误", new ElMessageBoxOptions
            {
                Owner = host.Window,
                Type = ElMessageType.Error,
            });
            host.Pump();

            var icon = OverlayTestUtil.FindByName<Path>(host.OverlayContents.Single(), "PART_Icon");
            var expected = (SolidColorBrush)Application.Current!.TryFindResource("ElBrushDanger")!;
            var actual = Assert.IsType<SolidColorBrush>(icon!.Fill);
            Assert.Equal(expected.Color, actual.Color);
        });
    }

    [Fact]
    public void ShowClose_False_CollapsesCloseButton()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            using var host = new OverlayTestHost();
            _ = ElMessageBox.AlertAsync("正文", "标题", new ElMessageBoxOptions
            {
                Owner = host.Window,
                ShowClose = false,
            });
            host.Pump();

            var close = OverlayTestUtil.FindByName<ButtonBase>(host.OverlayContents.Single(), "PART_Close");
            Assert.Equal(Visibility.Collapsed, close!.Visibility);
        });
    }

    [Fact]
    public void Confirm_WithOwnerWindow_OnlyShowsOnThatWindow()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            using var host1 = new OverlayTestHost();
            using var host2 = new OverlayTestHost();
            var task = ElMessageBox.ConfirmAsync("只在窗口二显示", "确认", new ElMessageBoxOptions { Owner = host2.Window });
            host1.Pump();
            host2.Pump();

            Assert.Empty(host1.OverlayContents);
            var surface = host2.OverlayContents.Single();
            var confirm = OverlayTestUtil.FindByName<ButtonBase>(surface, "PART_Confirm");
            OverlayTestUtil.Click(confirm!);
            host2.Pump();

            Assert.True(task.Result);
            Assert.Empty(host2.OverlayContents);
        });
    }

    [Fact]
    public void Alert_IsModal_WithMaskAndCenteredSurface()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            using var host = new OverlayTestHost();
            _ = ElMessageBox.AlertAsync("正文", "标题", new ElMessageBoxOptions { Owner = host.Window });
            host.Pump();

            Assert.Single(host.MaskCanvas.Children);
            var surface = host.OverlayContents.Single();
            var bounds = host.BoundsInRoot(surface);
            Assert.Equal(host.Root.ActualWidth / 2, bounds.X + bounds.Width / 2, 1);
            Assert.Equal(host.Root.ActualHeight / 2, bounds.Y + bounds.Height / 2, 1);
        });
    }
}
