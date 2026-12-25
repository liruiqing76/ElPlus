using System.ComponentModel;
using System.Drawing;

namespace ElPlus.WinForms;

/// <summary>
/// WinForms 原生自绘骨架屏，对应 Element Plus 的 <c>el-skeleton</c>。
/// 按行数渲染占位条，支持标题占位与加载状态开关。
/// </summary>
public class ElSkeleton : ElControlBase
{
    private int _rows = 3;
    private bool _loading = true;
    private bool _showTitle = true;

    /// <summary>初始化骨架屏。</summary>
    public ElSkeleton()
    {
        TabStop = false;
        Size = new Size(280, 96);
        AccessibleRole = AccessibleRole.StaticText;
    }

    /// <summary>占位行数，默认 3；小于 1 视为 1。</summary>
    [DefaultValue(3)]
    public int Rows
    {
        get => _rows;
        set
        {
            _rows = Math.Max(1, value);
            ApplyPreferredHeight();
            Invalidate();
        }
    }

    /// <summary>是否处于加载中，默认 true；为 false 时不绘制占位条。</summary>
    [DefaultValue(true)]
    public bool Loading
    {
        get => _loading;
        set
        {
            _loading = value;
            Invalidate();
        }
    }

    /// <summary>是否显示标题占位块，默认 true。</summary>
    [DefaultValue(true)]
    public bool ShowTitle
    {
        get => _showTitle;
        set
        {
            _showTitle = value;
            ApplyPreferredHeight();
            Invalidate();
        }
    }

    private bool _animated;
    private int _count = 1;
    private Control? _skeletonContent;

    /// <summary>骨架是否带脉动动画，默认 false。</summary>
    [DefaultValue(false)]
    public bool Animated
    {
        get => _animated;
        set
        {
            if (_animated == value)
            {
                return;
            }

            _animated = value;
            UpdateAnimationTimer();
        }
    }

    /// <summary>默认骨架重复的组数，默认 1；小于 1 视为 1。</summary>
    [DefaultValue(1)]
    public int Count
    {
        get => _count;
        set
        {
            var normalized = Math.Max(1, value);
            if (_count == normalized)
            {
                return;
            }

            _count = normalized;
            ApplyPreferredHeight();
            Invalidate();
        }
    }

    /// <summary>
    /// 自定义骨架内容，默认 null；非 null 时替代默认占位线（对应 Element Plus 的默认插槽）。
    /// 该控件会被挂到本骨架屏内并随 <see cref="Loading"/> 一起显隐。
    /// </summary>
    [DefaultValue(null)]
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Control? SkeletonContent
    {
        get => _skeletonContent;
        set
        {
            if (ReferenceEquals(_skeletonContent, value))
            {
                return;
            }

            if (_skeletonContent is not null && !_skeletonContent.IsDisposed)
            {
                Controls.Remove(_skeletonContent);
            }

            _skeletonContent = value;
            if (value is not null)
            {
                Controls.Add(value);
                value.Dock = DockStyle.Fill;
            }

            Invalidate();
        }
    }

    /// <summary>脉动动画计时器；仅在 <see cref="Animated"/> 为 true 时运行。</summary>
    private System.Windows.Forms.Timer? _animationTimer;

    /// <summary>脉动相位（0–1），用于在两种底色之间插值。</summary>
    private float _pulsePhase;

    private void UpdateAnimationTimer()
    {
        if (_animated && IsHandleCreated && !IsDisposed)
        {
            if (_animationTimer is null)
            {
                _animationTimer = new System.Windows.Forms.Timer { Interval = 80 };
                _animationTimer.Tick += OnAnimationTick;
            }

            _animationTimer.Start();
            return;
        }

        if (_animationTimer is not null)
        {
            _animationTimer.Stop();
        }

        _pulsePhase = 0f;
        Invalidate();
    }

    private void OnAnimationTick(object? sender, EventArgs e)
    {
        if (!IsHandleCreated || IsDisposed)
        {
            return;
        }

        _pulsePhase += 0.08f;
        if (_pulsePhase > 1f)
        {
            _pulsePhase = 0f;
        }

        Invalidate();
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        ApplyPreferredHeight();
        UpdateAnimationTimer();
    }

    protected override void OnThemeChanged()
    {
        ApplyPreferredHeight();
        base.OnThemeChanged();
    }

    protected override void Render(Graphics g, ElWinTheme theme, RectangleF bounds)
    {
        if (!Loading)
        {
            return;
        }

        if (_skeletonContent is not null)
        {
            return;
        }

        var fill = theme.Color("Fill");
        var fillLight = theme.Color("FillLight");
        if (Animated)
        {
            // 在两种底色之间按相位插值，模拟 Element Plus 的 skeleton 脉动；
            // 两条占位线相位相反，视觉上形成流动感。
            fill = ElPainter.Blend(theme.Color("FillLight"), theme.Color("Fill"), _pulsePhase);
            fillLight = ElPainter.Blend(theme.Color("FillLight"), theme.Color("Fill"), 1f - _pulsePhase);
        }

        var y = bounds.Y;
        var rowHeight = ScaleF(16);
        var gap = ScaleF(12);
        var radius = ScaleF((float)theme.Scalar(ElTokenKeys.CornerRadiusBase));
        var groupGap = ScaleF(16);

        for (var group = 0; group < Count; group++)
        {
            if (ShowTitle)
            {
                var titleRect = new RectangleF(bounds.X, y, Math.Min(bounds.Width, ScaleF(120)), ScaleF(20));
                ElPainter.FillRounded(g, titleRect, radius, fill);
                y = titleRect.Bottom + gap;
            }

            for (var i = 0; i < Rows; i++)
            {
                if (y + rowHeight > bounds.Bottom + 0.5f)
                {
                    return;
                }

                var width = i == Rows - 1 && Rows > 1 ? bounds.Width * 0.62f : bounds.Width;
                var rowRect = new RectangleF(bounds.X, y, width, rowHeight);
                ElPainter.FillRounded(g, rowRect, radius, fillLight);
                y += rowHeight + gap;
            }

            if (group < Count - 1)
            {
                y += groupGap;
            }
        }
    }

    private void ApplyPreferredHeight()
    {
        if (!IsHandleCreated || IsDisposed)
        {
            return;
        }

        var groupHeight = (ShowTitle ? 20 + 12 : 0) + Rows * 16 + Math.Max(0, Rows - 1) * 12;
        var height = groupHeight * Count + 16 * Math.Max(0, Count - 1);
        var pixels = ScaleDip(height);
        if (Height != pixels)
        {
            Height = pixels;
        }
    }

    /// <inheritdoc />
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            if (_animationTimer is not null)
            {
                _animationTimer.Stop();
                _animationTimer.Tick -= OnAnimationTick;
                _animationTimer.Dispose();
                _animationTimer = null;
            }
        }

        base.Dispose(disposing);
    }
}
