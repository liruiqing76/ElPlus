using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace ElPlus.WinForms;

/// <summary>
/// WinForms 版 AI 流式对话消息列表：自绘气泡（用户靠右主色 / 助手靠左中性色）、流式光标、失败重试与滚动跟随。
/// <para>
/// 消息由 <see cref="ElChatStreamMessage"/> 描述，正文 / 流式状态 / 失败状态变化通过 <see cref="INotifyPropertyChanged"/> 实时刷新；
/// <see cref="AutoFollow"/> 为 true 时新消息与流式增量自动滚动到底部；点击失败消息的“重试”触发 <see cref="RetryRequested"/>。
/// </para>
/// </summary>
public class ElChatStream : ElControlBase
{
    private const float PaddingDip = 12f;
    private const float MessageGapDip = 10f;
    private const float MaxBubbleRatio = 0.72f;
    private const float BubblePaddingXDip = 12f;
    private const float BubblePaddingYDip = 8f;
    private const float AuthorGapDip = 3f;
    private const float ErrorGapDip = 6f;
    private const float RetryHeightDip = 24f;
    private const float RetryMinWidthDip = 48f;
    private const float RetryPaddingXDip = 10f;
    private const float ScrollbarReserveDip = 8f;
    private const float ScrollbarWidthDip = 4f;
    private const float WheelStepFactor = 0.5f;

    private readonly ObservableCollection<ElChatStreamMessage> _messages = new();
    private readonly HashSet<ElChatStreamMessage> _subscribed = new();
    private readonly List<MessageLayout> _layouts = new();
    private bool _autoFollow = true;
    private int _scrollOffset;
    private float _contentHeight;
    private int _maxScrollOffset;
    private bool _layoutsDirty = true;
    private int _layoutWidth = -1;
    private int _layoutHeight = -1;
    private ElChatStreamMessage? _hoverRetry;
    private ElChatStreamMessage? _pressedRetry;

    /// <summary>初始化流式对话消息列表。</summary>
    public ElChatStream()
    {
        AccessibleRole = AccessibleRole.List;
        TabStop = true;
        Size = new Size(520, 320);
        _messages.CollectionChanged += OnMessagesChanged;
    }

    /// <summary>消息集合（按展示顺序）。</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public ObservableCollection<ElChatStreamMessage> Messages => _messages;

    /// <summary>是否自动跟随到最新消息，默认 true。</summary>
    [DefaultValue(true)]
    public bool AutoFollow
    {
        get => _autoFollow;
        set
        {
            if (_autoFollow == value)
            {
                return;
            }

            _autoFollow = value;
            if (value)
            {
                ScrollToEnd();
            }
        }
    }

    /// <summary>用户点击失败消息的重试按钮时触发。</summary>
    public event EventHandler<ElChatRetryEventArgs>? RetryRequested;

    /// <summary>当前滚动偏移（像素，供测试与诊断使用）。</summary>
    internal int ScrollOffset
    {
        get
        {
            EnsureLayouts();
            return _scrollOffset;
        }
    }

    /// <summary>当前最大滚动偏移（像素，供测试与诊断使用）。</summary>
    internal int MaxScrollOffset
    {
        get
        {
            EnsureLayouts();
            return _maxScrollOffset;
        }
    }

    /// <summary>立即滚动到底部。</summary>
    public void ScrollToEnd()
    {
        EnsureLayouts();
        _scrollOffset = _maxScrollOffset;
        Invalidate();
    }

    /// <summary>取指定消息重试按钮命中区域（控件坐标）；消息不存在、未失败或未命中时返回空矩形（供测试与诊断使用）。</summary>
    internal RectangleF GetRetryBounds(ElChatStreamMessage message)
    {
        EnsureLayouts();
        var layout = _layouts.FirstOrDefault(item => ReferenceEquals(item.Message, message));
        if (layout is null || layout.RetryRect.IsEmpty)
        {
            return RectangleF.Empty;
        }

        return new RectangleF(layout.RetryRect.X, ScaleF(PaddingDip) + layout.RetryRect.Y - _scrollOffset, layout.RetryRect.Width, layout.RetryRect.Height);
    }

    /// <inheritdoc />
    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        InvalidateLayout();
    }

    /// <inheritdoc />
    protected override void OnControlSizeChanged()
    {
        InvalidateLayout();
    }

    /// <inheritdoc />
    protected override void OnLocaleChanged()
    {
        base.OnLocaleChanged();
        InvalidateLayout();
    }

    /// <inheritdoc />
    protected override void OnThemeChanged()
    {
        base.OnThemeChanged();
        InvalidateLayout();
    }

    /// <inheritdoc />
    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        InvalidateLayout();
    }

    /// <inheritdoc />
    protected override void OnEnabledChanged(EventArgs e)
    {
        base.OnEnabledChanged(e);
        _hoverRetry = null;
        _pressedRetry = null;
        Invalidate();
    }

    /// <inheritdoc />
    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        var retry = Enabled ? HitRetry(e.Location) : null;
        if (!ReferenceEquals(retry, _hoverRetry))
        {
            _hoverRetry = retry;
            Cursor = retry is not null ? Cursors.Hand : Cursors.Default;
            Invalidate();
        }
    }

    /// <inheritdoc />
    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        if (_hoverRetry is not null || _pressedRetry is not null)
        {
            _hoverRetry = null;
            _pressedRetry = null;
            Cursor = Cursors.Default;
            Invalidate();
        }
    }

    /// <inheritdoc />
    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (!Enabled || e.Button != MouseButtons.Left)
        {
            return;
        }

        var retry = HitRetry(e.Location);
        if (retry is not null)
        {
            _pressedRetry = retry;
            Invalidate();
        }
    }

    /// <inheritdoc />
    protected override void OnMouseUp(MouseEventArgs e)
    {
        var pressed = _pressedRetry;
        _pressedRetry = null;
        base.OnMouseUp(e);
        if (pressed is not null && Enabled && e.Button == MouseButtons.Left && ReferenceEquals(HitRetry(e.Location), pressed))
        {
            RetryRequested?.Invoke(this, new ElChatRetryEventArgs(pressed));
        }

        Invalidate();
    }

    /// <inheritdoc />
    protected override void OnMouseWheel(MouseEventArgs e)
    {
        base.OnMouseWheel(e);
        EnsureLayouts();
        if (_maxScrollOffset <= 0)
        {
            return;
        }

        var delta = (int)Math.Round(e.Delta * WheelStepFactor * DpiScale);
        _scrollOffset = ElMath.Clamp(_scrollOffset - delta, 0, _maxScrollOffset);
        Invalidate();
    }

    /// <inheritdoc />
    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        EnsureLayouts();
        if (_maxScrollOffset <= 0)
        {
            return;
        }

        var page = Math.Max(1, (int)Math.Round((Height - ScaleF(PaddingDip) * 2f) * 0.8f));
        switch (e.KeyCode)
        {
            case Keys.PageUp:
                _scrollOffset = ElMath.Clamp(_scrollOffset - page, 0, _maxScrollOffset);
                break;
            case Keys.PageDown:
                _scrollOffset = ElMath.Clamp(_scrollOffset + page, 0, _maxScrollOffset);
                break;
            case Keys.Home:
                _scrollOffset = 0;
                break;
            case Keys.End:
                _scrollOffset = _maxScrollOffset;
                break;
            case Keys.Up:
                _scrollOffset = ElMath.Clamp(_scrollOffset - ScaleDip(36f), 0, _maxScrollOffset);
                break;
            case Keys.Down:
                _scrollOffset = ElMath.Clamp(_scrollOffset + ScaleDip(36f), 0, _maxScrollOffset);
                break;
            default:
                return;
        }

        e.Handled = true;
        Invalidate();
    }

/// <summary>已订阅属性变更的模型消息数量（用于测试与诊断）。</summary>
    internal int SubscribedModelCount => _subscribed.Count;

    /// <inheritdoc />
    protected override void Render(Graphics g, ElWinTheme theme, RectangleF bounds)
    {
        g.SmoothingMode = SmoothingMode.AntiAlias;
        EnsureLayouts();
        var radius = ScaleF((float)theme.Scalar(ElTokenKeys.CornerRadiusBase));
        var background = Enabled ? theme.Color("BgBase") : theme.Color("DisabledBg");
        var borderColor = !Enabled
            ? theme.Color("DisabledBorder")
            : Focused ? theme.Color("Primary") : theme.Color("BorderLighter");
        ElPainter.FillRounded(g, bounds, radius, background);
        ElPainter.DrawRounded(g, bounds, radius, borderColor, Focused ? ScaleF(1.5f) : ScaleF(1f));

        var pad = ScaleF(PaddingDip);
        var clip = new RectangleF(pad, pad, Math.Max(0, bounds.Width - pad * 2f), Math.Max(0, bounds.Height - pad * 2f));
        var state = g.Save();
        try
        {
            g.SetClip(clip);
            if (_layouts.Count == 0)
            {
                var emptyFont = theme.GetFont((float)theme.Scalar(ElTokenKeys.FontSizeSmall), FontStyle.Regular, DpiScale);
                ElPainter.DrawText(
                    g,
                    ElWinLocale.Current.Get("el.ai.chat.empty"),
                    Rectangle.Round(clip),
                    emptyFont,
                    theme.Color("TextPlaceholder"),
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
            }
            else
            {
                foreach (var layout in _layouts)
                {
                    DrawMessage(g, theme, layout);
                }
            }
        }
        finally
        {
            g.Restore(state);
        }

        if (_maxScrollOffset > 0 && clip.Height > 0 && _contentHeight > 0)
        {
            var viewportHeight = clip.Height;
            var barWidth = ScaleF(ScrollbarWidthDip);
            var thumbHeight = Math.Max(ScaleF(24f), viewportHeight * (viewportHeight / _contentHeight));
            thumbHeight = Math.Min(thumbHeight, viewportHeight);
            var ratio = _scrollOffset / (float)_maxScrollOffset;
            var thumbY = pad + (viewportHeight - thumbHeight) * ratio;
            var thumb = new RectangleF(Width - pad - barWidth, thumbY, barWidth, thumbHeight);
            ElPainter.FillRounded(g, thumb, barWidth / 2f, theme.Color("BorderLight"));
        }
    }

    private void DrawMessage(Graphics g, ElWinTheme theme, MessageLayout layout)
    {
        var pad = ScaleF(PaddingDip);
        var top = pad + layout.BubbleRect.Y - _scrollOffset;
        var bubble = new RectangleF(layout.BubbleRect.X, top, layout.BubbleRect.Width, layout.BubbleRect.Height);
        if (bubble.Bottom < pad || bubble.Top > Height - pad)
        {
            return;
        }

        var message = layout.Message;
        var radius = ScaleF((float)theme.Scalar(ElTokenKeys.CornerRadiusLarge));
        var fill = message.IsError
            ? theme.Color("DangerLight9")
            : message.IsUser ? theme.Color("Primary") : theme.Color("FillLight");
        ElPainter.FillRounded(g, bubble, radius, fill);
        if (message.IsError)
        {
            ElPainter.DrawRounded(g, bubble, radius, theme.Color("DangerLight3"), ScaleF(1f));
        }

        var smallFont = theme.GetFont((float)theme.Scalar(ElTokenKeys.FontSizeExtraSmall), FontStyle.Regular, DpiScale);
        var textFont = theme.GetFont((float)theme.Scalar(ElTokenKeys.FontSizeBase), FontStyle.Regular, DpiScale);
        var bubblePadX = ScaleF(BubblePaddingXDip);
        var bubblePadY = ScaleF(BubblePaddingYDip);
        var innerWidth = Math.Max(1f, bubble.Width - bubblePadX * 2f);
        var cursorY = top + bubblePadY;

        if (!string.IsNullOrEmpty(message.Author))
        {
            var authorColor = message.IsUser && !message.IsError ? theme.Color("White") : theme.Color("TextSecondary");
            ElPainter.DrawText(
                g,
                message.Author,
                Rectangle.Round(new RectangleF(bubble.X + bubblePadX, cursorY, innerWidth, layout.AuthorHeight)),
                smallFont,
                authorColor,
                TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
            cursorY += layout.AuthorHeight;
        }

        var bodyColor = message.IsUser && !message.IsError ? theme.Color("White") : theme.Color("TextRegular");
        ElPainter.DrawText(
            g,
            message.DisplayText,
            Rectangle.Round(new RectangleF(bubble.X + bubblePadX, cursorY, innerWidth, layout.BodyHeight)),
            textFont,
            bodyColor,
            TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix);
        cursorY += layout.BodyHeight;

        if (!message.IsError)
        {
            return;
        }

        if (!string.IsNullOrEmpty(message.ErrorText))
        {
            cursorY += ScaleF(ErrorGapDip);
            ElPainter.DrawText(
                g,
                message.ErrorText,
                Rectangle.Round(new RectangleF(bubble.X + bubblePadX, cursorY, innerWidth, layout.ErrorHeight)),
                smallFont,
                theme.Color("Danger"),
                TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix);
            cursorY += layout.ErrorHeight;
        }

        var retry = new RectangleF(bubble.X + bubblePadX, top + layout.RetryTop, layout.RetryRect.Width, layout.RetryRect.Height);
        var retryRadius = ScaleF((float)theme.Scalar(ElTokenKeys.CornerRadiusBase));
        var hovered = ReferenceEquals(message, _hoverRetry);
        var pressed = ReferenceEquals(message, _pressedRetry);
        var retryFill = pressed
            ? theme.Color("PrimaryLight7")
            : hovered ? theme.Color("PrimaryLight9") : theme.Color("BgBase");
        ElPainter.FillRounded(g, retry, retryRadius, retryFill);
        ElPainter.DrawRounded(g, retry, retryRadius, theme.Color("Primary"), ScaleF(1f));
        ElPainter.DrawText(
            g,
            ElWinLocale.Current.Get("el.common.retry"),
            Rectangle.Round(retry),
            smallFont,
            theme.Color("Primary"),
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
    }

    private void OnMessagesChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        foreach (var removed in _subscribed.Where(item => !_messages.Contains(item)).ToList())
        {
            removed.PropertyChanged -= OnMessagePropertyChanged;
            _subscribed.Remove(removed);
        }

        foreach (var item in _messages)
        {
            if (_subscribed.Add(item))
            {
                item.PropertyChanged += OnMessagePropertyChanged;
            }
        }

        InvalidateLayout();
    }

    private void OnMessagePropertyChanged(object? sender, PropertyChangedEventArgs e) => InvalidateLayout();

    private void InvalidateLayout()
    {
        _layoutsDirty = true;
        if (IsDisposed)
        {
            return;
        }

        EnsureLayouts();
        if (_autoFollow)
        {
            _scrollOffset = _maxScrollOffset;
        }
        else
        {
            _scrollOffset = ElMath.Clamp(_scrollOffset, 0, _maxScrollOffset);
        }

        Invalidate();
    }

    private void EnsureLayouts()
    {
        if (!_layoutsDirty && _layoutWidth == Width && _layoutHeight == Height)
        {
            return;
        }

        BuildLayouts();
        _layoutsDirty = false;
        _layoutWidth = Width;
        _layoutHeight = Height;
    }

    private void BuildLayouts()
    {
        var theme = Theme;
        var pad = ScaleF(PaddingDip);
        var width = Math.Max(1, Width);
        var height = Math.Max(1, Height);
        var widthAvail = Math.Max(1f, width - pad * 2f - ScaleF(ScrollbarReserveDip));
        var textFont = theme.GetFont((float)theme.Scalar(ElTokenKeys.FontSizeBase), FontStyle.Regular, DpiScale);
        var smallFont = theme.GetFont((float)theme.Scalar(ElTokenKeys.FontSizeExtraSmall), FontStyle.Regular, DpiScale);
        var bubblePadX = ScaleF(BubblePaddingXDip);
        var bubblePadY = ScaleF(BubblePaddingYDip);
        var maxBubbleWidth = Math.Max(ScaleF(80f), widthAvail * MaxBubbleRatio);
        var retryText = ElWinLocale.Current.Get("el.common.retry");
        var retryWidth = Math.Max(ScaleF(RetryMinWidthDip), TextRenderer.MeasureText(retryText, smallFont).Width + ScaleF(RetryPaddingXDip * 2f));
        var retryHeight = ScaleF(RetryHeightDip);

        _layouts.Clear();
        var y = 0f;
        foreach (var message in _messages)
        {
            var authorHeight = string.IsNullOrEmpty(message.Author) ? 0f : smallFont.Height + ScaleF(AuthorGapDip);
            var bodyText = message.DisplayText.Length == 0 ? " " : message.DisplayText;
            var naturalBodyWidth = TextRenderer.MeasureText(bodyText, textFont).Width;
            var naturalErrorWidth = message.IsError && !string.IsNullOrEmpty(message.ErrorText)
                ? TextRenderer.MeasureText(message.ErrorText!, smallFont).Width
                : 0;
            var naturalWidth = Math.Max(naturalBodyWidth, Math.Max(naturalErrorWidth, message.IsError ? retryWidth : 0));
            var bubbleWidth = ElMath.Clamp(naturalWidth + bubblePadX * 2f, ScaleF(80f), maxBubbleWidth);
            var innerWidth = Math.Max(1f, bubbleWidth - bubblePadX * 2f);
            var bodyMeasure = TextRenderer.MeasureText(
                bodyText,
                textFont,
                new Size((int)Math.Ceiling(innerWidth), int.MaxValue),
                TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix);
            var bodyHeight = Math.Max(1, bodyMeasure.Height);
            var errorHeight = 0f;
            if (message.IsError && !string.IsNullOrEmpty(message.ErrorText))
            {
                var errorMeasure = TextRenderer.MeasureText(
                    message.ErrorText!,
                    smallFont,
                    new Size((int)Math.Ceiling(innerWidth), int.MaxValue),
                    TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix);
                errorHeight = Math.Max(1, errorMeasure.Height);
            }

            var errorBlock = message.IsError
                ? (errorHeight > 0 ? ScaleF(ErrorGapDip) + errorHeight : 0f) + ScaleF(ErrorGapDip) + retryHeight
                : 0f;
            var bubbleHeight = authorHeight + bodyHeight + errorBlock + bubblePadY * 2f;
            var bubbleX = pad + (message.IsUser ? Math.Max(0f, widthAvail - bubbleWidth) : 0f);
            var retryTop = bubblePadY + authorHeight + bodyHeight + (errorHeight > 0 ? ScaleF(ErrorGapDip) + errorHeight : 0f) + ScaleF(ErrorGapDip);
            var retryRect = message.IsError
                ? new RectangleF(bubbleX + bubblePadX, y + retryTop, retryWidth, retryHeight)
                : RectangleF.Empty;
            _layouts.Add(new MessageLayout(
                message,
                new RectangleF(bubbleX, y, bubbleWidth, bubbleHeight),
                authorHeight,
                bodyHeight,
                errorHeight,
                retryTop,
                retryRect));
            y += bubbleHeight + ScaleF(MessageGapDip);
        }

        _contentHeight = _layouts.Count == 0 ? 0f : Math.Max(0f, y - ScaleF(MessageGapDip));
        var viewportHeight = Math.Max(0f, height - pad * 2f);
        _maxScrollOffset = Math.Max(0, (int)Math.Ceiling(_contentHeight - viewportHeight));
    }

    private ElChatStreamMessage? HitRetry(Point location)
    {
        EnsureLayouts();
        var pad = ScaleF(PaddingDip);
        for (var i = _layouts.Count - 1; i >= 0; i--)
        {
            var layout = _layouts[i];
            if (layout.RetryRect.IsEmpty)
            {
                continue;
            }

            var rect = new RectangleF(
                layout.RetryRect.X,
                pad + layout.RetryRect.Y - _scrollOffset,
                layout.RetryRect.Width,
                layout.RetryRect.Height);
            if (rect.Contains(location))
            {
                return layout.Message;
            }
        }

        return null;
    }

    private sealed class MessageLayout
    {
        public MessageLayout(
            ElChatStreamMessage message,
            RectangleF bubbleRect,
            float authorHeight,
            float bodyHeight,
            float errorHeight,
            float retryTop,
            RectangleF retryRect)
        {
            Message = message;
            BubbleRect = bubbleRect;
            AuthorHeight = authorHeight;
            BodyHeight = bodyHeight;
            ErrorHeight = errorHeight;
            RetryTop = retryTop;
            RetryRect = retryRect;
        }

        public ElChatStreamMessage Message { get; }

        public RectangleF BubbleRect { get; }

        public float AuthorHeight { get; }

        public float BodyHeight { get; }

        public float ErrorHeight { get; }

        public float RetryTop { get; }

        public RectangleF RetryRect { get; }
    }
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _messages.CollectionChanged -= OnMessagesChanged;
            foreach (var item in _subscribed)
            {
                item.PropertyChanged -= OnMessagePropertyChanged;
            }

            _subscribed.Clear();
        }

        base.Dispose(disposing);
    }

}
