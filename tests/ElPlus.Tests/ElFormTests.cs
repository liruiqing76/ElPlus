using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace ElPlus.Tests;

public class ElFormTests
{
    [Fact]
    public void Defaults_ShouldBeExpected()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var form = new ElForm();
            Assert.Null(form.Model);
            Assert.True(double.IsNaN(form.LabelWidth));
            Assert.Equal(ElFormLabelPosition.Right, form.LabelPosition);
            Assert.True(form.ShowMessage);
            Assert.Null(form.Size);
            Assert.Empty(form.Rules);

            var item = new ElFormItem();
            Assert.Null(item.Prop);
            Assert.Null(item.Label);
            Assert.True(double.IsNaN(item.LabelWidth));
            Assert.Null(item.LabelPosition);
            Assert.False(item.Required);
            Assert.Null(item.ShowMessage);
            Assert.Equal(ElValidationState.None, item.ValidateState);
            Assert.False(item.IsRequired);
            Assert.False(item.HasError);
            Assert.Null(item.Error);
        });
    }

    [Fact]
    public void Validate_ShouldRunRulesAndDriveInheritedValidationState()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var input = new ElInput { Text = string.Empty };
            var item = new ElFormItem { Prop = "UserName", Label = "用户名", Content = input };
            item.Rules.Add(new ElFormRule { Required = true, MinLength = 3, MaxLength = 8 });
            var form = new ElForm { Content = item };
            var window = Wpf.ShowOffscreen(form, 400, 200);
            try
            {
                Wpf.DoEvents();
                Assert.True(item.IsRequired);
                var requiredPart = Assert.IsType<TextBlock>(item.Template!.FindName(ElFormItem.PartRequired, item));
                Assert.Equal(Visibility.Visible, requiredPart.Visibility);

                var result = form.Validate().GetAwaiter().GetResult();
                Assert.False(result.IsValid);
                Assert.Equal("用户名不能为空", result.GetError("UserName"));
                Assert.Equal(ElValidationState.Error, item.ValidateState);
                Assert.Equal(ElValidationState.Error, ElValidate.GetState(input));
                Assert.Equal("用户名不能为空", item.Error);
                Assert.True(item.HasError);
                Assert.True(item.ShowError);
                var errorPart = Assert.IsType<TextBlock>(item.Template!.FindName(ElFormItem.PartError, item));
                Assert.Equal(Visibility.Visible, errorPart.Visibility);

                input.Text = "ab";
                result = form.Validate().GetAwaiter().GetResult();
                Assert.Equal("用户名长度不能少于 3 个字符", result.GetError("UserName"));

                input.Text = "abcdefghi";
                result = form.Validate().GetAwaiter().GetResult();
                Assert.Equal("用户名长度不能超过 8 个字符", result.GetError("UserName"));

                input.Text = "alice";
                result = form.Validate().GetAwaiter().GetResult();
                Assert.True(result.IsValid);
                Assert.Empty(result.Errors);
                Assert.Equal(ElValidationState.Success, item.ValidateState);
                Assert.Equal(ElValidationState.Success, ElValidate.GetState(input));
                Assert.Null(item.Error);
                Assert.Equal(Visibility.Collapsed, errorPart.Visibility);

                form.ClearValidate();
                Assert.Equal(ElValidationState.None, item.ValidateState);
                Assert.Equal(ElValidationState.None, ElValidate.GetState(input));
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void Rules_ShouldSupportPatternRangeAndCustomValidators()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var input = new ElInput();
            var item = new ElFormItem { Prop = "Email", Label = "邮箱", Content = input };
            item.Rules.Add(new ElFormRule { Pattern = @"^[^@\s]+@[^@\s]+\.[^@\s]+$", Message = "邮箱格式不正确" });
            var form = new ElForm { Content = item };
            var window = Wpf.ShowOffscreen(form, 400, 200);
            try
            {
                Wpf.DoEvents();
                input.Text = "bad";
                var result = form.Validate().GetAwaiter().GetResult();
                Assert.Equal("邮箱格式不正确", result.GetError("Email"));

                input.Text = "a@b.com";
                result = form.Validate().GetAwaiter().GetResult();
                Assert.True(result.IsValid);

                item.Rules.Clear();
                item.Rules.Add(new ElFormRule { Min = 1, Max = 10 });
                input.Text = "5";
                Assert.True(form.Validate().GetAwaiter().GetResult().IsValid);
                input.Text = "11";
                Assert.False(form.Validate().GetAwaiter().GetResult().IsValid);
                input.Text = "abc";
                Assert.False(form.Validate().GetAwaiter().GetResult().IsValid);

                item.Rules.Clear();
                item.Rules.Add(new ElFormRule
                {
                    Validator = value => Equals(value, "ok") ? null : "自定义校验失败",
                });
                input.Text = "no";
                Assert.Equal("自定义校验失败", form.Validate().GetAwaiter().GetResult().GetError("Email"));
                input.Text = "ok";
                Assert.True(form.Validate().GetAwaiter().GetResult().IsValid);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void AsyncValidator_ShouldExposeValidatingState_ThenFinalResult()
    {
        Wpf.EnsureTheme();
        var completion = new TaskCompletionSource<string?>();
        Wpf.Run(() =>
        {
            var item = new ElFormItem { Prop = "Code", Label = "编码", Content = new ElInput { Text = "abc" } };
            item.Rules.Add(new ElFormRule { AsyncValidator = _ => completion.Task });
            var form = new ElForm { Content = item };
            var window = Wpf.ShowOffscreen(form, 400, 200);
            try
            {
                Wpf.DoEvents();
                var task = form.Validate();
                Assert.Equal(ElValidationState.Validating, item.ValidateState);

                completion.SetResult("编码已被占用");
                Wpf.DoEvents();
                var result = task.GetAwaiter().GetResult();
                Assert.False(result.IsValid);
                Assert.Equal("编码已被占用", result.GetError("Code"));
                Assert.Equal(ElValidationState.Error, item.ValidateState);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void BlurAndChangeTriggers_ShouldFilterRulesByTrigger()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var input = new ElInput();
            var item = new ElFormItem { Prop = "Name", Label = "名称", Content = input };
            item.Rules.Add(new ElFormRule { Required = true, Trigger = ElFormTrigger.Blur, Message = "失焦必填" });
            var form = new ElForm { Content = item };
            var window = Wpf.ShowOffscreen(form, 400, 200);
            try
            {
                Wpf.DoEvents();

                ElValidate.RaiseValidateRequested(input, ElFormTrigger.Change);
                Wpf.DoEvents();
                Assert.Null(item.Error);

                ElValidate.RaiseValidateRequested(input, ElFormTrigger.Blur);
                Wpf.DoEvents();
                Assert.Equal("失焦必填", item.Error);

                input.Text = "abc";
                var textBox = Assert.IsType<TextBox>(input.Template!.FindName(ElInput.PartTextBox, input));
                textBox.Text = string.Empty;
                Wpf.DoEvents();
                Assert.Equal("失焦必填", item.Error);

                // Submit 时忽略触发器过滤，全部规则都执行
                var result = form.Validate().GetAwaiter().GetResult();
                Assert.False(result.IsValid);
                Assert.Equal("失焦必填", result.GetError("Name"));
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void FormRulesDictionary_ShouldMergeWithItemRules_AndUpdateRequired()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var item = new ElFormItem { Prop = "Age", Label = "年龄", Content = new ElInputNumber { Value = 12 } };
            var form = new ElForm { Content = item };
            form.Rules["Age"] = new List<ElFormRule> { new() { Min = 18, Message = "年龄需满 18 岁" } };
            var window = Wpf.ShowOffscreen(form, 400, 200);
            try
            {
                Wpf.DoEvents();
                Assert.False(item.IsRequired);
                var result = form.Validate().GetAwaiter().GetResult();
                Assert.Equal("年龄需满 18 岁", result.GetError("Age"));

                item.Content = new ElInputNumber { Value = 20 };
                result = form.Validate().GetAwaiter().GetResult();
                Assert.True(result.IsValid);

                form.Rules["Age"].Add(new ElFormRule { Required = true });
                item.Rules.Add(new ElFormRule { Required = true });
                Wpf.DoEvents();
                Assert.True(item.IsRequired);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void ValidateField_ClearValidate_AndResetFields_ShouldWork()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var nameInput = new ElInput { Text = "initial" };
            var nameItem = new ElFormItem { Prop = "Name", Label = "名称", Content = nameInput };
            nameItem.Rules.Add(new ElFormRule { Required = true });
            var ageInput = new ElInputNumber { Value = 10 };
            var ageItem = new ElFormItem { Prop = "Age", Label = "年龄", Content = ageInput };
            ageItem.Rules.Add(new ElFormRule { Min = 18 });
            var panel = new StackPanel();
            panel.Children.Add(nameItem);
            panel.Children.Add(ageItem);
            var form = new ElForm { Content = panel };
            var window = Wpf.ShowOffscreen(form, 400, 300);
            try
            {
                Wpf.DoEvents();

                var fieldResult = form.ValidateField("Age").GetAwaiter().GetResult();
                Assert.False(fieldResult.IsValid);
                Assert.Single(fieldResult.Errors);
                Assert.Equal(ElValidationState.None, nameItem.ValidateState);
                Assert.Equal(ElValidationState.Error, ageItem.ValidateState);

                nameInput.Text = "changed";
                ageInput.Value = 30;
                form.ResetFields();
                Assert.Equal("initial", nameInput.Text);
                Assert.Equal(10d, ageInput.Value);
                Assert.Equal(ElValidationState.None, ageItem.ValidateState);
                Assert.Equal(ElValidationState.None, nameItem.ValidateState);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void Submit_ShouldValidateAndRaiseSubmittedEvent()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var item = new ElFormItem { Prop = "Name", Label = "名称", Content = new ElInput() };
            item.Rules.Add(new ElFormRule { Required = true });
            var form = new ElForm { Content = item };
            ElFormSubmitEventArgs? captured = null;
            form.Submitted += (_, e) => captured = e;
            var window = Wpf.ShowOffscreen(form, 400, 200);
            try
            {
                Wpf.DoEvents();
                var result = form.Submit().GetAwaiter().GetResult();
                Assert.False(result.IsValid);
                Assert.NotNull(captured);
                Assert.False(captured!.IsValid);
                Assert.Equal(result.GetError("Name"), captured.Result.GetError("Name"));

                item.Content = new ElInput { Text = "ok" };
                result = form.Submit().GetAwaiter().GetResult();
                Assert.True(result.IsValid);
                Assert.True(captured!.IsValid);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void Model_ShouldResolveDottedPropertyPath()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var model = new SampleModel { User = new SampleUser { Name = string.Empty } };
            var item = new ElFormItem { Prop = "User.Name", Label = "用户名", Content = new ElInput() };
            item.Rules.Add(new ElFormRule { Required = true, Message = "请填写用户名" });
            var form = new ElForm { Model = model, Content = item };
            var window = Wpf.ShowOffscreen(form, 400, 200);
            try
            {
                Wpf.DoEvents();
                Assert.Equal("请填写用户名", form.Validate().GetAwaiter().GetResult().GetError("User.Name"));

                model.User.Name = "alice";
                Assert.True(form.Validate().GetAwaiter().GetResult().IsValid);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void NestedForms_ShouldValidateTogether()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var outerItem = new ElFormItem { Prop = "Outer", Label = "外层", Content = new ElInput() };
            outerItem.Rules.Add(new ElFormRule { Required = true, Message = "外层必填" });
            var innerItem = new ElFormItem { Prop = "Inner", Label = "内层", Content = new ElInput() };
            innerItem.Rules.Add(new ElFormRule { Required = true, Message = "内层必填" });
            var innerForm = new ElForm { Content = innerItem };
            var panel = new StackPanel();
            panel.Children.Add(outerItem);
            panel.Children.Add(innerForm);
            var outerForm = new ElForm { Content = panel };
            var window = Wpf.ShowOffscreen(outerForm, 400, 300);
            try
            {
                Wpf.DoEvents();
                var result = outerForm.Validate().GetAwaiter().GetResult();
                Assert.False(result.IsValid);
                Assert.Equal("外层必填", result.GetError("Outer"));
                Assert.Equal("内层必填", result.GetError("Inner"));

                outerItem.Content = new ElInput { Text = "a" };
                innerItem.Content = new ElInput { Text = "b" };
                result = outerForm.Validate().GetAwaiter().GetResult();
                Assert.True(result.IsValid);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void LabelSettings_ShouldInheritFromForm_AndAllowItemOverride()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var item = new ElFormItem { Prop = "Name", Label = "名称", Content = new ElInput() };
            var form = new ElForm { LabelWidth = 120, LabelPosition = ElFormLabelPosition.Top, Content = item };
            var window = Wpf.ShowOffscreen(form, 400, 200);
            try
            {
                Wpf.DoEvents();
                Assert.Equal(ElFormLabelPosition.Top, item.EffectiveLabelPosition);
                var column = Assert.IsType<ColumnDefinition>(item.Template!.FindName(ElFormItem.PartLabelColumn, item));
                Assert.Equal(new GridLength(120), column.Width);
                var label = Assert.IsType<StackPanel>(item.Template!.FindName(ElFormItem.PartLabel, item));
                Assert.Equal(2, Grid.GetColumnSpan(label));
                Assert.Equal(0, Grid.GetRow(label));
                Assert.Equal(0, Grid.GetColumn(label));

                form.LabelPosition = ElFormLabelPosition.Left;
                Wpf.DoEvents();
                Assert.Equal(ElFormLabelPosition.Left, item.EffectiveLabelPosition);

                item.LabelPosition = ElFormLabelPosition.Top;
                item.LabelWidth = 80;
                Wpf.DoEvents();
                Assert.Equal(ElFormLabelPosition.Top, item.EffectiveLabelPosition);
                Assert.Equal(new GridLength(80), column.Width);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void ShowMessage_ShouldHideErrorTextButKeepState()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var item = new ElFormItem { Prop = "Name", Label = "名称", Content = new ElInput() };
            item.Rules.Add(new ElFormRule { Required = true });
            var form = new ElForm { Content = item, ShowMessage = false };
            var window = Wpf.ShowOffscreen(form, 400, 200);
            try
            {
                Wpf.DoEvents();
                Assert.False(form.Validate().GetAwaiter().GetResult().IsValid);
                Assert.Equal(ElValidationState.Error, item.ValidateState);
                Assert.True(item.HasError);
                Assert.False(item.ShowError);
                var errorPart = Assert.IsType<TextBlock>(item.Template!.FindName(ElFormItem.PartError, item));
                Assert.Equal(Visibility.Collapsed, errorPart.Visibility);

                form.ShowMessage = true;
                Wpf.DoEvents();
                Assert.True(item.ShowError);
                Assert.Equal(Visibility.Visible, errorPart.Visibility);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void ResetFields_ShouldRestoreChoiceSelectSliderAndRateValues()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var select = new ElSelect();
            select.Options.Add(new ElSelectOption { Label = "A", Value = "a" });
            select.Options.Add(new ElSelectOption { Label = "B", Value = "b" });
            select.SelectedValue = "a";
            var checkbox = new ElCheckbox { Value = "read", Content = "阅读" };
            var checkGroup = new ElCheckboxGroup { SelectedValues = new List<object> { "read" } };
            checkGroup.Children.Add(checkbox);
            var slider = new ElSlider { Value = 30 };
            var rate = new ElRate { Value = 3 };
            var number = new ElInputNumber { Value = 2 };
            var panel = new StackPanel();
            panel.Children.Add(new ElFormItem { Label = "城市", Content = select });
            panel.Children.Add(new ElFormItem { Label = "兴趣", Content = checkGroup });
            panel.Children.Add(new ElFormItem { Label = "音量", Content = slider });
            panel.Children.Add(new ElFormItem { Label = "评分", Content = rate });
            panel.Children.Add(new ElFormItem { Label = "数量", Content = number });
            var form = new ElForm { Content = panel };
            var window = Wpf.ShowOffscreen(form, 420, 520);
            try
            {
                Wpf.DoEvents();
                select.SelectedValue = "b";
                checkbox.IsChecked = true;
                Wpf.DoEvents();
                slider.Value = 80;
                rate.Value = 5;
                number.Value = 9;
                Wpf.DoEvents();

                form.ResetFields();
                Wpf.DoEvents();
                Assert.Equal("a", select.SelectedValue);
                Assert.Single(checkGroup.SelectedValues!);
                Assert.Equal("read", checkGroup.SelectedValues[0]);
                Assert.Equal(30d, slider.Value);
                Assert.Equal(3d, rate.Value);
                Assert.Equal(2d, number.Value);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void Required_ShouldFailForEmptyCollectionValue()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var group = new ElCheckboxGroup();
            var item = new ElFormItem { Prop = "Hobbies", Label = "兴趣", Content = group };
            item.Rules.Add(new ElFormRule { Required = true, Message = "至少选择一项" });
            var form = new ElForm { Content = item };
            var window = Wpf.ShowOffscreen(form, 400, 200);
            try
            {
                Wpf.DoEvents();
                var invalid = form.Validate().GetAwaiter().GetResult();
                Assert.False(invalid.IsValid);
                Assert.Equal("至少选择一项", invalid.GetError("Hobbies"));

                group.SelectedValues = new List<object> { "read" };
                var valid = form.Validate().GetAwaiter().GetResult();
                Assert.True(valid.IsValid);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void ShowMessage_ItemOverride_ShouldShowErrorWhenFormHidesIt()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var item = new ElFormItem
            {
                Prop = "Name",
                Label = "名称",
                ShowMessage = true,
                Content = new ElInput(),
            };
            item.Rules.Add(new ElFormRule { Required = true, Message = "请输入名称" });
            var form = new ElForm { Content = item, ShowMessage = false };
            var window = Wpf.ShowOffscreen(form, 400, 200);
            try
            {
                Wpf.DoEvents();
                var result = form.Validate().GetAwaiter().GetResult();
                Assert.False(result.IsValid);
                Assert.True(item.ShowError);
                var errorPart = Assert.IsType<TextBlock>(item.Template!.FindName(ElFormItem.PartError, item));
                Assert.Equal(Visibility.Visible, errorPart.Visibility);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void LabelPosition_Top_ShouldSpanContentAndErrorRows()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var item = new ElFormItem { Label = "名称", Content = new ElInput() };
            var form = new ElForm { Content = item, LabelPosition = ElFormLabelPosition.Top };
            var window = Wpf.ShowOffscreen(form, 400, 200);
            try
            {
                Wpf.DoEvents();
                var content = Assert.IsType<ContentPresenter>(item.Template!.FindName(ElFormItem.PartContent, item));
                var error = Assert.IsType<TextBlock>(item.Template!.FindName(ElFormItem.PartError, item));
                var label = Assert.IsType<StackPanel>(item.Template!.FindName(ElFormItem.PartLabel, item));
                Assert.Equal(1, Grid.GetRow(content));
                Assert.Equal(0, Grid.GetColumn(content));
                Assert.Equal(2, Grid.GetColumnSpan(content));
                Assert.Equal(2, Grid.GetRow(error));
                Assert.Equal(2, Grid.GetColumnSpan(error));
                Assert.Equal(2, Grid.GetColumnSpan(label));

                form.LabelPosition = ElFormLabelPosition.Right;
                Wpf.DoEvents();
                Assert.Equal(0, Grid.GetRow(content));
                Assert.Equal(1, Grid.GetColumn(content));
                Assert.Equal(1, Grid.GetColumnSpan(content));
                Assert.Equal(1, Grid.GetRow(error));
                Assert.Equal(1, Grid.GetColumn(error));
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void ValidateField_UnknownProp_ShouldReturnValidEmptyResult()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var form = new ElForm();
            var result = form.ValidateField("Missing").GetAwaiter().GetResult();
            Assert.True(result.IsValid);
            Assert.Empty(result.Errors);
            Assert.Throws<ArgumentNullException>(() => form.ValidateField(null!).GetAwaiter().GetResult());
        });
    }

    private sealed class SampleModel
    {
        public SampleUser User { get; set; } = new();
    }

    private sealed class SampleUser
    {
        public string Name { get; set; } = string.Empty;
    }
}
