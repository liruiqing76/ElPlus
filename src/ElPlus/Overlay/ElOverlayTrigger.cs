namespace ElPlus;

/// <summary>浮层触发方式（Tooltip / Popover / Dropdown 共用），对应 Element Plus 的 <c>trigger</c>。</summary>
public enum ElOverlayTrigger
{
    /// <summary>鼠标移入显示、移出隐藏（Tooltip / Dropdown 默认）。</summary>
    Hover,

    /// <summary>点击切换显示 / 隐藏（Popover 默认）。</summary>
    Click,

    /// <summary>获得键盘焦点时显示、失焦隐藏。</summary>
    Focus,

    /// <summary>右键上下文菜单触发。</summary>
    ContextMenu,
}
