using System.Drawing;

namespace ElPlus.WinForms;

/// <summary><see cref="ElDialog"/> 的配置。</summary>
public sealed class ElDialogOptions
{
    /// <summary>窗口标题，默认空字符串。</summary>
    public string Title { get; set; } = string.Empty;

    /// <summary>内容控件工厂；每次创建对话框时调用，默认创建空面板。</summary>
    public Func<Control>? ContentFactory { get; set; }

    /// <summary>宽度（DIP），默认 420。</summary>
    public int Width { get; set; } = 420;

    /// <summary>高度（DIP），默认 240。</summary>
    public int Height { get; set; } = 240;

    /// <summary>是否显示底部按钮，默认 true。</summary>
    public bool ShowFooter { get; set; } = true;

    /// <summary>是否显示取消按钮，默认 true；为 false 时仅显示确认按钮（用于 Alert / 提示框）。</summary>
    public bool ShowCancelButton { get; set; } = true;

    /// <summary>确认按钮文本，默认空字符串；为空时取 <see cref="ElWinLocale"/> 对应文案（中文为“确定”）。</summary>
    public string ConfirmText { get; set; } = string.Empty;

    /// <summary>取消按钮文本，默认空字符串；为空时取 <see cref="ElWinLocale"/> 对应文案（中文为“取消”）。</summary>
    public string CancelText { get; set; } = string.Empty;

    /// <summary>是否显示右上角关闭按钮，默认 true。</summary>
    public bool ShowClose { get; set; } = true;

    /// <summary>是否允许 Esc 关闭，默认 true。</summary>
    public bool CloseOnEsc { get; set; } = true;
}
