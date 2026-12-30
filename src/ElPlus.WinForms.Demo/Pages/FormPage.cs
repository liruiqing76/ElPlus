using System.Drawing;

namespace ElPlus.WinForms.Demo.Pages;

internal sealed class FormPage : PageBase
{
    private readonly DemoStatusBanner _resultLabel;

    public FormPage()
        : base("表单输入 · 第二阶段", "ElSwitch / ElCheckbox / ElCheckboxGroup / ElRadio / ElRadioButton / ElRadioGroup / ElSlider / ElRate / ElInputNumber / ElInputTag / ElSelect / ElForm")
    {
        _resultLabel = CreateStatusBanner("交互结果将显示在这里。");
        Body.Controls.Add(_resultLabel);

        BuildSelectionCard();
        BuildValueCard();
        BuildFormCard();
    }

    private void BuildSelectionCard()
    {
        var content = CreateCard("选择控件", "ElSwitch、ElCheckbox / ElCheckboxGroup、ElRadio / ElRadioButton / ElRadioGroup。");

        var switchOn = new ElSwitch { Checked = true, Width = 44, Margin = new Padding(0, 6, 10, 8) };
        switchOn.CheckedChanged += (_, _) => SetResult($"ElSwitch：{switchOn.Checked}");
        content.Controls.Add(switchOn);
        content.Controls.Add(new ElSwitch { ActiveText = "开", InactiveText = "关", Margin = new Padding(0, 4, 10, 8) });
        content.Controls.Add(new ElSwitch { Enabled = false, Margin = new Padding(0, 6, 10, 8) });

        // 轨道内文字 + 值映射：Value 用 "on" / "off" 而不是 bool。
        var inlineSwitch = new ElSwitch
        {
            InlinePrompt = true,
            ActiveText = "ON",
            InactiveText = "OFF",
            ActiveValue = "on",
            InactiveValue = "off",
            Width = 60,
            Margin = new Padding(0, 4, 10, 8),
        };
        inlineSwitch.CheckedChanged += (_, _) => SetResult($"ElSwitch(inline)：{inlineSwitch.Value}");
        content.Controls.Add(inlineSwitch);

        // 加载态：不可切换。
        content.Controls.Add(new ElSwitch { Loading = true, Margin = new Padding(0, 6, 10, 8) });

        // 切换前回调：偶数次切换被拒绝。
        var toggleCount = 0;
        var guardedSwitch = new ElSwitch
        {
            Margin = new Padding(0, 6, 10, 8),
            BeforeChange = target =>
            {
                toggleCount++;
                return Task.FromResult(toggleCount % 3 != 0);
            },
        };
        guardedSwitch.CheckedChanged += (_, _) => SetResult($"ElSwitch(before-change)：{guardedSwitch.Checked}");
        content.Controls.Add(guardedSwitch);

        // 图标字形（WinForms 用 Unicode 字形代替几何图标）。
        content.Controls.Add(new ElSwitch
        {
            ActiveIcon = "✓",
            InactiveIcon = "✕",
            Margin = new Padding(0, 6, 10, 8),
        });

        var checkbox = new ElCheckbox { Text = "复选框", Width = 110, Margin = new Padding(0, 4, 10, 8) };
        checkbox.CheckedChanged += (_, _) => SetResult($"ElCheckbox：{checkbox.Checked}");
        content.Controls.Add(checkbox);
        content.Controls.Add(new ElCheckbox { Text = "半选", Indeterminate = true, Width = 100, Margin = new Padding(0, 4, 10, 8) });
        content.Controls.Add(new ElCheckbox { Text = "禁用", Enabled = false, Width = 100, Margin = new Padding(0, 4, 10, 8) });

        var checkboxGroup = new ElCheckboxGroup { Margin = new Padding(0, 0, 10, 8) };
        checkboxGroup.Min = 1;
        checkboxGroup.Max = 2;
        checkboxGroup.Controls.Add(new ElCheckbox { Text = "苹果", Value = "apple", Margin = new Padding(0, 0, 10, 0) });
        checkboxGroup.Controls.Add(new ElCheckbox { Text = "香蕉", Value = "banana", Margin = new Padding(0, 0, 10, 0) });
        checkboxGroup.Controls.Add(new ElCheckbox { Text = "橙子", Value = "orange", Margin = new Padding(0, 0, 10, 0) });
        checkboxGroup.SelectedValuesChanged += (_, _) => SetResult($"ElCheckboxGroup：{string.Join(",", checkboxGroup.SelectedValues)}");
        checkboxGroup.SelectedValues = new object?[] { "apple" };
        content.Controls.Add(checkboxGroup);

        var buttonGroup = new ElCheckboxGroup { Margin = new Padding(0, 0, 10, 8) };
        buttonGroup.Controls.Add(new ElCheckboxButton { Text = "按钮 A", Value = "a", Width = 84, Margin = new Padding(0, 0, 4, 0) });
        buttonGroup.Controls.Add(new ElCheckboxButton { Text = "按钮 B", Value = "b", Width = 84, Margin = new Padding(0, 0, 4, 0) });
        content.Controls.Add(buttonGroup);

        var radioGroup = new ElRadioGroup { Margin = new Padding(0, 0, 10, 8) };
        radioGroup.Controls.Add(new ElRadio { Text = "选项 A", Value = "a", Margin = new Padding(0, 0, 10, 0) });
        radioGroup.Controls.Add(new ElRadio { Text = "选项 B", Value = "b", Margin = new Padding(0, 0, 10, 0) });
        radioGroup.Controls.Add(new ElRadio { Text = "选项 C", Value = "c", Margin = new Padding(0, 0, 10, 0) });
        radioGroup.SelectedValueChanged += (_, _) => SetResult($"ElRadioGroup：{radioGroup.SelectedValue}");
        radioGroup.SelectedValue = "b";
        content.Controls.Add(radioGroup);

        var radioButtons = new ElRadioGroup { Margin = new Padding(0, 0, 10, 8) };
        radioButtons.Controls.Add(new ElRadioButton { Text = "按钮项 1", Value = 1, Width = 90, Margin = new Padding(0, 0, 4, 0) });
        radioButtons.Controls.Add(new ElRadioButton { Text = "按钮项 2", Value = 2, Width = 90, Margin = new Padding(0, 0, 4, 0) });
        radioButtons.SelectedValue = 1;
        content.Controls.Add(radioButtons);
    }

    private void BuildValueCard()
    {
        var content = CreateCard("数值与输入", "ElSlider、ElRate、ElInputNumber、ElInputTag、ElSelect（下拉浮层经 ElWinOverlayManager 管理）。");

        var slider = new ElSlider { Width = 240, Value = 40, Margin = new Padding(0, 0, 12, 8) };
        slider.ValueChanged += (_, _) => SetResult($"ElSlider：{slider.Value:0.#}");
        content.Controls.Add(slider);

        var rate = new ElRate { Value = 3, AllowHalf = true, ShowScore = true, Width = 180, Margin = new Padding(0, 0, 12, 8) };
        rate.ValueChanged += (_, _) => SetResult($"ElRate：{rate.Value:0.#}");
        content.Controls.Add(rate);

        // 辅助文字：按分值取 <see cref="ElRate.Texts"/> 对应项。
        var textRate = new ElRate
        {
            Value = 2,
            ShowText = true,
            Texts = new[] { "很差", "较差", "一般", "满意", "惊喜" },
            Width = 220,
            Margin = new Padding(0, 0, 12, 8),
        };
        textRate.ValueChanged += (_, _) => SetResult($"ElRate(text)：{textRate.Value:0.#} {textRate.CurrentText}");
        content.Controls.Add(textRate);

        // 自定义字形 + 分值模板。
        content.Controls.Add(new ElRate
        {
            Value = 4,
            ActiveIcon = "★",
            VoidIcon = "☆",
            ShowScore = true,
            ScoreTemplate = "{0:0.0} 分",
            Width = 200,
            Margin = new Padding(0, 0, 12, 8),
        });

        // 按分值区间换色（颜色取主题令牌，随换肤刷新）。
        var theme = ElWinThemeManager.Current;
        content.Controls.Add(new ElRate
        {
            Value = 2,
            Colors = new[] { theme.Color("Danger"), theme.Color("Warning"), theme.Color("Success") },
            VoidColor = theme.Color("Border"),
            Width = 170,
            Margin = new Padding(0, 0, 12, 8),
        });

        var number = new ElInputNumber { Min = 0, Max = 20, Step = 2, Value = 4, Width = 160, Margin = new Padding(0, 0, 12, 8) };
        number.ValueChanged += (_, _) => SetResult($"ElInputNumber：{number.Value}");
        content.Controls.Add(number);
        content.Controls.Add(new ElInputNumber { Precision = 2, Step = 0.5, Placeholder = "小数", Width = 150, Margin = new Padding(0, 0, 12, 8) });

        var inputTag = new ElInputTag { Placeholder = "输入后回车添加", Width = 260, Margin = new Padding(0, 0, 12, 8) };
        inputTag.AddTag("Vue");
        inputTag.AddTag("WinForms");
        inputTag.ValueChanged += (_, _) => SetResult($"ElInputTag：{string.Join(",", inputTag.Tags)}");
        content.Controls.Add(inputTag);

        var select = new ElSelect { Placeholder = "请选择框架", Clearable = true, Width = 220, Margin = new Padding(0, 0, 12, 8) };
        select.Items.Add(new ElOption("Element Plus", "ep"));
        select.Items.Add(new ElOption("ElPlus.WPF", "wpf"));
        select.Items.Add(new ElOption("ElPlus.WinForms", "winforms"));
        select.Items.Add(new ElOption("已禁用选项", "disabled") { Disabled = true });
        select.SelectedIndexChanged += (_, _) => SetResult($"ElSelect：{select.SelectedItem?.Label ?? "未选择"}");
        content.Controls.Add(select);
    }

    private void BuildFormCard()
    {
        var content = CreateCard("ElForm", "表单项自动布局标签、必填星号与校验错误；点击提交触发校验。");
        var form = new ElForm
        {
            Model = new DemoUser { Name = "ElPlus", Age = 18 },
            LabelWidth = 90,
            LabelPosition = ElFormLabelPosition.Right,
            Size = new Size(520, 300),
            Margin = new Padding(0, 0, 12, 8),
        };
        form.Rules["Name"] = new List<ElFormRule> { ElFormRule.Require("请输入用户名") };
        form.Rules["Email"] = new List<ElFormRule>
        {
            ElFormRule.Require("请输入邮箱"),
            new ElFormRule { Pattern = @"^[^@\s]+@[^@\s]+\.[^@\s]+$", Message = "邮箱格式不正确" },
        };

        var nameInput = new ElInput();
        var nameItem = new ElFormItem
        {
            Label = "用户名",
            Prop = "Name",
            Location = new Point(0, 0),
            Size = new Size(500, 58),
        };
        nameItem.Rules.Add(ElFormRule.Require("请输入用户名"));
        nameItem.Controls.Add(nameInput);

        var emailInput = new ElInput { Placeholder = "name@example.com" };
        var emailItem = new ElFormItem
        {
            Label = "邮箱",
            Prop = "Email",
            Location = new Point(0, 62),
            Size = new Size(500, 58),
        };
        emailItem.Controls.Add(emailInput);

        var ageInput = new ElInputNumber { Min = 1, Max = 120 };
        var ageItem = new ElFormItem
        {
            Label = "年龄",
            Prop = "Age",
            Location = new Point(0, 124),
            Size = new Size(500, 58),
        };
        ageItem.Rules.Add(new ElFormRule { Min = 1, Max = 120, Message = "年龄需在 1–120 之间" });
        ageItem.Controls.Add(ageInput);

        var roleSelect = new ElSelect { Placeholder = "请选择角色" };
        roleSelect.Items.Add(new ElOption("管理员", "admin"));
        roleSelect.Items.Add(new ElOption("成员", "member"));
        var roleItem = new ElFormItem
        {
            Label = "角色",
            Prop = "Role",
            Location = new Point(0, 186),
            Size = new Size(500, 58),
        };
        roleItem.Rules.Add(ElFormRule.Require("请选择角色"));
        roleItem.Controls.Add(roleSelect);

        form.Controls.Add(nameItem);
        form.Controls.Add(emailItem);
        form.Controls.Add(ageItem);
        form.Controls.Add(roleItem);

        var submit = new ElButton { Text = "提交校验", Type = ElButtonType.Primary, Width = 110, Location = new Point(500, 190) };
        submit.Click += (_, _) =>
        {
            var result = form.Submit();
            SetResult(result.IsValid
                ? "ElForm 校验通过"
                : $"ElForm 校验失败：{string.Join("；", result.Errors.Select(e => $"{e.Key}={e.Value}"))}");
        };
        content.Controls.Add(form);
        content.Controls.Add(submit);

        var submitInline = new ElButton { Text = "重置", Width = 80, Location = new Point(500, 230) };
        submitInline.Click += (_, _) => form.ResetFields();
        content.Controls.Add(submitInline);
    }

    private void SetResult(string text) => _resultLabel.Text = text;

    private sealed class DemoUser
    {
        public string? Name { get; set; }

        public string? Email { get; set; }

        public double? Age { get; set; }

        public string? Role { get; set; }
    }
}
