using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace ElPlus.WinForms;

/// <summary>
/// WinForms 原生自绘评分，对应 Element Plus 的 <c>el-rate</c>。
/// 支持星数上限、半星（<see cref="AllowHalf"/>）、清除（<see cref="Clearable"/>）与数值文字。
/// </summary>
public class ElRate : ElControlBase, IElWinFormControl
{
    private double _value;
    private int _max = 5;
    private bool _allowHalf;
    private bool _clearable = true;
    private bool _showScore;
    private bool _showText;
    private IList<string>? _texts;
    private string _scoreTemplate = string.Empty;
    private string _voidIcon = string.Empty;
    private string _activeIcon = string.Empty;
    private IList<Color>? _colors;
    private Color? _voidColor;
    private Color? _disabledVoidColor;
    private double _starSize = 22;
    private int _hoverIndex = -1;
    private bool _invalid;
    private bool _initialCaptured;
    private double _initialValue;

    /// <summary>初始化评分控件。</summary>
    public ElRate()
    {
        Size = new Size(140, 28);
        AccessibleRole = AccessibleRole.Slider;
    }

    /// <summary>当前分值，默认 0；赋值会被钳制到 [0, Max]。</summary>
    [DefaultValue(0d)]
    public double Value
    {
        get => _value;
        set
        {
            var normalized = ElMath.Clamp(value, 0, Max);
            if (Math.Abs(normalized - _value) < 1e-9)
            {
                return;
            }

            _value = normalized;
            Invalidate();
            ValueChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <summary>最大星数，默认 5；最小为 1。</summary>
    [DefaultValue(5)]
    public int Max
    {
        get => _max;
        set
        {
            _max = Math.Max(1, value);
            if (_value > _max)
            {
                _value = _max;
            }

            Invalidate();
        }
    }

    /// <summary>是否允许半星，默认 false。</summary>
    [DefaultValue(false)]
    public bool AllowHalf
    {
        get => _allowHalf;
        set
        {
            _allowHalf = value;
            Invalidate();
        }
    }

    /// <summary>再次点击当前分值是否清空为 0，默认 true。</summary>
    [DefaultValue(true)]
    public bool Clearable
    {
        get => _clearable;
        set => _clearable = value;
    }

    /// <summary>是否在星星右侧显示分值文字，默认 false。</summary>
    [DefaultValue(false)]
    public bool ShowScore
    {
        get => _showScore;
        set
        {
            _showScore = value;
            Invalidate();
        }
    }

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

    /// <summary>分值变化时触发。</summary>
    public event EventHandler? ValueChanged;

    /// <summary>是否在星星右侧显示 <see cref="CurrentText"/>，默认 false。</summary>
    [DefaultValue(false)]
    public bool ShowText
    {
        get => _showText;
        set
        {
            _showText = value;
            Invalidate();
        }
    }

    /// <summary>各分值对应的辅助文字（索引 0 对应 1 分），默认 null。</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public IList<string>? Texts
    {
        get => _texts;
        set
        {
            _texts = value;
            Invalidate();
        }
    }

    /// <summary>分值文字的格式化模板（占位符 <c>{0}</c>），默认空字符串表示按 <c>0.#</c> 输出。</summary>
    [DefaultValue("")]
    public string ScoreTemplate
    {
        get => _scoreTemplate;
        set
        {
            _scoreTemplate = value ?? string.Empty;
            Invalidate();
        }
    }

    /// <summary>未选中星形的图标字形，默认空字符串（用内置星形）。</summary>
    [DefaultValue("")]
    public string VoidIcon
    {
        get => _voidIcon;
        set
        {
            _voidIcon = value ?? string.Empty;
            Invalidate();
        }
    }

    /// <summary>选中星形的图标字形，默认空字符串（用内置星形）。</summary>
    [DefaultValue("")]
    public string ActiveIcon
    {
        get => _activeIcon;
        set
        {
            _activeIcon = value ?? string.Empty;
            Invalidate();
        }
    }

    /// <summary>按分值区间取色的颜色表（索引 0 对应 1 分），默认 null 表示使用主题 Warning 色。</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public IList<Color>? Colors
    {
        get => _colors;
        set
        {
            _colors = value;
            Invalidate();
        }
    }

    /// <summary>未选中星形的自定义颜色，默认 null 表示使用主题色。</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Color? VoidColor
    {
        get => _voidColor;
        set
        {
            _voidColor = value;
            Invalidate();
        }
    }

    /// <summary>禁用状态下未选中星形的颜色，默认 null 表示使用主题色。</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Color? DisabledVoidColor
    {
        get => _disabledVoidColor;
        set
        {
            _disabledVoidColor = value;
            Invalidate();
        }
    }

    /// <summary>单个星形的边长（DIP），默认 22。</summary>
    [DefaultValue(22d)]
    public double StarSize
    {
        get => _starSize;
        set
        {
            _starSize = Math.Max(1, value);
            Invalidate();
        }
    }

    /// <summary>分值格式化后的显示文本，供外部读取（与 WPF 版同名）。</summary>
    [Browsable(false)]
    public string ScoreText =>
        string.IsNullOrEmpty(_scoreTemplate) ? Value.ToString("0.#") : string.Format(_scoreTemplate, Value);

    /// <summary>当前分值对应的辅助文字（取 <see cref="Texts"/> 对应项），未配置时为空字符串。</summary>
    [Browsable(false)]
    public string CurrentText
    {
        get
        {
            if (_texts is null || _texts.Count == 0 || Value <= 0)
            {
                return string.Empty;
            }

            var index = (int)Math.Ceiling(Value) - 1;
            return index >= 0 && index < _texts.Count ? _texts[index] ?? string.Empty : string.Empty;
        }
    }

    object? IElWinFormControl.GetFormValue()
    {
        CaptureInitial();
        return Value;
    }

    void IElWinFormControl.ResetFormValue()
    {
        CaptureInitial();
        Value = _initialValue;
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        CaptureInitial();
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        var index = ValueFromPoint(e.X);
        if (!_allowHalf && index > 0)
        {
            index = Math.Ceiling(index);
        }

        if (Math.Abs(index - _hoverIndex) > 1e-6)
        {
            _hoverIndex = (int)Math.Ceiling(index);
            Invalidate();
        }
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        _hoverIndex = -1;
        Invalidate();
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (e.Button != MouseButtons.Left || !Enabled)
        {
            return;
        }

        var next = ValueFromPoint(e.X);
        if (!_allowHalf)
        {
            next = Math.Ceiling(next);
        }

        if (Clearable && Math.Abs(next - Value) < 1e-9)
        {
            Value = 0;
        }
        else
        {
            Value = next;
        }
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (!Enabled)
        {
            return;
        }

        var step = AllowHalf ? 0.5 : 1;
        if (e.KeyCode == Keys.Right || e.KeyCode == Keys.Up)
        {
            Value = Math.Min(Max, Value + step);
            e.Handled = true;
        }
        else if (e.KeyCode == Keys.Left || e.KeyCode == Keys.Down)
        {
            Value = Math.Max(0, Value - step);
            e.Handled = true;
        }
        else if (e.KeyCode == Keys.Home)
        {
            Value = 0;
            e.Handled = true;
        }
        else if (e.KeyCode == Keys.End)
        {
            Value = Max;
            e.Handled = true;
        }
    }

    protected override bool IsInputKey(Keys keyData) =>
        keyData is Keys.Left or Keys.Right or Keys.Up or Keys.Down or Keys.Home or Keys.End || base.IsInputKey(keyData);

    protected override void Render(Graphics g, ElWinTheme theme, RectangleF bounds)
    {
        var starSize = Math.Min(ScaleF((float)_starSize), bounds.Height);
        var gap = ScaleF(4);
        var displayValue = _hoverIndex >= 0 ? _hoverIndex : Value;
        var active = IsInvalid ? theme.Color("Danger") : ResolveActiveColor(theme);
        var inactive = ResolveVoidColor(theme);
        var baseY = bounds.Y + (bounds.Height - starSize) / 2f;

        for (var i = 0; i < Max; i++)
        {
            var rect = new RectangleF(bounds.X + i * (starSize + gap), baseY, starSize, starSize);
            var fillRatio = (float)ElMath.Clamp(displayValue - i, 0, 1);

            if (!string.IsNullOrEmpty(_voidIcon))
            {
                DrawGlyph(g, theme, rect, _voidIcon, inactive);
            }
            else
            {
                using var star = CreateStarPath(rect);
                using (var emptyBrush = new SolidBrush(inactive))
                {
                    g.FillPath(emptyBrush, star);
                }

                if (fillRatio > 0.01f)
                {
                    if (fillRatio >= 0.999f)
                    {
                        using var fullBrush = new SolidBrush(active);
                        g.FillPath(fullBrush, star);
                    }
                    else
                    {
                        var state = g.Save();
                        g.SetClip(new RectangleF(rect.X, rect.Y, rect.Width * fillRatio, rect.Height));
                        using var halfBrush = new SolidBrush(active);
                        g.FillPath(halfBrush, star);
                        g.Restore(state);
                    }
                }
            }
        }

        if (!string.IsNullOrEmpty(_activeIcon))
        {
            // 自定义字形时按填充比例重绘已选部分，保留半星语义。
            for (var i = 0; i < Max; i++)
            {
                var fillRatio = (float)ElMath.Clamp(displayValue - i, 0, 1);
                if (fillRatio <= 0.01f)
                {
                    continue;
                }

                var rect = new RectangleF(bounds.X + i * (starSize + gap), baseY, starSize, starSize);
                var state = g.Save();
                g.SetClip(new RectangleF(rect.X, rect.Y, rect.Width * fillRatio, rect.Height));
                DrawGlyph(g, theme, rect, _activeIcon, active);
                g.Restore(state);
            }
        }

        var trailingText = ShowText ? CurrentText : string.Empty;
        if (ShowScore || !string.IsNullOrEmpty(trailingText))
        {
            var font = theme.GetFont((float)theme.Scalar(ElTokenKeys.FontSizeBase), FontStyle.Regular, DpiScale);
            var scoreLeft = bounds.X + Max * (starSize + gap) + ScaleF(4);
            var scoreRect = new Rectangle((int)scoreLeft, (int)bounds.Y, Math.Max(0, (int)(bounds.Right - scoreLeft)), (int)bounds.Height);
            var label = !string.IsNullOrEmpty(trailingText) ? trailingText : ScoreText;
            ElPainter.DrawText(
                g,
                label,
                scoreRect,
                font,
                theme.Color("TextRegular"),
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
        }

        if (Focused && ShowFocusCues && Enabled)
        {
            ElPainter.DrawFocusRing(g, RectangleF.Inflate(bounds, -1, -1), ScaleF(4f), theme.Color("Primary"), ScaleF(1.5f));
        }
    }

    private double ValueFromPoint(int x)
    {
        var starSize = Math.Min(ScaleF((float)_starSize), Height);
        var gap = ScaleF(4);
        var step = starSize + gap;
        if (step <= 0)
        {
            return 0;
        }

        var index = (int)Math.Floor(x / step);
        if (index < 0)
        {
            return 0;
        }

        if (index >= Max)
        {
            return Max;
        }

        var local = x - index * step;
        if (_allowHalf && local < starSize / 2f)
        {
            return index + 0.5;
        }

        return index + 1;
    }

    private static GraphicsPath CreateStarPath(RectangleF rect)
    {
        var path = new GraphicsPath();
        var cx = rect.X + rect.Width / 2f;
        var cy = rect.Y + rect.Height / 2f;
        var outer = rect.Width / 2f;
        var inner = outer * 0.42f;
        var points = new PointF[10];
        for (var i = 0; i < 10; i++)
        {
            var angle = -Math.PI / 2 + i * Math.PI / 5;
            var radius = i % 2 == 0 ? outer : inner;
            points[i] = new PointF(cx + (float)(Math.Cos(angle) * radius), cy + (float)(Math.Sin(angle) * radius));
        }

        path.AddPolygon(points);
        return path;
    }

    private Color ResolveActiveColor(ElWinTheme theme)
    {
        if (_colors is not null && _colors.Count > 0 && Value > 0)
        {
            var index = ElMath.Clamp((int)Math.Ceiling(Value) - 1, 0, _colors.Count - 1);
            return _colors[index];
        }

        return theme.Color("Warning");
    }

    private Color ResolveVoidColor(ElWinTheme theme)
    {
        if (!Enabled)
        {
            return _disabledVoidColor ?? theme.Color("DisabledBorder");
        }

        return _voidColor ?? theme.Color("Fill");
    }

    private void DrawGlyph(Graphics g, ElWinTheme theme, RectangleF rect, string glyph, Color color)
    {
        var font = theme.GetFont((float)theme.Scalar(ElTokenKeys.FontSizeLarge), FontStyle.Regular, DpiScale);
        ElPainter.DrawText(
            g,
            glyph,
            Rectangle.Round(rect),
            font,
            color,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
    }

    private void CaptureInitial()
    {
        if (_initialCaptured)
        {
            return;
        }

        _initialCaptured = true;
        _initialValue = _value;
    }
}
