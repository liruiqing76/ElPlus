using System.Windows.Media;

namespace ElPlus;

/// <summary>
/// 下拉菜单项模型（<see cref="ElDropdown.ItemsSource"/> 的元素类型），对应 Element Plus 的 <c>el-dropdown-item</c>。
/// </summary>
public sealed class ElDropdownItem
{
    /// <summary>菜单项文本，默认 null。</summary>
    public string? Text { get; set; }

    /// <summary>点击后随 <see cref="ElDropdown.Command"/> 事件回传的命令标识，默认 null。</summary>
    public string? Command { get; set; }

    /// <summary>是否禁用该项，默认 false。</summary>
    public bool Disabled { get; set; }

    /// <summary>是否在该项上方显示分割线，默认 false。</summary>
    public bool Divided { get; set; }

    /// <summary>可选图标几何（通常来自 <c>ElIcons</c>），默认 null。</summary>
    public Geometry? Icon { get; set; }

    /// <summary>自定义附加数据，默认 null。</summary>
    public object? Tag { get; set; }
}
