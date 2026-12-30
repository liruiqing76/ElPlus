using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Drawing;

namespace ElPlus.WinForms;

/// <summary>通知中心条目。</summary>
public sealed class ElNotificationItem
{
    /// <summary>标题。</summary>
    public string Title { get; set; } = string.Empty;
    /// <summary>内容。</summary>
    public string? Message { get; set; }
    /// <summary>时间文本。</summary>
    public string? Time { get; set; }
    /// <summary>是否已读。</summary>
    public bool IsRead { get; set; }
}

/// <summary>WinForms 通知中心（持久列表）。</summary>
public class ElNotificationCenter : ElControlBase
{
    private readonly FlowLayoutPanel _flow;
    private string _title = string.Empty;
    private string _emptyText = string.Empty;

    /// <summary>初始化通知中心。</summary>
    public ElNotificationCenter()
    {
        Size = new Size(320, 260);
        Items = new ObservableCollection<ElNotificationItem>();
        _flow = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoScroll = true,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            Padding = new Padding(0, 40, 0, 0),
            BackColor = Color.Transparent,
        };
        Controls.Add(_flow);
        Items.CollectionChanged += (_, _) => Rebuild();
    }

    /// <summary>标题，默认取 <see cref="ElWinLocale"/> 文案（中文为“通知中心”）。</summary>
    [DefaultValue("")]
    public string Title
    {
        get => _title.Length > 0 ? _title : ElWinLocale.Current.Get("el.notification.title");
        set
        {
            _title = value ?? string.Empty;
            Invalidate();
        }
    }

    /// <summary>空状态文本，默认取 <see cref="ElWinLocale"/> 文案（中文为“暂无通知”）。</summary>
    [DefaultValue("")]
    public string EmptyText
    {
        get => _emptyText.Length > 0 ? _emptyText : ElWinLocale.Current.Get("el.notification.empty");
        set
        {
            _emptyText = value ?? string.Empty;
            Invalidate();
        }
    }

    /// <summary>通知项集合。</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public ObservableCollection<ElNotificationItem> Items { get; }

    /// <summary>添加通知。</summary>
    public void Add(ElNotificationItem item)
    {
        Items.Insert(0, item);
    }

    /// <summary>全部标记已读。</summary>
    public void MarkAllRead()
    {
        foreach (var item in Items) item.IsRead = true;
        Rebuild();
    }

    /// <summary>清空。</summary>
    public void ClearItems() => Items.Clear();

    private void Rebuild()
    {
        _flow.SuspendLayout();
        _flow.Controls.Clear();
        foreach (var item in Items)
        {
            var panel = new Panel
            {
                Width = Math.Max(100, Width - 24),
                Height = 58,
                Margin = new Padding(8, 0, 8, 8),
                BackColor = Color.Transparent,
            };
            panel.Paint += (_, e) => PaintItem(e.Graphics, panel.ClientRectangle, item);
            _flow.Controls.Add(panel);
        }
        _flow.ResumeLayout();
        Invalidate();
    }

    private void PaintItem(Graphics g, Rectangle bounds, ElNotificationItem item)
    {
        var theme = Theme;
        using (var pen = new Pen(theme.Color("BorderLighter")))
            g.DrawLine(pen, bounds.Left, bounds.Bottom - 1, bounds.Right, bounds.Bottom - 1);
        var titleFont = theme.GetFont((float)theme.Scalar(ElTokenKeys.FontSizeBase), item.IsRead ? FontStyle.Regular : FontStyle.Bold, DpiScale);
        var small = theme.GetFont((float)theme.Scalar(ElTokenKeys.FontSizeSmall), FontStyle.Regular, DpiScale);
        ElPainter.DrawText(g, item.Title, new Rectangle(bounds.X, bounds.Y + 6, bounds.Width - 60, 20), titleFont, theme.Color("TextPrimary"), TextFormatFlags.Left | TextFormatFlags.EndEllipsis);
        ElPainter.DrawText(g, item.Time ?? string.Empty, new Rectangle(bounds.Right - 60, bounds.Y + 6, 56, 18), small, theme.Color("TextSecondary"), TextFormatFlags.Right | TextFormatFlags.EndEllipsis);
        ElPainter.DrawText(g, item.Message ?? string.Empty, new Rectangle(bounds.X, bounds.Y + 28, bounds.Width, 20), small, theme.Color("TextSecondary"), TextFormatFlags.Left | TextFormatFlags.EndEllipsis);
    }

    /// <inheritdoc />
    protected override void OnLocaleChanged()
    {
        base.OnLocaleChanged();
        Invalidate();
    }

    /// <inheritdoc />
    protected override void OnThemeChanged()
    {
        base.OnThemeChanged();
        _flow.BackColor = Theme.Color("BgBase");
        Rebuild();
    }

    /// <inheritdoc />
    protected override void Render(Graphics g, ElWinTheme theme, RectangleF bounds)
    {
        g.Clear(theme.Color("BgBase"));
        using (var pen = new Pen(theme.Color("BorderLight")))
            g.DrawRectangle(pen, 0, 0, Width - 1, Height - 1);
        using (var pen = new Pen(theme.Color("BorderLighter")))
            g.DrawLine(pen, 0, 40, Width, 40);
        var font = theme.GetFont((float)theme.Scalar(ElTokenKeys.FontSizeMedium), FontStyle.Bold, DpiScale);
        ElPainter.DrawText(g, Title, new Rectangle(12, 10, Width - 24, 24), font, theme.Color("TextPrimary"), TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
        if (Items.Count == 0)
        {
            var small = theme.GetFont((float)theme.Scalar(ElTokenKeys.FontSizeSmall), FontStyle.Regular, DpiScale);
            ElPainter.DrawText(g, EmptyText, new Rectangle(0, 40, Width, Height - 40), small, theme.Color("TextSecondary"), TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        }
    }
}
