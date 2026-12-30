using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace ElPlus.WinForms;

/// <summary>
/// WinForms 版 AI Agent 命令 / 沙箱终端输出视图：按行展示命令、标准输出、错误、提示与成功信息，
/// 并显示运行状态与退出码；支持滚轮与键盘（Up / Down / PageUp / PageDown / Home / End）滚动。
/// <para>
/// 通过 <see cref="AppendLine"/> 追加整行、<see cref="AppendChunk"/> 追加流式分块（同类型拼接到末行）；
/// 只维护输出内容与状态，不启动任何进程。
/// </para>
/// </summary>
public class ElTerminalView : ElControlBase
{
    private const float PadXDip = 12f;
    private const float PadYDip = 10f;
    private const float BorderWidthDip = 1f;
    private const float RadiusDip = 4f;
    private const float HeaderMarginDip = 8f;
    private const float OutputPadXDip = 10f;
    private const float OutputPadYDip = 8f;
    private const float LineMarginDip = 2f;
    private const float ScrollLinesPerNotch = 3f;

    private readonly ObservableCollection<ElTerminalLine> _lines = new();
    private readonly HashSet<ElTerminalLine> _subscribed = new();
    private string _title = string.Empty;
    private bool _isRunning;
    private int? _exitCode;
    private bool _autoScroll = true;
    private int _scrollOffsetLines;

    /// <summary>初始化终端输出视图。</summary>
    public ElTerminalView()
    {
        AccessibleRole = AccessibleRole.List;
        TabStop = true;
        Size = new Size(480, 200);
        _lines.CollectionChanged += OnLinesChanged;
    }

    /// <summary>终端标题，默认取 <see cref="ElWinLocale"/> 文案（中文为“终端”）。</summary>
    [DefaultValue("")]
    public string Title
    {
        get => _title.Length > 0 ? _title : ElWinLocale.Current.Get("el.ai.terminal.title");
        set
        {
            var next = value ?? string.Empty;
            if (_title == next)
            {
                return;
            }

            _title = next;
            Invalidate();
        }
    }

    /// <summary>是否正在运行，默认 false；为 true 时状态显示“运行中”。</summary>
    [DefaultValue(false)]
    public bool IsRunning
    {
        get => _isRunning;
        set
        {
            if (_isRunning == value)
            {
                return;
            }

            _isRunning = value;
            Invalidate();
        }
    }

    /// <summary>进程退出码，默认 null；未运行时决定状态文案与成功 / 失败语义。</summary>
    [DefaultValue(null)]
    public int? ExitCode
    {
        get => _exitCode;
        set
        {
            if (_exitCode == value)
            {
                return;
            }

            _exitCode = value;
            Invalidate();
        }
    }

    /// <summary>追加内容时是否自动滚动到底部，默认 true。</summary>
    [DefaultValue(true)]
    public bool AutoScroll
    {
        get => _autoScroll;
        set
        {
            if (_autoScroll == value)
            {
                return;
            }

            _autoScroll = value;
            if (value)
            {
                ScrollToEnd();
            }
            else
            {
                Invalidate();
            }
        }
    }

    /// <summary>只读派生状态文案：就绪 / 运行中 / 已完成 · 退出码 0 / 失败 · 退出码 N。</summary>
    [Browsable(false)]
    public string StatusText
    {
        get
        {
            if (_isRunning)
            {
                return ElWinLocale.Current.Get("el.ai.terminal.running");
            }

            if (_exitCode is int code)
            {
                return code == 0
                    ? ElWinLocale.Current.Format("el.ai.terminal.completed", 0)
                    : ElWinLocale.Current.Format("el.ai.terminal.failed", code);
            }

            return ElWinLocale.Current.Get("el.ai.terminal.ready");
        }
    }

    /// <summary>只读派生属性：未运行且退出码为 0。</summary>
    [Browsable(false)]
    public bool IsSuccess => !_isRunning && _exitCode == 0;

    /// <summary>只读派生属性：未运行且退出码非 0。</summary>
    [Browsable(false)]
    public bool IsError => !_isRunning && _exitCode is int code && code != 0;

    /// <summary>终端输出行集合（按追加顺序展示）。</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public ObservableCollection<ElTerminalLine> Lines => _lines;

    /// <summary>当前滚动偏移（以行为单位，供测试与诊断使用）。</summary>
    internal int ScrollOffsetLines => _scrollOffsetLines;

    /// <summary>当前最大滚动偏移（以行为单位，供测试与诊断使用）。</summary>
    internal int MaxScrollLines => ComputeMaxScrollLines(Theme);

    /// <summary>追加一行输出。</summary>
    /// <param name="text">行文本；null 按空行处理。</param>
    /// <param name="kind">输出行类型，默认 <see cref="ElTerminalLineKind.Output"/>。</param>
    public void AppendLine(string? text, ElTerminalLineKind kind = ElTerminalLineKind.Output)
    {
        _lines.Add(new ElTerminalLine(text, kind));
    }

    /// <summary>追加流式分块：末行与 <paramref name="kind"/> 相同则拼接到末行，否则新增一行；空 / null 文本忽略。</summary>
    /// <param name="text">分块文本。</param>
    /// <param name="kind">输出行类型，默认 <see cref="ElTerminalLineKind.Output"/>。</param>
    public void AppendChunk(string? text, ElTerminalLineKind kind = ElTerminalLineKind.Output)
    {
        if (string.IsNullOrEmpty(text))
        {
            return;
        }

        if (_lines.Count > 0 && _lines[^1].Kind == kind)
        {
            _lines[^1].Text += text;
            if (_autoScroll)
            {
                ScrollToEnd();
            }
            else
            {
                Invalidate();
            }

            return;
        }

        _lines.Add(new ElTerminalLine(text, kind));
    }

    /// <summary>清空输出行；不改变 <see cref="IsRunning"/> 与 <see cref="ExitCode"/>。</summary>
    public void Clear()
    {
        _lines.Clear();
        _scrollOffsetLines = 0;
        Invalidate();
    }

    /// <inheritdoc />
    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        if (_autoScroll)
        {
            ScrollToEnd();
        }
    }

    /// <inheritdoc />
    protected override void OnThemeChanged()
    {
        base.OnThemeChanged();
        if (_autoScroll)
        {
            _scrollOffsetLines = ComputeMaxScrollLines(Theme);
        }

        Invalidate();
    }

    /// <inheritdoc />
    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        if (_autoScroll)
        {
            _scrollOffsetLines = ComputeMaxScrollLines(Theme);
        }
        else
        {
            _scrollOffsetLines = ElMath.Clamp(_scrollOffsetLines, 0, ComputeMaxScrollLines(Theme));
        }

        Invalidate();
    }

    /// <inheritdoc />
    protected override void OnEnabledChanged(EventArgs e)
    {
        base.OnEnabledChanged(e);
        Invalidate();
    }

    /// <inheritdoc />
    protected override void OnMouseWheel(MouseEventArgs e)
    {
        base.OnMouseWheel(e);
        if (e.Delta == 0)
        {
            return;
        }

        var steps = e.Delta / 120f;
        var delta = steps > 0 ? Math.Max(1, (int)Math.Round(steps * ScrollLinesPerNotch)) : Math.Min(-1, (int)Math.Round(steps * ScrollLinesPerNotch));
        ScrollBy(-delta);
        if (e is HandledMouseEventArgs handled)
        {
            handled.Handled = true;
        }
    }

    /// <inheritdoc />
    protected override bool IsInputKey(Keys keyData)
    {
        var key = keyData & Keys.KeyCode;
        if (key is Keys.Up or Keys.Down or Keys.PageUp or Keys.PageDown or Keys.Home or Keys.End)
        {
            return true;
        }

        return base.IsInputKey(keyData);
    }

    /// <inheritdoc />
    protected override void OnKeyDown(KeyEventArgs e)
    {
        var max = ComputeMaxScrollLines(Theme);
        var page = Math.Max(1, ComputeVisibleLineCount(Theme));
        switch (e.KeyCode)
        {
            case Keys.Up:
                SetScrollOffset(_scrollOffsetLines - 1, max);
                e.Handled = true;
                return;
            case Keys.Down:
                SetScrollOffset(_scrollOffsetLines + 1, max);
                e.Handled = true;
                return;
            case Keys.PageUp:
                SetScrollOffset(_scrollOffsetLines - page, max);
                e.Handled = true;
                return;
            case Keys.PageDown:
                SetScrollOffset(_scrollOffsetLines + page, max);
                e.Handled = true;
                return;
            case Keys.Home:
                SetScrollOffset(0, max);
                e.Handled = true;
                return;
            case Keys.End:
                SetScrollOffset(max, max);
                e.Handled = true;
                return;
        }

        base.OnKeyDown(e);
    }

    /// <inheritdoc />
    protected override void OnLocaleChanged()
    {
        base.OnLocaleChanged();
        Invalidate();
    }

/// <summary>已订阅属性变更的输出行数量（用于测试与诊断）。</summary>
    internal int SubscribedModelCount => _subscribed.Count;

    /// <inheritdoc />
    protected override void Render(Graphics g, ElWinTheme theme, RectangleF bounds)
    {
        g.SmoothingMode = SmoothingMode.AntiAlias;
        var radius = ScaleF(RadiusDip);
        var cardRect = new RectangleF(bounds.X, bounds.Y, Math.Max(1f, bounds.Width), Math.Max(1f, bounds.Height));
        ElPainter.FillRounded(g, cardRect, radius, Enabled ? theme.Color("BgBase") : theme.Color("DisabledBg"));
        ElPainter.DrawRounded(
            g,
            cardRect,
            radius,
            Enabled ? theme.Color("BorderLight") : theme.Color("DisabledBorder"),
            ScaleF(BorderWidthDip));

        var titleFont = theme.GetFont((float)theme.Scalar(ElTokenKeys.FontSizeSmall), FontStyle.Bold, DpiScale);
        var smallFont = theme.GetFont((float)theme.Scalar(ElTokenKeys.FontSizeExtraSmall), FontStyle.Regular, DpiScale);
        var monoFont = theme.GetFont((float)theme.Scalar(ElTokenKeys.FontSizeExtraSmall), FontStyle.Regular, DpiScale, true);
        var layout = BuildLayout(theme, titleFont, smallFont, monoFont);

        ElPainter.DrawText(
            g,
            Title,
            Rectangle.Round(layout.HeaderRect),
            titleFont,
            Enabled ? theme.Color("TextPrimary") : theme.Color("DisabledText"),
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);

        var status = StatusText;
        var statusWidth = Math.Max(1, TextRenderer.MeasureText(status, smallFont).Width);
        var statusRect = new RectangleF(Math.Max(layout.HeaderRect.Left, layout.HeaderRect.Right - statusWidth), layout.HeaderRect.Y, statusWidth, layout.HeaderRect.Height);
        ElPainter.DrawText(
            g,
            status,
            Rectangle.Round(statusRect),
            smallFont,
            Enabled ? GetStatusColor(theme) : theme.Color("DisabledText"),
            TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);

        ElPainter.FillRounded(g, layout.OutputRect, radius, Enabled ? theme.Color("FillLight") : theme.Color("DisabledBg"));
        if (_lines.Count == 0)
        {
            ElPainter.DrawText(
                g,
                ElWinLocale.Current.Get("el.ai.terminal.empty"),
                Rectangle.Round(layout.OutputRect),
                smallFont,
                theme.Color("TextPlaceholder"),
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
            return;
        }

        var lineHeight = layout.LineHeight;
        var inner = layout.InnerRect;
        var visible = Math.Max(1, (int)Math.Floor(inner.Height / lineHeight));
        var maxScroll = Math.Max(0, _lines.Count - visible);
        var offset = ElMath.Clamp(_scrollOffsetLines, 0, maxScroll);
        var state = g.Save();
        g.SetClip(inner, CombineMode.Intersect);
        for (var i = offset; i < _lines.Count && i < offset + visible + 1; i++)
        {
            var line = _lines[i];
            var lineRect = new RectangleF(inner.X, inner.Y + (i - offset) * lineHeight, inner.Width, lineHeight);
            ElPainter.DrawText(
                g,
                line.Text,
                Rectangle.Round(lineRect),
                monoFont,
                Enabled ? GetLineColor(theme, line.Kind) : theme.Color("DisabledText"),
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        }

        g.Restore(state);
    }

    private static Color GetLineColor(ElWinTheme theme, ElTerminalLineKind kind) => kind switch
    {
        ElTerminalLineKind.Command => theme.Color("Primary"),
        ElTerminalLineKind.Error => theme.Color("Danger"),
        ElTerminalLineKind.Info => theme.Color("TextSecondary"),
        ElTerminalLineKind.Success => theme.Color("Success"),
        _ => theme.Color("TextRegular"),
    };

    private Color GetStatusColor(ElWinTheme theme)
    {
        if (_isRunning)
        {
            return theme.Color("Primary");
        }

        if (_exitCode is int code)
        {
            return code == 0 ? theme.Color("Success") : theme.Color("Danger");
        }

        return theme.Color("TextSecondary");
    }

    private TerminalLayout BuildLayout(ElWinTheme theme)
    {
        var titleFont = theme.GetFont((float)theme.Scalar(ElTokenKeys.FontSizeSmall), FontStyle.Bold, DpiScale);
        var smallFont = theme.GetFont((float)theme.Scalar(ElTokenKeys.FontSizeExtraSmall), FontStyle.Regular, DpiScale);
        var monoFont = theme.GetFont((float)theme.Scalar(ElTokenKeys.FontSizeExtraSmall), FontStyle.Regular, DpiScale, true);
        return BuildLayout(theme, titleFont, smallFont, monoFont);
    }

    private TerminalLayout BuildLayout(ElWinTheme theme, Font titleFont, Font smallFont, Font monoFont)
    {
        var padX = ScaleF(PadXDip);
        var padY = ScaleF(PadYDip);
        var width = Math.Max(1f, Width);
        var height = Math.Max(1f, Height);
        var left = padX;
        var right = Math.Max(left + 1f, width - padX);
        var headerHeight = Math.Max(titleFont.Height, smallFont.Height);
        var headerRect = new RectangleF(left, padY, Math.Max(1f, right - left), headerHeight);
        var outputTop = headerRect.Bottom + ScaleF(HeaderMarginDip);
        var outputBottom = Math.Max(outputTop + 1f, height - padY);
        var outputRect = new RectangleF(left, outputTop, Math.Max(1f, right - left), Math.Max(1f, outputBottom - outputTop));
        var innerPadX = ScaleF(OutputPadXDip);
        var innerPadY = ScaleF(OutputPadYDip);
        var innerRect = new RectangleF(
            outputRect.X + innerPadX,
            outputRect.Y + innerPadY,
            Math.Max(1f, outputRect.Width - innerPadX * 2f),
            Math.Max(1f, outputRect.Height - innerPadY * 2f));
        var lineHeight = monoFont.Height + ScaleF(LineMarginDip);
        return new TerminalLayout(headerRect, outputRect, innerRect, lineHeight);
    }

    private int ComputeVisibleLineCount(ElWinTheme theme)
    {
        var layout = BuildLayout(theme);
        return Math.Max(1, (int)Math.Floor(layout.InnerRect.Height / layout.LineHeight));
    }

    private int ComputeMaxScrollLines(ElWinTheme theme) =>
        Math.Max(0, _lines.Count - ComputeVisibleLineCount(theme));

    private void ScrollBy(int delta)
    {
        var max = ComputeMaxScrollLines(Theme);
        SetScrollOffset(_scrollOffsetLines + delta, max);
    }

    private void SetScrollOffset(int value, int max)
    {
        var next = ElMath.Clamp(value, 0, Math.Max(0, max));
        if (_scrollOffsetLines == next)
        {
            return;
        }

        _scrollOffsetLines = next;
        Invalidate();
    }

    private void ScrollToEnd()
    {
        if (!_autoScroll || IsDisposed)
        {
            return;
        }

        _scrollOffsetLines = ComputeMaxScrollLines(Theme);
        Invalidate();
    }

    private void OnLinesChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        foreach (var removed in _subscribed.Where(item => !_lines.Contains(item)).ToList())
        {
            removed.PropertyChanged -= OnLinePropertyChanged;
            _subscribed.Remove(removed);
        }

        foreach (var line in _lines)
        {
            if (_subscribed.Add(line))
            {
                line.PropertyChanged += OnLinePropertyChanged;
            }
        }

        if (_autoScroll)
        {
            _scrollOffsetLines = ComputeMaxScrollLines(Theme);
        }
        else
        {
            _scrollOffsetLines = ElMath.Clamp(_scrollOffsetLines, 0, ComputeMaxScrollLines(Theme));
        }

        Invalidate();
    }

    private void OnLinePropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (_autoScroll)
        {
            _scrollOffsetLines = ComputeMaxScrollLines(Theme);
        }

        Invalidate();
    }

    private sealed class TerminalLayout
    {
        public TerminalLayout(RectangleF headerRect, RectangleF outputRect, RectangleF innerRect, float lineHeight)
        {
            HeaderRect = headerRect;
            OutputRect = outputRect;
            InnerRect = innerRect;
            LineHeight = lineHeight;
        }

        public RectangleF HeaderRect { get; }

        public RectangleF OutputRect { get; }

        public RectangleF InnerRect { get; }

        public float LineHeight { get; }
    }
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _lines.CollectionChanged -= OnLinesChanged;
            foreach (var item in _subscribed)
            {
                item.PropertyChanged -= OnLinePropertyChanged;
            }

            _subscribed.Clear();
        }

        base.Dispose(disposing);
    }

}
