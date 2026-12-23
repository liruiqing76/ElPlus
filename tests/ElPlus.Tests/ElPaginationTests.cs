using System.Windows;
using System.Windows.Controls;

namespace ElPlus.Tests;

public class ElPaginationTests
{
    [Fact]
    public void Defaults_ShouldBeExpected()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var pagination = new ElPagination();
            Assert.Equal(0, pagination.Total);
            Assert.Equal(10, pagination.PageSize);
            Assert.Equal(1, pagination.CurrentPage);
            Assert.Equal(7, pagination.PagerCount);
            Assert.Equal("prev, pager, next", pagination.Layout);
            Assert.False(pagination.HideOnSinglePage);
            Assert.False(pagination.Disabled);
            Assert.Equal(1, pagination.PageCount);
        });
    }

    [Fact]
    public void BuildPagerItems_ShouldShowAllPages_WhenPageCountSmall()
    {
        var items = ElPagination.BuildPagerItems(5, 3, 7);

        Assert.Equal(new[] { 1, 2, 3, 4, 5 }, items.Select(i => i.PageNumber));
        Assert.True(items[2].IsCurrent);
        Assert.All(items, i => Assert.False(i.IsMore));
    }

    [Fact]
    public void BuildPagerItems_ShouldInsertMore_WhenNearStart()
    {
        var items = ElPagination.BuildPagerItems(20, 2, 7);

        Assert.Equal(7, items.Count);
        Assert.Equal(1, items[0].PageNumber);
        Assert.True(items[5].IsMore);
        Assert.Equal(20, items[6].PageNumber);
        Assert.Equal(5, items[4].PageNumber);
    }

    [Fact]
    public void BuildPagerItems_ShouldInsertMore_WhenNearEnd()
    {
        var items = ElPagination.BuildPagerItems(20, 19, 7);

        Assert.Equal(7, items.Count);
        Assert.Equal(1, items[0].PageNumber);
        Assert.True(items[1].IsMore);
        Assert.Equal(16, items[2].PageNumber);
        Assert.Equal(20, items[6].PageNumber);
    }

    [Fact]
    public void BuildPagerItems_ShouldCenterWindow_WhenInMiddle()
    {
        var items = ElPagination.BuildPagerItems(20, 10, 7);

        Assert.Equal(7, items.Count);
        Assert.Equal(1, items[0].PageNumber);
        Assert.True(items[1].IsMore);
        Assert.Equal(new[] { 9, 10, 11 }, items.Skip(2).Take(3).Select(i => i.PageNumber));
        Assert.True(items[5].IsMore);
        Assert.Equal(20, items[6].PageNumber);
        Assert.True(items[3].IsCurrent);
    }

    [Fact]
    public void BuildPagerItems_EvenPagerCount_ShouldNormalizeToOdd()
    {
        var items = ElPagination.BuildPagerItems(30, 15, 6);

        Assert.Equal(7, items.Count);
    }

    [Fact]
    public void GoTo_ShouldClampAndRaiseCurrentChanged()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var pagination = new ElPagination { Total = 100, PageSize = 10 };
            var changes = new List<int>();
            pagination.CurrentChanged += (_, page) => changes.Add(page);
            var window = Wpf.ShowOffscreen(pagination, 400, 100);
            try
            {
                pagination.GoTo(3);
                Assert.Equal(3, pagination.CurrentPage);
                Assert.Equal(new[] { 3 }, changes);

                pagination.GoTo(99);
                Assert.Equal(10, pagination.CurrentPage);
                Assert.Equal(new[] { 3, 10 }, changes);

                pagination.GoTo(0);
                Assert.Equal(1, pagination.CurrentPage);

                pagination.Next();
                Assert.Equal(2, pagination.CurrentPage);
                pagination.Prev();
                Assert.Equal(1, pagination.CurrentPage);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void PageSizeChange_ShouldUpdatePageCount_AndClampCurrentPage()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var pagination = new ElPagination { Total = 100, PageSize = 10, CurrentPage = 10 };
            var sizeChanges = new List<int>();
            pagination.PageSizeChanged += (_, size) => sizeChanges.Add(size);
            var window = Wpf.ShowOffscreen(pagination, 400, 100);
            try
            {
                Assert.Equal(10, pagination.PageCount);
                pagination.PageSize = 20;
                Wpf.DoEvents();
                Assert.Equal(5, pagination.PageCount);
                Assert.Equal(5, pagination.CurrentPage);
                Assert.Equal(new[] { 20 }, sizeChanges);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void Layout_ShouldTogglePartVisibility()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var pagination = new ElPagination { Total = 100, Layout = "total, prev, pager, next, jumper" };
            var window = Wpf.ShowOffscreen(pagination, 600, 100);
            try
            {
                Wpf.DoEvents();
                var prev = Assert.IsType<Button>(pagination.Template.FindName(ElPagination.PartPrev, pagination));
                var next = Assert.IsType<Button>(pagination.Template.FindName(ElPagination.PartNext, pagination));
                var total = Assert.IsType<TextBlock>(pagination.Template.FindName(ElPagination.PartTotal, pagination));
                var jumper = Assert.IsAssignableFrom<FrameworkElement>(pagination.Template.FindName(ElPagination.PartJumperHost, pagination));
                Assert.Equal(Visibility.Visible, prev.Visibility);
                Assert.Equal(Visibility.Visible, next.Visibility);
                Assert.Equal(Visibility.Visible, total.Visibility);
                Assert.Equal(Visibility.Visible, jumper.Visibility);
                Assert.Contains("100", total.Text);

                pagination.Layout = "pager";
                Wpf.DoEvents();
                Assert.Equal(Visibility.Collapsed, prev.Visibility);
                Assert.Equal(Visibility.Collapsed, next.Visibility);
                Assert.Equal(Visibility.Collapsed, total.Visibility);
                Assert.Equal(Visibility.Collapsed, jumper.Visibility);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void HideOnSinglePage_ShouldCollapseRoot()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var pagination = new ElPagination { Total = 5, PageSize = 10, HideOnSinglePage = true };
            var window = Wpf.ShowOffscreen(pagination, 400, 100);
            try
            {
                Wpf.DoEvents();
                var root = Assert.IsType<Border>(pagination.Template.FindName(ElPagination.PartRoot, pagination));
                Assert.Equal(Visibility.Collapsed, root.Visibility);

                pagination.Total = 50;
                Wpf.DoEvents();
                Assert.Equal(Visibility.Visible, root.Visibility);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void Disabled_ShouldDisableButtons()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var pagination = new ElPagination { Total = 100, CurrentPage = 2, Disabled = true };
            var window = Wpf.ShowOffscreen(pagination, 400, 100);
            try
            {
                Wpf.DoEvents();
                var prev = Assert.IsType<Button>(pagination.Template.FindName(ElPagination.PartPrev, pagination));
                var next = Assert.IsType<Button>(pagination.Template.FindName(ElPagination.PartNext, pagination));
                Assert.False(prev.IsEnabled);
                Assert.False(next.IsEnabled);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void Size_ShouldChangeButtonHeight()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var pagination = new ElPagination { Total = 100, Size = ElSize.Small };
            var window = Wpf.ShowOffscreen(pagination, 400, 100);
            try
            {
                Assert.Equal(24, pagination.ButtonHeight);
                pagination.Size = ElSize.Large;
                Wpf.DoEvents();
                Assert.Equal(32, pagination.ButtonHeight);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }
}
