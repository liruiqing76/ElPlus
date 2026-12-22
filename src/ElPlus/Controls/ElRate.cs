using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace ElPlus;

/// <summary>评分项的内部视图模型：驱动模板里每个星级的填充宽度。</summary>
internal sealed class ElRateStar : INotifyPropertyChanged
{
    private double _starSize;
    private double _fillWidth;

    public double StarSize
    {
        get => _starSize;
        set
        {
            if (_starSize.Equals(value))
            {
                return;
            }

            _starSize = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(StarSize)));
        }
    }

    public double FillWidth
    {
        get => _fillWidth;
        set
        {
            if (_fillWidth.Equals(value))
            {
                return;
            }

            _fillWidth = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(FillWidth)));
        }
    }

    public event PropertyChangedEventHandler? PropertyChanged;
}

/// <summary>
/// Element Plus 风格评分控件。用法：<c>&lt;el:ElRate Value="{Binding Score}" Max="5" AllowHalf="True" /&gt;</c>。
/// <para>
/// 对应 Element Plus 的 <c>model-value</c> / <c>max</c> / <c>allow-half</c> / <c>show-score</c> / <c>disabled</c> / <c>size</c>；
/// 鼠标悬停预览、点击打分、键盘 Left / Right 调整，星级颜色全部走令牌。
/// </para>
/// </summary>
[TemplatePart(Name = PartStars, Type = typeof(ItemsControl))]
[TemplatePart(Name = PartScore, Type = typeof(TextBlock))]
public class ElRate : Control, IElFormControl
{
    /// <summary>星级列表部件名。</summary>
    public const string PartStars = "PART_Stars";

    /// <summary>分数文本部件名。</summary>
    public const string PartScore = "PART_Score";

    private static readonly DependencyPropertyKey ScoreTextPropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(ScoreText),
        typeof(string),
        typeof(ElRate),
        new FrameworkPropertyMetadata("0"));

    private readonly ObservableCollection<ElRateStar> _stars = new();
    private ItemsControl? _starsControl;
    private double? _hoverValue;
    private bool _initialCaptured;
    private double _initialValue;

    static ElRate()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(ElRate), new FrameworkPropertyMetadata(typeof(ElRate)));
    }

    /// <summary>初始化评分控件并记录初始值。</summary>
    public ElRate()
    {
        Loaded += OnLoaded;
    }

    /// <summary>当前分数（双向绑定默认开启），默认 0。</summary>
    public static readonly DependencyProperty ValueProperty = DependencyProperty.Register(
        nameof(Value),
        typeof(double),
        typeof(ElRate),
        new FrameworkPropertyMetadata(0d, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnValueChanged));

    /// <summary>星级总数，默认 5（必须大于 0）。</summary>
    public static readonly DependencyProperty MaxProperty = DependencyProperty.Register(
        nameof(Max),
        typeof(int),
        typeof(ElRate),
        new FrameworkPropertyMetadata(5, OnMaxChanged), IsValidMax);

    /// <summary>是否允许半星，默认 false。</summary>
    public static readonly DependencyProperty AllowHalfProperty = DependencyProperty.Register(
        nameof(AllowHalf),
        typeof(bool),
        typeof(ElRate),
        new FrameworkPropertyMetadata(false, OnVisualOptionChanged));

    /// <summary>是否在星级右侧显示分数文本，默认 false。</summary>
    public static readonly DependencyProperty ShowScoreProperty = DependencyProperty.Register(
        nameof(ShowScore),
        typeof(bool),
        typeof(ElRate),
        new FrameworkPropertyMetadata(false));

    /// <summary>控件尺寸；null 表示继承 <see cref="ElSizeScope"/> 作用域，默认 null。</summary>
    public static readonly DependencyProperty SizeProperty = ElSizeScope.AddOwner(typeof(ElRate), OnSizeChanged);

    /// <summary>分数显示文本（只读），如“3”或“3.5”。</summary>
    public static readonly DependencyProperty ScoreTextProperty = ScoreTextPropertyKey.DependencyProperty;

    /// <summary>当前分数，默认 0。</summary>
    public double Value
    {
        get => (double)GetValue(ValueProperty);
        set => SetValue(ValueProperty, value);
    }

    /// <summary>星级总数，默认 5。</summary>
    public int Max
    {
        get => (int)GetValue(MaxProperty);
        set => SetValue(MaxProperty, value);
    }

    /// <summary>是否允许半星，默认 false。</summary>
    public bool AllowHalf
    {
        get => (bool)GetValue(AllowHalfProperty);
        set => SetValue(AllowHalfProperty, value);
    }

    /// <summary>是否显示分数文本，默认 false。</summary>
    public bool ShowScore
    {
        get => (bool)GetValue(ShowScoreProperty);
        set => SetValue(ShowScoreProperty, value);
    }

    /// <summary>控件尺寸；null 表示继承 <see cref="ElSizeScope"/> 作用域。</summary>
    public ElSize? Size
    {
        get => ElSizeScope.GetSize(this);
        set => ElSizeScope.SetSize(this, value);
    }

    /// <summary>分数显示文本（只读）。</summary>
    public string ScoreText => (string?)GetValue(ScoreTextProperty) ?? "0";

    /// <summary>分数变化时触发。</summary>
    public event EventHandler? ValueChanged;

    /// <inheritdoc />
    public override void OnApplyTemplate()
    {
        if (_starsControl is not null)
        {
            _starsControl.MouseMove -= OnStarsMouseMove;
            _starsControl.MouseLeave -= OnStarsMouseLeave;
            _starsControl.MouseLeftButtonDown -= OnStarsMouseLeftButtonDown;
        }

        base.OnApplyTemplate();

        _starsControl = GetTemplateChild(PartStars) as ItemsControl;
        if (_starsControl is not null)
        {
            _starsControl.ItemsSource = _stars;
            _starsControl.MouseMove += OnStarsMouseMove;
            _starsControl.MouseLeave += OnStarsMouseLeave;
            _starsControl.MouseLeftButtonDown += OnStarsMouseLeftButtonDown;
        }

        UpdateStars();
    }

    /// <inheritdoc />
    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.Handled || !IsEnabled)
        {
            return;
        }

        var step = AllowHalf ? 0.5 : 1d;
        double? next = e.Key switch
        {
            Key.Left or Key.Down => Value - step,
            Key.Right or Key.Up => Value + step,
            Key.Home => 0d,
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

        UpdateStars();
    }

    private static void OnValueChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var rate = (ElRate)d;
        var clamped = Math.Clamp(rate.Value, 0d, rate.Max);
        if (!clamped.Equals(rate.Value))
        {
            rate.SetCurrentValue(ValueProperty, clamped);
            return;
        }

        rate.UpdateScoreText();
        rate.UpdateStars();
        rate.ValueChanged?.Invoke(rate, EventArgs.Empty);
    }

    private static void OnMaxChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var rate = (ElRate)d;
        rate.RebuildStars();
        rate.UpdateScoreText();
        rate.UpdateStars();
    }

    private static void OnVisualOptionChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) => ((ElRate)d).UpdateStars();

    private static void OnSizeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) => ((ElRate)d).UpdateStars();

    private static bool IsValidMax(object value) => value is int max && max > 0 && max <= 100;

    private void RebuildStars()
    {
        _stars.Clear();
        for (var i = 0; i < Max; i++)
        {
            _stars.Add(new ElRateStar());
        }
    }

    private double ResolveStarSize()
    {
        var key = ElSizeScope.GetEffectiveSize(this) switch
        {
            ElSize.Small => "ElRateStarSizeSmall",
            ElSize.Large => "ElRateStarSizeLarge",
            _ => "ElRateStarSizeDefault",
        };

        return TryFindResource(key) is double size && size > 0 ? size : 20d;
    }

    private void UpdateStars()
    {
        if (_stars.Count != Max)
        {
            RebuildStars();
        }

        var starSize = ResolveStarSize();
        var display = _hoverValue ?? Value;
        for (var i = 0; i < _stars.Count; i++)
        {
            var star = _stars[i];
            star.StarSize = starSize;
            var fraction = Math.Clamp(display - i, 0d, 1d);
            if (AllowHalf && fraction > 0.5 && fraction < 1)
            {
                fraction = 0.5;
            }

            star.FillWidth = Math.Round(starSize * fraction, 4);
        }
    }

    private void UpdateScoreText()
    {
        var text = Value.ToString("0.#", CultureInfo.InvariantCulture);
        if (!string.Equals(ScoreText, text, StringComparison.Ordinal))
        {
            SetValue(ScoreTextPropertyKey, text);
        }
    }

    private void OnStarsMouseMove(object sender, MouseEventArgs e)
    {
        if (!IsEnabled || _starsControl is null)
        {
            return;
        }

        var width = _starsControl.ActualWidth;
        if (width <= 0 || Max <= 0)
        {
            return;
        }

        var x = e.GetPosition(_starsControl).X;
        var starWidth = width / Max;
        var raw = Math.Clamp(x / starWidth, 0d, Max);
        var value = AllowHalf
            ? Math.Clamp(Math.Ceiling(raw * 2) / 2, 0d, Max)
            : Math.Clamp(Math.Ceiling(raw), 0d, Max);
        _hoverValue = value;
        UpdateStars();
    }

    private void OnStarsMouseLeave(object sender, MouseEventArgs e)
    {
        if (_hoverValue is null)
        {
            return;
        }

        _hoverValue = null;
        UpdateStars();
    }

    private void OnStarsMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (!IsEnabled)
        {
            return;
        }

        OnStarsMouseMove(sender, e);
        var value = _hoverValue ?? Value;
        SetValueFromUser(value);
        Focus();
        e.Handled = true;
    }

    private void SetValueFromUser(double raw)
    {
        var max = Max;
        var value = Math.Clamp(raw, 0d, max);
        if (AllowHalf)
        {
            value = Math.Round(value * 2, MidpointRounding.AwayFromZero) / 2;
        }
        else
        {
            value = Math.Round(value, MidpointRounding.AwayFromZero);
        }

        if (!value.Equals(Value))
        {
            Value = value;
        }

        _hoverValue = null;
        UpdateStars();
        ElValidate.RaiseValidateRequested(this, ElFormTrigger.Change);
    }
}
