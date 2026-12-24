using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;

namespace ElPlus;

/// <summary>
/// Element Plus 风格开关。用法：<c>&lt;el:ElSwitch IsChecked="{Binding Enabled}" ActiveText="开" InactiveText="关" /&gt;</c>。
/// <para>
/// 继承 <see cref="ToggleButton"/>：<c>IsChecked</c> 即开关状态（双向绑定默认开启），支持键盘 Space 切换；
/// 对应 Element Plus 的 <c>active-text</c> / <c>inactive-text</c> / <c>active-value</c> / <c>inactive-value</c> /
/// <c>inline-prompt</c> / <c>loading</c> / <c>before-change</c> / <c>width</c> / <c>disabled</c> / <c>size</c>。
/// 颜色切换全部由模板触发器消费令牌完成，不在 C# 中处理；<see cref="FrameworkElement.Width"/> 设置后同步为轨道宽度。
/// </para>
/// </summary>
[TemplatePart(Name = PartTrack, Type = typeof(Border))]
[TemplatePart(Name = PartThumb, Type = typeof(Border))]
[TemplatePart(Name = PartActiveText, Type = typeof(TextBlock))]
[TemplatePart(Name = PartInactiveText, Type = typeof(TextBlock))]
[TemplatePart(Name = PartInlineActiveText, Type = typeof(TextBlock))]
[TemplatePart(Name = PartInlineInactiveText, Type = typeof(TextBlock))]
[TemplatePart(Name = PartLoading, Type = typeof(System.Windows.Shapes.Path))]
[TemplatePart(Name = PartActiveIcon, Type = typeof(System.Windows.Shapes.Path))]
[TemplatePart(Name = PartInactiveIcon, Type = typeof(System.Windows.Shapes.Path))]
public class ElSwitch : ToggleButton, IElFormControl
{
    /// <summary>轨道部件名。</summary>
    public const string PartTrack = "PART_Track";

    /// <summary>滑块部件名。</summary>
    public const string PartThumb = "PART_Thumb";

    /// <summary>外部打开文字部件名。</summary>
    public const string PartActiveText = "PART_ActiveText";

    /// <summary>外部关闭文字部件名。</summary>
    public const string PartInactiveText = "PART_InactiveText";

    /// <summary>轨道内打开文字部件名。</summary>
    public const string PartInlineActiveText = "PART_InlineActiveText";

    /// <summary>轨道内关闭文字部件名。</summary>
    public const string PartInlineInactiveText = "PART_InlineInactiveText";

    /// <summary>加载图标部件名。</summary>
    public const string PartLoading = "PART_Loading";

    /// <summary>打开状态图标部件名。</summary>
    public const string PartActiveIcon = "PART_ActiveIcon";

    /// <summary>关闭状态图标部件名。</summary>
    public const string PartInactiveIcon = "PART_InactiveIcon";

    private Border? _track;
    private bool _initialCaptured;
    private bool? _initialChecked;
    private object? _initialValue;
    private bool _syncing;

    static ElSwitch()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(ElSwitch), new FrameworkPropertyMetadata(typeof(ElSwitch)));
        ToggleButton.IsCheckedProperty.OverrideMetadata(
            typeof(ElSwitch),
            new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnCheckedChanged));
        WidthProperty.OverrideMetadata(
            typeof(ElSwitch),
            new FrameworkPropertyMetadata(double.NaN, FrameworkPropertyMetadataOptions.AffectsMeasure, OnWidthChanged));
    }

    /// <summary>打开状态对应的值，默认 true。</summary>
    public static readonly DependencyProperty ActiveValueProperty = DependencyProperty.Register(
        nameof(ActiveValue),
        typeof(object),
        typeof(ElSwitch),
        new FrameworkPropertyMetadata(true, OnValueMappingChanged));

    /// <summary>关闭状态对应的值，默认 false。</summary>
    public static readonly DependencyProperty InactiveValueProperty = DependencyProperty.Register(
        nameof(InactiveValue),
        typeof(object),
        typeof(ElSwitch),
        new FrameworkPropertyMetadata(false, OnValueMappingChanged));

    /// <summary>开关当前值（双向绑定默认开启），随 <see cref="ActiveValue"/> / <see cref="InactiveValue"/> 映射，默认 false。</summary>
    public static readonly DependencyProperty ValueProperty = DependencyProperty.Register(
        nameof(Value),
        typeof(object),
        typeof(ElSwitch),
        new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnValueChanged));

    /// <summary>是否把打开 / 关闭文字显示在轨道内部，默认 false。</summary>
    public static readonly DependencyProperty InlinePromptProperty = DependencyProperty.Register(
        nameof(InlinePrompt),
        typeof(bool),
        typeof(ElSwitch),
        new FrameworkPropertyMetadata(false));

    /// <summary>是否处于加载态（禁止切换并显示加载图标），默认 false。</summary>
    public static readonly DependencyProperty LoadingProperty = DependencyProperty.Register(
        nameof(Loading),
        typeof(bool),
        typeof(ElSwitch),
        new FrameworkPropertyMetadata(false));

    /// <summary>切换前询问委托（参数为目标是否打开，返回 true 才允许切换），默认 null。</summary>
    public static readonly DependencyProperty BeforeChangeProperty = DependencyProperty.Register(
        nameof(BeforeChange),
        typeof(Func<bool, Task<bool>>),
        typeof(ElSwitch),
        new FrameworkPropertyMetadata(null));

    /// <summary>打开状态对应的值，默认 true。</summary>
    public object? ActiveValue
    {
        get => GetValue(ActiveValueProperty);
        set => SetValue(ActiveValueProperty, value);
    }

    /// <summary>关闭状态对应的值，默认 false。</summary>
    public object? InactiveValue
    {
        get => GetValue(InactiveValueProperty);
        set => SetValue(InactiveValueProperty, value);
    }

    /// <summary>开关当前值，默认 false。</summary>
    public object? Value
    {
        get => GetValue(ValueProperty);
        set => SetValue(ValueProperty, value);
    }

    /// <summary>是否把开关文字显示在轨道内部，默认 false。</summary>
    public bool InlinePrompt
    {
        get => (bool)GetValue(InlinePromptProperty);
        set => SetValue(InlinePromptProperty, value);
    }

    /// <summary>是否处于加载态，默认 false。</summary>
    public bool Loading
    {
        get => (bool)GetValue(LoadingProperty);
        set => SetValue(LoadingProperty, value);
    }

    /// <summary>切换前询问委托，默认 null。</summary>
    public Func<bool, Task<bool>>? BeforeChange
    {
        get => (Func<bool, Task<bool>>?)GetValue(BeforeChangeProperty);
        set => SetValue(BeforeChangeProperty, value);
    }

    /// <summary>打开时的文字，默认 null。</summary>
    public static readonly DependencyProperty ActiveTextProperty = DependencyProperty.Register(
        nameof(ActiveText),
        typeof(string),
        typeof(ElSwitch),
        new FrameworkPropertyMetadata(null));

    /// <summary>关闭时的文字，默认 null。</summary>
    public static readonly DependencyProperty InactiveTextProperty = DependencyProperty.Register(
        nameof(InactiveText),
        typeof(string),
        typeof(ElSwitch),
        new FrameworkPropertyMetadata(null));

    /// <summary>打开状态在轨道内显示的图标几何（通常来自 <see cref="Icons.ElIcons"/>）；null 表示不显示，默认 null。</summary>
    public static readonly DependencyProperty ActiveIconProperty = DependencyProperty.Register(
        nameof(ActiveIcon),
        typeof(Geometry),
        typeof(ElSwitch),
        new FrameworkPropertyMetadata(null));

    /// <summary>关闭状态在轨道内显示的图标几何（通常来自 <see cref="Icons.ElIcons"/>）；null 表示不显示，默认 null。</summary>
    public static readonly DependencyProperty InactiveIconProperty = DependencyProperty.Register(
        nameof(InactiveIcon),
        typeof(Geometry),
        typeof(ElSwitch),
        new FrameworkPropertyMetadata(null));

    /// <summary>控件尺寸；null 表示继承 <see cref="ElSizeScope"/> 作用域，默认 null。</summary>
    public static readonly DependencyProperty SizeProperty = ElSizeScope.AddOwner(typeof(ElSwitch));

    /// <summary>初始化开关并记录初始状态。</summary>
    public ElSwitch()
    {
        Loaded += OnLoaded;
    }

    /// <summary>打开时的文字，默认 null。</summary>
    public string? ActiveText
    {
        get => (string?)GetValue(ActiveTextProperty);
        set => SetValue(ActiveTextProperty, value);
    }

    /// <summary>关闭时的文字，默认 null。</summary>
    public string? InactiveText
    {
        get => (string?)GetValue(InactiveTextProperty);
        set => SetValue(InactiveTextProperty, value);
    }

    /// <summary>打开状态在轨道内显示的图标几何，默认 null（不显示）。</summary>
    public Geometry? ActiveIcon
    {
        get => (Geometry?)GetValue(ActiveIconProperty);
        set => SetValue(ActiveIconProperty, value);
    }

    /// <summary>关闭状态在轨道内显示的图标几何，默认 null（不显示）。</summary>
    public Geometry? InactiveIcon
    {
        get => (Geometry?)GetValue(InactiveIconProperty);
        set => SetValue(InactiveIconProperty, value);
    }

    /// <summary>控件尺寸；null 表示继承 <see cref="ElSizeScope"/> 作用域。</summary>
    public ElSize? Size
    {
        get => ElSizeScope.GetSize(this);
        set => ElSizeScope.SetSize(this, value);
    }

    /// <inheritdoc />
    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        _track = GetTemplateChild(PartTrack) as Border;
        ApplyTrackWidth();
    }

    /// <inheritdoc />
    protected override void OnClick()
    {
        if (Loading || !IsEnabled)
        {
            return;
        }

        var beforeChange = BeforeChange;
        if (beforeChange is null)
        {
            base.OnClick();
            return;
        }

        var target = IsChecked != true;
        Task<bool>? task;
        try
        {
            task = beforeChange(target);
        }
        catch (Exception)
        {
            return;
        }

        if (task is null)
        {
            return;
        }

        if (task.IsCompletedSuccessfully)
        {
            if (task.Result)
            {
                ApplyUserToggle(target);
            }

            return;
        }

        _ = ApplyBeforeChangeAsync(task, target);
    }

    /// <inheritdoc />
    protected override void OnLostKeyboardFocus(KeyboardFocusChangedEventArgs e)
    {
        base.OnLostKeyboardFocus(e);
        if (!IsKeyboardFocusWithin)
        {
            ElValidate.RaiseValidateRequested(this, ElFormTrigger.Blur);
        }
    }

    /// <inheritdoc />
    object? IElFormControl.GetFormValue() => Value;

    /// <inheritdoc />
    void IElFormControl.ResetFormValue()
    {
        if (!_initialCaptured)
        {
            _initialChecked = IsChecked;
            _initialValue = Value;
            _initialCaptured = true;
        }

        _syncing = true;
        try
        {
            IsChecked = _initialChecked;
            Value = _initialValue;
        }
        finally
        {
            _syncing = false;
        }
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        if (!_initialCaptured)
        {
            _initialChecked = IsChecked;
            _initialValue = Value;
            _initialCaptured = true;
        }

        ApplyTrackWidth();
    }

    private static void OnCheckedChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var toggle = (ElSwitch)d;
        if (!toggle._syncing)
        {
            toggle._syncing = true;
            try
            {
                toggle.SetCurrentValue(ValueProperty, toggle.IsChecked == true ? toggle.ActiveValue : toggle.InactiveValue);
            }
            finally
            {
                toggle._syncing = false;
            }
        }

        ElValidate.RaiseValidateRequested(toggle, ElFormTrigger.Change);
    }

    private static void OnValueChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var toggle = (ElSwitch)d;
        if (toggle._syncing)
        {
            return;
        }

        var checkedValue = Equals(toggle.Value, toggle.ActiveValue);
        if (toggle.IsChecked != checkedValue)
        {
            toggle._syncing = true;
            try
            {
                toggle.SetCurrentValue(ToggleButton.IsCheckedProperty, checkedValue);
            }
            finally
            {
                toggle._syncing = false;
            }
        }
    }

    private static void OnValueMappingChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var toggle = (ElSwitch)d;
        if (toggle._syncing)
        {
            return;
        }

        toggle._syncing = true;
        try
        {
            toggle.SetCurrentValue(ValueProperty, toggle.IsChecked == true ? toggle.ActiveValue : toggle.InactiveValue);
        }
        finally
        {
            toggle._syncing = false;
        }
    }

    private static void OnWidthChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
        ((ElSwitch)d).ApplyTrackWidth();

    private async Task ApplyBeforeChangeAsync(Task<bool> task, bool target)
    {
        bool allowed;
        try
        {
            allowed = await task;
        }
        catch (Exception)
        {
            allowed = false;
        }

        if (allowed && IsEnabled && !Loading)
        {
            ApplyUserToggle(target);
        }
    }

    private void ApplyUserToggle(bool target)
    {
        if (IsChecked != target)
        {
            base.OnClick();
        }
    }

    private void ApplyTrackWidth()
    {
        if (_track is null)
        {
            return;
        }

        if (!double.IsNaN(Width) && Width > 0)
        {
            _track.Width = Width;
        }
        else
        {
            _track.ClearValue(FrameworkElement.WidthProperty);
        }
    }
}
