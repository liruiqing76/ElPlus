namespace ElPlus.WinForms;

/// <summary>轮播指示器位置，对应 Element Plus <c>el-carousel</c> 的 <c>indicator-position</c>。</summary>
public enum ElCarouselIndicatorPosition
{
    /// <summary>不显示指示器。</summary>
    None,

    /// <summary>叠加在内容底部（默认）。</summary>
    Inside,

    /// <summary>显示在内容下方。</summary>
    Outside,
}

/// <summary>轮播切换箭头显示策略，对应 Element Plus <c>el-carousel</c> 的 <c>arrow</c>。</summary>
public enum ElCarouselArrow
{
    /// <summary>始终显示（默认）。</summary>
    Always,

    /// <summary>仅悬停时显示。</summary>
    Hover,

    /// <summary>不显示箭头。</summary>
    Never,
}

/// <summary>轮播指示器触发方式，对应 Element Plus <c>el-carousel</c> 的 <c>trigger</c>。</summary>
public enum ElCarouselTrigger
{
    /// <summary>悬停指示器切换（默认）。</summary>
    Hover,

    /// <summary>点击指示器切换。</summary>
    Click,
}

/// <summary>轮播类型，对应 Element Plus <c>el-carousel</c> 的 <c>type</c>。</summary>
public enum ElCarouselType
{
    /// <summary>普通轮播（默认）。</summary>
    Default,

    /// <summary>卡片式轮播（当前项居中置顶，相邻卡片缩放并层叠在两侧）。</summary>
    Card,
}
