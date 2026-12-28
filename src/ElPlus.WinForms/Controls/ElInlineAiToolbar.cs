using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace ElPlus.WinForms;

/// <summary>
/// WinForms 版内联 AI 操作条：左侧 AI 徽标 + 水平操作按钮组（如“润色 / 翻译 / 解释 / 总结”）。
/// <para>
/// 鼠标点击操作按钮或聚焦后按左右方向键选择、Enter / 空格激活时触发 <see cref="ActionInvoked"/>；
/// <see cref="Label"/> 为空自动折叠徽标；颜色与尺寸全部走主题令牌。
/// </para>
/// </summary>
public class ElInlineAiToolbar : ElControlBase
{
    private const float CardPaddingXDip = 6f;
    private const float CardPaddingYDip = 4f;
    private const float BorderWidthDip = 1f;
    private const float BadgePaddingXDip = 6f;
    private const float BadgePaddingYDip = 2f;
    private const float BadgeGapDip = 4f;
    private const float ActionHeightDip = 26f;
    private const float ActionPaddingXDip = 8f;
    private const float ActionRadiusDip = 4f;

    private readonly ObservableCollection<ElInlineAction> _actions = new();
    private string _label = "AI";
    private int _hoverIndex = -1;
    private int _pressedIndex = -1;
    private int _selectedIndex = -1;
    private bool _updatingHeight;

    /// <summary>初始化内联 AI 操作条。</summary>
    public ElInlineAiToolbar()
    {
        AccessibleRole = AccessibleRole.Grouping;
        TabStop = true;
        Size = new Size(360, 34);
        _actions.CollectionChanged += OnActionsChanged;
        UpdatePreferredHeight();
    }

    /// <summary>左侧徽标文案，默认“AI”；null 或空表示不展示徽标。</summary>
    [DefaultValue("AI")]
    public string Label
    {
        get => _label;
        set
        {
            var next = value ?? string.Empty;
            if (_label == next)
            {
                return;
            }

            _label = next;
            UpdatePreferredHeight();
            Invalidate();
        }
    }

    /// <summary>内联操作集合（按顺序水平排列）。</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public ObservableCollection<ElInlineAction> Actions => _actions;

    /// <summary>点击或键盘激活某个操作时触发；事件参数提供被触发的操作。</summary>
    public event EventHandler<ElInlineActionEventArgs>? ActionInvoked;

    /// <summary>取指定索引操作按钮的点击区域（控件坐标），用于测试与诊断；索引越界时返回空矩形。</summary>
    internal RectangleF GetActionBounds(int index)
    {
        if (index < 0 || index >= _actions.Count)
        {
            return RectangleF.Empty;
        }

        var layouts = BuildLayouts(Theme);
        return index < layouts.Actions.Count ? layouts.Actions[index].ActionRect : RectangleF.Empty;
    }

    /// <inheritdoc />
    protected override bool IsInputKey(Keys keyData) => (keyData & Keys.KeyCode) switch
    {
        Keys.Left or Keys.Right or Keys.Enter or Keys.Space => true,
        _ => base.IsInputKey(keyData),
    };

    /// <inheritdoc />
    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        UpdatePreferredHeight();
    }

    /// <inheritdoc />
    protected override void OnThemeChanged()
    {
        base.OnThemeChanged();
        UpdatePreferredHeight();
        Invalidate();
    }

    /// <inheritdoc />
    protected override void OnEnabledChanged(EventArgs e)
    {
        base.OnEnabledChanged(e);
        _hoverIndex = -1;
        _pressedIndex = -1;
        Cursor = Cursors.Default;
        Invalidate();
    }

    /// <inheritdoc />
    protected override void OnGotFocus(EventArgs e)
    {
        base.OnGotFocus(e);
        Invalidate();
    }

    /// <inheritdoc />
    protected override void OnLostFocus(EventArgs e)
    {
        base.OnLostFocus(e);
        Invalidate();
    }

    /// <inheritdoc />
    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        var index = Enabled ? HitAction(e.Location) : -1;
        if (index != _hoverIndex)
        {
            _hoverIndex = index;
            Cursor = index >= 0 ? Cursors.Hand : Cursors.Default;
            Invalidate();
        }
    }

    /// <inheritdoc />
    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        if (_hoverIndex >= 0 || _pressedIndex >= 0)
        {
            _hoverIndex = -1;
            _pressedIndex = -1;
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

        Focus();
        var index = HitAction(e.Location);
        _pressedIndex = index;
        if (index >= 0)
        {
            _selectedIndex = index;
        }

        Invalidate();
    }

    /// <inheritdoc />
    protected override void OnMouseUp(MouseEventArgs e)
    {
        var pressedIndex = _pressedIndex;
        _pressedIndex = -1;
        base.OnMouseUp(e);
        if (pressedIndex < 0 || !Enabled || e.Button != MouseButtons.Left)
        {
            Invalidate();
            return;
        }

        var index = HitAction(e.Location);
        if (index == pressedIndex && index >= 0 && index < _actions.Count)
        {
            RaiseActionInvoked(_actions[index]);
        }

        Invalidate();
    }

    /// <inheritdoc />
    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (!Enabled || _actions.Count == 0)
        {
            return;
        }

        switch (e.KeyCode)
        {
            case Keys.Left:
                _selectedIndex = _selectedIndex <= 0 ? _actions.Count - 1 : _selectedIndex - 1;
                Invalidate();
                e.Handled = true;
                e.SuppressKeyPress = true;
                break;
            case Keys.Right:
                _selectedIndex = _selectedIndex < 0 || _selectedIndex >= _actions.Count - 1 ? 0 : _selectedIndex + 1;
                Invalidate();
                e.Handled = true;
                e.SuppressKeyPress = true;
                break;
            case Keys.Enter:
            case Keys.Space:
                if (_selectedIndex >= 0 && _selectedIndex < _actions.Count)
                {
                    RaiseActionInvoked(_actions[_selectedIndex]);
                    e.Handled = true;
                    e.SuppressKeyPress = true;
                }

                break;
        }
    }

    /// <inheritdoc />
    protected override void Render(Graphics g, ElWinTheme theme, RectangleF bounds)
    {
        g.SmoothingMode = SmoothingMode.AntiAlias;
        var cardRect = new RectangleF(bounds.X, bounds.Y, Math.Max(1f, bounds.Width), Math.Max(1f, bounds.Height));
        var radius = ScaleF((float)theme.Scalar(ElTokenKeys.CornerRadiusLarge));
        ElPainter.FillRounded(g, cardRect, radius, Enabled ? theme.Color("BgOverlay") : theme.Color("DisabledBg"));
        ElPainter.DrawRounded(
            g,
            cardRect,
            radius,
            Enabled ? theme.Color("BorderLight") : theme.Color("DisabledBorder"),
            ScaleF(BorderWidthDip));

        var badgeFont = theme.GetFont((float)theme.Scalar(ElTokenKeys.FontSizeExtraSmall), FontStyle.Bold, DpiScale);
        var actionFont = theme.GetFont((float)theme.Scalar(ElTokenKeys.FontSizeExtraSmall), FontStyle.Regular, DpiScale);
        var layout = BuildLayouts(theme, badgeFont, actionFont);

        if (layout.BadgeRect.Width > 0f && !string.IsNullOrEmpty(Label))
        {
            ElPainter.FillRounded(
                g,
                layout.BadgeRect,
                ScaleF((float)theme.Scalar(ElTokenKeys.CornerRadiusBase)),
                Enabled ? theme.Color("PrimaryLight9") : theme.Color("DisabledBg"));
            ElPainter.DrawText(
                g,
                Label,
                Rectangle.Round(layout.BadgeRect),
                badgeFont,
                Enabled ? theme.Color("Primary") : theme.Color("DisabledText"),
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        }

        var actionRadius = ScaleF(ActionRadiusDip);
        foreach (var action in layout.Actions)
        {
            var hovered = Enabled && action.Index == _hoverIndex;
            var pressed = Enabled && action.Index == _pressedIndex;
            var focused = Focused && Enabled && action.Index == _selectedIndex;
            if (pressed)
            {
                ElPainter.FillRounded(g, action.ActionRect, actionRadius, theme.Color("Fill"));
            }
            else if (hovered)
            {
                ElPainter.FillRounded(g, action.ActionRect, actionRadius, theme.Color("FillLight"));
            }

            if (focused)
            {
                ElPainter.DrawFocusRing(
                    g,
                    RectangleF.Inflate(action.ActionRect, -1f, -1f),
                    Math.Max(0f, actionRadius - 1f),
                    theme.Color("Primary"),
                    ScaleF(1.5f));
            }

            ElPainter.DrawText(
                g,
                action.Item.Text,
                Rectangle.Round(action.ActionRect),
                actionFont,
                Enabled ? theme.Color("TextRegular") : theme.Color("DisabledText"),
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        }
    }

    private int HitAction(Point location)
    {
        var layouts = BuildLayouts(Theme);
        for (var i = layouts.Actions.Count - 1; i >= 0; i--)
        {
            if (layouts.Actions[i].ActionRect.Contains(location))
            {
                return layouts.Actions[i].Index;
            }
        }

        return -1;
    }

    private void RaiseActionInvoked(ElInlineAction action)
    {
        ActionInvoked?.Invoke(this, new ElInlineActionEventArgs(action));
    }

    private ToolbarLayout BuildLayouts(ElWinTheme theme)
    {
        var badgeFont = theme.GetFont((float)theme.Scalar(ElTokenKeys.FontSizeExtraSmall), FontStyle.Bold, DpiScale);
        var actionFont = theme.GetFont((float)theme.Scalar(ElTokenKeys.FontSizeExtraSmall), FontStyle.Regular, DpiScale);
        return BuildLayouts(theme, badgeFont, actionFont);
    }

    private ToolbarLayout BuildLayouts(ElWinTheme theme, Font badgeFont, Font actionFont)
    {
        var padX = ScaleF(CardPaddingXDip);
        var padY = ScaleF(CardPaddingYDip);
        var left = padX;
        var actionHeight = ScaleF(ActionHeightDip);
        var actions = new List<ActionLayout>();
        var badgeRect = RectangleF.Empty;
        var badgeHeight = badgeFont.Height + ScaleF(BadgePaddingYDip) * 2f;
        var contentHeight = Math.Max(actionHeight, string.IsNullOrEmpty(Label) ? 0f : badgeHeight);
        var top = padY + Math.Max(0f, (contentHeight - actionHeight) / 2f);
        _ = theme;

        var x = left;
        if (!string.IsNullOrEmpty(Label))
        {
            var badgeWidth = Math.Max(1f, TextRenderer.MeasureText(Label, badgeFont).Width) + ScaleF(BadgePaddingXDip) * 2f;
            badgeRect = new RectangleF(x, padY + Math.Max(0f, (contentHeight - badgeHeight) / 2f), badgeWidth, badgeHeight);
            x = badgeRect.Right + ScaleF(BadgeGapDip);
        }

        var actionPadX = ScaleF(ActionPaddingXDip);
        for (var i = 0; i < _actions.Count; i++)
        {
            var item = _actions[i];
            var textWidth = Math.Max(1f, TextRenderer.MeasureText(item.Text, actionFont).Width);
            var width = textWidth + actionPadX * 2f;
            actions.Add(new ActionLayout(i, item, new RectangleF(x, top, width, actionHeight)));
            x += width;
        }

        return new ToolbarLayout(badgeRect, actions, padY * 2f + contentHeight);
    }

    private void UpdatePreferredHeight()
    {
        if (_updatingHeight || IsDisposed || Width <= 0)
        {
            return;
        }

        var target = Math.Max(1, (int)Math.Round(BuildLayouts(Theme).TotalHeight));
        if (Height == target)
        {
            return;
        }

        _updatingHeight = true;
        try
        {
            Height = target;
        }
        finally
        {
            _updatingHeight = false;
        }
    }

    private void OnActionsChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        if (_selectedIndex >= _actions.Count)
        {
            _selectedIndex = _actions.Count - 1;
        }

        _hoverIndex = -1;
        _pressedIndex = -1;
        UpdatePreferredHeight();
        Invalidate();
    }

    private sealed class ActionLayout
    {
        public ActionLayout(int index, ElInlineAction item, RectangleF actionRect)
        {
            Index = index;
            Item = item;
            ActionRect = actionRect;
        }

        public int Index { get; }

        public ElInlineAction Item { get; }

        public RectangleF ActionRect { get; }
    }

    private sealed class ToolbarLayout
    {
        public ToolbarLayout(RectangleF badgeRect, List<ActionLayout> actions, float totalHeight)
        {
            BadgeRect = badgeRect;
            Actions = actions;
            TotalHeight = totalHeight;
        }

        public RectangleF BadgeRect { get; }

        public List<ActionLayout> Actions { get; }

        public float TotalHeight { get; }
    }
}
