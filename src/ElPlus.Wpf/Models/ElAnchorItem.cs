namespace ElPlus;

/// <summary>锚点导航项（用于 <see cref="ElAnchor.Items"/>）。</summary>
public sealed class ElAnchorItem
{
    /// <summary>创建锚点项。</summary>
    /// <param name="key">唯一键，对应 <see cref="ElAnchor.SelectedKey"/>。</param>
    /// <param name="title">显示文案。</param>
    /// <param name="target">目标元素名称（窗口内 <c>FrameworkElement.Name</c>）；为空时取 <paramref name="key"/>。</param>
    public ElAnchorItem(string key, string title, string? target = null)
    {
        Key = key;
        Title = title;
        Target = target ?? key;
    }

    /// <summary>唯一键，对应 <see cref="ElAnchor.SelectedKey"/>。</summary>
    public string Key { get; }

    /// <summary>显示文案。</summary>
    public string Title { get; }

    /// <summary>目标元素名称（窗口内 <c>FrameworkElement.Name</c>）。</summary>
    public string Target { get; }
}
