using System.Runtime.CompilerServices;
using System.Windows;

namespace ElPlus;

/// <summary>
/// 尺寸作用域：在任意元素上设置 <c>el:ElSizeScope.Size</c>，其可视 / 逻辑子树内的 ElPlus 控件通过属性继承自动取到该尺寸。
/// <para>
/// 控件自身也暴露 <c>Size</c> 属性，它由 <see cref="AddOwner(Type)"/> 复用了同一个依赖属性：
/// 在控件上设置 <c>Size</c> 等价于设置本层的 <see cref="SizeProperty"/>（覆盖祖先作用域），清除后重新继承祖先。
/// </para>
/// <para>
/// 三档尺寸在模板里的消费方式：样式默认值使用 <c>*Default</c> 令牌，<c>Size=Small</c> / <c>Size=Large</c>
/// 通过样式触发器切换到同后缀的组件令牌（如 <c>ElButtonHeightSmall</c> / <c>ElButtonHeightLarge</c>）。
/// </para>
/// <para>
/// 用法：<c>&lt;StackPanel el:ElSizeScope.Size="Small"&gt; ... &lt;/StackPanel&gt;</c>；
/// 全局默认值可通过 <see cref="Default"/>（<see cref="ElConfig.DefaultSize"/>）设置，库会把它下发到已打开窗口的根节点。
/// </para>
/// </summary>
public static class ElSizeScope
{
    private static readonly ConditionalWeakTable<Window, AutoWindowSize> AutoApplied = new();

    static ElSizeScope()
    {
        // 全局默认尺寸不是继承属性的一部分，这里在窗口加载时把 ElConfig.DefaultSize 写到窗口根，供整棵子树继承
        EventManager.RegisterClassHandler(
            typeof(Window),
            FrameworkElement.LoadedEvent,
            new RoutedEventHandler(OnWindowLoaded));
    }

    /// <summary>全局兜底尺寸：整棵树都没有设置尺寸时使用，默认 <see cref="ElSize.Default"/>；实际存储在 <see cref="ElConfig.DefaultSize"/>。</summary>
    public static ElSize Default
    {
        get => ElConfig.DefaultSize;
        set => ElConfig.DefaultSize = value;
    }

    /// <summary>尺寸附加属性，沿可视树向下继承（Inherits）。</summary>
    public static readonly DependencyProperty SizeProperty = DependencyProperty.RegisterAttached(
        "Size",
        typeof(ElSize?),
        typeof(ElSizeScope),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.Inherits));

    /// <summary>
    /// 为控件类型登记 <c>Size</c> 依赖属性：返回的标识符与 <see cref="SizeProperty"/> 是同一个依赖属性，
    /// 因此控件上的 <c>Size</c> 与祖先作用域共享继承规则。控件类里通常写成：
    /// <c>public static readonly DependencyProperty SizeProperty = ElSizeScope.AddOwner(typeof(ElButton));</c>
    /// </summary>
    /// <param name="ownerType">要暴露 <c>Size</c> 属性的控件类型。</param>
    /// <returns>与 <see cref="SizeProperty"/> 相同的依赖属性标识符。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="ownerType"/> 为 null。</exception>
    public static DependencyProperty AddOwner(Type ownerType)
    {
        ArgumentNullException.ThrowIfNull(ownerType);
        return SizeProperty.AddOwner(ownerType);
    }

    /// <summary>
    /// 带变更回调的 <see cref="AddOwner(Type)"/>：尺寸档位在本层或祖先作用域变化时回调，
    /// 用于「尺寸不全由样式触发器消费」的控件（如 <c>ElIcon</c> 需要在代码里按档位换算字形边长）。
    /// 保持 <c>Inherits</c> 继承语义不变。
    /// </summary>
    /// <param name="ownerType">要暴露 <c>Size</c> 属性的控件类型。</param>
    /// <param name="onChanged">尺寸变化回调，可为 null。</param>
    /// <returns>与 <see cref="SizeProperty"/> 相同的依赖属性标识符。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="ownerType"/> 为 null。</exception>
    public static DependencyProperty AddOwner(Type ownerType, PropertyChangedCallback? onChanged)
    {
        ArgumentNullException.ThrowIfNull(ownerType);
        var metadata = new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.Inherits, onChanged);
        return SizeProperty.AddOwner(ownerType, metadata);
    }

    /// <summary>
    /// 为「无模板、自绘布局」的控件（如 <c>ElSpace : Panel</c>）登记 <c>Size</c> 属性：
    /// 在保持 <c>Inherits</c> 继承语义的同时附加 <c>AffectsMeasure</c>，使尺寸档位变化时父面板自动重新测量。
    /// 有模板的常规控件请用 <see cref="AddOwner(Type)"/>（尺寸由样式触发器切令牌，与布局失效无关）。
    /// </summary>
    /// <param name="ownerType">要暴露 <c>Size</c> 属性的控件类型。</param>
    /// <param name="affectsMeasure">为 true 时尺寸变化自动触发测量失效。</param>
    /// <returns>与 <see cref="SizeProperty"/> 相同的依赖属性标识符。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="ownerType"/> 为 null。</exception>
    public static DependencyProperty AddOwner(Type ownerType, bool affectsMeasure)
    {
        ArgumentNullException.ThrowIfNull(ownerType);
        if (!affectsMeasure)
        {
            return AddOwner(ownerType);
        }

        var metadata = new FrameworkPropertyMetadata(
            null,
            FrameworkPropertyMetadataOptions.Inherits | FrameworkPropertyMetadataOptions.AffectsMeasure);
        return SizeProperty.AddOwner(ownerType, metadata);
    }

    /// <summary>读取当前元素上直接设置或继承自祖先的尺寸（都没有时返回 null，不代表最终生效值）。</summary>
    public static ElSize? GetSize(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (ElSize?)element.GetValue(SizeProperty);
    }

    /// <summary>在元素上设置尺寸；传 null 等价于 <see cref="ClearSize"/>，清除本层设置后子级重新继承上级。</summary>
    public static void SetSize(DependencyObject element, ElSize? value)
    {
        ArgumentNullException.ThrowIfNull(element);
        if (value is null)
        {
            element.ClearValue(SizeProperty);
        }
        else
        {
            element.SetValue(SizeProperty, value);
        }
    }

    /// <summary>清除元素上的本层尺寸设置，使其重新继承上级作用域的尺寸。</summary>
    public static void ClearSize(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.ClearValue(SizeProperty);
    }

    /// <summary>取元素最终生效的尺寸：本层 / 继承自祖先，都没有则回退到 <see cref="Default"/>。</summary>
    public static ElSize GetEffectiveSize(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return GetSize(element) ?? ElConfig.DefaultSize;
    }

    /// <summary>全局默认尺寸变化时刷新所有已打开窗口的根作用域（由 <see cref="ElConfig.DefaultSize"/> 调用）。</summary>
    internal static void OnGlobalDefaultChanged()
    {
        if (Application.Current is not { } app || app.Windows.Count == 0)
        {
            return;
        }

        var fallback = ElConfig.DefaultSize;
        foreach (var window in app.Windows.OfType<Window>().ToArray())
        {
            ApplyToWindow(window, fallback);
        }
    }

    private static void OnWindowLoaded(object sender, RoutedEventArgs e)
    {
        if (sender is Window window)
        {
            ApplyToWindow(window, ElConfig.DefaultSize);
        }
    }

    /// <summary>
    /// 把全局默认尺寸写到窗口根：只覆盖「未设置」或「此前由本机制写入」的窗口；
    /// 用户显式给窗口设置过 Size 时不再接管。
    /// </summary>
    private static void ApplyToWindow(Window window, ElSize fallback)
    {
        var hasState = AutoApplied.TryGetValue(window, out var state);
        var current = GetSize(window);

        if (hasState && state!.Applied && !Equals(current, state.Value))
        {
            // 窗口上的 Size 被外部改过：放手，不再覆盖用户设置
            AutoApplied.Remove(window);
            state.Applied = false;
        }

        if (fallback == ElSize.Default)
        {
            if (hasState && state!.Applied)
            {
                window.ClearValue(SizeProperty);
                AutoApplied.Remove(window);
            }

            return;
        }

        if (current is null || (hasState && state!.Applied))
        {
            window.SetValue(SizeProperty, fallback);
            var next = state ?? new AutoWindowSize();
            next.Value = fallback;
            next.Applied = true;
            AutoApplied.AddOrUpdate(window, next);
        }
    }

    private sealed class AutoWindowSize
    {
        public ElSize Value { get; set; }

        public bool Applied { get; set; }
    }
}
