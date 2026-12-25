using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace ElPlus;

/// <summary>
/// 触底加载行为，对应 Element Plus 的 <c>v-infinite-scroll</c>。
/// 用法：<c>&lt;ScrollViewer el:ElInfiniteScroll.IsEnabled="True" el:ElInfiniteScroll.Command="{Binding LoadMore}"&gt;</c>。
/// <para>
/// 以继承式附加属性实现（WPF 无指令机制）：挂载到 <see cref="FrameworkElement"/>（自身是 <see cref="ScrollViewer"/>
/// 或包含滚动容器）后监听滚动事件，当距底部小于 <see cref="DistanceProperty"/> 时执行一次 <see cref="CommandProperty"/>；
/// 加载中可通过 <see cref="IsLoadingProperty"/> 暂停触发，滚离底部后再次触底会重新触发。
/// </para>
/// </summary>
public static class ElInfiniteScroll
{
    private static readonly ConditionalWeakTable<FrameworkElement, State> States = new();

    /// <summary>是否启用触底加载，默认 false。</summary>
    public static readonly DependencyProperty IsEnabledProperty = DependencyProperty.RegisterAttached(
        "IsEnabled",
        typeof(bool),
        typeof(ElInfiniteScroll),
        new PropertyMetadata(false, OnIsEnabledChanged));

    /// <summary>触发距离（距底部 DIP），默认 100。</summary>
    public static readonly DependencyProperty DistanceProperty = DependencyProperty.RegisterAttached(
        "Distance",
        typeof(double),
        typeof(ElInfiniteScroll),
        new PropertyMetadata(100d));

    /// <summary>触底时执行的命令，默认 null。</summary>
    public static readonly DependencyProperty CommandProperty = DependencyProperty.RegisterAttached(
        "Command",
        typeof(ICommand),
        typeof(ElInfiniteScroll),
        new PropertyMetadata(null));

    /// <summary>传给 <see cref="CommandProperty"/> 的参数，默认 null。</summary>
    public static readonly DependencyProperty CommandParameterProperty = DependencyProperty.RegisterAttached(
        "CommandParameter",
        typeof(object),
        typeof(ElInfiniteScroll),
        new PropertyMetadata(null));

    /// <summary>是否正在加载：为 true 时不触发命令，默认 false。</summary>
    public static readonly DependencyProperty IsLoadingProperty = DependencyProperty.RegisterAttached(
        "IsLoading",
        typeof(bool),
        typeof(ElInfiniteScroll),
        new PropertyMetadata(false));

    /// <summary>读取元素是否启用触底加载。</summary>
    /// <param name="element">目标元素。</param>
    public static bool GetIsEnabled(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (bool)element.GetValue(IsEnabledProperty);
    }

    /// <summary>设置元素是否启用触底加载。</summary>
    /// <param name="element">目标元素。</param>
    /// <param name="value">是否启用。</param>
    public static void SetIsEnabled(DependencyObject element, bool value)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(IsEnabledProperty, value);
    }

    /// <summary>读取触发距离（DIP）。</summary>
    /// <param name="element">目标元素。</param>
    public static double GetDistance(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (double)element.GetValue(DistanceProperty);
    }

    /// <summary>设置触发距离（DIP）。</summary>
    /// <param name="element">目标元素。</param>
    /// <param name="value">距底部多少像素内触发。</param>
    public static void SetDistance(DependencyObject element, double value)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(DistanceProperty, value);
    }

    /// <summary>读取触底命令。</summary>
    /// <param name="element">目标元素。</param>
    public static ICommand? GetCommand(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (ICommand?)element.GetValue(CommandProperty);
    }

    /// <summary>设置触底命令。</summary>
    /// <param name="element">目标元素。</param>
    /// <param name="value">触底时执行的命令。</param>
    public static void SetCommand(DependencyObject element, ICommand? value)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(CommandProperty, value);
    }

    /// <summary>读取命令参数。</summary>
    /// <param name="element">目标元素。</param>
    public static object? GetCommandParameter(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return element.GetValue(CommandParameterProperty);
    }

    /// <summary>设置命令参数。</summary>
    /// <param name="element">目标元素。</param>
    /// <param name="value">传给命令的参数。</param>
    public static void SetCommandParameter(DependencyObject element, object? value)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(CommandParameterProperty, value);
    }

    /// <summary>读取是否正在加载。</summary>
    /// <param name="element">目标元素。</param>
    public static bool GetIsLoading(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (bool)element.GetValue(IsLoadingProperty);
    }

    /// <summary>设置是否正在加载（加载中不触发命令）。</summary>
    /// <param name="element">目标元素。</param>
    /// <param name="value">是否加载中。</param>
    public static void SetIsLoading(DependencyObject element, bool value)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(IsLoadingProperty, value);
    }

    private static void OnIsEnabledChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not FrameworkElement element)
        {
            return;
        }

        if ((bool)e.NewValue)
        {
            element.Loaded += OnElementLoaded;
            element.Unloaded += OnElementUnloaded;
            if (element.IsLoaded)
            {
                Attach(element);
            }
        }
        else
        {
            element.Loaded -= OnElementLoaded;
            element.Unloaded -= OnElementUnloaded;
            Detach(element);
        }
    }

    private static void OnElementLoaded(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement element)
        {
            Attach(element);
        }
    }

    private static void OnElementUnloaded(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement element)
        {
            Detach(element);
        }
    }

    private static void Attach(FrameworkElement element)
    {
        var state = States.GetOrCreateValue(element);
        if (state.ScrollViewer is not null)
        {
            return;
        }

        var scrollViewer = element as ScrollViewer ?? FindScrollViewer(element);
        if (scrollViewer is null)
        {
            return;
        }

        state.ScrollViewer = scrollViewer;
        state.Triggered = false;
        scrollViewer.ScrollChanged += OnScrollChanged;
    }

    private static void Detach(FrameworkElement element)
    {
        if (!States.TryGetValue(element, out var state) || state.ScrollViewer is null)
        {
            return;
        }

        state.ScrollViewer.ScrollChanged -= OnScrollChanged;
        state.ScrollViewer = null;
        state.Triggered = false;
    }

    private static void OnScrollChanged(object sender, ScrollChangedEventArgs e)
    {
        if (sender is not ScrollViewer scrollViewer)
        {
            return;
        }

        var owner = FindOwner(scrollViewer);
        if (owner is null || !States.TryGetValue(owner, out var state))
        {
            return;
        }

        var distance = GetDistance(owner);
        var remaining = scrollViewer.ScrollableHeight - scrollViewer.VerticalOffset;
        if (remaining > distance)
        {
            state.Triggered = false;
            return;
        }

        if (state.Triggered || GetIsLoading(owner))
        {
            return;
        }

        state.Triggered = true;
        var command = GetCommand(owner);
        var parameter = GetCommandParameter(owner);
        if (command is not null && command.CanExecute(parameter))
        {
            command.Execute(parameter);
        }
    }

    private static FrameworkElement? FindOwner(ScrollViewer scrollViewer)
    {
        if (scrollViewer is FrameworkElement self && States.TryGetValue(self, out var selfState) && ReferenceEquals(selfState.ScrollViewer, scrollViewer))
        {
            return self;
        }

        DependencyObject? current = scrollViewer;
        while (current is not null)
        {
            if (current is FrameworkElement element && States.TryGetValue(element, out var state) && ReferenceEquals(state.ScrollViewer, scrollViewer))
            {
                return element;
            }

            current = VisualTreeHelper.GetParent(current) ?? LogicalTreeHelper.GetParent(current);
        }

        return null;
    }

    private static ScrollViewer? FindScrollViewer(DependencyObject root)
    {
        var count = VisualTreeHelper.GetChildrenCount(root);
        for (var i = 0; i < count; i++)
        {
            var child = VisualTreeHelper.GetChild(root, i);
            if (child is ScrollViewer scrollViewer)
            {
                return scrollViewer;
            }

            if (FindScrollViewer(child) is { } nested)
            {
                return nested;
            }
        }

        return null;
    }

    private sealed class State
    {
        public ScrollViewer? ScrollViewer { get; set; }

        public bool Triggered { get; set; }
    }
}
