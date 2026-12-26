using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace ElPlus.WinForms;

/// <summary>
/// WinForms 原生自绘进度条，对应 Element Plus 的 <c>el-progress</c>。
/// 支持线形、环形、仪表盘形，状态色与内置百分比文字。
/// </summary>
public class ElProgress : ElControlBase
{
    private double _percentage;
    private ElProgressType _type = ElProgressType.Line;
    private ElProgressStatus _status = ElProgressStatus.Default;
    private bool _showText = true;
    private int _strokeWidth = 6;
    private double _duration;
    private Func<double, string>? _format;
    private bool _indeterminate;
    private bool _striped;
    private bool _stripedFlow;
    private bool _textInside;
    private readonly System.Windows.Forms.Timer _stripeTimer;
    private double _stripeOffset;

    /// <summary>初始化进度条。</summary>
    public ElProgress()
    {
        TabStop = false;
        Size = new Size(280, 12);
        AccessibleRole = AccessibleRole.ProgressBar;
        _stripeTimer = new System.Windows.Forms.Timer { Interval = 30 };
        _stripeTimer.Tick += OnStripeTick;
    }

    /// <summary>百分比，范围 0–100，默认 0；赋值会自动钳制。</summary>
    [DefaultValue(0d)]
    public double Percentage
    {
        get => _percentage;
        set
        {
            _percentage = ElMath.Clamp(value, 0, 100);
            Invalidate();
        }
    }

    /// <summary>进度条类型，默认线形。</summary>
    [DefaultValue(ElProgressType.Line)]
    public ElProgressType Type
    {
        get => _type;
        set
        {
            _type = value;
            ApplyPreferredSize();
            Invalidate();
        }
    }

    /// <summary>进度条状态，默认 <see cref="ElProgressStatus.Default"/>。</summary>
    [DefaultValue(ElProgressStatus.Default)]
    public ElProgressStatus Status
    {
        get => _status;
        set
        {
            _status = value;
            Invalidate();
        }
    }

    /// <summary>是否显示百分比文字，默认 true。</summary>
    [DefaultValue(true)]
    public bool ShowText
    {
        get => _showText;
        set
        {
            _showText = value;
            Invalidate();
        }
    }

    /// <summary>轨道粗细（DIP），默认 6。</summary>
    [DefaultValue(6)]
    public int StrokeWidth
    {
        get => _strokeWidth;
        set
        {
            _strokeWidth = ElMath.Clamp(value, 2, 40);
            Invalidate();
        }
    }

    /// <summary>条纹流动周期（秒）；小于等于 0 时使用主题标量 <c>ElProgressStripeDuration</c>，默认 0；对齐 WPF ElProgress.Duration。</summary>
    [DefaultValue(0d)]
    public double Duration
    {
        get => _duration;
        set
        {
            _duration = value;
            UpdateStripeTimer();
        }
    }

    /// <summary>自定义百分比文字格式化委托（参数为当前百分比），默认 null；对齐 WPF ElProgress.Format。</summary>
    [Browsable(false)]
    [DefaultValue(null)]
    public Func<double, string>? Format
    {
        get => _format;
        set
        {
            _format = value;
            Invalidate();
        }
    }

    /// <summary>不确定进度（直线填充铺满，配合 <see cref="Striped"/> 显示条纹），默认 false；对齐 WPF ElProgress.Indeterminate。</summary>
    [DefaultValue(false)]
    public bool Indeterminate
    {
        get => _indeterminate;
        set
        {
            _indeterminate = value;
            UpdateStripeTimer();
            Invalidate();
        }
    }

    /// <summary>显示条纹覆盖层（直线模式），默认 false；对齐 WPF ElProgress.Striped。</summary>
    [DefaultValue(false)]
    public bool Striped
    {
        get => _striped;
        set
        {
            _striped = value;
            UpdateStripeTimer();
            Invalidate();
        }
    }

    /// <summary>是否让条纹持续流动（需同时设置 <see cref="Striped"/> 或 <see cref="Indeterminate"/>），默认 false；对齐 WPF ElProgress.StripedFlow。</summary>
    [DefaultValue(false)]
    public bool StripedFlow
    {
        get => _stripedFlow;
        set
        {
            _stripedFlow = value;
            UpdateStripeTimer();
            Invalidate();
        }
    }

    /// <summary>是否把百分比文字放进进度条内部（仅直线模式有效），默认 false；对齐 WPF ElProgress.TextInside。</summary>
    [DefaultValue(false)]
    public bool TextInside
    {
        get => _textInside;
        set
        {
            _textInside = value;
            ApplyPreferredSize();
            Invalidate();
        }
    }

    /// <summary>当前展示的百分比文字，对齐 WPF ElProgress.DisplayText。</summary>
    [Browsable(false)]
    public string DisplayText => Format is null ? $"{Math.Round(_percentage)}%" : Format(_percentage);

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        ApplyPreferredSize();
        UpdateStripeTimer();
    }

    protected override void OnThemeChanged()
    {
        ApplyPreferredSize();
        base.OnThemeChanged();
    }

    protected override void Render(Graphics g, ElWinTheme theme, RectangleF bounds)
    {
        var color = Status switch
        {
            ElProgressStatus.Success => theme.Color("Success"),
            ElProgressStatus.Warning => theme.Color("Warning"),
            ElProgressStatus.Exception => theme.Color("Danger"),
            _ => theme.Color("Primary"),
        };
        var track = theme.Color("Fill");
        var width = ScaleF(StrokeWidth);

        if (Type == ElProgressType.Line)
        {
            RenderLine(g, theme, bounds, color, track, width);
            return;
        }

        RenderArc(g, theme, bounds, color, track, width);
    }

    private void RenderLine(Graphics g, ElWinTheme theme, RectangleF bounds, Color color, Color track, float width)
    {
        var textWidth = ShowText && !_textInside ? ScaleF(46) : 0;
        var lineRect = new RectangleF(bounds.X, bounds.Y + (bounds.Height - width) / 2f, Math.Max(0, bounds.Width - textWidth), width);
        ElPainter.FillRounded(g, lineRect, width / 2f, track);
        var fillWidth = _indeterminate ? lineRect.Width : lineRect.Width * (float)(Percentage / 100.0);
        if (fillWidth > 0.5f)
        {
            var fillRect = new RectangleF(lineRect.X, lineRect.Y, fillWidth, width);
            ElPainter.FillRounded(g, fillRect, width / 2f, color);
            if (_striped || _indeterminate)
            {
                DrawStripes(g, fillRect, theme.Color("White"), width);
            }
        }

        if (ShowText)
        {
            using var font = theme.CreateFont((float)theme.Scalar(ElTokenKeys.FontSizeSmall), FontStyle.Regular, DpiScale);
            var textRect = _textInside
                ? Rectangle.Round(lineRect)
                : new Rectangle((int)(lineRect.Right + ScaleF(6)), (int)bounds.Y, (int)textWidth, (int)bounds.Height);
            ElPainter.DrawText(
                g,
                DisplayText,
                textRect,
                font,
                _textInside ? theme.Color("White") : theme.Color("TextRegular"),
                (_textInside ? TextFormatFlags.HorizontalCenter : TextFormatFlags.Right) |
                TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
        }
    }

    private void DrawStripes(Graphics g, RectangleF rect, Color stripeColor, float width)
    {
        using var pen = new Pen(stripeColor, Math.Max(1f, width * 0.28f));
        var step = Math.Max(4f, width * 1.6f);
        var offset = (float)(_stripeOffset % 1.0) * step;
        var clip = new Region(Rectangle.Round(rect));
        g.SetClip(clip, CombineMode.Intersect);
        try
        {
            for (var x = rect.X - rect.Height - step + offset; x < rect.Right + step; x += step)
            {
                g.DrawLine(pen, x, rect.Bottom, x + rect.Height, rect.Y);
            }
        }
        finally
        {
            g.ResetClip();
            clip.Dispose();
        }
    }

    private void RenderArc(Graphics g, ElWinTheme theme, RectangleF bounds, Color color, Color track, float width)
    {
        var diameter = Math.Min(bounds.Width, bounds.Height);
        var radius = Math.Max(1f, (diameter - width) / 2f);
        var cx = bounds.X + bounds.Width / 2f;
        var cy = bounds.Y + bounds.Height / 2f;
        var rect = new RectangleF(cx - radius, cy - radius, radius * 2f, radius * 2f);
        var isDashboard = Type == ElProgressType.Dashboard;
        var startAngle = isDashboard ? 135f : -90f;
        var sweepTotal = isDashboard ? 270f : 360f;

        using var trackPen = new Pen(track, width) { StartCap = LineCap.Round, EndCap = LineCap.Round };
        using var valuePen = new Pen(color, width) { StartCap = LineCap.Round, EndCap = LineCap.Round };
        g.DrawArc(trackPen, rect, startAngle, sweepTotal);
        var sweep = (float)(sweepTotal * Percentage / 100.0);
        if (sweep > 0.01f)
        {
            g.DrawArc(valuePen, rect, startAngle, sweep);
        }

        if (ShowText)
        {
            using var font = theme.CreateFont((float)theme.Scalar(ElTokenKeys.FontSizeBase), FontStyle.Bold, DpiScale);
            var textRect = new Rectangle((int)bounds.X, (int)(cy - ScaleF(12)), (int)bounds.Width, (int)ScaleF(24));
            ElPainter.DrawText(
                g,
                DisplayText,
                textRect,
                font,
                theme.Color("TextRegular"),
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
        }
    }

    private void UpdateStripeTimer()
    {
        var shouldRun = (_stripedFlow || _indeterminate) && (_striped || _indeterminate) && IsHandleCreated && !IsDisposed && Enabled;
        if (shouldRun)
        {
            var seconds = _duration > 0d ? _duration : Theme.Scalar("ElProgressStripeDuration", 2d);
            _stripeTimer.Interval = Math.Max(16, (int)Math.Round(seconds * 1000d / 40d));
            if (!_stripeTimer.Enabled)
            {
                _stripeTimer.Start();
            }
        }
        else if (_stripeTimer.Enabled)
        {
            _stripeTimer.Stop();
        }
    }

    private void OnStripeTick(object? sender, EventArgs e)
    {
        _stripeOffset = (_stripeOffset + 1d) % 40d;
        Invalidate();
    }

    /// <inheritdoc />
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _stripeTimer.Stop();
            _stripeTimer.Dispose();
        }

        base.Dispose(disposing);
    }

    private void ApplyPreferredSize()
    {
        if (!IsHandleCreated || IsDisposed)
        {
            return;
        }

        if (Type == ElProgressType.Line)
        {
            var height = ScaleDip((float)Math.Max(FontTextHeight(), Math.Max(12, StrokeWidth)));
            if (Height != height && Height < height)
            {
                Height = height;
            }
        }
        else
        {
            var size = ScaleDip(120);
            Size = new Size(size, size);
        }
    }

    private static double FontTextHeight() => 20;
}
