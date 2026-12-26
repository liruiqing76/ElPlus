using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace ElPlus.WinForms;

/// <summary>
/// WinForms 原生自绘电池电量指示（P4 工业小件）。
/// 电量条颜色随阈值变化（充足走主色、低于警告阈值走警告色、极低走危险色），充电态显示闪电标记。
/// </summary>
public class ElBattery : ElControlBase
{
    private double _level;
    private double _warnThreshold = 20d;
    private bool _charging;

    /// <summary>初始化电池控件。默认尺寸 64×30 DIP。</summary>
    public ElBattery()
    {
        TabStop = false;
        Size = new Size(ScaleDip(64), ScaleDip(30));
    }

    /// <summary>电量百分比，范围 0–100，默认 0；赋值自动钳制。</summary>
    [DefaultValue(0d)]
    public double Level
    {
        get => _level;
        set
        {
            _level = ElMath.Clamp(value, 0, 100);
            Invalidate();
        }
    }

    /// <summary>警告阈值（百分比）：低于该值显示警告色，低于其一半显示危险色，默认 20。</summary>
    [DefaultValue(20d)]
    public double WarnThreshold
    {
        get => _warnThreshold;
        set
        {
            _warnThreshold = ElMath.Clamp(value, 1, 100);
            Invalidate();
        }
    }

    /// <summary>是否充电中（显示闪电标记且电量条走成功色），默认 false。</summary>
    [DefaultValue(false)]
    public bool Charging
    {
        get => _charging;
        set
        {
            _charging = value;
            Invalidate();
        }
    }

    /// <inheritdoc />
    protected override void OnThemeChanged() => base.OnThemeChanged();

    /// <inheritdoc />
    protected override void Render(Graphics g, ElWinTheme theme, RectangleF bounds)
    {
        g.SmoothingMode = SmoothingMode.AntiAlias;
        var border = theme.Color("Border");
        var capHeight = bounds.Height * 0.4f;
        var capWidth = ScaleF(4f);
        var bodyRect = new RectangleF(bounds.X, bounds.Y + (bounds.Height - capHeight) / 2f, bounds.Width - capWidth - ScaleF(2f), capHeight);
        ElPainter.DrawRounded(g, bodyRect, ScaleF(3f), border, ScaleF(1.5f));

        // 电池正极凸头
        var capRect = new RectangleF(bodyRect.Right, bounds.Y + (bounds.Height - capHeight * 0.5f) / 2f, capWidth, capHeight * 0.5f);
        using (var capBrush = new SolidBrush(border))
        {
            ElPainter.FillRounded(g, capRect, ScaleF(1.5f), border);
        }

        var padding = ScaleF(2f);
        var fillRect = new RectangleF(bodyRect.X + padding, bodyRect.Y + padding, (bodyRect.Width - padding * 2f) * (float)(_level / 100.0), bodyRect.Height - padding * 2f);
        if (fillRect.Width > 0.5f)
        {
            var fillColor = _charging
                ? theme.Color("Success")
                : _level <= _warnThreshold / 2d ? theme.Color("Danger") : _level <= _warnThreshold ? theme.Color("Warning") : theme.Color("Primary");
            ElPainter.FillRounded(g, fillRect, Math.Min(ScaleF(2f), fillRect.Width / 2f), fillColor);
        }

        if (_charging)
        {
            // 闪电标记：四点折线近似
            var cx = bodyRect.X + bodyRect.Width / 2f;
            var cy = bodyRect.Y + bodyRect.Height / 2f;
            var s = Math.Min(bodyRect.Width, bodyRect.Height) * 0.22f;
            var points = new[]
            {
                new PointF(cx + s * 0.2f, cy - s * 1.4f),
                new PointF(cx - s * 0.6f, cy + s * 0.2f),
                new PointF(cx - s * 0.05f, cy + s * 0.2f),
                new PointF(cx - s * 0.2f, cy + s * 1.4f),
                new PointF(cx + s * 0.6f, cy - s * 0.2f),
                new PointF(cx + s * 0.05f, cy - s * 0.2f),
            };
            using var boltBrush = new SolidBrush(theme.Color("Warning"));
            g.FillPolygon(boltBrush, points);
        }
    }
}

/// <summary>
/// WinForms 原生自绘信号强度指示（P4 工业小件）：五档竖条，低于 <see cref="Level"/> 的档位点亮。
/// </summary>
public class ElSignal : ElControlBase
{
    private int _level = 5;

    /// <summary>初始化信号控件。默认尺寸 60×26 DIP。</summary>
    public ElSignal()
    {
        TabStop = false;
        Size = new Size(ScaleDip(60), ScaleDip(26));
    }

    /// <summary>信号档位，范围 0–5（0 全灭 / 5 全亮），默认 5；赋值自动钳制。</summary>
    [DefaultValue(5)]
    public int Level
    {
        get => _level;
        set
        {
            _level = ElMath.Clamp(value, 0, 5);
            Invalidate();
        }
    }

    /// <inheritdoc />
    protected override void OnThemeChanged() => base.OnThemeChanged();

    /// <inheritdoc />
    protected override void Render(Graphics g, ElWinTheme theme, RectangleF bounds)
    {
        g.SmoothingMode = SmoothingMode.AntiAlias;
        var on = theme.Color("Primary");
        var off = theme.Color("Fill");
        var bars = 5;
        var barWidth = ScaleF(7f);
        var gap = ScaleF(3.5f);
        var total = bars * barWidth + (bars - 1) * gap;
        var x = bounds.X + Math.Max(0f, (bounds.Width - total) / 2f);
        for (var i = 0; i < bars; i++)
        {
            var height = bounds.Height * (i + 1) / (float)bars;
            var rect = new RectangleF(x + i * (barWidth + gap), bounds.Bottom - height, barWidth, height);
            ElPainter.FillRounded(g, rect, ScaleF(1.5f), i < _level ? on : off);
        }
    }
}

/// <summary>
/// WinForms 原生自绘 LED 指示灯 + 文本（P4 工业小件）：圆点灯亮灭 + 状态文本，灯色默认走语义色。
/// </summary>
public class ElLedLabel : ElControlBase
{
    private bool _on = true;
    private Color? _ledColor;

    /// <summary>初始化 LED 标签。默认尺寸 90×24 DIP。</summary>
    public ElLedLabel()
    {
        TabStop = false;
        Size = new Size(ScaleDip(90), ScaleDip(24));
    }

    /// <summary>LED 是否点亮，默认 true。</summary>
    [DefaultValue(true)]
    public bool On
    {
        get => _on;
        set
        {
            _on = value;
            Invalidate();
        }
    }

    /// <summary>标签文本，默认空。</summary>
    [DefaultValue("")]
    [AllowNull]
    public override string Text
    {
        get => base.Text;
        set => base.Text = value;
    }

    /// <summary>灯色覆盖；null（默认）点亮走成功色、熄灭走中性填充。</summary>
    [Browsable(false)]
    [DefaultValue(null)]
    public Color? LedColor
    {
        get => _ledColor;
        set
        {
            _ledColor = value;
            Invalidate();
        }
    }

    /// <inheritdoc />
    protected override void OnThemeChanged() => base.OnThemeChanged();

    /// <inheritdoc />
    protected override void Render(Graphics g, ElWinTheme theme, RectangleF bounds)
    {
        g.SmoothingMode = SmoothingMode.AntiAlias;
        var diameter = Math.Min(ScaleF(10f), bounds.Height);
        var cy = bounds.Y + (bounds.Height - diameter) / 2f;
        var color = _ledColor ?? (_on ? theme.Color("Success") : theme.Color("Fill"));
        using var brush = new SolidBrush(color);
        g.FillEllipse(brush, bounds.X, cy, diameter, diameter);
        if (_on)
        {
            // 亮灯加一圈同色半透明光晕
            using var haloPen = new Pen(ElPainter.WithAlpha(color, 70), ScaleF(2f));
            g.DrawEllipse(haloPen, bounds.X - ScaleF(2f), cy - ScaleF(2f), diameter + ScaleF(4f), diameter + ScaleF(4f));
        }

        if (!string.IsNullOrEmpty(Text))
        {
            using var font = theme.CreateFont((float)theme.Scalar(ElTokenKeys.FontSizeSmall), FontStyle.Regular, DpiScale);
            var textRect = new RectangleF(bounds.X + diameter + ScaleF(6f), bounds.Y, Math.Max(0f, bounds.Width - diameter - ScaleF(6f)), bounds.Height);
            ElPainter.DrawText(g, Text, Rectangle.Round(textRect), font, theme.Color("TextRegular"),
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
        }
    }
}

/// <summary>
/// WinForms 原生自绘仪表盘（P4 工业小件）：半圆弧 + 指针 + 当前值文本。
/// 超过 <see cref="WarnValue"/> 后弧色与指针走警告色。
/// </summary>
public class ElGauge : ElControlBase
{
    private double _value;
    private double _max = 100d;
    private double? _warnValue;
    private string? _title;
    private string? _unit;

    /// <summary>初始化仪表盘。默认尺寸 180×120 DIP。</summary>
    public ElGauge()
    {
        TabStop = false;
        Size = new Size(ScaleDip(180), ScaleDip(120));
    }

    /// <summary>当前值，范围 0–<see cref="Max"/>，默认 0；赋值自动钳制。</summary>
    [DefaultValue(0d)]
    public double Value
    {
        get => _value;
        set
        {
            _value = ElMath.Clamp(value, 0, _max);
            Invalidate();
        }
    }

    /// <summary>量程上限，必须大于 0，默认 100。</summary>
    [DefaultValue(100d)]
    public double Max
    {
        get => _max;
        set
        {
            _max = Math.Max(1d, value);
            _value = ElMath.Clamp(_value, 0, _max);
            Invalidate();
        }
    }

    /// <summary>警告阈值；null（默认）不启用告警色。超过后弧与指针走警告色。</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public double? WarnValue
    {
        get => _warnValue;
        set
        {
            _warnValue = value;
            Invalidate();
        }
    }

    /// <summary>仪表标题（显示在弧内下方）；null 不显示。</summary>
    [DefaultValue(null)]
    public string? Title
    {
        get => _title;
        set
        {
            _title = value;
            Invalidate();
        }
    }

    /// <summary>数值单位（显示在数值后）；null 不显示。</summary>
    [DefaultValue(null)]
    public string? Unit
    {
        get => _unit;
        set
        {
            _unit = value;
            Invalidate();
        }
    }

    /// <inheritdoc />
    protected override void OnThemeChanged() => base.OnThemeChanged();

    /// <inheritdoc />
    protected override void Render(Graphics g, ElWinTheme theme, RectangleF bounds)
    {
        g.SmoothingMode = SmoothingMode.AntiAlias;
        var track = theme.Color("Fill");
        var normal = theme.Color("Primary");
        var warn = theme.Color("Warning");
        var ratio = _value / _max;
        var arcColor = _warnValue is { } warnValue && _value >= warnValue ? warn : normal;

        var arcSize = Math.Min(bounds.Width, bounds.Height * 1.6f) - ScaleF(10f);
        var rect = new RectangleF(bounds.X + (bounds.Width - arcSize) / 2f, bounds.Y + ScaleF(4f), arcSize, arcSize);
        const float startAngle = 180f;
        const float sweepTotal = 180f;
        using var trackPen = new Pen(track, ScaleF(7f)) { StartCap = LineCap.Round, EndCap = LineCap.Round };
        g.DrawArc(trackPen, rect, startAngle, sweepTotal);
        using var valuePen = new Pen(arcColor, ScaleF(7f)) { StartCap = LineCap.Round, EndCap = LineCap.Round };
        var sweep = (float)(sweepTotal * ratio);
        if (sweep > 0.1f)
        {
            g.DrawArc(valuePen, rect, startAngle, Math.Min(sweep, 179.9f));
        }

        // 指针：从圆心指向当前角度
        var cx = rect.X + rect.Width / 2f;
        var cy = rect.Y + rect.Height / 2f;
        var angle = (startAngle + sweep) * ElMathF.PI / 180f;
        var needleLength = rect.Width / 2f - ScaleF(9f);
        var tip = new PointF(cx + ElMathF.Cos(angle) * needleLength, cy + ElMathF.Sin(angle) * needleLength);
        using var needlePen = new Pen(arcColor, ScaleF(2f)) { EndCap = LineCap.Round };
        g.DrawLine(needlePen, cx, cy, tip.X, tip.Y);
        using var hubBrush = new SolidBrush(arcColor);
        var hub = ScaleF(4f);
        g.FillEllipse(hubBrush, cx - hub, cy - hub, hub * 2f, hub * 2f);

        using var valueFont = theme.CreateFont((float)theme.Scalar(ElTokenKeys.FontSizeLarge), FontStyle.Bold, DpiScale);
        var valueText = _value.ToString("0.#") + (_unit is null ? string.Empty : " " + _unit);
        var valueRect = new RectangleF(bounds.X, cy + ScaleF(6f), bounds.Width, ScaleF(22f));
        ElPainter.DrawText(g, valueText, Rectangle.Round(valueRect), valueFont, theme.Color("TextPrimary"),
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
        if (!string.IsNullOrEmpty(_title))
        {
            using var titleFont = theme.CreateFont((float)theme.Scalar(ElTokenKeys.FontSizeSmall), FontStyle.Regular, DpiScale);
            var titleRect = new RectangleF(bounds.X, valueRect.Bottom, bounds.Width, ScaleF(16f));
            ElPainter.DrawText(g, _title!, Rectangle.Round(titleRect), titleFont, theme.Color("TextSecondary"),
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
        }
    }
}
