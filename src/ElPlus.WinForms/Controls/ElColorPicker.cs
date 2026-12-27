using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Drawing;

namespace ElPlus.WinForms;

/// <summary>
/// WinForms 颜色选择器，对应 Element Plus 的 <c>el-color-picker</c>。
/// 点击后在经 <see cref="ElWinOverlayManager"/> 创建的浮层中展示预置色板，支持清空与十六进制写入。
/// </summary>
public class ElColorPicker : ElControlBase, IElWinFormControl
{
    private Color? _value;
    private string _placeholder = string.Empty;
    private bool _clearable = true;
    private bool _invalid;
    private ColorPalettePanel? _panel;
    private bool _popupOpen;
    private RectangleF _clearRect;
    private bool _initialCaptured;
    private Color? _initialValue;
    private ElColorFormat _colorFormat = ElColorFormat.Hex;
    private bool _showAlpha;
    private bool _showEyedropper = true;
    private SolidBrush? _swatchBrush;

    /// <summary>初始化颜色选择器。</summary>
    public ElColorPicker()
    {
        Size = new Size(168, 32);
        AccessibleRole = AccessibleRole.ComboBox;
    }

    /// <summary>当前颜色；null 表示未选择，默认 null。</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Color? Value
    {
        get => _value;
        set
        {
            if (Nullable.Equals(value, _value))
            {
                return;
            }

            _value = value;
            RebuildSwatchBrush();
            _panel?.SetSelected(value);
            Invalidate();
            ValueChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <summary>占位文本，默认取 <see cref="ElWinLocale"/> 对应文案（中文为“选择颜色”）。</summary>
    [DefaultValue("")]
    public string Placeholder
    {
        get => _placeholder.Length > 0 ? _placeholder : ElWinLocale.Current.ColorSelectText;
        set
        {
            _placeholder = value ?? string.Empty;
            Invalidate();
        }
    }

    /// <summary>是否可清除，默认 true。</summary>
    [DefaultValue(true)]
    public bool Clearable
    {
        get => _clearable;
        set
        {
            _clearable = value;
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

    /// <summary>当前显示文本：已选时为 #RRGGBB，未选时为空字符串。</summary>
    [Browsable(false)]
    public string DisplayText => FormatValue(_value);

    /// <summary>值输出与解析格式，默认 <see cref="ElColorFormat.Hex"/>；对齐 WPF ElColorPicker.ColorFormat。</summary>
    [DefaultValue(ElColorFormat.Hex)]
    public ElColorFormat ColorFormat
    {
        get => _colorFormat;
        set
        {
            _colorFormat = value;
            Invalidate();
        }
    }

    /// <summary>是否允许透明度，默认 false；false 时解析与输出均剥离 alpha 通道；对齐 WPF ElColorPicker.ShowAlpha。</summary>
    [DefaultValue(false)]
    public bool ShowAlpha
    {
        get => _showAlpha;
        set
        {
            _showAlpha = value;
            if (!value && _value is not null && _value.Value.A != 255)
            {
                Value = ElPainter.WithAlpha(_value.Value, 255);
            }
            else
            {
                Invalidate();
            }
        }
    }

    /// <summary>面板是否显示吸管按钮，默认 true；对齐 WPF ElColorPicker.ShowEyedropper。</summary>
    [DefaultValue(true)]
    public bool ShowEyedropper
    {
        get => _showEyedropper;
        set => _showEyedropper = value;
    }

    /// <summary>下拉面板是否打开（双向绑定），默认 false；对齐 WPF ElColorPicker.IsDropDownOpen。</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool IsDropDownOpen
    {
        get => _popupOpen;
        set
        {
            if (value)
            {
                OpenPanel();
            }
            else
            {
                ClosePanel();
            }
        }
    }

    /// <summary>当前选中颜色的色块画刷，未选中时为 null；对齐 WPF ElColorPicker.SwatchBrush。</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Brush? SwatchBrush => _swatchBrush;

    /// <summary>当前显示文本（按 <see cref="ColorFormat"/> 与 <see cref="ShowAlpha"/> 格式化）。</summary>
    [Browsable(false)]
    public string FormattedValue => FormatValue(_value);

    /// <summary>颜色值变化时触发。</summary>
    public event EventHandler? ValueChanged;

    /// <summary>清空当前颜色。</summary>
    public void Clear() => Value = null;

    /// <summary>清空当前颜色，对齐 WPF ElColorPicker.ClearSelection。</summary>
    public void ClearSelection() => Clear();

    /// <summary>是否已选中颜色，对齐 WPF ElColorPicker.HasSelection。</summary>
    [Browsable(false)]
    public bool HasSelection => _value is not null;

    /// <summary>
    /// 预定义颜色（十六进制字符串）集合，对齐 WPF ElColorPicker.Predefine；
    /// 元素格式为 <c>#RRGGBB</c>，解析失败的元素在色板中忽略。
    /// </summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public ObservableCollection<string> Predefine { get; } = new();

    /// <summary>预定义颜色解析后的只读列表，对齐 WPF ElColorPicker.PresetOptions。</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public IReadOnlyList<Color> PresetOptions =>
        Predefine.Select(hex => ElColorPalette.TryParse(hex, out var color) ? (Color?)color : null)
            .Where(color => color is not null)
            .Select(color => color!.Value)
            .ToList();

    /// <summary>尝试按十六进制文本设置颜色。</summary>
    /// <param name="hex">十六进制颜色文本，如 #409EFF。</param>
    /// <returns>解析成功返回 true；失败不修改当前值。</returns>
    public bool TrySetHex(string? hex)
    {
        if (!ElColorPalette.TryParse(hex, out var raw))
        {
            return false;
        }

        Value = _showAlpha ? raw : ElPainter.WithAlpha(raw, 255);
        return true;
    }

    /// <summary>打开色板浮层。</summary>
    public void OpenPanel()
    {
        if (_popupOpen || !Enabled || !IsHandleCreated || FindForm() is null)
        {
            return;
        }

        var panel = new ColorPalettePanel(Theme, DpiScale, _value, _showEyedropper);
        panel.ColorSelected += OnPanelColorSelected;
        panel.ClearRequested += OnPanelClearRequested;
        panel.EyedropperRequested += OnPanelEyedropperRequested;
        _panel = panel;
        _popupOpen = true;
        Invalidate();
        ElWinOverlayManager.ShowPopover(this, panel, null, OverlayPlacement.BottomStart, OnPanelClosed);
    }

    /// <summary>关闭色板浮层（若当前由本控件打开）。</summary>
    public void ClosePanel()
    {
        if (_popupOpen)
        {
            ElWinOverlayManager.HidePopover();
        }
    }

    /// <summary>切换色板浮层打开 / 关闭。</summary>
    public void TogglePanel()
    {
        if (_popupOpen)
        {
            ClosePanel();
        }
        else
        {
            OpenPanel();
        }
    }

    object? IElWinFormControl.GetFormValue()
    {
        CaptureInitial();
        return _value;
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

    protected override void OnEnabledChanged(EventArgs e)
    {
        if (!Enabled)
        {
            ClosePanel();
        }

        base.OnEnabledChanged(e);
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (!Enabled || e.Button != MouseButtons.Left)
        {
            return;
        }

        if (_clearable && _value is not null && !_clearRect.IsEmpty && _clearRect.Contains(e.Location))
        {
            Clear();
            return;
        }

        TogglePanel();
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (!Enabled)
        {
            return;
        }

        if (e.KeyCode == Keys.Escape && _popupOpen)
        {
            ClosePanel();
            e.Handled = true;
            return;
        }

        if (e.KeyCode == Keys.Down && e.Alt)
        {
            TogglePanel();
            e.Handled = true;
        }
    }

    protected override void Render(Graphics g, ElWinTheme theme, RectangleF bounds)
    {
        var radius = ScaleF((float)theme.Scalar(ElTokenKeys.CornerRadiusBase));
        var disabled = !Enabled;
        var focused = Focused || _popupOpen;
        var background = disabled ? theme.Color("DisabledBg") : theme.Color("BgBase");
        var borderColor = disabled
            ? theme.Color("DisabledBorder")
            : IsInvalid
                ? theme.Color("Danger")
                : focused ? theme.Color("Primary") : IsHover ? theme.Color("BorderLight") : theme.Color("Border");
        ElPainter.FillRounded(g, bounds, radius, background);
        ElPainter.DrawRounded(g, bounds, radius, borderColor, focused ? ScaleF(1.5f) : 1f);

        var padding = theme.InputPadding(EffectiveSize);
        var left = bounds.X + ScaleDip((float)padding.Left);
        var swatch = ScaleF(18);
        var swatchRect = new RectangleF(left, bounds.Y + (bounds.Height - swatch) / 2f, swatch, swatch);
        var swatchRadius = ScaleF(3);
        if (_value is not null && !disabled)
        {
            ElPainter.FillRounded(g, swatchRect, swatchRadius, _value.Value);
            ElPainter.DrawRounded(g, swatchRect, swatchRadius, theme.Color("BorderLight"), 1f);
        }
        else
        {
            ElPainter.FillRounded(g, swatchRect, swatchRadius, theme.Color("FillLight"));
            ElPainter.DrawRounded(g, swatchRect, swatchRadius, theme.Color("Border"), 1f);
            using var slash = new Pen(theme.Color("TextPlaceholder"), 1f);
            g.DrawLine(slash, swatchRect.X + 3, swatchRect.Bottom - 3, swatchRect.Right - 3, swatchRect.Y + 3);
        }

        var textLeft = swatchRect.Right + ScaleDip(8);
        var arrowWidth = ScaleDip(24);
        var showClear = Clearable && _value is not null && !disabled && (IsHover || focused);
        var clearWidth = showClear ? ScaleDip(20) : 0;
        var textRight = bounds.Right - arrowWidth - clearWidth;
        using var font = theme.CreateFont((float)theme.Scalar(ElTokenKeys.FontSizeBase), FontStyle.Regular, DpiScale);
        var textRect = new Rectangle((int)textLeft, (int)bounds.Y, Math.Max(0, (int)(textRight - textLeft)), (int)bounds.Height);
        var text = DisplayText;
        if (text.Length > 0)
        {
            ElPainter.DrawText(
                g,
                text,
                textRect,
                font,
                disabled ? theme.Color("DisabledText") : theme.Color("TextRegular"),
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
        }
        else
        {
            ElPainter.DrawText(
                g,
                Placeholder,
                textRect,
                font,
                theme.Color("TextPlaceholder"),
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
        }

        if (showClear)
        {
            _clearRect = new RectangleF(bounds.Right - arrowWidth - ScaleDip(18), bounds.Y + (bounds.Height - ScaleDip(18)) / 2f, ScaleDip(18), ScaleDip(18));
            using var clearFont = theme.CreateFont((float)theme.Scalar(ElTokenKeys.FontSizeMedium), FontStyle.Regular, DpiScale);
            ElPainter.DrawText(
                g,
                "×",
                Rectangle.Round(_clearRect),
                clearFont,
                theme.Color("TextPlaceholder"),
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
        }
        else
        {
            _clearRect = RectangleF.Empty;
        }

        var arrowRect = new RectangleF(bounds.Right - arrowWidth, bounds.Y, arrowWidth, bounds.Height);
        using var arrowPen = new Pen(disabled ? theme.Color("DisabledText") : theme.Color("TextSecondary"), Math.Max(1f, 1.4f * DpiScale))
        {
            StartCap = System.Drawing.Drawing2D.LineCap.Round,
            EndCap = System.Drawing.Drawing2D.LineCap.Round,
        };
        var cx = arrowRect.X + arrowRect.Width / 2f;
        var cy = arrowRect.Y + arrowRect.Height / 2f;
        var halfW = ScaleF(4);
        var halfH = ScaleF(2.5f);
        var direction = _popupOpen ? -1 : 1;
        g.DrawLines(arrowPen, new[]
        {
            new PointF(cx - halfW, cy - direction * halfH),
            new PointF(cx, cy + direction * halfH),
            new PointF(cx + halfW, cy - direction * halfH),
        });

        if (Focused && ShowFocusCues && Enabled)
        {
            ElPainter.DrawFocusRing(g, RectangleF.Inflate(bounds, -1, -1), Math.Max(0, radius - 1), theme.Color("PrimaryLight5"), ScaleF(1.5f));
        }
    }

    private void OnPanelColorSelected(Color color)
    {
        Value = color;
        ElWinOverlayManager.HidePopover();
    }

    private void OnPanelClearRequested()
    {
        Value = null;
        ElWinOverlayManager.HidePopover();
    }

    private void OnPanelEyedropperRequested()
    {
        using var bitmap = new Bitmap(1, 1);
        using (var graphics = Graphics.FromImage(bitmap))
        {
            graphics.CopyFromScreen(Cursor.Position, Point.Empty, new Size(1, 1));
        }

        var picked = bitmap.GetPixel(0, 0);
        OnPanelColorSelected(_showAlpha ? picked : ElPainter.WithAlpha(picked, 255));
    }

    private void OnPanelClosed()
    {
        if (_panel is not null)
        {
            _panel.ColorSelected -= OnPanelColorSelected;
            _panel.ClearRequested -= OnPanelClearRequested;
            _panel.EyedropperRequested -= OnPanelEyedropperRequested;
            _panel.Dispose();
            _panel = null;
        }

        _popupOpen = false;
        if (!IsDisposed)
        {
            Focus();
            Invalidate();
        }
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
        if (disposing && _popupOpen)
        {
            ClosePanel();
        }

        if (disposing)
        {
            _swatchBrush?.Dispose();
            _swatchBrush = null;
        }

        base.Dispose(disposing);
    }

    private void RebuildSwatchBrush()
    {
        _swatchBrush?.Dispose();
        _swatchBrush = _value is null ? null : new SolidBrush(ShowAlpha ? _value.Value : ElPainter.WithAlpha(_value.Value, 255));
    }

    private string FormatValue(Color? value)
    {
        if (value is null)
        {
            return string.Empty;
        }

        var c = ShowAlpha ? value.Value : ElPainter.WithAlpha(value.Value, 255);
        var alpha = ShowAlpha && c.A < 255;
        return _colorFormat switch
        {
            ElColorFormat.Rgb => alpha
                ? $"rgba({c.R}, {c.G}, {c.B}, {Math.Round(c.A / 255d, 2)})"
                : $"rgb({c.R}, {c.G}, {c.B})",
            ElColorFormat.Hsl => FormatHsl(c, alpha),
            _ => alpha ? $"#{c.A:X2}{c.R:X2}{c.G:X2}{c.B:X2}" : $"#{c.R:X2}{c.G:X2}{c.B:X2}",
        };
    }

    private static string FormatHsl(Color color, bool alpha)
    {
        var hue = (int)Math.Round(color.GetHue());
        var saturation = (int)Math.Round(color.GetSaturation() * 100);
        var lightness = (int)Math.Round(color.GetBrightness() * 100);
        return alpha
            ? $"hsla({hue}, {saturation}%, {lightness}%, {Math.Round(color.A / 255d, 2)})"
            : $"hsl({hue}, {saturation}%, {lightness}%)";
    }
}

/// <summary>颜色选择浮层：预置色板网格 + 清空操作。</summary>
internal sealed class ColorPalettePanel : Control
{
    private const int Columns = 10;
    private const int Rows = 5;
    private const int SwatchDip = 20;
    private const int GapDip = 4;
    private const int PadDip = 10;
    private const int FooterDip = 34;

    private readonly ElWinTheme _theme;
    private readonly float _scale;
    private readonly IReadOnlyList<Color> _colors;
    private readonly List<RectangleF> _swatchRects = new();
    private Color? _selected;
    private int _hoverIndex = -1;
    private readonly bool _showEyedropper;
    private RectangleF _eyedropperRect;

    public ColorPalettePanel(ElWinTheme theme, float scale, Color? selected, bool showEyedropper = true)
    {
        _theme = theme;
        _scale = scale <= 0 ? 1f : scale;
        _colors = ElColorPalette.Colors;
        _selected = selected;
        _showEyedropper = showEyedropper;
        SetStyle(
            ControlStyles.UserPaint |
            ControlStyles.AllPaintingInWmPaint |
            ControlStyles.OptimizedDoubleBuffer |
            ControlStyles.ResizeRedraw,
            true);
        BackColor = theme.Color("BgOverlay");
        TabStop = true;
    }

    /// <summary>部分可选颜色被选中时触发。</summary>
    public event Action<Color>? ColorSelected;

    /// <summary>点击清空时触发。</summary>
    public event Action? ClearRequested;

    /// <summary>点击吸管按钮时触发。</summary>
    public event Action? EyedropperRequested;

    public override Size GetPreferredSize(Size proposedSize)
    {
        var width = PadDip * 2 + Columns * SwatchDip + (Columns - 1) * GapDip;
        var height = PadDip * 2 + Rows * SwatchDip + (Rows - 1) * GapDip + FooterDip;
        return new Size(Px(width), Px(height));
    }

    /// <summary>更新选中颜色并重绘。</summary>
    public void SetSelected(Color? selected)
    {
        _selected = selected;
        Invalidate();
    }

    /// <summary>选择指定颜色并触发 <see cref="ColorSelected"/>。</summary>
    public void PickColor(Color color) => ColorSelected?.Invoke(color);

    /// <summary>触发清空。</summary>
    public void RequestClear() => ClearRequested?.Invoke();

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var g = e.Graphics;
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        g.Clear(_theme.Color("BgOverlay"));
        _swatchRects.Clear();

        var pad = PxF(PadDip);
        var swatch = PxF(SwatchDip);
        var gap = PxF(GapDip);
        var radius = PxF(4);
        for (var i = 0; i < _colors.Count && i < Columns * Rows; i++)
        {
            var row = i / Columns;
            var col = i % Columns;
            var rect = new RectangleF(pad + col * (swatch + gap), pad + row * (swatch + gap), swatch, swatch);
            _swatchRects.Add(rect);
            ElPainter.FillRounded(g, rect, radius, _colors[i]);
            if (IsSelected(_colors[i]))
            {
                ElPainter.DrawRounded(g, RectangleF.Inflate(rect, 2, 2), radius + 1, _theme.Color("Primary"), Math.Max(1.5f, 1.6f * _scale));
            }
            else if (i == _hoverIndex)
            {
                ElPainter.DrawRounded(g, rect, radius, _theme.Color("TextSecondary"), Math.Max(1f, _scale));
            }
            else
            {
                ElPainter.DrawRounded(g, rect, radius, _theme.Color("BorderLight"), 1f);
            }
        }

        var footerTop = Height - PxF(FooterDip);
        using var line = new Pen(_theme.Color("BorderLight"), 1f);
        g.DrawLine(line, pad, footerTop, Width - pad, footerTop);
        var buttonW = PxF(48);
        var buttonH = PxF(26);
        ClearRect = new RectangleF(Width - pad - buttonW, footerTop + PxF(4), buttonW, buttonH);
        _eyedropperRect = _showEyedropper
            ? new RectangleF(ClearRect.X - PxF(6) - buttonW, ClearRect.Y, buttonW, buttonH)
            : RectangleF.Empty;
        using var font = _theme.CreateFont((float)_theme.Scalar(ElTokenKeys.FontSizeSmall), FontStyle.Regular, _scale);
        if (_showEyedropper)
        {
            ElPainter.DrawText(
                g,
                ElWinLocale.Current.EyedropperShortText,
                Rectangle.Round(_eyedropperRect),
                font,
                _theme.Color(_hoverIndex == -3 ? "Primary" : "TextSecondary"),
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
        }

        ElPainter.DrawText(
            g,
            ElWinLocale.Current.ClearText,
            Rectangle.Round(ClearRect),
            font,
            _theme.Color(_hoverIndex == -2 ? "Danger" : "TextSecondary"),
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        var index = HitSwatch(e.Location);
        var hover = index >= 0 ? index
            : !ClearRect.IsEmpty && ClearRect.Contains(e.Location) ? -2
            : !_eyedropperRect.IsEmpty && _eyedropperRect.Contains(e.Location) ? -3
            : -1;
        if (hover != _hoverIndex)
        {
            _hoverIndex = hover;
            Invalidate();
        }
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        if (_hoverIndex != -1)
        {
            _hoverIndex = -1;
            Invalidate();
        }
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (e.Button != MouseButtons.Left)
        {
            return;
        }

        if (!ClearRect.IsEmpty && ClearRect.Contains(e.Location))
        {
            ClearRequested?.Invoke();
            return;
        }

        if (!_eyedropperRect.IsEmpty && _eyedropperRect.Contains(e.Location))
        {
            EyedropperRequested?.Invoke();
            return;
        }

        var index = HitSwatch(e.Location);
        if (index >= 0)
        {
            ColorSelected?.Invoke(_colors[index]);
        }
    }

    private bool IsSelected(Color color) =>
        _selected is not null && _selected.Value.A == color.A && _selected.Value.R == color.R && _selected.Value.G == color.G && _selected.Value.B == color.B;

    private int HitSwatch(Point point)
    {
        for (var i = 0; i < _swatchRects.Count; i++)
        {
            if (_swatchRects[i].Contains(point))
            {
                return i;
            }
        }

        return -1;
    }

    private RectangleF ClearRect { get; set; }

    private int Px(float dip) => Math.Max(1, (int)Math.Round(dip * _scale));

    private float PxF(float dip) => dip * _scale;
}
