using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace ElPlus.WinForms;

/// <summary>
/// WinForms 版 AI 上下文用量计：标题、已用量 / 上限、百分比与圆角进度条。
/// <para>
/// <see cref="Used"/> 与 <see cref="Limit"/> 变化时自动计算 <see cref="Ratio"/>、<see cref="DisplayText"/>、<see cref="PercentText"/>
/// 与 <see cref="State"/>（按 <see cref="WarningThreshold"/> / <see cref="DangerThreshold"/> 阈值分三档）；
/// 状态到进度条 / 百分比颜色的映射由 <see cref="GetStateVisual"/> 完成。
/// </para>
/// </summary>
public class ElContextMeter : ElControlBase
{
    private const float CardPaddingXDip = 12f;
    private const float CardPaddingYDip = 10f;
    private const float CardPaddingBottomDip = 12f;
    private const float BorderWidthDip = 1f;
    private const float ValueGapDip = 8f;
    private const float PercentGapDip = 10f;
    private const float BarMarginDip = 8f;
    private const float BarHeightDip = 8f;

    private string _title = string.Empty;
    private int _used;
    private int _limit;
    private double _warningThreshold = 0.75d;
    private double _dangerThreshold = 0.9d;
    private double _ratio;
    private ElContextMeterState _state = ElContextMeterState.Normal;
    private string _displayText = "0";
    private string _percentText = "--";

    /// <summary>初始化上下文用量计。</summary>
    public ElContextMeter()
    {
        AccessibleRole = AccessibleRole.ProgressBar;
        TabStop = false;
        Size = new Size(360, 58);
        UpdateDerived();
    }

    /// <summary>标题，默认取 <see cref="ElWinLocale"/> 文案（中文为“上下文用量”）。</summary>
    [DefaultValue("")]
    public string Title
    {
        get => _title.Length > 0 ? _title : ElWinLocale.Current.Get("el.ai.context.title");
        set
        {
            var next = value ?? string.Empty;
            if (_title == next)
            {
                return;
            }

            _title = next;
            Invalidate();
        }
    }

    /// <summary>已用 token（或字符）数，默认 0；负值按 0 处理。</summary>
    [DefaultValue(0)]
    public int Used
    {
        get => _used;
        set
        {
            var next = value < 0 ? 0 : value;
            if (_used == next)
            {
                return;
            }

            _used = next;
            UpdateDerived();
            Invalidate();
        }
    }

    /// <summary>上限（0 表示未设置上限，此时比例为 0 且状态恒为正常）。</summary>
    [DefaultValue(0)]
    public int Limit
    {
        get => _limit;
        set
        {
            var next = value < 0 ? 0 : value;
            if (_limit == next)
            {
                return;
            }

            _limit = next;
            UpdateDerived();
            Invalidate();
        }
    }

    /// <summary>警告阈值（占上限的比例），默认 0.75；达到该值进入 <see cref="ElContextMeterState.Warning"/>。</summary>
    [DefaultValue(0.75d)]
    public double WarningThreshold
    {
        get => _warningThreshold;
        set
        {
            if (_warningThreshold.Equals(value))
            {
                return;
            }

            _warningThreshold = value;
            UpdateDerived();
            Invalidate();
        }
    }

    /// <summary>危险阈值（占上限的比例），默认 0.9；达到该值进入 <see cref="ElContextMeterState.Danger"/>。</summary>
    [DefaultValue(0.9d)]
    public double DangerThreshold
    {
        get => _dangerThreshold;
        set
        {
            if (_dangerThreshold.Equals(value))
            {
                return;
            }

            _dangerThreshold = value;
            UpdateDerived();
            Invalidate();
        }
    }

    /// <summary>当前用量比例（0–1，只读）；未设置上限时为 0。</summary>
    public double Ratio => _ratio;

    /// <summary>当前用量状态（正常 / 警告 / 危险，只读）。</summary>
    public ElContextMeterState State => _state;

    /// <summary>已用量 / 上限文本（只读）；未设置上限时仅显示已用量。</summary>
    public string DisplayText => _displayText;

    /// <summary>百分比文本（只读，如“42%”）；未设置上限时为“--”。</summary>
    public string PercentText => _percentText;

    /// <summary>取用量状态对应的语义颜色（进度条与百分比文本使用）。</summary>
    internal static Color GetStateVisual(ElWinTheme theme, ElContextMeterState state) => state switch
    {
        ElContextMeterState.Warning => theme.Color("Warning"),
        ElContextMeterState.Danger => theme.Color("Danger"),
        _ => theme.Color("Primary"),
    };

    /// <inheritdoc />
    protected override void OnLocaleChanged()
    {
        base.OnLocaleChanged();
        Invalidate();
    }

    /// <inheritdoc />
    protected override void Render(Graphics g, ElWinTheme theme, RectangleF bounds)
    {
        g.SmoothingMode = SmoothingMode.AntiAlias;
        var radius = ScaleF((float)theme.Scalar(ElTokenKeys.CornerRadiusBase));
        var cardRect = new RectangleF(bounds.X, bounds.Y, Math.Max(1f, bounds.Width), Math.Max(1f, bounds.Height));
        ElPainter.FillRounded(g, cardRect, radius, Enabled ? theme.Color("BgBase") : theme.Color("DisabledBg"));
        ElPainter.DrawRounded(
            g,
            cardRect,
            radius,
            Enabled ? theme.Color("BorderLighter") : theme.Color("DisabledBorder"),
            ScaleF(BorderWidthDip));

        var titleFont = theme.GetFont((float)theme.Scalar(ElTokenKeys.FontSizeSmall), FontStyle.Bold, DpiScale);
        var valueFont = theme.GetFont((float)theme.Scalar(ElTokenKeys.FontSizeExtraSmall), FontStyle.Regular, DpiScale);
        var percentFont = theme.GetFont((float)theme.Scalar(ElTokenKeys.FontSizeSmall), FontStyle.Bold, DpiScale);
        var padX = ScaleF(CardPaddingXDip);
        var padTop = ScaleF(CardPaddingYDip);
        var left = bounds.X + padX;
        var right = Math.Max(left + 1f, bounds.Right - padX);
        var headerHeight = Math.Max(titleFont.Height, Math.Max(valueFont.Height, percentFont.Height));
        var headerTop = bounds.Y + padTop;
        var stateColor = Enabled ? GetStateVisual(theme, State) : theme.Color("DisabledText");

        var percentWidth = Math.Min(
            Math.Max(1f, right - left),
            Math.Max(1f, TextRenderer.MeasureText(PercentText, percentFont).Width));
        var percentRect = new RectangleF(right - percentWidth, headerTop, percentWidth, headerHeight);
        ElPainter.DrawText(
            g,
            PercentText,
            Rectangle.Round(percentRect),
            percentFont,
            stateColor,
            TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);

        var valueWidth = DisplayText.Length == 0
            ? 0f
            : Math.Max(1f, TextRenderer.MeasureText(DisplayText, valueFont).Width);
        var valueRight = percentRect.X - ScaleF(PercentGapDip);
        var valueRect = RectangleF.Empty;
        var titleRight = right;
        if (valueWidth > 0f)
        {
            var valueLeft = Math.Max(left, valueRight - valueWidth);
            valueRect = new RectangleF(valueLeft, headerTop, Math.Max(0f, valueRight - valueLeft), headerHeight);
            titleRight = valueLeft - ScaleF(ValueGapDip);
            ElPainter.DrawText(
                g,
                DisplayText,
                Rectangle.Round(valueRect),
                valueFont,
                Enabled ? theme.Color("TextSecondary") : theme.Color("DisabledText"),
                TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
        }

        var titleWidth = Math.Max(0f, titleRight - left);
        if (titleWidth > 0f)
        {
            ElPainter.DrawText(
                g,
                Title,
                new Rectangle((int)Math.Round(left), (int)Math.Round(headerTop), (int)Math.Floor(titleWidth), headerHeight),
                titleFont,
                Enabled ? theme.Color("TextPrimary") : theme.Color("DisabledText"),
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        }

        var barHeight = ScaleF(BarHeightDip);
        var barY = headerTop + headerHeight + ScaleF(BarMarginDip);
        var availableBottom = bounds.Bottom - ScaleF(CardPaddingBottomDip);
        if (barY + barHeight > availableBottom)
        {
            barY = Math.Max(headerTop + headerHeight, bounds.Bottom - ScaleF(CardPaddingBottomDip) - barHeight);
        }

        var barRect = new RectangleF(left, barY, Math.Max(1f, right - left), barHeight);
        var trackRadius = Math.Min(radius, barHeight / 2f);
        ElPainter.FillRounded(g, barRect, trackRadius, Enabled ? theme.Color("FillLighter") : theme.Color("DisabledBg"));
        var fillWidth = barRect.Width * (float)Ratio;
        if (fillWidth > 0.5f)
        {
            var fillRect = new RectangleF(barRect.X, barRect.Y, Math.Max(1f, fillWidth), barHeight);
            var fillRadius = Math.Min(trackRadius, Math.Min(fillRect.Width / 2f, barHeight / 2f));
            ElPainter.FillRounded(g, fillRect, fillRadius, stateColor);
        }
    }

    private void UpdateDerived()
    {
        var ratio = _limit > 0 ? ElMath.Clamp((double)_used / _limit, 0d, 1d) : 0d;
        _ratio = ratio;
        _state = _limit <= 0
            ? ElContextMeterState.Normal
            : ratio >= _dangerThreshold
                ? ElContextMeterState.Danger
                : ratio >= _warningThreshold
                    ? ElContextMeterState.Warning
                    : ElContextMeterState.Normal;
        _displayText = _limit > 0
            ? $"{_used:N0} / {_limit:N0}"
            : $"{_used:N0}";
        _percentText = _limit > 0
            ? $"{Math.Round(ratio * 100, MidpointRounding.AwayFromZero)}%"
            : "--";
    }
}
