using System.Drawing;
using System.Reflection;
using System.Windows.Forms;

namespace ElPlus.WinForms.Tests;

public class Phase2DisplayTests
{
    internal static object? InvokeNonPublic(object target, string method, params object?[] args)
    {
        var type = target.GetType();
        MethodInfo? info = null;
        while (type is not null && info is null)
        {
            info = type.GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            type = type.BaseType;
        }

        return info!.Invoke(target, args);
    }

    [Fact]
    public void Link_ShouldRaiseClickAndRespectDisabled()
    {
        WinFormsTestHost.Run(() =>
        {
            using var form = WinFormsTestHost.ShowOffscreen(new ElLink { Text = "链接", Width = 80 });
            var link = (ElLink)form.Controls[0];
            var clicks = 0;
            link.Click += (_, _) => clicks++;
            using var bitmap = new Bitmap(link.Width, link.Height);
            link.DrawToBitmap(bitmap, new Rectangle(0, 0, bitmap.Width, bitmap.Height));
            link.PerformClick();
            Assert.Equal(1, clicks);
            link.Enabled = false;
            link.PerformClick();
            Assert.Equal(1, clicks);
        });
    }

    [Fact]
    public void DisplayControls_ShouldPaintWithoutThrowing()
    {
        WinFormsTestHost.Run(() =>
        {
            try
            {
                ElWinThemeManager.Reset();
                using var host = new Panel { Width = 900, Height = 600 };
                var controls = new Control[]
                {
                    new ElText { Text = "文本", Type = ElTextType.Danger, Truncated = true, Width = 100 },
                    new ElTitle { Text = "标题", Level = 2, Width = 200 },
                    new ElParagraph { Text = "一段用于测试自动换行的段落文本内容。", Width = 240 },
                    new ElDivider { Text = "分割", Width = 240 },
                    new ElBadge { Value = 128, Max = 99 },
                    new ElAvatar { Text = "EP" },
                    new ElAlert { Type = ElAlertType.Warning, Title = "标题", Description = "描述", Closable = true, Width = 320 },
                    new ElEmpty { Width = 180, Height = 120 },
                    new ElResult { Status = ElResultStatus.Success, Title = "成功", SubTitle = "副标题", Width = 220, Height = 140 },
                    new ElProgress { Percentage = 50, Width = 240, Height = 22 },
                    new ElProgress { Type = ElProgressType.Circle, Percentage = 60 },
                    new ElSkeleton { Rows = 2, Width = 220 },
                    new ElWatermark { WatermarkText = "Test", Size = new Size(220, 100) },
                    new ElImage { Width = 100, Height = 80, Src = "not-exists.png" },
                };
                foreach (var control in controls)
                {
                    host.Controls.Add(control);
                }

                using var form = WinFormsTestHost.ShowOffscreen(host, 900, 600);
                host.PerformLayout();
                WinFormsTestHost.DoEvents();
                using var bitmap = new Bitmap(host.Width, host.Height);
                host.DrawToBitmap(bitmap, new Rectangle(0, 0, bitmap.Width, bitmap.Height));

                var badge = (ElBadge)controls[4];
                Assert.Equal("99+", badge.DisplayText);

                var progress = (ElProgress)controls[9];
                progress.Percentage = 150;
                Assert.Equal(100, progress.Percentage);
                progress.Percentage = -5;
                Assert.Equal(0, progress.Percentage);
            }
            finally
            {
                ElWinThemeManager.Reset();
            }
        });
    }

    [Fact]
    public void Segmented_ShouldSwitchSelectionByClickAndKeyboard()
    {
        WinFormsTestHost.Run(() =>
        {
            var segmented = new ElSegmented { Width = 220 };
            segmented.Items.Add(new ElOption("日"));
            segmented.Items.Add(new ElOption("周"));
            segmented.Items.Add(new ElOption("月"));
            var changed = 0;
            segmented.SelectedIndexChanged += (_, _) => changed++;
            using var form = WinFormsTestHost.ShowOffscreen(segmented);

            segmented.SelectedIndex = 1;
            Assert.Equal("周", segmented.SelectedItem?.Label);
            Assert.Equal(1, changed);
            segmented.SelectedIndex = 99;
            Assert.Equal(-1, segmented.SelectedIndex);
            Assert.Equal(2, changed);

            InvokeNonPublic(segmented, "OnKeyDown", new KeyEventArgs(Keys.Down));
            Assert.Equal(0, segmented.SelectedIndex);
            InvokeNonPublic(segmented, "OnKeyDown", new KeyEventArgs(Keys.Down));
            Assert.Equal(1, segmented.SelectedIndex);
        });
    }

    [Fact]
    public void Space_ShouldArrangeChildrenWithSpacing()
    {
        WinFormsTestHost.Run(() =>
        {
            var space = new ElSpace { Spacing = 10 };
            var first = new ElButton { Text = "A", Width = 60 };
            var second = new ElButton { Text = "B", Width = 80 };
            space.Controls.Add(first);
            space.Controls.Add(second);
            using var form = WinFormsTestHost.ShowOffscreen(space, 400, 200);
            Assert.Equal(first.Right + 10, second.Left);
            Assert.True(space.Width >= second.Right);
        });
    }

    [Fact]
    public void Card_ShouldOffsetContentBelowHeader()
    {
        WinFormsTestHost.Run(() =>
        {
            var card = new ElCard { Header = "标题", Width = 300, Height = 160 };
            using var form = WinFormsTestHost.ShowOffscreen(card, 400, 240);
            using var bitmap = new Bitmap(card.Width, card.Height);
            card.DrawToBitmap(bitmap, new Rectangle(0, 0, bitmap.Width, bitmap.Height));
            Assert.True(card.Padding.Top > card.TokenPadding.Top);
            Assert.Equal("标题", card.Header);
        });
    }
}

public class Phase2FormTests
{
    private static void InvokeNonPublic(object target, string method, params object?[]? args) =>
        Phase2DisplayTests.InvokeNonPublic(target, method, args ?? Array.Empty<object?>());

    [Fact]
    public void Switch_ShouldToggleByClickAndKeyboard()
    {
        WinFormsTestHost.Run(() =>
        {
            var toggle = new ElSwitch();
            var changed = 0;
            toggle.CheckedChanged += (_, _) => changed++;
            using var form = WinFormsTestHost.ShowOffscreen(toggle);
            InvokeNonPublic(toggle, "OnMouseUp", new MouseEventArgs(MouseButtons.Left, 1, 2, 2, 0));
            Assert.True(toggle.Checked);
            InvokeNonPublic(toggle, "OnKeyDown", new KeyEventArgs(Keys.Space));
            Assert.False(toggle.Checked);
            Assert.Equal(2, changed);
        });
    }

    [Fact]
    public void CheckboxGroup_ShouldTrackSelectedValues()
    {
        WinFormsTestHost.Run(() =>
        {
            var group = new ElCheckboxGroup();
            var apple = new ElCheckbox { Text = "苹果", Value = "apple" };
            var banana = new ElCheckbox { Text = "香蕉", Value = "banana" };
            group.Controls.Add(apple);
            group.Controls.Add(banana);
            using var form = WinFormsTestHost.ShowOffscreen(group, 400, 200);

            var changes = 0;
            group.SelectedValuesChanged += (_, _) => changes++;
            apple.Toggle();
            Assert.Single(group.SelectedValues);
            Assert.Equal("apple", group.SelectedValues[0]);
            Assert.Equal(1, changes);

            group.SelectedValues = new object?[] { "banana" };
            Assert.False(apple.Checked);
            Assert.True(banana.Checked);
            var formValues = (object?[])((IElWinFormControl)group).GetFormValue()!;
            Assert.Equal("banana", formValues[0]);

            group.SelectAll(false);
            Assert.Empty(group.SelectedValues);
        });
    }

    [Fact]
    public void RadioGroup_ShouldKeepSingleSelection()
    {
        WinFormsTestHost.Run(() =>
        {
            var group = new ElRadioGroup();
            var a = new ElRadio { Text = "A", Value = "a" };
            var b = new ElRadioButton { Text = "B", Value = "b" };
            group.Controls.Add(a);
            group.Controls.Add(b);
            using var form = WinFormsTestHost.ShowOffscreen(group, 400, 200);

            a.PerformClick();
            Assert.True(a.Checked);
            Assert.False(b.Checked);
            Assert.Equal("a", group.SelectedValue);

            b.PerformClick();
            Assert.False(a.Checked);
            Assert.True(b.Checked);
            Assert.Equal("b", group.SelectedValue);

            group.SelectedValue = "a";
            Assert.True(a.Checked);
            Assert.False(b.Checked);
        });
    }

    [Fact]
    public void Slider_ShouldClampStepAndSupportKeyboard()
    {
        WinFormsTestHost.Run(() =>
        {
            var slider = new ElSlider { Min = 0, Max = 10, Step = 2, Value = 4, Width = 200 };
            var changed = 0;
            slider.ValueChanged += (_, _) => changed++;
            using var form = WinFormsTestHost.ShowOffscreen(slider);

            slider.Value = 5;
            Assert.Equal(6, slider.Value);
            Assert.Equal(1, changed);
            slider.Value = 99;
            Assert.Equal(10, slider.Value);
            InvokeNonPublic(slider, "OnKeyDown", new KeyEventArgs(Keys.Left));
            Assert.Equal(8, slider.Value);
            slider.Value = -3;
            Assert.Equal(0, slider.Value);
        });
    }

    [Fact]
    public void Rate_ShouldChangeValueAndClear()
    {
        WinFormsTestHost.Run(() =>
        {
            var rate = new ElRate { Max = 5, AllowHalf = true, Width = 180 };
            using var form = WinFormsTestHost.ShowOffscreen(rate);
            rate.Value = 2.5;
            Assert.Equal(2.5, rate.Value);
            rate.Value = 4;
            Assert.Equal(4, rate.Value);
            InvokeNonPublic(rate, "OnKeyDown", new KeyEventArgs(Keys.Right));
            Assert.Equal(4.5, rate.Value);
            rate.Value = 10;
            Assert.Equal(5, rate.Value);
        });
    }

    [Fact]
    public void InputNumber_ShouldStepClampAndFormat()
    {
        WinFormsTestHost.Run(() =>
        {
            try
            {
                ElWinThemeManager.Reset();
                var input = new ElInputNumber { Min = 0, Max = 10, Step = 2, Value = 8, Width = 160 };
                var changed = 0;
                input.ValueChanged += (_, _) => changed++;
                using var form = WinFormsTestHost.ShowOffscreen(input);

                input.Increase();
                Assert.Equal(10, input.Value);
                input.Increase();
                Assert.Equal(10, input.Value);
                Assert.Equal(1, changed);
                input.Decrease();
                Assert.Equal(8, input.Value);
                Assert.Equal("8", input.Editor.Text);

                input.Value = 100;
                Assert.Equal(10, input.Value);
                input.Value = null;
                Assert.Null(input.Value);
                Assert.Equal(string.Empty, input.Editor.Text);
                input.Precision = 2;
                input.Value = 3;
                Assert.Equal("3.00", input.Editor.Text);
            }
            finally
            {
                ElWinThemeManager.Reset();
            }
        });
    }

    [Fact]
    public void InputTag_ShouldAddRemoveAndHandleEnterBackspace()
    {
        WinFormsTestHost.Run(() =>
        {
            try
            {
                ElWinThemeManager.Reset();
                var input = new ElInputTag { Width = 260 };
                var changes = 0;
                input.ValueChanged += (_, _) => changes++;
                using var form = WinFormsTestHost.ShowOffscreen(input);

                input.Editor.Text = "Vue";
                InvokeNonPublic(input.Editor, "OnKeyDown", new KeyEventArgs(Keys.Enter));
                Assert.Single(input.Tags);
                Assert.Equal("Vue", input.Tags[0]);
                Assert.Equal(1, changes);

                input.AddTag("Vue");
                Assert.Single(input.Tags);
                input.AddTag("WinForms");
                Assert.Equal(2, input.Tags.Count);
                Assert.True(input.RemoveTag("Vue"));
                Assert.Single(input.Tags);

                InvokeNonPublic(input.Editor, "OnKeyDown", new KeyEventArgs(Keys.Back));
                Assert.Empty(input.Tags);
                input.ClearTags();
                Assert.Empty(input.Tags);
            }
            finally
            {
                ElWinThemeManager.Reset();
            }
        });
    }

    [Fact]
    public void InputNumber_ThemeChanged_ShouldKeepEditorFontValid()
    {
        WinFormsTestHost.Run(() =>
        {
            try
            {
                ElWinThemeManager.Reset();
                var input = new ElInputNumber { Placeholder = "数字" };
                using var form = WinFormsTestHost.ShowOffscreen(input);
                var editorFont = input.Editor.Font;

                // WinForms 对 Equals 相等的字体赋值是空操作：切主题必须复用同一字体实例，
                // 否则旧字体仍挂在编辑器上却被释放，绘制占位符即抛 ArgumentException。
                ElWinThemeManager.ToggleMode();
                Assert.Same(editorFont, input.Editor.Font);
                _ = input.Editor.Font.SizeInPoints;
            }
            finally
            {
                ElWinThemeManager.Reset();
            }
        });
    }

    [Fact]
    public void InputTag_ThemeChanged_ShouldKeepEditorFontValid()
    {
        WinFormsTestHost.Run(() =>
        {
            try
            {
                ElWinThemeManager.Reset();
                var input = new ElInputTag { Placeholder = "标签" };
                using var form = WinFormsTestHost.ShowOffscreen(input);
                var editorFont = input.Editor.Font;

                ElWinThemeManager.ToggleMode();
                Assert.Same(editorFont, input.Editor.Font);
                _ = input.Editor.Font.SizeInPoints;
            }
            finally
            {
                ElWinThemeManager.Reset();
            }
        });
    }

    [Fact]
    public void Select_ShouldOpenDropdownSelectAndCloseByManager()
    {
        WinFormsTestHost.Run(() =>
        {
            try
            {
                ElWinThemeManager.Reset();
                ElWinOverlayManager.CloseAll();
                var select = new ElSelect { Width = 200, Clearable = true };
                select.Items.Add(new ElOption("A", "a"));
                select.Items.Add(new ElOption("B", "b"));
                select.Items.Add(new ElOption("C", "c"));
                using var form = WinFormsTestHost.ShowOffscreen(select);
                var changes = 0;
                select.SelectedIndexChanged += (_, _) => changes++;

                InvokeNonPublic(select, "OnKeyDown", new KeyEventArgs(Keys.Enter));
                WinFormsTestHost.DoEvents();
                Assert.True(ElWinOverlayManager.IsDropdownVisible);

                InvokeNonPublic(select, "OnKeyDown", new KeyEventArgs(Keys.Down));
                InvokeNonPublic(select, "OnKeyDown", new KeyEventArgs(Keys.Down));
                InvokeNonPublic(select, "OnKeyDown", new KeyEventArgs(Keys.Enter));
                WinFormsTestHost.DoEvents();
                Assert.False(ElWinOverlayManager.IsDropdownVisible);
                Assert.Equal(1, select.SelectedIndex);
                Assert.Equal("B", select.SelectedItem?.Label);
                Assert.Equal(1, changes);

                select.SelectedValue = "c";
                Assert.Equal(2, select.SelectedIndex);
                select.SelectedValue = "missing";
                Assert.Equal(-1, select.SelectedIndex);

                select.SelectedIndex = 0;
                select.ToggleDropdown();
                WinFormsTestHost.DoEvents();
                Assert.True(ElWinOverlayManager.IsDropdownVisible);
                InvokeNonPublic(select, "OnKeyDown", new KeyEventArgs(Keys.Escape));
                WinFormsTestHost.DoEvents();
                Assert.False(ElWinOverlayManager.IsDropdownVisible);
                Assert.Equal(0, select.SelectedIndex);
            }
            finally
            {
                ElWinOverlayManager.CloseAll();
                ElWinThemeManager.Reset();
            }
        });
    }

    [Fact]
    public void Form_ShouldValidateResetAndToggleDisabled()
    {
        WinFormsTestHost.Run(() =>
        {
            try
            {
                ElWinThemeManager.Reset();
                var model = new FormModel { Name = string.Empty, Email = "bad" };
                var form = new ElForm { Model = model, Size = new Size(480, 240), LabelWidth = 80 };
                var nameInput = new ElInput { Width = 220 };
                var nameItem = new ElFormItem { Label = "用户名", Prop = "Name", Location = new Point(0, 0), Size = new Size(460, 58) };
                nameItem.Rules.Add(ElFormRule.Require("请输入用户名"));
                nameItem.Controls.Add(nameInput);

                var emailInput = new ElInput { Width = 220, Text = "bad" };
                var emailItem = new ElFormItem { Label = "邮箱", Prop = "Email", Location = new Point(0, 62), Size = new Size(460, 58) };
                emailItem.Controls.Add(emailInput);

                form.Rules["Email"] = new List<ElFormRule>
                {
                    new() { Pattern = @"^[^@\s]+@[^@\s]+\.[^@\s]+$", Message = "邮箱格式不正确" },
                };
                form.Controls.Add(nameItem);
                form.Controls.Add(emailItem);
                using var host = WinFormsTestHost.ShowOffscreen(form, 520, 300);

                var submitCount = 0;
                form.Submitted += (_, e) =>
                {
                    submitCount++;
                    Assert.False(e.IsValid);
                };

                var result = form.Submit();
                Assert.False(result.IsValid);
                Assert.Equal("请输入用户名", result.GetError("Name"));
                Assert.Equal("邮箱格式不正确", result.GetError("Email"));
                Assert.True(nameItem.HasError);
                Assert.True(nameInput.IsInvalid);
                Assert.Equal(ElValidationState.Error, emailItem.ValidateState);
                Assert.Equal(1, submitCount);

                nameInput.Text = "admin";
                emailInput.Text = "a@b.com";
                model.Name = "admin";
                model.Email = "a@b.com";
                var second = form.Validate();
                Assert.True(second.IsValid);
                Assert.False(nameItem.HasError);
                Assert.False(nameInput.IsInvalid);
                Assert.Equal(ElValidationState.Success, nameItem.ValidateState);

                form.ResetFields();
                Assert.Equal(string.Empty, nameInput.Text);
                Assert.False(nameItem.HasError);
                Assert.Equal(ElValidationState.None, nameItem.ValidateState);

                form.Disabled = true;
                Assert.False(nameInput.Enabled);
                Assert.False(emailInput.Enabled);
                form.Disabled = false;
                Assert.True(nameInput.Enabled);

                model.Name = string.Empty;
                form.ClearValidate();
                Assert.False(form.ValidateField("Name").IsValid);
            }
            finally
            {
                ElWinThemeManager.Reset();
            }
        });
    }

    private sealed class FormModel
    {
        public string? Name { get; set; }

        public string? Email { get; set; }
    }
}
