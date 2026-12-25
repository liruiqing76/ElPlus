namespace ElPlus.WinForms;

/// <summary>菜单排列方向，对应 Element Plus <c>el-menu</c> 的 <c>mode</c>。</summary>
public enum ElMenuMode
{
    /// <summary>垂直菜单（默认），子菜单内联展开。</summary>
    Vertical,

    /// <summary>水平菜单，子菜单以浮层展开。</summary>
    Horizontal,
}

/// <summary>菜单项模型：无子项时为可点击条目，有子项时作为可展开的子菜单。</summary>
public sealed class ElMenuItem
{
    /// <summary>初始化菜单项。</summary>
    public ElMenuItem()
    {
    }

    /// <summary>初始化菜单项。</summary>
    /// <param name="label">显示文本。</param>
    /// <param name="name">唯一名称；为 null 时回退到显示文本。</param>
    /// <param name="children">子菜单项。</param>
    public ElMenuItem(string label, string? name = null, params ElMenuItem[] children)
    {
        Label = label;
        Name = name;
        if (children is not null)
        {
            Children.AddRange(children);
        }
    }

    /// <summary>显示文本，默认空字符串。</summary>
    public string Label { get; set; } = string.Empty;

    /// <summary>唯一名称；为 null 或空白时使用 <see cref="Label"/>。</summary>
    public string? Name { get; set; }

    /// <summary>附加数据（如路由或命令值），默认 null。</summary>
    public object? Value { get; set; }

    /// <summary>
    /// 路由地址（路由集成用；选中时通过 <see cref="ElMenu.RouteSelected"/> 通知宿主导航），默认 null。
    /// 对应 Element Plus <c>el-menu-item</c> 的 <c>index</c> 配合路由库的用法。
    /// </summary>
    public string? Route { get; set; }

    /// <summary>是否禁用，默认 false；禁用项不可点击也不可选。</summary>
    public bool Disabled { get; set; }

    /// <summary>子菜单项列表。</summary>
    public List<ElMenuItem> Children { get; } = new();

    /// <summary>是否包含子菜单项。</summary>
    public bool HasChildren => Children.Count > 0;

    /// <summary>实际名称：<see cref="Name"/> 为空时回退到 <see cref="Label"/>。</summary>
    public string EffectiveName => string.IsNullOrWhiteSpace(Name) ? Label : Name!;

    /// <summary>返回显示文本。</summary>
    public override string ToString() => Label;
}

/// <summary>面包屑条目。</summary>
public sealed class ElBreadcrumbItem
{
    /// <summary>初始化面包屑条目。</summary>
    public ElBreadcrumbItem()
    {
    }

    /// <summary>初始化面包屑条目。</summary>
    /// <param name="text">显示文本。</param>
    /// <param name="value">附加数据，默认 null。</param>
    public ElBreadcrumbItem(string text, object? value = null)
    {
        Text = text;
        Value = value;
    }

    /// <summary>显示文本，默认空字符串。</summary>
    public string Text { get; set; } = string.Empty;

    /// <summary>附加数据，默认 null。</summary>
    public object? Value { get; set; }

    /// <summary>返回显示文本。</summary>
    public override string ToString() => Text;
}
