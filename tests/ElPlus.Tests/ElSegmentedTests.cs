using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;

namespace ElPlus.Tests;

public class ElSegmentedTests
{
    [Fact]
    public void Defaults_ShouldBeExpected()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var segmented = new ElSegmented();
            Assert.Equal(ElSegmentedDirection.Horizontal, segmented.Direction);
            Assert.False(segmented.Block);
            Assert.Null(segmented.Size);
            Assert.Equal(SelectionMode.Single, segmented.SelectionMode);
            Assert.Equal(-1, segmented.SelectedIndex);
        });
    }

    [Fact]
    public void SelectedItem_ShouldUpdateContainerVisuals()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var first = new ElSegmentedItem { Content = "日报" };
            var second = new ElSegmentedItem { Content = "周报" };
            var segmented = new ElSegmented();
            segmented.Items.Add(first);
            segmented.Items.Add(second);
            var window = Wpf.ShowOffscreen(segmented, 360, 120);
            try
            {
                Wpf.DoEvents();
                var firstRoot = Assert.IsType<Border>(first.Template!.FindName("PART_Root", first));
                var secondRoot = Assert.IsType<Border>(second.Template!.FindName("PART_Root", second));
                Assert.Null(firstRoot.Background);
                Assert.Null(secondRoot.Background);

                segmented.SelectedIndex = 1;
                Wpf.DoEvents();
                Assert.False(first.IsSelected);
                Assert.True(second.IsSelected);
                Assert.Equal(ColorOf("ElBrushPrimary"), ColorOf(secondRoot.Background));
                Assert.Null(firstRoot.Background);

                segmented.SelectedIndex = 0;
                Wpf.DoEvents();
                Assert.True(first.IsSelected);
                Assert.Equal(ColorOf("ElBrushPrimary"), ColorOf(firstRoot.Background));
                Assert.Null(secondRoot.Background);

                // 选中且禁用：背景改为 primary-light-5
                first.IsEnabled = false;
                Wpf.DoEvents();
                Assert.Equal(ColorOf("ElBrushPrimaryLight5"), ColorOf(firstRoot.Background));

                first.IsEnabled = true;
                Wpf.DoEvents();
                Assert.Equal(ColorOf("ElBrushPrimary"), ColorOf(firstRoot.Background));
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void ItemsSource_ShouldGenerateSegmentedItems_AndRaiseSelectionChanged()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var segmented = new ElSegmented { ItemsSource = new[] { "日报", "周报", "月报" } };
            var changes = new List<int>();
            segmented.SelectionChanged += (_, e) =>
            {
                if (e.AddedItems.Count > 0)
                {
                    changes.Add(segmented.SelectedIndex);
                }
            };
            var window = Wpf.ShowOffscreen(segmented, 360, 120);
            try
            {
                Wpf.DoEvents();
                var container0 = Assert.IsType<ElSegmentedItem>(segmented.ItemContainerGenerator.ContainerFromIndex(0));
                var container2 = Assert.IsType<ElSegmentedItem>(segmented.ItemContainerGenerator.ContainerFromIndex(2));
                Assert.Equal("日报", container0.Content);
                Assert.Equal("月报", container2.Content);

                segmented.SelectedIndex = 2;
                Wpf.DoEvents();
                Assert.True(container2.IsSelected);
                Assert.Equal("月报", segmented.SelectedItem);
                Assert.Contains(2, changes);

                segmented.SelectedItem = "周报";
                Wpf.DoEvents();
                Assert.Equal(1, segmented.SelectedIndex);
                Assert.True(Assert.IsType<ElSegmentedItem>(segmented.ItemContainerGenerator.ContainerFromIndex(1)).IsSelected);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void Block_ShouldStretchAndEqualizeItemWidths()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var segmented = new ElSegmented
            {
                ItemsSource = new[] { "日报", "周报", "月报" },
                Block = true,
            };
            var window = Wpf.ShowOffscreen(segmented, 360, 120);
            try
            {
                Wpf.DoEvents();
                Assert.Equal(HorizontalAlignment.Stretch, segmented.HorizontalAlignment);
                var panel = Assert.IsType<UniformGrid>(segmented.ItemsPanel.LoadContent());
                Assert.Equal(1, panel.Rows);
                Assert.True(segmented.ActualWidth > 300, $"Block 应撑满窗口内容区，实际 {segmented.ActualWidth}");

                var widths = new List<double>();
                for (var i = 0; i < 3; i++)
                {
                    var container = Assert.IsType<ElSegmentedItem>(segmented.ItemContainerGenerator.ContainerFromIndex(i));
                    widths.Add(container.ActualWidth);
                }

                // 容器减去 2px 左右内边距后三等分
                var expected = (segmented.ActualWidth - 4) / 3;
                foreach (var width in widths)
                {
                    Assert.InRange(width, expected - 1, expected + 1);
                }

                segmented.Block = false;
                Wpf.DoEvents();
                Assert.Equal(HorizontalAlignment.Left, segmented.HorizontalAlignment);
                Assert.IsType<StackPanel>(segmented.ItemsPanel.LoadContent());
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void Vertical_ShouldStackItems_AndApplyVerticalPadding()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var segmented = new ElSegmented
            {
                ItemsSource = new[] { "日报", "周报", "月报" },
                Direction = ElSegmentedDirection.Vertical,
            };
            var window = Wpf.ShowOffscreen(segmented, 260, 260);
            try
            {
                Wpf.DoEvents();
                var panel = Assert.IsType<StackPanel>(segmented.ItemsPanel.LoadContent());
                Assert.Equal(Orientation.Vertical, panel.Orientation);

                var top0 = TopOf(segmented, 0);
                var top1 = TopOf(segmented, 1);
                var top2 = TopOf(segmented, 2);
                Assert.True(top0 < top1 && top1 < top2, $"垂直排列应自上而下：{top0} / {top1} / {top2}");

                var container0 = Item(segmented, 0);
                Assert.Equal(ElSegmentedDirection.Vertical, container0.Direction);
                Assert.Equal(new Thickness(11, 11, 11, 11), container0.Padding);

                // 运行时切换方向：已生成的子项同步更新内边距
                // （ItemsPanel 随方向切换，ItemsControl 可能重建容器，所以每次都重新取当前容器）
                segmented.Direction = ElSegmentedDirection.Horizontal;
                Wpf.DoEvents();
                container0 = Item(segmented, 0);
                Assert.Equal(ElSegmentedDirection.Horizontal, container0.Direction);
                Assert.Equal(new Thickness(11, 0, 11, 0), container0.Padding);
                segmented.Direction = ElSegmentedDirection.Vertical;
                Wpf.DoEvents();
                container0 = Item(segmented, 0);
                Assert.Equal(ElSegmentedDirection.Vertical, container0.Direction);
                Assert.Equal(new Thickness(11, 11, 11, 11), container0.Padding);

                segmented.Block = true;
                Wpf.DoEvents();
                var uniform = Assert.IsType<UniformGrid>(segmented.ItemsPanel.LoadContent());
                Assert.Equal(1, uniform.Columns);
                Assert.Equal(0, uniform.Rows);
                var blockTop0 = TopOf(segmented, 0);
                var blockTop1 = TopOf(segmented, 1);
                Assert.True(blockTop0 < blockTop1, "垂直 Block 模式仍应自上而下排列");
                var blockItem0 = Item(segmented, 0);
                var blockItem1 = Item(segmented, 1);
                Assert.Equal(blockItem0.ActualWidth, blockItem1.ActualWidth, 0.5);
                Assert.InRange(blockItem0.ActualWidth, segmented.ActualWidth - 5, segmented.ActualWidth);

                segmented.Block = false;
                segmented.Size = ElSize.Small;
                Wpf.DoEvents();
                Assert.Equal(new Thickness(7, 7, 7, 7), Item(segmented, 0).Padding);

                segmented.Size = ElSize.Large;
                Wpf.DoEvents();
                var large = Item(segmented, 0);
                Assert.Equal(new Thickness(11, 11, 11, 11), large.Padding);
                Assert.Equal(16d, large.FontSize);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void Size_ShouldMapContainerAndItemTokens()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var segmented = new ElSegmented { ItemsSource = new[] { "日报", "周报" } };
            var window = Wpf.ShowOffscreen(segmented, 360, 120);
            try
            {
                Wpf.DoEvents();
                var container = Assert.IsType<ElSegmentedItem>(segmented.ItemContainerGenerator.ContainerFromIndex(0));
                Assert.Equal(32d, segmented.MinHeight);
                Assert.Equal(new Thickness(11, 0, 11, 0), container.Padding);
                Assert.Equal(14d, container.FontSize);

                segmented.Size = ElSize.Small;
                Wpf.DoEvents();
                Assert.Equal(24d, segmented.MinHeight);
                Assert.Equal(new Thickness(7, 0, 7, 0), container.Padding);
                Assert.Equal(14d, container.FontSize);

                segmented.Size = ElSize.Large;
                Wpf.DoEvents();
                Assert.Equal(40d, segmented.MinHeight);
                Assert.Equal(new Thickness(11, 0, 11, 0), container.Padding);
                Assert.Equal(16d, container.FontSize);

                // 通过 ElSizeScope 祖先作用域也能驱动分段控制器
                segmented.ClearValue(ElSegmented.SizeProperty);
                window.Content = null;
                Wpf.DoEvents();
                var scope = new StackPanel();
                scope.Children.Add(segmented);
                ElSizeScope.SetSize(scope, ElSize.Small);
                var scopeWindow = Wpf.ShowOffscreen(scope, 360, 120);
                try
                {
                    Wpf.DoEvents();
                    Assert.Equal(24d, segmented.MinHeight);
                    Assert.Equal(new Thickness(7, 0, 7, 0), container.Padding);
                }
                finally
                {
                    scopeWindow.Close();
                    Wpf.DoEvents();
                }
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void Item_ShouldShowDisabledStyle_AndKeepSelectionProgrammatic()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var disabled = new ElSegmentedItem { Content = "季报", IsEnabled = false };
            var normal = new ElSegmentedItem { Content = "月报" };
            var segmented = new ElSegmented();
            segmented.Items.Add(disabled);
            segmented.Items.Add(normal);
            var window = Wpf.ShowOffscreen(segmented, 360, 120);
            try
            {
                Wpf.DoEvents();
                Assert.False(disabled.IsEnabled);
                var content = Assert.IsType<ContentPresenter>(disabled.Template!.FindName("PART_Content", disabled));
                Assert.Equal(ColorOf("ElBrushTextPlaceholder"), ColorOf((Brush)content.GetValue(System.Windows.Documents.TextElement.ForegroundProperty)));
                Assert.Equal(Cursors.Hand, normal.Cursor);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    private static ElSegmentedItem Item(ElSegmented segmented, int index) =>
        Assert.IsType<ElSegmentedItem>(segmented.ItemContainerGenerator.ContainerFromIndex(index));

    private static double TopOf(ElSegmented segmented, int index)
    {
        var container = Item(segmented, index);
        return container.TranslatePoint(new Point(0, 0), segmented).Y;
    }

    private static Color ColorOf(string tokenKey) =>
        ColorOf(Assert.IsType<SolidColorBrush>(Application.Current!.TryFindResource(tokenKey)));

    private static Color ColorOf(Brush? brush) =>
        Assert.IsType<SolidColorBrush>(brush).Color;
}
