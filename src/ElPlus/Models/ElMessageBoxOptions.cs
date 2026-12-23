using System.Windows;

namespace ElPlus;

/// <summary>消息框（<see cref="ElMessageBox"/>）的配置项。</summary>
public sealed class ElMessageBoxOptions
{
    /// <summary>确认按钮文案，默认 <c>"确定"</c>。</summary>
    public string ConfirmButtonText { get; set; } = "确定";

    /// <summary>取消按钮文案，默认 <c>"取消"</c>。</summary>
    public string CancelButtonText { get; set; } = "取消";

    /// <summary>图标与配色类型，默认 <see cref="ElMessageType.Info"/>。</summary>
    public ElMessageType Type { get; set; } = ElMessageType.Info;

    /// <summary>是否显示取消按钮；<see cref="ElMessageBox.AlertAsync"/> 会忽略此项并始终不显示。</summary>
    public bool ShowCancelButton { get; set; } = true;

    /// <summary>是否显示右上角关闭按钮，默认 true。</summary>
    public bool ShowClose { get; set; } = true;

    /// <summary>点击遮罩是否关闭，默认 true。</summary>
    public bool CloseOnClickModal { get; set; } = true;

    /// <summary>按 Esc 是否关闭，默认 true。</summary>
    public bool CloseOnPressEscape { get; set; } = true;

    /// <summary>Prompt 输入框的初始文本，默认 null（空）。</summary>
    public string? InputValue { get; set; }

    /// <summary>Prompt 输入框的占位提示，默认 null。</summary>
    public string? InputPlaceholder { get; set; }

    /// <summary>所属窗口；null 时取当前活动窗口，再退回主窗口。</summary>
    public Window? Owner { get; set; }
}
