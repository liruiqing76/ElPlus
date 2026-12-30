using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace ElPlus.WinForms;

/// <summary>
/// WinForms 版模型选择器：触发区展示当前模型名称与提供方 / 详情，点击或键盘打开下拉浮层选择模型。
/// <para>
/// 下拉浮层只通过 <see cref="ElWinOverlayManager"/> 创建并挂接；<see cref="SelectedModel"/> 必须属于 <see cref="Models"/> 集合；
/// 选择变化触发 <see cref="SelectionChanged"/>；模型从集合移除时自动清空选中；宽度变化与选中项详情切换自动调整高度。
/// </para>
/// </summary>
public class ElModelPicker : ElControlBase
{
    private const float CardPaddingXDip = 12f;
    private const float CardPaddingYDip = 8f;
    private const float BorderWidthDip = 1f;
    private const float MinHeightDip = 38f;
    private const float DetailGapDip = 2f;
    private const float CaretSizeDip = 12f;
    private const float CaretGapDip = 8f;
    private const float MinPopupWidthDip = 200f;
    private const string DetailSeparator = " · ";

    private readonly ObservableCollection<ElModelOption> _models = new();
    private string _title = string.Empty;
    private string _placeholder = string.Empty;
    private ElModelOption? _selectedModel;
    private bool _open;
    private bool _hover;
    private bool _pressed;
    private bool _hasSelection;
    private string _displayText = string.Empty;
    private string _displayDetail = string.Empty;
    private ModelDropdownList? _activeList;
    private bool _updatingHeight;

    /// <summary>初始化模型选择器。</summary>
    public ElModelPicker()
    {
        AccessibleRole = AccessibleRole.ComboBox;
        AccessibleName = Title;
        TabStop = true;
        Size = new Size(260, 40);
        _models.CollectionChanged += OnModelsChanged;
        UpdateDerived();
        UpdatePreferredHeight();
    }

    /// <summary>无障碍名称 / 标题，默认取 <see cref="ElWinLocale"/> 文案（中文为“选择模型”）。</summary>
    [DefaultValue("")]
    public string Title
    {
        get => _title.Length > 0 ? _title : ElWinLocale.Current.Get("el.ai.model.title");
        set
        {
            var next = value ?? string.Empty;
            if (_title == next)
            {
                return;
            }

            _title = next;
            AccessibleName = Title;
            Invalidate();
        }
    }

    /// <summary>未选中任何模型时的占位文案，默认取 <see cref="ElWinLocale"/> 文案（中文为“选择模型”）。</summary>
    [DefaultValue("")]
    public string Placeholder
    {
        get => _placeholder.Length > 0 ? _placeholder : ElWinLocale.Current.Get("el.ai.model.placeholder");
        set
        {
            var next = value ?? string.Empty;
            if (_placeholder == next)
            {
                return;
            }

            _placeholder = next;
            Invalidate();
        }
    }

    /// <summary>可选模型集合。</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public ObservableCollection<ElModelOption> Models => _models;

    /// <summary>
    /// 当前选中的模型；必须属于 <see cref="Models"/> 集合或为 null。设置变化时触发 <see cref="SelectionChanged"/>。
    /// </summary>
    /// <exception cref="ArgumentException">赋值的模型不在 <see cref="Models"/> 集合中时抛出。</exception>
    [DefaultValue(null)]
    public ElModelOption? SelectedModel
    {
        get => _selectedModel;
        set
        {
            if (ReferenceEquals(_selectedModel, value))
            {
                return;
            }

            if (value is not null && !_models.Contains(value))
            {
                throw new ArgumentException("选中的模型必须属于 Models 集合。", nameof(value));
            }

            ApplySelection(value);
        }
    }

    /// <summary>当前是否已选中模型（只读）。</summary>
    public bool HasSelection => _hasSelection;

    /// <summary>选中模型的名称；未选中时为空字符串（只读）。</summary>
    public string DisplayText => _displayText;

    /// <summary>选中模型的提供方 / 详情拼接文本；无附加信息时为空字符串（只读）。</summary>
    public string DisplayDetail => _displayDetail;

    /// <summary>下拉浮层是否处于打开状态；设为 true 尝试打开，设为 false 关闭。</summary>
    [DefaultValue(false)]
    public bool IsOpen
    {
        get => _open;
        set
        {
            if (value == _open)
            {
                return;
            }

            if (value)
            {
                Open();
            }
            else
            {
                Close();
            }
        }
    }

    /// <summary>选中的模型发生变化时触发（属性值或集合移除导致清空）。</summary>
    public event EventHandler? SelectionChanged;

    /// <summary>当前已挂载的下拉列表（用于测试与内部诊断）；未打开时为 null。</summary>
    internal ModelDropdownList? ActiveList => _activeList;

    /// <summary>打开下拉浮层；未启用、无模型、没有宿主窗体或已打开时不做任何事。</summary>
    /// <exception cref="InvalidOperationException">宿主无法挂载下拉浮层时抛出，并回滚打开状态。</exception>
    public void Open()
    {
        if (!Enabled || _open || _models.Count == 0 || !IsHandleCreated || FindForm() is null)
        {
            return;
        }

        var list = new ModelDropdownList(_models.ToList(), _selectedModel, Theme, DpiScale)
        {
            Width = Math.Max(Width, ScaleDip(MinPopupWidthDip)),
        };
        list.Commit += OnListCommit;
        _activeList = list;
        _open = true;
        Invalidate();
        try
        {
            ElWinOverlayManager.ShowDropdown(this, list, list.Width, OnDropdownClosed);
        }
        catch (InvalidOperationException)
        {
            list.Commit -= OnListCommit;
            _activeList = null;
            _open = false;
            list.Dispose();
            if (!IsDisposed)
            {
                Invalidate();
            }

            throw;
        }
    }

    /// <summary>关闭下拉浮层（若当前由本控件打开）。</summary>
    public void Close()
    {
        if (_open)
        {
            ElWinOverlayManager.HideDropdown();
        }
    }

    /// <summary>切换下拉浮层打开 / 关闭状态。</summary>
    public void Toggle()
    {
        if (!Enabled)
        {
            return;
        }

        if (_open)
        {
            Close();
        }
        else
        {
            Open();
        }
    }

    /// <inheritdoc />
    protected override bool IsInputKey(Keys keyData) => (keyData & Keys.KeyCode) switch
    {
        Keys.Up or Keys.Down or Keys.Enter or Keys.Space or Keys.Escape or Keys.Home or Keys.End => true,
        _ => base.IsInputKey(keyData),
    };

    /// <inheritdoc />
    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        UpdatePreferredHeight();
    }

    /// <inheritdoc />
    protected override void OnControlSizeChanged()
    {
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
    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        if (!_updatingHeight)
        {
            UpdatePreferredHeight();
        }
    }

    /// <inheritdoc />
    protected override void OnEnabledChanged(EventArgs e)
    {
        base.OnEnabledChanged(e);
        if (!Enabled)
        {
            Close();
            _hover = false;
            _pressed = false;
            Cursor = Cursors.Default;
        }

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
        var hover = Enabled && new RectangleF(0, 0, Width, Height).Contains(e.Location);
        if (hover != _hover)
        {
            _hover = hover;
            Cursor = hover ? Cursors.Hand : Cursors.Default;
            Invalidate();
        }
    }

    /// <inheritdoc />
    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        if (_hover || _pressed)
        {
            _hover = false;
            _pressed = false;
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
        _pressed = new RectangleF(0, 0, Width, Height).Contains(e.Location);
        Invalidate();
    }

    /// <inheritdoc />
    protected override void OnMouseUp(MouseEventArgs e)
    {
        var wasPressed = _pressed;
        _pressed = false;
        base.OnMouseUp(e);
        if (wasPressed && Enabled && e.Button == MouseButtons.Left && new RectangleF(0, 0, Width, Height).Contains(e.Location))
        {
            Toggle();
        }
        else
        {
            Invalidate();
        }
    }

    /// <inheritdoc />
    protected override void OnMouseWheel(MouseEventArgs e)
    {
        base.OnMouseWheel(e);
        if (_open)
        {
            _activeList?.HandleWheel(e.Delta);
        }
    }

    /// <inheritdoc />
    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (!Enabled)
        {
            return;
        }

        if (e.KeyCode == Keys.Escape)
        {
            if (_open)
            {
                Close();
                e.Handled = true;
            }

            return;
        }

        if (e.KeyCode == Keys.Down && e.Alt)
        {
            Toggle();
            e.Handled = true;
            return;
        }

        switch (e.KeyCode)
        {
            case Keys.Down:
            case Keys.Up:
                if (_open)
                {
                    _activeList?.MoveHover(e.KeyCode == Keys.Down ? 1 : -1);
                }
                else if (e.KeyCode == Keys.Down)
                {
                    Open();
                }

                e.Handled = true;
                e.SuppressKeyPress = true;
                break;
            case Keys.Enter:
            case Keys.Space:
                if (_open)
                {
                    _activeList?.CommitHovered();
                }
                else
                {
                    Open();
                }

                e.Handled = true;
                e.SuppressKeyPress = true;
                break;
            case Keys.Home:
                if (_open)
                {
                    _activeList?.MoveHoverTo(0);
                    e.Handled = true;
                }

                break;
            case Keys.End:
                if (_open)
                {
                    _activeList?.MoveHoverTo(_models.Count - 1);
                    e.Handled = true;
                }

                break;
        }
    }

    /// <inheritdoc />
    protected override void OnLocaleChanged()
    {
        base.OnLocaleChanged();
        AccessibleName = Title;
    }

    /// <inheritdoc />
    protected override void Render(Graphics g, ElWinTheme theme, RectangleF bounds)
    {
        g.SmoothingMode = SmoothingMode.AntiAlias;
        var radius = ScaleF((float)theme.Scalar(ElTokenKeys.CornerRadiusBase));
        var cardRect = new RectangleF(bounds.X, bounds.Y, Math.Max(1f, bounds.Width), Math.Max(1f, bounds.Height));
        ElPainter.FillRounded(g, cardRect, radius, Enabled ? theme.Color("BgBase") : theme.Color("DisabledBg"));
        if (Enabled && (_hover || _pressed))
        {
            var inner = RectangleF.Inflate(cardRect, -1f, -1f);
            ElPainter.FillRounded(
                g,
                inner,
                Math.Max(0f, radius - 1f),
                _pressed ? theme.Color("Fill") : theme.Color("FillLight"));
        }

        var borderColor = !Enabled
            ? theme.Color("DisabledBorder")
            : _open ? theme.Color("Primary") : _hover ? theme.Color("Border") : theme.Color("BorderLight");
        ElPainter.DrawRounded(g, cardRect, radius, borderColor, ScaleF(BorderWidthDip));
        if (Focused && Enabled)
        {
            ElPainter.DrawFocusRing(
                g,
                RectangleF.Inflate(cardRect, -1f, -1f),
                Math.Max(0f, radius - 1f),
                theme.Color("PrimaryLight5"),
                ScaleF(1.5f));
        }

        var textFont = theme.GetFont((float)theme.Scalar(ElTokenKeys.FontSizeBase), FontStyle.Regular, DpiScale);
        var detailFont = theme.GetFont((float)theme.Scalar(ElTokenKeys.FontSizeExtraSmall), FontStyle.Regular, DpiScale);
        var padX = ScaleF(CardPaddingXDip);
        var left = cardRect.X + padX;
        var right = Math.Max(left + 1f, cardRect.Right - padX);
        var caretSize = ScaleF(CaretSizeDip);
        var caretGap = ScaleF(CaretGapDip);
        var caretRect = new RectangleF(right - caretSize, cardRect.Y + (cardRect.Height - caretSize) / 2f, caretSize, caretSize);
        var textRight = Math.Max(left + 1f, caretRect.X - caretGap);
        var textWidth = Math.Max(1f, textRight - left);

        var hasDetail = !string.IsNullOrEmpty(_displayDetail);
        var detailHeight = hasDetail ? ScaleF(DetailGapDip) + detailFont.Height : 0f;
        var contentHeight = textFont.Height + detailHeight;
        var top = cardRect.Y + Math.Max(0f, (cardRect.Height - contentHeight) / 2f);

        var primaryText = _hasSelection ? _displayText : Placeholder;
        var primaryColor = !Enabled
            ? theme.Color("DisabledText")
            : _hasSelection ? theme.Color("TextPrimary") : theme.Color("TextPlaceholder");
        ElPainter.DrawText(
            g,
            primaryText,
            new Rectangle((int)Math.Round(left), (int)Math.Round(top), (int)Math.Ceiling(textWidth), textFont.Height),
            textFont,
            primaryColor,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        if (hasDetail)
        {
            ElPainter.DrawText(
                g,
                _displayDetail,
                new Rectangle(
                    (int)Math.Round(left),
                    (int)Math.Round(top + textFont.Height + ScaleF(DetailGapDip)),
                    (int)Math.Ceiling(textWidth),
                    detailFont.Height),
                detailFont,
                Enabled ? theme.Color("TextSecondary") : theme.Color("DisabledText"),
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        }

        var caretColor = !Enabled
            ? theme.Color("DisabledText")
            : _open ? theme.Color("Primary") : theme.Color("TextSecondary");
        using var caretBrush = new SolidBrush(caretColor);
        var cx = caretRect.X + caretRect.Width / 2f;
        var cy = caretRect.Y + caretRect.Height / 2f;
        var halfW = caretRect.Width * 0.36f;
        var halfH = caretRect.Height * 0.20f;
        g.FillPolygon(
            caretBrush,
            new[]
            {
                new PointF(cx - halfW, cy - halfH),
                new PointF(cx + halfW, cy - halfH),
                new PointF(cx, cy + halfH),
            });
    }

    private void ApplySelection(ElModelOption? option)
    {
        _selectedModel = option;
        UpdateDerived();
        UpdatePreferredHeight();
        Invalidate();
        SelectionChanged?.Invoke(this, EventArgs.Empty);
    }

    private void UpdateDerived()
    {
        _hasSelection = _selectedModel is not null;
        _displayText = _selectedModel?.Name ?? string.Empty;
        var provider = _selectedModel?.Provider;
        var detail = _selectedModel?.Detail;
        if (!string.IsNullOrEmpty(provider) && !string.IsNullOrEmpty(detail))
        {
            _displayDetail = provider + DetailSeparator + detail;
        }
        else if (!string.IsNullOrEmpty(provider))
        {
            _displayDetail = provider!;
        }
        else if (!string.IsNullOrEmpty(detail))
        {
            _displayDetail = detail!;
        }
        else
        {
            _displayDetail = string.Empty;
        }
    }

    private void UpdatePreferredHeight()
    {
        if (_updatingHeight || IsDisposed || Width <= 0)
        {
            return;
        }

        var theme = Theme;
        var textFont = theme.GetFont((float)theme.Scalar(ElTokenKeys.FontSizeBase), FontStyle.Regular, DpiScale);
        var detailFont = theme.GetFont((float)theme.Scalar(ElTokenKeys.FontSizeExtraSmall), FontStyle.Regular, DpiScale);
        var contentHeight = (float)textFont.Height;
        if (!string.IsNullOrEmpty(_displayDetail))
        {
            contentHeight += ScaleF(DetailGapDip) + detailFont.Height;
        }

        var target = Math.Max(
            (int)Math.Round(ScaleF(MinHeightDip)),
            (int)Math.Round(ScaleF(CardPaddingYDip) * 2f + contentHeight));
        target = Math.Max(1, target);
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

    private void OnModelsChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        var changed = false;
        if (_selectedModel is not null && !_models.Contains(_selectedModel))
        {
            _selectedModel = null;
            UpdateDerived();
            UpdatePreferredHeight();
            changed = true;
        }

        if (_models.Count == 0 && _open)
        {
            Close();
        }

        Invalidate();
        if (changed)
        {
            SelectionChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    private void OnListCommit(int index)
    {
        if (_activeList is not null && index >= 0 && index < _activeList.Items.Count)
        {
            SelectedModel = _activeList.Items[index];
        }

        ElWinOverlayManager.HideDropdown();
        if (!IsDisposed)
        {
            Focus();
            Invalidate();
        }
    }

    private void OnDropdownClosed()
    {
        if (_activeList is not null)
        {
            _activeList.Commit -= OnListCommit;
            _activeList.Dispose();
            _activeList = null;
        }

        _open = false;
        if (!IsDisposed)
        {
            Invalidate();
        }
    }
}
