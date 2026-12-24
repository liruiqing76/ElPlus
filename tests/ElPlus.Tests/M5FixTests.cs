using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Path = System.Windows.Shapes.Path;

namespace ElPlus.Tests;

/// <summary>M5 对齐缺口修复（M-15 ~ M-23）行为测试。</summary>
public class M5FixTests
{
    private sealed class NodeData
    {
        public string Id { get; set; } = string.Empty;

        public string Name { get; set; } = string.Empty;
    }

    private sealed class TableRow
    {
        public int Id { get; set; }

        public string Name { get; set; } = string.Empty;

        public int Age { get; set; }
    }

    private static void WithWindow(UIElement content, Action<Window> assert, double width = 320, double height = 200)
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

    // M-15：Lazy 生效、Content 实时刷新、SelectedName 不选禁用面板
    [Fact]
    public void M15_Tabs_LazyAndContentRefresh_AndDisabledSelection()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var tabs = new ElTabs { Lazy = true };
            var a = new ElTabPane { Name = "a", Content = "A" };
            var b = new ElTabPane { Name = "b", Content = "B" };
            var c = new ElTabPane { Name = "c", Content = "C", IsDisabled = true };
            tabs.Items.Add(a);
            tabs.Items.Add(b);
            tabs.Items.Add(c);

            Assert.Equal("a", tabs.SelectedPane?.Name);
            Assert.True(a.HasLoaded);
            Assert.False(b.HasLoaded);
            Assert.False(c.HasLoaded);

            tabs.SelectedName = "b";
            Assert.Equal("b", tabs.SelectedPane?.Name);
            Assert.True(b.HasLoaded);

            tabs.SelectedName = "c";
            Assert.Equal("b", tabs.SelectedPane?.Name);
            Assert.Equal("b", tabs.SelectedName);

            var liveTabs = new ElTabs();
            var livePane = new ElTabPane { Name = "p", Content = "P1" };
            liveTabs.Items.Add(livePane);
            WithWindow(liveTabs, _ =>
            {
                var content = liveTabs.Template.FindName(ElTabs.PartContent, liveTabs) as ContentPresenter;
                Assert.NotNull(content);
                Assert.Equal("P1", content!.Content);
                livePane.Content = "P2";
                Assert.Equal("P2", content.Content);
            });
        });
    }

    // M-16：显式 ElStep.Status 不被 Active 覆盖
    [Fact]
    public void M16_Steps_ExplicitStatus_ShouldNotBeOverwrittenByActive()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var steps = new ElSteps { Active = 0 };
            var first = new ElStep { Title = "一" };
            var second = new ElStep { Title = "二" };
            steps.Items.Add(first);
            steps.Items.Add(second);

            Assert.Equal(ElStepStatus.Process, first.Status);
            Assert.Equal(ElStepStatus.Wait, second.Status);

            second.Status = ElStepStatus.Error;
            steps.Active = 1;
            Assert.Equal(ElStepStatus.Finish, first.Status);
            Assert.Equal(ElStepStatus.Error, second.Status);

            var third = new ElStep { Title = "三", Status = ElStepStatus.Success };
            steps.Items.Add(third);
            steps.Active = 2;
            Assert.Equal(ElStepStatus.Success, third.Status);
        });
    }

    // M-17：DefaultCheckedKeys 只应用一次、DefaultExpandAll 作用于新节点、Props 贯穿取值
    [Fact]
    public void M17_Tree_DefaultsApplyOnce_AndPropsResolveKeys()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var tree = new ElTree
            {
                Checkable = true,
                DefaultCheckedKeys = new object[] { "a" },
            };
            var a = new ElTreeNode { Label = "A", Value = "a" };
            var b = new ElTreeNode { Label = "B", Value = "b" };
            tree.Nodes.Add(a);
            tree.Nodes.Add(b);
            Assert.True(a.IsChecked);
            Assert.False(b.IsChecked);

            tree.ToggleCheck(a);
            Assert.False(a.IsChecked);
            var c = new ElTreeNode { Label = "C", Value = "c" };
            tree.Nodes.Add(c);
            Assert.False(a.IsChecked);
            Assert.False(c.IsChecked);

            var expandTree = new ElTree { DefaultExpandAll = true };
            var parent = new ElTreeNode { Label = "P", Value = "p" };
            parent.Children.Add(new ElTreeNode { Label = "PC", Value = "pc" });
            expandTree.Nodes.Add(parent);
            Assert.True(parent.IsExpanded);
            var newParent = new ElTreeNode { Label = "NP", Value = "np" };
            newParent.Children.Add(new ElTreeNode { Label = "NPC", Value = "npc" });
            expandTree.Nodes.Add(newParent);
            Assert.True(newParent.IsExpanded);

            var propsTree = new ElTree
            {
                Checkable = true,
                Props = new ElTreeProps { Label = "Name", Value = "Id" },
            };
            propsTree.LoadData(new[]
            {
                new NodeData { Id = "x1", Name = "节点一" },
                new NodeData { Id = "x2", Name = "节点二" },
            });
            Assert.Equal("节点一", propsTree.Nodes[0].Label);
            propsTree.CurrentNodeKey = "x2";
            Assert.Equal("节点二", propsTree.SelectedNode?.Label);
            propsTree.DefaultCheckedKeys = new object[] { "x1" };
            Assert.True(propsTree.Nodes[0].IsChecked);
            propsTree.SelectedValue = "x1";
            Assert.Equal("节点一", propsTree.SelectedNode?.Label);
        });
    }

    // M-18：Backtop 默认贴右下角；Affix 仅顶部固定（显式文档）
    [Fact]
    public void M18_Backtop_ShouldDefaultToBottomRight()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var backtop = new ElBacktop();
            Assert.Equal(HorizontalAlignment.Right, backtop.HorizontalAlignment);
            Assert.Equal(VerticalAlignment.Bottom, backtop.VerticalAlignment);

            var affix = new ElAffix { Offset = 8d };
            Assert.Equal(8d, affix.Offset);
            Assert.Equal(0d, new ElAffix().Offset);
        });
    }

    // M-19：Carousel Change 事件与卡片式层叠
    [Fact]
    public void M19_Carousel_ChangeEvent_AndCardStacking()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var carousel = new ElCarousel { Loop = true, Type = ElCarouselType.Card, CardScale = 0.8d };
            carousel.Items.Add(new ElCarouselItem { Content = "一" });
            carousel.Items.Add(new ElCarouselItem { Content = "二" });
            carousel.Items.Add(new ElCarouselItem { Content = "三" });
            var changes = new List<int>();
            carousel.Change += (_, index) => changes.Add(index);

            WithWindow(carousel, _ =>
            {
                carousel.GoTo(2);
                Assert.Equal(2, carousel.ActiveIndex);
                Assert.Equal(new[] { 2 }, changes);
                carousel.Next();
                Assert.Equal(0, carousel.ActiveIndex);
                Assert.Equal(new[] { 2, 0 }, changes);

                var host = carousel.Template.FindName(ElCarousel.PartContent, carousel) as ContentPresenter;
                Assert.NotNull(host);
                var grid = host!.Content as Grid;
                Assert.NotNull(grid);
                Assert.Equal(3, grid!.Children.Count);

                var active = grid.Children.Cast<UIElement>().Single(child => Panel.GetZIndex(child) == 2);
                var neighbors = grid.Children.Cast<UIElement>().Where(child => Panel.GetZIndex(child) == 1).ToList();
                Assert.Equal(2, neighbors.Count);
                var activeScale = active.RenderTransform as ScaleTransform;
                Assert.NotNull(activeScale);
                Assert.Equal(1d, activeScale!.ScaleX);
                foreach (var neighbor in neighbors)
                {
                    var group = neighbor.RenderTransform as TransformGroup;
                    Assert.NotNull(group);
                    var scale = group!.Children.OfType<ScaleTransform>().FirstOrDefault();
                    var translate = group.Children.OfType<TranslateTransform>().FirstOrDefault();
                    Assert.NotNull(scale);
                    Assert.NotNull(translate);
                    Assert.Equal(0.8d, scale!.ScaleX, 3);
                    Assert.NotEqual(0d, translate!.X);
                }
            });
        });
    }

    // M-20：Background 遮蔽风险隔离、Disabled 同时禁用 sizes / jumper
    [Fact]
    public void M20_Pagination_Disabled_ShouldDisableSizesAndJumper_AndBackgroundIsolated()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            Assert.NotSame(Control.BackgroundProperty, ElPagination.BackgroundProperty);
            var pagination = new ElPagination
            {
                Total = 100,
                PageSize = 10,
                PageSizes = new[] { 10, 20, 50 },
                Layout = "total, sizes, prev, pager, next, jumper",
                Disabled = true,
            };
            pagination.Background = true;

            WithWindow(pagination, _ =>
            {
                var root = pagination.Template.FindName(ElPagination.PartRoot, pagination) as Border;
                var sizes = pagination.Template.FindName(ElPagination.PartSizes, pagination) as ElSelect;
                var jumper = pagination.Template.FindName(ElPagination.PartJumperBox, pagination) as TextBox;
                Assert.NotNull(root);
                Assert.NotNull(sizes);
                Assert.NotNull(jumper);
                Assert.Null(root!.Background);
                Assert.True(pagination.Background);
                Assert.False(sizes!.IsEnabled);
                Assert.False(jumper!.IsEnabled);

                pagination.Disabled = false;
                Wpf.DoEvents();
                Assert.True(sizes.IsEnabled);
                Assert.True(jumper.IsEnabled);
            });
        });
    }

    // M-21：表头全选排除不可选行、RowStyle 保留默认触发器、无 SummaryMethod 默认汇总、展开图标不触发 RowClick
    [Fact]
    public void M21_Table_SelectionSummaryStyleAndExpandClick()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var rows = new List<TableRow>
            {
                new() { Id = 1, Name = "甲", Age = 1 },
                new() { Id = 2, Name = "乙", Age = 2 },
            };
            var table = new ElTable
            {
                ItemsSource = rows,
                ShowSelection = true,
                Selectable = (item, _) => item is TableRow { Id: 2 },
            };
            table.Columns.Add(new ElTableColumn { Type = ElTableColumnType.Expand, Width = 40 });
            table.Columns.Add(new ElTableColumn { Header = "编号", BindingPath = "Id", Width = 60 });
            table.Columns.Add(new ElTableColumn { Header = "年龄", BindingPath = "Age", Width = 60 });
            var customStyle = new Style(typeof(ElTableRow));
            customStyle.Setters.Add(new Setter(UIElement.OpacityProperty, 0.9d));
            table.RowStyle = customStyle;
            table.ShowSummary = true;

            WithWindow(table, _ =>
            {
                table.SelectAll(true);
                Assert.Single(table.SelectedItems!.Cast<object?>());
                var headerRow = M4TestUtil.FindDescendants<ElTableRow>(table).FirstOrDefault(row => row.IsHeader);
                Assert.NotNull(headerRow);
                var headerCheck = M4TestUtil.FindDescendant<ElCheckbox>(headerRow!);
                Assert.NotNull(headerCheck);
                Assert.True(headerCheck!.IsChecked == true);
                Assert.False(headerCheck.IsIndeterminate);

                var dataRow = M4TestUtil.FindDescendants<ElTableRow>(table).FirstOrDefault(row => !row.IsHeader && !row.IsSummary && row.IsVisible);
                Assert.NotNull(dataRow);
                var rowStyle = dataRow!.Style;
                Assert.NotNull(rowStyle);
                Assert.NotSame(customStyle, rowStyle);
                Assert.NotNull(rowStyle!.BasedOn);
                Assert.NotEmpty(rowStyle.BasedOn!.Triggers);
                Assert.Equal(0.9d, dataRow.Opacity);

                var summaryRow = M4TestUtil.FindDescendants<ElTableRow>(table).FirstOrDefault(row => row.IsSummary);
                Assert.NotNull(summaryRow);
                var summaryTexts = M4TestUtil.FindDescendants<TextBlock>(summaryRow!).Select(text => text.Text).ToList();
                Assert.Contains("3", summaryTexts);

                var clicks = new List<int>();
                table.RowClick += (_, args) => clicks.Add(args.RowIndex);
                var expandIcon = M4TestUtil.FindDescendants<Path>(dataRow)
                    .FirstOrDefault(path => path.Name == "RowExpandIcon");
                Assert.NotNull(expandIcon);
                var down = new MouseButtonEventArgs(Mouse.PrimaryDevice, Environment.TickCount, MouseButton.Left)
                {
                    RoutedEvent = Mouse.PreviewMouseDownEvent,
                };
                expandIcon!.RaiseEvent(down);
                var up = new MouseButtonEventArgs(Mouse.PrimaryDevice, Environment.TickCount, MouseButton.Left)
                {
                    RoutedEvent = UIElement.MouseLeftButtonUpEvent,
                };
                dataRow.RaiseEvent(up);
                Assert.Empty(clicks);

                table.ClearSelection();
            });
        });
    }

    // M-21：ShowOverflowTooltip 仅在实际溢出时显示
    [Fact]
    public void M21_Table_OverflowTooltip_ShouldOnlyShowWhenActuallyTrimmed()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var rows = new List<TableRow>
            {
                new() { Id = 1, Name = new string('长', 80), Age = 1 },
                new() { Id = 2, Name = "短", Age = 2 },
            };
            var table = new ElTable
            {
                ItemsSource = rows,
                ShowOverflowTooltip = true,
            };
            table.Columns.Add(new ElTableColumn { Header = "姓名", BindingPath = "Name", Width = 40 });
            table.Columns.Add(new ElTableColumn { Header = "年龄", BindingPath = "Age", Width = 200 });

            WithWindow(table, window =>
            {
                var longText = M4TestUtil.FindDescendants<TextBlock>(table)
                    .FirstOrDefault(text => text.Text == rows[0].Name);
                Assert.NotNull(longText);
                longText!.RaiseEvent(new MouseEventArgs(Mouse.PrimaryDevice, Environment.TickCount)
                {
                    RoutedEvent = UIElement.MouseEnterEvent,
                });
                Wpf.DoEvents();
                Assert.Equal(1, OverlayManager.GetOpenCount(window));
                longText.RaiseEvent(new MouseEventArgs(Mouse.PrimaryDevice, Environment.TickCount)
                {
                    RoutedEvent = UIElement.MouseLeaveEvent,
                });
                Wpf.DoEvents();
                Assert.Equal(0, OverlayManager.GetOpenCount(window));

                var shortText = M4TestUtil.FindDescendants<TextBlock>(table)
                    .FirstOrDefault(text => text.Text == rows[1].Name);
                Assert.NotNull(shortText);
                shortText!.RaiseEvent(new MouseEventArgs(Mouse.PrimaryDevice, Environment.TickCount)
                {
                    RoutedEvent = UIElement.MouseEnterEvent,
                });
                Wpf.DoEvents();
                Assert.Equal(0, OverlayManager.GetOpenCount(window));
            });
        });
    }

    // M-22：初始 SelectedName 在节点添加后生效、再次点击打开子菜单关闭、嵌套弹层管理、模板取 ItemPadding
    [Fact]
    public void M22_Menu_InitialSelection_PopupToggleAndNestedPopups_ItemPadding()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var preset = new ElMenu { SelectedName = "home" };
            var home = new ElMenuItem { Name = "home", Title = "首页" };
            preset.Items.Add(home);
            Assert.True(home.IsSelected);

            var menu = new ElMenu { Mode = ElMenuMode.Horizontal };
            var sub = new ElSubMenu { Name = "sys", Title = "系统" };
            var nested = new ElSubMenu { Name = "inner", Title = "内层" };
            nested.Children.Add(new ElMenuItem { Name = "leaf", Title = "叶子" });
            sub.Children.Add(nested);
            menu.Items.Add(sub);

            WithWindow(menu, window =>
            {
                var row = M4TestUtil.FindDescendants<Border>(menu)
                    .First(element => element.Name == "MenuRow" && ReferenceEquals(element.DataContext, sub));
                Assert.Equal(menu.ItemHeight, row.Height);
                Assert.Equal(menu.ItemPadding, row.Padding);

                row.RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice, Environment.TickCount, MouseButton.Left)
                {
                    RoutedEvent = Mouse.PreviewMouseDownEvent,
                });
                Wpf.DoEvents();
                Assert.Equal(1, OverlayManager.GetOpenCount(window));

                row.RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice, Environment.TickCount, MouseButton.Left)
                {
                    RoutedEvent = Mouse.PreviewMouseDownEvent,
                });
                Wpf.DoEvents();
                Assert.Equal(0, OverlayManager.GetOpenCount(window));

                row.RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice, Environment.TickCount, MouseButton.Left)
                {
                    RoutedEvent = Mouse.PreviewMouseDownEvent,
                });
                Wpf.DoEvents();
                var nestedRow = M4TestUtil.FindDescendants<Border>(window)
                    .First(element => element.Name == "MenuRow" && ReferenceEquals(element.DataContext, nested));
                Assert.Equal(menu.ItemPadding, nestedRow.Padding);
                nestedRow.RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice, Environment.TickCount, MouseButton.Left)
                {
                    RoutedEvent = Mouse.PreviewMouseDownEvent,
                });
                Wpf.DoEvents();
                Assert.Equal(2, OverlayManager.GetOpenCount(window));

                OverlayManager.CloseAll(window);
                Wpf.DoEvents();
                Assert.Equal(0, OverlayManager.GetOpenCount(window));
            });
        });
    }

    // M-23：Descriptions 类名接入模板、Breadcrumb 条目属性后续变更同步、Statistic 空前后缀隐藏与 Formatter 异常保护
    [Fact]
    public void M23_DescriptionsBreadcrumbAndStatistic()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var descriptions = new ElDescriptions
            {
                ClassName = "desc-root",
                LabelClassName = "desc-label",
                ContentClassName = "desc-content",
            };
            descriptions.Items.Add(new ElDescriptionsItem { Label = "姓名", Content = "张三" });
            WithWindow(descriptions, _ =>
            {
                var root = M4TestUtil.FindDescendants<Border>(descriptions)
                    .FirstOrDefault(border => Equals(border.Tag, "desc-root"));
                var label = M4TestUtil.FindDescendants<Border>(descriptions)
                    .FirstOrDefault(border => border.Name == "LabelBorder");
                var value = M4TestUtil.FindDescendants<ContentPresenter>(descriptions)
                    .FirstOrDefault(presenter => presenter.Name == "ValuePresenter");
                Assert.NotNull(root);
                Assert.NotNull(label);
                Assert.NotNull(value);
                Assert.Equal("desc-label", label!.Tag);
                Assert.Equal("desc-content", value!.Tag);
            });

            var breadcrumb = new ElBreadcrumb { Separator = "/" };
            var first = new ElBreadcrumbItem { Content = "首页" };
            var second = new ElBreadcrumbItem { Content = "列表" };
            breadcrumb.Items.Add(first);
            breadcrumb.Items.Add(second);
            Assert.Equal("/", first.EffectiveSeparator);
            Assert.True(second.IsLast);
            first.Separator = ">";
            Assert.Equal(">", first.EffectiveSeparator);
            first.Separator = null;
            Assert.Equal("/", first.EffectiveSeparator);
            breadcrumb.Separator = "|";
            Assert.Equal("|", second.EffectiveSeparator);

            var statistic = new ElStatistic { Value = 12, Prefix = string.Empty, Suffix = string.Empty };
            WithWindow(statistic, _ =>
            {
                var prefix = statistic.Template.FindName(ElStatistic.PartPrefix, statistic) as TextBlock;
                var suffix = statistic.Template.FindName(ElStatistic.PartSuffix, statistic) as TextBlock;
                Assert.NotNull(prefix);
                Assert.NotNull(suffix);
                Assert.False(statistic.HasPrefix);
                Assert.False(statistic.HasSuffix);
                Assert.Equal(Visibility.Collapsed, prefix!.Visibility);
                Assert.Equal(Visibility.Collapsed, suffix!.Visibility);

                statistic.Prefix = "≈";
                Assert.True(statistic.HasPrefix);
                Assert.Equal(Visibility.Visible, prefix.Visibility);

                statistic.Formatter = _ => throw new InvalidOperationException("boom");
                statistic.Value = 34;
                Assert.Equal("34", statistic.FormattedValue);
            });
        });
    }
}
