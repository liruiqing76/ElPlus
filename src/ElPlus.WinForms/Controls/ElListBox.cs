using System.Collections;
using System.ComponentModel;
using System.Drawing;

namespace ElPlus.WinForms;

/// <summary>主题化列表框（WinForms 首版）。</summary>
public class ElListBox : ElControlBase
{
    private readonly ListBox _listBox;
    private string _emptyText = "暂无数据";

    /// <summary>初始化列表框。</summary>
    public ElListBox()
    {
        Size = new Size(240, 200);
        _listBox = new ListBox
        {
            Dock = DockStyle.Fill,
            BorderStyle = BorderStyle.None,
            IntegralHeight = false,
            DrawMode = DrawMode.OwnerDrawFixed,
            ItemHeight = 28,
        };
        _listBox.DrawItem += OnDrawItem;
        _listBox.SelectedIndexChanged += (_, _) => SelectedIndexChanged?.Invoke(this, EventArgs.Empty);
        Controls.Add(_listBox);
    }

    /// <summary>数据源。</summary>
    [DefaultValue(null)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public object? DataSource
    {
        get => _listBox.DataSource;
        set => _listBox.DataSource = value;
    }

    /// <summary>显示成员。</summary>
    [DefaultValue("")]
    public string DisplayMember
    {
        get => _listBox.DisplayMember;
        set => _listBox.DisplayMember = value ?? string.Empty;
    }

    /// <summary>项集合（非 DataSource 模式）。</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public IList Items => _listBox.Items;

    /// <summary>选中项。</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public object? SelectedItem
    {
        get => _listBox.SelectedItem;
        set => _listBox.SelectedItem = value;
    }

    /// <summary>选中索引。</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public int SelectedIndex
    {
        get => _listBox.SelectedIndex;
        set => _listBox.SelectedIndex = value;
    }

    /// <summary>空状态文本。</summary>
    [DefaultValue("暂无数据")]
    public string EmptyText
    {
        get => _emptyText;
        set { _emptyText = value ?? string.Empty; Invalidate(); }
    }

    /// <summary>选择变化事件。</summary>
    public event EventHandler? SelectedIndexChanged;

    /// <inheritdoc />
    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var theme = Theme;
        _listBox.BackColor = theme.Color("BgBase");
        _listBox.ForeColor = theme.Color("TextRegular");
        if (_listBox.Items.Count == 0)
        {
            var font = theme.GetFont((float)theme.Scalar(ElTokenKeys.FontSizeSmall), FontStyle.Regular, DpiScale);
            ElPainter.DrawText(e.Graphics, _emptyText, ClientRectangle, font, theme.Color("TextSecondary"),
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
        }
    }

    private void OnDrawItem(object? sender, DrawItemEventArgs e)
    {
        e.DrawBackground();
        if (e.Index < 0) return;
        var theme = Theme;
        var selected = (e.State & DrawItemState.Selected) == DrawItemState.Selected;
        var back = selected ? theme.Color("PrimaryLight9") : theme.Color("BgBase");
        var fore = selected ? theme.Color("Primary") : theme.Color("TextRegular");
        using (var brush = new SolidBrush(back)) e.Graphics.FillRectangle(brush, e.Bounds);
        var text = _listBox.GetItemText(_listBox.Items[e.Index]);
        var font = theme.GetFont((float)theme.Scalar(ElTokenKeys.FontSizeBase), FontStyle.Regular, DpiScale);
        var rect = new Rectangle(e.Bounds.X + 8, e.Bounds.Y, Math.Max(0, e.Bounds.Width - 16), e.Bounds.Height);
        ElPainter.DrawText(e.Graphics, text, rect, font, fore, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
    }

    /// <inheritdoc />
    protected override void Render(Graphics g, ElWinTheme theme, RectangleF bounds)
    {
    }
}
