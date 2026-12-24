using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using ElPlus.Icons;

namespace ElPlus.Tests;

public class M2FixTests
{
    [Fact]
    public void InputNumber_Placeholder_ShouldShowWhenEmptyAndHideWhenTextPresent()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var input = new ElInputNumber { Placeholder = "请输入数字" };
            var window = Wpf.ShowOffscreen(input, 220, 120);
            try
            {
                Wpf.DoEvents();
                var placeholder = Assert.IsType<TextBlock>(input.Template!.FindName(ElInputNumber.PartPlaceholder, input));
                Assert.Equal("请输入数字", placeholder.Text);
                Assert.Equal(Visibility.Visible, placeholder.Visibility);
                Assert.False(input.HasText);

                input.Value = 5;
                Wpf.DoEvents();
                Assert.Equal(Visibility.Collapsed, placeholder.Visibility);
                Assert.True(input.HasText);

                input.Value = null;
                Wpf.DoEvents();
                Assert.Equal(Visibility.Visible, placeholder.Visibility);
                Assert.False(input.HasText);

                var textBox = Assert.IsType<TextBox>(input.Template!.FindName(ElInputNumber.PartTextBox, input));
                textBox.Text = "12";
                Assert.True(input.HasText);
                Assert.Equal(Visibility.Collapsed, placeholder.Visibility);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void Input_Clear_ShouldRaiseValueChangedOnceAndRaiseClearEvent()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var input = new ElInput { Text = "abc", Clearable = true };
            var valueChanges = 0;
            var clears = 0;
            input.ValueChanged += (_, _) => valueChanges++;
            input.Clear += (_, _) => clears++;
            var window = Wpf.ShowOffscreen(input, 300, 120);
            try
            {
                Wpf.DoEvents();
                var clear = Assert.IsType<Button>(input.Template!.FindName(ElInput.PartClear, input));
                Assert.Equal(Visibility.Visible, clear.Visibility);

                clear.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                Assert.Equal(string.Empty, input.Text);
                Assert.Equal(1, valueChanges);
                Assert.Equal(1, clears);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void Input_ClearIcon_ShouldDefaultToCircleCloseAndAllowOverride()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var defaultInput = new ElInput();
            Assert.Same(ElIcons.CircleClose, defaultInput.ClearIcon);

            var input = new ElInput { Text = "abc", Clearable = true, ClearIcon = ElIcons.Close };
            var window = Wpf.ShowOffscreen(input, 300, 120);
            try
            {
                Wpf.DoEvents();
                var icon = Assert.IsType<ElIcon>(input.Template!.FindName(ElInput.PartClearIcon, input));
                Assert.Same(ElIcons.Close, icon.Data);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void Input_MinLength_ShouldReportErrorStandaloneAndInForm()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var standalone = new ElInput { MinLength = 3, Text = "ab" };
            Assert.True(standalone.HasMinLengthError);
            standalone.Text = "abc";
            Assert.False(standalone.HasMinLengthError);
            standalone.Text = string.Empty;
            Assert.False(standalone.HasMinLengthError);

            var input = new ElInput { MinLength = 3, Text = "ab" };
            var item = new ElFormItem { Prop = "Name", Label = "名称", Content = input };
            var form = new ElForm { Content = item };
            var window = Wpf.ShowOffscreen(form, 400, 200);
            try
            {
                Wpf.DoEvents();
                var invalid = form.Validate().GetAwaiter().GetResult();
                Assert.False(invalid.IsValid);
                Assert.Equal("名称长度不能少于 3 个字符", invalid.GetError("Name"));
                Assert.Equal(ElValidationState.Error, item.ValidateState);

                input.Text = "abc";
                var valid = form.Validate().GetAwaiter().GetResult();
                Assert.True(valid.IsValid);
                Assert.Equal(ElValidationState.Success, item.ValidateState);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void Select_DefaultFirstOptionFalse_ShouldNotHighlightFirstOptionInitially()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var select = new ElSelect();
            select.Options.Add(new ElSelectOption { Label = "北京", Value = "bj" });
            select.Options.Add(new ElSelectOption { Label = "上海", Value = "sh" });
            var window = Wpf.ShowOffscreen(select, 300, 200);
            try
            {
                Wpf.DoEvents();
                select.IsDropDownOpen = true;
                Wpf.DoEvents();
                var listBox = FindDescendant<ListBox>(window)!;
                Assert.Null(listBox.SelectedItem);

                select.IsDropDownOpen = false;
                select.DefaultFirstOption = true;
                Wpf.DoEvents();
                select.IsDropDownOpen = true;
                Wpf.DoEvents();
                listBox = FindDescendant<ListBox>(window)!;
                var highlighted = Assert.IsType<ElSelectOption>(listBox.SelectedItem);
                Assert.Equal("bj", highlighted.Value);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void Select_Events_ShouldRaiseVisibleChangeClearAndRemoveTag()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var select = new ElSelect
            {
                Multiple = true,
                Clearable = true,
                SelectedValues = new List<object?> { "bj", "sh" },
            };
            select.Options.Add(new ElSelectOption { Label = "北京", Value = "bj" });
            select.Options.Add(new ElSelectOption { Label = "上海", Value = "sh" });
            var visibleChanges = new List<bool>();
            var clears = 0;
            ElSelect.RemoveTagEventArgs? removedTag = null;
            select.VisibleChange += (_, e) => visibleChanges.Add(e.Visible);
            select.Clear += (_, _) => clears++;
            select.RemoveTag += (_, e) => removedTag = e;

            var window = Wpf.ShowOffscreen(select, 320, 200);
            try
            {
                Wpf.DoEvents();
                select.IsDropDownOpen = true;
                Wpf.DoEvents();
                select.IsDropDownOpen = false;
                Wpf.DoEvents();
                Assert.Equal(new[] { true, false }, visibleChanges);

                Wpf.DoEvents();
                var tag = FindDescendants<ElTag>(select).First(t => Equals(t.Content, "北京"));
                tag.RaiseEvent(new RoutedEventArgs(ElTag.CloseEvent, tag));
                Wpf.DoEvents();
                Assert.NotNull(removedTag);
                Assert.Equal("bj", removedTag!.Value);
                Assert.Equal("北京", removedTag.Label);
                Assert.Single(select.SelectedValues!);
                Assert.Equal("sh", select.SelectedValues![0]);

                var clear = Assert.IsType<Button>(select.Template!.FindName(ElSelect.PartClear, select));
                clear.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                Wpf.DoEvents();
                Assert.Equal(1, clears);
                Assert.Empty(select.SelectedValues!);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void Select_MaxCollapseTags_ShouldLimitVisibleTags()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            Assert.Equal(1, new ElSelect().MaxCollapseTags);
            var select = new ElSelect { Multiple = true, CollapseTags = true, MaxCollapseTags = 2 };
            select.Options.Add(new ElSelectOption { Label = "A", Value = "a" });
            select.Options.Add(new ElSelectOption { Label = "B", Value = "b" });
            select.Options.Add(new ElSelectOption { Label = "C", Value = "c" });
            select.Options.Add(new ElSelectOption { Label = "D", Value = "d" });
            var window = Wpf.ShowOffscreen(select, 320, 200);
            try
            {
                Wpf.DoEvents();
                select.SelectedValues = new List<object?> { "a", "b", "c", "d" };
                Wpf.DoEvents();
                Assert.Equal(new[] { "A", "B" }, select.VisibleLabels);
                Assert.Equal("+2", select.CollapsedTagsText);
                Assert.True(select.HasCollapsedTags);
                Assert.Equal(Visibility.Visible, select.CollapsedTagsVisibility);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void Select_AllowCreateWithFilterMethod_ShouldApplyFilterMethodToCreatedOption()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var select = new ElSelect
            {
                Filterable = true,
                AllowCreate = true,
                FilterMethod = (query, option) => option.Label == query || option.Label == "上海",
            };
            select.Options.Add(new ElSelectOption { Label = "北京", Value = "bj" });
            select.Options.Add(new ElSelectOption { Label = "上海", Value = "sh" });
            var window = Wpf.ShowOffscreen(select, 320, 200);
            try
            {
                Wpf.DoEvents();
                select.IsDropDownOpen = true;
                Wpf.DoEvents();
                var listBox = FindDescendant<ListBox>(window)!;

                select.FilterText = "自定义";
                Wpf.DoEvents();
                var labels = listBox.Items.Cast<ElSelectOption>().Select(o => o.Label).ToList();
                Assert.Equal(new[] { "自定义", "上海" }, labels);

                select.FilterMethod = (query, option) => option.Label == "上海";
                select.FilterText = "任意";
                Wpf.DoEvents();
                labels = listBox.Items.Cast<ElSelectOption>().Select(o => o.Label).ToList();
                Assert.Equal(new[] { "上海" }, labels);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void Form_Inline_ShouldArrangeItemsHorizontallyAndRestore()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var item1 = new ElFormItem { Label = "名称", Width = 100, Content = new ElInput() };
            var item2 = new ElFormItem { Label = "年龄", Width = 100, Content = new ElInput() };
            var panel = new StackPanel { Children = { item1, item2 } };
            var form = new ElForm { Content = panel };
            var window = Wpf.ShowOffscreen(form, 500, 200);
            try
            {
                Wpf.DoEvents();
                Assert.Equal(Orientation.Vertical, panel.Orientation);

                form.Inline = true;
                Wpf.DoEvents();
                Assert.Equal(Orientation.Horizontal, panel.Orientation);
                Assert.True(item1.EffectiveInline);
                Assert.Equal(new Thickness(0), item1.Margin);
                var p1 = item1.TranslatePoint(new Point(0, 0), form);
                var p2 = item2.TranslatePoint(new Point(0, 0), form);
                Assert.Equal(p1.Y, p2.Y);
                Assert.True(p2.X > p1.X, "Inline 表单应把表单项横向排列");

                form.Inline = false;
                Wpf.DoEvents();
                Assert.Equal(Orientation.Vertical, panel.Orientation);
                Assert.False(item1.EffectiveInline);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void Form_RulesChange_ShouldRefreshRequiredAndRevalidate()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var input = new ElInput { Text = "a" };
            var item = new ElFormItem { Prop = "Name", Label = "名称", Content = input };
            var form = new ElForm { Content = item };
            var window = Wpf.ShowOffscreen(form, 400, 200);
            try
            {
                Wpf.DoEvents();
                form.Rules["Name"] = new List<ElFormRule> { new() { MinLength = 3, Message = "太短" } };
                var result = form.Validate().GetAwaiter().GetResult();
                Assert.False(result.IsValid);
                Assert.Equal("太短", item.Error);
                Assert.False(item.IsRequired);

                form.Rules["Name"] = new List<ElFormRule> { new() { Required = true, Message = "必填" } };
                Wpf.DoEvents();
                Assert.True(item.IsRequired);
                Assert.Null(item.Error);
                Assert.Equal(ElValidationState.Success, item.ValidateState);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void Form_DisabledFalse_ShouldKeepItemOriginallyDisabled()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var item = new ElFormItem { Label = "禁用项", IsEnabled = false, Content = new ElInput() };
            var form = new ElForm { Content = item };
            var window = Wpf.ShowOffscreen(form, 400, 200);
            try
            {
                Wpf.DoEvents();
                Assert.False(item.IsEnabled);

                form.Disabled = true;
                Wpf.DoEvents();
                Assert.False(item.IsEnabled);

                form.Disabled = false;
                Wpf.DoEvents();
                Assert.False(item.IsEnabled);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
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

    private static IEnumerable<T> FindDescendants<T>(DependencyObject root) where T : DependencyObject
    {
        var count = VisualTreeHelper.GetChildrenCount(root);
        for (var i = 0; i < count; i++)
        {
            var child = VisualTreeHelper.GetChild(root, i);
            if (child is T match)
            {
                yield return match;
            }

            foreach (var nested in FindDescendants<T>(child))
            {
                yield return nested;
            }
        }
    }
}
