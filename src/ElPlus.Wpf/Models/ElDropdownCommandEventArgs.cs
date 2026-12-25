namespace ElPlus;

/// <summary><see cref="ElDropdown.Command"/> 事件参数：包含被点击的菜单项与其命令标识。</summary>
public sealed class ElDropdownCommandEventArgs : EventArgs
{
    internal ElDropdownCommandEventArgs(ElDropdownItem item)
    {
        Item = item;
    }

    /// <summary>被点击的菜单项。</summary>
    public ElDropdownItem Item { get; }

    /// <summary>菜单项的 <see cref="ElDropdownItem.Command"/> 标识。</summary>
    public string? Command => Item.Command;

    /// <summary>菜单项的 <see cref="ElDropdownItem.Text"/> 文本。</summary>
    public string? Text => Item.Text;
}
