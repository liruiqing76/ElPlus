using System.Drawing;
using System.Reflection;
using System.Windows.Forms;

namespace ElPlus.WinForms.Tests;

public class Phase3OverlayTests
{
    private static object? InvokeNonPublic(object target, string method, params object?[] args)
    {
        var type = target.GetType();
        MethodInfo? info = null;
        while (type is not null && info is null)
        {
            info = type.GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            type = type.BaseType;
        }

        return info!.Invoke(target, args);
    }

    private static MouseEventArgs LeftClick(int x = 4, int y = 4) =>
        new(MouseButtons.Left, 1, x, y, 0);

    [Fact]
    public void Message_ShouldStackCloseAndInvokeCallbacks()
    {
        WinFormsTestHost.Run(() =>
        {
            try
            {
                ElWinThemeManager.Reset();
                ElWinOverlayManager.CloseAll();
                using var host = new Form { Width = 640, Height = 420, StartPosition = FormStartPosition.Manual, Location = new Point(-2000, 50) };
                using var button = new ElButton { Text = "触发", Location = new Point(20, 20) };
                host.Controls.Add(button);
                host.Show();
                WinFormsTestHost.DoEvents();

                var closed = 0;
                var first = ElMessage.Show(host, "保存成功", ElMessageType.Success, 0, true, () => closed++);
                var second = ElMessage.Warning(button, "二次提示", 0, false);
                WinFormsTestHost.DoEvents();
                Assert.Equal(2, ElWinOverlayManager.VisibleMessageCount);
                Assert.False(first.IsClosed);

                first.Close();
                Assert.True(first.IsClosed);
                Assert.Equal(1, closed);
                Assert.Equal(1, ElWinOverlayManager.VisibleMessageCount);

                ElMessage.Info(host, "信息", 0);
                WinFormsTestHost.DoEvents();
                Assert.Equal(2, ElWinOverlayManager.VisibleMessageCount);
                ElMessage.CloseAll(host);
                Assert.Equal(0, ElWinOverlayManager.VisibleMessageCount);
                second.Close();
                Assert.Equal(0, ElWinOverlayManager.VisibleMessageCount);
            }
            finally
            {
                ElWinOverlayManager.CloseAll();
                ElWinThemeManager.Reset();
            }
        });
    }

    [Fact]
    public void Notification_ShouldShowCloseAndInvokeCallback()
    {
        WinFormsTestHost.Run(() =>
        {
            try
            {
                ElWinThemeManager.Reset();
                ElWinOverlayManager.CloseAll();
                using var host = new Form { Width = 640, Height = 420, StartPosition = FormStartPosition.Manual, Location = new Point(-2000, 50) };
                using var button = new ElButton { Text = "触发", Location = new Point(20, 20) };
                host.Controls.Add(button);
                host.Show();
                WinFormsTestHost.DoEvents();

                var closed = 0;
                var handle = ElNotification.Show(host, "提交成功", "数据已保存", ElMessageType.Success, 0, true, () => closed++);
                WinFormsTestHost.DoEvents();
                Assert.Equal(1, ElWinOverlayManager.VisibleNotificationCount);
                handle.Close();
                Assert.True(handle.IsClosed);
                Assert.Equal(1, closed);
                Assert.Equal(0, ElWinOverlayManager.VisibleNotificationCount);

                ElNotification.Error(button, "错误", "内容");
                WinFormsTestHost.DoEvents();
                Assert.Equal(1, ElWinOverlayManager.VisibleNotificationCount);
                ElNotification.CloseAll(host);
                Assert.Equal(0, ElWinOverlayManager.VisibleNotificationCount);
            }
            finally
            {
                ElWinOverlayManager.CloseAll();
                ElWinThemeManager.Reset();
            }
        });
    }

    [Fact]
    public void Popover_ShouldToggleByTargetClickAndDetachContent()
    {
        WinFormsTestHost.Run(() =>
        {
            try
            {
                ElWinThemeManager.Reset();
                ElWinOverlayManager.CloseAll();
                using var host = new Form { Width = 640, Height = 420, StartPosition = FormStartPosition.Manual, Location = new Point(-2000, 50) };
                var target = new ElButton { Text = "显示", Location = new Point(20, 20), Width = 90 };
                var content = new Panel { Size = new Size(180, 50) };
                host.Controls.Add(target);
                host.Show();
                WinFormsTestHost.DoEvents();

                var opened = 0;
                var closed = 0;
                using var popover = new ElPopover(target)
                {
                    Title = "标题",
                    Content = content,
                    Placement = OverlayPlacement.Bottom,
                };
                popover.Opened += (_, _) => opened++;
                popover.Closed += (_, _) => closed++;

                InvokeNonPublic(target, "OnMouseUp", LeftClick());
                WinFormsTestHost.DoEvents();
                Assert.True(popover.Visible);
                Assert.True(ElWinOverlayManager.IsPopoverVisible);
                Assert.Equal(1, opened);
                Assert.True(content.Parent is not null);

                InvokeNonPublic(target, "OnMouseUp", LeftClick());
                WinFormsTestHost.DoEvents();
                Assert.False(popover.Visible);
                Assert.False(ElWinOverlayManager.IsPopoverVisible);
                Assert.Equal(1, closed);
                Assert.Null(content.Parent);

                popover.Disabled = true;
                InvokeNonPublic(target, "OnMouseUp", LeftClick());
                WinFormsTestHost.DoEvents();
                Assert.False(popover.Visible);

                popover.Disabled = false;
                popover.Show();
                WinFormsTestHost.DoEvents();
                Assert.True(ElWinOverlayManager.IsPopoverVisible);
                ElWinOverlayManager.HidePopover();
                WinFormsTestHost.DoEvents();
                Assert.False(popover.Visible);
                Assert.Equal(2, closed);
            }
            finally
            {
                ElWinOverlayManager.CloseAll();
                ElWinThemeManager.Reset();
            }
        });
    }

    [Fact]
    public void Popconfirm_ShouldRaiseConfirmAndCancel()
    {
        WinFormsTestHost.Run(() =>
        {
            try
            {
                ElWinThemeManager.Reset();
                ElWinOverlayManager.CloseAll();
                using var host = new Form { Width = 640, Height = 420, StartPosition = FormStartPosition.Manual, Location = new Point(-2000, 50) };
                var target = new ElButton { Text = "删除", Location = new Point(20, 20), Width = 90 };
                host.Controls.Add(target);
                host.Show();
                WinFormsTestHost.DoEvents();

                var confirms = 0;
                var cancels = 0;
                using var confirm = new ElPopconfirm(target) { ConfirmText = "确定删除", CancelText = "取消" };
                confirm.Confirm += (_, _) => confirms++;
                confirm.Cancel += (_, _) => cancels++;

                InvokeNonPublic(target, "OnMouseUp", LeftClick());
                WinFormsTestHost.DoEvents();
                Assert.True(confirm.Visible);
                Assert.True(ElWinOverlayManager.IsPopoverVisible);
                var confirmButton = FindButton(ElWinOverlayManager.ActivePopover, "确定删除");
                Assert.NotNull(confirmButton);
                confirmButton!.PerformClick();
                WinFormsTestHost.DoEvents();
                Assert.Equal(1, confirms);
                Assert.False(confirm.Visible);
                Assert.False(ElWinOverlayManager.IsPopoverVisible);

                InvokeNonPublic(target, "OnMouseUp", LeftClick());
                WinFormsTestHost.DoEvents();
                var cancelButton = FindButton(ElWinOverlayManager.ActivePopover, "取消");
                Assert.NotNull(cancelButton);
                cancelButton!.PerformClick();
                WinFormsTestHost.DoEvents();
                Assert.Equal(1, cancels);
                Assert.Equal(1, confirms);
                Assert.False(confirm.Visible);
            }
            finally
            {
                ElWinOverlayManager.CloseAll();
                ElWinThemeManager.Reset();
            }
        });
    }

    [Fact]
    public void Dropdown_ShouldOpenNavigateAndRaiseCommand()
    {
        WinFormsTestHost.Run(() =>
        {
            try
            {
                ElWinThemeManager.Reset();
                ElWinOverlayManager.CloseAll();
                using var host = new Form { Width = 640, Height = 420, StartPosition = FormStartPosition.Manual, Location = new Point(-2000, 50) };
                var target = new ElButton { Text = "更多", Location = new Point(20, 20), Width = 90 };
                host.Controls.Add(target);
                host.Show();
                WinFormsTestHost.DoEvents();

                var commands = new List<object?>();
                var opened = 0;
                var closed = 0;
                using var dropdown = new ElDropdown(target);
                dropdown.Items.Add(new ElDropdownItem("禁用", "disabled") { Disabled = true });
                dropdown.Items.Add(new ElDropdownItem("编辑", "edit"));
                dropdown.Items.Add(new ElDropdownItem("删除", "delete") { Divided = true });
                dropdown.Command += (_, e) => commands.Add(e.Command);
                dropdown.Opened += (_, _) => opened++;
                dropdown.Closed += (_, _) => closed++;

                InvokeNonPublic(target, "OnMouseUp", LeftClick());
                WinFormsTestHost.DoEvents();
                Assert.True(dropdown.Visible);
                Assert.True(ElWinOverlayManager.IsDropdownVisible);
                Assert.Equal(1, opened);

                InvokeNonPublic(target, "OnKeyDown", new KeyEventArgs(Keys.Down));
                InvokeNonPublic(target, "OnKeyDown", new KeyEventArgs(Keys.Enter));
                WinFormsTestHost.DoEvents();
                Assert.Single(commands);
                Assert.Equal("edit", commands[0]);
                Assert.False(dropdown.Visible);
                Assert.False(ElWinOverlayManager.IsDropdownVisible);
                Assert.Equal(1, closed);

                dropdown.Show();
                WinFormsTestHost.DoEvents();
                InvokeNonPublic(target, "OnKeyDown", new KeyEventArgs(Keys.Escape));
                WinFormsTestHost.DoEvents();
                Assert.False(dropdown.Visible);
                Assert.Equal(2, closed);
            }
            finally
            {
                ElWinOverlayManager.CloseAll();
                ElWinThemeManager.Reset();
            }
        });
    }

    private static ElButton? FindButton(Control? root, string text)
    {
        if (root is null)
        {
            return null;
        }

        foreach (Control child in root.Controls)
        {
            if (child is ElButton button && button.Text == text)
            {
                return button;
            }

            var nested = FindButton(child, text);
            if (nested is not null)
            {
                return nested;
            }
        }

        return null;
    }
}

public class Phase3ContainerTests
{
    private static object? InvokeNonPublic(object target, string method, params object?[] args)
    {
        var type = target.GetType();
        MethodInfo? info = null;
        while (type is not null && info is null)
        {
            info = type.GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            type = type.BaseType;
        }

        return info!.Invoke(target, args);
    }

    [Fact]
    public void Collapse_ShouldToggleMeasureAccordionAndCollapseAll()
    {
        WinFormsTestHost.Run(() =>
        {
            try
            {
                ElWinThemeManager.Reset();
                var collapse = new ElCollapse { Width = 460, Height = 300 };
                var first = new ElCollapseItem { Header = "第一项", ItemName = "1" };
                var firstContent = new ElLabelHost { Height = 60 };
                first.Content.Controls.Add(firstContent);
                var second = new ElCollapseItem { Header = "第二项", ItemName = "2" };
                second.Content.Controls.Add(new ElLabelHost { Height = 80 });
                var third = new ElCollapseItem { Header = "第三项", ItemName = "3" };
                collapse.Controls.Add(first);
                collapse.Controls.Add(second);
                collapse.Controls.Add(third);

                var events = new List<string>();
                collapse.ExpandedChanged += (_, e) => events.Add($"{e.Item.ItemName}:{e.IsExpanded}");

                using var form = WinFormsTestHost.ShowOffscreen(collapse, 520, 360);
                var headerHeight = first.DesiredHeight;
                Assert.True(headerHeight > 0);
                Assert.Equal(headerHeight, first.Height);
                Assert.Equal(headerHeight, second.Top);

                first.IsExpanded = true;
                WinFormsTestHost.DoEvents();
                Assert.Single(collapse.ExpandedNames);
                Assert.Equal("1", collapse.ExpandedNames[0]);
                Assert.True(first.Height > headerHeight);
                Assert.Equal(first.Bottom, second.Top);
                Assert.Equal("1:True", events[0]);

                collapse.Accordion = true;
                collapse.Expand("2");
                WinFormsTestHost.DoEvents();
                Assert.False(first.IsExpanded);
                Assert.True(second.IsExpanded);
                Assert.Equal("2", Assert.Single(collapse.ExpandedNames));

                collapse.Collapse("2");
                WinFormsTestHost.DoEvents();
                Assert.Empty(collapse.ExpandedNames);

                collapse.Expand("1");
                collapse.Expand("3");
                collapse.CollapseAll();
                WinFormsTestHost.DoEvents();
                Assert.Empty(collapse.ExpandedNames);

                third.Disabled = true;
                collapse.Toggle("3");
                Assert.False(third.IsExpanded);

                using var bitmap = new Bitmap(collapse.Width, collapse.Height);
                collapse.DrawToBitmap(bitmap, new Rectangle(0, 0, bitmap.Width, bitmap.Height));
            }
            finally
            {
                ElWinThemeManager.Reset();
            }
        });
    }

    [Fact]
    public void Tabs_ShouldSelectSwitchCloseAndPaint()
    {
        WinFormsTestHost.Run(() =>
        {
            try
            {
                ElWinThemeManager.Reset();
                var tabs = new ElTabs { Width = 480, Height = 220, Closable = true };
                var first = tabs.AddPane("概览", "overview");
                var disabled = tabs.AddPane("禁用", "disabled");
                disabled.Disabled = true;
                var third = tabs.AddPane("详情", "detail");
                first.Controls.Add(new ElLabelHost { Height = 40 });
                third.Controls.Add(new ElLabelHost { Height = 40 });

                var changes = new List<string?>();
                tabs.TabChange += (_, e) => changes.Add(e.NewPane?.Header);

                using var form = WinFormsTestHost.ShowOffscreen(tabs, 560, 300);
                WinFormsTestHost.DoEvents();
                Assert.Same(first, tabs.SelectedPane);
                Assert.Equal("overview", tabs.SelectedName);
                Assert.True(first.Visible);
                Assert.False(third.Visible);

                tabs.Select("detail");
                WinFormsTestHost.DoEvents();
                Assert.Same(third, tabs.SelectedPane);
                Assert.False(first.Visible);
                Assert.True(third.Visible);
                Assert.Contains("详情", changes);

                InvokeNonPublic(tabs, "OnKeyDown", new KeyEventArgs(Keys.Left));
                WinFormsTestHost.DoEvents();
                Assert.Same(first, tabs.SelectedPane);

                tabs.SelectedPane = disabled;
                WinFormsTestHost.DoEvents();
                Assert.NotSame(disabled, tabs.SelectedPane);

                using var bitmap = new Bitmap(tabs.Width, tabs.Height);
                tabs.DrawToBitmap(bitmap, new Rectangle(0, 0, bitmap.Width, bitmap.Height));

                var removeEvents = 0;
                var cancelFirst = true;
                tabs.TabRemove += (_, e) =>
                {
                    removeEvents++;
                    e.Cancel = cancelFirst;
                };

                var closeRectsField = typeof(ElTabs).GetField("_closeRects", BindingFlags.Instance | BindingFlags.NonPublic)!;
                var closeRects = (List<RectangleF>)closeRectsField.GetValue(tabs)!;
                Assert.Equal(3, closeRects.Count);
                var closePointX = (int)(closeRects[0].X + closeRects[0].Width / 2);
                var closePointY = (int)(closeRects[0].Y + closeRects[0].Height / 2);

                InvokeNonPublic(tabs, "OnMouseUp", new MouseEventArgs(MouseButtons.Left, 1, closePointX, closePointY, 0));
                Assert.Equal(1, removeEvents);
                Assert.Equal(3, tabs.Items.Count);

                cancelFirst = false;
                InvokeNonPublic(tabs, "OnMouseUp", new MouseEventArgs(MouseButtons.Left, 1, closePointX, closePointY, 0));
                Assert.Equal(2, removeEvents);
                Assert.Equal(2, tabs.Items.Count);
                Assert.DoesNotContain(first, tabs.Items);
                Assert.Same(third, tabs.SelectedPane);

                tabs.Type = ElTabsType.Card;
                tabs.Closable = false;
                using var bitmap2 = new Bitmap(tabs.Width, tabs.Height);
                tabs.DrawToBitmap(bitmap2, new Rectangle(0, 0, bitmap2.Width, bitmap2.Height));
            }
            finally
            {
                ElWinThemeManager.Reset();
            }
        });
    }

    private sealed class ElLabelHost : ElControlBase
    {
        public ElLabelHost()
        {
            BackColor = Color.Transparent;
            Width = 200;
        }

        protected override void Render(Graphics g, ElWinTheme theme, RectangleF bounds)
        {
        }
    }
}
