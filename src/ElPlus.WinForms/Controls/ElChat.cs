using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace ElPlus.WinForms;

/// <summary>聊天消息数据。</summary>
public class ElChatMessage
{
    /// <summary>初始化聊天消息。</summary>
    /// <param name="sender">发送者名称。</param>
    /// <param name="text">消息文本。</param>
    /// <param name="isSelf">是否为当前用户发送（发送方气泡靠右、走主色）。</param>
    /// <param name="time">时间文本（如 14:30），null 不显示。</param>
    public ElChatMessage(string sender, string text, bool isSelf, string? time = null)
    {
        Sender = sender;
        Text = text;
        IsSelf = isSelf;
        Time = time;
    }

    /// <summary>发送者名称（同时作为头像首字来源）。</summary>
    public string Sender { get; set; }

    /// <summary>消息文本，自动换行。</summary>
    public string Text { get; set; }

    /// <summary>是否为当前用户发送，默认 false。</summary>
    public bool IsSelf { get; set; }

    /// <summary>时间文本；null（默认）不显示。</summary>
    public string? Time { get; set; }
}

/// <summary>聊天消息集合：增删改时通知宿主重建气泡。</summary>
public class ElChatMessageCollection : Collection<ElChatMessage>
{
    private readonly ElChatList? _owner;

    /// <summary>初始化集合（内部绑定宿主控件）。</summary>
    public ElChatMessageCollection(ElChatList? owner) => _owner = owner;

    /// <inheritdoc />
    protected override void ClearItems()
    {
        base.ClearItems();
        _owner?.RebuildBubbles();
    }

    /// <inheritdoc />
    protected override void InsertItem(int index, ElChatMessage item)
    {
        base.InsertItem(index, item);
        _owner?.RebuildBubbles();
    }

    /// <inheritdoc />
    protected override void RemoveItem(int index)
    {
        base.RemoveItem(index);
        _owner?.RebuildBubbles();
    }

    /// <inheritdoc />
    protected override void SetItem(int index, ElChatMessage item)
    {
        base.SetItem(index, item);
        _owner?.RebuildBubbles();
    }
}

/// <summary>单条聊天气泡：头像（发送者首字）+ 圆角气泡 + 时间；发送方靠右走主色，接收方靠左走中性色。</summary>
public class ElChatBubble : ElControlBase
{
    private const float AvatarDip = 32f;
    private const float MaxBubbleRatio = 0.72f;
    private const float BubblePaddingDip = 10f;
    private const float GapDip = 8f;

    private ElChatMessage _message;

    /// <summary>初始化气泡。</summary>
    /// <param name="message">消息数据。</param>
    public ElChatBubble(ElChatMessage message)
    {
        _message = message;
        TabStop = false;
        BackColor = Color.Transparent;
    }

    /// <summary>消息数据；赋值后自动重算尺寸。</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public ElChatMessage Message
    {
        get => _message;
        set
        {
            _message = value ?? new ElChatMessage(string.Empty, string.Empty, false);
            Invalidate();
            if (Parent is ElChatList list)
            {
                list.Relayout();
            }
        }
    }

    /// <inheritdoc />
    protected override void OnThemeChanged()
    {
        base.OnThemeChanged();
        if (Parent is ElChatList list)
        {
            list.Relayout();
        }
    }

    /// <summary>根据容器宽度计算本条消息所需高度（供列表布局）。</summary>
    internal int MeasureHeight(int containerWidth, ElWinTheme theme)
    {
        var textWidth = (int)(containerWidth * MaxBubbleRatio) - (int)ScaleF(BubblePaddingDip * 2f) - (int)ScaleF(AvatarDip + GapDip);
        var lineHeight = TextRenderer.MeasureText("测", theme.CreateFont((float)theme.Scalar(ElTokenKeys.FontSizeBase), FontStyle.Regular, DpiScale)).Height;
        var lines = Math.Max(1, string.IsNullOrEmpty(_message.Text) ? 1 : (int)Math.Ceiling((float)TextRenderer.MeasureText(_message.Text, theme.CreateFont((float)theme.Scalar(ElTokenKeys.FontSizeBase), FontStyle.Regular, DpiScale), new Size(textWidth, int.MaxValue), TextFormatFlags.WordBreak).Height / lineHeight));
        var height = lines * lineHeight + (int)ScaleF(BubblePaddingDip * 2f);
        if (!string.IsNullOrEmpty(_message.Time))
        {
            height += (int)ScaleF(16f);
        }

        return Math.Max(height, (int)ScaleF(AvatarDip)) + (int)ScaleF(6f);
    }

    /// <inheritdoc />
    protected override void Render(Graphics g, ElWinTheme theme, RectangleF bounds)
    {
        g.SmoothingMode = SmoothingMode.AntiAlias;
        var avatar = ScaleF(AvatarDip);
        var gap = ScaleF(GapDip);
        var maxBubble = bounds.Width * MaxBubbleRatio;
        var bubbleWidth = Math.Min(maxBubble, MeasureBubbleWidth(theme));
        var senderFont = theme.CreateFont((float)theme.Scalar(ElTokenKeys.FontSizeExtraSmall), FontStyle.Regular, DpiScale);
        var textFont = theme.CreateFont((float)theme.Scalar(ElTokenKeys.FontSizeBase), FontStyle.Regular, DpiScale);

        var avatarY = bounds.Bottom - avatar;
        var avatarRect = new RectangleF(_message.IsSelf ? bounds.Right - avatar : bounds.X, avatarY, avatar, avatar);
        var avatarColor = ChartPalette.Derive(theme.Color("Primary"), Math.Abs((_message.Sender ?? "?").GetHashCode()) % 8);
        using (var avatarBrush = new SolidBrush(avatarColor))
        {
            g.FillEllipse(avatarBrush, avatarRect);
        }

        var initial = string.IsNullOrEmpty(_message.Sender) ? "?" : _message.Sender!.Substring(0, 1);
        ElPainter.DrawText(g, initial, Rectangle.Round(avatarRect), senderFont, theme.Color("White"),
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);

        var bubbleX = _message.IsSelf ? avatarRect.X - gap - bubbleWidth : avatarRect.Right + gap;
        var bubbleY = bounds.Y;
        var bubbleHeight = bounds.Height - (string.IsNullOrEmpty(_message.Time) ? 0f : ScaleF(16f));
        var bubbleRect = new RectangleF(bubbleX, bubbleY, bubbleWidth, Math.Max(bubbleHeight, ScaleF(28f)));
        var fillColor = _message.IsSelf ? theme.Color("Primary") : theme.Color("Fill");
        var radius = ScaleF(6f);
        ElPainter.FillRounded(g, bubbleRect, radius, fillColor);

        // 气泡小三角
        var tipX = _message.IsSelf ? bubbleRect.Right : bubbleRect.Left;
        var tipDir = _message.IsSelf ? 1f : -1f;
        using (var tipBrush = new SolidBrush(fillColor))
        {
            var tipY = bubbleRect.Bottom - ScaleF(14f);
            g.FillPolygon(tipBrush, new[]
            {
                new PointF(tipX, tipY),
                new PointF(tipX + tipDir * ScaleF(6f), tipY + ScaleF(3f)),
                new PointF(tipX, tipY + ScaleF(8f)),
            });
        }

        var textColor = _message.IsSelf ? theme.Color("White") : theme.Color("TextPrimary");
        var textRect = new RectangleF(bubbleRect.X + ScaleF(BubblePaddingDip), bubbleRect.Y + ScaleF(BubblePaddingDip) / 2f,
            bubbleWidth - ScaleF(BubblePaddingDip * 2f), bubbleRect.Height - ScaleF(BubblePaddingDip));
        if (!string.IsNullOrEmpty(_message.Text))
        {
            ElPainter.DrawText(g, _message.Text, Rectangle.Round(textRect), textFont, textColor,
                TextFormatFlags.WordBreak | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
        }

        if (!string.IsNullOrEmpty(_message.Time))
        {
            var timeRect = new RectangleF(_message.IsSelf ? bubbleRect.X : bubbleRect.X,
                bubbleRect.Bottom, bubbleRect.Width, ScaleF(16f));
            ElPainter.DrawText(g, _message.Time!, Rectangle.Round(timeRect), senderFont, theme.Color("TextSecondary"),
                (_message.IsSelf ? TextFormatFlags.Right : TextFormatFlags.Left) | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
        }
    }

    private float MeasureBubbleWidth(ElWinTheme theme)
    {
        var maxBubble = (Parent?.Width ?? 300) * MaxBubbleRatio - ScaleF(AvatarDip + GapDip + 4f);
        if (string.IsNullOrEmpty(_message.Text))
        {
            return Math.Min(maxBubble, ScaleF(60f));
        }

        using var font = theme.CreateFont((float)theme.Scalar(ElTokenKeys.FontSizeBase), FontStyle.Regular, DpiScale);
        var single = TextRenderer.MeasureText(_message.Text, font).Width + ScaleF(BubblePaddingDip * 2f);
        return ElMath.Clamp(single, ScaleF(60f), maxBubble);
    }
}

/// <summary>
/// WinForms 聊天气泡列表（P4 超集扩围）：发送方气泡靠右走主色、接收方靠左走中性色，
/// 自动换行与滚动，新消息默认自动滚到底部；主题切换即时重绘。
/// </summary>
public class ElChatList : ElControlBase
{
    private const float PaddingDip = 12f;
    private const float ItemGapDip = 10f;

    private readonly FlowLayoutPanel _flow;
    private ElChatMessageCollection _items;
    private bool _autoScrollToEnd = true;

    /// <summary>初始化聊天气泡列表。默认尺寸 360×420 DIP。</summary>
    public ElChatList()
    {
        TabStop = false;
        Size = new Size(ScaleDip(360), ScaleDip(420));
        DoubleBuffered = true;
        _items = new ElChatMessageCollection(this);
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

    /// <summary>消息集合；增删会自动重建气泡。</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
    public ElChatMessageCollection Items
    {
        get => _items;
        set
        {
            _items = value ?? new ElChatMessageCollection(this);
            RebuildBubbles();
        }
    }

    /// <summary>新消息是否自动滚动到底部，默认 true。</summary>
    [DefaultValue(true)]
    public bool AutoScrollToEnd
    {
        get => _autoScrollToEnd;
        set => _autoScrollToEnd = value;
    }

    /// <summary>追加一条消息并按 <see cref="AutoScrollToEnd"/> 滚动。</summary>
    public void Append(ElChatMessage message)
    {
        _items.Add(message);
    }

    /// <summary>清空全部消息。</summary>
    public void Clear() => _items.Clear();

    /// <summary>重排全部气泡（容器尺寸 / 主题变化时调用）。</summary>
    internal void Relayout()
    {
        if (!IsHandleCreated || IsDisposed)
        {
            return;
        }

        var theme = ElWinThemeManager.Current;
        RebuildBubbles();
    }

    /// <summary>重建全部气泡子控件。</summary>
    internal void RebuildBubbles()
    {
        if (!IsHandleCreated || IsDisposed)
        {
            return;
        }

        _flow.SuspendLayout();
        _flow.Controls.Clear();
        var innerWidth = Math.Max(80, _flow.ClientSize.Width - (int)ScaleF(PaddingDip * 2f) - SystemInformation.VerticalScrollBarWidth);
        foreach (var message in _items)
        {
            var bubble = new ElChatBubble(message)
            {
                Width = innerWidth,
                Margin = new Padding(0, 0, 0, (int)ScaleF(ItemGapDip)),
                BackColor = Color.Transparent,
            };
            bubble.Height = bubble.MeasureHeight(innerWidth, ElWinThemeManager.Current);
            _flow.Controls.Add(bubble);
        }

        _flow.Padding = new Padding((int)ScaleF(PaddingDip), (int)ScaleF(PaddingDip), 0, (int)ScaleF(PaddingDip));
        _flow.ResumeLayout();
        if (_autoScrollToEnd && _flow.Controls.Count > 0)
        {
            _flow.ScrollControlIntoView(_flow.Controls[^1]);
        }
    }

    /// <inheritdoc />
    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        RebuildBubbles();
    }

    /// <inheritdoc />
    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        RebuildBubbles();
    }

    /// <inheritdoc />
    protected override void OnThemeChanged()
    {
        base.OnThemeChanged();
        RebuildBubbles();
        Invalidate();
    }

    /// <inheritdoc />
    protected override void Render(Graphics g, ElWinTheme theme, RectangleF bounds)
    {
        // 背景由 _flow 承载，这里只保证整体底色
    }
}
