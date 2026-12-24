using System.Windows;
using System.Windows.Controls;

namespace ElPlus.Tests;

public class M5ParityTests
{
    private sealed class Row
    {
        public int Id { get; set; }

        public string Name { get; set; } = string.Empty;

        public int Score { get; set; }

        public string Dept { get; set; } = string.Empty;

        public List<Row> Children { get; } = new();
    }

    [Fact]
    public void Table_ShouldSupportSortFilterSpanSummaryTreeExpandAndSelection()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var rows = new List<Row>
            {
                new() { Id = 1, Name = "bbb", Score = 2, Dept = "B" },
                new() { Id = 2, Name = "a", Score = 1, Dept = "A" },
                new() { Id = 3, Name = "cc", Score = 3, Dept = "A" },
            };
            var nameCol = new ElTableColumn { Header = "Name", BindingPath = "Name", Width = 120 };
            var scoreCol = new ElTableColumn { Header = "Score", BindingPath = "Score", Width = 100, Sortable = true, SortBy = "Score" };
            var deptCol = new ElTableColumn { Header = "Dept", BindingPath = "Dept", Width = 100 };
            var table = new ElTable
            {
                Width = 500,
                Height = 200,
                ShowSelection = true,
                HeaderCellStyle = new Style(typeof(Border)),
                RowClassName = (_, _) => "primary",
                CellClassName = (_, _, _) => "primary",
            };
            table.Columns.Add(nameCol);
            table.Columns.Add(scoreCol);
            table.Columns.Add(deptCol);
            var window = Wpf.ShowOffscreen(table, 560, 300);
            try
            {
                table.RowStyle = table.TryFindResource(typeof(ElTableRow)) as Style;
                table.ItemsSource = rows;
                Wpf.DoEvents();
                Assert.Equal(3, table.RowCount);

                scoreCol.SortOrder = ElTableSortOrder.Ascending;
                Assert.Equal(2, ((Row)table.GetViewItem(0)!).Id);
                scoreCol.SortOrder = ElTableSortOrder.None;
                scoreCol.SortBy = null;
                scoreCol.SortMethod = (a, b) => ((Row)a!).Name.Length.CompareTo(((Row)b!).Name.Length);
                scoreCol.SortOrder = ElTableSortOrder.Ascending;
                Assert.Equal(2, ((Row)table.GetViewItem(0)!).Id);

                var filterChanged = 0;
                table.FilterChanged += (_, _) => filterChanged++;
                deptCol.Filters = new object?[] { "A", "B" };
                deptCol.FilteredValue = new List<object?> { "A" };
                Assert.Equal(2, table.RowCount);
                Assert.True(filterChanged >= 1);
                deptCol.FilteredValue = null;
                Assert.Equal(3, table.RowCount);

                var spanCalls = 0;
                table.SpanMethod = ctx =>
                {
                    spanCalls++;
                    return ctx.RowIndex == 0 && ctx.ColumnIndex == 0 ? new ElTableSpan(1, 2) : ElTableSpan.Default;
                };
                Wpf.DoEvents();
                Assert.True(spanCalls > 0);

                table.Selectable = (item, _) => ((Row)item!).Score > 1;
                table.SelectAll(true);
                Assert.Equal(2, table.SelectedItems!.Count);
                table.ReserveSelection = true;
                table.ItemsSource = new List<Row> { new() { Id = 9, Name = "z", Score = 9, Dept = "A" } };
                Wpf.DoEvents();
                Assert.Equal(2, table.SelectedItems!.Count);

                var summaryCalls = 0;
                table.SummaryMethod = ctx =>
                {
                    summaryCalls++;
                    return new object?[] { "合计", ctx.Data.Count, string.Empty };
                };
                table.ShowSummary = true;
                Wpf.DoEvents();
                Assert.True(summaryCalls > 0);

                table.Columns.Add(new ElTableColumn { Type = ElTableColumnType.Expand, ExpandTemplate = new DataTemplate() });
                Wpf.DoEvents();
                var row = (Row)table.GetViewItem(0)!;
                var baseHeight = table.GetRowHeight(0);
                table.SetRowExpanded(row, true);
                Assert.True(table.GetRowHeight(0) > baseHeight);
            }
            finally
            {
                window.Close();
            }

            var treeTable = new ElTable { Width = 400, Height = 200, RowKey = "Id", TreeProps = new ElTableTreeProps() };
            treeTable.Columns.Add(new ElTableColumn { Header = "Name", BindingPath = "Name", Width = 120 });
            var treeWindow = Wpf.ShowOffscreen(treeTable, 420, 220);
            try
            {
                var child = new Row { Id = 11, Name = "child" };
                var parent = new Row { Id = 10, Name = "parent" };
                parent.Children.Add(child);
                treeTable.ItemsSource = new List<Row> { parent };
                Wpf.DoEvents();
                Assert.Equal(1, treeTable.RowCount);
                treeTable.SetTreeRowExpanded(parent, true);
                Wpf.DoEvents();
                Assert.Equal(2, treeTable.RowCount);
                Assert.Same(child, treeTable.GetViewItem(1));
            }
            finally
            {
                treeWindow.Close();
            }
        });
    }

    [Fact]
    public void Pagination_ShouldExposeBackgroundTextAndPopperOptions()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var pagination = new ElPagination
            {
                Total = 100,
                Background = true,
                PrevText = "上一页",
                NextText = "下一页",
                Teleported = false,
                PopperClass = "custom-popper",
            };
            Assert.True(pagination.HasPrevText);
            Assert.True(pagination.HasNextText);
            Assert.False(pagination.Teleported);
            Assert.Equal("custom-popper", pagination.PopperClass);
            pagination.PrevText = null;
            Assert.False(pagination.HasPrevText);
        });
    }

    [Fact]
    public void Descriptions_Timeline_Statistic_Collapse_ShouldSupportNewOptions()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var labelTemplate = new DataTemplate();
            var descriptions = new ElDescriptions
            {
                Title = "标题",
                Extra = "操作",
                Colon = false,
                LabelAlign = HorizontalAlignment.Right,
                Align = HorizontalAlignment.Center,
                ClassName = "c",
                LabelClassName = "l",
                ContentClassName = "v",
                LabelTemplate = labelTemplate,
            };
            Assert.True(descriptions.HasHeader);
            Assert.Same(labelTemplate, descriptions.LabelTemplate);
            Assert.Equal("c", descriptions.ClassName);

            var timeline = new ElTimeline { Center = true, HideTimestamp = true };
            var a = new ElTimelineItem { Content = "一" };
            var b = new ElTimelineItem { Content = "二" };
            var c = new ElTimelineItem { Content = "三" };
            timeline.Items.Add(a);
            timeline.Items.Add(b);
            timeline.Items.Add(c);
            Assert.True(b.IsAlternate);
            timeline.Reverse = true;
            Assert.Same(a, timeline.Items[0]);
            Assert.True(a.IsLast);
            timeline.Reverse = false;
            Assert.Same(a, timeline.Items[0]);
            timeline.NodeTemplate = new DataTemplate();
            Assert.True(a.HasNodeTemplate);

            var statistic = new ElStatistic { Value = 12, Formatter = v => "V:" + v };
            Assert.Equal("V:12", statistic.FormattedValue);
            statistic.PrefixTemplate = new DataTemplate();
            Assert.True(statistic.HasPrefixTemplate);
            statistic.ValueStyle = new Style(typeof(TextBlock));
            Assert.NotNull(statistic.ValueStyle);

            var collapse = new ElCollapse { ExpandIconPosition = ElCollapseIconPosition.Right };
            collapse.HeaderTemplate = new DataTemplate();
            collapse.IconTemplate = new DataTemplate();
            Assert.True(collapse.HasIconTemplate);
            var item = new ElCollapseItem { Name = "a", Header = "A" };
            collapse.Items.Add(item);
            collapse.BeforeCollapse = _ => false;
            collapse.Expand("a");
            Assert.False(item.IsExpanded);
            collapse.BeforeCollapse = _ => true;
            collapse.Expand("a");
            Assert.True(item.IsExpanded);
        });
    }

    [Fact]
    public void Tabs_ShouldSupportClosableAddBeforeLeaveAndEvents()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var tabs = new ElTabs { Editable = true, Stretch = true };
            Assert.True(tabs.CanAdd);
            Assert.True(tabs.CanClose);
            var first = new ElTabPane { Name = "a", Header = "A", Content = "1" };
            var second = new ElTabPane { Name = "b", Header = "B", Content = "2" };
            tabs.Items.Add(first);
            tabs.Items.Add(second);
            Assert.Same(first, tabs.SelectedPane);

            var changes = new List<string>();
            tabs.TabChange += (_, e) => changes.Add($"{e.OldName}->{e.NewName}");
            tabs.BeforeLeave = (_, _) => false;
            tabs.SelectPane(second);
            Assert.Same(first, tabs.SelectedPane);
            tabs.BeforeLeave = (_, _) => true;
            tabs.SelectPane(second);
            Assert.Same(second, tabs.SelectedPane);
            Assert.Contains("a->b", changes);

            var removed = 0;
            tabs.TabRemove += (_, _) => removed++;
            Assert.True(tabs.ClosePane(second));
            Assert.True(removed == 1);
            var added = 0;
            tabs.TabAdd += (_, _) => added++;
            var pane = tabs.AddPane();
            Assert.NotNull(pane.Name);
            Assert.Equal(1, added);
            Assert.True(tabs.LabelTemplate is null);
        });
    }

    [Fact]
    public void Menu_And_Tree_ShouldSupportOpenedsRoutesAndKeys()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var menu = new ElMenu();
            var sub = new ElSubMenu { Name = "sys", Title = "系统" };
            var item = new ElMenuItem { Name = "home", Title = "首页", Route = "/home" };
            sub.Children.Add(new ElMenuItem { Name = "user", Title = "用户" });
            menu.Items.Add(sub);
            menu.Items.Add(item);
            menu.DefaultOpeneds = new[] { "sys" };
            Assert.True(sub.IsExpanded);
            ElMenuItem? routed = null;
            menu.RouteSelected += (_, e) => routed = e;
            Assert.True(menu.SelectByRoute("/home"));
            Assert.Same(item, routed);
            Assert.True(item.IsSelected);
            Assert.Equal(0d, menu.PopperOffset);
            Assert.True(menu.CloseOnClickOutside);
            Assert.True(menu.CollapseTransition);

            var tree = new ElTree
            {
                Checkable = true,
                Indent = 20,
                HighlightCurrent = true,
                EmptyText = "空",
                Accordion = true,
                CheckOnClickNode = true,
                ExpandOnClickNode = false,
                FilterNodeMethod = (text, node) => node.Label.Contains(text, StringComparison.OrdinalIgnoreCase),
            };
            var root = new ElTreeNode { Label = "根", Value = "root", Data = new { Code = "c0" } };
            var child = new ElTreeNode { Label = "苹果", Value = "apple", Data = new { Code = "c1" } };
            root.Children.Add(child);
            tree.Nodes.Add(root);
            tree.NodeKey = "Code";
            tree.DefaultExpandedKeys = new object?[] { "c0" };
            tree.DefaultCheckedKeys = new object?[] { "c1" };
            Assert.True(root.IsExpanded);
            Assert.True(child.IsChecked);
            tree.CurrentNodeKey = "c0";
            Assert.Same(root, tree.SelectedNode);
            Assert.Equal(20d, child.Indent);
            tree.FilterText = "苹";
            Assert.Contains(child, tree.VisibleNodes);
            Assert.Contains(root, tree.VisibleNodes);
            Assert.Equal("空", tree.EmptyText);
        });
    }

    [Fact]
    public void Steps_Image_Carousel_Backtop_Affix_ShouldSupportNewOptions()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var iconTemplate = new DataTemplate();
            var steps = new ElSteps
            {
                Active = 1,
                Simple = true,
                AlignCenter = true,
                Space = 12,
                FinishIconTemplate = iconTemplate,
            };
            var step = new ElStep { Title = "一", Description = "描述" };
            steps.Items.Add(step);
            Assert.Equal(12d, steps.StepSpacing.Right);
            Assert.True(step.HasCustomIcon);
            Assert.Same(iconTemplate, step.StatusIconTemplate);
            step.TitleTemplate = new DataTemplate();
            Assert.True(step.HasTitleTemplate);

            var image = new ElImage
            {
                PreviewSourceList = new List<System.Windows.Media.ImageSource>(),
                InitialIndex = 1,
                Infinite = true,
                ZoomRate = 1.5,
                MinScale = 0.5,
                MaxScale = 4,
                HideOnClickModal = false,
                Lazy = true,
                PlaceholderTemplate = new DataTemplate(),
                ErrorTemplate = new DataTemplate(),
            };
            Assert.True(image.Infinite);
            Assert.False(image.HideOnClickModal);
            Assert.Equal(1.5, image.ZoomRate);

            var carousel = new ElCarousel
            {
                Trigger = ElCarouselTrigger.Click,
                Direction = ElCarouselDirection.Vertical,
                Type = ElCarouselType.Card,
                CardScale = 0.8,
                PauseOnHover = false,
                InitialIndex = 2,
                IndicatorTemplate = new DataTemplate(),
                PrevTemplate = new DataTemplate(),
                NextTemplate = new DataTemplate(),
            };
            carousel.Items.Add(new ElCarouselItem { Content = "1" });
            carousel.Items.Add(new ElCarouselItem { Content = "2" });
            carousel.Items.Add(new ElCarouselItem { Content = "3" });
            var window = Wpf.ShowOffscreen(carousel, 400, 220);
            try
            {
                Assert.Equal(2, carousel.ActiveIndex);
                carousel.GoTo(0);
                Assert.Equal(0, carousel.ActiveIndex);
            }
            finally
            {
                window.Close();
            }

            var backtop = new ElBacktop { Right = 12, Bottom = 16, IconTemplate = new DataTemplate() };
            Assert.Equal(HorizontalAlignment.Right, backtop.HorizontalAlignment);
            Assert.Equal(VerticalAlignment.Bottom, backtop.VerticalAlignment);
            Assert.Equal(12d, backtop.Margin.Right);
            Assert.Equal(16d, backtop.Margin.Bottom);

            var affix = new ElAffix { ZIndex = 42 };
            Assert.Equal(42, affix.ZIndex);
        });
    }
}
