using System.Drawing;

namespace ElPlus.WinForms.Demo.Pages;

internal sealed class NewComponentsPage : PageBase
{
    private Label _noticeStatus = null!;
    private Label _pinStatus = null!;

    public NewComponentsPage()
        : base(
            "新增组件 · Kbd / NoticeBar / PinBox",
            "ElKbd 键盘按键 / ElNoticeBar 公告条 / ElPinBox 分格验证码 · 浅色 / 深色与 13 套主题自适应")
    {
        BuildKbdCard();
        BuildPinBoxCard();
        BuildNoticeBarCard();
    }

    private void BuildKbdCard()
    {
        var content = CreateCard(
            "ElKbd · 键盘按键",
            "键帽圆角 + 底部加厚描边模拟按键厚度，支持 Small / Default / Large 三档与禁用态；配色全部来自语义令牌。");

        var shortcuts = new FlowLayoutPanel
        {
            AutoSize = true,
            WrapContents = true,
            Margin = new Padding(0, 0, 0, 10),
        };
        foreach (var text in new[] { "Ctrl", "+", "Shift", "+", "P", "打开命令面板" })
        {
            if (text is "+" or "打开命令面板")
            {
                shortcuts.Controls.Add(new Label
                {
                    Text = text,
                    AutoSize = true,
                    Margin = new Padding(2, 5, 4, 0),
                });
                OnTheme(theme => shortcuts.Controls[shortcuts.Controls.Count - 1].ForeColor = theme.Color("TextSecondary"));
            }
            else
            {
                shortcuts.Controls.Add(new ElKbd { Text = text, Margin = new Padding(0, 0, 4, 0) });
            }
        }

        content.Controls.Add(shortcuts);
        content.SetFlowBreak(shortcuts, true);

        var sizes = new FlowLayoutPanel { AutoSize = true, WrapContents = true };
        sizes.Controls.Add(new ElKbd { Text = "Small", ControlSize = ElSize.Small, Margin = new Padding(0, 0, 8, 0) });
        sizes.Controls.Add(new ElKbd { Text = "Default", Margin = new Padding(0, 0, 8, 0) });
        sizes.Controls.Add(new ElKbd { Text = "Large", ControlSize = ElSize.Large, Margin = new Padding(0, 0, 8, 0) });
        sizes.Controls.Add(new ElKbd { Text = "Disabled", Enabled = false });
        content.Controls.Add(sizes);
    }

    private void BuildNoticeBarCard()
    {
        var content = CreateCard(
            "ElNoticeBar · 公告条",
            "单行公告条，按 Type 映射语义色与图标，支持 ShowIcon / Closable 与三档高度；点击关闭触发 Close 并隐藏自身。");
        _noticeStatus = CreateLabel("公告条状态：显示中");
        content.Controls.Add(_noticeStatus);
        content.SetFlowBreak(_noticeStatus, true);

        var bars = new (string Text, ElAlertType Type, bool Closable)[]
        {
            ("系统将于今晚 22:00 进行例行维护，预计持续 30 分钟。", ElAlertType.Info, false),
            ("版本 v1.4.0 已发布：新增 PinBox / NoticeBar / Kbd 三个组件。", ElAlertType.Success, false),
            ("存储空间已使用 86%，请及时清理历史附件。", ElAlertType.Warning, false),
            ("连接已断开，请检查网络后重试。", ElAlertType.Error, false),
        };
        foreach (var (text, type, closable) in bars)
        {
            var bar = new ElNoticeBar
            {
                Text = text,
                Type = type,
                Closable = closable,
                Width = 800,
                Margin = new Padding(0, 0, 0, 8),
            };
            content.Controls.Add(bar);
            content.SetFlowBreak(bar, true);
        }

        var closableBar = new ElNoticeBar
        {
            Text = "这是一条可关闭的公告，点击右侧 × 试试。",
            Type = ElAlertType.Info,
            Closable = true,
            Width = 800,
            Margin = new Padding(0, 0, 0, 8),
        };
        closableBar.Close += (_, _) => _noticeStatus.Text = "公告条状态：已关闭（Visible=false）";
        content.Controls.Add(closableBar);
        content.SetFlowBreak(closableBar, true);

        var sized = new FlowLayoutPanel { AutoSize = true, WrapContents = true };
        sized.Controls.Add(new ElNoticeBar { Text = "Small", ControlSize = ElSize.Small, Width = 150, Margin = new Padding(0, 0, 8, 0) });
        sized.Controls.Add(new ElNoticeBar { Text = "Default", Width = 160, Margin = new Padding(0, 0, 8, 0) });
        sized.Controls.Add(new ElNoticeBar { Text = "Large", ControlSize = ElSize.Large, Width = 150 });
        content.Controls.Add(sized);
    }

    private void BuildPinBoxCard()
    {
        var content = CreateCard(
            "ElPinBox · 分格验证码",
            "仅接受数字的 PIN 输入，支持掩码、退格 / 删除、方向键与 Home / End 移动活动格；输入满位触发 Completed。");
        _pinStatus = CreateLabel("验证码：未输入");
        content.Controls.Add(_pinStatus);
        content.SetFlowBreak(_pinStatus, true);

        var row = new FlowLayoutPanel
        {
            AutoSize = true,
            WrapContents = true,
            Margin = new Padding(0, 0, 0, 8),
        };

        var codePin = new ElPinBox
        {
            Length = 6,
            Width = 240,
            Margin = new Padding(0, 8, 16, 0),
        };
        codePin.ValueChanged += (_, _) =>
            _pinStatus.Text = $"验证码：{(string.IsNullOrEmpty(codePin.Value) ? "未输入" : codePin.Value)}";
        codePin.Completed += (_, _) => _pinStatus.Text = $"验证码输入完成：{codePin.Value}";
        codePin.InputText("12");
        row.Controls.Add(codePin);

        var maskPin = new ElPinBox
        {
            Length = 4,
            Mask = true,
            Width = 170,
            Margin = new Padding(0, 8, 16, 0),
        };
        maskPin.Value = "2026";
        row.Controls.Add(maskPin);

        var smallPin = new ElPinBox
        {
            Length = 4,
            ControlSize = ElSize.Small,
            Width = 150,
            Margin = new Padding(0, 8, 16, 0),
        };
        smallPin.Value = "2026";
        row.Controls.Add(smallPin);

        var largePin = new ElPinBox
        {
            Length = 4,
            ControlSize = ElSize.Large,
            Width = 195,
            Margin = new Padding(0, 8, 0, 0),
        };
        row.Controls.Add(largePin);

        content.Controls.Add(row);
        content.SetFlowBreak(row, true);
    }
}
