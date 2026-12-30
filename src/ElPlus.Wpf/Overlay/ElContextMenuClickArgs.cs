namespace ElPlus;

/// <summary>
/// 右键菜单点击参数：包含被点击的菜单项与附加的上下文参数。
/// </summary>
public sealed class ElContextMenuClickArgs
{
    /// <summary>创建点击参数。</summary>
    /// <param name="item">被点击的菜单项（通常为 <see cref="ElDropdownItem"/>）。</param>
    /// <param name="parameter">来自 <see cref="ElContextMenu.CommandParameterProperty"/> 的上下文参数。</param>
    public ElContextMenuClickArgs(object? item, object? parameter)
    {
        Item = item;
        Parameter = parameter;
        MenuItem = item as ElDropdownItem;
    }

    /// <summary>被点击的菜单项原对象。</summary>
    public object? Item { get; }

    /// <summary>上下文参数（例如右键命中的数据行）。</summary>
    public object? Parameter { get; }

    /// <summary>被点击的 <see cref="ElDropdownItem"/>（若项类型匹配）。</summary>
    public ElDropdownItem? MenuItem { get; }

    /// <summary>菜单项命令标识（取自 <see cref="ElDropdownItem.Command"/>）。</summary>
    public string? Command => MenuItem?.Command;
}
