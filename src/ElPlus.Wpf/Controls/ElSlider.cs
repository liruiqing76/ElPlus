using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;

namespace ElPlus;

/// <summary>
/// Element Plus 风格滑块。用法：<c>&lt;el:ElSlider Value="{Binding Volume}" Min="0" Max="100" /&gt;</c>。
/// <para>
/// 对应 Element Plus 的 <c>model-value</c> / <c>min</c> / <c>max</c> / <c>step</c> / <c>step-strictly</c> /
/// <c>range</c> / <c>vertical</c> / <c>marks</c> / <c>show-stops</c> / <c>show-tooltip</c> / <c>format-tooltip</c> /
/// <c>show-input</c> / <c>disabled</c> / <c>size</c>；支持拖动滑块、点击轨道定位，以及键盘方向键调整。
/// 轨道与滑块的视觉全部由模板令牌驱动，状态不写进 C#。范围模式以 <see cref="Value"/> 与 <see cref="EndValue"/> 表示起止值。
/// </para>
/// </summary>
[TemplatePart(Name = PartRoot, Type = typeof(FrameworkElement))]
[TemplatePart(Name = PartTrack, Type = typeof(FrameworkElement))]
[TemplatePart(Name = PartFill, Type = typeof(FrameworkElement))]
[TemplatePart(Name = PartThumb, Type = typeof(Thumb))]
[TemplatePart(Name = PartThumbEnd, Type = typeof(Thumb))]
[TemplatePart(Name = PartTooltip, Type = typeof(FrameworkElement))]
[TemplatePart(Name = PartInput, Type = typeof(TextBox))]
[TemplatePart(Name = PartEndInput, Type = typeof(TextBox))]
[TemplatePart(Name = PartMarks, Type = typeof(ItemsControl))]
[TemplatePart(Name = PartStops, Type = typeof(ItemsControl))]
public class ElSlider : Control, IElFormControl
{
    /// <summary>模板根元素部件名（负责鼠标定位与尺寸监听）。</summary>
    public const string PartRoot = "PART_Root";

    /// <summary>轨道背景部件名。</summary>
    public const string PartTrack = "PART_Track";

    /// <summary>已填充轨道部件名。</summary>
    public const string PartFill = "PART_Fill";

    /// <summary>起始滑块（单向时为唯一滑块）部件名。</summary>
    public const string PartThumb = "PART_Thumb";

    /// <summary>范围模式结束滑块部件名。</summary>
    public const string PartThumbEnd = "PART_ThumbEnd";

    /// <summary>悬浮提示部件名。</summary>
    public const string PartTooltip = "PART_Tooltip";

    /// <summary>起始数值输入框部件名。</summary>
    public const string PartInput = "PART_Input";

    /// <summary>结束数值输入框部件名。</summary>
    public const string PartEndInput = "PART_EndInput";

    /// <summary>刻度标记承载部件名。</summary>
    public const string PartMarks = "PART_Marks";

    /// <summary>停靠点承载部件名。</summary>
    public const string PartStops = "PART_Stops";

    private static readonly DependencyPropertyKey TooltipTextPropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(TooltipText),
        typeof(string),
        typeof(ElSlider),
        new FrameworkPropertyMetadata(string.Empty));

    private FrameworkElement? _root;
    private FrameworkElement? _track;
    private FrameworkElement? _fill;
    private Thumb? _thumb;
    private Thumb? _thumbEnd;
    private FrameworkElement? _tooltip;
    private TextBox? _input;
    private TextBox? _endInput;
    private ItemsControl? _marksControl;
    private ItemsControl? _stopsControl;
    private readonly ObservableCollection<SliderMarkView> _markViews = new();
    private readonly ObservableCollection<SliderStopView> _stopViews = new();
    private bool _normalizing;
    private bool _syncingInputs;
    private bool _initialCaptured;
    private double _initialValue;
    private double _initialEndValue;
    private int _activeThumb;

    static ElSlider()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(ElSlider), new FrameworkPropertyMetadata(typeof(ElSlider)));
    }

    /// <summary>初始化滑块并记录初始值。</summary>
    public ElSlider()
    {
        Loaded += OnLoaded;
        Marks.CollectionChanged += OnMarksChanged;
    }

    /// <summary>当前值（单向时为唯一值，范围模式为起始值；双向绑定默认开启），默认 0。</summary>
    public static readonly DependencyProperty ValueProperty = DependencyProperty.Register(
        nameof(Value),
        typeof(double),
        typeof(ElSlider),
        new FrameworkPropertyMetadata(0d, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnValueChanged));

    /// <summary>范围模式的结束值（双向绑定默认开启），默认 0。</summary>
    public static readonly DependencyProperty EndValueProperty = DependencyProperty.Register(
        nameof(EndValue),
        typeof(double),
        typeof(ElSlider),
        new FrameworkPropertyMetadata(0d, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnEndValueChanged));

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

    /// <summary>是否为范围选择模式（双滑块），默认 false。</summary>
    public static readonly DependencyProperty RangeProperty = DependencyProperty.Register(
        nameof(Range),
        typeof(bool),
        typeof(ElSlider),
        new FrameworkPropertyMetadata(false, OnRangeModeChanged));

    /// <summary>是否为纵向滑块，默认 false。</summary>
    public static readonly DependencyProperty VerticalProperty = DependencyProperty.Register(
        nameof(Vertical),
        typeof(bool),
        typeof(ElSlider),
        new FrameworkPropertyMetadata(false, OnVisualOptionChanged));

    /// <summary>是否显示停靠点（步进刻度点），默认 false。</summary>
    public static readonly DependencyProperty ShowStopsProperty = DependencyProperty.Register(
        nameof(ShowStops),
        typeof(bool),
        typeof(ElSlider),
        new FrameworkPropertyMetadata(false, OnVisualOptionChanged));

    /// <summary>是否显示悬浮提示，默认 true。</summary>
    public static readonly DependencyProperty ShowTooltipProperty = DependencyProperty.Register(
        nameof(ShowTooltip),
        typeof(bool),
        typeof(ElSlider),
        new FrameworkPropertyMetadata(true, OnVisualOptionChanged));

    /// <summary>提示文本格式化委托（参数为当前值，返回提示文本），默认 null。</summary>
    public static readonly DependencyProperty FormatTooltipProperty = DependencyProperty.Register(
        nameof(FormatTooltip),
        typeof(Func<double, string>),
        typeof(ElSlider),
        new FrameworkPropertyMetadata(null, OnVisualOptionChanged));

    /// <summary>是否严格按步进吸附（默认 false；WPF 实现始终保持步进吸附以兼容既有行为）。</summary>
    public static readonly DependencyProperty StepStrictlyProperty = DependencyProperty.Register(
        nameof(StepStrictly),
        typeof(bool),
        typeof(ElSlider),
        new FrameworkPropertyMetadata(false));

    /// <summary>是否在滑块旁显示数值输入框，默认 false。</summary>
    public static readonly DependencyProperty ShowInputProperty = DependencyProperty.Register(
        nameof(ShowInput),
        typeof(bool),
        typeof(ElSlider),
        new FrameworkPropertyMetadata(false, OnVisualOptionChanged));

    /// <summary>控件尺寸；null 表示继承 <see cref="ElSizeScope"/> 作用域，默认 null。</summary>
    public static readonly DependencyProperty SizeProperty = ElSizeScope.AddOwner(typeof(ElSlider));

    /// <summary>悬浮提示文本（只读），由 <see cref="FormatTooltip"/> 或数值格式化得到。</summary>
    public static readonly DependencyProperty TooltipTextProperty = TooltipTextPropertyKey.DependencyProperty;

    /// <summary>刻度标记集合，坐标由控件按 Min / Max 换算。</summary>
    public ObservableCollection<ElSliderMark> Marks { get; } = new();

    /// <summary>当前值（单向时为唯一值，范围模式为起始值），默认 0。</summary>
    public double Value
    {
        get => (double)GetValue(ValueProperty);
        set => SetValue(ValueProperty, value);
    }

    /// <summary>范围模式结束值，默认 0。</summary>
    public double EndValue
    {
        get => (double)GetValue(EndValueProperty);
        set => SetValue(EndValueProperty, value);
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

    /// <summary>是否为范围选择模式，默认 false。</summary>
    public bool Range
    {
        get => (bool)GetValue(RangeProperty);
        set => SetValue(RangeProperty, value);
    }

    /// <summary>是否为纵向滑块，默认 false。</summary>
    public bool Vertical
    {
        get => (bool)GetValue(VerticalProperty);
        set => SetValue(VerticalProperty, value);
    }

    /// <summary>是否显示停靠点，默认 false。</summary>
    public bool ShowStops
    {
        get => (bool)GetValue(ShowStopsProperty);
        set => SetValue(ShowStopsProperty, value);
    }

    /// <summary>是否显示悬浮提示，默认 true。</summary>
    public bool ShowTooltip
    {
        get => (bool)GetValue(ShowTooltipProperty);
        set => SetValue(ShowTooltipProperty, value);
    }

    /// <summary>提示文本格式化委托，默认 null。</summary>
    public Func<double, string>? FormatTooltip
    {
        get => (Func<double, string>?)GetValue(FormatTooltipProperty);
        set => SetValue(FormatTooltipProperty, value);
    }

    /// <summary>是否严格按步进吸附，默认 false。</summary>
    public bool StepStrictly
    {
        get => (bool)GetValue(StepStrictlyProperty);
        set => SetValue(StepStrictlyProperty, value);
    }

    /// <summary>是否显示数值输入框，默认 false。</summary>
    public bool ShowInput
    {
        get => (bool)GetValue(ShowInputProperty);
        set => SetValue(ShowInputProperty, value);
    }

    /// <summary>控件尺寸；null 表示继承 <see cref="ElSizeScope"/> 作用域。</summary>
    public ElSize? Size
    {
        get => ElSizeScope.GetSize(this);
        set => ElSizeScope.SetSize(this, value);
    }

    /// <summary>悬浮提示文本（只读）。</summary>
    public string TooltipText => (string?)GetValue(TooltipTextProperty) ?? string.Empty;

    /// <summary>值变化时触发。</summary>
    public event EventHandler? ValueChanged;

    /// <inheritdoc />
    public override void OnApplyTemplate()
    {
        DetachParts();

        base.OnApplyTemplate();

        _root = GetTemplateChild(PartRoot) as FrameworkElement;
        _track = GetTemplateChild(PartTrack) as FrameworkElement;
        _fill = GetTemplateChild(PartFill) as FrameworkElement;
        _thumb = GetTemplateChild(PartThumb) as Thumb;
        _thumbEnd = GetTemplateChild(PartThumbEnd) as Thumb;
        _tooltip = GetTemplateChild(PartTooltip) as FrameworkElement;
        _input = GetTemplateChild(PartInput) as TextBox;
        _endInput = GetTemplateChild(PartEndInput) as TextBox;
        _marksControl = GetTemplateChild(PartMarks) as ItemsControl;
        _stopsControl = GetTemplateChild(PartStops) as ItemsControl;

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

        if (_thumbEnd is not null)
        {
            _thumbEnd.DragDelta += OnThumbDragDelta;
            _thumbEnd.DragCompleted += OnThumbDragCompleted;
        }

        if (_input is not null)
        {
            _input.LostFocus += OnInputLostFocus;
            _input.KeyDown += OnInputKeyDown;
        }

        if (_endInput is not null)
        {
            _endInput.LostFocus += OnInputLostFocus;
            _endInput.KeyDown += OnInputKeyDown;
        }

        if (_marksControl is not null)
        {
            _marksControl.ItemsSource = _markViews;
        }

        if (_stopsControl is not null)
        {
            _stopsControl.ItemsSource = _stopViews;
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

        var isEnd = Range && _activeThumb == 1;
        var current = isEnd ? EndValue : Value;
        double? next = e.Key switch
        {
            Key.Left or Key.Down => current - Step,
            Key.Right or Key.Up => current + Step,
            Key.PageDown => current - Step * 10,
            Key.PageUp => current + Step * 10,
            Key.Home => Min,
            Key.End => Max,
            _ => null,
        };

        if (next is null)
        {
            return;
        }

        var snap = StepStrictly && e.Key is not (Key.Home or Key.End);
        if (isEnd)
        {
            SetEndValueFromUser(next.Value, snap);
        }
        else
        {
            SetValueFromUser(next.Value, snap);
        }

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
    object? IElFormControl.GetFormValue() => Range ? new List<double> { Value, EndValue } : Value;

    /// <inheritdoc />
    void IElFormControl.ResetFormValue()
    {
        if (!_initialCaptured)
        {
            _initialValue = Value;
            _initialEndValue = EndValue;
            _initialCaptured = true;
        }

        Value = _initialValue;
        EndValue = _initialEndValue;
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        if (!_initialCaptured)
        {
            _initialValue = Value;
            _initialEndValue = EndValue;
            _initialCaptured = true;
        }

        UpdateVisuals();
    }

    private void OnMarksChanged(object? sender, NotifyCollectionChangedEventArgs e) => UpdateVisuals();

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

        if (_thumbEnd is not null)
        {
            _thumbEnd.DragDelta -= OnThumbDragDelta;
            _thumbEnd.DragCompleted -= OnThumbDragCompleted;
        }

        if (_input is not null)
        {
            _input.LostFocus -= OnInputLostFocus;
            _input.KeyDown -= OnInputKeyDown;
        }

        if (_endInput is not null)
        {
            _endInput.LostFocus -= OnInputLostFocus;
            _endInput.KeyDown -= OnInputKeyDown;
        }
    }

    private static void OnValueChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var slider = (ElSlider)d;
        if (!slider._normalizing)
        {
            var normalized = slider.Normalize(slider.Value, false);
            if (slider.Range && normalized > slider.Normalize(slider.EndValue, false))
            {
                slider._normalizing = true;
                try
                {
                    slider.SetCurrentValue(EndValueProperty, normalized);
                }
                finally
                {
                    slider._normalizing = false;
                }
            }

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

    private static void OnEndValueChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var slider = (ElSlider)d;
        if (!slider._normalizing)
        {
            var normalized = slider.Normalize(slider.EndValue, false);
            if (slider.Range)
            {
                normalized = Math.Max(normalized, slider.Normalize(slider.Value, false));
            }

            if (!normalized.Equals(slider.EndValue))
            {
                slider._normalizing = true;
                try
                {
                    slider.SetCurrentValue(EndValueProperty, normalized);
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
            var normalized = slider.Normalize(slider.Value, false);
            if (!normalized.Equals(slider.Value))
            {
                slider.Value = normalized;
            }

            var normalizedEnd = slider.Normalize(slider.EndValue, false);
            if (slider.Range && normalizedEnd < normalized)
            {
                normalizedEnd = normalized;
            }

            if (!normalizedEnd.Equals(slider.EndValue))
            {
                slider.EndValue = normalizedEnd;
            }
        }

        slider.UpdateVisuals();
    }

    private static void OnRangeModeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var slider = (ElSlider)d;
        if (slider.Range)
        {
            var end = slider.Normalize(slider.EndValue, false);
            var start = slider.Normalize(slider.Value, false);
            if (end < start)
            {
                slider._normalizing = true;
                try
                {
                    slider.SetCurrentValue(EndValueProperty, start);
                }
                finally
                {
                    slider._normalizing = false;
                }
            }
        }

        slider.UpdateVisuals();
    }

    private static void OnVisualOptionChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
        ((ElSlider)d).UpdateVisuals();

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
        var height = _root.ActualHeight;
        if (width <= 0 || height <= 0)
        {
            return;
        }

        var ratio = Vertical
            ? Math.Clamp(1d - point.Y / height, 0d, 1d)
            : Math.Clamp(point.X / width, 0d, 1d);
        var raw = Min + ratio * (Max - Min);

        if (Range)
        {
            var startRatio = RatioOf(Value);
            var endRatio = RatioOf(EndValue);
            if (Math.Abs(ratio - endRatio) < Math.Abs(ratio - startRatio))
            {
                _activeThumb = 1;
                SetEndValueFromUser(raw, StepStrictly);
            }
            else
            {
                _activeThumb = 0;
                SetValueFromUser(raw, StepStrictly);
            }
        }
        else
        {
            _activeThumb = 0;
            SetValueFromUser(raw, StepStrictly);
        }

        Focus();
        e.Handled = true;
    }

    private void OnThumbDragDelta(object sender, DragDeltaEventArgs e)
    {
        if (!IsEnabled || _root is null)
        {
            return;
        }

        var isEnd = Range && ReferenceEquals(sender, _thumbEnd);
        _activeThumb = isEnd ? 1 : 0;

        var range = Max - Min;
        var vertical = Vertical;
        var travel = vertical ? TravelHeight() : TravelWidth();
        if (range <= 0 || travel <= 0)
        {
            return;
        }

        var delta = vertical
            ? -e.VerticalChange / travel * range
            : e.HorizontalChange / travel * range;

        if (isEnd)
        {
            SetEndValueCore(EndValue + delta, false, StepStrictly);
        }
        else
        {
            SetValueCore(Value + delta, false, StepStrictly);
        }
    }

    private void OnThumbDragCompleted(object sender, DragCompletedEventArgs e)
    {
        ElValidate.RaiseValidateRequested(this, ElFormTrigger.Change);
    }

    private void OnInputLostFocus(object sender, RoutedEventArgs e)
    {
        CommitInput(sender as TextBox);
    }

    private void OnInputKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            CommitInput(sender as TextBox);
            e.Handled = true;
        }
    }

    private void CommitInput(TextBox? box)
    {
        if (box is null || _syncingInputs)
        {
            return;
        }

        var text = box.Text.Trim();
        if (!double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var parsed)
            && !double.TryParse(text, NumberStyles.Float, CultureInfo.CurrentCulture, out parsed))
        {
            UpdateInputs();
            return;
        }

        if (ReferenceEquals(box, _endInput))
        {
            _activeThumb = 1;
            SetEndValueFromUser(parsed, false);
        }
        else
        {
            _activeThumb = 0;
            SetValueFromUser(parsed, false);
        }

        UpdateInputs();
    }

    private void SetValueFromUser(double raw, bool snapToStep = false) => SetValueCore(raw, true, snapToStep);

    private void SetEndValueFromUser(double raw, bool snapToStep = false) => SetEndValueCore(raw, true, snapToStep);

    private void SetValueCore(double raw, bool notify, bool snapToStep = true)
    {
        var normalized = Normalize(raw, snapToStep);
        if (Range)
        {
            normalized = Math.Min(normalized, Normalize(EndValue, false));
        }

        if (!normalized.Equals(Value))
        {
            Value = normalized;
        }

        if (notify)
        {
            ElValidate.RaiseValidateRequested(this, ElFormTrigger.Change);
        }
    }

    private void SetEndValueCore(double raw, bool notify, bool snapToStep = true)
    {
        var normalized = Normalize(raw, snapToStep);
        if (Range)
        {
            normalized = Math.Max(normalized, Normalize(Value, false));
        }

        if (!normalized.Equals(EndValue))
        {
            EndValue = normalized;
        }

        if (notify)
        {
            ElValidate.RaiseValidateRequested(this, ElFormTrigger.Change);
        }
    }

    private double Normalize(double value, bool snapToStep = true)
    {
        var min = Math.Min(Min, Max);
        var max = Math.Max(Min, Max);
        if (double.IsNaN(value))
        {
            return min;
        }

        value = Math.Clamp(value, min, max);
        if (snapToStep || StepStrictly)
        {
            var step = Step > 0 ? Step : 1d;
            value = min + Math.Round((value - min) / step, MidpointRounding.AwayFromZero) * step;
        }

        return Math.Round(Math.Clamp(value, min, max), 10);
    }

    private double RatioOf(double value)
    {
        var range = Max - Min;
        return range > 0 ? Math.Clamp((value - Min) / range, 0d, 1d) : 0d;
    }

    private void UpdateVisuals()
    {
        if (_root is null)
        {
            return;
        }

        var width = _root.ActualWidth;
        var height = _root.ActualHeight;
        var vertical = Vertical;
        var ratioStart = RatioOf(Value);
        var ratioEnd = Range ? RatioOf(EndValue) : ratioStart;
        if (ratioEnd < ratioStart)
        {
            ratioEnd = ratioStart;
        }

        if (_track is not null)
        {
            if (vertical)
            {
                _track.Height = double.NaN;
            }
            else
            {
                _track.ClearValue(FrameworkElement.HeightProperty);
            }
        }

        UpdateFill(width, height, vertical, ratioStart, ratioEnd);
        UpdateThumbs(width, height, vertical, ratioStart, ratioEnd);
        UpdateTooltip(width, height, vertical, ratioStart, ratioEnd);
        UpdateMarks(width, height, vertical);
        UpdateStops(width, height, vertical);
        UpdateInputs();
    }

    private void UpdateFill(double width, double height, bool vertical, double ratioStart, double ratioEnd)
    {
        if (_fill is null)
        {
            return;
        }

        if (vertical)
        {
            _fill.ClearValue(FrameworkElement.WidthProperty);
            if (Range)
            {
                _fill.Height = height * (ratioEnd - ratioStart);
                _fill.Margin = new Thickness(0, 0, 0, height * ratioStart);
            }
            else
            {
                _fill.Height = height * ratioStart;
                _fill.Margin = new Thickness(0);
            }
        }
        else
        {
            _fill.ClearValue(FrameworkElement.HeightProperty);
            if (Range)
            {
                _fill.Width = width * (ratioEnd - ratioStart);
                _fill.Margin = new Thickness(width * ratioStart, 0, 0, 0);
            }
            else
            {
                _fill.Width = width * ratioStart;
                _fill.Margin = new Thickness(0);
            }
        }
    }

    private void UpdateThumbs(double width, double height, bool vertical, double ratioStart, double ratioEnd)
    {
        if (_thumb is not null)
        {
            var thumbSize = vertical ? ResolveThumbSize(_thumb, true) : ResolveThumbSize(_thumb, false);
            var travel = Math.Max(0, (vertical ? height : width) - thumbSize);
            _thumb.Margin = vertical
                ? new Thickness(0, 0, 0, travel * ratioStart)
                : new Thickness(travel * ratioStart, 0, 0, 0);
        }

        if (_thumbEnd is not null)
        {
            var thumbSize = vertical ? ResolveThumbSize(_thumbEnd, true) : ResolveThumbSize(_thumbEnd, false);
            var travel = Math.Max(0, (vertical ? height : width) - thumbSize);
            _thumbEnd.Margin = vertical
                ? new Thickness(0, 0, 0, travel * ratioEnd)
                : new Thickness(travel * ratioEnd, 0, 0, 0);
        }
    }

    private void UpdateTooltip(double width, double height, bool vertical, double ratioStart, double ratioEnd)
    {
        var useEnd = Range && _activeThumb == 1;
        var current = useEnd ? EndValue : Value;
        var text = FormatTooltip?.Invoke(current) ?? current.ToString("0.##", CultureInfo.InvariantCulture);
        if (!string.Equals(TooltipText, text, StringComparison.Ordinal))
        {
            SetValue(TooltipTextPropertyKey, text);
        }

        if (_tooltip is null)
        {
            return;
        }

        var ratio = useEnd ? ratioEnd : ratioStart;
        if (vertical)
        {
            var thumbSize = _thumb is not null ? ResolveThumbSize(_thumb, true) : 18d;
            var travel = Math.Max(0, height - thumbSize);
            _tooltip.Margin = new Thickness(width, Math.Max(0, travel * (1 - ratio)), 0, 0);
        }
        else
        {
            var thumbSize = _thumb is not null ? ResolveThumbSize(_thumb, false) : 18d;
            var travel = Math.Max(0, width - thumbSize);
            _tooltip.Margin = new Thickness(travel * ratio, 0, 0, 0);
        }
    }

    private void UpdateMarks(double width, double height, bool vertical)
    {
        _markViews.Clear();
        foreach (var mark in Marks)
        {
            var ratio = RatioOf(mark.Value);
            var label = string.IsNullOrEmpty(mark.Label)
                ? mark.Value.ToString("0.##", CultureInfo.InvariantCulture)
                : mark.Label;
            _markViews.Add(new SliderMarkView
            {
                Label = label ?? string.Empty,
                Left = vertical ? width + 2 : width * ratio,
                Top = vertical ? height - height * ratio : height,
            });
        }
    }

    private void UpdateStops(double width, double height, bool vertical)
    {
        _stopViews.Clear();
        if (!ShowStops)
        {
            return;
        }

        var min = Math.Min(Min, Max);
        var max = Math.Max(Min, Max);
        var step = Step > 0 ? Step : 1d;
        var count = (int)Math.Floor((max - min) / step);
        if (count > 100)
        {
            count = 100;
        }

        for (var i = 1; i <= count; i++)
        {
            var value = min + i * step;
            if (value >= max)
            {
                break;
            }

            var ratio = RatioOf(value);
            _stopViews.Add(new SliderStopView
            {
                Left = vertical ? Math.Max(0, width / 2 - 2) : width * ratio,
                Top = vertical ? Math.Max(0, height - height * ratio) : Math.Max(0, height / 2 - 2),
            });
        }
    }

    private void UpdateInputs()
    {
        if (_input is null && _endInput is null)
        {
            return;
        }

        _syncingInputs = true;
        try
        {
            if (_input is not null)
            {
                var text = Value.ToString("0.##", CultureInfo.InvariantCulture);
                if (!string.Equals(_input.Text, text, StringComparison.Ordinal))
                {
                    _input.Text = text;
                }
            }

            if (_endInput is not null)
            {
                var text = EndValue.ToString("0.##", CultureInfo.InvariantCulture);
                if (!string.Equals(_endInput.Text, text, StringComparison.Ordinal))
                {
                    _endInput.Text = text;
                }
            }
        }
        finally
        {
            _syncingInputs = false;
        }
    }

    private static double ResolveThumbSize(Thumb thumb, bool vertical)
    {
        var actual = vertical ? thumb.ActualHeight : thumb.ActualWidth;
        if (actual > 0)
        {
            return actual;
        }

        var value = vertical ? thumb.Height : thumb.Width;
        if (double.IsNaN(value) || value <= 0)
        {
            value = vertical ? thumb.Width : thumb.Height;
        }

        return double.IsNaN(value) || value <= 0 ? 18 : value;
    }

    private double TravelWidth()
    {
        if (_root is null)
        {
            return 0;
        }

        var thumbWidth = _thumb is not null ? ResolveThumbSize(_thumb, false) : 18;
        return Math.Max(0, _root.ActualWidth - thumbWidth);
    }

    private double TravelHeight()
    {
        if (_root is null)
        {
            return 0;
        }

        var thumbHeight = _thumb is not null ? ResolveThumbSize(_thumb, true) : 18;
        return Math.Max(0, _root.ActualHeight - thumbHeight);
    }

    private sealed class SliderMarkView
    {
        public string Label { get; init; } = string.Empty;

        public double Left { get; init; }

        public double Top { get; init; }
    }

    private sealed class SliderStopView
    {
        public double Left { get; init; }

        public double Top { get; init; }
    }
}
