using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace ElPlus;

/// <summary>
/// Element Plus 风格回到顶部按钮。用法：
/// <c>&lt;el:ElBacktop Target="{Binding ElementName=Scroller}" VisibilityHeight="200" /&gt;</c>。
/// <para>
/// 对应 Element Plus <c>el-backtop</c>：监听目标滚动容器（<see cref="Target"/>，未设置时自动向上查找最近的
/// <see cref="ScrollViewer"/>），滚动距离超过 <see cref="VisibilityHeight"/> 时显示，点击滚动回顶部并触发 <see cref="Click"/>。
/// </para>
/// </summary>
[TemplatePart(Name = PartRoot, Type = typeof(FrameworkElement))]
public class ElBacktop : Control
{
    /// <summary>模板根元素部件名。</summary>
    public const string PartRoot = "PART_Root";

    private FrameworkElement? _root;
    private ScrollViewer? _attachedTarget;

    static ElBacktop()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(ElBacktop), new FrameworkPropertyMetadata(typeof(ElBacktop)));
    }

    /// <summary>初始化回到顶部按钮并监听加载 / 卸载事件。</summary>
    public ElBacktop()
    {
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
        if (_root is not null)
        {
            _root.MouseLeftButtonUp += OnRootMouseLeftButtonUp;
        }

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

    private static void OnTargetChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
        ((ElBacktop)d).AttachTarget();

    private static void OnVisibilityHeightChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
        ((ElBacktop)d).UpdateVisibility();
}
