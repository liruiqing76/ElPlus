using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace ElPlus.Tests;

[Collection("M4")]
public class ElCascaderTests
{
    private static ElCascader CreateCascader()
    {
        var cascader = new ElCascader();
        var bj = new ElCascaderOption { Label = "北京", Value = "bj" };
        bj.Children.Add(new ElCascaderOption { Label = "朝阳", Value = "chaoyang" });
        bj.Children.Add(new ElCascaderOption { Label = "海淀", Value = "haidian" });
        var sh = new ElCascaderOption { Label = "上海", Value = "sh" };
        sh.Children.Add(new ElCascaderOption { Label = "浦东", Value = "pudong" });
        cascader.Options.Add(bj);
        cascader.Options.Add(sh);
        return cascader;
    }

    [Fact]
    public void Defaults_ShouldBeExpected()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var cascader = new ElCascader();
            Assert.Null(cascader.SelectedValue);
            Assert.Null(cascader.SelectedValues);
            Assert.False(cascader.Multiple);
            Assert.False(cascader.Filterable);
            Assert.False(cascader.Clearable);
            Assert.False(cascader.IsDropDownOpen);
            Assert.Equal(" / ", cascader.Separator);
            Assert.Equal("无数据", cascader.EmptyText);
            Assert.Equal(string.Empty, cascader.DisplayText);
            Assert.Empty(cascader.SelectedLabels);
            Assert.Empty(cascader.SelectedPath);
            Assert.False(cascader.HasSelection);
            Assert.Null(cascader.LazyLoad);
            Assert.Null(cascader.Size);
            Assert.Empty(cascader.Options);
        });
    }

    [Fact]
    public void Template_ShouldApply()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var cascader = CreateCascader();
            var window = Wpf.ShowOffscreen(cascader, 320, 160);
            try
            {
                Wpf.DoEvents();
                Assert.NotNull(cascader.Template);
                Assert.IsType<Border>(cascader.Template!.FindName(ElCascader.PartRoot, cascader));
                Assert.IsType<TextBox>(cascader.Template.FindName(ElCascader.PartFilter, cascader));
                Assert.IsType<Button>(cascader.Template.FindName(ElCascader.PartClear, cascader));
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void SingleSelect_ShouldExpandAndSelectLeaf()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var cascader = CreateCascader();
            var window = Wpf.ShowOffscreen(cascader, 360, 220);
            try
            {
                Wpf.DoEvents();
                cascader.IsDropDownOpen = true;
                Wpf.DoEvents();
                Assert.Equal(1, OverlayManager.GetOpenCount(window));
                var lists = M4TestUtil.FindDescendants<ListBox>(window);
                Assert.Single(lists);
                Assert.True(VirtualizingPanel.GetIsVirtualizing(lists[0]));
                Assert.Equal("北京", ((ElCascaderOption)lists[0].SelectedItem).Label);

                M4TestUtil.RaiseKey(lists[0], Key.Enter);
                Wpf.DoEvents();
                lists = M4TestUtil.FindDescendants<ListBox>(window);
                Assert.Equal(2, lists.Count);
                var children = lists[1].Items.Cast<ElCascaderOption>().ToList();
                Assert.Equal(new[] { "朝阳", "海淀" }, children.Select(o => o.Label).ToArray());
                lists[1].SelectedItem = children[1];
                M4TestUtil.RaiseKey(lists[1], Key.Enter);

                Assert.Equal("haidian", cascader.SelectedValue);
                Assert.Equal("北京 / 海淀", cascader.DisplayText);
                Assert.Equal(new object?[] { "bj", "haidian" }, cascader.SelectedPath.ToArray());
                Assert.True(cascader.HasSelection);
                Assert.False(cascader.IsDropDownOpen);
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
    public void Multiple_ShouldToggleValuesAndStayOpen()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var cascader = CreateCascader();
            cascader.Multiple = true;
            cascader.SelectedValues = new List<object?>();
            var window = Wpf.ShowOffscreen(cascader, 360, 220);
            try
            {
                Wpf.DoEvents();
                cascader.IsDropDownOpen = true;
                Wpf.DoEvents();
                var lists = M4TestUtil.FindDescendants<ListBox>(window);
                M4TestUtil.RaiseKey(lists[0], Key.Enter);
                Wpf.DoEvents();
                lists = M4TestUtil.FindDescendants<ListBox>(window);
                var child = lists[1].Items.Cast<ElCascaderOption>().First();
                lists[1].SelectedItem = child;
                M4TestUtil.RaiseKey(lists[1], Key.Enter);

                Assert.True(cascader.IsDropDownOpen);
                Assert.Single(cascader.SelectedValues!);
                Assert.Equal("chaoyang", cascader.SelectedValues![0]);
                Assert.Equal(new[] { "朝阳" }, cascader.SelectedLabels.ToArray());
                Assert.True(cascader.HasSelection);

                lists = M4TestUtil.FindDescendants<ListBox>(window);
                lists[1].SelectedItem = lists[1].Items.Cast<ElCascaderOption>().First();
                M4TestUtil.RaiseKey(lists[1], Key.Enter);
                Assert.Empty(cascader.SelectedValues!);
                Assert.Empty(cascader.SelectedLabels);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void Filterable_ShouldSearchLeafPathsAndSelect()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var cascader = CreateCascader();
            cascader.Filterable = true;
            var window = Wpf.ShowOffscreen(cascader, 360, 220);
            try
            {
                Wpf.DoEvents();
                cascader.FilterText = "海淀";
                Wpf.DoEvents();
                Assert.True(cascader.IsDropDownOpen);
                var listBox = M4TestUtil.FindDescendant<ListBox>(window);
                Assert.NotNull(listBox);
                var results = listBox!.Items.Cast<ElCascaderOption>().ToList();
                Assert.Single(results);
                Assert.Equal("北京 / 海淀", results[0].Label);
                listBox.SelectedItem = results[0];
                M4TestUtil.RaiseKey(listBox, Key.Enter);

                Assert.Equal("haidian", cascader.SelectedValue);
                Assert.Equal("北京 / 海淀", cascader.DisplayText);
                Assert.False(cascader.IsDropDownOpen);
                Assert.Equal(string.Empty, cascader.FilterText);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void LazyLoad_ShouldLoadChildrenOnExpand()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var cascader = new ElCascader();
            var root = new ElCascaderOption { Label = "异步", Value = "async", IsLeaf = false };
            cascader.Options.Add(root);
            cascader.LazyLoad = async option =>
            {
                await Task.Delay(10);
                return new[] { new ElCascaderOption { Label = "子项", Value = "child" } };
            };
            var window = Wpf.ShowOffscreen(cascader, 360, 220);
            try
            {
                Wpf.DoEvents();
                cascader.IsDropDownOpen = true;
                Wpf.DoEvents();
                var listBox = M4TestUtil.FindDescendant<ListBox>(window)!;
                listBox.SelectedItem = listBox.Items.Cast<ElCascaderOption>().First();
                M4TestUtil.RaiseKey(listBox, Key.Enter);
                M4TestUtil.WaitFor(() => root.Children.Count == 1);
                Wpf.DoEvents();

                var lists = M4TestUtil.FindDescendants<ListBox>(window);
                Assert.Equal(2, lists.Count);
                var child = lists[1].Items.Cast<ElCascaderOption>().First();
                lists[1].SelectedItem = child;
                M4TestUtil.RaiseKey(lists[1], Key.Enter);
                Assert.Equal("child", cascader.SelectedValue);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void DisabledOption_ShouldNotExpandOrSelect()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var cascader = new ElCascader();
            cascader.Options.Add(new ElCascaderOption { Label = "禁用", Value = "no", Disabled = true });
            var window = Wpf.ShowOffscreen(cascader, 360, 220);
            try
            {
                Wpf.DoEvents();
                cascader.IsDropDownOpen = true;
                Wpf.DoEvents();
                var listBox = M4TestUtil.FindDescendant<ListBox>(window)!;
                listBox.SelectedItem = listBox.Items.Cast<ElCascaderOption>().First();
                M4TestUtil.RaiseKey(listBox, Key.Enter);
                Wpf.DoEvents();
                Assert.Null(cascader.SelectedValue);
                Assert.True(cascader.IsDropDownOpen);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void KeyboardLeft_ShouldCollapseLastLevel_AndEscapeCloses()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var cascader = CreateCascader();
            var window = Wpf.ShowOffscreen(cascader, 360, 220);
            try
            {
                Wpf.DoEvents();
                cascader.IsDropDownOpen = true;
                Wpf.DoEvents();
                var lists = M4TestUtil.FindDescendants<ListBox>(window);
                M4TestUtil.RaiseKey(lists[0], Key.Enter);
                Wpf.DoEvents();
                lists = M4TestUtil.FindDescendants<ListBox>(window);
                Assert.Equal(2, lists.Count);
                M4TestUtil.RaiseKey(lists[1], Key.Left);
                Wpf.DoEvents();
                Assert.Single(M4TestUtil.FindDescendants<ListBox>(window));

                M4TestUtil.RaiseKey(M4TestUtil.FindDescendants<ListBox>(window)[0], Key.Escape);
                Wpf.DoEvents();
                Assert.False(cascader.IsDropDownOpen);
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
    public void Clearable_ShouldClearSelection()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var cascader = CreateCascader();
            cascader.Clearable = true;
            cascader.SelectedValue = "haidian";
            var window = Wpf.ShowOffscreen(cascader, 360, 160);
            try
            {
                Wpf.DoEvents();
                Assert.Equal("北京 / 海淀", cascader.DisplayText);
                var clear = (Button)cascader.Template!.FindName(ElCascader.PartClear, cascader)!;
                Assert.Equal(Visibility.Visible, clear.Visibility);
                M4TestUtil.Click(clear);
                Assert.Null(cascader.SelectedValue);
                Assert.Equal(string.Empty, cascader.DisplayText);
                Assert.False(cascader.HasSelection);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void FormReset_ShouldRestoreInitialSelection()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var cascader = CreateCascader();
            var window = Wpf.ShowOffscreen(cascader, 360, 160);
            try
            {
                Wpf.DoEvents();
                cascader.SelectedValue = "pudong";
                Assert.Equal("pudong", ((IElFormControl)cascader).GetFormValue());
                ((IElFormControl)cascader).ResetFormValue();
                Assert.Null(cascader.SelectedValue);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void Multiple_FormValue_ShouldReturnSelectedValues()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var cascader = CreateCascader();
            cascader.Multiple = true;
            var values = new List<object?> { "haidian" };
            cascader.SelectedValues = values;
            Assert.Same(values, ((IElFormControl)cascader).GetFormValue());
        });
    }
}
