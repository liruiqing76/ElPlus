using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;

namespace ElPlus;

/// <summary>
/// Element Plus 风格图标控件。几何数据来自 <see cref="Icons.ElIcons"/>（1024 坐标系，自动等比缩放）。
/// 用法：<c>&lt;el:ElIcon Data="{x:Static icons:ElIcons.Edit}" /&gt;</c>。
/// <para>
/// 尺寸有两种写法，优先级从高到低：
/// ① <see cref="IconSize"/> 显式像素值（对应 Element Plus 的 <c>:size="20"</c>，如模板里跟随宿主字号
/// <c>IconSize="{TemplateBinding FontSize}"</c>）；
/// ② <see cref="Size"/> 三档（与其它控件同一条可继承依赖属性，取 <c>ElIconSizeSmall/Default/Large</c> 令牌，
/// 默认 16，祖先的 <see cref="ElSizeScope"/> 作用域同样生效）。
/// </para>
/// <para>
/// 颜色走 <see cref="Control.Foreground"/>：默认值引用 <c>ElBrushTextRegular</c> 令牌；
/// 放进其它控件模板时用 <c>Foreground="{TemplateBinding Foreground}"</c> 跟随宿主配色。
/// </para>
/// </summary>
[TemplatePart(Name = PartPath, Type = typeof(Path))]
[TemplatePart(Name = PartSpinTransform, Type = typeof(RotateTransform))]
public class ElIcon : Control
{
    /// <summary>模板中绘制几何数据的 Path 名称。</summary>
    public const string PartPath = "PART_Path";

    /// <summary>模板中驱动 <see cref="Spin"/> 旋转的 RotateTransform 名称。</summary>
    public const string PartSpinTransform = "PART_SpinTransform";

    private static readonly DependencyPropertyKey EffectiveSizePropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(EffectiveSize),
        typeof(double),
        typeof(ElIcon),
        new FrameworkPropertyMetadata(16d, FrameworkPropertyMetadataOptions.AffectsMeasure));

    private static readonly Duration SpinFallbackDuration = new(TimeSpan.FromMilliseconds(1000));

    private RotateTransform? _spinTransform;
    private bool _spinRunning;

    static ElIcon()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(ElIcon), new FrameworkPropertyMetadata(typeof(ElIcon)));
    }

    /// <summary>创建图标控件并按需订阅可见性变化（不可见时停掉旋转动画）。</summary>
    public ElIcon()
    {
        IsVisibleChanged += OnIconIsVisibleChanged;
    }

    /// <summary>图标几何数据，一般取自 <see cref="Icons.ElIcons"/> 的静态字段。</summary>
    public static readonly DependencyProperty DataProperty = DependencyProperty.Register(
        nameof(Data), typeof(Geometry), typeof(ElIcon), new FrameworkPropertyMetadata(null));

    /// <summary>
    /// 三档尺寸（与 <see cref="ElSizeScope.SizeProperty"/> 是同一个可继承依赖属性）：
    /// 决定自动模式下取哪个 <c>ElIconSize*</c> 令牌，默认（未设置）为 Default 档。
    /// </summary>
    public static readonly DependencyProperty SizeProperty = ElSizeScope.AddOwner(typeof(ElIcon), OnMetricChanged);

    /// <summary>
    /// 显式像素边长（DIP），对应 Element Plus 的 <c>:size</c> 数值；默认 <see cref="double.NaN"/> 表示自动（按 <see cref="Size"/> 三档取令牌）。
    /// </summary>
    public static readonly DependencyProperty IconSizeProperty = DependencyProperty.Register(
        nameof(IconSize),
        typeof(double),
        typeof(ElIcon),
        new FrameworkPropertyMetadata(double.NaN, OnMetricChanged),
        IsValidIconSize);

    /// <summary>是否匀速旋转（加载中效果），默认 false。不可见时动画停止。</summary>
    public static readonly DependencyProperty SpinProperty = DependencyProperty.Register(
        nameof(Spin),
        typeof(bool),
        typeof(ElIcon),
        new FrameworkPropertyMetadata(false, OnSpinChanged));

    /// <summary>最终生效的边长（只读）：<see cref="IconSize"/> 有值取它，否则按 <see cref="Size"/> 档位取 <c>ElIconSize*</c> 令牌。</summary>
    public static readonly DependencyProperty EffectiveSizeProperty = EffectiveSizePropertyKey.DependencyProperty;

    /// <summary>图标几何数据，一般取自 <see cref="Icons.ElIcons"/> 的静态字段。</summary>
    public Geometry? Data
    {
        get => (Geometry?)GetValue(DataProperty);
        set => SetValue(DataProperty, value);
    }

    /// <summary>三档尺寸（继承自祖先作用域），为 null 时按 Default 档处理。</summary>
    public ElSize? Size
    {
        get => (ElSize?)GetValue(SizeProperty);
        set => SetValue(SizeProperty, value);
    }

    /// <summary>显式像素边长（DIP）；<see cref="double.NaN"/> 表示自动按 <see cref="Size"/> 档位取值。</summary>
    public double IconSize
    {
        get => (double)GetValue(IconSizeProperty);
        set => SetValue(IconSizeProperty, value);
    }

    /// <summary>是否匀速旋转（加载中效果）。</summary>
    public bool Spin
    {
        get => (bool)GetValue(SpinProperty);
        set => SetValue(SpinProperty, value);
    }

    /// <summary>最终生效的边长（只读）；模板里的 Width / Height 绑定到它。</summary>
    public double EffectiveSize => (double)GetValue(EffectiveSizeProperty);

    /// <inheritdoc />
    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        _spinTransform = GetTemplateChild(PartSpinTransform) as RotateTransform;
        UpdateEffectiveSize();
        UpdateSpin();
    }

    private void OnIconIsVisibleChanged(object sender, DependencyPropertyChangedEventArgs e) => UpdateSpin();

    private static bool IsValidIconSize(object value) =>
        value is double d && (double.IsNaN(d) || d >= 0d);

    private static void OnMetricChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
        ((ElIcon)d).UpdateEffectiveSize();

    private static void OnSpinChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
        ((ElIcon)d).UpdateSpin();

    private void UpdateEffectiveSize()
    {
        var resolved = ResolveEffectiveSize();
        if (!resolved.Equals(EffectiveSize))
        {
            SetValue(EffectiveSizePropertyKey, resolved);
        }
    }

    /// <summary>解析最终边长：显式像素优先，其次 Size 三档查组件令牌，最后兜底 16。</summary>
    private double ResolveEffectiveSize()
    {
        if (!double.IsNaN(IconSize) && IconSize > 0d)
        {
            return IconSize;
        }

        var key = ElSizeScope.GetEffectiveSize(this) switch
        {
            ElSize.Small => "ElIconSizeSmall",
            ElSize.Large => "ElIconSizeLarge",
            _ => "ElIconSizeDefault",
        };

        return TryFindResource(key) is double size && size > 0d ? size : 16d;
    }

    /// <summary>按 Spin 与可见性起停旋转动画（不可见时停表，不留白跑的循环动画）。</summary>
    private void UpdateSpin()
    {
        if (_spinTransform is null)
        {
            return;
        }

        if (Spin && IsVisible)
        {
            var milliseconds = TryFindResource("ElIconSpinDuration") is double value && value > 0d
                ? value
                : SpinFallbackDuration.TimeSpan.TotalMilliseconds;
            var animation = new DoubleAnimation(0d, 360d, new Duration(TimeSpan.FromMilliseconds(milliseconds)))
            {
                RepeatBehavior = RepeatBehavior.Forever,
            };
            _spinRunning = true;
            _spinTransform.BeginAnimation(RotateTransform.AngleProperty, animation);
        }
        else if (_spinRunning)
        {
            _spinRunning = false;
            _spinTransform.BeginAnimation(RotateTransform.AngleProperty, null);
            _spinTransform.Angle = 0d;
        }
    }
}
