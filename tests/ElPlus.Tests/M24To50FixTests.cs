using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;

namespace ElPlus.Tests;

/// <summary>M-24 ~ M-50 剩余缺口修复测试。</summary>
public class M24To50FixTests
{
    private sealed class Item
    {
        public int Id { get; set; }

        public string Name { get; set; } = string.Empty;

        public bool Disabled { get; set; }
    }

    private sealed class TreeNodeData
    {
        public string Id { get; set; } = string.Empty;

        public string Name { get; set; } = string.Empty;
    }

    private static void WithWindow(UIElement content, Action<Window> assert, double width = 420, double height = 260)
    {
        var window = Wpf.ShowOffscreen(content, width, height);
        try
        {
            assert(window);
        }
        finally
        {
            window.Close();
            Wpf.DoEvents();
        }
    }

    [Fact]
    public void M26_Select_ItemsSourceCollectionChange_ShouldRebuildEntries()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var source = new ObservableCollection<Item>
            {
                new Item { Id = 1, Name = "甲" },
                new Item { Id = 2, Name = "乙" },
            };
            var select = new ElSelect { ItemsSource = source, DisplayMemberPath = "Name", ValueMemberPath = "Id" };
            WithWindow(select, _ =>
            {
                select.SelectedValue = 3;
                Assert.Equal("3", select.DisplayText);
                source.Add(new Item { Id = 3, Name = "丙" });
                Wpf.DoEvents();
                Assert.Equal("丙", select.DisplayText);
                select.SelectedValue = 4;
                Assert.Equal("4", select.DisplayText);
                source.RemoveAt(0);
                Wpf.DoEvents();
                Assert.Equal("4", select.DisplayText);
            });
        });
    }

    [Fact]
    public void M28_M29_Slider_StepStrictlyFalse_AndRangeAssignmentOrder()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var slider = new ElSlider { Min = 0, Max = 10, Step = 3, StepStrictly = false };
            WithWindow(slider, _ =>
            {
                M4TestUtil.RaiseKey(slider, Key.End);
                Assert.Equal(10d, slider.Value);
            });

            var range = new ElSlider { Range = true, Value = 20, EndValue = 80 };
            Assert.Equal(20d, range.Value);
            Assert.Equal(80d, range.EndValue);

            var ordered = new ElSlider { Range = true, EndValue = 80, Value = 20 };
            Assert.Equal(20d, ordered.Value);
            Assert.Equal(80d, ordered.EndValue);
        });
    }

    [Fact]
    public void M32_RadioAndCheckboxGroups_ShouldSyncNestedChildren()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var group = new ElRadioGroup { SelectedValue = "b" };
            var stack = new StackPanel();
            var a = new ElRadio { Content = "A", Value = "a" };
            var b = new ElRadio { Content = "B", Value = "b" };
            stack.Children.Add(a);
            stack.Children.Add(b);
            group.Children.Add(stack);
            Assert.True(b.IsChecked);
            Assert.False(a.IsChecked);

            group.SelectedValue = "a";
            Assert.True(a.IsChecked);
            Assert.False(b.IsChecked);

            var checkboxGroup = new ElCheckboxGroup { SelectedValues = new object[] { "y" } };
            var wrap = new WrapPanel();
            var x = new ElCheckbox { Content = "X", Value = "x" };
            var y = new ElCheckbox { Content = "Y", Value = "y" };
            wrap.Children.Add(x);
            wrap.Children.Add(y);
            checkboxGroup.Children.Add(wrap);
            Assert.True(y.IsChecked);
            Assert.False(x.IsChecked);

            checkboxGroup.SelectedValues = new object[] { "x" };
            Assert.True(x.IsChecked);
            Assert.False(y.IsChecked);
        });
    }

    [Fact]
    public void M36_M37_MessageAndNotification_OnClick_ShouldNotConflictWithClose()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            using var host = new OverlayTestHost();
            var clicks = 0;
            var handle = ElMessage.Show(new ElMessageOptions
            {
                Text = "可点击",
                Duration = 0,
                ShowClose = true,
                OnClick = _ => clicks++,
                Owner = host.Window,
            });
            host.Pump();
            var item = M4TestUtil.FindDescendant<ContentControl>(host.OverlayContents.Single());
            Assert.NotNull(item);
            item!.RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice, 0, MouseButton.Left)
            {
                RoutedEvent = UIElement.PreviewMouseLeftButtonUpEvent,
            });
            Assert.Equal(1, clicks);
            Assert.True(handle.IsOpen);

            var close = OverlayTestUtil.FindByName<ButtonBase>(host.OverlayContents.Single(), "PART_Close");
            Assert.NotNull(close);
            OverlayTestUtil.Click(close!);
            host.Pump();
            Assert.Equal(1, clicks);
            Assert.False(handle.IsOpen);

            var notificationClicks = 0;
            var notification = ElNotification.Show(new ElNotificationOptions
            {
                Title = "标题",
                Message = "内容",
                Duration = 0,
                ShowClose = true,
                OnClick = _ => notificationClicks++,
                Owner = host.Window,
            });
            host.Pump();
            var notificationSurface = host.OverlayContents.Last();
            var notificationItem = M4TestUtil.FindDescendant<ContentControl>(notificationSurface);
            Assert.NotNull(notificationItem);
            notificationItem!.RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice, 0, MouseButton.Left)
            {
                RoutedEvent = UIElement.PreviewMouseLeftButtonUpEvent,
            });
            Assert.Equal(1, notificationClicks);
            Assert.True(notification.IsOpen);
        });
    }

    [Fact]
    public void M41_MessageBox_ShowIconFalse_ShouldHideIcon()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            using var host = new OverlayTestHost();
            _ = ElMessageBox.AlertAsync("正文", "标题", new ElMessageBoxOptions
            {
                Owner = host.Window,
                ShowIcon = false,
            });
            host.Pump();
            var icon = OverlayTestUtil.FindByName<FrameworkElement>(host.OverlayContents.Single(), "PART_Icon");
            Assert.NotNull(icon);
            Assert.Equal(Visibility.Collapsed, icon!.Visibility);
        });
    }

    [Fact]
    public void M44_Tabs_Bottom_ShouldSwapRowHeights()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var tabs = new ElTabs { TabPosition = ElTabsPosition.Bottom, Height = 200 };
            tabs.Items.Add(new ElTabPane { Name = "a", Header = "A", Content = "内容" });
            WithWindow(tabs, _ =>
            {
                var headers = M4TestUtil.FindDescendant<ItemsControl>(tabs)!;
                var headerBar = VisualTreeHelper.GetParent(headers) as Grid;
                var grid = VisualTreeHelper.GetParent(headerBar!) as Grid;
                Assert.NotNull(grid);
                Assert.Equal(new GridLength(1, GridUnitType.Star), grid!.RowDefinitions[0].Height);
                Assert.Equal(GridLength.Auto, grid.RowDefinitions[1].Height);
            });
        });
    }

    [Fact]
    public void M45_Carousel_ArrowHover_And_IndicatorTemplateReset()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var carousel = new ElCarousel { Arrow = ElCarouselArrow.Hover };
            carousel.Items.Add(new ElCarouselItem { Content = "一" });
            carousel.Items.Add(new ElCarouselItem { Content = "二" });
            var template = new DataTemplate();
            carousel.IndicatorTemplate = template;
            WithWindow(carousel, _ =>
            {
                var prev = carousel.Template.FindName("PART_Prev", carousel) as ButtonBase;
                Assert.NotNull(prev);
                Assert.Equal(Visibility.Collapsed, prev!.Visibility);

                carousel.IndicatorTemplate = null;
                Wpf.DoEvents();
                var indicators = M4TestUtil.FindDescendant<ItemsControl>(carousel);
                Assert.NotNull(indicators);
                Assert.NotSame(template, indicators!.ItemTemplate);
            });
        });
    }

    [Fact]
    public void M46_Pagination_SizesItemsSource_ShouldStayStable()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var pagination = new ElPagination { Total = 100, PageSize = 10 };
            WithWindow(pagination, _ =>
            {
                var sizes = pagination.Template.FindName(ElPagination.PartSizes, pagination) as ElSelect;
                Assert.NotNull(sizes);
                var first = sizes!.ItemsSource;
                pagination.CurrentPage = 2;
                Wpf.DoEvents();
                Assert.Same(first, sizes.ItemsSource);
            });
        });
    }

    [Fact]
    public void M47_Backtop_Margin_ShouldClearWhenPositionResetToNaN()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var backtop = new ElBacktop { Right = 20, Bottom = 20 };
            Assert.NotEqual(DependencyProperty.UnsetValue, backtop.ReadLocalValue(FrameworkElement.MarginProperty));
            backtop.Right = double.NaN;
            backtop.Bottom = double.NaN;
            Assert.Equal(DependencyProperty.UnsetValue, backtop.ReadLocalValue(FrameworkElement.MarginProperty));
        });
    }

    [Fact]
    public void M48_Collapse_Accordion_And_ExternalExpandedSync()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var collapse = new ElCollapse { Accordion = true };
            var a = new ElCollapseItem { Name = "a", Header = "A" };
            var b = new ElCollapseItem { Name = "b", Header = "B" };
            collapse.Items.Add(a);
            collapse.Items.Add(b);
            collapse.ExpandedNames = new[] { "a", "b" };
            Assert.True(a.IsExpanded);
            Assert.False(b.IsExpanded);
            Assert.Equal(new[] { "a" }, collapse.ExpandedNames);

            b.IsExpanded = true;
            Assert.False(a.IsExpanded);
            Assert.Equal(new[] { "b" }, collapse.ExpandedNames);

            var multi = new ElCollapse();
            var c = new ElCollapseItem { Name = "c", Header = "C" };
            var d = new ElCollapseItem { Name = "d", Header = "D" };
            multi.Items.Add(c);
            multi.Items.Add(d);
            c.IsExpanded = true;
            d.IsExpanded = true;
            multi.Accordion = true;
            Assert.Single(new[] { c, d }, item => item.IsExpanded);
        });
    }

    [Fact]
    public void M49_Segmented_DisabledMemberPathCleared_ShouldReenableContainers()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var segmented = new ElSegmented
            {
                ItemsSource = new[]
                {
                    new Item { Name = "A" },
                    new Item { Name = "B", Disabled = true },
                },
                DisabledMemberPath = "Disabled",
            };
            WithWindow(segmented, _ =>
            {
                var containers = M4TestUtil.FindDescendants<ElSegmentedItem>(segmented).ToList();
                Assert.Equal(2, containers.Count);
                Assert.False(containers[1].IsEnabled);
                segmented.DisabledMemberPath = null;
                Wpf.DoEvents();
                Assert.All(containers, container => Assert.True(container.IsEnabled));
            });
        });
    }

    [Fact]
    public void M50_Tree_ExternalExpand_TimelineTemplate_And_DescriptionsSpan()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var tree = new ElTree { Accordion = true };
            var parent = new ElTreeNode { Label = "父", Value = "p" };
            parent.Children.Add(new ElTreeNode { Label = "子", Value = "c" });
            var other = new ElTreeNode { Label = "其他", Value = "o" };
            other.Children.Add(new ElTreeNode { Label = "其他子", Value = "oc" });
            tree.Nodes.Add(parent);
            tree.Nodes.Add(other);
            parent.IsExpanded = true;
            Assert.Contains(tree.VisibleNodes, node => Equals(node.Value, "c"));
            other.IsExpanded = true;
            Assert.False(parent.IsExpanded);

            var timeline = new ElTimeline();
            var timelineItem = new ElTimelineItem { Content = "事件" };
            timeline.Items.Add(timelineItem);
            Assert.False(timelineItem.HasNodeTemplate);
            timelineItem.NodeTemplate = new DataTemplate();
            Assert.True(timelineItem.HasNodeTemplate);

            var descriptions = new ElDescriptions { Column = 2 };
            var first = new ElDescriptionsItem { Label = "A", Content = "1" };
            var second = new ElDescriptionsItem { Label = "B", Content = "2" };
            descriptions.Items.Add(first);
            descriptions.Items.Add(second);
            WithWindow(descriptions, _ =>
            {
                first.Span = 2;
                Wpf.DoEvents();
                var panel = M4TestUtil.FindDescendant<Panel>(descriptions);
                Assert.NotNull(panel);
                Assert.True(first.Span == 2);
            });
        });
    }
}
