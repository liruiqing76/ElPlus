using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace ElPlus.WinForms;

/// <summary>
/// WinForms 原生自绘矢量图标控件，对应 Element Plus 的 <c>el-icon</c>。
/// 图标几何来自 <c>assets/icons</c>（293 个官方图标，经 <c>tools/ElPlus.IconGen</c> 生成），
/// 支持三种尺寸档位、语义类型配色与旋转加载状态；路径数据按图标名缓存并随 DPI 等比缩放。
/// </summary>
public class ElIcon : ElControlBase
{
    private const string DefaultIconName = "element-plus";
    private const float ViewBoxSize = 1024f;
    private static readonly object CacheGate = new();
    private static readonly Dictionary<string, GraphicsPath> PathCache = new(StringComparer.OrdinalIgnoreCase);
    private static Dictionary<string, string>? _canonicalNames;

    private string _icon = DefaultIconName;
    private ElTextType _type = ElTextType.Default;
    private double _iconSize = double.NaN;
    private bool _spin;
    private float _spinAngle;
    private TimeSpan _lastSpinTick;
    private readonly System.Windows.Forms.Timer _spinTimer;
    private readonly Stopwatch _spinWatch = new();

    /// <summary>初始化图标控件：默认显示 Element Plus 标志图标，默认尺寸 16 DIP（由令牌决定）。</summary>
    public ElIcon()
    {
        BackColor = Color.Transparent;
        TabStop = false;
        SetStyle(ControlStyles.Selectable, false);
        AccessibleRole = AccessibleRole.Graphic;
        AccessibleName = _icon;
        _spinTimer = new System.Windows.Forms.Timer { Interval = 16 };
        _spinTimer.Tick += OnSpinTick;
    }

    /// <summary>全部可用图标名（kebab-case，按字母序）；与 WPF <c>ElIcons.Names</c> 一致。</summary>
    public static IReadOnlyList<string> Names => ElWinIconData.Names;

    /// <summary>图标名（kebab-case，不区分大小写），默认 <c>element-plus</c>；未知名称抛出 <see cref="ArgumentException"/>。</summary>
    /// <exception cref="ArgumentNullException"><paramref name="value"/> 为 null。</exception>
    /// <exception cref="ArgumentException"><paramref name="value"/> 不是已知图标名。</exception>
    [DefaultValue(DefaultIconName)]
    public string Icon
    {
        get => _icon;
        set
        {
            if (value is null)
            {
                throw new ArgumentNullException(nameof(value));
            }

            var canonical = ResolveCanonicalName(value)
                ?? throw new ArgumentException($"未知的图标名 '{value}'，可用名称见 {nameof(ElIcon)}.{nameof(Names)}。", nameof(value));
            if (string.Equals(_icon, canonical, StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            _icon = canonical;
            AccessibleName = canonical;
            Invalidate();
        }
    }

    /// <summary>图标语义配色类型，默认 <see cref="ElTextType.Default"/>（正文色令牌）；禁用时统一使用禁用文本色。</summary>
    [DefaultValue(ElTextType.Default)]
    public ElTextType Type
    {
        get => _type;
        set
        {
            if (_type == value)
            {
                return;
            }

            _type = value;
            Invalidate();
        }
    }

    /// <summary>显式图标边长（DIP）；默认 <see cref="double.NaN"/> 表示按 <see cref="ElControlBase.ControlSize"/> 三档取 <c>ElIconSize*</c> 令牌。</summary>
    [DefaultValue(double.NaN)]
    public double IconSize
    {
        get => _iconSize;
        set
        {
            if (!double.IsNaN(value) && (double.IsInfinity(value) || value < 0d))
            {
                throw new ArgumentOutOfRangeException(nameof(value), "图标边长必须为非负数，或 double.NaN 表示自动按尺寸档位解析。");
            }

            if (_iconSize.Equals(value))
            {
                return;
            }

            _iconSize = value;
            Invalidate();
        }
    }

    /// <summary>是否匀速旋转（加载中效果），默认 false；不可见或禁用时自动停止计时器。</summary>
    [DefaultValue(false)]
    public bool Spin
    {
        get => _spin;
        set
        {
            if (_spin == value)
            {
                return;
            }

            _spin = value;
            UpdateSpinState();
            Invalidate();
        }
    }

    /// <summary>最终生效的图标边长（DIP，只读）：显式 <see cref="IconSize"/> 优先，否则按尺寸档位取令牌。</summary>
    [Browsable(false)]
    public double EffectiveIconSize
    {
        get
        {
            if (!double.IsNaN(_iconSize) && _iconSize > 0d)
            {
                return _iconSize;
            }

            var key = EffectiveSize switch
            {
                ElSize.Small => ElTokenKeys.IconSizeSmall,
                ElSize.Large => ElTokenKeys.IconSizeLarge,
                _ => ElTokenKeys.IconSizeDefault,
            };
            var resolved = Theme.Scalar(key, 16d);
            return resolved > 0d ? resolved : 16d;
        }
    }

    /// <summary>判断图标名（kebab-case，不区分大小写）是否存在。</summary>
    /// <param name="icon">待检查的图标名；null 或空白返回 false。</param>
    /// <returns>存在返回 true。</returns>
    public static bool Exists(string? icon) => !string.IsNullOrWhiteSpace(icon) && ResolveCanonicalName(icon) is not null;

    /// <summary>在指定矩形内绘制一个图标（可复用于自绘的导航项、品牌标记等场景）。</summary>
    /// <param name="graphics">目标绘图表面。</param>
    /// <param name="icon">图标名（kebab-case，不区分大小写）。</param>
    /// <param name="bounds">目标矩形（DIP 与像素由调用方按 DPI 换算）；图标在矩形内居中并等比缩放。</param>
    /// <param name="color">填充颜色，通常取当前主题的语义色令牌。</param>
    /// <exception cref="ArgumentNullException"><paramref name="graphics"/> 为 null。</exception>
    /// <exception cref="ArgumentException"><paramref name="icon"/> 不是已知图标名。</exception>
    public static void DrawIcon(Graphics graphics, string icon, RectangleF bounds, Color color)
    {
        if (graphics is null)
        {
            throw new ArgumentNullException(nameof(graphics));
        }

        var canonical = ResolveCanonicalName(icon)
            ?? throw new ArgumentException($"未知的图标名 '{icon}'。", nameof(icon));
        DrawPath(graphics, canonical, bounds, color, 0f);
    }

    /// <inheritdoc />
    protected override void Render(Graphics g, ElWinTheme theme, RectangleF bounds)
    {
        var size = (float)Math.Round(EffectiveIconSize * DpiScale);
        if (size < 1f || bounds.Width <= 0f || bounds.Height <= 0f)
        {
            return;
        }

        var color = ResolveColor(theme);
        DrawPath(g, _icon, bounds, color, _spinAngle, size);
    }

    /// <inheritdoc />
    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        UpdateSpinState();
    }

    /// <inheritdoc />
    protected override void OnHandleDestroyed(EventArgs e)
    {
        StopSpin();
        base.OnHandleDestroyed(e);
    }

    /// <inheritdoc />
    protected override void OnVisibleChanged(EventArgs e)
    {
        base.OnVisibleChanged(e);
        UpdateSpinState();
    }

    /// <inheritdoc />
    protected override void OnEnabledChanged(EventArgs e)
    {
        base.OnEnabledChanged(e);
        UpdateSpinState();
    }

    /// <inheritdoc />
    protected override void OnThemeChanged()
    {
        base.OnThemeChanged();
        UpdateSpinState();
    }

    /// <inheritdoc />
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _spinTimer.Tick -= OnSpinTick;
            _spinTimer.Stop();
            _spinTimer.Dispose();
            _spinWatch.Stop();
        }

        base.Dispose(disposing);
    }

    private Color ResolveColor(ElWinTheme theme)
    {
        if (!Enabled)
        {
            return theme.Color("DisabledText");
        }

        return Type switch
        {
            ElTextType.Primary => theme.Color("Primary"),
            ElTextType.Success => theme.Color("Success"),
            ElTextType.Warning => theme.Color("Warning"),
            ElTextType.Danger => theme.Color("Danger"),
            ElTextType.Info => theme.Color("Info"),
            _ => theme.Color("TextRegular"),
        };
    }

    private void UpdateSpinState()
    {
        if (_spin && Enabled && Visible && IsHandleCreated && !IsDisposed)
        {
            if (!_spinTimer.Enabled)
            {
                _spinAngle = 0f;
                _spinWatch.Restart();
                _lastSpinTick = TimeSpan.Zero;
                _spinTimer.Start();
            }
        }
        else
        {
            StopSpin();
        }
    }

    private void StopSpin()
    {
        if (_spinTimer.Enabled)
        {
            _spinTimer.Stop();
        }

        if (_spinWatch.IsRunning)
        {
            _spinWatch.Stop();
        }

        if (_spinAngle != 0f)
        {
            _spinAngle = 0f;
            if (!IsDisposed)
            {
                Invalidate();
            }
        }
    }

    private void OnSpinTick(object? sender, EventArgs e)
    {
        if (!_spin || !Enabled || !Visible || IsDisposed)
        {
            StopSpin();
            return;
        }

        var now = _spinWatch.Elapsed;
        var deltaMs = (now - _lastSpinTick).TotalMilliseconds;
        _lastSpinTick = now;
        var durationMs = Theme.Scalar(ElTokenKeys.IconSpinDuration, 1000d);
        if (durationMs < 100d)
        {
            durationMs = 100d;
        }

        _spinAngle = (float)((_spinAngle + 360.0 * deltaMs / durationMs) % 360.0);
        Invalidate();
    }

    private static void DrawPath(Graphics graphics, string canonical, RectangleF bounds, Color color, float rotationDegrees, float? explicitSize = null)
    {
        var size = explicitSize ?? Math.Min(bounds.Width, bounds.Height);
        if (size < 1f)
        {
            return;
        }

        var x = bounds.X + (bounds.Width - size) / 2f;
        var y = bounds.Y + (bounds.Height - size) / 2f;
        var path = GetPath(canonical);
        // 先按缩放 / 旋转矩阵变换路径副本，再在单位变换下 FillPath，避免改动调用方的 Graphics 变换状态。
        var scale = size / ViewBoxSize;
        using var matrix = new Matrix(scale, 0f, 0f, scale, x, y);
        if (rotationDegrees != 0f)
        {
            matrix.RotateAt(rotationDegrees, new PointF(bounds.X + bounds.Width / 2f, bounds.Y + bounds.Height / 2f), MatrixOrder.Append);
        }

        using var transformed = (GraphicsPath)path.Clone();
        transformed.Transform(matrix);
        using var brush = new SolidBrush(color);
        graphics.FillPath(brush, transformed);
    }

    private static string? ResolveCanonicalName(string? icon)
    {
        if (icon is null)
        {
            return null;
        }

        EnsureNameIndex();
        lock (CacheGate)
        {
            return _canonicalNames!.TryGetValue(icon, out var canonical) ? canonical : null;
        }
    }

    private static void EnsureNameIndex()
    {
        if (_canonicalNames is not null)
        {
            return;
        }

        lock (CacheGate)
        {
            if (_canonicalNames is not null)
            {
                return;
            }

            var map = new Dictionary<string, string>(ElWinIconData.Names.Length, StringComparer.OrdinalIgnoreCase);
            foreach (var name in ElWinIconData.Names)
            {
                map[name] = name;
            }

            _canonicalNames = map;
        }
    }

    private static GraphicsPath GetPath(string canonical)
    {
        lock (CacheGate)
        {
            if (PathCache.TryGetValue(canonical, out var cached))
            {
                return cached;
            }
        }

        var index = Array.FindIndex(ElWinIconData.Names, n => string.Equals(n, canonical, StringComparison.OrdinalIgnoreCase));
        if (index < 0)
        {
            throw new ArgumentException($"未知的图标名 '{canonical}'。", nameof(canonical));
        }

        var parsed = ElSvgPath.ParseAll(ElWinIconData.Paths[index]);
        lock (CacheGate)
        {
            if (PathCache.TryGetValue(canonical, out var raced))
            {
                parsed.Dispose();
                return raced;
            }

            PathCache[canonical] = parsed;
            return parsed;
        }
    }
}
