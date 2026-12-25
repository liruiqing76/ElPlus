using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Animation;

namespace ElPlus;

/// <summary>
/// Element Plus 风格骨架屏容器。用法：
/// <c>&lt;el:ElSkeleton Loading="True" Rows="3" Animated="True"&gt;真实内容&lt;/el:ElSkeleton&gt;</c>。
/// <para>
/// 对应 Element Plus 的 <c>loading</c> / <c>animated</c> / <c>rows</c> / <c>count</c> 与 <c>template</c> 插槽：
/// <see cref="ContentControl.Content"/> 是加载完成后显示的真实内容；
/// 加载中默认用 <see cref="Rows"/> + 1 条占位线（重复 <see cref="Count"/> 组），
/// 也可以用 <see cref="SkeletonContent"/> 提供自定义骨架（例如摆放 <see cref="ElSkeletonItem"/>）。
/// </para>
/// <para>
/// 与 Element Plus 的差异：<c>loading</c> 在 Element Plus 默认 false 但基础示例不写也会显示骨架；
/// 这里统一为 <c>Loading</c> 默认 false（有内容即显示内容），需要骨架时显式设 <c>Loading="True"</c>。
/// <c>animated</c> 用整体透明度脉动近似 Element Plus 的渐变扫光。
/// </para>
/// </summary>
[TemplatePart(Name = PartRoot, Type = typeof(Grid))]
[TemplatePart(Name = PartContent, Type = typeof(ContentPresenter))]
[TemplatePart(Name = PartSkeleton, Type = typeof(StackPanel))]
[TemplatePart(Name = PartPlaceholder, Type = typeof(ContentPresenter))]
[TemplatePart(Name = PartRows, Type = typeof(ItemsControl))]
public class ElSkeleton : ContentControl
{
    /// <summary>模板根元素部件名。</summary>
    public const string PartRoot = "PART_Root";

    /// <summary>真实内容宿主部件名。</summary>
    public const string PartContent = "PART_Content";

    /// <summary>骨架层部件名（Animated 时对它做透明度脉动）。</summary>
    public const string PartSkeleton = "PART_Skeleton";

    /// <summary>自定义骨架（<see cref="SkeletonContent"/>）宿主部件名。</summary>
    public const string PartPlaceholder = "PART_Placeholder";

    /// <summary>默认占位线条目控件部件名。</summary>
    public const string PartRows = "PART_Rows";

    private static readonly Duration PulseFallbackDuration = new(TimeSpan.FromMilliseconds(700));

    static ElSkeleton()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(ElSkeleton), new FrameworkPropertyMetadata(typeof(ElSkeleton)));
    }

    /// <summary>是否处于加载中（显示骨架、隐藏真实内容），默认 false。</summary>
    public static readonly DependencyProperty LoadingProperty = DependencyProperty.Register(
        nameof(Loading),
        typeof(bool),
        typeof(ElSkeleton),
        new FrameworkPropertyMetadata(false, OnStateChanged));

    /// <summary>骨架是否带脉动动画，默认 false。</summary>
    public static readonly DependencyProperty AnimatedProperty = DependencyProperty.Register(
        nameof(Animated),
        typeof(bool),
        typeof(ElSkeleton),
        new FrameworkPropertyMetadata(false, OnStateChanged));

    /// <summary>默认骨架在首行之外追加的占位行数，默认 0。</summary>
    public static readonly DependencyProperty RowsProperty = DependencyProperty.Register(
        nameof(Rows),
        typeof(int),
        typeof(ElSkeleton),
        new FrameworkPropertyMetadata(0, OnRowsChanged, CoerceRows));

    /// <summary>默认骨架重复的组数，默认 1（每组 = 首行 + <see cref="Rows"/> 行）。</summary>
    public static readonly DependencyProperty CountProperty = DependencyProperty.Register(
        nameof(Count),
        typeof(int),
        typeof(ElSkeleton),
        new FrameworkPropertyMetadata(1, OnRowsChanged, CoerceCount));

    /// <summary>自定义骨架内容；非 null 时替代默认占位线，默认 null。</summary>
    public static readonly DependencyProperty SkeletonContentProperty = DependencyProperty.Register(
        nameof(SkeletonContent),
        typeof(object),
        typeof(ElSkeleton),
        new FrameworkPropertyMetadata(null, OnStateChanged));

    /// <summary>是否处于加载中（显示骨架、隐藏真实内容），默认 false。</summary>
    public bool Loading
    {
        get => (bool)GetValue(LoadingProperty);
        set => SetValue(LoadingProperty, value);
    }

    /// <summary>骨架是否带脉动动画，默认 false。</summary>
    public bool Animated
    {
        get => (bool)GetValue(AnimatedProperty);
        set => SetValue(AnimatedProperty, value);
    }

    /// <summary>默认骨架在首行之外追加的占位行数，默认 0。</summary>
    public int Rows
    {
        get => (int)GetValue(RowsProperty);
        set => SetValue(RowsProperty, value);
    }

    /// <summary>默认骨架重复的组数，默认 1。</summary>
    public int Count
    {
        get => (int)GetValue(CountProperty);
        set => SetValue(CountProperty, value);
    }

    /// <summary>自定义骨架内容；非 null 时替代默认占位线，默认 null。</summary>
    public object? SkeletonContent
    {
        get => GetValue(SkeletonContentProperty);
        set => SetValue(SkeletonContentProperty, value);
    }

    /// <inheritdoc />
    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        UpdateState();
    }

    private static object CoerceRows(DependencyObject d, object value) => Math.Max(0, (int)value);

    private static object CoerceCount(DependencyObject d, object value) => Math.Max(1, (int)value);

    private static void OnStateChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((ElSkeleton)d).UpdateState();
    }

    private static void OnRowsChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((ElSkeleton)d).UpdateState();
    }

    private void UpdateState()
    {
        var loading = Loading;

        if (GetTemplateChild(PartContent) is ContentPresenter content)
        {
            content.Visibility = loading ? Visibility.Collapsed : Visibility.Visible;
        }

        if (GetTemplateChild(PartSkeleton) is not StackPanel skeleton)
        {
            return;
        }

        skeleton.Visibility = loading ? Visibility.Visible : Visibility.Collapsed;

        var hasCustom = SkeletonContent is not null;
        if (GetTemplateChild(PartPlaceholder) is ContentPresenter placeholder)
        {
            placeholder.Visibility = hasCustom ? Visibility.Visible : Visibility.Collapsed;
        }

        if (GetTemplateChild(PartRows) is ItemsControl rows)
        {
            rows.Visibility = hasCustom ? Visibility.Collapsed : Visibility.Visible;
            if (!hasCustom)
            {
                // 每组 = 1 条首行（first-line）+ Rows 条段落行
                var total = Math.Max(1, Count) * (1 + Math.Max(0, Rows));
                if (rows.Items.Count != total)
                {
                    var items = new int[total];
                    for (var i = 0; i < total; i++)
                    {
                        items[i] = i;
                    }

                    rows.ItemsSource = items;
                }
            }
        }

        UpdateAnimation(skeleton);
    }

    private void UpdateAnimation(FrameworkElement skeleton)
    {
        if (Animated && Loading)
        {
            // 单程时长取组件令牌 ElSkeletonPulseDuration（毫秒），主题可覆盖；AutoReverse 后一个完整循环为 2 倍
            var duration = TryFindResource("ElSkeletonPulseDuration") is double milliseconds && milliseconds > 0
                ? new Duration(TimeSpan.FromMilliseconds(milliseconds))
                : PulseFallbackDuration;
            var animation = new DoubleAnimation(1d, 0.45d, duration)
            {
                AutoReverse = true,
                RepeatBehavior = RepeatBehavior.Forever,
            };
            skeleton.BeginAnimation(OpacityProperty, animation);
        }
        else
        {
            skeleton.BeginAnimation(OpacityProperty, null);
            skeleton.Opacity = 1d;
        }
    }
}
