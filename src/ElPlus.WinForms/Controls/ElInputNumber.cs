using System.ComponentModel;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;

namespace ElPlus.WinForms;

/// <summary>
/// WinForms 数值输入框，对应 Element Plus 的 <c>el-input-number</c>。
/// 自绘外框与右侧上下步进按钮，内部使用无边框原生 <see cref="TextBox"/> 保留输入法能力。
/// </summary>
public class ElInputNumber : ElControlBase, IElWinFormControl
{
    private readonly TextBox _textBox;
    private readonly ElTrackedFont _editorFontTracker = new();
    private double? _value;
    private double _min = double.NegativeInfinity;
    private double _max = double.PositiveInfinity;
    private double _step = 1;
    private int _precision = -1;
    private string _placeholder = string.Empty;
    private bool _invalid;
    private RectangleF _upRect;
    private RectangleF _downRect;
    private bool _updatingText;
    private bool _initialCaptured;
    private double? _initialValue;
    private bool _controls = true;
    private ElInputNumberControlsPosition _controlsPosition = ElInputNumberControlsPosition.Default;
    private double? _valueOnClear;
    private Func<double?, string>? _formatter;
    private Func<string, double?>? _parser;
    private bool _hasText;
    private bool _readonly;
    private bool _stepStrictly;
    private Image? _increaseIcon;
    private Image? _decreaseIcon;

    /// <summary>初始化数值输入框。</summary>
    public ElInputNumber()
    {
        Size = new Size(180, 32);
        AccessibleRole = AccessibleRole.SpinButton;
        _textBox = new TextBox
        {
            BorderStyle = BorderStyle.None,
            AutoSize = false,
            TabStop = true,
            TextAlign = HorizontalAlignment.Left,
        };
        _textBox.GotFocus += (_, _) => Invalidate();
        _textBox.LostFocus += (_, _) =>
        {
            CommitText();
            Invalidate();
        };
        _textBox.KeyDown += OnEditorKeyDown;
        _textBox.PreviewKeyDown += (_, e) =>
        {
            if (e.KeyCode is Keys.Up or Keys.Down)
            {
                e.IsInputKey = true;
            }
        };
        _textBox.TextChanged += (_, _) =>
        {
            UpdateHasText();
            if (!_updatingText)
            {
                Invalidate();
            }
        };
        Controls.Add(_textBox);
    }

    /// <summary>当前数值；null 表示空值，默认 null。</summary>
    [DefaultValue(null)]
    public double? Value
    {
        get => _value;
        set
        {
            var normalized = Normalize(value);
            if (Nullable.Equals(normalized, _value))
            {
                UpdateEditorText();
                return;
            }

            _value = normalized;
            UpdateEditorText();
            Invalidate();
            ValueChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <summary>最小值（含），默认负无穷。</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public double Min
    {
        get => _min;
        set
        {
            _min = value;
            Value = _value;
            Invalidate();
        }
    }

    /// <summary>最大值（含），默认正无穷。</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public double Max
    {
        get => _max;
        set
        {
            _max = value;
            Value = _value;
            Invalidate();
        }
    }

    /// <summary>步进值，默认 1；必须大于 0。</summary>
    [DefaultValue(1d)]
    public double Step
    {
        get => _step;
        set
        {
            _step = value > 0 ? value : 1;
            Invalidate();
        }
    }

    /// <summary>
    /// 是否严格按步进值取整（只允许取 <see cref="Min"/> + n × <see cref="Step"/>），默认 false。
    /// 对齐 Element Plus <c>step-strictly</c>。
    /// </summary>
    [DefaultValue(false)]
    public bool StepStrictly
    {
        get => _stepStrictly;
        set
        {
            if (_stepStrictly == value)
            {
                return;
            }

            _stepStrictly = value;
            Value = _value;
        }
    }

    /// <summary>小数精度；-1 表示自动（不固定小数位），默认 -1。</summary>
    [DefaultValue(-1)]
    public int Precision
    {
        get => _precision;
        set
        {
            _precision = ElMath.Clamp(value, -1, 10);
            UpdateEditorText();
            Invalidate();
        }
    }

    /// <summary>
    /// 是否显示右侧上下步进按钮，默认 true。为 false 时输入框占满整个宽度。
    /// 对齐 Element Plus 的 <c>controls</c> 属性。
    /// 说明：WinForms 的 <see cref="Control.Controls"/> 已被基类占用（控件集合），
    /// 因此该布尔语义命名为 <c>ShowControls</c>，避免隐藏基类成员导致布局代码失效。
    /// </summary>
    [DefaultValue(true)]
    public bool ShowControls
    {
        get => _controls;
        set
        {
            if (_controls == value)
            {
                return;
            }

            _controls = value;
            _upRect = RectangleF.Empty;
            _downRect = RectangleF.Empty;
            LayoutEditor();
            Invalidate();
        }
    }

    /// <summary>
    /// 步进按钮位置，默认 <see cref="ElInputNumberControlsPosition.Default"/>。
    /// 对齐 Element Plus <c>controls-position</c>；WinForms 侧两种取值布局相同。
    /// </summary>
    [DefaultValue(ElInputNumberControlsPosition.Default)]
    public ElInputNumberControlsPosition ControlsPosition
    {
        get => _controlsPosition;
        set
        {
            if (_controlsPosition == value)
            {
                return;
            }

            _controlsPosition = value;
            Invalidate();
        }
    }

    /// <summary>
    /// 清空输入时回填的数值，默认 null（清空后 <see cref="Value"/> 为 null）。
    /// 对齐 Element Plus <c>value-on-clear</c>。
    /// </summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public double? ValueOnClear
    {
        get => _valueOnClear;
        set => _valueOnClear = value;
    }

    /// <summary>
    /// 展示文本格式化委托（接收当前数值，返回展示文本），默认 null 表示使用内置格式。
    /// 对齐 Element Plus <c>formatter</c>。
    /// </summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Func<double?, string>? Formatter
    {
        get => _formatter;
        set
        {
            if (ReferenceEquals(_formatter, value))
            {
                return;
            }

            _formatter = value;
            UpdateEditorText();
            Invalidate();
        }
    }

    /// <summary>
    /// 输入文本解析委托（接收用户输入文本，返回数值；返回 null 或 NaN 时还原文本），默认 null。
    /// 对齐 Element Plus <c>parser</c>。
    /// </summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Func<string, double?>? Parser
    {
        get => _parser;
        set => _parser = value;
    }

    /// <summary>
    /// 输入框文本是否非空（只读），默认 false。为 false 且设置了 <see cref="Placeholder"/> 时显示占位提示。
    /// 对齐 Element Plus <c>el-input-number</c> 的内部状态。
    /// </summary>
    [Browsable(false)]
    public bool HasText => _hasText;

    /// <summary>
    /// 是否只读，默认 false。为 true 时禁止手工编辑与步进，仍可聚焦与复制。
    /// 对齐 Element Plus <c>readonly</c>。
    /// </summary>
    [DefaultValue(false)]
    public bool Readonly
    {
        get => _readonly;
        set
        {
            if (_readonly == value)
            {
                return;
            }

            _readonly = value;
            _textBox.ReadOnly = value;
            Invalidate();
        }
    }

    /// <summary>占位文本，默认空字符串。</summary>
    [DefaultValue("")]
    public string Placeholder
    {
        get => _placeholder;
        set
        {
            _placeholder = value ?? string.Empty;
            ElTextBoxHelper.SetPlaceholder(_textBox, _placeholder);
        }
    }

    /// <summary>
    /// 增加按钮图标，默认 null（内置三角形）。对齐 Element Plus <c>increase-icon</c>；
    /// WPF 侧用 <c>Geometry</c>，WinForms 侧用 <see cref="Image"/> 承载图标资源。
    /// </summary>
    [DefaultValue(null)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Image? IncreaseIcon
    {
        get => _increaseIcon;
        set
        {
            if (ReferenceEquals(_increaseIcon, value))
            {
                return;
            }

            _increaseIcon = value;
            Invalidate();
        }
    }

    /// <summary>
    /// 减少按钮图标，默认 null（内置三角形）。对齐 Element Plus <c>decrease-icon</c>；
    /// WPF 侧用 <c>Geometry</c>，WinForms 侧用 <see cref="Image"/> 承载图标资源。
    /// </summary>
    [DefaultValue(null)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Image? DecreaseIcon
    {
        get => _decreaseIcon;
        set
        {
            if (ReferenceEquals(_decreaseIcon, value))
            {
                return;
            }

            _decreaseIcon = value;
            Invalidate();
        }
    }

    /// <summary>是否显示校验错误边框，默认 false。</summary>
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

    /// <summary>数值变化时触发。</summary>
    public event EventHandler? ValueChanged;

    /// <summary>内部原生文本编辑器（供测试与集成使用）。</summary>
    internal TextBox Editor => _textBox;

    /// <summary>将当前数值增加一个步长；<see cref="Readonly"/> 为 true 时无效。</summary>
    public void Increase() => StepBy(Step);

    /// <summary>将当前数值减少一个步长；<see cref="Readonly"/> 为 true 时无效。</summary>
    public void Decrease() => StepBy(-Step);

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
        ApplyTokenMetrics();
    }

    protected override void OnControlSizeChanged() => ApplyTokenMetrics();

    protected override void OnThemeChanged()
    {
        ApplyTokenMetrics();
        base.OnThemeChanged();
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        LayoutEditor();
    }

    protected override void OnLayout(LayoutEventArgs e)
    {
        base.OnLayout(e);
        LayoutEditor();
    }

    protected override void OnEnabledChanged(EventArgs e)
    {
        base.OnEnabledChanged(e);
        _textBox.Enabled = Enabled;
        Invalidate();
    }

    protected override void OnGotFocus(EventArgs e)
    {
        base.OnGotFocus(e);
        _textBox.Focus();
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (!Enabled || e.Button != MouseButtons.Left)
        {
            return;
        }

        if (_upRect.Contains(e.Location))
        {
            Increase();
        }
        else if (_downRect.Contains(e.Location))
        {
            Decrease();
        }
    }

    protected override void Render(Graphics g, ElWinTheme theme, RectangleF bounds)
    {
        var radius = ScaleF((float)theme.Scalar(ElTokenKeys.CornerRadiusBase));
        var disabled = !Enabled;
        var focused = _textBox.Focused || Focused;
        var background = disabled ? theme.Color("DisabledBg") : theme.Color("BgBase");
        var borderColor = disabled
            ? theme.Color("DisabledBorder")
            : IsInvalid
                ? theme.Color("Danger")
                : focused ? theme.Color("Primary") : IsHover ? theme.Color("BorderLight") : theme.Color("Border");
        ElPainter.FillRounded(g, bounds, radius, background);
        ElPainter.DrawRounded(g, bounds, radius, borderColor, focused ? ScaleF(1.5f) : 1f);

        var buttonWidth = ScaleDip(24);
        var splitX = bounds.Right - buttonWidth;
        if (_controls)
        {
            using (var pen = new Pen(disabled ? theme.Color("DisabledBorder") : theme.Color("Border"), 1f))
            {
                g.DrawLine(pen, splitX, bounds.Y + ScaleF(2), splitX, bounds.Bottom - ScaleF(2));
                var midY = bounds.Y + bounds.Height / 2f;
                g.DrawLine(pen, splitX, midY, bounds.Right, midY);
            }

            _upRect = new RectangleF(splitX, bounds.Y, buttonWidth, bounds.Height / 2f);
            _downRect = new RectangleF(splitX, bounds.Y + bounds.Height / 2f, buttonWidth, bounds.Height / 2f);
            var symbolColor = disabled || Readonly ? theme.Color("DisabledText") : theme.Color("TextRegular");
            if (_increaseIcon is not null)
            {
                DrawIcon(g, _increaseIcon, _upRect, theme, disabled || Readonly);
            }
            else
            {
                using var symbolFont = theme.CreateFont((float)theme.Scalar(ElTokenKeys.FontSizeExtraSmall), FontStyle.Regular, DpiScale);
                ElPainter.DrawText(g, "▲", Rectangle.Round(_upRect), symbolFont, symbolColor, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
            }

            if (_decreaseIcon is not null)
            {
                DrawIcon(g, _decreaseIcon, _downRect, theme, disabled || Readonly);
            }
            else
            {
                using var symbolFont = theme.CreateFont((float)theme.Scalar(ElTokenKeys.FontSizeExtraSmall), FontStyle.Regular, DpiScale);
                ElPainter.DrawText(g, "▼", Rectangle.Round(_downRect), symbolFont, symbolColor, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
            }
        }
        else
        {
            _upRect = RectangleF.Empty;
            _downRect = RectangleF.Empty;
        }

        _textBox.ForeColor = disabled ? theme.Color("DisabledText") : Readonly ? theme.Color("TextSecondary") : theme.Color("TextRegular");
        _textBox.BackColor = background;
    }

    private static void DrawIcon(Graphics g, Image icon, RectangleF slot, ElWinTheme theme, bool dimmed)
    {
        var size = Math.Min(slot.Width, slot.Height) * 0.55f;
        var rect = new RectangleF(
            slot.X + (slot.Width - size) / 2f,
            slot.Y + (slot.Height - size) / 2f,
            size,
            size);
        if (dimmed)
        {
            // 禁用/只读时降低图标不透明度，避免额外硬编码颜色。
            using var attributes = new System.Drawing.Imaging.ImageAttributes();
            var matrix = new System.Drawing.Imaging.ColorMatrix { Matrix33 = 0.4f };
            attributes.SetColorMatrix(matrix);
            g.DrawImage(icon, Rectangle.Round(rect), 0, 0, icon.Width, icon.Height, GraphicsUnit.Pixel, attributes);
            return;
        }

        g.DrawImage(icon, rect);
    }

    private void OnEditorKeyDown(object? sender, KeyEventArgs e)
    {
        if (Readonly)
        {
            return;
        }

        if (e.KeyCode == Keys.Up)
        {
            Increase();
            e.Handled = true;
        }
        else if (e.KeyCode == Keys.Down)
        {
            Decrease();
            e.Handled = true;
        }
        else if (e.KeyCode == Keys.Enter)
        {
            CommitText();
            e.Handled = true;
            e.SuppressKeyPress = true;
        }
    }

    private void StepBy(double delta)
    {
        if (!Enabled || Readonly)
        {
            return;
        }

        var baseValue = TryParse(CurrentText(), out var parsed) ? parsed : _value ?? 0;
        Value = baseValue + delta;
        UpdateEditorText();
    }

    private void CommitText()
    {
        var text = CurrentText();
        if (string.IsNullOrWhiteSpace(text))
        {
            // 清空时回填 ValueOnClear（默认 null），对齐 Element Plus 的 value-on-clear。
            if (!Nullable.Equals(_value, _valueOnClear))
            {
                Value = _valueOnClear;
            }

            return;
        }

        if (_parser is not null)
        {
            var custom = _parser(text);
            if (custom is null || double.IsNaN(custom.Value))
            {
                UpdateEditorText();
                return;
            }

            Value = custom.Value;
            return;
        }

        if (TryParse(text, out var parsed))
        {
            Value = parsed;
        }
        else
        {
            UpdateEditorText();
        }
    }

    private string CurrentText() => _textBox.Text;

    private bool TryParse(string text, out double parsed)
    {
        parsed = 0;
        var trimmed = text.Trim();
        if (trimmed.EndsWith("。", StringComparison.Ordinal))
        {
            trimmed = trimmed[..^1];
        }

        return double.TryParse(trimmed, NumberStyles.Float, CultureInfo.InvariantCulture, out parsed) ||
               double.TryParse(trimmed, NumberStyles.Float, CultureInfo.CurrentCulture, out parsed);
    }

    private double? Normalize(double? value)
    {
        if (!value.HasValue)
        {
            return null;
        }

        var v = value.Value;
        if (double.IsNaN(v))
        {
            return null;
        }

        if (_stepStrictly && _step > 0 && !double.IsInfinity(v))
        {
            var origin = double.IsInfinity(_min) ? 0d : _min;
            v = origin + Math.Round((v - origin) / _step, MidpointRounding.AwayFromZero) * _step;
        }

        v = ElMath.Clamp(v, _min, _max);
        if (_precision >= 0)
        {
            v = Math.Round(v, _precision, MidpointRounding.AwayFromZero);
        }
        else
        {
            v = Math.Round(v, 10);
        }

        return v;
    }

    private void UpdateEditorText()
    {
        if (_textBox.IsDisposed)
        {
            return;
        }

        var text = _value.HasValue ? FormatValue(_value.Value) : string.Empty;
        if (string.Equals(_textBox.Text, text, StringComparison.Ordinal))
        {
            UpdateHasText();
            return;
        }

        _updatingText = true;
        try
        {
            _textBox.Text = text;
        }
        finally
        {
            _updatingText = false;
        }

        UpdateHasText();
    }

    private void UpdateHasText()
    {
        var hasText = !string.IsNullOrEmpty(_textBox.Text);
        if (hasText != _hasText)
        {
            _hasText = hasText;
        }
    }

    private string FormatValue(double value)
    {
        if (_formatter is not null)
        {
            return _formatter(value) ?? string.Empty;
        }

        return _precision >= 0
            ? value.ToString("F" + _precision, CultureInfo.InvariantCulture)
            : value.ToString("0.##########", CultureInfo.InvariantCulture);
    }

    private void ApplyTokenMetrics()
    {
        if (IsDisposed)
        {
            return;
        }

        var theme = Theme;
        var height = ScaleDip((float)theme.ControlHeight(EffectiveSize));
        if (Height != height)
        {
            Height = height;
        }

        var font = _editorFontTracker.Get(theme, (float)theme.Scalar(ElTokenKeys.FontSizeBase), FontStyle.Regular, DpiScale);
        _textBox.Font = font;
        ElTextBoxHelper.SetPlaceholder(_textBox, _placeholder);
        _textBox.ReadOnly = _readonly;
        LayoutEditor();
    }

    private void LayoutEditor()
    {
        if (_textBox is null || _textBox.IsDisposed)
        {
            return;
        }

        var padding = Theme.InputPadding(EffectiveSize);
        var left = ScaleDip((float)padding.Left);
        var right = (_controls ? ScaleDip(24) : 0) + ScaleDip((float)padding.Right);
        var editorHeight = Math.Max(1, _textBox.PreferredHeight);
        var y = Math.Max(0, (Height - editorHeight) / 2);
        _textBox.Bounds = new Rectangle(left, y, Math.Max(0, Width - left - right), editorHeight);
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

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _editorFontTracker.Dispose();
        }

        base.Dispose(disposing);
    }
}
