using System.Windows;
using System.Windows.Media;

namespace ElPlus;

/// <summary>浮层行为配置。每次调用 <c>OverlayManager.Show</c> 都会克隆一份，之后修改原对象不影响已打开的浮层。</summary>
public sealed class OverlayOptions
{
    /// <summary>首选方位，默认 <see cref="OverlayPlacement.Bottom"/>。</summary>
    public OverlayPlacement Placement { get; set; } = OverlayPlacement.Bottom;

    /// <summary>浮层与目标（或视口边缘）之间的间距（DIP），默认 10。</summary>
    public double Offset { get; set; } = 10;

    /// <summary>浮层与视口边缘的最小留白（DIP），默认 4。</summary>
    public double Padding { get; set; } = 4;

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

    /// <summary>
    /// 是否计算箭头位置并写入 <see cref="OverlayManager.ResolvedPlacementProperty"/> 与
    /// <see cref="OverlayManager.ArrowOffsetProperty"/>（Tooltip / Popover 用），默认 false。
    /// </summary>
    public bool ShowArrow { get; set; }

    /// <summary>
    /// 是否启用焦点陷阱：打开后把焦点移入浮层，Tab / Shift+Tab 在浮层内循环，关闭后焦点回还。
    /// 模态浮层（<see cref="Modal"/> = true）始终启用，默认 false。
    /// </summary>
    public bool FocusTrap { get; set; }

    /// <summary>关闭后是否把焦点还给打开前的元素，默认 false；焦点陷阱 / 模态开启时始终回还。</summary>
    public bool RestoreFocus { get; set; }

    /// <summary>
    /// 是否让浮层完全覆盖目标元素的矩形（<c>ElLoading.IsLoading</c> 指令式用法），默认 false。
    /// 开启后忽略 <see cref="Placement"/>，遮罩也只覆盖目标区域。
    /// </summary>
    public bool CoverTarget { get; set; }

    /// <summary>
    /// 可选的锚点矩形覆盖（窗口内容根坐标，DIP）。设置后定位使用该矩形而不是目标元素边界，
    /// 适用于右键菜单等“按鼠标点定位”的场景；默认 null。
    /// </summary>
    public Rect? AnchorRect { get; set; }

    /// <summary>
    /// 关闭前询问（返回 true 才关闭），供 Dialog / Drawer 的 before-close 语义使用；默认 null。
    /// 点击外部 / 按 Esc 触发关闭时会被尊重；直接调用 <see cref="OverlayHandle.Close"/> 会立即关闭。
    /// </summary>
    public Func<Task<bool>>? BeforeClose { get; set; }

    /// <summary>打开淡入动画时长（毫秒），默认 0 表示立即显示；大于 0 时浮层从透明淡入到不透明。</summary>
    public double OpeningDuration { get; set; }

    /// <summary>关闭淡出动画时长（毫秒），默认 0 表示立即关闭；大于 0 时 <see cref="OverlayHandle.Closed"/> 在动画完成后触发。</summary>
    public double ClosingDuration { get; set; }

    internal OverlayOptions Clone() => (OverlayOptions)MemberwiseClone();
}
