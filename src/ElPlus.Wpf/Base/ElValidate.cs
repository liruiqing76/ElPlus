using System.Windows;
using System.Windows.Media;

namespace ElPlus;

/// <summary>表单校验状态，对应 Element Plus 的 validate-state（success / validating / error）与 warning 扩展。</summary>
public enum ElValidationState
{
    /// <summary>无校验状态（默认边框）。</summary>
    None,

    /// <summary>校验中（主色边框，通常配合加载图标）。</summary>
    Validating,

    /// <summary>校验通过（成功色边框）。</summary>
    Success,

    /// <summary>警告态（警告色边框）。</summary>
    Warning,

    /// <summary>校验失败（危险色边框）。</summary>
    Error,
}

/// <summary>
/// 校验状态附加属性与状态 → 画笔的解析。控件模板通过触发器读取 <see cref="StateProperty"/>，
/// 也可在业务代码里直接调用 <see cref="GetBorderBrush"/> / <see cref="GetLightBrush"/> 绘制自定义反馈。
/// <para>
/// <see cref="StateProperty"/> 注册为继承属性：在 <see cref="ElFormItem"/> 上设置后，其子树内的输入控件自动继承，
/// 输入控件模板用触发器（<c>Property="el:ElValidate.State"</c>）切换边框与提示色，不在 C# 里解析颜色。
/// </para>
/// </summary>
public static class ElValidate
{
    /// <summary>校验状态附加属性（向下继承），默认 <see cref="ElValidationState.None"/>。</summary>
    public static readonly DependencyProperty StateProperty = DependencyProperty.RegisterAttached(
        "State",
        typeof(ElValidationState),
        typeof(ElValidate),
        new FrameworkPropertyMetadata(ElValidationState.None, FrameworkPropertyMetadataOptions.Inherits));

    /// <summary>
    /// 校验触发请求路由事件（冒泡）。输入类控件在失焦 / 值变化时抛出，
    /// 最近的 <see cref="ElFormItem"/> 捕获后按规则校验。
    /// </summary>
    public static readonly RoutedEvent ValidateRequestedEvent = EventManager.RegisterRoutedEvent(
        "ElValidateRequested",
        RoutingStrategy.Bubble,
        typeof(EventHandler<ElValidateRequestedEventArgs>),
        typeof(UIElement));

    /// <summary>读取 <see cref="StateProperty"/> 附加属性（含从父级继承的值）。</summary>
    /// <param name="element">要读取的元素。</param>
    /// <returns>当前校验状态，未设置时为 <see cref="ElValidationState.None"/>。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="element"/> 为 <c>null</c>。</exception>
    public static ElValidationState GetState(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (ElValidationState)element.GetValue(StateProperty);
    }

    /// <summary>设置 <see cref="StateProperty"/> 附加属性；设为 <see cref="ElValidationState.None"/> 即清除校验态样式。</summary>
    /// <param name="element">要设置的元素。</param>
    /// <param name="value">校验状态。</param>
    /// <exception cref="ArgumentNullException"><paramref name="element"/> 为 <c>null</c>。</exception>
    public static void SetState(DependencyObject element, ElValidationState value)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(StateProperty, value);
    }

    /// <summary>在 <paramref name="element"/> 上发起一次校验请求（冒泡到最近的 <see cref="ElFormItem"/>）。</summary>
    /// <param name="element">触发校验的元素，通常为输入控件自身。</param>
    /// <param name="trigger">触发时机（Blur / Change）；Submit 由表单主动调用，不通过该事件。</param>
    /// <exception cref="ArgumentNullException"><paramref name="element"/> 为 null。</exception>
    public static void RaiseValidateRequested(UIElement element, ElFormTrigger trigger)
    {
        ArgumentNullException.ThrowIfNull(element);
        if (trigger == ElFormTrigger.Submit || trigger == ElFormTrigger.All)
        {
            return;
        }

        element.RaiseEvent(new ElValidateRequestedEventArgs(ValidateRequestedEvent, element)
        {
            Trigger = trigger,
        });
    }

    /// <summary>状态对应的边框色画笔（None → 默认边框色）。返回的是主题中已冻结的共享画刷，切换主题后需重新调用。</summary>
    public static Brush GetBorderBrush(ElValidationState state) => Resolve(state switch
    {
        ElValidationState.Success => "ElBrushSuccess",
        ElValidationState.Warning => "ElBrushWarning",
        ElValidationState.Error => "ElBrushDanger",
        ElValidationState.Validating => "ElBrushPrimary",
        _ => "ElBrushBorder",
    });

    /// <summary>状态对应的浅色底画笔（light-9 色阶，用于校验提示条底色）。</summary>
    public static Brush GetLightBrush(ElValidationState state) => Resolve(state switch
    {
        ElValidationState.Success => "ElBrushSuccessLight9",
        ElValidationState.Warning => "ElBrushWarningLight9",
        ElValidationState.Error => "ElBrushDangerLight9",
        ElValidationState.Validating => "ElBrushPrimaryLight9",
        _ => "ElBrushFillLighter",
    });

    /// <summary>状态对应的主色画笔（用于图标 / 文字）。</summary>
    public static Brush GetAccentBrush(ElValidationState state) => Resolve(state switch
    {
        ElValidationState.Success => "ElBrushSuccess",
        ElValidationState.Warning => "ElBrushWarning",
        ElValidationState.Error => "ElBrushDanger",
        ElValidationState.Validating => "ElBrushPrimary",
        _ => "ElBrushTextRegular",
    });

    // 语义透明回退：资源缺失时返回透明，不引入任何主题颜色（守卫对 Brushes.Transparent 显式放行）
    private static readonly Brush TransparentFallback = Brushes.Transparent;

    private static Brush Resolve(string key)
    {
        var resources = Application.Current?.TryFindResource(key);
        if (resources is Brush brush)
        {
            return brush;
        }

        return TransparentFallback;
    }
}
