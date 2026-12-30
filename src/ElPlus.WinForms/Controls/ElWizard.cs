using System.ComponentModel;
using System.Drawing;

namespace ElPlus.WinForms;

/// <summary>步骤向导容器（简版）。</summary>
public class ElWizard : ElControlBase
{
    private const float HeaderHeightDip = 40f;
    private const float FooterHeightDip = 48f;
    private const float PagePadXDip = 12f;
    private const float PagePadTopDip = 44f;
    private const float PagePadBottomDip = 52f;
    private const float ButtonWidthDip = 88f;
    private const float ButtonHeightDip = 32f;
    private const float ButtonGapDip = 12f;
    private const float FooterPadRightDip = 12f;
    private const float TitlePadXDip = 12f;
    private const float TitleTopDip = 10f;
    private const float TitleHeightDip = 24f;

    private readonly Panel _contentHost;
    private readonly Panel _footer;
    private readonly ElButton _prev;
    private readonly ElButton _next;
    private readonly List<Control> _pages = new();
    private int _index;

    /// <summary>初始化向导。</summary>
    public ElWizard()
    {
        Size = new Size(560, 260);
        _contentHost = new Panel { Dock = DockStyle.Fill };
        _footer = new Panel { Dock = DockStyle.Bottom };
        _prev = new ElButton();
        _next = new ElButton { Type = ElButtonType.Primary };
        _prev.Click += (_, _) => { if (_index > 0) { _index--; Sync(); } };
        _next.Click += (_, _) =>
        {
            if (_index < _pages.Count - 1) { _index++; Sync(); }
            else Finished?.Invoke(this, EventArgs.Empty);
        };
        _footer.Resize += (_, _) => LayoutFooter();
        _footer.Controls.Add(_prev);
        _footer.Controls.Add(_next);
        Controls.Add(_contentHost);
        Controls.Add(_footer);
        ApplyMetrics();
        Sync();
    }

    /// <summary>步骤页集合。</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public IList<Control> Pages => _pages;

    /// <summary>当前步骤索引。</summary>
    [Browsable(false)]
    public int SelectedIndex => _index;

    /// <summary>完成事件。</summary>
    public event EventHandler? Finished;

    /// <summary>添加步骤页。</summary>
    public void AddPage(Control page)
    {
        _pages.Add(page);
        if (_pages.Count == 1) { _index = 0; }
        Sync();
    }

    /// <inheritdoc />
    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        ApplyMetrics();
        LayoutFooter();
    }

    /// <inheritdoc />
    protected override void OnDpiChangedAfterParent(EventArgs e)
    {
        base.OnDpiChangedAfterParent(e);
        ApplyMetrics();
        LayoutFooter();
    }

    /// <inheritdoc />
    protected override void OnThemeChanged()
    {
        base.OnThemeChanged();
        ApplyMetrics();
        Invalidate();
    }

    /// <inheritdoc />
    protected override void OnLocaleChanged()
    {
        base.OnLocaleChanged();
        Sync();
    }

    private void ApplyMetrics()
    {
        var theme = Theme;
        _contentHost.Padding = new Padding(
            ScaleDip(PagePadXDip),
            ScaleDip(PagePadTopDip),
            ScaleDip(PagePadXDip),
            ScaleDip(PagePadBottomDip));
        _footer.Height = ScaleDip(FooterHeightDip);
        _contentHost.BackColor = theme.Color("BgBase");
        _footer.BackColor = theme.Color("BgBase");
        var width = ScaleDip(ButtonWidthDip);
        var height = ScaleDip(ButtonHeightDip);
        _prev.Size = new Size(width, height);
        _next.Size = new Size(width, height);
    }

    private void LayoutFooter()
    {
        var width = ScaleDip(ButtonWidthDip);
        var height = ScaleDip(ButtonHeightDip);
        var gap = ScaleDip(ButtonGapDip);
        var right = _footer.ClientSize.Width - ScaleDip(FooterPadRightDip);
        var top = Math.Max(0, (_footer.ClientSize.Height - height) / 2);
        _next.Location = new Point(Math.Max(0, right - width), top);
        _prev.Location = new Point(Math.Max(0, _next.Left - gap - width), top);
    }

    private void Sync()
    {
        _contentHost.Controls.Clear();
        if (_index >= 0 && _index < _pages.Count)
        {
            var p = _pages[_index];
            p.Dock = DockStyle.Fill;
            _contentHost.Controls.Add(p);
        }

        _prev.Enabled = _index > 0;
        _prev.Text = ElWinLocale.Current.Get("el.step.prev");
        _next.Text = _index >= _pages.Count - 1
            ? ElWinLocale.Current.Get("el.step.finish")
            : ElWinLocale.Current.Get("el.step.next");
        Invalidate();
    }

    /// <inheritdoc />
    protected override void Render(Graphics g, ElWinTheme theme, RectangleF bounds)
    {
        g.Clear(theme.Color("BgBase"));
        using var pen = new Pen(theme.Color("BorderLight"));
        g.DrawRectangle(pen, 0, 0, Width - 1, Height - 1);
        g.DrawLine(pen, 0, ScaleDip(HeaderHeightDip), Width, ScaleDip(HeaderHeightDip));
        g.DrawLine(pen, 0, Height - _footer.Height, Width, Height - _footer.Height);
        var font = theme.GetFont((float)theme.Scalar(ElTokenKeys.FontSizeSmall), FontStyle.Regular, DpiScale);
        var text = _pages.Count == 0
            ? ElWinLocale.Current.Format("el.step.format", 0, 0)
            : ElWinLocale.Current.Format("el.step.format", _index + 1, _pages.Count);
        ElPainter.DrawText(
            g,
            text,
            new Rectangle(ScaleDip(TitlePadXDip), ScaleDip(TitleTopDip), Width - ScaleDip(TitlePadXDip * 2), ScaleDip(TitleHeightDip)),
            font,
            theme.Color("TextSecondary"),
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
    }
}
