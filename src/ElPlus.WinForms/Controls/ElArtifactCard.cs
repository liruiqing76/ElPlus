using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace ElPlus.WinForms;

/// <summary>
/// WinForms 版 AI 产物卡片：类型徽标（文件 / 图表 / 代码）、尺寸、标题、副标题、等宽预览块与下载按钮。
/// <para>
/// 控件不直接执行下载，点击按钮或按 Enter / 空格触发 <see cref="DownloadRequested"/>；
/// 类型到徽标文本 / 语义色的映射由 <see cref="GetKindVisual"/> 完成；宽度变化自动重算高度。
/// </para>
/// </summary>
public class ElArtifactCard : ElControlBase
{
    private const float CardPaddingXDip = 14f;
    private const float CardPaddingYDip = 12f;
    private const float BorderWidthDip = 1f;
    private const float BadgeHeightDip = 22f;
    private const float BadgePaddingXDip = 8f;
    private const float TitleGapDip = 8f;
    private const float SubtitleGapDip = 2f;
    private const float PreviewGapDip = 8f;
    private const float PreviewPaddingXDip = 8f;
    private const float PreviewPaddingYDip = 6f;
    private const float FooterGapDip = 10f;
    private const float ButtonHeightDip = 26f;
    private const float ButtonPaddingXDip = 12f;
    private const float ButtonRadiusDip = 4f;
    private const float MinHeightDip = 60f;

    private string _title = string.Empty;
    private ElArtifactKind _kind = ElArtifactKind.File;
    private string? _subtitle;
    private string? _preview;
    private string? _sizeText;
    private string _downloadText = string.Empty;
    private bool _hoverDownload;
    private bool _pressedDownload;
    private bool _updatingHeight;

    /// <summary>初始化产物卡片。</summary>
    public ElArtifactCard()
    {
        AccessibleRole = AccessibleRole.Grouping;
        TabStop = true;
        Size = new Size(340, 110);
        UpdatePreferredHeight();
    }

    /// <summary>产物标题，默认取 <see cref="ElWinLocale"/> 文案（中文为“未命名产物”）。</summary>
    [DefaultValue("")]
    public string Title
    {
        get => _title.Length > 0 ? _title : ElWinLocale.Current.Get("el.ai.artifact.untitled");
        set
        {
            var next = value ?? string.Empty;
            if (_title == next)
            {
                return;
            }

            _title = next;
            UpdatePreferredHeight();
            Invalidate();
        }
    }

    /// <summary>产物类型（文件 / 图表 / 代码），默认 <see cref="ElArtifactKind.File"/>。</summary>
    [DefaultValue(ElArtifactKind.File)]
    public ElArtifactKind Kind
    {
        get => _kind;
        set
        {
            if (_kind == value)
            {
                return;
            }

            _kind = value;
            UpdatePreferredHeight();
            Invalidate();
        }
    }

    /// <summary>副标题；null 或空表示不展示。</summary>
    [DefaultValue(null)]
    public string? Subtitle
    {
        get => _subtitle;
        set
        {
            if (_subtitle == value)
            {
                return;
            }

            _subtitle = value;
            UpdatePreferredHeight();
            Invalidate();
        }
    }

    /// <summary>等宽预览文本（如代码片段 / 图表摘要）；null 或空表示不展示预览块。</summary>
    [DefaultValue(null)]
    public string? Preview
    {
        get => _preview;
        set
        {
            if (_preview == value)
            {
                return;
            }

            _preview = value;
            UpdatePreferredHeight();
            Invalidate();
        }
    }

    /// <summary>尺寸 / 附加信息文本（如“2.4 MB”）；null 或空表示不展示。</summary>
    [DefaultValue(null)]
    public string? SizeText
    {
        get => _sizeText;
        set
        {
            if (_sizeText == value)
            {
                return;
            }

            _sizeText = value;
            Invalidate();
        }
    }

    /// <summary>下载按钮文案，默认取 <see cref="ElWinLocale"/> 文案（中文为“下载”）。</summary>
    [DefaultValue("")]
    public string DownloadText
    {
        get => _downloadText.Length > 0 ? _downloadText : ElWinLocale.Current.Get("el.ai.artifact.download");
        set
        {
            var next = value ?? string.Empty;
            if (_downloadText == next)
            {
                return;
            }

            _downloadText = next;
            UpdatePreferredHeight();
            Invalidate();
        }
    }

    /// <summary>点击下载按钮（或聚焦时按 Enter / 空格）触发；控件本身不执行下载动作。</summary>
    public event EventHandler? DownloadRequested;

    /// <summary>取下载按钮的点击区域（控件坐标），用于测试与诊断。</summary>
    internal RectangleF GetDownloadBounds()
    {
        return BuildLayout(Theme).ButtonRect;
    }

    /// <summary>取产物类型对应的徽标文案与前景 / 背景色（语义令牌）。</summary>
    internal static (string Label, Color Background, Color Foreground) GetKindVisual(ElWinTheme theme, ElArtifactKind kind) => kind switch
    {
        ElArtifactKind.Chart => (ElWinLocale.Current.Get("el.ai.artifact.chart"), theme.Color("PrimaryLight9"), theme.Color("Primary")),
        ElArtifactKind.Code => (ElWinLocale.Current.Get("el.ai.artifact.code"), theme.Color("SuccessLight9"), theme.Color("Success")),
        _ => (ElWinLocale.Current.Get("el.ai.artifact.file"), theme.Color("FillLight"), theme.Color("TextSecondary")),
    };

    /// <inheritdoc />
    protected override bool IsInputKey(Keys keyData) => (keyData & Keys.KeyCode) switch
    {
        Keys.Enter or Keys.Space => true,
        _ => base.IsInputKey(keyData),
    };

    /// <inheritdoc />
    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        UpdatePreferredHeight();
    }

    /// <inheritdoc />
    protected override void OnControlSizeChanged()
    {
        UpdatePreferredHeight();
    }

    /// <inheritdoc />
    protected override void OnThemeChanged()
    {
        base.OnThemeChanged();
        UpdatePreferredHeight();
        Invalidate();
    }

    /// <inheritdoc />
    protected override void OnLocaleChanged()
    {
        base.OnLocaleChanged();
        UpdatePreferredHeight();
        Invalidate();
    }

    /// <inheritdoc />
    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        if (!_updatingHeight)
        {
            UpdatePreferredHeight();
        }
    }

    /// <inheritdoc />
    protected override void OnEnabledChanged(EventArgs e)
    {
        base.OnEnabledChanged(e);
        _hoverDownload = false;
        _pressedDownload = false;
        Cursor = Cursors.Default;
        Invalidate();
    }

    /// <inheritdoc />
    protected override void OnGotFocus(EventArgs e)
    {
        base.OnGotFocus(e);
        Invalidate();
    }

    /// <inheritdoc />
    protected override void OnLostFocus(EventArgs e)
    {
        base.OnLostFocus(e);
        Invalidate();
    }

    /// <inheritdoc />
    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        var hit = Enabled && HitDownload(e.Location);
        if (hit != _hoverDownload)
        {
            _hoverDownload = hit;
            Cursor = hit ? Cursors.Hand : Cursors.Default;
            Invalidate();
        }
    }

    /// <inheritdoc />
    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        if (_hoverDownload || _pressedDownload)
        {
            _hoverDownload = false;
            _pressedDownload = false;
            Cursor = Cursors.Default;
            Invalidate();
        }
    }

    /// <inheritdoc />
    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (!Enabled || e.Button != MouseButtons.Left)
        {
            return;
        }

        Focus();
        _pressedDownload = HitDownload(e.Location);
        Invalidate();
    }

    /// <inheritdoc />
    protected override void OnMouseUp(MouseEventArgs e)
    {
        var wasPressed = _pressedDownload;
        _pressedDownload = false;
        base.OnMouseUp(e);
        if (wasPressed && Enabled && e.Button == MouseButtons.Left && HitDownload(e.Location))
        {
            DownloadRequested?.Invoke(this, EventArgs.Empty);
        }

        Invalidate();
    }

    /// <inheritdoc />
    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (!Enabled)
        {
            return;
        }

        if (e.KeyCode is Keys.Enter or Keys.Space)
        {
            DownloadRequested?.Invoke(this, EventArgs.Empty);
            e.Handled = true;
            e.SuppressKeyPress = true;
        }
    }

    /// <inheritdoc />
    protected override void Render(Graphics g, ElWinTheme theme, RectangleF bounds)
    {
        g.SmoothingMode = SmoothingMode.AntiAlias;
        var layout = BuildLayout(theme);
        var radius = ScaleF((float)theme.Scalar(ElTokenKeys.CornerRadiusBase));
        var cardRect = new RectangleF(bounds.X, bounds.Y, Math.Max(1f, bounds.Width), Math.Max(1f, bounds.Height));
        var cardFill = Enabled ? theme.Color("BgBase") : theme.Color("DisabledBg");
        var cardBorder = !Enabled
            ? theme.Color("DisabledBorder")
            : Focused ? theme.Color("Primary") : theme.Color("BorderLighter");
        ElPainter.FillRounded(g, cardRect, radius, cardFill);
        ElPainter.DrawRounded(g, cardRect, radius, cardBorder, ScaleF(BorderWidthDip));

        var titleFont = theme.GetFont((float)theme.Scalar(ElTokenKeys.FontSizeBase), FontStyle.Bold, DpiScale);
        var subtitleFont = theme.GetFont((float)theme.Scalar(ElTokenKeys.FontSizeSmall), FontStyle.Regular, DpiScale);
        var smallFont = theme.GetFont((float)theme.Scalar(ElTokenKeys.FontSizeExtraSmall), FontStyle.Regular, DpiScale);
        var previewFont = theme.GetFont((float)theme.Scalar(ElTokenKeys.FontSizeExtraSmall), FontStyle.Regular, DpiScale, mono: true);

        var (kindLabel, kindBg, kindFg) = GetKindVisual(theme, Kind);
        ElPainter.FillRounded(g, layout.BadgeRect, radius, Enabled ? kindBg : theme.Color("DisabledBg"));
        ElPainter.DrawText(
            g,
            kindLabel,
            Rectangle.Round(layout.BadgeRect),
            smallFont,
            Enabled ? kindFg : theme.Color("DisabledText"),
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);

        if (!string.IsNullOrEmpty(SizeText))
        {
            ElPainter.DrawText(
                g,
                SizeText,
                Rectangle.Round(layout.SizeRect),
                smallFont,
                Enabled ? theme.Color("TextSecondary") : theme.Color("DisabledText"),
                TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        }

        ElPainter.DrawText(
            g,
            Title,
            Rectangle.Round(layout.TitleRect),
            titleFont,
            Enabled ? theme.Color("TextPrimary") : theme.Color("DisabledText"),
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);

        if (!string.IsNullOrEmpty(Subtitle))
        {
            ElPainter.DrawText(
                g,
                Subtitle,
                Rectangle.Round(layout.SubtitleRect),
                subtitleFont,
                Enabled ? theme.Color("TextSecondary") : theme.Color("DisabledText"),
                TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix);
        }

        if (!string.IsNullOrEmpty(Preview))
        {
            ElPainter.FillRounded(g, layout.PreviewRect, radius, Enabled ? theme.Color("FillLight") : theme.Color("DisabledBg"));
            ElPainter.DrawText(
                g,
                Preview,
                Rectangle.Round(layout.PreviewTextRect),
                previewFont,
                Enabled ? theme.Color("TextRegular") : theme.Color("DisabledText"),
                TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix);
        }

        var buttonRect = layout.ButtonRect;
        var buttonRadius = ScaleF(ButtonRadiusDip);
        Color buttonFill;
        Color buttonBorder;
        Color buttonForeground;
        if (!Enabled)
        {
            buttonFill = theme.Color("DisabledBg");
            buttonBorder = theme.Color("DisabledBorder");
            buttonForeground = theme.Color("DisabledText");
        }
        else
        {
            buttonFill = _pressedDownload
                ? theme.Color("PrimaryLight7")
                : _hoverDownload ? theme.Color("PrimaryLight9") : theme.Color("BgBase");
            buttonBorder = theme.Color("Primary");
            buttonForeground = theme.Color("Primary");
        }

        ElPainter.FillRounded(g, buttonRect, buttonRadius, buttonFill);
        ElPainter.DrawRounded(g, buttonRect, buttonRadius, buttonBorder, ScaleF(BorderWidthDip));
        ElPainter.DrawText(
            g,
            DownloadText,
            Rectangle.Round(buttonRect),
            smallFont,
            buttonForeground,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
    }

    private bool HitDownload(Point location)
    {
        return BuildLayout(Theme).ButtonRect.Contains(location);
    }

    private CardLayout BuildLayout(ElWinTheme theme)
    {
        var padX = ScaleF(CardPaddingXDip);
        var padY = ScaleF(CardPaddingYDip);
        var width = Math.Max(1f, Width);
        var left = padX;
        var right = Math.Max(left + 1f, width - padX);
        var contentWidth = Math.Max(1f, right - left);
        var smallFont = theme.GetFont((float)theme.Scalar(ElTokenKeys.FontSizeExtraSmall), FontStyle.Regular, DpiScale);
        var titleFont = theme.GetFont((float)theme.Scalar(ElTokenKeys.FontSizeBase), FontStyle.Bold, DpiScale);
        var subtitleFont = theme.GetFont((float)theme.Scalar(ElTokenKeys.FontSizeSmall), FontStyle.Regular, DpiScale);
        var previewFont = theme.GetFont((float)theme.Scalar(ElTokenKeys.FontSizeExtraSmall), FontStyle.Regular, DpiScale, mono: true);
        var (kindLabel, _, _) = GetKindVisual(theme, Kind);

        var badgeHeight = ScaleF(BadgeHeightDip);
        var y = padY;
        var badgeWidth = Math.Max(1f, TextRenderer.MeasureText(kindLabel, smallFont).Width) + ScaleF(BadgePaddingXDip) * 2f;
        var badgeRect = new RectangleF(left, y, badgeWidth, badgeHeight);
        var sizeRect = RectangleF.Empty;
        if (!string.IsNullOrEmpty(SizeText))
        {
            var sizeWidth = Math.Min(contentWidth, Math.Max(1f, TextRenderer.MeasureText(SizeText, smallFont).Width));
            sizeRect = new RectangleF(right - sizeWidth, y, sizeWidth, badgeHeight);
        }

        y += badgeHeight + ScaleF(TitleGapDip);
        var titleHeight = Math.Max(titleFont.Height, 1);
        var titleRect = new RectangleF(left, y, contentWidth, titleHeight);
        y += titleHeight;

        var subtitleRect = RectangleF.Empty;
        if (!string.IsNullOrEmpty(Subtitle))
        {
            y += ScaleF(SubtitleGapDip);
            var measured = TextRenderer.MeasureText(
                Subtitle,
                subtitleFont,
                new Size(Math.Max(1, (int)Math.Ceiling(contentWidth)), int.MaxValue),
                TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix);
            var subtitleHeight = Math.Max(subtitleFont.Height, measured.Height);
            subtitleRect = new RectangleF(left, y, contentWidth, subtitleHeight);
            y += subtitleHeight;
        }

        var previewRect = RectangleF.Empty;
        var previewTextRect = RectangleF.Empty;
        if (!string.IsNullOrEmpty(Preview))
        {
            y += ScaleF(PreviewGapDip);
            var previewPadX = ScaleF(PreviewPaddingXDip);
            var previewPadY = ScaleF(PreviewPaddingYDip);
            var innerWidth = Math.Max(1f, contentWidth - previewPadX * 2f);
            var measured = TextRenderer.MeasureText(
                Preview,
                previewFont,
                new Size((int)Math.Ceiling(innerWidth), int.MaxValue),
                TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix);
            var textHeight = Math.Max(previewFont.Height, measured.Height);
            previewRect = new RectangleF(left, y, contentWidth, textHeight + previewPadY * 2f);
            previewTextRect = new RectangleF(left + previewPadX, y + previewPadY, innerWidth, textHeight);
            y += previewRect.Height;
        }

        y += ScaleF(FooterGapDip);
        var buttonHeight = ScaleF(ButtonHeightDip);
        var buttonWidth = Math.Max(1f, TextRenderer.MeasureText(DownloadText, smallFont).Width) + ScaleF(ButtonPaddingXDip) * 2f;
        var buttonRect = new RectangleF(right - buttonWidth, y, buttonWidth, buttonHeight);
        var totalHeight = Math.Max(ScaleF(MinHeightDip), y + buttonHeight + padY);

        return new CardLayout(totalHeight, badgeRect, sizeRect, titleRect, subtitleRect, previewRect, previewTextRect, buttonRect);
    }

    private void UpdatePreferredHeight()
    {
        if (_updatingHeight || IsDisposed || Width <= 0)
        {
            return;
        }

        var target = Math.Max(1, (int)Math.Round(BuildLayout(Theme).TotalHeight));
        if (Height == target)
        {
            return;
        }

        _updatingHeight = true;
        try
        {
            Height = target;
        }
        finally
        {
            _updatingHeight = false;
        }
    }

    private sealed class CardLayout
    {
        public CardLayout(
            float totalHeight,
            RectangleF badgeRect,
            RectangleF sizeRect,
            RectangleF titleRect,
            RectangleF subtitleRect,
            RectangleF previewRect,
            RectangleF previewTextRect,
            RectangleF buttonRect)
        {
            TotalHeight = totalHeight;
            BadgeRect = badgeRect;
            SizeRect = sizeRect;
            TitleRect = titleRect;
            SubtitleRect = subtitleRect;
            PreviewRect = previewRect;
            PreviewTextRect = previewTextRect;
            ButtonRect = buttonRect;
        }

        public float TotalHeight { get; }

        public RectangleF BadgeRect { get; }

        public RectangleF SizeRect { get; }

        public RectangleF TitleRect { get; }

        public RectangleF SubtitleRect { get; }

        public RectangleF PreviewRect { get; }

        public RectangleF PreviewTextRect { get; }

        public RectangleF ButtonRect { get; }
    }
}
