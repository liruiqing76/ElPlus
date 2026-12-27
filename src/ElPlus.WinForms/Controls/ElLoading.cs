using System.ComponentModel;
using System.Drawing;
using System.Runtime.CompilerServices;

namespace ElPlus.WinForms;

/// <summary>加载遮罩句柄，用于关闭 <see cref="ElLoading.Show"/> 创建的遮罩。</summary>
public sealed class ElLoadingHandle
{
    private readonly Action? _close;

    internal ElLoadingHandle(Action? close)
    {
        _close = close;
    }

    /// <summary>是否已关闭。</summary>
    public bool IsClosed { get; private set; }

    /// <summary>关闭加载遮罩；重复调用无效果。</summary>
    public void Close()
    {
        if (IsClosed)
        {
            return;
        }

        IsClosed = true;
        _close?.Invoke();
    }
}

/// <summary>
/// WinForms 加载遮罩服务，对应 Element Plus 的 <c>ElLoading</c>。
/// 服务式 <see cref="Show(Control, string)"/> 在宿主容器上盖一层自绘遮罩；
/// 附加式 <c>SetIsLoading(target, true)</c> 对齐 WPF 的 <c>el:ElLoading.IsLoading</c> 附加属性，
/// 文字 / 背景 / 类名 / 旋转图标 / 滚动锁定经 <c>Set*</c> 系列方法按控件单独配置并即时生效。
/// 不创建独立窗体。
/// </summary>
public static class ElLoading
{
    private const int WM_MOUSEWHEEL = 0x020A;

    private static readonly ConditionalWeakTable<Control, AttachedState> States = new();
    private static readonly List<Control> LockedHosts = new();
    private static readonly WheelLockFilter WheelFilterInstance = new();
    private static bool _filterInstalled;

    /// <summary>读取目标控件附加的加载状态；未调用过 <see cref="SetIsLoading"/> 时为 false。</summary>
    /// <param name="element">目标控件；null 抛出 <see cref="ArgumentNullException"/>。</param>
    public static bool GetIsLoading(Control element)
    {
        ElGuard.ThrowIfNull(element);
        return States.TryGetValue(element, out var state) && state.IsLoading;
    }

    /// <summary>设置目标控件附加的加载状态；true 显示遮罩（宿主尚未创建时延迟到加入容器后生效），false 关闭。</summary>
    /// <param name="element">目标控件；null 抛出 <see cref="ArgumentNullException"/>。</param>
    /// <param name="value">是否显示加载遮罩。</param>
    public static void SetIsLoading(Control element, bool value)
    {
        ElGuard.ThrowIfNull(element);
        var state = GetState(element);
        if (state.IsLoading == value)
        {
            return;
        }

        state.IsLoading = value;
        if (value)
        {
            Attach(element, state);
        }
        else
        {
            Detach(element, state);
        }
    }

    /// <summary>读取目标控件附加的加载文字；null 表示只显示旋转图标。</summary>
    /// <param name="element">目标控件；null 抛出 <see cref="ArgumentNullException"/>。</param>
    public static string? GetText(Control element)
    {
        ElGuard.ThrowIfNull(element);
        return GetState(element).Text;
    }

    /// <summary>设置目标控件附加的加载文字；遮罩已显示时立即更新，空白视为只显示旋转图标。</summary>
    /// <param name="element">目标控件；null 抛出 <see cref="ArgumentNullException"/>。</param>
    /// <param name="value">加载文字。</param>
    public static void SetText(Control element, string? value)
    {
        ElGuard.ThrowIfNull(element);
        var state = GetState(element);
        state.Text = NormalizeText(value);
        if (state.Overlay is { IsDisposed: false } overlay)
        {
            overlay.UpdateText(state.Text);
        }
    }

    /// <summary>读取目标控件附加的遮罩背景色；null 表示跟随主题令牌 <c>BgOverlay</c>。</summary>
    /// <param name="element">目标控件；null 抛出 <see cref="ArgumentNullException"/>。</param>
    public static Color? GetBackground(Control element)
    {
        ElGuard.ThrowIfNull(element);
        return GetState(element).Background;
    }

    /// <summary>设置目标控件附加的遮罩背景色；null 表示跟随主题令牌 <c>BgOverlay</c>。</summary>
    /// <param name="element">目标控件；null 抛出 <see cref="ArgumentNullException"/>。</param>
    /// <param name="value">遮罩背景色。</param>
    public static void SetBackground(Control element, Color? value)
    {
        ElGuard.ThrowIfNull(element);
        var state = GetState(element);
        state.Background = value;
        if (state.Overlay is { IsDisposed: false } overlay)
        {
            overlay.UpdateBackground(value);
        }
    }

    /// <summary>读取目标控件附加的遮罩类名（写入遮罩 <see cref="Control.Tag"/>）；null 表示未设置。</summary>
    /// <param name="element">目标控件；null 抛出 <see cref="ArgumentNullException"/>。</param>
    public static string? GetCustomClass(Control element)
    {
        ElGuard.ThrowIfNull(element);
        return GetState(element).CustomClass;
    }

    /// <summary>设置目标控件附加的遮罩类名（写入遮罩 <see cref="Control.Tag"/>）；遮罩已显示时立即更新。</summary>
    /// <param name="element">目标控件；null 抛出 <see cref="ArgumentNullException"/>。</param>
    /// <param name="value">遮罩类名。</param>
    public static void SetCustomClass(Control element, string? value)
    {
        ElGuard.ThrowIfNull(element);
        var state = GetState(element);
        state.CustomClass = value;
        if (state.Overlay is { IsDisposed: false } overlay)
        {
            overlay.Tag = value ?? string.Empty;
        }
    }

    /// <summary>读取目标控件附加的自定义旋转图标；null 表示使用内置弧线。</summary>
    /// <param name="element">目标控件；null 抛出 <see cref="ArgumentNullException"/>。</param>
    public static Image? GetSpinner(Control element)
    {
        ElGuard.ThrowIfNull(element);
        return GetState(element).Spinner;
    }

    /// <summary>设置目标控件附加的自定义旋转图标（替代内置弧线，遮罩已显示时立即替换）；null 表示使用内置弧线。</summary>
    /// <param name="element">目标控件；null 抛出 <see cref="ArgumentNullException"/>。</param>
    /// <param name="value">自定义图标图片；不复制、不接管释放，调用方负责生命周期。</param>
    public static void SetSpinner(Control element, Image? value)
    {
        ElGuard.ThrowIfNull(element);
        var state = GetState(element);
        state.Spinner = value;
        if (state.Overlay is { IsDisposed: false } overlay)
        {
            overlay.UpdateSpinner(value);
        }
    }

    /// <summary>读取目标控件附加的滚轮锁定开关；默认 true。</summary>
    /// <param name="element">目标控件；null 抛出 <see cref="ArgumentNullException"/>。</param>
    public static bool GetLockScroll(Control element)
    {
        ElGuard.ThrowIfNull(element);
        return GetState(element).LockScroll;
    }

    /// <summary>设置目标控件附加的滚轮锁定开关；true 时加载期间屏蔽宿主容器内的鼠标滚轮，false 放行。</summary>
    /// <param name="element">目标控件；null 抛出 <see cref="ArgumentNullException"/>。</param>
    /// <param name="value">是否锁定滚动。</param>
    public static void SetLockScroll(Control element, bool value)
    {
        ElGuard.ThrowIfNull(element);
        var state = GetState(element);
        state.LockScroll = value;
        if (state.Overlay is { IsDisposed: false } overlay)
        {
            overlay.LockScroll = value;
        }
    }

    /// <summary>在目标容器上显示加载遮罩；同一容器重复调用返回同一句柄并更新文字。</summary>
    /// <param name="target">宿主容器（Form / UserControl / Panel 等），不能为 null。</param>
    /// <param name="text">加载文案；null 时取 <see cref="ElWinLocale"/> 对应文案（中文为“加载中…”）；空白字符串表示只显示旋转图标。</param>
    /// <returns>加载句柄，调用 <see cref="ElLoadingHandle.Close"/> 关闭；目标尚未加入容器时返回空句柄。</returns>
    public static ElLoadingHandle Show(Control target, string? text = null)
    {
        ElGuard.ThrowIfNull(target);
        var state = GetState(target);
        state.Text = NormalizeText(text ?? ElWinLocale.Current.LoadingEllipsisText);
        if (state.IsLoading && state.Handle is { IsClosed: false } existing)
        {
            if (state.Overlay is { IsDisposed: false } overlay)
            {
                overlay.UpdateText(state.Text);
            }

            return existing;
        }

        state.IsLoading = true;
        Attach(target, state);
        return state.Handle ?? new ElLoadingHandle(null);
    }

    /// <summary>关闭目标容器上的加载遮罩（若存在）；null 抛出 <see cref="ArgumentNullException"/>。</summary>
    /// <param name="target">宿主容器。</param>
    public static void Hide(Control target)
    {
        ElGuard.ThrowIfNull(target);
        if (States.TryGetValue(target, out var state))
        {
            if (state.Handle is { IsClosed: false } handle)
            {
                handle.Close();
                return;
            }

            Detach(target, state);
            return;
        }

        // 目标从未走附加流程（如历史遗留的服务式遮罩）：兜底清理宿主上的遮罩
        var host = ResolveHost(target);
        if (host is not null)
        {
            foreach (var existing in host.Controls.OfType<LoadingOverlay>().ToList())
            {
                existing.Dispose();
            }
        }
    }

    /// <summary>目标容器当前是否显示加载遮罩。</summary>
    /// <param name="target">宿主容器。</param>
    public static bool IsLoading(Control target)
    {
        var host = ResolveHost(target);
        return host?.Controls.OfType<LoadingOverlay>().Any(overlay => !overlay.IsDisposed) == true;
    }

    /// <summary>滚轮消息是否应被当前锁定状态拦截（WheelLockFilter 与单元测试共用）。</summary>
    /// <param name="hWnd">滚轮消息目标窗口句柄。</param>
    internal static bool ShouldBlockWheel(IntPtr hWnd)
    {
        if (LockedHosts.Count == 0 || hWnd == IntPtr.Zero)
        {
            return false;
        }

        var target = Control.FromHandle(hWnd);
        if (target is null)
        {
            return false;
        }

        foreach (var host in LockedHosts)
        {
            if (host.IsDisposed || !host.IsHandleCreated)
            {
                continue;
            }

            for (var current = target; current is not null; current = current.Parent)
            {
                if (ReferenceEquals(current, host))
                {
                    return true;
                }
            }
        }

        return false;
    }

    private static AttachedState GetState(Control element)
    {
        if (States.TryGetValue(element, out var existing))
        {
            return existing;
        }

        var state = new AttachedState();
        States.Add(element, state);
        return state;
    }

    private static void Attach(Control element, AttachedState state)
    {
        state.Handle ??= new ElLoadingHandle(() => SetIsLoading(element, false));
        var host = ResolveHost(element);
        if (host is null)
        {
            // 尚未加入容器：等 ParentChanged 再挂载，对齐 WPF 的 Loaded 延迟逻辑
            if (!state.ParentHooked)
            {
                state.ParentHooked = true;
                element.ParentChanged += OnElementParentChanged;
            }

            return;
        }

        // 宿主同一时间只保留一张遮罩（对齐 WPF 窗口级单例语义）
        foreach (var existing in host.Controls.OfType<LoadingOverlay>().ToList())
        {
            existing.Dispose();
        }

        var overlay = new LoadingOverlay(state.Text, state.Background, state.Spinner, state.LockScroll, host)
        {
            Dock = DockStyle.Fill,
            Tag = state.CustomClass ?? string.Empty,
        };
        overlay.Disposed += (_, _) => Release(element, state, overlay);
        state.Overlay = overlay;
        host.Controls.Add(overlay);
        overlay.BringToFront();
    }

    private static void OnElementParentChanged(object? sender, EventArgs e)
    {
        if (sender is not Control element || !States.TryGetValue(element, out var state) || !state.IsLoading)
        {
            return;
        }

        if (ResolveHost(element) is not null)
        {
            element.ParentChanged -= OnElementParentChanged;
            state.ParentHooked = false;
            Attach(element, state);
        }
    }

    private static void Detach(Control element, AttachedState state)
    {
        state.IsLoading = false;
        if (state.ParentHooked)
        {
            element.ParentChanged -= OnElementParentChanged;
            state.ParentHooked = false;
        }

        var overlay = state.Overlay;
        state.Overlay = null;
        state.Handle = null;
        if (overlay is { IsDisposed: false } current)
        {
            current.Dispose();
        }
    }

    private static void Release(Control element, AttachedState state, LoadingOverlay overlay)
    {
        if (!ReferenceEquals(state.Overlay, overlay))
        {
            return;
        }

        state.Overlay = null;
        state.IsLoading = false;
        state.Handle = null;
        if (state.ParentHooked)
        {
            element.ParentChanged -= OnElementParentChanged;
            state.ParentHooked = false;
        }
    }

    private static string? NormalizeText(string? text) => string.IsNullOrWhiteSpace(text) ? null : text;

    private static Control? ResolveHost(Control? target)
    {
        if (target is null)
        {
            return null;
        }

        if (target is Form or UserControl or Panel or ScrollableControl)
        {
            return target;
        }

        return target.Parent;
    }

    internal static void SetScrollLock(Control host, bool locked)
    {
        if (locked)
        {
            if (!LockedHosts.Contains(host))
            {
                LockedHosts.Add(host);
            }

            if (!_filterInstalled)
            {
                Application.AddMessageFilter(WheelFilterInstance);
                _filterInstalled = true;
            }
        }
        else
        {
            LockedHosts.Remove(host);
        }
    }

    private sealed class AttachedState
    {
        public bool IsLoading;
        public string? Text;
        public Color? Background;
        public string? CustomClass;
        public Image? Spinner;
        public bool LockScroll = true;
        public LoadingOverlay? Overlay;
        public ElLoadingHandle? Handle;
        public bool ParentHooked;
    }

    private sealed class WheelLockFilter : IMessageFilter
    {
        public bool PreFilterMessage(ref Message m)
        {
            if (m.Msg != WM_MOUSEWHEEL)
            {
                return false;
            }

            return ShouldBlockWheel(m.HWnd);
        }
    }
}

/// <summary>加载遮罩自绘控件。</summary>
internal sealed class LoadingOverlay : Control
{
    private string? _text;
    private Color? _background;
    private Image? _spinner;
    private readonly Control _host;
    private readonly System.Windows.Forms.Timer _timer;
    private float _angle;
    private ElWinTheme _theme;
    private Font? _font;

    public LoadingOverlay(string? text, Color? background, Image? spinner, bool lockScroll, Control host)
    {
        _text = text;
        _background = background;
        _spinner = spinner;
        LockScroll = lockScroll;
        _host = host;
        _theme = ElWinThemeManager.ResolveFor(host);
        SetStyle(
            ControlStyles.UserPaint |
            ControlStyles.AllPaintingInWmPaint |
            ControlStyles.OptimizedDoubleBuffer |
            ControlStyles.ResizeRedraw,
            true);
        _timer = new System.Windows.Forms.Timer { Interval = 60 };
        _timer.Tick += (_, _) =>
        {
            _angle = (_angle + 24f) % 360f;
            Invalidate();
        };
        ElWinThemeManager.ThemeChanged += HandleThemeChanged;
        if (IsHandleCreated)
        {
            _timer.Start();
        }
    }

    /// <summary>是否在加载期间屏蔽宿主容器内的鼠标滚轮，默认跟随构造参数。</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool LockScroll { get; set; }

    public void UpdateText(string? text)
    {
        _text = text;
        Invalidate();
    }

    public void UpdateBackground(Color? background)
    {
        _background = background;
        Invalidate();
    }

    public void UpdateSpinner(Image? spinner)
    {
        _spinner = spinner;
        Invalidate();
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        _timer.Start();
        if (LockScroll)
        {
            ElLoading.SetScrollLock(_host, true);
        }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var g = e.Graphics;
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        var bounds = new RectangleF(0, 0, Width, Height);
        using (var mask = _background is { } background ? new SolidBrush(background) : new SolidBrush(_theme.Color("BgOverlay")))
        {
            g.FillRectangle(mask, bounds);
        }

        var size = Math.Max(24f, 34f * (_host.DeviceDpi <= 0 ? 1f : _host.DeviceDpi / 96f));
        if (_spinner is { } image)
        {
            var imageWidth = Math.Min((float)image.Width, Math.Max(1f, Width - 16f));
            var imageHeight = Math.Min((float)image.Height, Math.Max(1f, Height - 16f));
            var imageRect = new RectangleF((Width - imageWidth) / 2f, (Height - imageHeight) / 2f - 12f, imageWidth, imageHeight);
            g.DrawImage(image, imageRect);
        }
        else
        {
            var spinner = new RectangleF((Width - size) / 2f, (Height - size) / 2f - 12f, size, size);
            using var pen = new Pen(_theme.Color("Primary"), Math.Max(2f, size * 0.12f))
            {
                StartCap = System.Drawing.Drawing2D.LineCap.Round,
                EndCap = System.Drawing.Drawing2D.LineCap.Round,
            };
            g.DrawArc(pen, spinner, _angle, 270f);
        }

        if (!string.IsNullOrEmpty(_text))
        {
            _font ??= _theme.CreateFont((float)_theme.Scalar(ElTokenKeys.FontSizeBase), FontStyle.Regular, _host.DeviceDpi <= 0 ? 1f : _host.DeviceDpi / 96f);
            ElPainter.DrawText(
                g,
                _text,
                new Rectangle(8, (int)(size + 10), Math.Max(0, Width - 16), 24),
                _font,
                _theme.Color("TextRegular"),
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
        }
    }

    private void HandleThemeChanged(object? sender, EventArgs e)
    {
        _theme = ElWinThemeManager.ResolveFor(_host);
        _font?.Dispose();
        _font = null;
        Invalidate();
    }

    /// <inheritdoc />
    protected override void OnDpiChangedAfterParent(EventArgs e)
    {
        base.OnDpiChangedAfterParent(e);
        _font?.Dispose();
        _font = null;
        Invalidate();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            ElLoading.SetScrollLock(_host, false);
            ElWinThemeManager.ThemeChanged -= HandleThemeChanged;
            _timer.Stop();
            _timer.Dispose();
            _font?.Dispose();
            _font = null;
        }

        base.Dispose(disposing);
    }
}
