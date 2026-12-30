using System.Collections;
using System.ComponentModel;
using System.Drawing;

namespace ElPlus.WinForms;

/// <summary>主题化列表框（WinForms 首版）。</summary>
public class ElListBox : ElControlBase
{
    private const float ItemHeightDip = 28f;
    private const float ItemPadXDip = 8f;

    private readonly ListBox _listBox;
    private readonly Label _emptyLabel;
    private readonly IList _itemsAdapter;
    private string _emptyText = string.Empty;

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
        _listBox.DataSourceChanged += (_, _) => SyncEmptyState();
        _listBox.Invalidated += (_, _) => SyncEmptyState();
        _listBox.Paint += (_, _) => SyncEmptyState();
        _emptyLabel = new Label
        {
            Dock = DockStyle.Fill,
            AutoSize = false,
            TextAlign = ContentAlignment.MiddleCenter,
            Visible = false,
            UseMnemonic = false,
        };
        _itemsAdapter = new EmptyStateAwareItems(_listBox, SyncEmptyState);
        Controls.Add(_listBox);
        Controls.Add(_emptyLabel);
        SyncEmptyState();
    }

    /// <summary>数据源。</summary>
    [DefaultValue(null)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public object? DataSource
    {
        get => _listBox.DataSource;
        set
        {
            _listBox.DataSource = value;
            SyncEmptyState();
        }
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
    public IList Items => _itemsAdapter;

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

    /// <summary>空状态文本，默认取 <see cref="ElWinLocale"/> 文案（中文为“暂无数据”）。</summary>
    [DefaultValue("")]
    public string EmptyText
    {
        get => _emptyText.Length > 0 ? _emptyText : ElWinLocale.Current.EmptyText;
        set
        {
            _emptyText = value ?? string.Empty;
            SyncEmptyState();
            Invalidate();
        }
    }

    /// <summary>选择变化事件。</summary>
    public event EventHandler? SelectedIndexChanged;

    /// <summary>空态叠加文本当前是否可见（用于测试与诊断）。</summary>
    internal bool EmptyStateVisible => _emptyLabel.Visible;

    /// <summary>空态叠加文本当前实际显示文案（用于测试与诊断）。</summary>
    internal string EmptyStateText => _emptyLabel.Text;



    /// <inheritdoc />
    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        ApplyTheme();
        SyncEmptyState();
    }

    /// <inheritdoc />
    protected override void OnThemeChanged()
    {
        base.OnThemeChanged();
        ApplyTheme();
        SyncEmptyState();
    }

    /// <inheritdoc />
    protected override void OnLocaleChanged()
    {
        base.OnLocaleChanged();
        SyncEmptyState();
    }

    /// <inheritdoc />
    protected override void OnDpiChangedAfterParent(EventArgs e)
    {
        base.OnDpiChangedAfterParent(e);
        ApplyTheme();
        SyncEmptyState();
    }

    /// <inheritdoc />
    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        SyncEmptyState();
    }

    /// <inheritdoc />
    protected override void Render(Graphics g, ElWinTheme theme, RectangleF bounds)
    {
    }

    private void ApplyTheme()
    {
        var theme = Theme;
        var baseFont = theme.GetFont((float)theme.Scalar(ElTokenKeys.FontSizeBase), FontStyle.Regular, DpiScale);
        var smallFont = theme.GetFont((float)theme.Scalar(ElTokenKeys.FontSizeSmall), FontStyle.Regular, DpiScale);
        _listBox.BackColor = theme.Color("BgBase");
        _listBox.ForeColor = theme.Color("TextRegular");
        _listBox.Font = baseFont;
        var itemHeight = ScaleDip(ItemHeightDip);
        if (_listBox.ItemHeight != itemHeight)
        {
            _listBox.ItemHeight = itemHeight;
        }

        _emptyLabel.BackColor = theme.Color("BgBase");
        _emptyLabel.ForeColor = theme.Color("TextSecondary");
        _emptyLabel.Font = smallFont;
        _emptyLabel.Text = EmptyText;
    }

    private void SyncEmptyState()
    {
        if (IsDisposed || _emptyLabel.IsDisposed)
        {
            return;
        }

        var empty = _listBox.Items.Count == 0;
        if (empty)
        {
            _emptyLabel.Text = EmptyText;
            if (!_emptyLabel.Visible)
            {
                _emptyLabel.Visible = true;
                _emptyLabel.BringToFront();
            }
        }
        else
        {
            _emptyLabel.Visible = false;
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
        var padX = ScaleDip(ItemPadXDip);
        var rect = new Rectangle(e.Bounds.X + padX, e.Bounds.Y, Math.Max(0, e.Bounds.Width - padX * 2), e.Bounds.Height);
        ElPainter.DrawText(e.Graphics, text, rect, font, fore, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
    }

    private sealed class EmptyStateAwareItems : IList
    {
        private readonly ListBox _owner;
        private readonly Action _changed;

        public EmptyStateAwareItems(ListBox owner, Action changed)
        {
            _owner = owner;
            _changed = changed;
        }

        private ListBox.ObjectCollection Inner => _owner.Items;

        public object? this[int index]
        {
            get => Inner[index];
            set
            {
                Inner[index] = value!;
                _changed();
            }
        }

        public bool IsFixedSize => false;

        public bool IsReadOnly => Inner.IsReadOnly;

        public int Count => Inner.Count;

        public bool IsSynchronized => false;

        public object SyncRoot => this;

        public int Add(object? value)
        {
            var index = Inner.Add(value!);
            _changed();
            return index;
        }

        public void Clear()
        {
            Inner.Clear();
            _changed();
        }

        public bool Contains(object? value) => Inner.Contains(value!);

        public void CopyTo(Array array, int index)
        {
            for (var i = 0; i < Inner.Count; i++)
            {
                array.SetValue(Inner[i], index + i);
            }
        }

        public IEnumerator GetEnumerator() => Inner.GetEnumerator();

        public int IndexOf(object? value) => Inner.IndexOf(value!);

        public void Insert(int index, object? value)
        {
            Inner.Insert(index, value!);
            _changed();
        }

        public void Remove(object? value)
        {
            Inner.Remove(value!);
            _changed();
        }

        public void RemoveAt(int index)
        {
            Inner.RemoveAt(index);
            _changed();
        }
    }

}
