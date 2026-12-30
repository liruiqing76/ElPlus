using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace ElPlus.Tests;

public class ElCommandPaletteTests
{
    [Fact]
    public void Defaults_ShouldBeExpected()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var c = new ElCommandPalette();
            Assert.False(c.IsOpen);
            Assert.Equal(string.Empty, c.Query);
            Assert.Equal("输入命令或关键词...", c.Placeholder);
            Assert.NotNull(c.HotKey);
            Assert.Equal(Key.K, c.HotKey!.Key);
            Assert.Equal(ModifierKeys.Control, c.HotKey.Modifiers);
            Assert.True(c.HotKeyEnabled);
            Assert.Equal(5, c.RecentLimit);
            Assert.Empty(c.RecentItems);
        });
    }

    [Fact]
    public void GroupingFilteringKeyboardAndEmptyState_ShouldWork()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var palette = new ElCommandPalette
            {
                Visibility = Visibility.Visible,
                ItemsSource = new[]
                {
                    new ElCommandPaletteItem { Title = "打开设置", Group = "应用", Shortcut = "Ctrl+," },
                    new ElCommandPaletteItem { Title = "新建会话", Group = "文件" },
                    new ElCommandPaletteItem { Title = "搜索文件", Group = "文件", Description = "搜索" },
                    new ElCommandPaletteItem { Title = "关于", Description = "未分组" },
                },
            };
            var window = Wpf.ShowOffscreen(palette, 560, 420);
            try
            {
                palette.ApplyTemplate();
                Wpf.DoEvents();
                Assert.NotNull(palette.Template);
                Assert.NotNull(palette.Template!.FindName(ElCommandPalette.PartSearch, palette));
                var list = Assert.IsType<ListBox>(palette.Template.FindName(ElCommandPalette.PartList, palette));
                var empty = Assert.IsType<TextBlock>(palette.Template.FindName(ElCommandPalette.PartEmpty, palette));

                Assert.Equal(4, palette.DisplayEntries.Count);
                Assert.Contains(palette.DisplayEntries, e => e.Group == "应用");
                var ungrouped = Assert.Single(palette.DisplayEntries, e => e.Title == "关于");
                Assert.False(string.IsNullOrEmpty(ungrouped.Group));
                Assert.Equal(0, palette.SelectedIndex);

                palette.MoveSelection(1);
                Assert.Equal(1, palette.SelectedIndex);
                palette.MoveSelectionToLast();
                Assert.Equal(3, palette.SelectedIndex);
                palette.MoveSelection(5);
                Assert.Equal(3, palette.SelectedIndex);
                palette.MoveSelectionToFirst();
                Assert.Equal(0, palette.SelectedIndex);

                // 搜索匹配标题 / 描述 / 分组
                palette.Query = "文件";
                Assert.Equal(2, palette.DisplayEntries.Count);
                Assert.All(palette.DisplayEntries, e => Assert.Equal("文件", e.Group));
                palette.Query = "未分组";
                Assert.Equal("关于", Assert.Single(palette.DisplayEntries).Title);

                // 空态显示与列表隐藏
                palette.Query = "zzz";
                Assert.Empty(palette.DisplayEntries);
                Assert.Equal(Visibility.Visible, empty.Visibility);
                Assert.False(string.IsNullOrEmpty(empty.Text));
                Assert.Equal(Visibility.Collapsed, list.Visibility);
                palette.Query = string.Empty;
                Assert.Equal(Visibility.Collapsed, empty.Visibility);
                Assert.Equal(Visibility.Visible, list.Visibility);
                Assert.Equal(4, palette.DisplayEntries.Count);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void Execute_ShouldRememberRecentAndRespectLimit()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var executed = new List<string>();
            var a = new ElCommandPaletteItem { Title = "A" };
            var b = new ElCommandPaletteItem { Title = "B" };
            var c = new ElCommandPaletteItem { Title = "C" };
            var palette = new ElCommandPalette
            {
                Visibility = Visibility.Visible,
                ItemsSource = new[] { a, b, c },
                RecentLimit = 2,
            };
            palette.Executed += (_, e) => executed.Add(e.Item.Title);
            var window = Wpf.ShowOffscreen(palette, 560, 420);
            try
            {
                palette.ApplyTemplate();
                Wpf.DoEvents();
                palette.MoveSelection(1);
                palette.ExecuteSelected();
                Assert.Equal(new[] { "B" }, executed);
                Assert.Equal(new[] { "B" }, palette.RecentItems.Select(i => i.Title).ToArray());
                Assert.Equal("B", palette.DisplayEntries[0].Title);
                Assert.True(palette.DisplayEntries[0].IsRecent);

                palette.MoveSelectionToLast();
                palette.ExecuteSelected();
                Assert.Equal(new[] { "B", "C" }, executed);
                Assert.Equal(new[] { "C", "B" }, palette.RecentItems.Select(i => i.Title).ToArray());

                // 再次执行 B 应去重并置顶
                palette.Query = "B";
                palette.MoveSelectionToFirst();
                palette.ExecuteSelected();
                Assert.Equal(new[] { "B", "C", "B" }, executed);
                Assert.Equal(new[] { "B", "C" }, palette.RecentItems.Select(i => i.Title).ToArray());

                // RecentLimit 钳制到 0–20，缩小时裁剪最近项
                palette.RecentLimit = 99;
                Assert.Equal(20, palette.RecentLimit);
                palette.RecentLimit = 1;
                Assert.Equal(1, palette.RecentLimit);
                Assert.Single(palette.RecentItems);
                palette.RecentLimit = -5;
                Assert.Equal(0, palette.RecentLimit);
                Assert.Empty(palette.RecentItems);

                palette.RecentLimit = 5;
                palette.Query = "A";
                palette.MoveSelectionToFirst();
                palette.ExecuteSelected();
                Assert.Single(palette.RecentItems);
                palette.ClearRecent();
                Assert.Empty(palette.RecentItems);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void Open_InWindow_ShouldDetachRestoreParentAndCloseOverlay()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var palette = new ElCommandPalette
            {
                Visibility = Visibility.Collapsed,
                ItemsSource = new[] { new ElCommandPaletteItem { Title = "打开设置" } },
            };
            var grid = new Grid();
            var marker = new TextBlock { Text = "root" };
            grid.Children.Add(marker);
            grid.Children.Add(palette);
            var window = Wpf.ShowOffscreen(grid, 640, 420);
            try
            {
                Wpf.DoEvents();
                palette.Open();
                Wpf.DoEvents();
                Assert.True(palette.IsOpen);
                Assert.Equal(1, OverlayManager.GetOpenCount(window));
                Assert.Equal(Visibility.Visible, palette.Visibility);
                Assert.False(grid.Children.Contains(palette));

                palette.Close();
                Wpf.DoEvents();
                Assert.False(palette.IsOpen);
                Assert.Equal(0, OverlayManager.GetOpenCount(window));
                Assert.Equal(Visibility.Collapsed, palette.Visibility);
                Assert.Equal(1, grid.Children.IndexOf(palette));
                Assert.Same(grid, palette.Parent);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void Open_InNotLoadedWindow_ShouldRollbackStateAndRestoreParent()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var palette = new ElCommandPalette { Visibility = Visibility.Collapsed };
            var grid = new Grid();
            grid.Children.Add(new TextBlock { Text = "root" });
            grid.Children.Add(palette);
            var window = new Window { Content = grid, Width = 400, Height = 300, ShowInTaskbar = false, ShowActivated = false };
            Assert.Throws<InvalidOperationException>(() => palette.Open());
            Assert.False(palette.IsOpen);
            Assert.Equal(Visibility.Collapsed, palette.Visibility);
            Assert.Equal(1, grid.Children.IndexOf(palette));
            Assert.Same(grid, palette.Parent);
            Assert.Equal(0, OverlayManager.GetOpenCount(window));
        });
    }

    [Fact]
    public void Open_UnsupportedParent_ShouldRollbackAndThrow()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var palette = new ElCommandPalette { Visibility = Visibility.Collapsed };
            var presenter = new ContentPresenter { Content = palette };
            var window = Wpf.ShowOffscreen(presenter, 400, 300);
            try
            {
                Wpf.DoEvents();
                Assert.Throws<InvalidOperationException>(() => palette.Open());
                Assert.False(palette.IsOpen);
                Assert.Equal(Visibility.Collapsed, palette.Visibility);
                Assert.Same(palette, presenter.Content);
                Assert.Equal(0, OverlayManager.GetOpenCount(window));
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void Unloaded_ShouldCloseOpenOverlay()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var palette = new ElCommandPalette
            {
                Visibility = Visibility.Collapsed,
                ItemsSource = new[] { new ElCommandPaletteItem { Title = "打开设置" } },
            };
            var grid = new Grid();
            grid.Children.Add(new TextBlock { Text = "root" });
            grid.Children.Add(palette);
            var window = Wpf.ShowOffscreen(grid, 640, 420);
            try
            {
                Wpf.DoEvents();
                palette.Open();
                Wpf.DoEvents();
                Assert.Equal(1, OverlayManager.GetOpenCount(window));
                palette.RaiseEvent(new RoutedEventArgs(FrameworkElement.UnloadedEvent));
                Wpf.DoEvents();
                Assert.False(palette.IsOpen);
                Assert.Equal(Visibility.Collapsed, palette.Visibility);
                Assert.Equal(1, grid.Children.IndexOf(palette));
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void HotKey_ShouldToggleWhenEnabled()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var palette = new ElCommandPalette();
            Assert.False(palette.HandleHotKey(Key.J, ModifierKeys.Control));
            Assert.False(palette.IsOpen);
            Assert.True(palette.HandleHotKey(Key.K, ModifierKeys.Control));
            Assert.True(palette.IsOpen);
            Assert.True(palette.HandleHotKey(Key.K, ModifierKeys.Control));
            Assert.False(palette.IsOpen);

            palette.HotKeyEnabled = false;
            Assert.False(palette.HandleHotKey(Key.K, ModifierKeys.Control));
            palette.HotKeyEnabled = true;
            palette.HotKey = new KeyGesture(Key.P, ModifierKeys.Control | ModifierKeys.Shift);
            Assert.False(palette.HandleHotKey(Key.K, ModifierKeys.Control));
            Assert.True(palette.HandleHotKey(Key.P, ModifierKeys.Control | ModifierKeys.Shift));
            Assert.True(palette.IsOpen);
            palette.HotKey = null;
            palette.Close();
            Assert.False(palette.HandleHotKey(Key.P, ModifierKeys.Control | ModifierKeys.Shift));
        });
    }
}
