namespace ElPlus.WinForms;

/// <summary>必填星号位置，对应 Element Plus <c>el-form</c> 的 <c>require-asterisk-position</c>。</summary>
public enum ElFormRequireAsteriskPosition
{
    /// <summary>星号在标签左侧（默认）。</summary>
    Left,

    /// <summary>星号在标签右侧。</summary>
    Right,
}

/// <summary>数字输入框加减按钮位置，对应 Element Plus <c>el-input-number</c> 的 <c>controls-position</c>。</summary>
public enum ElInputNumberControlsPosition
{
    /// <summary>上下按钮叠放在输入框右侧（默认，与 <see cref="ElInputNumber"/> 现有布局一致）。</summary>
    Default,

    /// <summary>按钮叠放在右侧并压缩内边距；WinForms 侧布局与 <see cref="Default"/> 相同，仅为 API 对齐保留。</summary>
    Right,
}

/// <summary>消息框关闭结果，对应 Element Plus <c>ElMessageBox</c> 的 <c>action</c>。</summary>
public enum ElMessageBoxResult
{
    /// <summary>点击确认按钮。</summary>
    Confirm,

    /// <summary>点击取消按钮。</summary>
    Cancel,

    /// <summary>通过关闭按钮 / Esc / 遮罩关闭（仅在 <see cref="ElMessageBoxOptions.DistinguishCancelAndClose"/> 为 true 时出现）。</summary>
    Close,
}

/// <summary>
/// <see cref="ElMessageBox"/> 的配置项，对应 Element Plus <c>ElMessageBox</c> 的 <c>options</c> 参数。
/// 各属性默认值与 WPF 侧同名选项保持一致。
/// </summary>
public sealed class ElMessageBoxOptions
{
    /// <summary>确认按钮文字；null 或空白时使用默认文案「确定」，默认 null。</summary>
    public string? ConfirmButtonText { get; set; }

    /// <summary>取消按钮文字；null 或空白时使用默认文案「取消」，默认 null。</summary>
    public string? CancelButtonText { get; set; }

    /// <summary>消息类型（决定图标与主色调），默认 <see cref="ElMessageType.Info"/>。</summary>
    public ElMessageType Type { get; set; } = ElMessageType.Info;

    /// <summary>是否显示类型图标，默认 true。</summary>
    public bool ShowIcon { get; set; } = true;

    /// <summary>是否显示取消按钮，默认 true。</summary>
    public bool ShowCancelButton { get; set; } = true;

    /// <summary>是否显示右上角关闭按钮，默认 true。</summary>
    public bool ShowClose { get; set; } = true;

    /// <summary>是否允许点击遮罩关闭，默认 true。</summary>
    public bool CloseOnClickModal { get; set; } = true;

    /// <summary>是否允许按 Esc 关闭，默认 true。</summary>
    public bool CloseOnPressEscape { get; set; } = true;

    /// <summary>输入框初始值（仅 Prompt 系列使用），默认 null。</summary>
    public string? InputValue { get; set; }

    /// <summary>输入框占位提示（仅 Prompt 系列使用），默认 null。</summary>
    public string? InputPlaceholder { get; set; }

    /// <summary>输入框类型（仅 Prompt 系列使用），默认 <see cref="ElInputType.Text"/>。</summary>
    public ElInputType InputType { get; set; } = ElInputType.Text;

    /// <summary>输入内容正则校验模式（仅 Prompt 系列使用），默认 null 表示不校验。</summary>
    public string? InputPattern { get; set; }

    /// <summary>输入内容自定义校验委托（仅 Prompt 系列使用），默认 null 表示不校验。</summary>
    public Func<string, bool>? InputValidator { get; set; }

    /// <summary>输入校验失败时的提示文案，默认 null。</summary>
    public string? InputErrorMessage { get; set; }

    /// <summary>是否区分「取消」与「关闭」（关闭按钮 / Esc / 遮罩），默认 false；为 false 时关闭统一记为取消。</summary>
    public bool DistinguishCancelAndClose { get; set; }

    /// <summary>是否可拖动，默认 false（WinForms 侧暂未实现拖动，仅为 API 对齐保留）。</summary>
    public bool Draggable { get; set; }

    /// <summary>是否水平垂直居中，默认 false。</summary>
    public bool Center { get; set; }

    /// <summary>内容是否居中显示，默认 false。</summary>
    public bool AlignCenter { get; set; }

    /// <summary>关闭前的异步拦截委托，返回 false 可阻止关闭，默认 null。</summary>
    public Func<ElMessageBoxResult, Task<bool>>? BeforeClose { get; set; }

    /// <summary>关闭后的回调，默认 null。</summary>
    public Action<ElMessageBoxResult>? Callback { get; set; }

    /// <summary>自定义样式类名（WPF 专用，WinForms 侧仅为 API 对齐保留），默认 null。</summary>
    public string? CustomClass { get; set; }
}

/// <summary>带输入内容的消息框结果（Prompt 系列使用）。</summary>
public sealed class ElMessageBoxPromptResult
{
    /// <summary>关闭方式，默认 <see cref="ElMessageBoxResult.Cancel"/>。</summary>
    public ElMessageBoxResult Result { get; init; }

    /// <summary>用户输入的文本；取消或关闭时为 null，确认时为输入内容（可能为空字符串）。</summary>
    public string? Value { get; init; }
}
