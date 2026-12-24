using System.Collections;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace ElPlus.Tests;

public class ElSelectTests
{
    [Fact]
    public void Defaults_ShouldBeExpected()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var select = new ElSelect();
            Assert.Null(select.SelectedValue);
            Assert.Null(select.SelectedValues);
            Assert.False(select.Multiple);
            Assert.False(select.Filterable);
            Assert.False(select.Remote);
            Assert.False(select.Clearable);
            Assert.False(select.IsDropDownOpen);
            Assert.Equal("无数据", select.EmptyText);
            Assert.Equal(string.Empty, select.DisplayText);
            Assert.Empty(select.SelectedLabels);
            Assert.False(select.HasSelection);
            Assert.Null(select.Size);
            Assert.Empty(select.Options);
        });
    }

    [Fact]
    public void SingleSelect_ShouldOpenOverlaySelectAndClose()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var select = new ElSelect { Clearable = true };
            select.Options.Add(new ElSelectOption { Label = "北京", Value = "bj" });
            select.Options.Add(new ElSelectOption { Label = "上海", Value = "sh" });
            select.Options.Add(new ElSelectOption { Label = "广州", Value = "gz" });
            var selectionChanges = 0;
            select.SelectionChanged += (_, _) => selectionChanges++;
            var host = new Border { Padding = new Thickness(8), Child = select };
            var window = Wpf.ShowOffscreen(host, 300, 160);
            try
            {
                Wpf.DoEvents();
                Assert.Equal(0, OverlayManager.GetOpenCount(window));

                select.IsDropDownOpen = true;
                Wpf.DoEvents();
                Assert.Equal(1, OverlayManager.GetOpenCount(window));
                var listBox = FindDescendant<ListBox>(window);
                Assert.NotNull(listBox);
                Assert.True(VirtualizingPanel.GetIsVirtualizing(listBox!));

                var dropdown = FindAncestorBorder(listBox!);
                Assert.NotNull(dropdown);
                Assert.InRange(dropdown!.ActualWidth, select.ActualWidth - 1, select.ActualWidth + 1);

                var entries = listBox!.Items.Cast<ElSelectOption>().ToList();
                Assert.Equal(3, entries.Count);
                var shanghai = entries.Single(e => Equals(e.Value, "sh"));
                listBox.SelectedItem = shanghai;
                RaiseKey(listBox, Key.Enter);

                Assert.Equal("sh", select.SelectedValue);
                Assert.Equal("上海", select.DisplayText);
                Assert.True(select.HasSelection);
                Assert.False(select.IsDropDownOpen);
                Assert.Equal(0, OverlayManager.GetOpenCount(window));
                Assert.True(selectionChanges >= 1);
                Assert.True(shanghai.IsSelected);

                var clear = Assert.IsType<Button>(select.Template!.FindName(ElSelect.PartClear, select));
                Assert.Equal(Visibility.Visible, clear.Visibility);
                clear.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                Assert.Null(select.SelectedValue);
                Assert.Equal(string.Empty, select.DisplayText);
                Assert.False(select.HasSelection);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void DropDown_ShouldCloseOnEscape_AndOnClickOutside()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var select = new ElSelect();
            select.Options.Add(new ElSelectOption { Label = "A", Value = "a" });
            var window = Wpf.ShowOffscreen(select, 300, 160);
            try
            {
                Wpf.DoEvents();
                select.IsDropDownOpen = true;
                Wpf.DoEvents();
                var listBox = FindDescendant<ListBox>(window)!;
                RaiseKey(listBox, Key.Escape);
                Wpf.DoEvents();
                Assert.False(select.IsDropDownOpen);
                Assert.Equal(0, OverlayManager.GetOpenCount(window));

                select.IsDropDownOpen = true;
                Wpf.DoEvents();
                Assert.Equal(1, OverlayManager.GetOpenCount(window));
                OverlayManager.CloseAll(window);
                Wpf.DoEvents();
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
    public void MultipleSelect_ShouldToggleValuesAndKeepDropDownOpen()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var select = new ElSelect { Multiple = true, SelectedValues = new List<object>() };
            select.Options.Add(new ElSelectOption { Label = "北京", Value = "bj" });
            select.Options.Add(new ElSelectOption { Label = "上海", Value = "sh" });
            var window = Wpf.ShowOffscreen(select, 300, 160);
            try
            {
                Wpf.DoEvents();
                select.IsDropDownOpen = true;
                Wpf.DoEvents();
                var listBox = FindDescendant<ListBox>(window)!;

                var beijing = listBox.Items.Cast<ElSelectOption>().Single(e => Equals(e.Value, "bj"));
                listBox.SelectedItem = beijing;
                RaiseKey(listBox, Key.Enter);
                Wpf.DoEvents();
                Assert.True(select.IsDropDownOpen);
                Assert.Single(select.SelectedValues!);
                Assert.Equal("bj", select.SelectedValues![0]);
                Assert.Equal(new[] { "北京" }, select.SelectedLabels);
                Assert.True(beijing.IsSelected);

                RaiseKey(listBox, Key.Enter);
                Wpf.DoEvents();
                Assert.Empty(select.SelectedValues!);
                Assert.False(beijing.IsSelected);

                select.IsDropDownOpen = false;
                Wpf.DoEvents();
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
    public void Filterable_ShouldFilterOptionsByLabel()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var select = new ElSelect { Filterable = true };
            select.Options.Add(new ElSelectOption { Label = "北京", Value = "bj" });
            select.Options.Add(new ElSelectOption { Label = "上海", Value = "sh" });
            select.Options.Add(new ElSelectOption { Label = "上饶", Value = "sr" });
            var window = Wpf.ShowOffscreen(select, 300, 160);
            try
            {
                Wpf.DoEvents();
                select.IsDropDownOpen = true;
                Wpf.DoEvents();
                var listBox = FindDescendant<ListBox>(window)!;
                Assert.Equal(3, listBox.Items.Count);

                select.FilterText = "上";
                Wpf.DoEvents();
                Assert.True(select.HasFilterText);
                var filtered = listBox.Items.Cast<ElSelectOption>().Select(o => o.Label).ToList();
                Assert.Equal(new[] { "上海", "上饶" }, filtered);

                select.FilterText = "不存在";
                Wpf.DoEvents();
                var placeholder = Assert.Single(listBox.Items.Cast<ElSelectOption>());
                Assert.True(placeholder.IsPlaceholder);
                Assert.Equal("无数据", placeholder.Label);

                select.FilterText = string.Empty;
                Wpf.DoEvents();
                Assert.Equal(3, listBox.Items.Count);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void RemoteSearch_ShouldUseRemoteMethodResults()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var select = new ElSelect
            {
                Filterable = true,
                Remote = true,
                RemoteMethod = text => Task.FromResult<IEnumerable?>(new[] { "remote-" + text, "other-" + text }),
            };
            var window = Wpf.ShowOffscreen(select, 300, 160);
            try
            {
                Wpf.DoEvents();
                select.IsDropDownOpen = true;
                Wpf.DoEvents();
                select.FilterText = "abc";
                Wpf.DoEvents();
                var listBox = FindDescendant<ListBox>(window)!;
                var labels = listBox.Items.Cast<ElSelectOption>().Select(o => o.Label).ToList();
                Assert.Equal(new[] { "remote-abc", "other-abc" }, labels);

                select.IsDropDownOpen = false;
                Wpf.DoEvents();
                Assert.Equal(string.Empty, select.FilterText);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void GroupedOptions_ShouldInsertGroupHeadersThatCannotBeSelected()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var select = new ElSelect();
            select.Options.Add(new ElSelectOption { Label = "北京", Value = "bj", Group = "华北" });
            select.Options.Add(new ElSelectOption { Label = "上海", Value = "sh", Group = "华东" });
            select.Options.Add(new ElSelectOption { Label = "广州", Value = "gz", Group = "华南" });
            var window = Wpf.ShowOffscreen(select, 300, 160);
            try
            {
                Wpf.DoEvents();
                select.IsDropDownOpen = true;
                Wpf.DoEvents();
                var listBox = FindDescendant<ListBox>(window)!;
                var entries = listBox.Items.Cast<ElSelectOption>().ToList();
                Assert.Equal(6, entries.Count);
                var header = entries[0];
                Assert.True(header.IsGroupHeader);
                Assert.Equal("华北", header.Label);

                listBox.SelectedItem = header;
                RaiseKey(listBox, Key.Enter);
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
    public void ItemsSource_ShouldWrapObjectsWithMemberPaths()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var items = new[]
            {
                new CityItem { Id = 1, Name = "北京" },
                new CityItem { Id = 2, Name = "上海" },
            };
            var select = new ElSelect
            {
                ItemsSource = items,
                DisplayMemberPath = "Name",
                ValueMemberPath = "Id",
            };
            var window = Wpf.ShowOffscreen(select, 300, 160);
            try
            {
                Wpf.DoEvents();
                select.SelectedValue = 2;
                Wpf.DoEvents();
                Assert.Equal("上海", select.DisplayText);
                Assert.True(select.HasSelection);

                select.IsDropDownOpen = true;
                Wpf.DoEvents();
                var listBox = FindDescendant<ListBox>(window)!;
                var entries = listBox.Items.Cast<ElSelectOption>().ToList();
                Assert.Equal(new[] { "北京", "上海" }, entries.Select(e => e.Label));
                Assert.Equal(new object[] { 1, 2 }, entries.Select(e => e.Value!));
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void OptionTemplate_AndDisabledOptions_ShouldRespectCustomTemplateAndSelectionRules()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var template = new DataTemplate();
            var select = new ElSelect { OptionTemplate = template };
            select.Options.Add(new ElSelectOption { Label = "可用", Value = "ok" });
            select.Options.Add(new ElSelectOption { Label = "禁用", Value = "no", Disabled = true });
            var window = Wpf.ShowOffscreen(select, 300, 160);
            try
            {
                Wpf.DoEvents();
                select.IsDropDownOpen = true;
                Wpf.DoEvents();
                var listBox = FindDescendant<ListBox>(window)!;
                Assert.Same(template, listBox.ItemTemplate);

                var disabled = listBox.Items.Cast<ElSelectOption>().Single(o => o.Disabled);
                listBox.SelectedItem = disabled;
                RaiseKey(listBox, Key.Enter);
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
    public void ManyOptions_ShouldOpenWithoutMaterializingAllContainers()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var select = new ElSelect();
            for (var i = 0; i < 500; i++)
            {
                select.Options.Add(new ElSelectOption { Label = "选项 " + i, Value = i });
            }

            var window = Wpf.ShowOffscreen(select, 300, 160);
            try
            {
                Wpf.DoEvents();
                select.IsDropDownOpen = true;
                Wpf.DoEvents();
                var listBox = FindDescendant<ListBox>(window)!;
                Assert.Equal(500, listBox.Items.Count);
                Assert.True(VirtualizingPanel.GetIsVirtualizing(listBox));
                Assert.True(listBox.ItemContainerGenerator.ContainerFromIndex(0) is not null);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void FormReset_ShouldClearSelection()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var select = new ElSelect();
            select.Options.Add(new ElSelectOption { Label = "A", Value = "a" });
            var window = Wpf.ShowOffscreen(select, 300, 160);
            try
            {
                Wpf.DoEvents();
                select.SelectedValue = "a";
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
    public void Placeholder_ShouldShowWhenEmptyAndHideAfterSelection()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var select = new ElSelect { Placeholder = "请选择城市" };
            select.Options.Add(new ElSelectOption { Label = "北京", Value = "bj" });
            var window = Wpf.ShowOffscreen(select, 300, 160);
            try
            {
                Wpf.DoEvents();
                var placeholder = Assert.IsType<TextBlock>(select.Template!.FindName("PART_Placeholder", select));
                Assert.Equal("请选择城市", placeholder.Text);
                Assert.Equal(Visibility.Visible, placeholder.Visibility);

                select.SelectedValue = "bj";
                Wpf.DoEvents();
                Assert.Equal(Visibility.Collapsed, placeholder.Visibility);

                select.SelectedValue = null;
                Wpf.DoEvents();
                Assert.Equal(Visibility.Visible, placeholder.Visibility);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void ClearButton_ShouldHideWhenDisabled()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var select = new ElSelect { Clearable = true };
            select.Options.Add(new ElSelectOption { Label = "北京", Value = "bj" });
            select.SelectedValue = "bj";
            var window = Wpf.ShowOffscreen(select, 300, 160);
            try
            {
                Wpf.DoEvents();
                var clear = Assert.IsType<Button>(select.Template!.FindName(ElSelect.PartClear, select));
                Assert.Equal(Visibility.Visible, clear.Visibility);

                select.IsEnabled = false;
                Wpf.DoEvents();
                Assert.Equal(Visibility.Collapsed, clear.Visibility);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void Size_ShouldMapTokens()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var select = new ElSelect();
            var window = Wpf.ShowOffscreen(select, 300, 160);
            try
            {
                Wpf.DoEvents();
                Assert.Equal(32d, select.Height);
                Assert.Equal(14d, select.FontSize);
                Assert.Equal(new Thickness(11, 0, 11, 0), select.Padding);

                select.Size = ElSize.Small;
                Wpf.DoEvents();
                Assert.Equal(24d, select.Height);
                Assert.Equal(12d, select.FontSize);
                Assert.Equal(new Thickness(7, 0, 7, 0), select.Padding);

                select.Size = ElSize.Large;
                Wpf.DoEvents();
                Assert.Equal(40d, select.Height);
                Assert.Equal(16d, select.FontSize);
                Assert.Equal(new Thickness(15, 0, 15, 0), select.Padding);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void KeyboardUpDown_ShouldSkipDisabledOptions()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var select = new ElSelect { DefaultFirstOption = true };
            select.Options.Add(new ElSelectOption { Label = "禁用", Value = "no", Disabled = true });
            select.Options.Add(new ElSelectOption { Label = "B", Value = "b" });
            select.Options.Add(new ElSelectOption { Label = "C", Value = "c" });
            var window = Wpf.ShowOffscreen(select, 300, 160);
            try
            {
                Wpf.DoEvents();
                select.IsDropDownOpen = true;
                Wpf.DoEvents();
                var listBox = FindDescendant<ListBox>(window)!;
                Assert.Equal("b", ((ElSelectOption)listBox.SelectedItem).Value);

                RaiseKey(listBox, Key.Down);
                Assert.Equal("c", ((ElSelectOption)listBox.SelectedItem).Value);
                RaiseKey(listBox, Key.Down);
                Assert.Equal("c", ((ElSelectOption)listBox.SelectedItem).Value);
                RaiseKey(listBox, Key.Up);
                Assert.Equal("b", ((ElSelectOption)listBox.SelectedItem).Value);

                RaiseKey(listBox, Key.Enter);
                Assert.Equal("b", select.SelectedValue);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void EmptyOptions_ShouldShowCustomEmptyText()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var select = new ElSelect { EmptyText = "暂无选项" };
            var window = Wpf.ShowOffscreen(select, 300, 160);
            try
            {
                Wpf.DoEvents();
                select.IsDropDownOpen = true;
                Wpf.DoEvents();
                var listBox = FindDescendant<ListBox>(window)!;
                var placeholder = Assert.Single(listBox.Items.Cast<ElSelectOption>());
                Assert.True(placeholder.IsPlaceholder);
                Assert.Equal("暂无选项", placeholder.Label);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    private static void RaiseKey(UIElement target, Key key)
    {
        var source = PresentationSource.FromVisual(target) ?? PresentationSource.FromVisual(Application.Current!.MainWindow!);
        target.RaiseEvent(new KeyEventArgs(Keyboard.PrimaryDevice, source!, 0, key)
        {
            RoutedEvent = Keyboard.PreviewKeyDownEvent,
        });
    }

    private static T? FindDescendant<T>(DependencyObject root) where T : DependencyObject
    {
        var count = VisualTreeHelper.GetChildrenCount(root);
        for (var i = 0; i < count; i++)
        {
            var child = VisualTreeHelper.GetChild(root, i);
            if (child is T match)
            {
                return match;
            }

            var nested = FindDescendant<T>(child);
            if (nested is not null)
            {
                return nested;
            }
        }

        return null;
    }

    private static Border? FindAncestorBorder(DependencyObject node)
    {
        var current = VisualTreeHelper.GetParent(node);
        while (current is not null)
        {
            if (current is Border border && border.Child is ListBox)
            {
                return border;
            }

            current = VisualTreeHelper.GetParent(current);
        }

        return null;
    }

    private sealed class CityItem
    {
        public int Id { get; set; }

        public string Name { get; set; } = string.Empty;
    }
}
