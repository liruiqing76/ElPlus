using System.ComponentModel;
using System.Drawing;

namespace ElPlus.WinForms;

/// <summary>
/// WinForms 引导卡片，对应 Element Plus 的 <c>el-tour</c>。
/// 自绘步骤卡片，支持上一步 / 下一步 / 完成 / 关闭、键盘左右与 Esc，
/// 步骤可关联目标控件并自动贴近目标显示。
/// </summary>
public class ElTour : ElControlBase
{
    private readonly List<ElTourStep> _steps = new();
    private int _currentIndex;
    private bool _isOpen;
    private RectangleF _prevRect;
    private RectangleF _nextRect;
    private RectangleF _closeRect;
    private RectangleF _skipRect;
    private string _finishText = string.Empty;
    private string _previousText = string.Empty;
    private string _nextText = string.Empty;
    private string _skipText = string.Empty;

    /// <summary>初始化引导卡片。</summary>
    public ElTour()
    {
        Size = new Size(320, 164);
        Visible = false;
        TabStop = true;
        AccessibleRole = AccessibleRole.Dialog;
    }

    /// <summary>引导步骤列表。</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public IList<ElTourStep> Steps => _steps;

    /// <summary>当前是否为最后一步，默认 true（尚无步骤时）；对齐 WPF ElTour.IsLastStep。</summary>
    [Browsable(false)]
    public bool IsLastStep => _steps.Count == 0 || _currentIndex >= _steps.Count - 1;

    /// <summary>上一步按钮文案，默认「上一步」；对齐 WPF ElTour.PrevText。</summary>
    [DefaultValue("")]
    public string PrevText
    {
        get => _previousText.Length > 0 ? _previousText : ElWinLocale.Current.TourPrevText;
        set
        {
            _previousText = value ?? string.Empty;
            Invalidate();
        }
    }

    /// <summary>跳过按钮文案，默认「跳过」；对齐 WPF ElTour.SkipText。</summary>
    [DefaultValue("")]
    public string SkipText
    {
        get => _skipText.Length > 0 ? _skipText : ElWinLocale.Current.TourSkipText;
        set
        {
            _skipText = value ?? string.Empty;
            Invalidate();
        }
    }

    /// <summary>是否处于打开状态，默认 false。</summary>
    [DefaultValue(false)]
    public bool IsOpen
    {
        get => _isOpen;
        set
        {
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

    /// <summary>当前步骤索引，默认 0；变化时触发 <see cref="StepChanged"/>。</summary>
    [DefaultValue(0)]
    public int CurrentIndex
    {
        get => _currentIndex;
        set
        {
            if (_steps.Count == 0)
            {
                _currentIndex = 0;
                return;
            }

            var normalized = ElMath.Clamp(value, 0, _steps.Count - 1);
            if (_currentIndex == normalized)
            {
                return;
            }

            _currentIndex = normalized;
            PlaceNearTarget();
            Invalidate();
            StepChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <summary>当前步骤；无步骤时返回 null。</summary>
    [Browsable(false)]
    public ElTourStep? CurrentStep =>
        _currentIndex >= 0 && _currentIndex < _steps.Count ? _steps[_currentIndex] : null;

    /// <summary>完成按钮文本，默认取 <see cref="ElWinLocale"/> 对应文案（中文为“完成”）。</summary>
    [DefaultValue("")]
    public string FinishText
    {
        get => _finishText.Length > 0 ? _finishText : ElWinLocale.Current.TourFinishText;
        set
        {
            _finishText = value ?? string.Empty;
            Invalidate();
        }
    }

    /// <summary>上一步按钮文本，默认取 <see cref="ElWinLocale"/> 对应文案（中文为“上一步”）。</summary>
    [DefaultValue("")]
    public string PreviousText
    {
        get => _previousText.Length > 0 ? _previousText : ElWinLocale.Current.TourPrevText;
        set
        {
            _previousText = value ?? string.Empty;
            Invalidate();
        }
    }

    /// <summary>下一步按钮文本，默认取 <see cref="ElWinLocale"/> 对应文案（中文为“下一步”）。</summary>
    [DefaultValue("")]
    public string NextText
    {
        get => _nextText.Length > 0 ? _nextText : ElWinLocale.Current.TourNextText;
        set
        {
            _nextText = value ?? string.Empty;
            Invalidate();
        }
    }

    /// <summary>步骤变化时触发。</summary>
    public event EventHandler? StepChanged;

    /// <summary>最后一步点击完成时触发。</summary>
    public event EventHandler? Finished;

    /// <summary>引导关闭时触发。</summary>
    public event EventHandler? Closed;

    /// <summary>打开引导并定位到第一步。</summary>
    public void Open()
    {
        if (_steps.Count == 0)
        {
            return;
        }

        _currentIndex = 0;
        _isOpen = true;
        Visible = true;
        BringToFront();
        PlaceNearTarget();
        Invalidate();
        if (CanFocus)
        {
            Focus();
        }

        StepChanged?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>关闭引导并触发 <see cref="Closed"/>。</summary>
    public void Close()
    {
        if (!_isOpen)
        {
            return;
        }

        _isOpen = false;
        Visible = false;
        Invalidate();
        Closed?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>进入下一步；已是最后一步时触发 <see cref="Finished"/> 并关闭。</summary>
    public void Next()
    {
        if (!_isOpen)
        {
            return;
        }

        if (_currentIndex >= _steps.Count - 1)
        {
            Finished?.Invoke(this, EventArgs.Empty);
            Close();
            return;
        }

        CurrentIndex = _currentIndex + 1;
    }

    /// <summary>返回上一步。</summary>
    public void Previous()
    {
        if (_isOpen && _currentIndex > 0)
        {
            CurrentIndex = _currentIndex - 1;
        }
    }

    /// <summary>返回上一步；已是第一步时不做任何事；对齐 WPF ElTour.Prev。</summary>
    public void Prev() => Previous();

    /// <summary>跳过并关闭引导（不触发 <see cref="Finished"/>）；对齐 WPF ElTour.Skip。</summary>
    public void Skip() => Close();

    /// <inheritdoc />
    protected override void OnThemeChanged()
    {
        Invalidate();
        base.OnThemeChanged();
    }

    /// <inheritdoc />
    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        Invalidate();
    }

    /// <inheritdoc />
    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (!_isOpen || !Enabled || e.Button != MouseButtons.Left)
        {
            return;
        }

        if (_closeRect.Contains(e.Location))
        {
            Close();
        }
        else if (_skipRect.Contains(e.Location))
        {
            Skip();
        }
        else if (_prevRect.Contains(e.Location))
        {
            Previous();
        }
        else if (_nextRect.Contains(e.Location))
        {
            Next();
        }
    }

    /// <inheritdoc />
    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (!_isOpen || !Enabled)
        {
            return;
        }

        switch (e.KeyCode)
        {
            case Keys.Right:
                Next();
                e.Handled = true;
                break;
            case Keys.Left:
                Previous();
                e.Handled = true;
                break;
            case Keys.Escape:
                Close();
                e.Handled = true;
                break;
        }
    }

    /// <inheritdoc />
    protected override bool IsInputKey(Keys keyData) =>
        keyData is Keys.Left or Keys.Right or Keys.Escape || base.IsInputKey(keyData);

    /// <inheritdoc />
    protected override void Render(Graphics g, ElWinTheme theme, RectangleF bounds)
    {
        if (!_isOpen || _steps.Count == 0)
        {
            return;
        }

        var radius = ScaleF((float)theme.Scalar(ElTokenKeys.CornerRadiusBase));
        ElPainter.FillRounded(g, bounds, radius, theme.Color("BgOverlay"));
        ElPainter.DrawRounded(g, bounds, radius, theme.Color("Border"), 1f);

        var pad = ScaleDip(14);
        var step = CurrentStep;
        using var progressFont = theme.CreateFont((float)theme.Scalar(ElTokenKeys.FontSizeExtraSmall), FontStyle.Regular, DpiScale);
        ElPainter.DrawText(
            g,
            $"{_currentIndex + 1} / {_steps.Count}",
            new Rectangle((int)(bounds.Width - ScaleDip(60)), pad, ScaleDip(46), ScaleDip(18)),
            progressFont,
            theme.Color("TextSecondary"),
            TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);

        _closeRect = new RectangleF(bounds.Width - pad - ScaleDip(14), pad - ScaleDip(1), ScaleDip(16), ScaleDip(16));
        ElPainter.DrawText(
            g,
            "×",
            Rectangle.Round(_closeRect),
            progressFont,
            theme.Color("TextSecondary"),
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);

        if (step is not null)
        {
            using var titleFont = theme.CreateFont((float)theme.Scalar(ElTokenKeys.FontSizeMedium), FontStyle.Bold, DpiScale);
            ElPainter.DrawText(
                g,
                step.Title,
                new Rectangle(pad, pad, Math.Max(0, (int)bounds.Width - pad * 2 - ScaleDip(56)), ScaleDip(24)),
                titleFont,
                theme.Color("TextPrimary"),
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
            using var descFont = theme.CreateFont((float)theme.Scalar(ElTokenKeys.FontSizeBase), FontStyle.Regular, DpiScale);
            var descRect = new Rectangle(pad, pad + ScaleDip(28), Math.Max(0, (int)bounds.Width - pad * 2), Math.Max(0, (int)bounds.Height - pad * 2 - ScaleDip(66)));
            ElPainter.DrawText(
                g,
                step.Description,
                descRect,
                descFont,
                theme.Color("TextRegular"),
                TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.WordBreak | TextFormatFlags.EndEllipsis);
        }

        var buttonHeight = ScaleDip(26);
        var buttonWidth = ScaleDip(64);
        var buttonY = bounds.Height - pad - buttonHeight;
        _skipRect = new RectangleF(pad, buttonY, ScaleDip(48), buttonHeight);
        ElPainter.DrawText(
            g,
            SkipText,
            Rectangle.Round(_skipRect),
            progressFont,
            theme.Color("TextSecondary"),
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
        var nextText = _currentIndex >= _steps.Count - 1 ? FinishText : NextText;
        _nextRect = new RectangleF(bounds.Width - pad - buttonWidth, buttonY, buttonWidth, buttonHeight);
        ElPainter.FillRounded(g, _nextRect, ScaleF(4), theme.Color("Primary"));
        ElPainter.DrawText(
            g,
            nextText,
            Rectangle.Round(_nextRect),
            progressFont,
            theme.Color("BgOverlay"),
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);

        _prevRect = new RectangleF(_nextRect.X - ScaleDip(8) - buttonWidth, buttonY, buttonWidth, buttonHeight);
        if (_currentIndex > 0)
        {
            ElPainter.FillRounded(g, _prevRect, ScaleF(4), theme.Color("BgBase"));
            ElPainter.DrawRounded(g, _prevRect, ScaleF(4), theme.Color("Border"), 1f);
            ElPainter.DrawText(
                g,
                PreviousText,
                Rectangle.Round(_prevRect),
                progressFont,
                theme.Color("TextRegular"),
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
        }
    }

    private void PlaceNearTarget()
    {
        var target = CurrentStep?.Target;
        if (target is null || Parent is null || !target.IsHandleCreated || !Parent.IsHandleCreated)
        {
            return;
        }

        var targetScreen = target.RectangleToScreen(target.ClientRectangle);
        var parentScreen = Parent.RectangleToScreen(Parent.ClientRectangle);
        var x = targetScreen.Left - parentScreen.Left;
        var y = targetScreen.Bottom - parentScreen.Top + ScaleDip(8);
        if (y + Height > Parent.ClientSize.Height)
        {
            y = targetScreen.Top - parentScreen.Top - Height - ScaleDip(8);
        }

        x = ElMath.Clamp(x, 0, Math.Max(0, Parent.ClientSize.Width - Width));
        y = ElMath.Clamp(y, 0, Math.Max(0, Parent.ClientSize.Height - Height));
        Location = new Point(x, y);
    }
}
