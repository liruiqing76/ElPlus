using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace ElPlus;

/// <summary>
/// Element Plus 风格回到顶部按钮。用法：
/// <c>&lt;el:ElBacktop Target="{Binding ElementName=Scroller}" VisibilityHeight="200" /&gt;</c>。
/// <para>
/// 对应 Element Plus <c>el-backtop</c>：默认对齐宿主右下角并邻贴主题令牌 <c>ElBacktopMargin</c>，
/// 监听目标滚动容器（<see cref="Target"/>，未设置时自动向上查找最近的 <see cref="ScrollViewer"/>），
/// 滚动距离超过 <see cref="VisibilityHeight"/> 时显示，点击滚动回顶部并触发 <see cref="Click"/>。
/// </para>
/// </summary>
[TemplatePart(Name = PartRoot, Type = typeof(FrameworkElement))]
[TemplatePart(Name = PartDefaultIcon, Type = typeof(FrameworkElement))]
[TemplatePart(Name = PartIconHost, Type = typeof(Panel))]
public class ElBacktop : Control
{
    /// <summary>模板根元素部件名。</summary>
    public const string PartRoot = "PART_Root";

    /// <summary>默认向上箭头部件名。</summary>
    public const string PartDefaultIcon = "PART_DefaultIcon";

    /// <summary>自定义图标宿主部件名。</summary>
    public const string PartIconHost = "PART_IconHost";

    private FrameworkElement? _root;
    private FrameworkElement? _defaultIcon;
    private Panel? _iconHost;
    private UIElement? _customIcon;
    private ScrollViewer? _attachedTarget;

    static ElBacktop()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(ElBacktop), new FrameworkPropertyMetadata(typeof(ElBacktop)));
    }

    /// <summary>初始化回到顶部按钮，默认对齐宿主右下角，并监听加载 / 卸载事件。</summary>
    public ElBacktop()
    {
        HorizontalAlignment = HorizontalAlignment.Right;
        VerticalAlignment = VerticalAlignment.Bottom;
        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
    }

    /// <summary>滚动目标；null 表示自动查找最近的 <see cref="ScrollViewer"/>，默认 null。</summary>
    public static readonly DependencyProperty TargetProperty = DependencyProperty.Register(
        nameof(Target), typeof(ScrollViewer), typeof(ElBacktop),
        new FrameworkPropertyMetadata(null, OnTargetChanged));

    /// <summary>显示按钮所需的滚动距离阈值（DIP），默认 200。</summary>
    public static readonly DependencyProperty VisibilityHeightProperty = DependencyProperty.Register(
        nameof(VisibilityHeight), typeof(double), typeof(ElBacktop),
        new FrameworkPropertyMetadata(200d, OnVisibilityHeightChanged));

    /// <summary>距宿主右边缘的距离（DIP）；<see cref="double.NaN"/> 表示使用主题令牌 <c>ElBacktopMargin</c> 的右间距，默认 <see cref="double.NaN"/>。</summary>
    public static readonly DependencyProperty RightProperty = DependencyProperty.Register(
        nameof(Right), typeof(double), typeof(ElBacktop),
        new FrameworkPropertyMetadata(double.NaN, OnPositionChanged));

    /// <summary>距宿主下边缘的距离（DIP）；<see cref="double.NaN"/> 表示使用主题令牌 <c>ElBacktopMargin</c> 的下间距，默认 <see cref="double.NaN"/>。</summary>
    public static readonly DependencyProperty BottomProperty = DependencyProperty.Register(
        nameof(Bottom), typeof(double), typeof(ElBacktop),
        new FrameworkPropertyMetadata(double.NaN, OnPositionChanged));

    /// <summary>自定义图标模板，默认 null（显示内置向上箭头）。</summary>
    public static readonly DependencyProperty IconTemplateProperty = DependencyProperty.Register(
        nameof(IconTemplate), typeof(DataTemplate), typeof(ElBacktop),
        new FrameworkPropertyMetadata(null, OnIconTemplateChanged));

    /// <summary>滚动目标，默认 null。</summary>
    public ScrollViewer? Target
    {
        get => (ScrollViewer?)GetValue(TargetProperty);
        set => SetValue(TargetProperty, value);
    }

    /// <summary>显示按钮所需的滚动距离阈值（DIP），默认 200。</summary>
    public double VisibilityHeight
    {
        get => (double)GetValue(VisibilityHeightProperty);
        set => SetValue(VisibilityHeightProperty, value);
    }

    /// <summary>距宿主右边缘的距离（DIP），默认 <see cref="double.NaN"/>。</summary>
    public double Right
    {
        get => (double)GetValue(RightProperty);
        set => SetValue(RightProperty, value);
    }

    /// <summary>距宿主下边缘的距离（DIP），默认 <see cref="double.NaN"/>。</summary>
    public double Bottom
    {
        get => (double)GetValue(BottomProperty);
        set => SetValue(BottomProperty, value);
    }

    /// <summary>自定义图标模板，默认 null。</summary>
    public DataTemplate? IconTemplate
    {
        get => (DataTemplate?)GetValue(IconTemplateProperty);
        set => SetValue(IconTemplateProperty, value);
    }

    /// <summary>点击回到顶部按钮时触发。</summary>
    public event EventHandler? Click;

    /// <inheritdoc />
    public override void OnApplyTemplate()
    {
        if (_root is not null)
        {
            _root.MouseLeftButtonUp -= OnRootMouseLeftButtonUp;
        }

        base.OnApplyTemplate();

        _root = GetTemplateChild(PartRoot) as FrameworkElement;
        _defaultIcon = GetTemplateChild(PartDefaultIcon) as FrameworkElement;
        _iconHost = GetTemplateChild(PartIconHost) as Panel;
        if (_root is not null)
        {
            _root.MouseLeftButtonUp += OnRootMouseLeftButtonUp;
        }

        ApplyIconTemplate();
        UpdatePosition();
        AttachTarget();
    }

    /// <summary>滚动到目标容器顶部。</summary>
    public void ScrollToTop()
    {
        _attachedTarget?.ScrollToVerticalOffset(0d);
        UpdateVisibility();
    }

    /// <inheritdoc />
    protected override void OnVisualParentChanged(DependencyObject oldParent)
    {
        base.OnVisualParentChanged(oldParent);
        if (IsLoaded)
        {
            AttachTarget();
        }
    }

    private void OnLoaded(object sender, RoutedEventArgs e) => AttachTarget();

    private void OnUnloaded(object sender, RoutedEventArgs e) => DetachTarget();

    private void AttachTarget()
    {
        var target = Target ?? FindAncestorScrollViewer();
        if (ReferenceEquals(target, _attachedTarget))
        {
            UpdateVisibility();
            return;
        }

        DetachTarget();
        _attachedTarget = target;
        if (_attachedTarget is not null)
        {
            _attachedTarget.ScrollChanged += OnScrollChanged;
        }

        UpdateVisibility();
    }

    private void DetachTarget()
    {
        if (_attachedTarget is not null)
        {
            _attachedTarget.ScrollChanged -= OnScrollChanged;
            _attachedTarget = null;
        }
    }

    private ScrollViewer? FindAncestorScrollViewer()
    {
        var node = VisualTreeHelper.GetParent(this);
        while (node is not null)
        {
            if (node is ScrollViewer viewer)
            {
                return viewer;
            }

            node = VisualTreeHelper.GetParent(node);
        }

        return null;
    }

    private void OnScrollChanged(object sender, ScrollChangedEventArgs e) => UpdateVisibility();

    private void UpdateVisibility()
    {
        var shouldShow = _attachedTarget is not null && _attachedTarget.VerticalOffset >= VisibilityHeight;
        Visibility = shouldShow ? Visibility.Visible : Visibility.Collapsed;
    }

    private void OnRootMouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (!IsEnabled)
        {
            return;
        }

        ScrollToTop();
        Click?.Invoke(this, EventArgs.Empty);
        e.Handled = true;
    }

    private void ApplyIconTemplate()
    {
        if (_iconHost is not null && _customIcon is not null)
        {
            _iconHost.Children.Remove(_customIcon);
            _customIcon = null;
        }

        var template = IconTemplate;
        if (template is not null && _iconHost is not null && template.LoadContent() is UIElement element)
        {
            _customIcon = element;
            _iconHost.Children.Add(element);
        }

        var hasCustom = _customIcon is not null;
        if (_defaultIcon is not null)
        {
            _defaultIcon.Visibility = hasCustom ? Visibility.Collapsed : Visibility.Visible;
        }

        if (_iconHost is not null)
        {
            _iconHost.Visibility = hasCustom ? Visibility.Visible : Visibility.Collapsed;
        }
    }

    private void UpdatePosition()
    {
        HorizontalAlignment = HorizontalAlignment.Right;
        VerticalAlignment = VerticalAlignment.Bottom;
        if (double.IsNaN(Right) && double.IsNaN(Bottom))
        {
            // 默认直接使用样式里的 ElBacktopMargin 动态资源，保证换主题时边距跟随刷新
            ClearValue(MarginProperty);
            return;
        }

        var margin = TryFindResource("ElBacktopMargin") is Thickness token ? token : default;
        Margin = new Thickness(
            margin.Left,
            margin.Top,
            double.IsNaN(Right) ? margin.Right : Math.Max(0d, Right),
            double.IsNaN(Bottom) ? margin.Bottom : Math.Max(0d, Bottom));
    }

    private static void OnTargetChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
        ((ElBacktop)d).AttachTarget();

    private static void OnVisibilityHeightChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
        ((ElBacktop)d).UpdateVisibility();

    private static void OnPositionChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
        ((ElBacktop)d).UpdatePosition();

    private static void OnIconTemplateChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
        ((ElBacktop)d).ApplyIconTemplate();
}
