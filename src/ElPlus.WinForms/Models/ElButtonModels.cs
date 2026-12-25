namespace ElPlus.WinForms;

/// <summary>按钮类型，对应 Element Plus 的 <c>type</c>。</summary>
public enum ElButtonType
{
    /// <summary>默认按钮。</summary>
    Default,

    /// <summary>主按钮。</summary>
    Primary,

    /// <summary>成功按钮。</summary>
    Success,

    /// <summary>警告按钮。</summary>
    Warning,

    /// <summary>信息按钮。</summary>
    Info,

    /// <summary>危险按钮。</summary>
    Danger,
}

/// <summary>标签类型，对应 Element Plus 的 <c>type</c>。</summary>
public enum ElTagType
{
    /// <summary>主色标签。</summary>
    Primary,

    /// <summary>成功标签。</summary>
    Success,

    /// <summary>信息标签。</summary>
    Info,

    /// <summary>警告标签。</summary>
    Warning,

    /// <summary>危险标签。</summary>
    Danger,
}

/// <summary>输入框类型，对应 Element Plus 的 <c>type</c>。</summary>
public enum ElInputType
{
    /// <summary>单行文本。</summary>
    Text,

    /// <summary>密码输入。</summary>
    Password,

    /// <summary>多行文本域。</summary>
    TextArea,
}

/// <summary>多行文本域的缩放策略，对应 Element Plus 的 <c>resize</c>。</summary>
public enum ElInputResize
{
    /// <summary>不显示缩放把手。</summary>
    None,

    /// <summary>仅纵向缩放。</summary>
    Vertical,

    /// <summary>横向与纵向均可缩放。</summary>
    Both,

    /// <summary>仅横向缩放。</summary>
    Horizontal,
}
