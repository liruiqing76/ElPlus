namespace ElPlus;

/// <summary>引导步骤（用于 <see cref="ElTour.Steps"/>）。</summary>
public sealed class ElTourStep
{
    /// <summary>创建引导步骤。</summary>
    /// <param name="title">标题。</param>
    /// <param name="description">说明文案。</param>
    /// <param name="target">目标元素名称（窗口内 <c>FrameworkElement.Name</c>），为空时卡片居中显示在窗口底部。</param>
    /// <param name="placement">卡片相对目标的方位，默认 <see cref="OverlayPlacement.Bottom"/>。</param>
    public ElTourStep(string title, string description, string? target = null, OverlayPlacement placement = OverlayPlacement.Bottom)
    {
        Title = title;
        Description = description;
        Target = target;
        Placement = placement;
    }

    /// <summary>步骤标题。</summary>
    public string Title { get; }

    /// <summary>步骤说明。</summary>
    public string Description { get; }

    /// <summary>目标元素名称（窗口内 <c>FrameworkElement.Name</c>），可为空。</summary>
    public string? Target { get; }

    /// <summary>卡片相对目标的方位，默认 <see cref="OverlayPlacement.Bottom"/>。</summary>
    public OverlayPlacement Placement { get; }
}
