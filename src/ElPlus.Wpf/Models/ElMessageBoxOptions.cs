using System.Windows;
using System.Windows.Media;
using ElPlus.Icons;

namespace ElPlus;

/// <summary>消息框（<see cref="ElMessageBox"/>）的配置项。</summary>
public sealed class ElMessageBoxOptions
{
    /// <summary>确认按钮文案，默认 null（使用当前语言包的确认文案，中文为「确定」）。</summary>
    public string? ConfirmButtonText { get; set; }

    /// <summary>取消按钮文案，默认 null（使用当前语言包的取消文案，中文为「取消」）。</summary>
    public string? CancelButtonText { get; set; }

    /// <summary>图标与配色类型，默认 <see cref="ElMessageType.Info"/>。</summary>
    public ElMessageType Type { get; set; } = ElMessageType.Info;

    /// <summary>是否显示类型图标，默认 true；设为 false 可得到无图标样式。</summary>
    public bool ShowIcon { get; set; } = true;

    /// <summary>是否显示取消按钮；<see cref="ElMessageBox.AlertAsync"/> 会忽略此项并始终不显示。</summary>
    public bool ShowCancelButton { get; set; } = true;

    /// <summary>是否显示右上角关闭按钮，默认 true。</summary>
    public bool ShowClose { get; set; } = true;

    /// <summary>右上角关闭按钮图标几何，默认 <see cref="ElIcons.Close"/>。</summary>
    public Geometry? CloseIcon { get; set; } = ElIcons.Close;

    /// <summary>点击遮罩是否关闭，默认 true。</summary>
    public bool CloseOnClickModal { get; set; } = true;

    /// <summary>按 Esc 是否关闭，默认 true。</summary>
    public bool CloseOnPressEscape { get; set; } = true;

    /// <summary>Prompt 输入框的初始文本，默认 null（空）。</summary>
    public string? InputValue { get; set; }

    /// <summary>Prompt 输入框的占位提示，默认 null。</summary>
    public string? InputPlaceholder { get; set; }

    /// <summary>Prompt 输入框类型（文本 / 密码 / 多行文本域），默认 <see cref="ElInputType.Text"/>。</summary>
    public ElInputType InputType { get; set; } = ElInputType.Text;

    /// <summary>
    /// Prompt 输入内容必须匹配的正则表达式模式（对应 Element Plus 的 <c>input-pattern</c>），默认 null 不校验。
    /// 匹配失败或正则表达式本身非法时保持消息框打开并显示 <see cref="InputErrorMessage"/>（不抛出异常）。
    /// </summary>
    public string? InputPattern { get; set; }

    /// <summary>Prompt 自定义校验回调（返回 true 表示通过），默认 null 不校验；在 <see cref="InputPattern"/> 之后执行。</summary>
    public Func<string, bool>? InputValidator { get; set; }

    /// <summary>Prompt 校验失败时的提示文案，默认 null（使用当前语言包的内置提示）。</summary>
    public string? InputErrorMessage { get; set; }

    /// <summary>
    /// 是否区分「取消按钮」与「关闭（右上角关闭 / 遮罩 / Esc）」，默认 false。
    /// 为 false 时关闭动作按取消处理；为 true 时在 <see cref="ElMessageBox.ConfirmWithResultAsync"/> /
    /// <see cref="ElMessageBox.PromptWithResultAsync"/> 中分别返回 <see cref="ElMessageBoxResult.Cancel"/> 与
    /// <see cref="ElMessageBoxResult.Close"/>。
    /// </summary>
    public bool DistinguishCancelAndClose { get; set; }

    /// <summary>是否允许拖动标题栏移动消息框，默认 false。</summary>
    public bool Draggable { get; set; }

    /// <summary>标题 / 正文 / 按钮是否水平居中布局，默认 false；只影响内容对齐，不改变消息框位置。</summary>
    public bool Center { get; set; }

    /// <summary>
    /// 是否让消息框在视口中垂直居中（对应 Element Plus 的 <c>align-center</c>），默认 false；
    /// 与只控制内容水平对齐的 <see cref="Center"/> 不同，为 true 时同时保持标题 / 正文 / 按钮水平居中。
    /// </summary>
    public bool AlignCenter { get; set; }

    /// <summary>
    /// 关闭前异步询问回调（参数为本次动作，返回 true 才允许关闭），默认 null。
    /// 点击确认 / 取消 / 关闭按钮 / 遮罩 / 按 Esc 都会先询问；回调抛出异常视为拒绝关闭。
    /// </summary>
    public Func<ElMessageBoxResult, Task<bool>>? BeforeClose { get; set; }

    /// <summary>关闭完成后的回调（参数为最终动作），默认 null；在结果返回前后触发一次。</summary>
    public Action<ElMessageBoxResult>? Callback { get; set; }

    /// <summary>附加类名，默认 null；WPF 无 CSS 类，等价写入消息框表面 <see cref="FrameworkElement.Tag"/>。</summary>
    public string? CustomClass { get; set; }

    /// <summary>自定义表面样式，默认 null（使用内置 <c>ElMessageBoxSurface</c>）；提供时替代默认样式，需自带模板（可 BasedOn 默认样式）。</summary>
    public Style? CustomStyle { get; set; }

    /// <summary>所属窗口；null 时取当前活动窗口，再退回主窗口。</summary>
    public Window? Owner { get; set; }
}
