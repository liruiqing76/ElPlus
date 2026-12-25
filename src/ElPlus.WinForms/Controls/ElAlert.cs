using System.ComponentModel;
using System.Drawing;

namespace ElPlus.WinForms;

/// <summary>
/// WinForms 原生自绘警告提示，对应 Element Plus 的 <c>el-alert</c>。
/// 支持四种类型、标题 / 描述、图标与可关闭。
/// </summary>
public class ElAlert : ElControlBase
{
    private ElAlertType _type = ElAlertType.Info;
    private string? _title;
    private string? _description;
    private bool _closable;
    private bool _showIcon = true;
    private RectangleF _closeRect;

    /// <summary>初始化警告提示。</summary>
    public ElAlert()
    {
        TabStop = false;
        Size = new Size(320, 40);
        AccessibleRole = AccessibleRole.Alert;
    }

    /// <summary>提示类型，默认 <see cref="ElAlertType.Info"/>。</summary>
    [DefaultValue(ElAlertType.Info)]
    public ElAlertType Type
    {
        get => _type;
        set
        {
            _type = value;
            Invalidate();
        }
    }

    /// <summary>标题文本，默认 null。</summary>
    [DefaultValue(null)]
    public string? Title
    {
        get => _title;
        set
        {
            _title = value;
            UpdatePreferredHeight();
            Invalidate();
        }
    }

    /// <summary>辅助描述文本，默认 null。</summary>
    [DefaultValue(null)]
    public string? Description
    {
        get => _description;
        set
        {
            _description = value;
            UpdatePreferredHeight();
            Invalidate();
        }
    }

    /// <summary>是否显示关闭按钮，默认 false。</summary>
    [DefaultValue(false)]
    public bool Closable
    {
        get => _closable;
        set
        {
            _closable = value;
            Invalidate();
        }
    }

    /// <summary>是否显示前置图标，默认 true。</summary>
    [DefaultValue(true)]
    public bool ShowIcon
    {
        get => _showIcon;
        set
        {
            _showIcon = value;
            Invalidate();
        }
    }

    /// <summary>点击关闭按钮时触发。</summary>
    public event EventHandler? Close;

    private bool _center;
    private string? _closeText;
    private ElAlertEffect _effect = ElAlertEffect.Light;
    private string? _icon;

    /// <summary>标题与说明是否水平居中，默认 false。</summary>
    [DefaultValue(false)]
    public bool Center
    {
        get => _center;
        set
        {
            if (_center == value)
            {
                return;
            }

            _center = value;
            Invalidate();
        }
    }

    /// <summary>
    /// 关闭按钮文字，默认 null；为 null 时显示关闭图标 <c>×</c>，
    /// 非空时以文字替代图标（对应 Element Plus 的 <c>close-text</c>）。
    /// </summary>
    [DefaultValue(null)]
    public string? CloseText
    {
        get => _closeText;
        set
        {
            if (string.Equals(_closeText, value, StringComparison.Ordinal))
            {
                return;
            }

            _closeText = value;
            Invalidate();
        }
    }

    /// <summary>主题效果，默认 <see cref="ElAlertEffect.Light"/>（浅色底）；Dark 为深色底。</summary>
    [DefaultValue(ElAlertEffect.Light)]
    public ElAlertEffect Effect
    {
        get => _effect;
        set
        {
            if (_effect == value)
            {
                return;
            }

            _effect = value;
            Invalidate();
        }
    }

    /// <summary>
    /// 自定义类型图标字符，默认 null；为 null 时按 <see cref="Type"/> 使用内置符号
    /// （对应 Element Plus 的 <c>icon</c>）。
    /// </summary>
    [DefaultValue(null)]
    public string? Icon
    {
        get => _icon;
        set
        {
            var normalized = string.IsNullOrEmpty(value) ? null : value;
            if (string.Equals(_icon, normalized, StringComparison.Ordinal))
            {
                return;
            }

            _icon = normalized;
            Invalidate();
        }
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        UpdatePreferredHeight();
    }

    protected override void OnThemeChanged()
    {
        UpdatePreferredHeight();
        base.OnThemeChanged();
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (Closable && Enabled && _closeRect.Contains(e.Location))
        {
            Close?.Invoke(this, EventArgs.Empty);
        }
    }

    protected override void Render(Graphics g, ElWinTheme theme, RectangleF bounds)
    {
        var token = ResolveToken();
        var radius = ScaleF((float)theme.Scalar(ElTokenKeys.CornerRadiusBase));
        if (Effect == ElAlertEffect.Dark)
        {
            // Dark：类型色实底 + 反白文字，与 Element Plus 的 dark effect 一致。
            ElPainter.FillRounded(g, bounds, radius, theme.Color(token));
            ElPainter.DrawRounded(g, bounds, radius, theme.Color(token), 1f);
        }
        else
        {
            ElPainter.FillRounded(g, bounds, radius, theme.Color(token + "Light9"));
            ElPainter.DrawRounded(g, bounds, radius, theme.Color(token + "Light7"), 1f);
        }

        var titleColor = Effect == ElAlertEffect.Dark ? theme.Color("White") : theme.Color("TextPrimary");
        var bodyColor = Effect == ElAlertEffect.Dark ? theme.Color("White") : theme.Color("TextRegular");
        var closeColor = Effect == ElAlertEffect.Dark ? theme.Color("White") : theme.Color("TextSecondary");

        var padX = ScaleDip(12);
        var padY = ScaleDip(8);
        var left = bounds.X + padX;

        if (ShowIcon)
        {
            var iconSize = ScaleDip(20);
            var iconRect = new RectangleF(left, bounds.Y + padY, iconSize, iconSize);
            DrawIconWithCustom(g, theme, iconRect, token);
            left += iconSize + ScaleDip(8);
        }

        var right = bounds.Right - padX;
        if (Closable)
        {
            var closeText = string.IsNullOrEmpty(_closeText) ? null : _closeText;
            var closeSize = ScaleDip(18);
            if (closeText is null)
            {
                _closeRect = new RectangleF(bounds.Right - padX - closeSize, bounds.Y + padY, closeSize, closeSize);
                using var closeFont = theme.CreateFont((float)theme.Scalar(ElTokenKeys.FontSizeMedium), FontStyle.Regular, DpiScale);
                ElPainter.DrawText(
                    g,
                    "×",
                    Rectangle.Round(_closeRect),
                    closeFont,
                    closeColor,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
                right -= closeSize + ScaleDip(4);
            }
            else
            {
                using var closeFont = theme.CreateFont((float)theme.Scalar(ElTokenKeys.FontSizeSmall), FontStyle.Regular, DpiScale);
                var measured = TextRenderer.MeasureText(g, closeText, closeFont);
                var closeWidth = measured.Width + ScaleDip(8);
                _closeRect = new RectangleF(
                    bounds.Right - padX - closeWidth,
                    bounds.Y + (bounds.Height - closeSize) / 2f,
                    closeWidth,
                    closeSize);
                ElPainter.DrawText(
                    g,
                    closeText,
                    Rectangle.Round(_closeRect),
                    closeFont,
                    closeColor,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
                right -= closeWidth + ScaleDip(4);
            }
        }
        else
        {
            _closeRect = RectangleF.Empty;
        }

        var textLeft = (int)Math.Round(left);
        var textWidth = Math.Max(0, (int)Math.Round(right) - textLeft);
        var title = string.IsNullOrEmpty(_title) ? null : _title;
        var description = string.IsNullOrEmpty(_description) ? null : _description;
        var textAlign = Center ? TextFormatFlags.HorizontalCenter : TextFormatFlags.Left;
        var y = (int)Math.Round(bounds.Y + padY);
        using var titleFont = theme.CreateFont((float)theme.Scalar(ElTokenKeys.FontSizeBase), FontStyle.Bold, DpiScale);
        if (title is not null)
        {
            var titleHeight = (int)Math.Ceiling(22 * DpiScale);
            ElPainter.DrawText(
                g,
                title,
                new Rectangle(textLeft, y, textWidth, titleHeight),
                titleFont,
                titleColor,
                textAlign | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
            y += titleHeight;
        }

        if (description is not null)
        {
            using var descFont = theme.CreateFont((float)theme.Scalar(ElTokenKeys.FontSizeSmall), FontStyle.Regular, DpiScale);
            var descHeight = (int)Math.Ceiling(20 * DpiScale);
            ElPainter.DrawText(
                g,
                description,
                new Rectangle(textLeft, y, textWidth, descHeight),
                descFont,
                bodyColor,
                textAlign | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
        }
    }

    private static void DrawIcon(Graphics g, ElWinTheme theme, RectangleF rect, string token)
    {
        ElPainter.FillRounded(g, rect, rect.Width / 2f, theme.Color(token));
        using var font = theme.CreateFont((float)theme.Scalar(ElTokenKeys.FontSizeExtraSmall), FontStyle.Bold, rect.Width / 20f);
        var symbol = token switch
        {
            "Success" => "✓",
            "Warning" => "!",
            "Danger" => "×",
            _ => "i",
        };
        ElPainter.DrawText(
            g,
            symbol,
            Rectangle.Round(rect),
            font,
            theme.Color("White"),
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
    }

    /// <summary>绘制前置图标：优先使用自定义 <see cref="Icon"/>，否则按类型取内置符号。</summary>
    private void DrawIconWithCustom(Graphics g, ElWinTheme theme, RectangleF rect, string token)
    {
        if (string.IsNullOrEmpty(_icon))
        {
            DrawIcon(g, theme, rect, token);
            return;
        }

        ElPainter.FillRounded(g, rect, rect.Width / 2f, theme.Color(token));
        using var font = theme.CreateFont((float)theme.Scalar(ElTokenKeys.FontSizeExtraSmall), FontStyle.Bold, rect.Width / 20f);
        ElPainter.DrawText(
            g,
            _icon,
            Rectangle.Round(rect),
            font,
            theme.Color("White"),
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
    }

    private string ResolveToken() => Type switch
    {
        ElAlertType.Success => "Success",
        ElAlertType.Warning => "Warning",
        ElAlertType.Error => "Danger",
        _ => "Info",
    };

    private void UpdatePreferredHeight()
    {
        if (!IsHandleCreated || IsDisposed)
        {
            return;
        }

        var rows = (string.IsNullOrEmpty(_title) ? 0 : 22) + (string.IsNullOrEmpty(_description) ? 0 : 20);
        var content = rows == 0 ? 24 : rows;
        var height = Math.Max(36, content + 16);
        var pixels = ScaleDip(height);
        if (Height != pixels)
        {
            Height = pixels;
        }
    }
}
