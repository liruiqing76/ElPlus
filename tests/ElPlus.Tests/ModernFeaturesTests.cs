using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace ElPlus.Tests;

/// <summary>此前登记为「明确不做」的 WPF 可实现项补齐测试：Scrollbar / 布局容器 / V2 / Affix 底部 / Rate 自定义色 / Segmented 按下 / Fluent 主题 / 语言包。</summary>
public class ModernFeaturesTests
{
    [Fact]
    public void Scrollbar_ShouldExposeOffsetsAndScrollMethods()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var scrollbar = new ElScrollbar { Height = 120, Width = 200 };
            var panel = new StackPanel();
            for (var i = 0; i < 30; i++)
            {
                panel.Children.Add(new TextBlock { Text = $"行 {i}" });
            }

            scrollbar.Content = panel;
            var window = Wpf.ShowOffscreen(scrollbar, 240, 160);
            try
            {
                Wpf.DoEvents();
                Assert.Equal(0d, scrollbar.VerticalOffset);
                Assert.True(scrollbar.ScrollableHeight > 0);
                var changes = 0;
                scrollbar.ScrollChanged += (_, _) => changes++;
                scrollbar.ScrollToBottom();
                Wpf.DoEvents();
                Assert.True(scrollbar.VerticalOffset > 0);
                Assert.True(changes > 0);
                scrollbar.ScrollToTop();
                Wpf.DoEvents();
                Assert.Equal(0d, scrollbar.VerticalOffset);
                scrollbar.ScrollToRight();
                Wpf.DoEvents();
                Assert.True(scrollbar.HorizontalOffset >= 0);
            }
            finally
            {
                window.Close();
            }
        });
    }

    [Fact]
    public void LayoutContainers_ShouldArrangeHeaderAsideMainFooterAndGrid()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var container = new ElContainer { Width = 400, Height = 300 };
            var header = new ElHeader { Child = new TextBlock { Text = "头部" } };
            var footer = new ElFooter { Child = new TextBlock { Text = "尾部" } };
            var inner = new ElContainer();
            var aside = new ElAside { Width = 100, Child = new TextBlock { Text = "侧栏" } };
            var main = new ElMain { Child = new TextBlock { Text = "主体" } };
            inner.Children.Add(aside);
            inner.Children.Add(main);
            container.Children.Add(header);
            container.Children.Add(inner);
            container.Children.Add(footer);

            var window = Wpf.ShowOffscreen(container, 440, 340);
            try
            {
                Wpf.DoEvents();
                container.UpdateLayout();
                Assert.Equal(60d, header.ActualHeight);
                Assert.Equal(60d, footer.ActualHeight);
                Assert.Equal(100d, aside.ActualWidth);
                Assert.True(main.ActualWidth > 200);
                Assert.True(main.ActualHeight > 0);
            }
            finally
            {
                window.Close();
            }

            var row = new ElRow { Width = 240, Gutter = 0 };
            var col1 = new ElCol { Span = 12, Child = new Border() };
            var col2 = new ElCol { Span = 12, Child = new Border() };
            var col3 = new ElCol { Span = 12, Offset = 6, Child = new Border() };
            row.Children.Add(col1);
            row.Children.Add(col2);
            row.Children.Add(col3);
            var rowWindow = Wpf.ShowOffscreen(row, 260, 200);
            try
            {
                Wpf.DoEvents();
                row.UpdateLayout();
                Assert.Equal(120d, col1.ActualWidth, 1);
                Assert.Equal(120d, col2.ActualWidth, 1);
                Assert.Equal(120d, col3.ActualWidth, 1);
                Assert.True(col3.TranslatePoint(new Point(0, 0), row).Y >= col1.ActualHeight - 1);
            }
            finally
            {
                rowWindow.Close();
            }
        });
    }

    [Fact]
    public void V2Controls_ShouldApplyDataAndDefaultStyles()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var table = new ElTableV2();
            table.Columns.Add(new ElTableColumn { Header = "名称", BindingPath = "Name" });
            var rows = new[] { new { Name = "A" }, new { Name = "B" } };
            table.Data = rows;
            Assert.Same(rows, table.ItemsSource);

            var tree = new ElTreeV2();
            tree.Data = new[] { new ElTreeNode { Label = "根" } };
            Assert.Single(tree.Nodes);
            Assert.Single(tree.VisibleNodes);

            var select = new ElSelectV2();
            var options = new[] { "甲", "乙" };
            select.Data = options;
            Assert.Same(options, select.ItemsSource);

            var window = Wpf.ShowOffscreen(new StackPanel
            {
                Children = { table, tree, select },
            }, 500, 420);
            try
            {
                Wpf.DoEvents();
                Assert.NotNull(table.Template); // 诊断：若失败查看下方消息
                Assert.NotNull(tree.Template);
                Assert.NotNull(select.Template);
                Assert.IsType<Style>(table.Style);
                Assert.IsType<Style>(tree.Style);
                Assert.IsType<Style>(select.Style);
            }
            finally
            {
                window.Close();
            }
        });
    }

    [Fact]
    public void Affix_BottomPlacement_ShouldPinWithinViewport()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var affix = new ElAffix
            {
                Placement = ElAffixPlacement.Bottom,
                Offset = 8,
                Content = new Border { Width = 80, Height = 24 },
            };
            Assert.Equal(ElAffixPlacement.Bottom, affix.Placement);
            var panel = new StackPanel();
            for (var i = 0; i < 12; i++)
            {
                panel.Children.Add(new TextBlock { Text = $"行 {i}", Height = 24 });
            }

            panel.Children.Add(affix);
            var viewer = new ScrollViewer { Height = 120, Width = 200, Content = panel };
            var window = Wpf.ShowOffscreen(viewer, 240, 160);
            try
            {
                Wpf.DoEvents();
                viewer.UpdateLayout();
                var presenter = affix.Template?.FindName(ElAffix.PartContent, affix) as ContentPresenter;
                Assert.NotNull(presenter);
                var transform = presenter!.RenderTransform as TranslateTransform;
                Assert.NotNull(transform);
                Assert.True(transform!.Y < 0, $"底部固钉应向上平移钳制，实际 Y={transform.Y}");
            }
            finally
            {
                window.Close();
            }
        });
    }

    [Fact]
    public void Rate_ShouldApplyCustomColorsAndVoidColor()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var rate = new ElRate { Max = 5, Value = 3 };
            var brushes = new List<Brush>
            {
                Brushes.Red,
                Brushes.Orange,
                Brushes.Green,
            };
            rate.Colors = brushes;
            rate.VoidColor = Brushes.Gray;
            rate.DisabledVoidColor = Brushes.LightGray;
            Assert.Same(brushes, rate.Colors);
            Assert.Same(Brushes.Gray, rate.VoidColor);
            Assert.Same(Brushes.LightGray, rate.DisabledVoidColor);

            var window = Wpf.ShowOffscreen(rate, 300, 120);
            try
            {
                Wpf.DoEvents();
                Assert.NotNull(rate.Template);
            }
            finally
            {
                window.Close();
            }
        });
    }

    [Fact]
    public void SegmentedItem_ShouldTrackPressedState()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var item = new ElSegmentedItem { Content = "日" };
            Assert.False(item.IsPressed);
            var window = Wpf.ShowOffscreen(item, 120, 60);
            try
            {
                Wpf.DoEvents();
                item.RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice, 0, MouseButton.Left)
                {
                    RoutedEvent = UIElement.MouseLeftButtonDownEvent,
                    Source = item,
                });
                Assert.True(item.IsPressed);
                item.RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice, 0, MouseButton.Left)
                {
                    RoutedEvent = UIElement.MouseLeftButtonUpEvent,
                    Source = item,
                });
                Assert.False(item.IsPressed);
            }
            finally
            {
                window.Close();
            }
        });
    }

    [Fact]
    public void ThemeStore_ShouldExposeFluentThemeAndApply()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            Assert.Contains(ElThemeStore.Themes, theme => theme.Name == "Fluent");
            Assert.True(ElThemeStore.TryFind("fluent", out var fluent));
            Assert.Same(ElThemes.Fluent, fluent);
            Assert.Equal(13, ElThemes.BuiltIn.Count);
            Assert.Contains(ElThemeStore.Themes, theme => theme.Name == "Midnight");
            Assert.Contains(ElThemeStore.Themes, theme => theme.Name == "Material");
            Assert.Contains(ElThemeStore.Themes, theme => theme.Name == "Carbon");
            Assert.Contains(ElThemeStore.Themes, theme => theme.Name == "Nord");
            Assert.Contains(ElThemeStore.Themes, theme => theme.Name == "Catppuccin");
            ElThemeStore.Apply("Fluent");
            Assert.Equal("Fluent", ElTheme.CurrentTheme.Name);
            ElThemeStore.Apply("Midnight");
            Assert.Equal("Midnight", ElTheme.CurrentTheme.Name);
            Assert.Equal(ElThemeMode.Dark, ElTheme.CurrentTheme.Mode);
            ElThemeStore.Apply("Material");
            Assert.Equal("Material", ElTheme.CurrentTheme.Name);
            Assert.Equal(ElThemeMode.Light, ElTheme.CurrentTheme.Mode);
            ElThemeStore.Apply("Carbon");
            Assert.Equal("Carbon", ElTheme.CurrentTheme.Name);
            Assert.Equal(ElThemeMode.Light, ElTheme.CurrentTheme.Mode);
            ElThemeStore.Apply("Nord");
            Assert.Equal("Nord", ElTheme.CurrentTheme.Name);
            Assert.Equal(ElThemeMode.Dark, ElTheme.CurrentTheme.Mode);
            ElThemeStore.Apply("Catppuccin");
            Assert.Equal("Catppuccin", ElTheme.CurrentTheme.Name);
            Assert.Equal(ElThemeMode.Dark, ElTheme.CurrentTheme.Mode);
            ElThemeStore.Apply("Light");
            Assert.Equal("Light", ElTheme.CurrentTheme.Name);
        });
    }

    [Fact]
    public void Locales_ShouldIncludeAdditionalBuiltInLanguages()
    {
        Assert.Same(ElLocale.ZhTW, ElLocale.FromName("zh-TW"));
        Assert.Same(ElLocale.ZhTW, ElLocale.FromName("zh-HK"));
        Assert.Same(ElLocale.ZhCN, ElLocale.FromName("zh-CN"));
        Assert.Same(ElLocale.JaJP, ElLocale.FromName("ja-JP"));
        Assert.Same(ElLocale.KoKR, ElLocale.FromName("ko-KR"));
        Assert.Same(ElLocale.FrFR, ElLocale.FromName("fr-FR"));
        Assert.Same(ElLocale.DeDE, ElLocale.FromName("de-DE"));
        Assert.Same(ElLocale.EsES, ElLocale.FromName("es-ES"));
        Assert.Equal("確定", ElLocale.ZhTW.ConfirmText);
        Assert.Equal("OK", ElLocale.JaJP.ConfirmText);
        Assert.Equal("확인", ElLocale.KoKR.ConfirmText);
        Assert.Equal("Annuler", ElLocale.FrFR.CancelText);
        Assert.Equal("Abbrechen", ElLocale.DeDE.CancelText);
        Assert.Equal("Cancelar", ElLocale.EsES.CancelText);
        Assert.Equal("請輸入後按 Enter 新增", ElLocale.ZhTW.InputTagPlaceholder);
        Assert.Equal("入力して Enter で追加", ElLocale.JaJP.InputTagPlaceholder);
    }
}
