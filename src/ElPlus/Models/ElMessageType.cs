namespace ElPlus;

/// <summary>轻量反馈类型（Message / Notification / MessageBox 共用），对应 Element Plus 的 <c>type</c>。</summary>
public enum ElMessageType
{
    /// <summary>信息（默认）。</summary>
    Info,

    /// <summary>成功。</summary>
    Success,

    /// <summary>警告。</summary>
    Warning,

    /// <summary>错误。</summary>
    Error,
}
