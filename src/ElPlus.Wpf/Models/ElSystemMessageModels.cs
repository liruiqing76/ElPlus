using System.Windows;

namespace ElPlus;

/// <summary>Windows 原生消息框图标类型。</summary>
public enum ElSystemMessageIcon
{
    /// <summary>不显示图标。</summary>
    None,

    /// <summary>信息图标。</summary>
    Information,

    /// <summary>警告图标。</summary>
    Warning,

    /// <summary>错误图标。</summary>
    Error,

    /// <summary>问号图标。</summary>
    Question,
}

/// <summary>Windows 原生消息框按钮组合。</summary>
public enum ElSystemMessageButtons
{
    /// <summary>仅“确定”。</summary>
    Ok,

    /// <summary>“确定”与“取消”。</summary>
    OkCancel,

    /// <summary>“是”与“否”。</summary>
    YesNo,

    /// <summary>“是”“否”“取消”。</summary>
    YesNoCancel,

    /// <summary>“重试”与“取消”。</summary>
    RetryCancel,
}

/// <summary>Windows 原生消息框默认焦点按钮。</summary>
public enum ElSystemMessageDefaultButton
{
    /// <summary>第一个按钮。</summary>
    First,

    /// <summary>第二个按钮。</summary>
    Second,

    /// <summary>第三个按钮。</summary>
    Third,
}

/// <summary>Windows 原生消息框返回值。</summary>
public enum ElSystemMessageResult
{
    /// <summary>未返回有效结果（调用失败或关闭）。</summary>
    None,

    /// <summary>点击了“确定”。</summary>
    Ok,

    /// <summary>点击了“取消”。</summary>
    Cancel,

    /// <summary>点击了“是”。</summary>
    Yes,

    /// <summary>点击了“否”。</summary>
    No,

    /// <summary>点击了“重试”。</summary>
    Retry,
}

/// <summary>
/// <see cref="ElSystemMessage"/> 的系统消息框配置。
/// </summary>
public sealed class ElSystemMessageOptions
{
    /// <summary>消息正文，不能为空。</summary>
    public string Message { get; set; } = string.Empty;

    /// <summary>消息框标题，默认空字符串（显示为应用名或空标题）。</summary>
    public string Title { get; set; } = string.Empty;

    /// <summary>图标类型，默认 <see cref="ElSystemMessageIcon.Information"/>。</summary>
    public ElSystemMessageIcon Icon { get; set; } = ElSystemMessageIcon.Information;

    /// <summary>按钮组合，默认 <see cref="ElSystemMessageButtons.Ok"/>。</summary>
    public ElSystemMessageButtons Buttons { get; set; } = ElSystemMessageButtons.Ok;

    /// <summary>默认焦点按钮，默认 <see cref="ElSystemMessageDefaultButton.First"/>。</summary>
    public ElSystemMessageDefaultButton DefaultButton { get; set; } = ElSystemMessageDefaultButton.First;

    /// <summary>是否置顶显示，默认 false。</summary>
    public bool TopMost { get; set; }

    /// <summary>消息框的父窗口；非 null 时以其句柄作为 Owner，使消息框跟随父窗口居中并阻止父窗口交互。</summary>
    public Window? Owner { get; set; }
}
