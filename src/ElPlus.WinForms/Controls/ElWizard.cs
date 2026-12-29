using System.ComponentModel;
using System.Drawing;

namespace ElPlus.WinForms;

/// <summary>步骤向导容器（简版）。</summary>
public class ElWizard : ElControlBase
{
    private readonly Panel _contentHost;
    private readonly ElButton _prev;
    private readonly ElButton _next;
    private readonly List<Control> _pages = new();
    private int _index;

    /// <summary>初始化向导。</summary>
    public ElWizard()
    {
        Size = new Size(560, 260);
        _contentHost = new Panel { Dock = DockStyle.Fill, Padding = new Padding(12, 44, 12, 52) };
        var footer = new Panel { Dock = DockStyle.Bottom, Height = 48 };
        _prev = new ElButton { Text = "上一步", Width = 88, Left = Width - 200, Top = 8, Anchor = AnchorStyles.Top | AnchorStyles.Right };
        _next = new ElButton { Text = "下一步", Width = 88, Left = Width - 100, Top = 8, Anchor = AnchorStyles.Top | AnchorStyles.Right, Type = ElButtonType.Primary };
        _prev.Click += (_, _) => { if (_index > 0) { _index--; Sync(); } };
        _next.Click += (_, _) =>
        {
            if (_index < _pages.Count - 1) { _index++; Sync(); }
            else Finished?.Invoke(this, EventArgs.Empty);
        };
        footer.Controls.Add(_prev);
        footer.Controls.Add(_next);
        Controls.Add(_contentHost);
        Controls.Add(footer);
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
        _next.Text = _index >= _pages.Count - 1 ? "完成" : "下一步";
        Invalidate();
    }

    /// <inheritdoc />
    protected override void Render(Graphics g, ElWinTheme theme, RectangleF bounds)
    {
        g.Clear(theme.Color("BgBase"));
        using var pen = new Pen(theme.Color("BorderLight"));
        g.DrawRectangle(pen, 0, 0, Width - 1, Height - 1);
        g.DrawLine(pen, 0, 40, Width, 40);
        g.DrawLine(pen, 0, Height - 48, Width, Height - 48);
        var font = theme.GetFont((float)theme.Scalar(ElTokenKeys.FontSizeSmall), FontStyle.Regular, DpiScale);
        var text = _pages.Count == 0 ? "步骤 0/0" : $"步骤 {_index + 1}/{_pages.Count}";
        ElPainter.DrawText(g, text, new Rectangle(12, 10, Width - 24, 24), font, theme.Color("TextSecondary"), TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
    }
}
