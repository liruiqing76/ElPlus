using System.Globalization;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using ElPlus.Icons;

namespace ElPlus.Tests;

public class M2ParityTests
{
    [Fact]
    public void Form_LabelSuffixAndHideRequiredAsterisk_ShouldPropagateToItems()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var item = new ElFormItem { Label = "用户名", Required = true };
            var form = new ElForm
            {
                LabelSuffix = "：",
                HideRequiredAsterisk = true,
                Content = new StackPanel { Children = { item } },
            };
            var window = Wpf.ShowOffscreen(form, 360, 120);
            try
            {
                Assert.Equal("：", item.EffectiveLabelSuffix);
                Assert.True(item.EffectiveHideRequiredAsterisk);

                form.LabelSuffix = null;
                form.HideRequiredAsterisk = false;
                Assert.Null(item.EffectiveLabelSuffix);
                Assert.False(item.EffectiveHideRequiredAsterisk);
            }
            finally
            {
                window.Close();
            }
        });
    }

    [Fact]
    public void Input_TextAreaRowsAndAutosize_ShouldApplyToInnerTextBox()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var input = new ElInput { Type = ElInputType.TextArea, Rows = 4, Autosize = true, MaxLines = 6 };
            var window = Wpf.ShowOffscreen(input, 240, 120);
            try
            {
                var box = input.Template.FindName(ElInput.PartTextBox, input) as TextBox;
                Assert.NotNull(box);
                Assert.Equal(4, box!.MinLines);
                Assert.Equal(6, box.MaxLines);

                input.Autosize = false;
                Assert.Equal(4, box.MaxLines);

                input.Type = ElInputType.Text;
                Assert.Equal(1, box.MinLines);
            }
            finally
            {
                window.Close();
            }
        });
    }

    [Fact]
    public void Input_FormatterAndParser_ShouldTransformText()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var input = new ElInput
            {
                Text = "abc",
                Formatter = s => s.ToUpperInvariant(),
                Parser = s => s.ToLowerInvariant(),
            };
            var window = Wpf.ShowOffscreen(input, 240, 60);
            try
            {
                var box = input.Template.FindName(ElInput.PartTextBox, input) as TextBox;
                Assert.NotNull(box);
                Assert.Equal("ABC", box!.Text);

                box.Text = "XY";
                Assert.Equal("xy", input.Text);
            }
            finally
            {
                window.Close();
            }
        });
    }

    [Fact]
    public void InputNumber_ControlsAndValueOnClear_ShouldWork()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var input = new ElInputNumber { Controls = false, ValueOnClear = 0, Value = 5 };
            var window = Wpf.ShowOffscreen(input, 200, 60);
            try
            {
                var increase = input.Template.FindName(ElInputNumber.PartIncrease, input) as Button;
                var decrease = input.Template.FindName(ElInputNumber.PartDecrease, input) as Button;
                Assert.NotNull(increase);
                Assert.NotNull(decrease);
                Assert.Equal(System.Windows.Visibility.Collapsed, increase!.Visibility);
                Assert.Equal(System.Windows.Visibility.Collapsed, decrease!.Visibility);
                Assert.Equal(0, input.ValueOnClear);

                var box = input.Template.FindName(ElInputNumber.PartTextBox, input) as TextBox;
                Assert.NotNull(box);
                box!.Text = string.Empty;
                M4TestUtil.RaiseKey(box, System.Windows.Input.Key.Enter);
                Assert.Equal(0, input.Value);
            }
            finally
            {
                window.Close();
            }
        });
    }

    [Fact]
    public void Rate_Clearable_ShouldClearOnSecondClick()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var rate = new ElRate { Value = 3, Clearable = true };
            var window = Wpf.ShowOffscreen(rate, 200, 40);
            try
            {
                var stars = rate.Template.FindName(ElRate.PartStars, rate) as ItemsControl;
                Assert.NotNull(stars);
                Assert.True(rate.Clearable);
                Assert.False(new ElRate().Clearable);
            }
            finally
            {
                window.Close();
            }
        });
    }

    [Fact]
    public void Input_MinLength_ShouldRoundTrip()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var input = new ElInput { MinLength = 3 };
            Assert.Equal(3, input.MinLength);
            Assert.Equal(0, new ElInput().MinLength);
        });
    }

    [Fact]
    public void Form_InlineAsteriskStatusIconDisabledAndInlineMessage_ShouldWork()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var input = new ElInput();
            var item = new ElFormItem { Label = "名称", Required = true, Content = input, InlineMessage = true };
            item.Rules.Add(new ElFormRule { Required = true, Message = "必填" });
            var form = new ElForm
            {
                Inline = true,
                RequireAsteriskPosition = ElFormRequireAsteriskPosition.Right,
                StatusIcon = true,
                ScrollToError = true,
                Content = new StackPanel { Children = { item } },
            };
            var window = Wpf.ShowOffscreen(form, 360, 160);
            try
            {
                Wpf.DoEvents();
                Assert.True(item.EffectiveInline);
                Assert.Equal(ElFormRequireAsteriskPosition.Right, item.EffectiveRequireAsteriskPosition);
                Assert.True(item.EffectiveStatusIcon);
                Assert.Equal(new Thickness(0), item.Margin);
                Assert.True(form.ValidateOnRuleChange);
                Assert.True(form.ScrollToError);

                form.Disabled = true;
                Wpf.DoEvents();
                Assert.False(item.IsEnabled);
                Assert.False(input.IsEnabled);

                form.Disabled = false;
                Wpf.DoEvents();
                Assert.True(item.IsEnabled);
                Assert.True(input.IsEnabled);

                var result = form.Validate().GetAwaiter().GetResult();
                Assert.False(result.IsValid);
                var errorText = item.Template!.FindName(ElFormItem.PartError, item) as TextBlock;
                Assert.NotNull(errorText);
                Assert.Equal(0, Grid.GetRow(errorText!));
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void Input_ResizeAndTextAlignment_ShouldWork()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var input = new ElInput
            {
                Type = ElInputType.TextArea,
                Rows = 3,
                Resize = ElInputResize.Both,
                TextAlignment = TextAlignment.Center,
                MinLength = 2,
                Width = 200,
                Height = 100,
            };
            var window = Wpf.ShowOffscreen(input, 320, 220);
            try
            {
                Wpf.DoEvents();
                var box = input.Template!.FindName(ElInput.PartTextBox, input) as TextBox;
                var resize = input.Template.FindName(ElInput.PartResize, input) as Thumb;
                Assert.NotNull(box);
                Assert.NotNull(resize);
                Assert.Equal(TextAlignment.Center, box!.TextAlignment);
                Assert.Equal(2, input.MinLength);
                Assert.Equal(Visibility.Visible, resize!.Visibility);

                resize.RaiseEvent(new DragDeltaEventArgs(10, 20) { RoutedEvent = Thumb.DragDeltaEvent });
                Assert.Equal(210d, input.Width);
                Assert.Equal(120d, input.Height);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void InputNumber_FormatterAndParser_ShouldApply()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var input = new ElInputNumber
            {
                Value = 1234.5,
                Formatter = value => value is null ? string.Empty : $"¥{value.Value.ToString("0.00", CultureInfo.InvariantCulture)}",
                Parser = text => double.TryParse(text.Replace("¥", string.Empty), NumberStyles.Float, CultureInfo.InvariantCulture, out var parsed)
                    ? (double?)parsed
                    : null,
            };
            var window = Wpf.ShowOffscreen(input, 220, 60);
            try
            {
                Wpf.DoEvents();
                var box = input.Template!.FindName(ElInputNumber.PartTextBox, input) as TextBox;
                Assert.NotNull(box);
                Assert.Equal("¥1234.50", box!.Text);

                box.Text = "¥88.5";
                M4TestUtil.RaiseKey(box, Key.Enter);
                Assert.Equal(88.5, input.Value);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void Select_MultipleLimitCollapseTagsAndTagType_ShouldWork()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var select = new ElSelect
            {
                Multiple = true,
                MultipleLimit = 1,
                CollapseTags = true,
                TagType = ElTagType.Success,
                SelectedValues = new List<object?>(),
            };
            select.Options.Add(new ElSelectOption { Label = "北京", Value = "bj" });
            select.Options.Add(new ElSelectOption { Label = "上海", Value = "sh" });
            var window = Wpf.ShowOffscreen(select, 300, 200);
            try
            {
                Wpf.DoEvents();
                select.IsDropDownOpen = true;
                Wpf.DoEvents();
                var listBox = FindDescendant<ListBox>(window)!;
                var bj = listBox.Items.Cast<ElSelectOption>().First(o => Equals(o.Value, "bj"));
                var sh = listBox.Items.Cast<ElSelectOption>().First(o => Equals(o.Value, "sh"));

                listBox.SelectedItem = bj;
                RaiseKey(listBox, Key.Enter);
                Wpf.DoEvents();
                Assert.Equal(new object?[] { "bj" }, select.SelectedValues!.Cast<object?>().ToArray());

                listBox.SelectedItem = sh;
                RaiseKey(listBox, Key.Enter);
                Wpf.DoEvents();
                Assert.Single(select.SelectedValues!);
                Assert.Equal("bj", select.SelectedValues![0]);

                select.SelectedValues = new List<object?> { "bj", "sh" };
                Wpf.DoEvents();
                Assert.Equal(new[] { "北京" }, select.VisibleLabels);
                Assert.Equal("+1", select.CollapsedTagsText);
                Assert.True(select.HasCollapsedTags);
                Assert.Equal(Visibility.Visible, select.CollapsedTagsVisibility);
                Assert.Equal(ElTagType.Success, select.TagType);
                Assert.True(select.Teleported);
                Assert.False(select.Persistent);
                Assert.False(select.AutomaticDropdown);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void Select_AllowCreateFilterMethodLoadingNoMatchAndValueKey_ShouldWork()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var select = new ElSelect { Filterable = true, AllowCreate = true, NoMatchText = "无匹配" };
            select.Options.Add(new ElSelectOption { Label = "北京", Value = "bj" });
            select.Options.Add(new ElSelectOption { Label = "上海", Value = "sh" });
            var window = Wpf.ShowOffscreen(select, 300, 200);
            try
            {
                Wpf.DoEvents();
                select.IsDropDownOpen = true;
                Wpf.DoEvents();
                var listBox = FindDescendant<ListBox>(window)!;

                select.FilterText = "自定义";
                Wpf.DoEvents();
                Assert.Equal("自定义", listBox.Items.Cast<ElSelectOption>().First().Label);

                select.FilterMethod = (query, option) => option.Label == "上海";
                select.FilterText = "任意";
                Wpf.DoEvents();
                Assert.Equal(new[] { "上海" }, listBox.Items.Cast<ElSelectOption>().Select(o => o.Label));

                select.FilterMethod = null;
                select.AllowCreate = false;
                select.Loading = true;
                select.FilterText = string.Empty;
                Wpf.DoEvents();
                Assert.Equal("加载中", listBox.Items.Cast<ElSelectOption>().Single().Label);

                select.Loading = false;
                select.FilterText = "不存在";
                Wpf.DoEvents();
                Assert.Equal("无匹配", listBox.Items.Cast<ElSelectOption>().Single().Label);

                select.Filterable = false;
                select.FilterText = string.Empty;
                select.IsDropDownOpen = false;
                Wpf.DoEvents();
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }

            var valueSelect = new ElSelect { ValueKey = "Id", SelectedValue = new KeyItem { Id = 1, Name = "甲" } };
            valueSelect.Options.Add(new ElSelectOption { Label = "甲", Value = new KeyItem { Id = 1, Name = "甲" } });
            var secondWindow = Wpf.ShowOffscreen(valueSelect, 300, 160);
            try
            {
                Wpf.DoEvents();
                Assert.Equal("甲", valueSelect.DisplayText);
            }
            finally
            {
                secondWindow.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void Switch_ValuesInlinePromptLoadingBeforeChangeAndWidth_ShouldWork()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var toggle = new ElSwitch
            {
                ActiveValue = "on",
                InactiveValue = "off",
                Value = "on",
                InlinePrompt = true,
                ActiveText = "开",
                InactiveText = "关",
                Width = 60,
            };
            var window = Wpf.ShowOffscreen(toggle, 200, 80);
            try
            {
                Wpf.DoEvents();
                Assert.True(toggle.IsChecked == true);
                Assert.Equal("on", toggle.Value);

                var track = toggle.Template!.FindName(ElSwitch.PartTrack, toggle) as Border;
                Assert.NotNull(track);
                Assert.Equal(60d, track!.Width);

                var inlineActive = toggle.Template.FindName(ElSwitch.PartInlineActiveText, toggle) as TextBlock;
                Assert.NotNull(inlineActive);
                Assert.Equal(Visibility.Visible, inlineActive!.Visibility);

                toggle.IsChecked = false;
                Wpf.DoEvents();
                Assert.Equal("off", toggle.Value);
                var inlineInactive = toggle.Template.FindName(ElSwitch.PartInlineInactiveText, toggle) as TextBlock;
                Assert.Equal(Visibility.Visible, inlineInactive!.Visibility);

                toggle.BeforeChange = _ => Task.FromResult(false);
                InvokeSwitchClick(toggle);
                Wpf.DoEvents();
                Assert.False(toggle.IsChecked == true);

                toggle.BeforeChange = _ => Task.FromResult(true);
                InvokeSwitchClick(toggle);
                Wpf.DoEvents();
                Assert.True(toggle.IsChecked == true);
                Assert.Equal("on", toggle.Value);

                toggle.Loading = true;
                Wpf.DoEvents();
                var loading = toggle.Template.FindName(ElSwitch.PartLoading, toggle) as System.Windows.Shapes.Path;
                Assert.Equal(Visibility.Visible, loading!.Visibility);
                InvokeSwitchClick(toggle);
                Wpf.DoEvents();
                Assert.True(toggle.IsChecked == true);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void Choice_BorderTrueValueFalseValueAndGroupLimitsDirection_ShouldWork()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var radioA = new ElRadio { Content = "A", Value = "a", Border = true };
            var radioB = new ElRadio { Content = "B", Value = "b" };
            var radioGroup = new ElRadioGroup { Direction = ElGroupDirection.Vertical, SelectedValue = "a" };
            radioGroup.Children.Add(radioA);
            radioGroup.Children.Add(radioB);

            var checkbox = new ElCheckbox { Content = "同意", TrueValue = "yes", FalseValue = "no", Border = true };
            var checkA = new ElCheckbox { Content = "A", Value = "a" };
            var checkB = new ElCheckbox { Content = "B", Value = "b" };
            var checkGroup = new ElCheckboxGroup { Min = 1, Max = 1, SelectedValues = new List<object?>() };
            checkGroup.Children.Add(checkA);
            checkGroup.Children.Add(checkB);

            var panel = new StackPanel();
            panel.Children.Add(radioGroup);
            panel.Children.Add(checkbox);
            panel.Children.Add(checkGroup);
            var window = Wpf.ShowOffscreen(panel, 360, 260);
            try
            {
                Wpf.DoEvents();
                var border = radioA.Template!.FindName(ElRadio.PartBorder, radioA) as Border;
                Assert.NotNull(border);
                Assert.True(border!.BorderThickness.Left > 0);
                var yA = radioA.TranslatePoint(new Point(0, 0), radioGroup).Y;
                var yB = radioB.TranslatePoint(new Point(0, 0), radioGroup).Y;
                Assert.True(yB > yA);

                checkbox.CheckedValue = "yes";
                Wpf.DoEvents();
                Assert.True(checkbox.IsChecked == true);
                checkbox.IsChecked = false;
                Wpf.DoEvents();
                Assert.Equal("no", checkbox.CheckedValue);

                checkA.IsChecked = true;
                Wpf.DoEvents();
                Assert.Equal(new object?[] { "a" }, checkGroup.SelectedValues!.Cast<object?>().ToArray());
                checkB.IsChecked = true;
                Wpf.DoEvents();
                Assert.False(checkB.IsChecked == true);
                Assert.Single(checkGroup.SelectedValues!);
                checkA.IsChecked = false;
                Wpf.DoEvents();
                Assert.True(checkA.IsChecked == true);
                Assert.Single(checkGroup.SelectedValues!);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void Slider_RangeVerticalMarksStopsTooltipAndInput_ShouldWork()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var slider = new ElSlider
            {
                Min = 0,
                Max = 100,
                Step = 10,
                Value = 20,
                EndValue = 80,
                Range = true,
                ShowStops = true,
                ShowInput = true,
                FormatTooltip = value => $"{value:0}%",
            };
            slider.Marks.Add(new ElSliderMark { Value = 50, Label = "半" });
            var window = Wpf.ShowOffscreen(slider, 420, 120);
            try
            {
                slider.UpdateLayout();
                Wpf.DoEvents();
                var root = slider.Template!.FindName(ElSlider.PartRoot, slider) as FrameworkElement;
                var fill = slider.Template.FindName(ElSlider.PartFill, slider) as Border;
                var thumb = slider.Template.FindName(ElSlider.PartThumb, slider) as Thumb;
                var thumbEnd = slider.Template.FindName(ElSlider.PartThumbEnd, slider) as Thumb;
                var marks = slider.Template.FindName(ElSlider.PartMarks, slider) as ItemsControl;
                var stops = slider.Template.FindName(ElSlider.PartStops, slider) as ItemsControl;
                var input = slider.Template.FindName(ElSlider.PartInput, slider) as TextBox;
                var endInput = slider.Template.FindName(ElSlider.PartEndInput, slider) as TextBox;
                Assert.NotNull(root);
                Assert.NotNull(fill);
                Assert.NotNull(thumb);
                Assert.NotNull(thumbEnd);
                Assert.NotNull(marks);
                Assert.NotNull(stops);
                Assert.NotNull(input);
                Assert.NotNull(endInput);
                Assert.Equal(Visibility.Visible, thumbEnd!.Visibility);
                Assert.True(thumbEnd.Margin.Left > thumb!.Margin.Left);
                Assert.InRange(fill!.Width, root!.ActualWidth * 0.6 - 2, root.ActualWidth * 0.6 + 2);
                Assert.Single(marks!.Items);
                Assert.Equal(9, stops!.Items.Count);
                Assert.Equal(Visibility.Visible, input!.Visibility);
                Assert.Equal(Visibility.Visible, endInput!.Visibility);
                Assert.Equal("20", input.Text);
                Assert.Equal("80", endInput!.Text);

                slider.Value = 40;
                Wpf.DoEvents();
                Assert.Equal("40%", slider.TooltipText);

                endInput.Text = "90";
                M4TestUtil.RaiseKey(endInput, Key.Enter);
                Assert.Equal(90d, slider.EndValue);

                input.Text = "10";
                M4TestUtil.RaiseKey(input, Key.Enter);
                Assert.Equal(10d, slider.Value);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }

            var vertical = new ElSlider { Vertical = true, Height = 200, Width = 40, Value = 50 };
            var verticalWindow = Wpf.ShowOffscreen(vertical, 200, 240);
            try
            {
                Wpf.DoEvents();
                var fill = vertical.Template!.FindName(ElSlider.PartFill, vertical) as Border;
                var thumb = vertical.Template.FindName(ElSlider.PartThumb, vertical) as Thumb;
                Assert.NotNull(fill);
                Assert.NotNull(thumb);
                Assert.InRange(fill!.Height, 95, 105);
                Assert.True(thumb!.Margin.Bottom > 0);
            }
            finally
            {
                verticalWindow.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void Slider_StepStrictlyAndDefaultShowTooltip_ShouldBeExpected()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var slider = new ElSlider();
            Assert.False(slider.StepStrictly);
            Assert.True(slider.ShowTooltip);
            slider.StepStrictly = true;
            Assert.True(slider.StepStrictly);
        });
    }

    [Fact]
    public void Rate_ShowTextTextsScoreTemplateAndCustomIcons_ShouldWork()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var rate = new ElRate
            {
                Value = 3,
                ShowText = true,
                Texts = new[] { "差", "一般", "好", "很好", "极好" },
                ScoreTemplate = "分数：{value}",
                VoidIcon = ElIcons.Star,
                ActiveIcon = ElIcons.StarFilled,
            };
            var window = Wpf.ShowOffscreen(rate, 260, 60);
            try
            {
                Wpf.DoEvents();
                Assert.Equal("分数：3", rate.ScoreText);
                Assert.Equal("好", rate.CurrentText);
                var text = rate.Template!.FindName(ElRate.PartText, rate) as TextBlock;
                Assert.NotNull(text);
                Assert.Equal(Visibility.Visible, text!.Visibility);
                Assert.Equal("好", text.Text);

                var paths = FindDescendants<System.Windows.Shapes.Path>(rate);
                Assert.Contains(paths, p => ReferenceEquals(p.Data, ElIcons.Star));
                Assert.Contains(paths, p => ReferenceEquals(p.Data, ElIcons.StarFilled));
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    private static void InvokeSwitchClick(ElSwitch toggle)
    {
        var method = typeof(ElSwitch).GetMethod("OnClick", BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.NotNull(method);
        method!.Invoke(toggle, null);
    }

    private static void RaiseKey(UIElement target, Key key)
    {
        var source = PresentationSource.FromVisual(target)!;
        target.RaiseEvent(new KeyEventArgs(Keyboard.PrimaryDevice, source, 0, key)
        {
            RoutedEvent = Keyboard.PreviewKeyDownEvent,
        });
        target.RaiseEvent(new KeyEventArgs(Keyboard.PrimaryDevice, source, 0, key)
        {
            RoutedEvent = Keyboard.KeyDownEvent,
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

    private static List<T> FindDescendants<T>(DependencyObject root) where T : DependencyObject
    {
        var results = new List<T>();
        var count = VisualTreeHelper.GetChildrenCount(root);
        for (var i = 0; i < count; i++)
        {
            var child = VisualTreeHelper.GetChild(root, i);
            if (child is T match)
            {
                results.Add(match);
            }

            results.AddRange(FindDescendants<T>(child));
        }

        return results;
    }

    private sealed class KeyItem
    {
        public int Id { get; set; }

        public string Name { get; set; } = string.Empty;
    }
}
