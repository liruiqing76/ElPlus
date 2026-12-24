namespace ElPlus;

/// <summary>消息框的关闭动作，对应 Element Plus 的 <c>action</c>（confirm / cancel / close）。</summary>
public enum ElMessageBoxResult
{
    /// <summary>点击了确认按钮。</summary>
    Confirm,

    /// <summary>点击了取消按钮（或未区分关闭动作时的关闭）。</summary>
    Cancel,

    /// <summary>点击了右上角关闭按钮 / 遮罩 / 按 Esc（仅在 <see cref="ElMessageBoxOptions.DistinguishCancelAndClose"/> 为 true 时与 <see cref="Cancel"/> 区分）。</summary>
    Close,
}

/// <summary>带输入框消息框（<see cref="ElMessageBox.PromptWithResultAsync"/>）的结果：动作与输入值。</summary>
public sealed class ElMessageBoxPromptResult
{
    /// <summary>最终动作。</summary>
    public ElMessageBoxResult Result { get; init; }

    /// <summary>确认时的输入文本；取消或关闭时为 null。</summary>
    public string? Value { get; init; }
}
