using System.ComponentModel;
using System.Drawing;

namespace ElPlus.WinForms;

/// <summary>
/// WinForms 自绘控件基类：统一双缓冲、主题订阅、尺寸档位继承、DPI 缩放与悬停 / 按下 / 焦点状态。
/// </summary>
public abstract class ElControlBase : Control
{
    private bool _isHover;
    private bool _isPressed;
    private bool _isThemeSubscribed;
    private bool _isLocaleSubscribed;
    private ElSize? _controlSize;

    /// <summary>初始化基础控件。</summary>
    protected ElControlBase()
    {
        SetStyle(
            ControlStyles.UserPaint |
            ControlStyles.AllPaintingInWmPaint |
            ControlStyles.OptimizedDoubleBuffer |
            ControlStyles.ResizeRedraw |
            ControlStyles.SupportsTransparentBackColor |
            ControlStyles.Selectable,
            true);
        SetStyle(ControlStyles.StandardClick | ControlStyles.StandardDoubleClick, false);
        UpdateStyles();
        TabStop = true;
        Font = ResolveBaseFont();
        SubscribeTheme();
        SubscribeLocale();
    }

    /// <summary>局部尺寸档位；为 null 时继承父链或默认档位。</summary>
    [DefaultValue(null)]
    public ElSize? ControlSize
    {
        get => _controlSize;
        set
        {
            _controlSize = value;
            OnControlSizeChanged();
            Invalidate();
        }
    }

    /// <summary>当前生效的尺寸档位（局部设置优先，其次父链作用域）。</summary>
    [Browsable(false)]
    public ElSize EffectiveSize => _controlSize ?? ElWinSizeScope.Resolve(this);

    /// <summary>当前生效的主题（支持局部主题作用域）。</summary>
    protected ElWinTheme Theme => ElWinThemeManager.ResolveFor(this);

    /// <summary>当前 DPI 缩放比例（96 DPI = 1）。</summary>
    protected float DpiScale => DeviceDpi <= 0 ? 1f : DeviceDpi / 96f;

    /// <summary>鼠标是否悬停。</summary>
    protected bool IsHover => _isHover && Enabled;

    /// <summary>是否处于按下状态。</summary>
    protected bool IsPressed => _isPressed && Enabled;

    /// <summary>按 DIP 换算为像素（四舍五入）。</summary>
    protected int ScaleDip(float dip) => Math.Max(1, (int)Math.Round(dip * DpiScale));

    /// <summary>按 DIP 换算为浮点像素。</summary>
    protected float ScaleF(float dip) => dip * DpiScale;

    /// <summary>把 Core 的 <see cref="ElThickness"/> 按 DPI 转为 <see cref="Padding"/>。</summary>
    protected Padding ScalePadding(ElThickness thickness) =>
        new(ScaleDip((float)thickness.Left), ScaleDip((float)thickness.Top), ScaleDip((float)thickness.Right), ScaleDip((float)thickness.Bottom));

    /// <summary>控件尺寸档位变化时的回调。</summary>
    protected virtual void OnControlSizeChanged()
    {
    }

    /// <summary>主题变化后的回调，默认同步基础字体并重绘。</summary>
    protected virtual void OnThemeChanged()
    {
        Font = ResolveBaseFont();
        Invalidate();
    }

    /// <summary>语言包切换后的回调，默认仅重绘；缓存了文案子控件的控件可在此刷新子控件文本。</summary>
    protected virtual void OnLocaleChanged()
    {
        Invalidate();
    }

    /// <summary>统一绘制入口：子类在 <see cref="Render"/> 中完成具体绘制。</summary>
    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var theme = Theme;
        e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        Render(e.Graphics, theme, new RectangleF(0, 0, Width, Height));
    }

    /// <summary>绘制控件内容；矩形为控件本地坐标（像素）。</summary>
    protected abstract void Render(Graphics g, ElWinTheme theme, RectangleF bounds);

    protected override void OnMouseEnter(EventArgs e)
    {
        base.OnMouseEnter(e);
        _isHover = true;
        Invalidate();
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        _isHover = false;
        _isPressed = false;
        Invalidate();
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button == MouseButtons.Left && Enabled)
        {
            _isPressed = true;
            Focus();
            Invalidate();
        }
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (_isPressed)
        {
            _isPressed = false;
            Invalidate();
        }
    }

    protected override void OnEnabledChanged(EventArgs e)
    {
        base.OnEnabledChanged(e);
        if (!Enabled)
        {
            _isHover = false;
            _isPressed = false;
        }

        Invalidate();
    }

    protected override void OnGotFocus(EventArgs e)
    {
        base.OnGotFocus(e);
        Invalidate();
    }

    protected override void OnLostFocus(EventArgs e)
    {
        base.OnLostFocus(e);
        Invalidate();
    }

    protected override void OnParentChanged(EventArgs e)
    {
        base.OnParentChanged(e);
        if (IsHandleCreated)
        {
            SubscribeTheme();
            Invalidate();
        }
    }

    /// <inheritdoc />
    protected override void OnDpiChangedAfterParent(EventArgs e)
    {
        base.OnDpiChangedAfterParent(e);
        Font = ResolveBaseFont();
        OnControlSizeChanged();
        Invalidate();
    }

    private void SubscribeTheme()
    {
        if (_isThemeSubscribed)
        {
            return;
        }

        ElWinThemeManager.ThemeChanged += HandleThemeChanged;
        _isThemeSubscribed = true;
    }

    private void HandleThemeChanged(object? sender, EventArgs e) => OnThemeChanged();

    private void SubscribeLocale()
    {
        if (_isLocaleSubscribed)
        {
            return;
        }

        ElWinLocale.Changed += HandleLocaleChanged;
        _isLocaleSubscribed = true;
    }

    private void HandleLocaleChanged(object? sender, EventArgs e) => OnLocaleChanged();

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            if (_isThemeSubscribed)
            {
                ElWinThemeManager.ThemeChanged -= HandleThemeChanged;
                _isThemeSubscribed = false;
            }

            if (_isLocaleSubscribed)
            {
                ElWinLocale.Changed -= HandleLocaleChanged;
                _isLocaleSubscribed = false;
            }
        }

        base.Dispose(disposing);
    }

    private Font ResolveBaseFont()
    {
        var theme = Theme;
        return theme.GetFont((float)theme.Scalar(ElTokenKeys.FontSizeBase), FontStyle.Regular, DpiScale);
    }
}
