using System.ComponentModel;
using System.Drawing;

namespace ElPlus.WinForms;

/// <summary>
/// WinForms 面包屑导航，对应 Element Plus 的 <c>el-breadcrumb</c>。
/// 按顺序绘制条目与分隔符，最后一项使用主文本色加粗，点击条目触发 <see cref="ItemClick"/>。
/// </summary>
public class ElBreadcrumb : ElControlBase
{
    private readonly List<ElBreadcrumbItem> _items = new();
    private readonly List<RectangleF> _itemRects = new();
    private string _separator = "/";
    private string? _separatorIcon;
    private int _hoverIndex = -1;

    /// <summary>初始化面包屑。</summary>
    public ElBreadcrumb()
    {
        Size = new Size(320, 26);
        AccessibleRole = AccessibleRole.StaticText;
    }

    /// <summary>面包屑条目列表。</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public IList<ElBreadcrumbItem> Items => _items;

    /// <summary>分隔符文本，默认“/”。</summary>
    [DefaultValue("/")]
    public string Separator
    {
        get => _separator;
        set
        {
            _separator = string.IsNullOrEmpty(value) ? "/" : value;
            Invalidate();
        }
    }

    /// <summary>
    /// 分隔符图标（字形字符串），默认 null。
    /// 对齐 WPF ElBreadcrumb.SeparatorIcon（WPF 用 <c>Geometry</c>，WinForms 用字形文本）；
    /// 非 null 时优先于 <see cref="Separator"/> 显示，宽度按该字形测量。
    /// </summary>
    [DefaultValue(null)]
    public string? SeparatorIcon
    {
        get => _separatorIcon;
        set
        {
            if (string.Equals(_separatorIcon, value, StringComparison.Ordinal))
            {
                return;
            }

            _separatorIcon = string.IsNullOrEmpty(value) ? null : value;
            Invalidate();
        }
    }

    /// <summary>实际绘制的分隔符：有图标时用图标，否则用文本。</summary>
    private string EffectiveSeparator => _separatorIcon ?? _separator;

    /// <summary>点击某个条目时触发，参数为被点击的条目。</summary>
    public event EventHandler<ElBreadcrumbItem>? ItemClick;

    /// <summary>最近一次绘制后各条目的命中矩形（供测试定位）。</summary>
    internal IReadOnlyList<RectangleF> ItemRects => _itemRects;

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        var index = HitTest(e.Location);
        if (index != _hoverIndex)
        {
            _hoverIndex = index;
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
        if (!Enabled || e.Button != MouseButtons.Left)
        {
            return;
        }

        var index = HitTest(e.Location);
        if (index >= 0 && index < _items.Count)
        {
            ItemClick?.Invoke(this, _items[index]);
        }
    }

    protected override void Render(Graphics g, ElWinTheme theme, RectangleF bounds)
    {
        _itemRects.Clear();
        var disabled = !Enabled;
        var y = bounds.Y + (bounds.Height - ScaleF(20)) / 2f;
        using var baseFont = theme.CreateFont((float)theme.Scalar(ElTokenKeys.FontSizeBase), FontStyle.Regular, DpiScale);
        using var boldFont = theme.CreateFont((float)theme.Scalar(ElTokenKeys.FontSizeBase), FontStyle.Bold, DpiScale);
        var x = bounds.X + ScaleF(2);
        for (var i = 0; i < _items.Count; i++)
        {
            var item = _items[i];
            var isLast = i == _items.Count - 1;
            var font = isLast ? boldFont : baseFont;
            var text = item.Text ?? string.Empty;
            var size = ElPainter.MeasureText(text, font);
            var rect = new RectangleF(x, y, size.Width + ScaleF(2), ScaleF(20));
            _itemRects.Add(rect);

            var color = disabled
                ? theme.Color("DisabledText")
                : isLast
                    ? theme.Color("TextPrimary")
                    : i == _hoverIndex ? theme.Color("Primary") : theme.Color("TextRegular");
            ElPainter.DrawText(
                g,
                text,
                Rectangle.Round(rect),
                font,
                color,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);

            x = rect.Right;
            if (!isLast)
            {
                var sepText = EffectiveSeparator;
                var sepSize = ElPainter.MeasureText(sepText, baseFont);
                var sepWidth = Math.Max(sepSize.Width + ScaleF(12), ScaleF(18));
                var sepRect = new RectangleF(x, y, sepWidth, ScaleF(20));
                ElPainter.DrawText(
                    g,
                    sepText,
                    Rectangle.Round(sepRect),
                    baseFont,
                    theme.Color("TextPlaceholder"),
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
                x += sepWidth;
            }
        }
    }

    private int HitTest(Point point)
    {
        for (var i = 0; i < _itemRects.Count; i++)
        {
            if (_itemRects[i].Contains(point))
            {
                return i;
            }
        }

        return -1;
    }
}
