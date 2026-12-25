using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using ElPlus.Icons;
using Path = System.Windows.Shapes.Path;

namespace ElPlus;

/// <summary>进度条形态，对应 Element Plus <c>el-progress</c> 的 <c>type</c>。</summary>
public enum ElProgressType
{
    /// <summary>水平直线进度条（默认）。</summary>
    Line,

    /// <summary>圆环进度条。</summary>
    Circle,

    /// <summary>仪表盘进度条（270° 缺口在正下方）。</summary>
    Dashboard,
}

/// <summary>进度条状态，对应 Element Plus <c>el-progress</c> 的 <c>status</c>。</summary>
public enum ElProgressStatus
{
    /// <summary>无特殊状态（主色进度条 + 百分比文字）。</summary>
    None,

    /// <summary>成功：填充与文字变绿，文字位置改为成功图标。</summary>
    Success,

    /// <summary>警告：填充与文字变橙。</summary>
    Warning,

    /// <summary>异常：填充与文字变红。</summary>
    Exception,
}

/// <summary>
/// Element Plus 风格进度条。用法：<c>&lt;el:ElProgress Percentage="60" /&gt;</c>。
/// <para>
/// 对应 Element Plus 的 <c>percentage</c> / <c>type</c> / <c>stroke-width</c> / <c>text-inside</c> /
/// <c>status</c> / <c>show-text</c> 与默认插槽（自定义文字）：<see cref="ContentControl.Content"/> 非空时用它替代百分比文字。
/// </para>
/// <para>
/// 直线模式的填充宽度、圆环 / 仪表盘的圆弧几何均在代码里按 <see cref="Percentage"/> 计算；
/// 颜色与尺寸仍全部来自模板里的令牌（填充色取 <see cref="Control.Foreground"/>，状态色由样式触发器切换）。
/// </para>
/// </summary>
[TemplatePart(Name = PartRoot, Type = typeof(Grid))]
[TemplatePart(Name = PartLine, Type = typeof(Grid))]
[TemplatePart(Name = PartBar, Type = typeof(Grid))]
[TemplatePart(Name = PartTrack, Type = typeof(Border))]
[TemplatePart(Name = PartFill, Type = typeof(Border))]
[TemplatePart(Name = PartStripes, Type = typeof(Border))]
[TemplatePart(Name = PartStripeOffset, Type = typeof(TranslateTransform))]
[TemplatePart(Name = PartInnerText, Type = typeof(TextBlock))]
[TemplatePart(Name = PartTextReserve, Type = typeof(Border))]
[TemplatePart(Name = PartText, Type = typeof(Grid))]
[TemplatePart(Name = PartPercent, Type = typeof(TextBlock))]
[TemplatePart(Name = PartStatusIcon, Type = typeof(ElIcon))]
[TemplatePart(Name = PartCustomText, Type = typeof(ContentPresenter))]
[TemplatePart(Name = PartCircle, Type = typeof(Grid))]
[TemplatePart(Name = PartTrackPath, Type = typeof(Path))]
[TemplatePart(Name = PartFillPath, Type = typeof(Path))]
public class ElProgress : ContentControl
{
    /// <summary>模板根元素部件名。</summary>
    public const string PartRoot = "PART_Root";

    /// <summary>直线模式区域部件名。</summary>
    public const string PartLine = "PART_Line";

    /// <summary>直线轨道部件名（尺寸变化时重算填充宽度）。</summary>
    public const string PartBar = "PART_Bar";

    /// <summary>直线轨道底槽部件名。</summary>
    public const string PartTrack = "PART_Track";

    /// <summary>直线填充部件名。</summary>
    public const string PartFill = "PART_Fill";

    /// <summary>直线填充上的条纹覆盖层部件名（<see cref="Striped"/> 为 true 时显示）。</summary>
    public const string PartStripes = "PART_Stripes";

    /// <summary>条纹流动动画的位移变换部件名。</summary>
    public const string PartStripeOffset = "PART_StripeOffset";

    /// <summary>text-inside 模式下显示在填充条内部的百分比文字部件名。</summary>
    public const string PartInnerText = "PART_InnerText";

    /// <summary>直线模式右侧文字预留占位部件名。</summary>
    public const string PartTextReserve = "PART_TextReserve";

    /// <summary>文字层部件名（直线模式靠右、圆环模式居中）。</summary>
    public const string PartText = "PART_Text";

    /// <summary>默认百分比文字部件名。</summary>
    public const string PartPercent = "PART_Percent";

    /// <summary>状态图标部件名（Status 非 None 时替代百分比文字）。</summary>
    public const string PartStatusIcon = "PART_StatusIcon";

    /// <summary>自定义文字（<see cref="ContentControl.Content"/>）部件名。</summary>
    public const string PartCustomText = "PART_CustomText";

    /// <summary>圆环 / 仪表盘区域部件名。</summary>
    public const string PartCircle = "PART_Circle";

    /// <summary>圆环轨道部件名。</summary>
    public const string PartTrackPath = "PART_TrackPath";

    /// <summary>圆环填充圆弧部件名。</summary>
    public const string PartFillPath = "PART_FillPath";

    static ElProgress()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(ElProgress), new FrameworkPropertyMetadata(typeof(ElProgress)));
        ContentProperty.OverrideMetadata(typeof(ElProgress), new FrameworkPropertyMetadata(null, OnContentChanged));
    }

    /// <summary>进度百分比（0 ~ 100，超出会被钳制），默认 0。</summary>
    public static readonly DependencyProperty PercentageProperty = DependencyProperty.Register(
        nameof(Percentage),
        typeof(double),
        typeof(ElProgress),
        new FrameworkPropertyMetadata(0d, FrameworkPropertyMetadataOptions.AffectsRender, OnPercentageChanged, CoercePercentage));

    /// <summary>进度条形态，默认 <see cref="ElProgressType.Line"/>。</summary>
    public static readonly DependencyProperty TypeProperty = DependencyProperty.Register(
        nameof(Type),
        typeof(ElProgressType),
        typeof(ElProgress),
        new FrameworkPropertyMetadata(ElProgressType.Line, FrameworkPropertyMetadataOptions.AffectsMeasure, OnLayoutAffectingChanged));

    /// <summary>线条 / 圆环粗细（像素），默认 6。</summary>
    public static readonly DependencyProperty StrokeWidthProperty = DependencyProperty.Register(
        nameof(StrokeWidth),
        typeof(double),
        typeof(ElProgress),
        new FrameworkPropertyMetadata(6d, FrameworkPropertyMetadataOptions.AffectsMeasure, OnLayoutAffectingChanged, CoerceStrokeWidth));

    /// <summary>是否把百分比文字放进进度条内部（仅直线模式有效），默认 false。</summary>
    public static readonly DependencyProperty TextInsideProperty = DependencyProperty.Register(
        nameof(TextInside),
        typeof(bool),
        typeof(ElProgress),
        new FrameworkPropertyMetadata(false));

    /// <summary>状态（配色与图标），默认 <see cref="ElProgressStatus.None"/>。</summary>
    public static readonly DependencyProperty StatusProperty = DependencyProperty.Register(
        nameof(Status),
        typeof(ElProgressStatus),
        typeof(ElProgress),
        new FrameworkPropertyMetadata(ElProgressStatus.None, OnVisualStateChanged));

    /// <summary>是否显示文字（百分比 / 自定义文字 / 状态图标），默认 true。</summary>
    public static readonly DependencyProperty ShowTextProperty = DependencyProperty.Register(
        nameof(ShowText),
        typeof(bool),
        typeof(ElProgress),
        new FrameworkPropertyMetadata(true));

    /// <summary>不确定进度（直线填充铺满，配合 <see cref="Striped"/> 显示条纹），默认 false。</summary>
    public static readonly DependencyProperty IndeterminateProperty = DependencyProperty.Register(
        nameof(Indeterminate),
        typeof(bool),
        typeof(ElProgress),
        new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.AffectsRender, OnLayoutAffectingChanged));

    /// <summary>显示条纹覆盖层（直线模式），默认 false。</summary>
    public static readonly DependencyProperty StripedProperty = DependencyProperty.Register(
        nameof(Striped),
        typeof(bool),
        typeof(ElProgress),
        new FrameworkPropertyMetadata(false, OnStripeOptionChanged));

    /// <summary>是否让条纹持续流动（需同时设置 <see cref="Striped"/>），默认 false。</summary>
    public static readonly DependencyProperty StripedFlowProperty = DependencyProperty.Register(
        nameof(StripedFlow),
        typeof(bool),
        typeof(ElProgress),
        new FrameworkPropertyMetadata(false, OnStripeOptionChanged));

    /// <summary>条纹流动周期（秒）；小于等于 0 时使用主题令牌 <c>ElProgressStripeDuration</c>，默认 0。</summary>
    public static readonly DependencyProperty DurationProperty = DependencyProperty.Register(
        nameof(Duration),
        typeof(double),
        typeof(ElProgress),
        new FrameworkPropertyMetadata(0d, OnStripeOptionChanged, CoerceDuration));

    /// <summary>自定义百分比文字格式化委托（参数为当前百分比），默认 null（使用 <c>{百分比}%</c>）。</summary>
    public static readonly DependencyProperty FormatProperty = DependencyProperty.Register(
        nameof(Format),
        typeof(Func<double, string>),
        typeof(ElProgress),
        new FrameworkPropertyMetadata(null, OnFormatChanged));

    private static readonly DependencyPropertyKey DisplayTextPropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(DisplayText),
        typeof(string),
        typeof(ElProgress),
        new FrameworkPropertyMetadata("0%"));

    /// <summary>只读：当前展示的百分比文字（如 <c>60%</c>）。</summary>
    public static readonly DependencyProperty DisplayTextProperty = DisplayTextPropertyKey.DependencyProperty;

    private FrameworkElement? _bar;
    private FrameworkElement? _circle;
    private TranslateTransform? _stripeOffset;

    /// <summary>进度百分比（0 ~ 100），默认 0。</summary>
    public double Percentage
    {
        get => (double)GetValue(PercentageProperty);
        set => SetValue(PercentageProperty, value);
    }

    /// <summary>进度条形态，默认 <see cref="ElProgressType.Line"/>。</summary>
    public ElProgressType Type
    {
        get => (ElProgressType)GetValue(TypeProperty);
        set => SetValue(TypeProperty, value);
    }

    /// <summary>线条 / 圆环粗细（像素），默认 6。</summary>
    public double StrokeWidth
    {
        get => (double)GetValue(StrokeWidthProperty);
        set => SetValue(StrokeWidthProperty, value);
    }

    /// <summary>是否把百分比文字放进进度条内部（仅直线模式有效），默认 false。</summary>
    public bool TextInside
    {
        get => (bool)GetValue(TextInsideProperty);
        set => SetValue(TextInsideProperty, value);
    }

    /// <summary>状态（配色与图标），默认 <see cref="ElProgressStatus.None"/>。</summary>
    public ElProgressStatus Status
    {
        get => (ElProgressStatus)GetValue(StatusProperty);
        set => SetValue(StatusProperty, value);
    }

    /// <summary>是否显示文字，默认 true。</summary>
    public bool ShowText
    {
        get => (bool)GetValue(ShowTextProperty);
        set => SetValue(ShowTextProperty, value);
    }

    /// <summary>不确定进度（直线填充铺满），默认 false。</summary>
    public bool Indeterminate
    {
        get => (bool)GetValue(IndeterminateProperty);
        set => SetValue(IndeterminateProperty, value);
    }

    /// <summary>显示条纹覆盖层（直线模式），默认 false。</summary>
    public bool Striped
    {
        get => (bool)GetValue(StripedProperty);
        set => SetValue(StripedProperty, value);
    }

    /// <summary>是否让条纹持续流动（需同时设置 <see cref="Striped"/>），默认 false。</summary>
    public bool StripedFlow
    {
        get => (bool)GetValue(StripedFlowProperty);
        set => SetValue(StripedFlowProperty, value);
    }

    /// <summary>条纹流动周期（秒）；小于等于 0 时使用主题令牌 <c>ElProgressStripeDuration</c>，默认 0。</summary>
    public double Duration
    {
        get => (double)GetValue(DurationProperty);
        set => SetValue(DurationProperty, value);
    }

    /// <summary>自定义百分比文字格式化委托（参数为当前百分比），默认 null。</summary>
    public Func<double, string>? Format
    {
        get => (Func<double, string>?)GetValue(FormatProperty);
        set => SetValue(FormatProperty, value);
    }

    /// <summary>只读：当前展示的百分比文字（如 <c>60%</c>）。</summary>
    public string DisplayText => (string)GetValue(DisplayTextProperty);

    /// <inheritdoc />
    public override void OnApplyTemplate()
    {
        if (_bar is not null)
        {
            _bar.SizeChanged -= OnGeometryHostSizeChanged;
        }

        if (_circle is not null)
        {
            _circle.SizeChanged -= OnGeometryHostSizeChanged;
        }

        base.OnApplyTemplate();

        _bar = GetTemplateChild(PartBar) as FrameworkElement;
        _circle = GetTemplateChild(PartCircle) as FrameworkElement;
        _stripeOffset = GetTemplateChild(PartStripeOffset) as TranslateTransform;
        if (_bar is not null)
        {
            _bar.SizeChanged += OnGeometryHostSizeChanged;
        }

        if (_circle is not null)
        {
            _circle.SizeChanged += OnGeometryHostSizeChanged;
        }

        UpdateGeometry();
        UpdateTextState();
        UpdateStripeFlow();
    }

    private static object CoercePercentage(DependencyObject d, object value) => CoercePercentage((double)value);

    private static object CoerceDuration(DependencyObject d, object value)
    {
        var duration = (double)value;
        return double.IsNaN(duration) || duration < 0d ? 0d : duration;
    }

    private static void OnStripeOptionChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
        ((ElProgress)d).UpdateStripeFlow();

    private void UpdateStripeFlow()
    {
        if (_stripeOffset is null)
        {
            return;
        }

        _stripeOffset.BeginAnimation(TranslateTransform.XProperty, null);
        var animate = Striped && (StripedFlow || Duration > 0d);
        if (!animate)
        {
            _stripeOffset.X = 0d;
            return;
        }

        var seconds = Duration > 0d ? Duration : ResolveTokenDouble("ElProgressStripeDuration", 2d);
        if (seconds <= 0d || double.IsNaN(seconds))
        {
            seconds = 2d;
        }

        var size = ResolveTokenDouble("ElProgressStripeSize", 12d);
        var animation = new DoubleAnimation(0d, size, new System.Windows.Duration(TimeSpan.FromSeconds(seconds)))
        {
            RepeatBehavior = RepeatBehavior.Forever,
        };
        _stripeOffset.BeginAnimation(TranslateTransform.XProperty, animation);
    }

    private static object CoerceStrokeWidth(DependencyObject d, object value)
    {
        var width = (double)value;
        return double.IsNaN(width) || width < 0 ? 0d : width;
    }

    private static double CoercePercentage(double value)
    {
        if (double.IsNaN(value))
        {
            return 0d;
        }

        return Math.Clamp(value, 0d, 100d);
    }

    private static void OnPercentageChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var progress = (ElProgress)d;
        progress.UpdateDisplayText();
        progress.UpdateGeometry();
    }

    private static void OnFormatChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
        ((ElProgress)d).UpdateDisplayText();

    private void UpdateDisplayText()
    {
        var text = Format?.Invoke(Percentage);
        SetValue(DisplayTextPropertyKey, string.IsNullOrEmpty(text) ? FormatPercentage(Percentage) : text);
    }

    private static void OnLayoutAffectingChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((ElProgress)d).UpdateGeometry();
    }

    private static void OnVisualStateChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((ElProgress)d).UpdateTextState();
    }

    private static void OnContentChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((ElProgress)d).UpdateTextState();
    }

    private static string FormatPercentage(double percentage) =>
        percentage.ToString("0.##", CultureInfo.InvariantCulture) + "%";

    private void OnGeometryHostSizeChanged(object sender, SizeChangedEventArgs e) => UpdateGeometry();

    /// <summary>按当前百分比更新直线填充宽度或圆环圆弧几何。</summary>
    private void UpdateGeometry()
    {
        if (Type == ElProgressType.Line)
        {
            if (GetTemplateChild(PartBar) is FrameworkElement bar && GetTemplateChild(PartFill) is FrameworkElement fill)
            {
                fill.Width = Indeterminate
                    ? Math.Max(0d, bar.ActualWidth)
                    : Math.Max(0d, bar.ActualWidth * Percentage / 100d);
            }

            return;
        }

        UpdateCircleGeometry();
    }

    private void UpdateCircleGeometry()
    {
        if (GetTemplateChild(PartTrackPath) is not Path track || GetTemplateChild(PartFillPath) is not Path fill)
        {
            return;
        }

        var size = _circle?.ActualWidth ?? 0d;
        if (size <= 0d)
        {
            size = ResolveTokenDouble("ElProgressCircleSize", 126d);
        }

        var stroke = StrokeWidth;
        var radius = (size - stroke) / 2d;
        var center = new Point(size / 2d, size / 2d);
        var isDashboard = Type == ElProgressType.Dashboard;
        var totalSweep = isDashboard ? 270d : 360d;
        // WPF 坐标系 Y 轴向下：角度顺时针增大；仪表盘从屏幕左下 135° 起顺时针扫 270°，缺口留在正下方
        var startAngle = isDashboard ? 135d : -90d;

        track.Data = BuildArc(center, radius, startAngle, totalSweep);
        fill.Data = BuildArc(center, radius, startAngle, totalSweep * Percentage / 100d);
    }

    /// <summary>更新文字层显示：自定义内容优先，其次状态图标，最后百分比文字。</summary>
    private void UpdateTextState()
    {
        var hasCustom = Content is not null;
        var hasStatus = Status != ElProgressStatus.None;

        if (GetTemplateChild(PartPercent) is TextBlock percent)
        {
            percent.Visibility = !hasCustom && !hasStatus ? Visibility.Visible : Visibility.Collapsed;
        }

        if (GetTemplateChild(PartStatusIcon) is ElIcon icon)
        {
            if (!hasCustom && hasStatus)
            {
                icon.Data = Status switch
                {
                    ElProgressStatus.Success => ElIcons.CircleCheckFilled,
                    ElProgressStatus.Warning => ElIcons.WarningFilled,
                    _ => ElIcons.CircleCloseFilled,
                };
                icon.Visibility = Visibility.Visible;
            }
            else
            {
                icon.Visibility = Visibility.Collapsed;
            }
        }

        if (GetTemplateChild(PartCustomText) is ContentPresenter custom)
        {
            custom.Visibility = hasCustom ? Visibility.Visible : Visibility.Collapsed;
        }
    }

    private double ResolveTokenDouble(string key, double fallback)
    {
        var value = TryFindResource(key);
        return value is double number ? number : fallback;
    }

    /// <summary>
    /// 由圆心、半径、起始角与扫掠角构造圆弧几何（角度制，顺时针为正，Y 轴向下）。
    /// 超过 180° 的圆弧会被拆成多段，保证大圆弧标志始终为 false。
    /// </summary>
    private static Geometry BuildArc(Point center, double radius, double startAngle, double sweepAngle)
    {
        if (radius <= 0d || sweepAngle <= 0.0001d)
        {
            return Geometry.Empty;
        }

        var geometry = new StreamGeometry();
        using (var context = geometry.Open())
        {
            context.BeginFigure(PointOnCircle(center, radius, startAngle), isFilled: false, isClosed: false);
            var angle = startAngle;
            var remaining = sweepAngle;
            while (remaining > 0.0001d)
            {
                var step = Math.Min(remaining, 180d);
                context.ArcTo(
                    PointOnCircle(center, radius, angle + step),
                    new Size(radius, radius),
                    0d,
                    isLargeArc: step > 180d,
                    SweepDirection.Clockwise,
                    isStroked: true,
                    isSmoothJoin: false);
                angle += step;
                remaining -= step;
            }
        }

        geometry.Freeze();
        return geometry;
    }

    private static Point PointOnCircle(Point center, double radius, double angleDegrees)
    {
        var radians = angleDegrees * Math.PI / 180d;
        return new Point(center.X + radius * Math.Cos(radians), center.Y + radius * Math.Sin(radians));
    }
}
