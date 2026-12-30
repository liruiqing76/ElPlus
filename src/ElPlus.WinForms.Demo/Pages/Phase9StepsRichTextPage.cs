using System.Drawing;

namespace ElPlus.WinForms.Demo.Pages;

/// <summary>第九阶段 · ElSteps 新增语义（方向 / 状态覆盖 / 简化 / 对齐 / 间距）与 ElRichText（只读 / 占位 / 链接 / 图片 / 选区事件）。</summary>
internal sealed class Phase9StepsRichTextPage : PageBase
{
    private readonly DemoStatusBanner _status;
    private readonly ElSteps _steps;
    private readonly ElRichText _rich;
    private readonly ElButton _directionButton;
    private readonly ElButton _finishStatusButton;
    private readonly ElButton _simpleButton;
    private readonly ElButton _alignButton;
    private readonly ElButton _spaceButton;
    private readonly ElButton _readOnlyButton;
    private readonly ElButton _placeholderButton;

    public Phase9StepsRichTextPage()
        : base(
            "步骤与富文本 · 第九阶段",
            "ElSteps：Direction / FinishStatus / ProcessStatus / Simple / AlignCenter / Space；ElRichText：IsReadOnly / Placeholder / InsertLink / InsertImage / GetXaml / SetXaml / SelectionChanged")
    {
        _status = CreateStatusBanner("操作结果将显示在这里。");
        Body.Controls.Add(_status);

        _steps = new ElSteps
        {
            Width = 880,
            Height = 84,
            Margin = new Padding(0, 0, 0, 16),
        };
        _steps.Items.Add(new ElStep { Title = "选择组件", Description = "从侧边栏进入对应分类" });
        _steps.Items.Add(new ElStep { Title = "调整参数", Description = "在卡片里切换语义属性" });
        _steps.Items.Add(new ElStep { Title = "查看效果", Description = "深浅两套主题均可验证" });
        _steps.SetActive(1);
        Body.Controls.Add(_steps);

        _directionButton = new ElButton { Text = "切换方向", Width = 120, Margin = new Padding(0, 0, 10, 10) };
        _directionButton.Click += (_, _) => ToggleDirection();
        _finishStatusButton = new ElButton { Text = "完成状态 → Success", Width = 150, Margin = new Padding(0, 0, 10, 10) };
        _finishStatusButton.Click += (_, _) => ToggleFinishStatus();
        _simpleButton = new ElButton { Text = "简化模式", Width = 110, Margin = new Padding(0, 0, 10, 10) };
        _simpleButton.Click += (_, _) => ToggleSimple();
        _alignButton = new ElButton { Text = "标题居中", Width = 110, Margin = new Padding(0, 0, 10, 10) };
        _alignButton.Click += (_, _) => ToggleAlignCenter();
        _spaceButton = new ElButton { Text = "间距 +24", Width = 110, Margin = new Padding(0, 0, 10, 10) };
        _spaceButton.Click += (_, _) => ToggleSpace();

        var stepsContent = CreateCard(
            "ElSteps · 新增语义",
            "Direction 切换水平 / 垂直；FinishStatus 与 ProcessStatus 覆盖默认推导（条目自身 Status 优先）；Simple 只画标题与箭头；AlignCenter 让标题围绕圆圈居中；Space 增加相邻步骤间距。");
        stepsContent.Controls.Add(_directionButton);
        stepsContent.Controls.Add(_finishStatusButton);
        stepsContent.Controls.Add(_simpleButton);
        stepsContent.Controls.Add(_alignButton);
        stepsContent.Controls.Add(_spaceButton);

        _rich = new ElRichText
        {
            Width = 860,
            Height = 240,
            Margin = new Padding(0, 0, 0, 12),
        };
        _rich.Placeholder = "在这里输入内容，试试工具栏与下方的链接 / 图片按钮。";
        _rich.SelectionChanged += (_, _) => _status.Text = $"选区：{_rich.SelectionLength} 个字符";

        _readOnlyButton = new ElButton { Text = "切换只读", Width = 110, Margin = new Padding(0, 0, 10, 10) };
        _readOnlyButton.Click += (_, _) => ToggleReadOnly();
        _placeholderButton = new ElButton { Text = "清空（显示占位）", Width = 160, Margin = new Padding(0, 0, 10, 10) };
        _placeholderButton.Click += (_, _) => ClearRichText();
        var linkButton = new ElButton { Text = "插入链接", Width = 110, Margin = new Padding(0, 0, 10, 10) };
        linkButton.Click += (_, _) => _rich.InsertLink("Element Plus 文档", "https://element-plus.org");
        var imageButton = new ElButton { Text = "插入图片", Width = 110, Margin = new Padding(0, 0, 10, 10) };
        imageButton.Click += (_, _) => _rich.InsertImage("https://element-plus.org/images/logo.png", "Element Plus");
        var roundTripButton = new ElButton { Text = "GetXaml → SetXaml", Width = 170, Margin = new Padding(0, 0, 10, 10) };
        roundTripButton.Click += (_, _) => RoundTrip();

        var richContent = CreateCard(
            "ElRichText · 新增语义",
            "IsReadOnly 与 ReadOnly 等价；Placeholder 在内容为空时显示；InsertLink / InsertImage 写入带样式的内容；GetXaml / SetXaml 复用 RTF 序列化；SelectionChanged 在选区变化时触发。");
        richContent.Controls.Add(_rich);
        richContent.Controls.Add(_readOnlyButton);
        richContent.Controls.Add(_placeholderButton);
        richContent.Controls.Add(linkButton);
        richContent.Controls.Add(imageButton);
        richContent.Controls.Add(roundTripButton);
    }

    private void ToggleDirection()
    {
        _steps.Direction = _steps.Direction == ElStepsDirection.Horizontal
            ? ElStepsDirection.Vertical
            : ElStepsDirection.Horizontal;
        _status.Text = $"Direction = {_steps.Direction}";
    }

    private void ToggleFinishStatus()
    {
        _steps.FinishStatus = _steps.FinishStatus == ElStepStatus.Success
            ? ElStepStatus.Finish
            : ElStepStatus.Success;
        _steps.Invalidate();
        _status.Text = $"FinishStatus = {_steps.FinishStatus}";
    }

    private void ToggleSimple()
    {
        _steps.Simple = !_steps.Simple;
        _status.Text = $"Simple = {_steps.Simple}";
    }

    private void ToggleAlignCenter()
    {
        _steps.AlignCenter = !_steps.AlignCenter;
        _steps.Invalidate();
        _status.Text = $"AlignCenter = {_steps.AlignCenter}";
    }

    private void ToggleSpace()
    {
        _steps.Space = double.IsNaN(_steps.Space) ? 24 : double.NaN;
        _steps.Invalidate();
        _status.Text = double.IsNaN(_steps.Space) ? "Space = NaN（紧凑）" : $"Space = {_steps.Space}";
    }

    private void ToggleReadOnly()
    {
        _rich.IsReadOnly = !_rich.IsReadOnly;
        _status.Text = $"IsReadOnly = {_rich.IsReadOnly}";
    }

    private void ClearRichText()
    {
        _rich.Text = string.Empty;
        _status.Text = "已清空，占位提示应可见。";
    }

    private void RoundTrip()
    {
        var xaml = _rich.GetXaml();
        _rich.Text = string.Empty;
        _rich.SetXaml(xaml);
        _status.Text = "GetXaml → 清空 → SetXaml：内容已还原。";
    }
}
