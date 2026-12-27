using System.ComponentModel;
using System.Drawing;
using System.Globalization;

namespace ElPlus.WinForms;

/// <summary>
/// WinForms 原生自绘滑块，对应 Element Plus 的 <c>el-slider</c>。
/// 支持拖动、步进吸附、键盘方向键与表单校验；可配置范围双滑块、纵向、刻度标记、
/// 停靠点、气泡提示、数字输入框与 <see cref="StepStrictly"/> 严格步长。
/// </summary>
public class ElSlider : ElControlBase, IElWinFormControl
{
    private const float ThumbSizeDip = 16f;
    private const float TrackSizeDip = 6f;
    private const float MarkGapDip = 18f;
    private const float TooltipSizeDip = 22f;

    private readonly List<ElSliderMark> _marks = new();
    private double _value;
    private double _endValue = 100;
    private double _min;
    private double _max = 100;
    private double _step = 1;
    private bool _range;
    private bool _vertical;
    private bool _showStops;
    private bool _showTooltip = true;
    private bool _stepStrictly;
    private bool _showInput;
    private bool _dragging;
    private bool _draggingEnd;
    private bool _invalid;
    private Func<double, string>? _formatTooltip;
    private string _tooltipText = string.Empty;
    private bool _initialCaptured;
    private double _initialValue;
    private double _initialEndValue;

    /// <summary>初始化滑块。</summary>
    public ElSlider()
    {
        Size = new Size(240, 32);
        AccessibleRole = AccessibleRole.Slider;
    }

    /// <summary>当前值，默认 0；赋值一律钳制到 [Min, Max] 并按 Step 吸附到最近的步长整数倍。</summary>
    [DefaultValue(0d)]
    public double Value
    {
        get => _value;
        set => SetValueCore(value, true, false);
    }

    /// <summary>范围模式下的结束值，默认 <see cref="Max"/>；仅在 <see cref="Range"/> 为 true 时使用。</summary>
    [DefaultValue(100d)]
    public double EndValue
    {
        get => _endValue;
        set => SetEndValueCore(value, true);
    }

    /// <summary>最小值，默认 0。</summary>
    [DefaultValue(0d)]
    public double Min
    {
        get => _min;
        set
        {
            _min = value;
            SetValueCore(_value, false, false);
            SetEndValueCore(_endValue, false);
            Invalidate();
        }
    }

    /// <summary>最大值，默认 100。</summary>
    [DefaultValue(100d)]
    public double Max
    {
        get => _max;
        set
        {
            _max = value;
            SetValueCore(_value, false, false);
            SetEndValueCore(_endValue, false);
            Invalidate();
        }
    }

    /// <summary>步长，默认 1；必须大于 0。</summary>
    [DefaultValue(1d)]
    public double Step
    {
        get => _step;
        set
        {
            _step = value > 0 ? value : 1;
            SetValueCore(_value, false, false);
            SetEndValueCore(_endValue, false);
            Invalidate();
        }
    }

    /// <summary>是否为范围选择（双滑块），默认 false。</summary>
    [DefaultValue(false)]
    public bool Range
    {
        get => _range;
        set
        {
            _range = value;
            if (_range && _endValue < _value)
            {
                SetEndValueCore(_value, false);
            }

            Invalidate();
        }
    }

    /// <summary>是否纵向显示，默认 false。</summary>
    [DefaultValue(false)]
    public bool Vertical
    {
        get => _vertical;
        set
        {
            _vertical = value;
            Invalidate();
        }
    }

    /// <summary>是否显示各步长的停靠点，默认 false。</summary>
    [DefaultValue(false)]
    public bool ShowStops
    {
        get => _showStops;
        set
        {
            _showStops = value;
            Invalidate();
        }
    }

    /// <summary>是否显示拖动气泡提示，默认 true。</summary>
    [DefaultValue(true)]
    public bool ShowTooltip
    {
        get => _showTooltip;
        set
        {
            _showTooltip = value;
            Invalidate();
        }
    }

    /// <summary>气泡文本格式化回调；null 时按数值格式显示，默认 null。</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Func<double, string>? FormatTooltip
    {
        get => _formatTooltip;
        set
        {
            _formatTooltip = value;
            Invalidate();
        }
    }

    /// <summary>当前气泡文本（按 <see cref="FormatTooltip"/> 或默认数值格式生成，只读）。</summary>
    [Browsable(false)]
    public string TooltipText => _tooltipText;

    /// <summary>是否强制值必须为步长整数倍，默认 false。</summary>
    [DefaultValue(false)]
    public bool StepStrictly
    {
        get => _stepStrictly;
        set
        {
            _stepStrictly = value;
            SetValueCore(_value, true, false);
            SetEndValueCore(_endValue, false);
            Invalidate();
        }
    }

    /// <summary>是否显示数字输入框，默认 false。</summary>
    [DefaultValue(false)]
    public bool ShowInput
    {
        get => _showInput;
        set
        {
            _showInput = value;
            Invalidate();
        }
    }

    /// <summary>刻度标记集合，对应 Element Plus 的 <c>marks</c>。</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public IList<ElSliderMark> Marks => _marks;

    /// <summary>是否显示校验错误态，默认 false。</summary>
    [DefaultValue(false)]
    public bool IsInvalid
    {
        get => _invalid;
        set
        {
            _invalid = value;
            Invalidate();
        }
    }

    /// <summary>值变化时触发。</summary>
    public event EventHandler? ValueChanged;

    /// <summary>把值按步长吸附到最近的合法值并钳制到 [Min, Max]。</summary>
    /// <param name="raw">原始值。</param>
    /// <returns>吸附并钳制后的值。</returns>
    public double Snap(double raw) => SnapCore(raw, true);

    object? IElWinFormControl.GetFormValue()
    {
        CaptureInitial();
        return _range ? new[] { _value, _endValue } : new object?[] { _value };
    }

    void IElWinFormControl.ResetFormValue()
    {
        CaptureInitial();
        SetValueCore(_initialValue, false, false);
        SetEndValueCore(_initialEndValue, false);
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        CaptureInitial();
        SetValueCore(_value, false, false);
        SetEndValueCore(_endValue, false);
        ApplyTokenSize();
    }

    protected override void OnThemeChanged()
    {
        ApplyTokenSize();
        base.OnThemeChanged();
    }

    protected override void OnControlSizeChanged() => ApplyTokenSize();

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button != MouseButtons.Left || !Enabled)
        {
            return;
        }

        _dragging = true;
        if (_range)
        {
            _draggingEnd = PickNearestThumb(e.Location);
        }

        UpdateFromPoint(e.Location, _draggingEnd);
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (_dragging)
        {
            UpdateFromPoint(e.Location, _draggingEnd);
        }
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        _dragging = false;
        base.OnMouseUp(e);
    }

    protected override void OnMouseWheel(MouseEventArgs e)
    {
        base.OnMouseWheel(e);
        if (Enabled)
        {
            if (_range)
            {
                SetEndValueCore(_endValue + (e.Delta > 0 ? _step : -_step), true);
            }
            else
            {
                SetValueCore(_value + (e.Delta > 0 ? _step : -_step), true, false);
            }
        }
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (!Enabled)
        {
            return;
        }

        var handled = true;
        switch (e.KeyCode)
        {
            case Keys.Left:
            case Keys.Down:
                SetValueCore(_value - _step, true, false);
                break;
            case Keys.Right:
            case Keys.Up:
                SetValueCore(_value + _step, true, false);
                break;
            case Keys.PageUp:
                SetValueCore(_value + _step * 10, true, false);
                break;
            case Keys.PageDown:
                SetValueCore(_value - _step * 10, true, false);
                break;
            case Keys.Home:
                SetValueCore(Min, true, false);
                break;
            case Keys.End:
                SetValueCore(Max, true, false);
                break;
            default:
                handled = false;
                break;
        }

        e.Handled = handled;
    }

    protected override bool IsInputKey(Keys keyData) =>
        keyData is Keys.Left or Keys.Right or Keys.Up or Keys.Down or Keys.Home or Keys.End or Keys.PageUp or Keys.PageDown
            || base.IsInputKey(keyData);

    protected override void Render(Graphics g, ElWinTheme theme, RectangleF bounds)
    {
        var thumbSize = ScaleF(ThumbSizeDip);
        var trackThickness = ScaleF(TrackSizeDip);
        var trackColor = !Enabled ? theme.Color("DisabledBg") : theme.Color("Fill");
        var valueColor = !Enabled
            ? theme.Color("DisabledBorder")
            : IsInvalid ? theme.Color("Danger") : theme.Color("Primary");
        var min = Math.Min(Min, Max);
        var max = Math.Max(Min, Max);
        var ratioStart = RatioOf(_value, min, max);
        var ratioEnd = RatioOf(_range ? _endValue : _value, min, max);
        var low = Math.Min(ratioStart, ratioEnd);
        var high = Math.Max(ratioStart, ratioEnd);

        if (_vertical)
        {
            RenderVertical(g, theme, bounds, thumbSize, trackThickness, trackColor, valueColor, low, high);
        }
        else
        {
            RenderHorizontal(g, theme, bounds, thumbSize, trackThickness, trackColor, valueColor, low, high);
        }

        UpdateTooltipText();
        if (ShowTooltip && Enabled && (_dragging || IsHover))
        {
            DrawTooltip(g, theme, bounds, thumbSize, ratioStart, ratioEnd);
        }

        DrawMarks(g, theme, bounds, thumbSize, min, max);
        DrawStops(g, theme, bounds, thumbSize, trackThickness, min, max);

        if (Focused && ShowFocusCues && Enabled)
        {
            ElPainter.DrawFocusRing(g, RectangleF.Inflate(bounds, -1, -1), ScaleF(4), theme.Color("PrimaryLight5"), ScaleF(1.5f));
        }
    }

    private void RenderHorizontal(
        Graphics g,
        ElWinTheme theme,
        RectangleF bounds,
        float thumbSize,
        float trackThickness,
        Color trackColor,
        Color valueColor,
        float low,
        float high)
    {
        var trackLeft = bounds.X + thumbSize / 2f;
        var trackRight = bounds.Right - thumbSize / 2f;
        var trackWidth = Math.Max(1f, trackRight - trackLeft);
        var centerY = bounds.Y + bounds.Height / 2f;
        var trackRect = new RectangleF(trackLeft, centerY - trackThickness / 2f, trackWidth, trackThickness);
        ElPainter.FillRounded(g, trackRect, trackThickness / 2f, trackColor);

        var valueWidth = trackWidth * (high - low);
        if (valueWidth > 0.5f)
        {
            var valueRect = new RectangleF(trackLeft + trackWidth * low, trackRect.Y, valueWidth, trackThickness);
            ElPainter.FillRounded(g, valueRect, trackThickness / 2f, valueColor);
        }

        DrawThumb(g, theme, new PointF(trackLeft + trackWidth * low, centerY), thumbSize, valueColor);
        if (_range)
        {
            DrawThumb(g, theme, new PointF(trackLeft + trackWidth * high, centerY), thumbSize, valueColor);
        }
    }

    private void RenderVertical(
        Graphics g,
        ElWinTheme theme,
        RectangleF bounds,
        float thumbSize,
        float trackThickness,
        Color trackColor,
        Color valueColor,
        float low,
        float high)
    {
        var trackTop = bounds.Y + thumbSize / 2f;
        var trackBottom = bounds.Bottom - thumbSize / 2f;
        var trackHeight = Math.Max(1f, trackBottom - trackTop);
        var centerX = bounds.X + bounds.Width / 2f;
        var trackRect = new RectangleF(centerX - trackThickness / 2f, trackTop, trackThickness, trackHeight);
        ElPainter.FillRounded(g, trackRect, trackThickness / 2f, trackColor);

        var valueHeight = trackHeight * (high - low);
        if (valueHeight > 0.5f)
        {
            var valueRect = new RectangleF(trackRect.X, trackTop + trackHeight * (1 - high), trackThickness, valueHeight);
            ElPainter.FillRounded(g, valueRect, trackThickness / 2f, valueColor);
        }

        DrawThumb(g, theme, new PointF(centerX, trackBottom - trackHeight * low), thumbSize, valueColor);
        if (_range)
        {
            DrawThumb(g, theme, new PointF(centerX, trackBottom - trackHeight * high), thumbSize, valueColor);
        }
    }

    private void DrawThumb(Graphics g, ElWinTheme theme, PointF center, float size, Color border)
    {
        var rect = new RectangleF(center.X - size / 2f, center.Y - size / 2f, size, size);
        using (var brush = new SolidBrush(theme.Color("BgBase")))
        {
            g.FillEllipse(brush, rect);
        }

        using var pen = new Pen(border, ScaleF(2f));
        g.DrawEllipse(pen, rect);
    }

    private void DrawTooltip(Graphics g, ElWinTheme theme, RectangleF bounds, float thumbSize, float ratioStart, float ratioEnd)
    {
        var min = Math.Min(Min, Max);
        var max = Math.Max(Min, Max);
        var startRect = TooltipRect(bounds, thumbSize, ratioStart, min, max);
        var text = FormatValue(_value);
        var font = theme.GetFont((float)theme.Scalar(ElTokenKeys.FontSizeSmall), FontStyle.Regular, DpiScale);
        DrawTooltipBubble(g, theme, startRect, text, font);
        if (_range)
        {
            var endRect = TooltipRect(bounds, thumbSize, ratioEnd, min, max);
            DrawTooltipBubble(g, theme, endRect, FormatValue(_endValue), font);
        }
    }

    private RectangleF TooltipRect(RectangleF bounds, float thumbSize, float ratio, double min, double max)
    {
        var size = ScaleF(TooltipSizeDip);
        if (_vertical)
        {
            var trackTop = bounds.Y + thumbSize / 2f;
            var trackBottom = bounds.Bottom - thumbSize / 2f;
            var y = trackBottom - Math.Max(0f, trackBottom - trackTop) * ElMath.Clamp(ratio, 0f, 1f);
            return new RectangleF(bounds.Right - size - ScaleF(2), y - size / 2f, size, size);
        }

        var trackLeft = bounds.X + thumbSize / 2f;
        var trackRight = bounds.Right - thumbSize / 2f;
        var x = trackLeft + Math.Max(0f, trackRight - trackLeft) * ElMath.Clamp(ratio, 0f, 1f);
        return new RectangleF(x - size / 2f, bounds.Y - size - ScaleF(4), size, size);
    }

    private void DrawTooltipBubble(Graphics g, ElWinTheme theme, RectangleF rect, string text, Font font)
    {
        ElPainter.FillRounded(g, rect, ScaleF(4), theme.Color("TextPrimary"));
        ElPainter.DrawText(
            g,
            text,
            Rectangle.Round(rect),
            font,
            theme.Color("White"),
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
    }

    private void DrawMarks(Graphics g, ElWinTheme theme, RectangleF bounds, float thumbSize, double min, double max)
    {
        if (_marks.Count == 0)
        {
            return;
        }

        var font = theme.GetFont((float)theme.Scalar(ElTokenKeys.FontSizeSmall), FontStyle.Regular, DpiScale);
        using var dot = new SolidBrush(theme.Color("TextSecondary"));
        var gap = ScaleF(MarkGapDip);
        foreach (var mark in _marks)
        {
            var ratio = RatioOf(mark.Value, min, max);
            var label = mark.EffectiveLabel;
            PointF point;
            RectangleF labelRect;
            if (_vertical)
            {
                var trackTop = bounds.Y + thumbSize / 2f;
                var trackBottom = bounds.Bottom - thumbSize / 2f;
                var y = trackBottom - (trackBottom - trackTop) * ratio;
                point = new PointF(bounds.X + ScaleF(4), y);
                labelRect = new RectangleF(
                    bounds.X + ScaleF(10) + ScaleF((float)mark.Left),
                    y - gap + ScaleF((float)mark.Top),
                    bounds.Width - ScaleF(12),
                    gap * 2);
            }
            else
            {
                var trackLeft = bounds.X + thumbSize / 2f;
                var trackRight = bounds.Right - thumbSize / 2f;
                var x = trackLeft + (trackRight - trackLeft) * ratio;
                point = new PointF(x, bounds.Bottom - ScaleF(4));
                labelRect = new RectangleF(
                    x - ScaleF(20) + ScaleF((float)mark.Left),
                    bounds.Bottom - gap + ScaleF((float)mark.Top),
                    ScaleF(40),
                    gap);
            }

            g.FillEllipse(dot, point.X - ScaleF(1.5f), point.Y - ScaleF(1.5f), ScaleF(3), ScaleF(3));
            ElPainter.DrawText(
                g,
                label,
                Rectangle.Round(labelRect),
                font,
                theme.Color("TextSecondary"),
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
        }
    }

    private void DrawStops(Graphics g, ElWinTheme theme, RectangleF bounds, float thumbSize, float trackThickness, double min, double max)
    {
        if (!_showStops || _step <= 0)
        {
            return;
        }

        var count = (int)Math.Floor((max - min) / _step);
        if (count <= 0 || count > 100)
        {
            return;
        }

        using var brush = new SolidBrush(theme.Color("BgBase"));
        var stopSize = Math.Max(ScaleF(2), trackThickness * 0.5f);
        for (var i = 1; i <= count; i++)
        {
            var value = min + i * _step;
            if (value >= max)
            {
                break;
            }

            var ratio = RatioOf(value, min, max);
            PointF center;
            if (_vertical)
            {
                var trackTop = bounds.Y + thumbSize / 2f;
                var trackBottom = bounds.Bottom - thumbSize / 2f;
                center = new PointF(bounds.X + bounds.Width / 2f, trackBottom - (trackBottom - trackTop) * ratio);
            }
            else
            {
                var trackLeft = bounds.X + thumbSize / 2f;
                var trackRight = bounds.Right - thumbSize / 2f;
                center = new PointF(trackLeft + (trackRight - trackLeft) * ratio, bounds.Y + bounds.Height / 2f);
            }

            g.FillEllipse(brush, center.X - stopSize / 2f, center.Y - stopSize / 2f, stopSize, stopSize);
        }
    }

    private void UpdateTooltipText()
    {
        var text = FormatValue(_value);
        if (_range)
        {
            text = text + " - " + FormatValue(_endValue);
        }

        _tooltipText = text;
    }

    private string FormatValue(double value) =>
        _formatTooltip is not null
            ? _formatTooltip(value) ?? string.Empty
            : value.ToString("0.##", CultureInfo.InvariantCulture);

    private static float RatioOf(double value, double min, double max) =>
        max > min ? (float)ElMath.Clamp((value - min) / (max - min), 0d, 1d) : 0f;

    private bool PickNearestThumb(Point point)
    {
        var bounds = new RectangleF(0, 0, Width, Height);
        var thumbSize = ScaleF(ThumbSizeDip);
        var min = Math.Min(Min, Max);
        var max = Math.Max(Min, Max);
        var ratioStart = RatioOf(_value, min, max);
        var ratioEnd = RatioOf(_endValue, min, max);
        float distanceStart;
        float distanceEnd;
        if (_vertical)
        {
            var trackTop = bounds.Y + thumbSize / 2f;
            var trackBottom = bounds.Bottom - thumbSize / 2f;
            var yStart = trackBottom - (trackBottom - trackTop) * ratioStart;
            var yEnd = trackBottom - (trackBottom - trackTop) * ratioEnd;
            distanceStart = Math.Abs(point.Y - yStart);
            distanceEnd = Math.Abs(point.Y - yEnd);
        }
        else
        {
            var trackLeft = bounds.X + thumbSize / 2f;
            var trackRight = bounds.Right - thumbSize / 2f;
            var xStart = trackLeft + (trackRight - trackLeft) * ratioStart;
            var xEnd = trackLeft + (trackRight - trackLeft) * ratioEnd;
            distanceStart = Math.Abs(point.X - xStart);
            distanceEnd = Math.Abs(point.X - xEnd);
        }

        return distanceEnd < distanceStart;
    }

    private void UpdateFromPoint(Point point, bool useEnd)
    {
        var thumbSize = ScaleF(ThumbSizeDip);
        var bounds = new RectangleF(0, 0, Width, Height);
        var min = Math.Min(Min, Max);
        var max = Math.Max(Min, Max);
        double raw;
        if (_vertical)
        {
            var trackTop = bounds.Y + thumbSize / 2f;
            var trackBottom = bounds.Bottom - thumbSize / 2f;
            var ratio = ElMath.Clamp((trackBottom - point.Y) / Math.Max(1f, trackBottom - trackTop), 0f, 1f);
            raw = min + (max - min) * ratio;
        }
        else
        {
            var trackLeft = bounds.X + thumbSize / 2f;
            var trackRight = bounds.Right - thumbSize / 2f;
            var ratio = ElMath.Clamp((point.X - trackLeft) / Math.Max(1f, trackRight - trackLeft), 0f, 1f);
            raw = min + (max - min) * ratio;
        }

        if (useEnd)
        {
            SetEndValueCore(raw, true);
        }
        else
        {
            SetValueCore(raw, true, true);
        }
    }

    private void SetValueCore(double raw, bool raiseEvent, bool fromDrag)
    {
        if (_max <= _min)
        {
            var fixedValue = _min;
            if (Math.Abs(fixedValue - _value) < 1e-9)
            {
                return;
            }

            _value = fixedValue;
            Invalidate();
            return;
        }

        // 程序赋值始终按步长吸附（保持既有语义）；拖动仅在 StepStrictly 为 true 时吸附。
        var snapped = SnapCore(raw, !fromDrag || _stepStrictly);
        if (_range)
        {
            snapped = Math.Min(snapped, _endValue);
        }

        var rounded = Math.Round(snapped, 10);
        if (Math.Abs(rounded - _value) < 1e-9)
        {
            return;
        }

        _value = rounded;
        UpdateTooltipText();
        Invalidate();
        if (raiseEvent)
        {
            ValueChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    private void SetEndValueCore(double raw, bool raiseEvent)
    {
        if (_max <= _min)
        {
            return;
        }

        var snapped = SnapCore(raw, true);
        snapped = Math.Max(snapped, _value);
        var rounded = Math.Round(snapped, 10);
        if (Math.Abs(rounded - _endValue) < 1e-9)
        {
            return;
        }

        _endValue = rounded;
        UpdateTooltipText();
        Invalidate();
        if (raiseEvent)
        {
            ValueChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    private double SnapCore(double raw, bool strict)
    {
        var min = Math.Min(Min, Max);
        var max = Math.Max(Min, Max);
        var clamped = ElMath.Clamp(raw, min, max);
        if (_step <= 0 || !strict)
        {
            return clamped;
        }

        var steps = Math.Round((clamped - min) / _step, MidpointRounding.AwayFromZero);
        return ElMath.Clamp(min + steps * _step, min, max);
    }

    private void CaptureInitial()
    {
        if (_initialCaptured)
        {
            return;
        }

        _initialCaptured = true;
        _initialValue = _value;
        _initialEndValue = _endValue;
    }

    private void ApplyTokenSize()
    {
        if (!IsHandleCreated || IsDisposed)
        {
            return;
        }

        if (_vertical)
        {
            var width = ScaleDip(32);
            if (Width < width)
            {
                Width = width;
            }
        }
        else
        {
            var height = ScaleDip(32);
            if (Height < height)
            {
                Height = height;
            }
        }
    }
}

/// <summary>
/// 滑块刻度标记，对应 Element Plus <c>el-slider</c> 的 <c>marks</c> 项（值 + 文本 + 文本偏移）。
/// </summary>
public sealed class ElSliderMark
{
    /// <summary>初始化刻度标记。</summary>
    public ElSliderMark()
    {
    }

    /// <summary>初始化刻度标记。</summary>
    /// <param name="value">标记对应的滑块值。</param>
    /// <param name="label">标记显示文本；为空时按数值格式化显示。</param>
    public ElSliderMark(double value, string label = "")
    {
        Value = value;
        Label = label ?? string.Empty;
    }

    /// <summary>标记对应的滑块值，默认 0。</summary>
    public double Value { get; set; }

    /// <summary>标记显示文本；为空时按数值格式化显示（最多两位小数），默认空字符串。</summary>
    public string Label { get; set; } = string.Empty;

    /// <summary>标记文本相对默认位置的横向偏移（设备无关像素），默认 0，可为负值。</summary>
    public double Left { get; set; }

    /// <summary>标记文本相对默认位置的纵向偏移（设备无关像素），默认 0，可为负值。</summary>
    public double Top { get; set; }

    /// <summary>实际用于绘制的文本：<see cref="Label"/> 为空时按数值格式化。</summary>
    [Browsable(false)]
    public string EffectiveLabel =>
        string.IsNullOrEmpty(Label) ? Value.ToString("0.##", CultureInfo.InvariantCulture) : Label;

    /// <summary>返回显示文本。</summary>
    public override string ToString() => EffectiveLabel;
}
