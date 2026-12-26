using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace ElPlus.WinForms;

/// <summary>会话列表条目数据。</summary>
public class ElMsgEntry
{
    /// <summary>初始化会话条目。</summary>
    /// <param name="name">会话名称（同时作为头像首字来源）。</param>
    /// <param name="preview">最后一条消息预览。</param>
    /// <param name="time">时间文本（如 14:30）。</param>
    public ElMsgEntry(string name, string preview, string? time = null)
    {
        Name = name;
        Preview = preview;
        Time = time;
    }

    /// <summary>会话名称。</summary>
    public string Name { get; set; }

    /// <summary>最后一条消息预览（单行省略）。</summary>
    public string Preview { get; set; }

    /// <summary>时间文本；null 不显示。</summary>
    public string? Time { get; set; }

    /// <summary>未读数；0 不显示徽标。</summary>
    public int Unread { get; set; }
}

/// <summary>会话条目集合：增删改时通知宿主重建条目。</summary>
public class ElMsgEntryCollection : Collection<ElMsgEntry>
{
    private readonly ElMsgList? _owner;

    /// <summary>初始化集合（内部绑定宿主控件）。</summary>
    public ElMsgEntryCollection(ElMsgList? owner) => _owner = owner;

    /// <inheritdoc />
    protected override void ClearItems()
    {
        base.ClearItems();
        _owner?.RebuildEntries();
    }

    /// <inheritdoc />
    protected override void InsertItem(int index, ElMsgEntry item)
    {
        base.InsertItem(index, item);
        _owner?.RebuildEntries();
    }

    /// <inheritdoc />
    protected override void RemoveItem(int index)
    {
        base.RemoveItem(index);
        _owner?.RebuildEntries();
    }

    /// <inheritdoc />
    protected override void SetItem(int index, ElMsgEntry item)
    {
        base.SetItem(index, item);
        _owner?.RebuildEntries();
    }
}

/// <summary>
/// WinForms 会话消息列表（P4 超集扩围）：头像 + 名称 + 最后消息预览 + 时间 + 未读徽标，
/// 支持选中态与点击事件；颜色走主题令牌，深浅主题切换即时重绘。
/// </summary>
public class ElMsgList : ElControlBase
{
    private const float EntryHeightDip = 56f;
    private const float AvatarDip = 36f;

    private readonly FlowLayoutPanel _flow;
    private ElMsgEntryCollection _items;
    private int _selectedIndex = -1;

    /// <summary>初始化会话列表。默认尺寸 280×420 DIP。</summary>
    public ElMsgList()
    {
        TabStop = false;
        Size = new Size(ScaleDip(280), ScaleDip(420));
        DoubleBuffered = true;
        _items = new ElMsgEntryCollection(this);
        _flow = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            AutoScroll = true,
            BackColor = Color.Transparent,
        };
        Controls.Add(_flow);
    }

    /// <summary>会话条目集合；增删会自动重建条目。</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
    public ElMsgEntryCollection Items
    {
        get => _items;
        set
        {
            _items = value ?? new ElMsgEntryCollection(this);
            RebuildEntries();
        }
    }

    /// <summary>选中条目索引；-1 表示无选中。赋值会刷新选中态。</summary>
    [DefaultValue(-1)]
    public int SelectedIndex
    {
        get => _selectedIndex;
        set
        {
            _selectedIndex = ElMath.Clamp(value, -1, _items.Count - 1);
            SyncSelection();
        }
    }

    /// <summary>点击条目时发生（参数为条目索引）。</summary>
    public event EventHandler<int>? ItemClicked;

    /// <summary>重建全部条目子控件。</summary>
    internal void RebuildEntries()
    {
        if (!IsHandleCreated || IsDisposed)
        {
            return;
        }

        _flow.SuspendLayout();
        _flow.Controls.Clear();
        var width = Math.Max(120, _flow.ClientSize.Width - SystemInformation.VerticalScrollBarWidth);
        for (var i = 0; i < _items.Count; i++)
        {
            var entry = _items[i];
            var view = new ElMsgEntryView(entry, i)
            {
                Width = width,
                Height = (int)ScaleF(EntryHeightDip),
                Margin = new Padding(0),
                BackColor = Color.Transparent,
                Selected = i == _selectedIndex,
            };
            view.Click += (_, _) =>
            {
                SelectedIndex = i;
                ItemClicked?.Invoke(this, i);
            };
            _flow.Controls.Add(view);
        }

        _flow.ResumeLayout();
    }

    private void SyncSelection()
    {
        for (var i = 0; i < _flow.Controls.Count; i++)
        {
            if (_flow.Controls[i] is ElMsgEntryView view)
            {
                view.Selected = i == _selectedIndex;
                view.Invalidate();
            }
        }
    }

    /// <inheritdoc />
    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        RebuildEntries();
    }

    /// <inheritdoc />
    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        RebuildEntries();
    }

    /// <inheritdoc />
    protected override void OnThemeChanged()
    {
        base.OnThemeChanged();
        RebuildEntries();
        Invalidate();
    }

    /// <inheritdoc />
    protected override void Render(Graphics g, ElWinTheme theme, RectangleF bounds)
    {
        // 背景由 _flow 承载
    }

    private sealed class ElMsgEntryView : ElControlBase
    {
        private readonly ElMsgEntry _entry;
        private readonly int _index;

        public ElMsgEntryView(ElMsgEntry entry, int index)
        {
            _entry = entry;
            _index = index;
            TabStop = false;
        }

        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public bool Selected { get; set; }

        protected override void OnClick(EventArgs e)
        {
            base.OnClick(e);
            OnClickCore(EventArgs.Empty);
        }

        /// <summary>触发宿主 Click 冒泡（Panel 内子控件点击转发）。</summary>
        private void OnClickCore(EventArgs e) => base.OnClick(e);

        protected override void Render(Graphics g, ElWinTheme theme, RectangleF bounds)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            if (Selected)
            {
                using var selectedBrush = new SolidBrush(theme.Color("Fill"));
                g.FillRectangle(selectedBrush, bounds);
                using var indicator = new SolidBrush(theme.Color("Primary"));
                g.FillRectangle(indicator, bounds.X, bounds.Y, ScaleF(3f), bounds.Height);
            }

            var avatar = ScaleF(AvatarDip);
            var avatarRect = new RectangleF(bounds.X + ScaleF(10f), bounds.Y + (bounds.Height - avatar) / 2f, avatar, avatar);
            var avatarColor = ChartPalette.Derive(theme.Color("Primary"), Math.Abs(_entry.Name.GetHashCode()) % 8);
            using (var brush = new SolidBrush(avatarColor))
            {
                g.FillEllipse(brush, avatarRect);
            }

            var initial = string.IsNullOrEmpty(_entry.Name) ? "?" : _entry.Name.Substring(0, 1);
            using var avatarFont = theme.CreateFont((float)theme.Scalar(ElTokenKeys.FontSizeBase), FontStyle.Bold, DpiScale);
            ElPainter.DrawText(g, initial, Rectangle.Round(avatarRect), avatarFont, theme.Color("White"),
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);

            var textX = avatarRect.Right + ScaleF(10f);
            var nameFont = theme.CreateFont((float)theme.Scalar(ElTokenKeys.FontSizeBase), FontStyle.Bold, DpiScale);
            var nameRect = new RectangleF(textX, bounds.Y + ScaleF(8f), bounds.Width - textX - ScaleF(48f), ScaleF(18f));
            ElPainter.DrawText(g, _entry.Name, Rectangle.Round(nameRect), nameFont, theme.Color("TextPrimary"),
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);

            using var smallFont = theme.CreateFont((float)theme.Scalar(ElTokenKeys.FontSizeExtraSmall), FontStyle.Regular, DpiScale);
            var previewRect = new RectangleF(textX, bounds.Y + ScaleF(28f), bounds.Width - textX - ScaleF(48f), ScaleF(16f));
            ElPainter.DrawText(g, _entry.Preview, Rectangle.Round(previewRect), smallFont, theme.Color("TextSecondary"),
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);

            if (!string.IsNullOrEmpty(_entry.Time))
            {
                var timeRect = new RectangleF(bounds.Right - ScaleF(52f), bounds.Y + ScaleF(8f), ScaleF(44f), ScaleF(16f));
                ElPainter.DrawText(g, _entry.Time!, Rectangle.Round(timeRect), smallFont, theme.Color("TextSecondary"),
                    TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
            }

            if (_entry.Unread > 0)
            {
                var badgeText = _entry.Unread > 99 ? "99+" : _entry.Unread.ToString();
                var badgeSize = TextRenderer.MeasureText(badgeText, smallFont);
                var badgeWidth = Math.Max(ScaleF(16f), badgeSize.Width + ScaleF(8f));
                var badgeRect = new RectangleF(bounds.Right - ScaleF(12f) - badgeWidth, bounds.Y + ScaleF(30f), badgeWidth, ScaleF(16f));
                using var badgeBrush = new SolidBrush(theme.Color("Danger"));
                ElPainter.FillRounded(g, badgeRect, badgeRect.Height / 2f, theme.Color("Danger"));
                ElPainter.DrawText(g, badgeText, Rectangle.Round(badgeRect), smallFont, theme.Color("White"),
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
            }
        }
    }
}
