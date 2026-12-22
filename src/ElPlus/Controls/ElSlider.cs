using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;

namespace ElPlus;

/// <summary>
/// Element Plus 风格滑块。用法：<c>&lt;el:ElSlider Value="{Binding Volume}" Min="0" Max="100" /&gt;</c>。
/// <para>
/// 对应 Element Plus 的 <c>model-value</c> / <c>min</c> / <c>max</c> / <c>step</c> / <c>disabled</c> / <c>size</c>；
/// 支持拖动滑块、点击轨道定位，以及键盘 Left / Right / Up / Down / PageUp / PageDown / Home / End 调整。
/// 轨道与滑块的视觉全部由模板令牌驱动，状态不写进 C#。
/// </para>
/// </summary>
[TemplatePart(Name = PartRoot, Type = typeof(FrameworkElement))]
[TemplatePart(Name = PartTrack, Type = typeof(FrameworkElement))]
[TemplatePart(Name = PartFill, Type = typeof(FrameworkElement))]
[TemplatePart(Name = PartThumb, Type = typeof(Thumb))]
public class ElSlider : Control, IElFormControl
{
    /// <summary>模板根元素部件名（负责鼠标定位与尺寸监听）。</summary>
    public const string PartRoot = "PART_Root";

    /// <summary>轨道背景部件名。</summary>
    public const string PartTrack = "PART_Track";

    /// <summary>已填充轨道部件名。</summary>
    public const string PartFill = "PART_Fill";

    /// <summary>滑块部件名。</summary>
    public const string PartThumb = "PART_Thumb";

    private FrameworkElement? _root;
    private FrameworkElement? _fill;
    private Thumb? _thumb;
    private bool _normalizing;
    private bool _initialCaptured;
    private double _initialValue;

    static ElSlider()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(ElSlider), new FrameworkPropertyMetadata(typeof(ElSlider)));
    }

    /// <summary>初始化滑块并记录初始值。</summary>
    public ElSlider()
    {
        Loaded += OnLoaded;
    }

    /// <summary>当前值（双向绑定默认开启），默认 0。</summary>
    public static readonly DependencyProperty ValueProperty = DependencyProperty.Register(
        nameof(Value),
        typeof(double),
        typeof(ElSlider),
        new FrameworkPropertyMetadata(0d, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnValueChanged));

    /// <summary>最小值，默认 0。</summary>
    public static readonly DependencyProperty MinProperty = DependencyProperty.Register(
        nameof(Min),
        typeof(double),
        typeof(ElSlider),
        new FrameworkPropertyMetadata(0d, OnRangeChanged));

    /// <summary>最大值，默认 100。</summary>
    public static readonly DependencyProperty MaxProperty = DependencyProperty.Register(
        nameof(Max),
        typeof(double),
        typeof(ElSlider),
        new FrameworkPropertyMetadata(100d, OnRangeChanged));

    /// <summary>步进值，默认 1（必须大于 0）。</summary>
    public static readonly DependencyProperty StepProperty = DependencyProperty.Register(
        nameof(Step),
        typeof(double),
        typeof(ElSlider),
        new FrameworkPropertyMetadata(1d, OnRangeChanged), IsValidStep);

    /// <summary>控件尺寸；null 表示继承 <see cref="ElSizeScope"/> 作用域，默认 null。</summary>
    public static readonly DependencyProperty SizeProperty = ElSizeScope.AddOwner(typeof(ElSlider));

    /// <summary>当前值，默认 0。</summary>
    public double Value
    {
        get => (double)GetValue(ValueProperty);
        set => SetValue(ValueProperty, value);
    }

    /// <summary>最小值，默认 0。</summary>
    public double Min
    {
        get => (double)GetValue(MinProperty);
        set => SetValue(MinProperty, value);
    }

    /// <summary>最大值，默认 100。</summary>
    public double Max
    {
        get => (double)GetValue(MaxProperty);
        set => SetValue(MaxProperty, value);
    }

    /// <summary>步进值，默认 1。</summary>
    public double Step
    {
        get => (double)GetValue(StepProperty);
        set => SetValue(StepProperty, value);
    }

    /// <summary>控件尺寸；null 表示继承 <see cref="ElSizeScope"/> 作用域。</summary>
    public ElSize? Size
    {
        get => ElSizeScope.GetSize(this);
        set => ElSizeScope.SetSize(this, value);
    }

    /// <summary>值变化时触发。</summary>
    public event EventHandler? ValueChanged;

    /// <inheritdoc />
    public override void OnApplyTemplate()
    {
        DetachParts();

        base.OnApplyTemplate();

        _root = GetTemplateChild(PartRoot) as FrameworkElement;
        _fill = GetTemplateChild(PartFill) as FrameworkElement;
        _thumb = GetTemplateChild(PartThumb) as Thumb;

        if (_root is not null)
        {
            _root.SizeChanged += OnRootSizeChanged;
            _root.MouseLeftButtonDown += OnRootMouseLeftButtonDown;
        }

        if (_thumb is not null)
        {
            _thumb.DragDelta += OnThumbDragDelta;
            _thumb.DragCompleted += OnThumbDragCompleted;
        }

        UpdateVisuals();
    }

    /// <inheritdoc />
    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.Handled || !IsEnabled)
        {
            return;
        }

        double? next = e.Key switch
        {
            Key.Left or Key.Down => Value - Step,
            Key.Right or Key.Up => Value + Step,
            Key.PageDown => Value - Step * 10,
            Key.PageUp => Value + Step * 10,
            Key.Home => Min,
            Key.End => Max,
            _ => null,
        };

        if (next is null)
        {
            return;
        }

        SetValueFromUser(next.Value);
        e.Handled = true;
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
            _initialValue = Value;
            _initialCaptured = true;
        }

        Value = _initialValue;
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        if (!_initialCaptured)
        {
            _initialValue = Value;
            _initialCaptured = true;
        }

        UpdateVisuals();
    }

    private void DetachParts()
    {
        if (_root is not null)
        {
            _root.SizeChanged -= OnRootSizeChanged;
            _root.MouseLeftButtonDown -= OnRootMouseLeftButtonDown;
        }

        if (_thumb is not null)
        {
            _thumb.DragDelta -= OnThumbDragDelta;
            _thumb.DragCompleted -= OnThumbDragCompleted;
        }
    }

    private static void OnValueChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var slider = (ElSlider)d;
        if (!slider._normalizing)
        {
            var normalized = slider.Normalize(slider.Value);
            if (!normalized.Equals(slider.Value))
            {
                slider._normalizing = true;
                try
                {
                    slider.SetCurrentValue(ValueProperty, normalized);
                }
                finally
                {
                    slider._normalizing = false;
                }

                return;
            }
        }

        slider.UpdateVisuals();
        slider.ValueChanged?.Invoke(slider, EventArgs.Empty);
    }

    private static void OnRangeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var slider = (ElSlider)d;
        if (!slider._normalizing)
        {
            var normalized = slider.Normalize(slider.Value);
            if (!normalized.Equals(slider.Value))
            {
                slider.Value = normalized;
            }
        }

        slider.UpdateVisuals();
    }

    private static bool IsValidStep(object value) => value is double step && step > 0 && !double.IsNaN(step) && !double.IsInfinity(step);

    private void OnRootSizeChanged(object sender, SizeChangedEventArgs e) => UpdateVisuals();

    private void OnRootMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (!IsEnabled || _root is null)
        {
            return;
        }

        var point = e.GetPosition(_root);
        var width = _root.ActualWidth;
        if (width <= 0)
        {
            return;
        }

        var ratio = Math.Clamp(point.X / width, 0d, 1d);
        var raw = Min + ratio * (Max - Min);
        SetValueFromUser(raw);
        Focus();
        e.Handled = true;
    }

    private void OnThumbDragDelta(object sender, DragDeltaEventArgs e)
    {
        if (!IsEnabled || _root is null)
        {
            return;
        }

        var range = Max - Min;
        var travel = TravelWidth();
        if (range <= 0 || travel <= 0)
        {
            return;
        }

        var delta = e.HorizontalChange / travel * range;
        SetValueCore(Value + delta, false);
    }

    private void OnThumbDragCompleted(object sender, DragCompletedEventArgs e)
    {
        ElValidate.RaiseValidateRequested(this, ElFormTrigger.Change);
    }

    private void SetValueFromUser(double raw)
    {
        SetValueCore(raw, true);
    }

    private void SetValueCore(double raw, bool notify)
    {
        var normalized = Normalize(raw);
        if (!normalized.Equals(Value))
        {
            Value = normalized;
        }

        if (notify)
        {
            ElValidate.RaiseValidateRequested(this, ElFormTrigger.Change);
        }
    }

    private double Normalize(double value)
    {
        var min = Math.Min(Min, Max);
        var max = Math.Max(Min, Max);
        if (double.IsNaN(value))
        {
            return min;
        }

        value = Math.Clamp(value, min, max);
        var step = Step > 0 ? Step : 1d;
        value = min + Math.Round((value - min) / step, MidpointRounding.AwayFromZero) * step;
        return Math.Round(Math.Clamp(value, min, max), 10);
    }

    private void UpdateVisuals()
    {
        if (_root is null)
        {
            return;
        }

        var width = _root.ActualWidth;
        var range = Max - Min;
        var ratio = range > 0 ? Math.Clamp((Value - Min) / range, 0d, 1d) : 0d;

        if (_fill is not null)
        {
            _fill.Width = width * ratio;
        }

        if (_thumb is not null)
        {
            var thumbWidth = _thumb.ActualWidth > 0 ? _thumb.ActualWidth : _thumb.Width;
            if (double.IsNaN(thumbWidth) || thumbWidth <= 0)
            {
                thumbWidth = 18;
            }

            var travel = Math.Max(0, width - thumbWidth);
            _thumb.Margin = new Thickness(travel * ratio, 0, 0, 0);
        }
    }

    private double TravelWidth()
    {
        if (_root is null)
        {
            return 0;
        }

        var thumbWidth = _thumb is not null && _thumb.ActualWidth > 0 ? _thumb.ActualWidth : 18;
        return Math.Max(0, _root.ActualWidth - thumbWidth);
    }
}
