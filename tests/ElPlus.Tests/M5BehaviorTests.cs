namespace ElPlus.Tests;

public class M5BehaviorTests
{
    [Fact]
    public void Pagination_BuildPagerItems_ShouldHandleSinglePageAndZero()
    {
        var zero = ElPagination.BuildPagerItems(0, 1, 7);
        Assert.Single(zero);
        Assert.Equal(1, zero[0].PageNumber);
        Assert.True(zero[0].IsCurrent);
        Assert.Equal(zero.Count, ElPagination.BuildPagerItems(1, 1, 7).Count);
    }

    [Fact]
    public void Pagination_GoTo_ShouldClampAndIgnoreDisabled()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var pagination = new ElPagination { Total = 100, PageSize = 10 };
            var changes = new List<int>();
            pagination.CurrentChanged += (_, page) => changes.Add(page);

            pagination.GoTo(99);
            Assert.Equal(10, pagination.CurrentPage);
            pagination.GoTo(-3);
            Assert.Equal(1, pagination.CurrentPage);
            pagination.Next();
            Assert.Equal(2, pagination.CurrentPage);
            pagination.Prev();
            Assert.Equal(1, pagination.CurrentPage);
            Assert.Equal(new[] { 10, 1, 2, 1 }, changes);

            pagination.Total = 200;
            Assert.Equal(20, pagination.PageCount);
            pagination.Disabled = true;
            Assert.True(pagination.Disabled);
        });
    }

    [Fact]
    public void Statistic_FormatValue_ShouldFormatAllTypes()
    {
        Assert.Equal(string.Empty, ElStatistic.FormatValue(null, 2, ","));
        Assert.Equal("原样", ElStatistic.FormatValue("原样", 2, ","));
        Assert.Equal("1,234,568", ElStatistic.FormatValue(1234567.5m, 0, ","));
        Assert.Equal("1234567.50", ElStatistic.FormatValue(1234567.5m, 2, string.Empty));
        Assert.Equal("98.66", ElStatistic.FormatValue(98.655m, 2, string.Empty));
        Assert.Equal("2026-12-23", ElStatistic.FormatValue(new DateTime(2026, 12, 23), null, ",", "yyyy-MM-dd"));
    }

    [Fact]
    public void Timeline_ShouldKeepLastFlagInSync()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var timeline = new ElTimeline();
            var first = new ElTimelineItem { Content = "一" };
            var second = new ElTimelineItem { Content = "二" };
            timeline.Items.Add(first);
            timeline.Items.Add(second);

            Assert.False(first.IsLast);
            Assert.True(second.IsLast);

            timeline.Items.Remove(second);
            Assert.True(first.IsLast);
        });
    }

    [Fact]
    public void Collapse_ExpandAndCollapse_ShouldReturnStateResult()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var collapse = new ElCollapse();
            var item = new ElCollapseItem { Header = "标题", Name = "a" };
            collapse.Items.Add(item);

            Assert.True(collapse.Expand("a"));
            Assert.True(item.IsExpanded);
            Assert.False(collapse.Expand("missing"));
            Assert.True(collapse.Collapse("a"));
            Assert.False(item.IsExpanded);
            Assert.False(collapse.Collapse("a"));
        });
    }

    [Fact]
    public void Image_Defaults_ShouldPreviewAndReportNoError()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var image = new ElImage();
            Assert.True(image.Previewable);
            Assert.False(image.HasError);
            Assert.Equal("加载失败", image.ErrorText);
        });
    }

    [Fact]
    public void Tabs_SelectPane_ShouldIgnoreUnknownAndDisabled()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var tabs = new ElTabs();
            var paneA = new ElTabPane { Name = "a", Header = "A", Content = "内容A" };
            var paneB = new ElTabPane { Name = "b", Header = "B", Content = "内容B" };
            var paneC = new ElTabPane { Name = "c", Header = "C", Content = "内容C", IsDisabled = true };
            tabs.Items.Add(paneA);
            tabs.Items.Add(paneB);
            tabs.Items.Add(paneC);

            tabs.SelectPane(paneB);
            Assert.Equal("b", tabs.SelectedName);
            tabs.SelectPane(paneC);
            Assert.Equal("b", tabs.SelectedName);
            tabs.SelectPane(paneA);
            Assert.Equal("a", tabs.SelectedName);
        });
    }

    [Fact]
    public void Steps_ActiveChange_ShouldSyncItemStatuses()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var steps = new ElSteps { Active = 1 };
            var first = new ElStep { Title = "一" };
            var second = new ElStep { Title = "二" };
            var third = new ElStep { Title = "三" };
            steps.Items.Add(first);
            steps.Items.Add(second);
            steps.Items.Add(third);

            Assert.Equal(ElStepStatus.Finish, first.Status);
            Assert.Equal(ElStepStatus.Process, second.Status);
            Assert.Equal(ElStepStatus.Wait, third.Status);
            Assert.True(first.IsFirst);
            Assert.True(third.IsLast);
            Assert.Equal(1, second.Index);
        });
    }

    [Fact]
    public void Menu_UniqueOpened_ShouldCloseSiblingSubMenus()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var menu = new ElMenu { UniqueOpened = true };
            var first = new ElSubMenu { Name = "s1", Title = "系统" };
            first.Children.Add(new ElMenuItem { Name = "u1", Title = "用户" });
            var second = new ElSubMenu { Name = "s2", Title = "设置" };
            second.Children.Add(new ElMenuItem { Name = "u2", Title = "主题" });
            menu.Items.Add(first);
            menu.Items.Add(second);

            menu.ToggleSubMenu(first);
            Assert.True(first.IsExpanded);
            menu.ToggleSubMenu(second);
            Assert.False(first.IsExpanded);
            Assert.True(second.IsExpanded);
            Assert.NotNull(menu.FindItem("u1"));
        });
    }

    [Fact]
    public void Carousel_LoopOff_ShouldClampAtEnds()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var carousel = new ElCarousel { Loop = false, Autoplay = false };
            carousel.Items.Add(new ElCarouselItem { Content = "一" });
            carousel.Items.Add(new ElCarouselItem { Content = "二" });
            carousel.Items.Add(new ElCarouselItem { Content = "三" });

            carousel.Prev();
            Assert.Equal(0, carousel.ActiveIndex);
            carousel.GoTo(2);
            carousel.Next();
            Assert.Equal(2, carousel.ActiveIndex);

            carousel.Loop = true;
            carousel.Next();
            Assert.Equal(0, carousel.ActiveIndex);
            carousel.Prev();
            Assert.Equal(2, carousel.ActiveIndex);
        });
    }

    [Fact]
    public void Tree_CheckStrictly_ShouldNotCascadeToParent()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var tree = new ElTree { Checkable = true, CheckStrictly = true };
            var parent = new ElTreeNode { Label = "父", Value = "p" };
            var child = new ElTreeNode { Label = "子", Value = "c", IsLeaf = true };
            parent.Children.Add(child);
            tree.Nodes.Add(parent);

            tree.ToggleCheck(child);
            Assert.True(child.IsChecked);
            Assert.False(parent.IsChecked);
            Assert.False(parent.IsIndeterminate);
        });
    }

    [Fact]
    public void Tree_FilterText_ShouldKeepAncestorChain()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var tree = new ElTree { Filterable = true };
            var root = new ElTreeNode { Label = "研发中心", Value = "r", IsExpanded = true };
            root.Children.Add(new ElTreeNode { Label = "前端组", Value = "f", IsLeaf = true });
            root.Children.Add(new ElTreeNode { Label = "后端组", Value = "b", IsLeaf = true });
            tree.Nodes.Add(root);

            tree.FilterText = "前端";
            Assert.Contains(root, tree.VisibleNodes);
            Assert.Contains(root.Children[0], tree.VisibleNodes);
            Assert.DoesNotContain(root.Children[1], tree.VisibleNodes);

            tree.FilterText = string.Empty;
            Assert.Contains(root.Children[1], tree.VisibleNodes);
        });
    }
}
