using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace ElPlus.WinForms;

/// <summary>
/// WinForms 版 AI 提示词输入器：自绘外框 + 内部多行原生 <see cref="TextBox"/> + 附件 chip + 底部状态 / 动作区。
/// <para>
/// 默认 Enter 提交、Shift+Enter 换行，组合输入期间（IME）不提交；<see cref="IsStreaming"/> 为 true 时动作按钮切换为停止。
/// 外观全部由 <see cref="ElWinTheme"/> 令牌驱动；编辑器字体经 <see cref="ElTrackedFont"/> 复用。
/// </para>
/// </summary>
public class ElPromptComposer : ElControlBase
{
    private const float PaddingDip = 12f;
    private const float GapDip = 8f;
    private const float ChipGapDip = 6f;
    private const float ChipPaddingXDip = 8f;
    private const float ChipPaddingYDip = 3f;
    private const float ActionPaddingXDip = 16f;
    private const float FooterDotDip = 6f;
    private const float FooterDotGapDip = 6f;

    private readonly PromptTextBox _input;
    private readonly ElTrackedFont _editorFontTracker = new();
    private readonly List<AttachmentLayout> _attachmentLayouts = new();
    private string _placeholder = string.Empty;
    private string _modelName = string.Empty;
    private string _statusText = string.Empty;
    private bool _isStreaming;
    private bool _submitOnEnter = true;
    private string _sendText = string.Empty;
    private string _stopText = string.Empty;
    private RectangleF _actionRect;
    private bool _hoverAction;
    private bool _pressedAction;

    /// <summary>初始化提示词输入器。</summary>
    public ElPromptComposer()
    {
        AccessibleRole = AccessibleRole.Grouping;
        TabStop = false;
        Size = new Size(520, 156);
        _input = new PromptTextBox
        {
            BorderStyle = BorderStyle.None,
            Multiline = true,
            AcceptsReturn = true,
            AcceptsTab = false,
            WordWrap = true,
            ScrollBars = ScrollBars.Vertical,
            AutoSize = false,
            TabStop = true,
            AccessibleName = ElWinLocale.Current.Get("el.ai.composer.aria"),
        };
        _input.TextChanged += (_, _) =>
        {
            OnTextChanged(EventArgs.Empty);
            Invalidate();
        };
        _input.KeyDown += OnInputKeyDown;
        _input.GotFocus += (_, _) => Invalidate();
        _input.LostFocus += (_, _) => Invalidate();
        Controls.Add(_input);
        Attachments.CollectionChanged += OnAttachmentsChanged;
    }

    /// <summary>附件集合（按添加顺序展示）。</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public ObservableCollection<ElPromptAttachment> Attachments { get; } = new();

    /// <summary>输入文本（隐藏基类 <see cref="Control.Text"/>，读写内部多行编辑器文本）。</summary>
    [Browsable(true)]
    [DefaultValue("")]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public new string Text
    {
        get => _input.Text;
        set => _input.Text = value ?? string.Empty;
    }

    /// <summary>占位文案，默认空字符串。</summary>
    [DefaultValue("")]
    public string Placeholder
    {
        get => _placeholder;
        set
        {
            _placeholder = value ?? string.Empty;
            ElTextBoxHelper.SetPlaceholder(_input, _placeholder);
            Invalidate();
        }
    }

    /// <summary>底部展示的模型名称，默认空字符串（不显示）。</summary>
    [DefaultValue("")]
    public string ModelName
    {
        get => _modelName;
        set
        {
            _modelName = value ?? string.Empty;
            Invalidate();
        }
    }

    /// <summary>底部展示的状态文本，默认空字符串（不显示）。</summary>
    [DefaultValue("")]
    public string StatusText
    {
        get => _statusText;
        set
        {
            _statusText = value ?? string.Empty;
            Invalidate();
        }
    }

    /// <summary>是否正在流式输出，默认 false；为 true 时动作按钮切换为停止。</summary>
    [DefaultValue(false)]
    public bool IsStreaming
    {
        get => _isStreaming;
        set
        {
            if (_isStreaming == value)
            {
                return;
            }

            _isStreaming = value;
            LayoutContent();
            Invalidate();
        }
    }

    /// <summary>是否允许按 Enter 提交（Shift+Enter 始终换行），默认 true。</summary>
    [DefaultValue(true)]
    public bool SubmitOnEnter
    {
        get => _submitOnEnter;
        set => _submitOnEnter = value;
    }

    /// <summary>非流式状态下动作按钮的文案，默认取 <see cref="ElWinLocale"/> 文案（中文为“发送”）。</summary>
    [DefaultValue("")]
    public string SendText
    {
        get => _sendText.Length > 0 ? _sendText : ElWinLocale.Current.Get("el.ai.composer.send");
        set
        {
            _sendText = value ?? string.Empty;
            LayoutContent();
            Invalidate();
        }
    }

    /// <summary>流式状态下动作按钮的文案，默认取 <see cref="ElWinLocale"/> 文案（中文为“停止”）。</summary>
    [DefaultValue("")]
    public string StopText
    {
        get => _stopText.Length > 0 ? _stopText : ElWinLocale.Current.Get("el.ai.composer.stop");
        set
        {
            _stopText = value ?? string.Empty;
            if (_isStreaming)
            {
                LayoutContent();
            }

            Invalidate();
        }
    }

    /// <summary>动作按钮当前命中区域（供测试与诊断使用）。</summary>
    internal RectangleF ActionBounds => _actionRect;

    /// <summary>是否可提交（文本非空白且未在流式中）。</summary>
    [Browsable(false)]
    public bool CanSubmit => !_isStreaming && !string.IsNullOrWhiteSpace(Text);

    /// <summary>动作按钮是否可用（流式中或可提交）。</summary>
    [Browsable(false)]
    public bool IsActionEnabled => _isStreaming || CanSubmit;

    /// <summary>动作按钮当前文案（发送文案或停止文案）。</summary>
    [Browsable(false)]
    public string ActionText => _isStreaming ? StopText : SendText;

    /// <summary>用户请求发送时触发（按钮点击或 Enter 提交）。</summary>
    public event EventHandler? SendRequested;

    /// <summary>流式状态下用户请求停止时触发（按钮点击或调用 <see cref="Submit"/>）。</summary>
    public event EventHandler? StopRequested;

    /// <summary>触发发送或停止：流式中触发 <see cref="StopRequested"/>，可提交时触发 <see cref="SendRequested"/>，否则不做任何事。</summary>
    public void Submit()
    {
        if (_isStreaming)
        {
            StopRequested?.Invoke(this, EventArgs.Empty);
            return;
        }

        if (CanSubmit)
        {
            SendRequested?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <summary>添加一个附件；名称为空白时不添加。</summary>
    /// <param name="name">附件名称（首尾空白会被去除）。</param>
    /// <param name="detail">附件附加说明；null 表示不展示。</param>
    /// <returns>添加成功的附件；名称为空白时返回 null。</returns>
    public ElPromptAttachment? AddAttachment(string name, string? detail = null)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return null;
        }

        var attachment = new ElPromptAttachment(name, detail);
        Attachments.Add(attachment);
        return attachment;
    }

    /// <summary>移除指定附件。</summary>
    /// <param name="attachment">要移除的附件。</param>
    /// <returns>找到并移除返回 true；否则返回 false。</returns>
    public bool RemoveAttachment(ElPromptAttachment? attachment)
    {
        return attachment is not null && Attachments.Remove(attachment);
    }

    /// <summary>清空输入文本与全部附件（不改变 <see cref="IsStreaming"/> 状态，也不触发发送 / 停止事件）。</summary>
    public void Clear()
    {
        Text = string.Empty;
        Attachments.Clear();
    }

    /// <inheritdoc />
    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        ApplyEditorMetrics();
        LayoutContent();
    }

    /// <inheritdoc />
    protected override void OnControlSizeChanged()
    {
        ApplyEditorMetrics();
        LayoutContent();
    }

    /// <inheritdoc />
    protected override void OnThemeChanged()
    {
        ApplyEditorMetrics();
        base.OnThemeChanged();
        LayoutContent();
    }

    /// <inheritdoc />
    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        LayoutContent();
    }

    /// <inheritdoc />
    protected override void OnEnabledChanged(EventArgs e)
    {
        base.OnEnabledChanged(e);
        if (_input is not null)
        {
            _input.Enabled = Enabled;
            ApplyEditorColors(Theme);
        }

        Invalidate();
    }

    /// <inheritdoc />
    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        var overAction = _actionRect.Contains(e.Location);
        if (overAction != _hoverAction)
        {
            _hoverAction = overAction;
            Cursor = overAction && IsActionEnabled ? Cursors.Hand : Cursors.Default;
            Invalidate();
        }
        else if (overAction)
        {
            Cursor = IsActionEnabled ? Cursors.Hand : Cursors.Default;
        }
    }

    /// <inheritdoc />
    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        _hoverAction = false;
        _pressedAction = false;
        Cursor = Cursors.Default;
        Invalidate();
    }

    /// <inheritdoc />
    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button != MouseButtons.Left || !Enabled)
        {
            return;
        }

        if (_actionRect.Contains(e.Location))
        {
            _pressedAction = true;
            Invalidate();
            return;
        }

        for (var i = _attachmentLayouts.Count - 1; i >= 0; i--)
        {
            if (_attachmentLayouts[i].RemoveRect.Contains(e.Location))
            {
                RemoveAttachment(_attachmentLayouts[i].Attachment);
                _input.Focus();
                return;
            }
        }

        _input.Focus();
    }

    /// <inheritdoc />
    protected override void OnMouseUp(MouseEventArgs e)
    {
        var wasPressed = _pressedAction;
        _pressedAction = false;
        base.OnMouseUp(e);
        if (wasPressed && _actionRect.Contains(e.Location))
        {
            Submit();
            _input.Focus();
        }

        Invalidate();
    }

    /// <inheritdoc />
    protected override void OnLocaleChanged()
    {
        base.OnLocaleChanged();
        _input.AccessibleName = ElWinLocale.Current.Get("el.ai.composer.aria");
        LayoutContent();
        Invalidate();
    }

    /// <inheritdoc />
    protected override void Render(Graphics g, ElWinTheme theme, RectangleF bounds)
    {
        g.SmoothingMode = SmoothingMode.AntiAlias;
        var disabled = !Enabled;
        var focused = _input.Focused || Focused;
        var radius = ScaleF((float)theme.Scalar(ElTokenKeys.CornerRadiusLarge));
        var background = disabled ? theme.Color("DisabledBg") : theme.Color("BgBase");
        var borderColor = disabled
            ? theme.Color("DisabledBorder")
            : focused
                ? theme.Color("Primary")
                : IsHover ? theme.Color("BorderLight") : theme.Color("Border");

        ElPainter.FillRounded(g, bounds, radius, background);
        ElPainter.DrawRounded(g, bounds, radius, borderColor, focused ? ScaleF(1.5f) : ScaleF(1f));

        DrawAttachments(g, theme);
        DrawFooter(g, theme);
    }

    private void DrawAttachments(Graphics g, ElWinTheme theme)
    {
        if (_attachmentLayouts.Count == 0)
        {
            return;
        }

        var chipFont = theme.GetFont((float)theme.Scalar(ElTokenKeys.FontSizeExtraSmall), FontStyle.Regular, DpiScale);
        var removeFont = theme.GetFont((float)theme.Scalar(ElTokenKeys.FontSizeSmall), FontStyle.Regular, DpiScale);
        var radius = ScaleF((float)theme.Scalar(ElTokenKeys.CornerRadiusBase));
        foreach (var layout in _attachmentLayouts)
        {
            ElPainter.FillRounded(g, layout.ChipRect, radius, theme.Color("FillLight"));
            ElPainter.DrawRounded(g, layout.ChipRect, radius, theme.Color("BorderLight"), ScaleF(1f));
            var textRect = Rectangle.Round(new RectangleF(
                layout.ChipRect.X + ScaleF(ChipPaddingXDip),
                layout.ChipRect.Y,
                Math.Max(0, layout.ChipRect.Width - ScaleF(ChipPaddingXDip * 2f) - layout.RemoveRect.Width),
                layout.ChipRect.Height));
            ElPainter.DrawText(
                g,
                layout.Text,
                textRect,
                chipFont,
                theme.Color("TextRegular"),
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            ElPainter.DrawText(
                g,
                "×",
                Rectangle.Round(layout.RemoveRect),
                removeFont,
                theme.Color("TextSecondary"),
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
        }
    }

    private void DrawFooter(Graphics g, ElWinTheme theme)
    {
        var footerFont = theme.GetFont((float)theme.Scalar(ElTokenKeys.FontSizeExtraSmall), FontStyle.Regular, DpiScale);
        var pad = ScaleF(PaddingDip);
        var footerMidY = _actionRect.Y + _actionRect.Height / 2f;
        var dot = ScaleF(FooterDotDip);
        var dotRect = new RectangleF(pad, footerMidY - dot / 2f, dot, dot);
        using (var dotBrush = new SolidBrush(_isStreaming ? theme.Color("Primary") : theme.Color("TextPlaceholder")))
        {
            g.FillEllipse(dotBrush, dotRect);
        }

        var footerTextX = pad + dot + ScaleF(FooterDotGapDip);
        var footerText = string.IsNullOrEmpty(_modelName) ? _statusText : string.IsNullOrEmpty(_statusText) ? _modelName : $"{_statusText}   {_modelName}";
        if (!string.IsNullOrEmpty(footerText))
        {
            var footerRect = Rectangle.Round(new RectangleF(
                footerTextX,
                _actionRect.Y,
                Math.Max(0, _actionRect.X - ScaleF(GapDip) - footerTextX),
                _actionRect.Height));
            ElPainter.DrawText(
                g,
                footerText,
                footerRect,
                footerFont,
                theme.Color("TextSecondary"),
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        }

        var enabled = IsActionEnabled;
        Color fill;
        Color border;
        Color textColor;
        if (!enabled)
        {
            fill = theme.Color("DisabledBg");
            border = theme.Color("DisabledBorder");
            textColor = theme.Color("DisabledText");
        }
        else if (_isStreaming)
        {
            fill = _pressedAction ? theme.Color("DangerDark2") : _hoverAction ? theme.Color("DangerLight3") : theme.Color("Danger");
            border = fill;
            textColor = theme.Color("White");
        }
        else
        {
            fill = _pressedAction ? theme.Color("PrimaryDark2") : _hoverAction ? theme.Color("PrimaryLight3") : theme.Color("Primary");
            border = fill;
            textColor = theme.Color("White");
        }

        var actionRadius = ScaleF((float)theme.Scalar(ElTokenKeys.CornerRadiusBase));
        ElPainter.FillRounded(g, _actionRect, actionRadius, fill);
        ElPainter.DrawRounded(g, _actionRect, actionRadius, border, ScaleF(1f));
        var actionFont = theme.GetFont((float)theme.Scalar(ElTokenKeys.FontSizeSmall), FontStyle.Regular, DpiScale);
        ElPainter.DrawText(
            g,
            ActionText,
            Rectangle.Round(_actionRect),
            actionFont,
            textColor,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
    }

    private void OnInputKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.KeyCode != Keys.Enter || !_submitOnEnter || _isStreaming || _input.IsImeComposing)
        {
            return;
        }

        if ((e.Modifiers & Keys.Shift) == Keys.Shift)
        {
            return;
        }

        if (CanSubmit)
        {
            e.SuppressKeyPress = true;
            e.Handled = true;
            Submit();
        }
    }

    private void OnAttachmentsChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        LayoutContent();
        Invalidate();
    }

    private void ApplyEditorMetrics()
    {
        if (_input is null || _input.IsDisposed)
        {
            return;
        }

        var theme = Theme;
        _input.Font = _editorFontTracker.Get(theme, (float)theme.Scalar(ElTokenKeys.FontSizeBase), FontStyle.Regular, DpiScale);
        ApplyEditorColors(theme);
        ElTextBoxHelper.SetPlaceholder(_input, _placeholder);
    }

    private void ApplyEditorColors(ElWinTheme theme)
    {
        if (_input is null || _input.IsDisposed)
        {
            return;
        }

        var disabled = !Enabled;
        _input.BackColor = disabled ? theme.Color("DisabledBg") : theme.Color("BgBase");
        _input.ForeColor = disabled ? theme.Color("DisabledText") : theme.Color("TextRegular");
    }

    private void LayoutContent()
    {
        if (_input is null || _input.IsDisposed || IsDisposed)
        {
            return;
        }

        var theme = Theme;
        var pad = ScaleF(PaddingDip);
        var chipFont = theme.GetFont((float)theme.Scalar(ElTokenKeys.FontSizeExtraSmall), FontStyle.Regular, DpiScale);
        var actionFont = theme.GetFont((float)theme.Scalar(ElTokenKeys.FontSizeSmall), FontStyle.Regular, DpiScale);
        var chipGap = ScaleF(ChipGapDip);
        var gap = ScaleF(GapDip);
        var maxX = Width - pad;

        _attachmentLayouts.Clear();
        var x = pad;
        var rowTop = pad;
        var rowHeight = 0f;
        foreach (var attachment in Attachments)
        {
            var text = string.IsNullOrEmpty(attachment.Detail) ? attachment.Name : $"{attachment.Name} · {attachment.Detail}";
            var textSize = TextRenderer.MeasureText(text, chipFont);
            var removeSize = ScaleF(14f);
            var chipWidth = ScaleF(ChipPaddingXDip * 2f) + textSize.Width + removeSize + ScaleF(2f);
            var chipHeight = Math.Max(ScaleF(24f), textSize.Height + ScaleF(ChipPaddingYDip * 2f));
            if (x > pad && x + chipWidth > maxX)
            {
                x = pad;
                rowTop += rowHeight + chipGap;
                rowHeight = 0f;
            }

            var chipRect = new RectangleF(x, rowTop, chipWidth, chipHeight);
            var removeRect = new RectangleF(
                chipRect.Right - ScaleF(ChipPaddingXDip) - removeSize,
                chipRect.Y + (chipRect.Height - removeSize) / 2f,
                removeSize,
                removeSize);
            _attachmentLayouts.Add(new AttachmentLayout(attachment, text, chipRect, removeRect));
            x += chipWidth + chipGap;
            rowHeight = Math.Max(rowHeight, chipHeight);
        }

        var contentTop = _attachmentLayouts.Count > 0 ? rowTop + rowHeight + gap : pad;
        var actionHeight = Math.Max(ScaleF(26f), ScaleF((float)theme.ControlHeight(ElSize.Default)));
        var actionText = ActionText.Length == 0 ? " " : ActionText;
        var actionWidth = Math.Max(ScaleF(72f), TextRenderer.MeasureText(actionText, actionFont).Width + ScaleF(ActionPaddingXDip * 2f));
        _actionRect = new RectangleF(Width - pad - actionWidth, Height - pad - actionHeight, actionWidth, actionHeight);

        var editorBottom = _actionRect.Y - gap;
        var editorLeft = (int)Math.Round(pad);
        var editorTop = (int)Math.Round(contentTop);
        var editorWidth = Math.Max(1, (int)Math.Round(Width - pad * 2f));
        var editorHeight = Math.Max(1, (int)Math.Round(editorBottom - contentTop));
        var target = new Rectangle(editorLeft, editorTop, editorWidth, editorHeight);
        if (_input.Bounds != target)
        {
            _input.Bounds = target;
        }
    }

    /// <inheritdoc />
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _editorFontTracker.Dispose();
        }

        base.Dispose(disposing);
    }

    private sealed class AttachmentLayout
    {
        public AttachmentLayout(ElPromptAttachment attachment, string text, RectangleF chipRect, RectangleF removeRect)
        {
            Attachment = attachment;
            Text = text;
            ChipRect = chipRect;
            RemoveRect = removeRect;
        }

        public ElPromptAttachment Attachment { get; }

        public string Text { get; }

        public RectangleF ChipRect { get; }

        public RectangleF RemoveRect { get; }
    }

    private sealed class PromptTextBox : TextBox
    {
        private const int WmImeStartComposition = 0x010D;
        private const int WmImeEndComposition = 0x010E;
        private const int WmKillFocus = 0x0008;

        public bool IsImeComposing { get; private set; }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == WmImeStartComposition)
            {
                IsImeComposing = true;
            }
            else if (m.Msg == WmImeEndComposition || m.Msg == WmKillFocus)
            {
                IsImeComposing = false;
            }

            base.WndProc(ref m);
        }
    }
}
