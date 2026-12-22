using System.Windows.Media;

namespace ElPlus;

/// <summary>浮层行为配置。每次调用 <c>OverlayManager.Show</c> 都会克隆一份，之后修改原对象不影响已打开的浮层。</summary>
public sealed class OverlayOptions
{
    /// <summary>首选方位，默认 <see cref="OverlayPlacement.Bottom"/>。</summary>
    public OverlayPlacement Placement { get; set; } = OverlayPlacement.Bottom;

    /// <summary>浮层与目标之间的间距（DIP），默认 10。</summary>
    public double Offset { get; set; } = 10;

    /// <summary>首选方位在视口内放不下时，是否翻转到相反方位，默认 true。</summary>
    public bool Flip { get; set; } = true;

    /// <summary>点击浮层与目标之外时自动关闭，默认 true。</summary>
    public bool DismissOnClickOutside { get; set; } = true;

    /// <summary>按 Esc 时自动关闭，默认 true。</summary>
    public bool DismissOnEscape { get; set; } = true;

    /// <summary>是否让浮层宽度与目标元素宽度一致（Select 等下拉面板用），默认 false。</summary>
    public bool MatchTargetWidth { get; set; }

    /// <summary>是否显示覆盖整个窗口的遮罩并阻断下层交互（模态），默认 false。</summary>
    public bool Modal { get; set; }

    /// <summary>模态遮罩画刷；为 null 时使用主题令牌 <c>ElBrushOverlay</c>（rgba(0,0,0,.5)）。</summary>
    public Brush? MaskBrush { get; set; }

    internal OverlayOptions Clone() => (OverlayOptions)MemberwiseClone();
}
