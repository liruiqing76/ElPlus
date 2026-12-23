using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace ElPlus.Tests;

[Collection("M4")]
public class ElTreeSelectTests
{
    private static ElTreeSelect CreateTreeSelect()
    {
        var select = new ElTreeSelect();
        var zj = new ElTreeNode { Label = "浙江", Value = "zj" };
        zj.Children.Add(new ElTreeNode { Label = "杭州", Value = "hz" });
        zj.Children.Add(new ElTreeNode { Label = "宁波", Value = "nb" });
        var js = new ElTreeNode { Label = "江苏", Value = "js" };
        js.Children.Add(new ElTreeNode { Label = "南京", Value = "nj" });
        select.Nodes.Add(zj);
        select.Nodes.Add(js);
        return select;
    }

    [Fact]
    public void Defaults_ShouldBeExpected()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var select = new ElTreeSelect();
            Assert.Null(select.SelectedValue);
            Assert.Null(select.SelectedValues);
            Assert.False(select.Multiple);
            Assert.False(select.Filterable);
            Assert.False(select.Clearable);
            Assert.False(select.DefaultExpandAll);
            Assert.False(select.IsDropDownOpen);
            Assert.Equal("无数据", select.EmptyText);
            Assert.Equal(string.Empty, select.DisplayText);
            Assert.Empty(select.SelectedLabels);
            Assert.False(select.HasSelection);
            Assert.Null(select.LoadChildren);
            Assert.Null(select.Size);
            Assert.Empty(select.Nodes);
        });
    }

    [Fact]
    public void Template_ShouldApply()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var select = CreateTreeSelect();
            var window = Wpf.ShowOffscreen(select, 320, 160);
            try
            {
                Wpf.DoEvents();
                Assert.NotNull(select.Template);
                Assert.IsType<Border>(select.Template!.FindName(ElTreeSelect.PartRoot, select));
                Assert.IsType<Button>(select.Template.FindName(ElTreeSelect.PartClear, select));
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void DefaultExpandAllFalse_ShouldShowOnlyRoots()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var select = CreateTreeSelect();
            var window = Wpf.ShowOffscreen(select, 320, 200);
            try
            {
                Wpf.DoEvents();
                select.IsDropDownOpen = true;
                Wpf.DoEvents();
                var listBox = M4TestUtil.FindDescendant<ListBox>(window);
                Assert.NotNull(listBox);
                Assert.True(VirtualizingPanel.GetIsVirtualizing(listBox!));
                Assert.Equal(new[] { "浙江", "江苏" }, listBox!.Items.Cast<ElTreeNode>().Select(n => n.Label).ToArray());
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void DefaultExpandAll_ShouldShowAllNodesAndSelect()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var select = CreateTreeSelect();
            select.DefaultExpandAll = true;
            var window = Wpf.ShowOffscreen(select, 320, 220);
            try
            {
                Wpf.DoEvents();
                select.IsDropDownOpen = true;
                Wpf.DoEvents();
                var listBox = M4TestUtil.FindDescendant<ListBox>(window)!;
                var items = listBox.Items.Cast<ElTreeNode>().ToList();
                Assert.Equal(5, items.Count);
                var hz = items.Single(n => n.Label == "杭州");
                Assert.Equal(1, hz.Depth);
                Assert.Equal(16d, hz.Indent);

                listBox.SelectedItem = hz;
                M4TestUtil.RaiseKey(listBox, Key.Enter);

                Assert.Equal("hz", select.SelectedValue);
                Assert.Equal("杭州", select.DisplayText);
                Assert.True(select.HasSelection);
                Assert.False(select.IsDropDownOpen);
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
    public void Multiple_ShouldToggleAndStayOpen()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var select = CreateTreeSelect();
            select.DefaultExpandAll = true;
            select.Multiple = true;
            select.SelectedValues = new List<object?>();
            var window = Wpf.ShowOffscreen(select, 320, 220);
            try
            {
                Wpf.DoEvents();
                select.IsDropDownOpen = true;
                Wpf.DoEvents();
                var listBox = M4TestUtil.FindDescendant<ListBox>(window)!;
                var hz = listBox.Items.Cast<ElTreeNode>().Single(n => n.Label == "杭州");
                listBox.SelectedItem = hz;
                M4TestUtil.RaiseKey(listBox, Key.Enter);

                Assert.True(select.IsDropDownOpen);
                Assert.Equal(new object?[] { "hz" }, select.SelectedValues!.Cast<object?>().ToArray());
                Assert.Equal(new[] { "杭州" }, select.SelectedLabels.ToArray());

                listBox = M4TestUtil.FindDescendant<ListBox>(window)!;
                listBox.SelectedItem = listBox.Items.Cast<ElTreeNode>().Single(n => n.Label == "杭州");
                M4TestUtil.RaiseKey(listBox, Key.Enter);
                Assert.Empty(select.SelectedValues!.Cast<object?>());
                Assert.Empty(select.SelectedLabels);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void Filterable_ShouldFilterAndKeepAncestors()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var select = CreateTreeSelect();
            select.Filterable = true;
            var window = Wpf.ShowOffscreen(select, 320, 220);
            try
            {
                Wpf.DoEvents();
                select.IsDropDownOpen = true;
                Wpf.DoEvents();
                var filterBox = M4TestUtil.FindDescendant<TextBox>(window);
                Assert.NotNull(filterBox);
                filterBox!.Text = "宁";
                Wpf.DoEvents();

                var listBox = M4TestUtil.FindDescendant<ListBox>(window)!;
                var items = listBox.Items.Cast<ElTreeNode>().ToList();
                Assert.Equal(new[] { "浙江", "宁波" }, items.Select(n => n.Label).ToArray());
                Assert.Equal(1, items[1].Depth);

                filterBox.Text = string.Empty;
                Wpf.DoEvents();
                listBox = M4TestUtil.FindDescendant<ListBox>(window)!;
                Assert.Equal(new[] { "浙江", "江苏" }, listBox.Items.Cast<ElTreeNode>().Select(n => n.Label).ToArray());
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
            var select = new ElTreeSelect();
            var root = new ElTreeNode { Label = "异步", Value = "async", IsLeaf = false };
            select.Nodes.Add(root);
            select.LoadChildren = async node =>
            {
                await Task.Delay(10);
                return new[] { new ElTreeNode { Label = "子 1", Value = "c1" }, new ElTreeNode { Label = "子 2", Value = "c2" } };
            };
            var window = Wpf.ShowOffscreen(select, 320, 220);
            try
            {
                Wpf.DoEvents();
                select.IsDropDownOpen = true;
                Wpf.DoEvents();
                var listBox = M4TestUtil.FindDescendant<ListBox>(window)!;
                listBox.SelectedItem = listBox.Items.Cast<ElTreeNode>().First();
                M4TestUtil.RaiseKey(listBox, Key.Right);
                M4TestUtil.WaitFor(() => root.Children.Count == 2);
                Wpf.DoEvents();

                listBox = M4TestUtil.FindDescendant<ListBox>(window)!;
                var items = listBox.Items.Cast<ElTreeNode>().ToList();
                Assert.Equal(3, items.Count);
                Assert.True(root.IsExpanded);
                var child = items.Single(n => n.Label == "子 1");
                listBox.SelectedItem = child;
                M4TestUtil.RaiseKey(listBox, Key.Enter);
                Assert.Equal("c1", select.SelectedValue);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void DisabledNode_ShouldNotBeSelectable()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var select = new ElTreeSelect();
            select.Nodes.Add(new ElTreeNode { Label = "禁用", Value = "no", IsDisabled = true });
            var window = Wpf.ShowOffscreen(select, 320, 200);
            try
            {
                Wpf.DoEvents();
                select.IsDropDownOpen = true;
                Wpf.DoEvents();
                var listBox = M4TestUtil.FindDescendant<ListBox>(window)!;
                listBox.SelectedItem = listBox.Items.Cast<ElTreeNode>().First();
                M4TestUtil.RaiseKey(listBox, Key.Enter);
                Assert.Null(select.SelectedValue);
                Assert.True(select.IsDropDownOpen);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void KeyboardLeft_ShouldCollapse_AndEmptyShouldShowPlaceholder()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var select = CreateTreeSelect();
            select.DefaultExpandAll = true;
            var window = Wpf.ShowOffscreen(select, 320, 220);
            try
            {
                Wpf.DoEvents();
                select.IsDropDownOpen = true;
                Wpf.DoEvents();
                var listBox = M4TestUtil.FindDescendant<ListBox>(window)!;
                listBox.SelectedItem = listBox.Items.Cast<ElTreeNode>().First(n => n.Label == "浙江");
                M4TestUtil.RaiseKey(listBox, Key.Left);
                Wpf.DoEvents();
                Assert.Equal(new[] { "浙江", "江苏", "南京" }, listBox.Items.Cast<ElTreeNode>().Select(n => n.Label).ToArray());

                M4TestUtil.RaiseKey(listBox, Key.Escape);
                Wpf.DoEvents();
                Assert.False(select.IsDropDownOpen);

                var empty = new ElTreeSelect { EmptyText = "暂无节点" };
                var emptyWindow = Wpf.ShowOffscreen(empty, 320, 200);
                try
                {
                    Wpf.DoEvents();
                    empty.IsDropDownOpen = true;
                    Wpf.DoEvents();
                    var emptyList = M4TestUtil.FindDescendant<ListBox>(emptyWindow)!;
                    var placeholder = Assert.Single(emptyList.Items.Cast<ElTreeNode>());
                    Assert.Equal("暂无节点", placeholder.Label);
                    Assert.True(placeholder.IsDisabled);
                }
                finally
                {
                    emptyWindow.Close();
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
    public void ClearableAndFormReset_ShouldWork()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var select = CreateTreeSelect();
            select.Clearable = true;
            var window = Wpf.ShowOffscreen(select, 320, 160);
            try
            {
                Wpf.DoEvents();
                select.SelectedValue = "hz";
                Assert.Equal("杭州", select.DisplayText);
                var clear = (Button)select.Template!.FindName(ElTreeSelect.PartClear, select)!;
                Assert.Equal(Visibility.Visible, clear.Visibility);
                M4TestUtil.Click(clear);
                Assert.Null(select.SelectedValue);
                Assert.Equal(string.Empty, select.DisplayText);

                select.SelectedValue = "nj";
                Assert.Equal("nj", ((IElFormControl)select).GetFormValue());
                ((IElFormControl)select).ResetFormValue();
                Assert.Null(select.SelectedValue);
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
            var select = CreateTreeSelect();
            select.Multiple = true;
            var values = new List<object?> { "hz" };
            select.SelectedValues = values;
            Assert.Same(values, ((IElFormControl)select).GetFormValue());
        });
    }
}
