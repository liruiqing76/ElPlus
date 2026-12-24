using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using ElPlus.Icons;
using Path = System.Windows.Shapes.Path;

namespace ElPlus.Tests;

/// <summary>P2 对齐缺口（L-01 ~ L-05）行为测试。</summary>
public class P2FixTests
{
    private sealed class Row
    {
        public int Id { get; set; }

        public string Name { get; set; } = string.Empty;

        public int Age { get; set; }
    }

    private static void WithWindow(UIElement content, Action<Window> assert, double width = 360, double height = 220)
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

    // L-01：Select 前缀 / 后缀 / 清除图标
    [Fact]
    public void L01_Select_Icons_ShouldBindToTemplate()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var select = new ElSelect
            {
                PrefixIcon = ElIcons.Search,
                SuffixIcon = ElIcons.ArrowUp,
                ClearIcon = ElIcons.CircleCloseFilled,
            };
            Assert.Same(ElIcons.ArrowDown, new ElSelect().SuffixIcon);
            Assert.Same(ElIcons.CircleClose, new ElSelect().ClearIcon);
            Assert.Null(new ElSelect().PrefixIcon);

            WithWindow(select, _ =>
            {
                var prefix = select.Template.FindName("PART_PrefixIcon", select) as Path;
                var arrow = select.Template.FindName("PART_Arrow", select) as Path;
                Assert.NotNull(prefix);
                Assert.NotNull(arrow);
                Assert.Equal(Visibility.Visible, prefix!.Visibility);
                Assert.Same(ElIcons.Search, prefix.Data);
                Assert.Same(ElIcons.ArrowUp, arrow!.Data);

                select.PrefixIcon = null;
                Wpf.DoEvents();
                Assert.Equal(Visibility.Collapsed, prefix.Visibility);
            });
        });
    }

    // L-02：Switch 轨道图标与 InputNumber 步进图标
    [Fact]
    public void L02_SwitchAndInputNumber_IconProperties_ShouldRender()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var toggle = new ElSwitch
            {
                IsChecked = true,
                ActiveIcon = ElIcons.Check,
                InactiveIcon = ElIcons.Close,
            };
            WithWindow(toggle, _ =>
            {
                var active = toggle.Template.FindName(ElSwitch.PartActiveIcon, toggle) as Path;
                var inactive = toggle.Template.FindName(ElSwitch.PartInactiveIcon, toggle) as Path;
                Assert.NotNull(active);
                Assert.NotNull(inactive);
                Assert.Equal(Visibility.Visible, active!.Visibility);
                Assert.Equal(Visibility.Collapsed, inactive!.Visibility);
                Assert.Same(ElIcons.Check, active.Data);
                Assert.Same(ElIcons.Close, inactive.Data);

                toggle.IsChecked = false;
                Wpf.DoEvents();
                Assert.Equal(Visibility.Collapsed, active.Visibility);
                Assert.Equal(Visibility.Visible, inactive.Visibility);
            });

            var number = new ElInputNumber
            {
                IncreaseIcon = ElIcons.ArrowUp,
                DecreaseIcon = ElIcons.ArrowDown,
            };
            Assert.Same(ElIcons.CaretTop, new ElInputNumber().IncreaseIcon);
            Assert.Same(ElIcons.CaretBottom, new ElInputNumber().DecreaseIcon);
            WithWindow(number, _ =>
            {
                var icons = M4TestUtil.FindDescendants<ElIcon>(number);
                Assert.Contains(icons, icon => ReferenceEquals(icon.Data, ElIcons.ArrowUp));
                Assert.Contains(icons, icon => ReferenceEquals(icon.Data, ElIcons.ArrowDown));
            });
        });
    }

    // L-03：日期时间组件缺失属性
    [Fact]
    public void L03_DateAndTimeProperties_ShouldWork()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var picker = new ElDatePicker
            {
                Type = ElDatePickerType.DateRange,
                StartPlaceholder = "开始日期",
                EndPlaceholder = "结束日期",
                RangeSeparator = " 至 ",
                ValueFormat = "yyyy/MM/dd",
            };
            Assert.Equal("开始日期 至 结束日期", picker.EffectivePlaceholder);
            picker.Value = new DateTime(2026, 12, 24);
            picker.EndValue = new DateTime(2026, 12, 26);
            Assert.Equal("2026/12/24 至 2026/12/26", picker.ValueText);
            Assert.Equal("yyyy/MM/dd", picker.ValueFormat);

            var select = new ElTimeSelect
            {
                Format = "HH:mm",
                ValueFormat = "HH时mm分",
                Value = new TimeSpan(9, 30, 0),
            };
            Assert.Equal("09时30分", select.FormattedValue);
            Assert.True(select.Editable);
            Assert.Null(select.PopperClass);

            var calendar = new ElCalendar
            {
                Value = new DateTime(2026, 12, 24),
                CellClassName = date => date.Day == 24 ? "marked" : string.Empty,
            };
            Assert.Equal("marked", calendar.Cells.Single(cell => cell.Date.Day == 24 && cell.IsCurrent).ClassName);
            Assert.Equal(string.Empty, calendar.Cells.First(cell => cell.Date.Day != 24).ClassName);
        });
    }

    // L-04：Tooltip 事件与附加类名；Dialog / Drawer 关闭图标
    [Fact]
    public void L04_OverlayEventsAndOptions_ShouldWork()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            using var host = new OverlayTestHost();
            var tooltip = new ElTooltip
            {
                Tip = "提示",
                Content = new Button { Content = "触发" },
                ShowAfter = 0,
                HideAfter = 0,
                PopperClass = "custom-tip",
            };
            var opened = 0;
            var closed = 0;
            tooltip.Opened += (_, _) => opened++;
            tooltip.Closed += (_, _) => closed++;
            Canvas.SetLeft(tooltip, 100);
            Canvas.SetTop(tooltip, 100);
            host.Root.Children.Add(tooltip);
            host.Pump();

            tooltip.IsOpen = true;
            host.Pump();
            Assert.Equal(1, opened);
            Assert.Contains(host.OverlayContents, content => Equals(content.Tag, "custom-tip"));

            tooltip.IsOpen = false;
            host.Pump();
            Assert.Equal(1, closed);
            Assert.True(tooltip.Teleported);
            Assert.True(tooltip.Persistent);

            var popover = new ElPopover
            {
                Title = "标题",
                Body = "正文",
                Content = new Button { Content = "点我" },
                PopperClass = "custom-pop",
            };
            var popoverOpened = 0;
            var popoverClosed = 0;
            popover.Opened += (_, _) => popoverOpened++;
            popover.Closed += (_, _) => popoverClosed++;
            Canvas.SetLeft(popover, 120);
            Canvas.SetTop(popover, 180);
            host.Root.Children.Add(popover);
            host.Pump();
            popover.IsOpen = true;
            host.Pump();
            Assert.Equal(1, popoverOpened);
            Assert.Contains(host.OverlayContents, content => Equals(content.Tag, "custom-pop"));
            popover.IsOpen = false;
            host.Pump();
            Assert.Equal(1, popoverClosed);

            var dialog = new ElDialog();
            var drawer = new ElDrawer();
            Assert.Same(ElIcons.Close, dialog.CloseIcon);
            Assert.Same(ElIcons.Close, drawer.CloseIcon);
            Assert.Same(ElIcons.Close, new ElMessageBoxOptions().CloseIcon);

            var clicked = 0;
            var messageHandle = ElMessage.Show(new ElMessageOptions
            {
                Text = "可点击",
                Duration = 0,
                CustomClass = "msg-x",
                OnClick = _ => clicked++,
                Owner = host.Window,
            });
            host.Pump();
            var messageItem = Assert.IsType<ContentControl>(Assert.IsType<StackPanel>(host.OverlayContents.Single()).Children[0]);
            Assert.Equal("msg-x", messageItem.Tag);
            messageItem.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent));
            Assert.Equal(1, clicked);
            messageHandle.Close();
            host.Pump();
        });
    }

    // L-05：Table / Tree / Carousel / Collapse 命令式 API 与事件
    [Fact]
    public void L05_ImperativeApisAndTwoWayExpandedNames_ShouldWork()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var rows = new List<Row>
            {
                new() { Id = 1, Name = "甲", Age = 30 },
                new() { Id = 2, Name = "乙", Age = 20 },
            };
            var table = new ElTable { ItemsSource = rows, ShowSelection = true };
            table.Columns.Add(new ElTableColumn { Header = "姓名", BindingPath = "Name", Width = 80, Sortable = true });
            table.Columns.Add(new ElTableColumn { Header = "年龄", BindingPath = "Age", Width = 80, Sortable = true });
            var sorts = new List<ElTableSortEventArgs>();
            table.SortChanged += (_, args) => sorts.Add(args);

            table.Sort("Age");
            Wpf.DoEvents();
            Assert.Equal("Age", table.SortColumn?.BindingPath);
            Assert.Equal(ElTableSortOrder.Ascending, table.SortOrder);
            Assert.Single(sorts);

            table.ClearSort();
            Wpf.DoEvents();
            Assert.Null(table.SortColumn);
            Assert.Equal(ElTableSortOrder.None, table.SortOrder);
            Assert.Equal(2, sorts.Count);
            Assert.Null(sorts[1].Column);

            table.ToggleRowSelection(rows[0]);
            Assert.Single(table.SelectedItems!.Cast<object?>());
            table.ToggleAllSelection();
            Assert.Equal(2, table.SelectedItems!.Cast<object?>().Count());
            table.ToggleAllSelection();
            Assert.Empty(table.SelectedItems!.Cast<object?>());
            table.ToggleRowExpansion(rows[0]);
            Assert.NotNull(table);

            var collapse = new ElCollapse();
            var first = new ElCollapseItem { Name = "a", Header = "A" };
            var second = new ElCollapseItem { Name = "b", Header = "B" };
            collapse.Items.Add(first);
            collapse.Items.Add(second);
            collapse.ExpandedNames = new[] { "b" };
            Assert.False(first.IsExpanded);
            Assert.True(second.IsExpanded);
            var meta = (FrameworkPropertyMetadata)ElCollapse.ExpandedNamesProperty.GetMetadata(typeof(ElCollapse));
            Assert.True(meta.BindsTwoWayByDefault);
            var collapseChanges = 0;
            collapse.ExpandedChanged += (_, _) => collapseChanges++;
            collapse.ToggleItem(second);
            Assert.Empty(collapse.ExpandedNames);
            Assert.Equal(1, collapseChanges);

            var tree = new ElTree { Checkable = true };
            var parent = new ElTreeNode { Label = "A", Value = "a" };
            parent.Children.Add(new ElTreeNode { Label = "A1", Value = "a1" });
            parent.Children.Add(new ElTreeNode { Label = "A2", Value = "a2" });
            var other = new ElTreeNode { Label = "B", Value = "b" };
            tree.Nodes.Add(parent);
            tree.Nodes.Add(other);
            tree.SetCheckedKeys(new object[] { "a1" });
            Assert.Single(tree.GetCheckedNodes());
            Assert.Equal("a1", tree.GetCheckedNodes()[0].EffectiveValue);
            Assert.True(parent.IsIndeterminate);
            Assert.Contains("a", tree.GetHalfCheckedKeys());
            tree.SetChecked(parent, true);
            Assert.True(parent.IsChecked);
            Assert.All(parent.Children, child => Assert.True(child.IsChecked));
            Assert.Empty(tree.GetHalfCheckedNodes());

            var expandedCount = 0;
            var collapsedCount = 0;
            tree.NodeExpanded += (_, _) => expandedCount++;
            tree.NodeCollapsed += (_, _) => collapsedCount++;
            tree.SetExpanded(parent, true);
            Assert.True(parent.IsExpanded);
            Assert.Contains(parent.Children[0], tree.VisibleNodes);
            Assert.Equal(1, expandedCount);
            tree.CollapseAll();
            Assert.False(parent.IsExpanded);
            tree.ExpandAll();
            Assert.True(parent.IsExpanded);
            tree.Filter("B");
            Assert.Equal(new[] { other }, tree.VisibleNodes.ToArray());

            var carousel = new ElCarousel();
            var slide1 = new ElCarouselItem { Name = "one", Content = "一" };
            var slide2 = new ElCarouselItem { Name = "two", Content = "二" };
            carousel.Items.Add(slide1);
            carousel.Items.Add(slide2);
            carousel.SetActiveItem("two");
            Assert.Equal(1, carousel.ActiveIndex);
            carousel.SetActiveItem(slide1);
            Assert.Equal(0, carousel.ActiveIndex);
            carousel.SetActiveItem(1);
            Assert.Equal(1, carousel.ActiveIndex);
        });
    }
}
