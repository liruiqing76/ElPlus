using System.Drawing;

namespace ElPlus.WinForms.Demo.Pages;

internal sealed class ControlsPage : PageBase
{
    private readonly ElTooltip _tooltip;
    private readonly DemoStatusBanner _resultLabel;

    public ControlsPage()
        : base("基础控件 · 第一批", "ElButton / ElTag / ElInput / ElTooltip / ElDialog；全部由 WinForms 原生自绘或托管原生编辑器实现。")
    {
        _resultLabel = CreateStatusBanner("交互结果将显示在这里。");
        Body.Controls.Add(_resultLabel);

        var buttonContent = CreateCard("ElButton", "类型、尺寸、禁用、悬停 / 按下 / 焦点态与键盘触发（Space / Enter）。");
        foreach (var type in Enum.GetValues<ElButtonType>())
        {
            var button = new ElButton
            {
                Text = type.ToString(),
                Type = type,
                Width = 100,
                Margin = new Padding(0, 0, 8, 8),
            };
            button.Click += (_, _) => _resultLabel.Text = $"点击按钮：{button.Text}";
            buttonContent.Controls.Add(button);
        }

        var disabled = new ElButton { Text = "Disabled", Enabled = false, Width = 100, Margin = new Padding(0, 0, 8, 8) };
        buttonContent.Controls.Add(disabled);

        foreach (var size in new[] { ElSize.Small, ElSize.Default, ElSize.Large })
        {
            buttonContent.Controls.Add(new ElButton { Text = size.ToString(), ControlSize = size, Width = 90, Margin = new Padding(0, 0, 8, 8) });
        }

        var tagContent = CreateCard("ElTag", "类型与可关闭标签。");
        foreach (var type in Enum.GetValues<ElTagType>())
        {
            tagContent.Controls.Add(new ElTag
            {
                Text = type.ToString(),
                Type = type,
                Width = 84,
                Margin = new Padding(0, 0, 8, 8),
            });
        }

        var closable = new ElTag { Text = "Closable", Closable = true, Width = 100, Margin = new Padding(0, 0, 8, 8) };
        closable.Close += (_, _) => _resultLabel.Text = "ElTag 关闭按钮被点击";
        tagContent.Controls.Add(closable);

        var inputContent = CreateCard("ElInput", "自绘外框 + 内部原生 TextBox，保留 IME、选区、剪贴板与键盘操作。");
        var textInput = new ElInput { Placeholder = "普通文本", Width = 220, Margin = new Padding(0, 0, 8, 8) };
        textInput.TextChanged += (_, _) => _resultLabel.Text = $"输入内容：{textInput.Text}";
        inputContent.Controls.Add(textInput);
        inputContent.Controls.Add(new ElInput { Text = "可清除文本", Clearable = true, Width = 220, Margin = new Padding(0, 0, 8, 8) });
        inputContent.Controls.Add(new ElInput { InputType = ElInputType.Password, Text = "password", Width = 180, Margin = new Padding(0, 0, 8, 8) });
        inputContent.Controls.Add(new ElInput { Text = "校验错误态", IsInvalid = true, Width = 200, Margin = new Padding(0, 0, 8, 8) });
        inputContent.Controls.Add(new ElInput { Text = "禁用", Enabled = false, Width = 160, Margin = new Padding(0, 0, 8, 8) });

        var tooltipContent = CreateCard("ElTooltip", "悬停目标控件后由 ElWinOverlayManager 显示无边框提示层。");
        var tooltipTarget = new ElButton { Text = "悬停查看 Tooltip", Width = 160, Margin = new Padding(0, 0, 8, 8) };
        tooltipContent.Controls.Add(tooltipTarget);
        _tooltip = new ElTooltip
        {
            Target = tooltipTarget,
            Text = "这是 WinForms 原生 Tooltip，由 ElWinOverlayManager 统一管理。",
            Placement = OverlayPlacement.Top,
            ShowAfter = 150,
            HideAfter = 100,
        };

        var dialogContent = CreateCard("ElDialog", "模态阻尼对话框经 ElWinOverlayManager 创建，支持 Esc / 右上角关闭 / 底部确认取消。");
        var dialogButton = new ElButton { Text = "打开模态 Dialog", Type = ElButtonType.Primary, Width = 160, Margin = new Padding(0, 0, 8, 8) };
        dialogButton.Click += OnOpenDialog;
        dialogContent.Controls.Add(dialogButton);

        var iconContent = CreateCard("ElIcon", "293 个官方矢量图标来自 assets/icons（经 IconGen 生成原始路径数据），支持语义类型、三档尺寸与 Spin 旋转加载态。");
        var showcaseIcons = new[]
        {
            ("element-plus", ElTextType.Primary),
            ("house", ElTextType.Default),
            ("search", ElTextType.Info),
            ("edit", ElTextType.Primary),
            ("message", ElTextType.Success),
            ("star", ElTextType.Warning),
            ("download", ElTextType.Primary),
            ("user", ElTextType.Default),
            ("setting", ElTextType.Info),
            ("warning", ElTextType.Danger),
            ("loading", ElTextType.Primary),
        };
        foreach (var (name, type) in showcaseIcons)
        {
            var icon = new ElIcon
            {
                Icon = name,
                Type = type,
                IconSize = 22,
                Spin = name == "loading",
                Width = 34,
                Height = 34,
                Margin = new Padding(0, 2, 8, 8),
            };
            iconContent.Controls.Add(icon);
        }

        foreach (var size in new[] { ElSize.Small, ElSize.Default, ElSize.Large })
        {
            iconContent.Controls.Add(new ElIcon
            {
                Icon = "grid",
                ControlSize = size,
                Type = ElTextType.Primary,
                Width = 34,
                Height = 34,
                Margin = new Padding(0, 2, 8, 8),
            });
        }

    }

    private void OnOpenDialog(object? sender, EventArgs e)
    {
        var owner = FindForm();
        if (owner is null)
        {
            return;
        }

        var confirmed = ElDialog.ShowDialog(owner, new ElDialogOptions
        {
            Title = "ElDialog · 模态对话框",
            Width = 420,
            Height = 220,
            ContentFactory = () => new Label
            {
                Text = "这是由 ElWinOverlayManager 创建的模态对话框内容。\n支持确定 / 取消 / 右上角关闭 / Esc。",
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleLeft,
                ForeColor = ElWinThemeManager.Current.Color("TextRegular"),
                BackColor = ElWinThemeManager.Current.Color("BgOverlay"),
                Font = new Font("Microsoft YaHei UI", 10f),
            },
        });
        _resultLabel.Text = confirmed ? "Dialog 结果：确定" : "Dialog 结果：取消 / 关闭";
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _tooltip.Dispose();
        }

        base.Dispose(disposing);
    }
}
