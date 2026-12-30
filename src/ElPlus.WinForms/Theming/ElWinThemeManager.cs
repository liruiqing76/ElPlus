using System.Globalization;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;

namespace ElPlus.WinForms;

/// <summary>
/// WinForms 全局主题服务：应用内置 / 自定义主题、切换明暗模式与主色，并通知所有控件重绘。
/// </summary>
public static class ElWinThemeManager
{
    private static readonly object Gate = new();
    private static ElThemeSpec _spec = ElBuiltInThemes.Light;
    private static ElWinTheme _current = new(_spec);

    /// <summary>当前主题快照。</summary>
    public static ElWinTheme Current
    {
        get
        {
            lock (Gate)
            {
                return _current;
            }
        }
    }

    /// <summary>当前主题规格。</summary>
    public static ElThemeSpec CurrentSpec
    {
        get
        {
            lock (Gate)
            {
                return _spec;
            }
        }
    }

    /// <summary>主题或模式 / 主色变化时触发。</summary>
    public static event EventHandler? ThemeChanged;

    /// <summary>按名称应用内置或已注册主题。</summary>
    /// <param name="name">主题名（不区分大小写）。</param>
    /// <exception cref="KeyNotFoundException">主题不存在。</exception>
    public static void Apply(string name) => Apply(ElBuiltInThemes.Find(name));

    /// <summary>应用主题规格。</summary>
    /// <exception cref="ArgumentNullException"><paramref name="spec"/> 为 null。</exception>
    /// <exception cref="InvalidOperationException">主题包含未知的标量 / 内边距令牌，或颜色覆盖非法。</exception>
    /// <remarks>先校验并构造新主题快照，成功后才替换全局状态（失败保持原主题不变）；旧主题字体在通知刷新后释放。</remarks>
    public static void Apply(ElThemeSpec spec)
    {
        ElGuard.ThrowIfNull(spec);
        ElWinTheme next;
        ElWinTheme previous;
        lock (Gate)
        {
            // 先在锁内完整构造（含未知令牌 / 别名环 / 颜色校验），失败时不得改动 _spec / _current。
            next = new ElWinTheme(spec);
            previous = _current;
            _spec = spec;
            _current = next;
        }

        ThemeChanged?.Invoke(null, EventArgs.Empty);
        if (!ReferenceEquals(previous, next))
        {
            previous.Dispose();
        }
    }

    /// <summary>切换主题的明暗模式，保留当前主题的颜色与标量覆盖。</summary>
    public static void SetMode(ElThemeMode mode) => Apply(CurrentSpec.Clone(mode: mode));

    /// <summary>切换主题主色。</summary>
    public static void SetPrimaryColor(ElColor primary) => Apply(CurrentSpec.Clone(primary: primary));

    /// <summary>在浅色与深色之间切换。</summary>
    public static void ToggleMode() => SetMode(Current.Mode == ElThemeMode.Light ? ElThemeMode.Dark : ElThemeMode.Light);

    /// <summary>恢复默认浅色主题。</summary>
    public static void Reset() => Apply(ElBuiltInThemes.Light);

    /// <summary>解析某个控件实际生效的主题：沿父链查找局部主题作用域，未找到时返回全局主题。</summary>
    public static ElWinTheme ResolveFor(Control control)
    {
        ElGuard.ThrowIfNull(control);
        return ElWinConfigScope.ResolveTheme(control);
    }

    internal static void NotifyScopeChanged(Control control) => InvalidateSubtree(control);

    internal static void InvalidateSubtree(Control control)
    {
        if (control is null)
        {
            return;
        }

        control.Invalidate();
        foreach (Control child in control.Controls)
        {
            InvalidateSubtree(child);
        }
    }
}

/// <summary>WinForms 局部主题 / 语言 / 尺寸作用域（沿控件父链继承）。</summary>
public static class ElWinConfigScope
{
    private static readonly ConditionalWeakTable<Control, ScopeBox> Scopes = new();

    private sealed class ScopeBox
    {
        public ElThemeSpec? Theme;
        public ElWinTheme? CachedTheme;
        public string? CachedSignature;
    }

    /// <summary>为控件设置局部主题；传 null 清除。作用于该控件及其子树。</summary>
    public static void SetTheme(Control control, ElThemeSpec? theme)
    {
        ElGuard.ThrowIfNull(control);
        var box = Scopes.GetOrCreateValue(control);
        box.Theme = theme;
        box.CachedTheme = null;
        box.CachedSignature = null;
        ElWinThemeManager.InvalidateSubtree(control);
    }

    /// <summary>读取控件自身设置的局部主题（不向父链查找）。</summary>
    public static ElThemeSpec? GetOwnTheme(Control control)
    {
        ElGuard.ThrowIfNull(control);
        return Scopes.TryGetValue(control, out var box) ? box.Theme : null;
    }

    /// <summary>沿父链解析控件生效的主题。</summary>
    public static ElWinTheme ResolveTheme(Control control)
    {
        ElGuard.ThrowIfNull(control);
        for (var current = control; current is not null; current = current.Parent)
        {
            if (Scopes.TryGetValue(current, out var box) && box.Theme is not null)
            {
                // ElThemeSpec 的 With* 会原地修改自身、覆盖字典也可被直接改写，
                // 因此按「内容签名」判断缓存失效，而不是按引用相等（引用相等只覆盖 SetTheme 路径）。
                var signature = ComputeSignature(box.Theme);
                if (box.CachedTheme is null || !string.Equals(box.CachedSignature, signature, StringComparison.Ordinal))
                {
                    box.CachedTheme = new ElWinTheme(box.Theme);
                    box.CachedSignature = signature;
                }

                return box.CachedTheme;
            }
        }

        return ElWinThemeManager.Current;
    }

    private static string ComputeSignature(ElThemeSpec spec)
    {
        var sb = new StringBuilder(128);
        AppendText(sb, spec.Name);
        sb.Append((int)spec.Mode).Append('|');
        AppendColor(sb, spec.Primary);
        AppendColor(sb, spec.Success);
        AppendColor(sb, spec.Warning);
        AppendColor(sb, spec.Danger);
        AppendColor(sb, spec.Info);
        AppendText(sb, spec.Description);
        AppendText(sb, spec.FontFamily ?? string.Empty);

        foreach (var pair in spec.ColorOverrides.OrderBy(p => p.Key, StringComparer.Ordinal))
        {
            AppendText(sb, pair.Key);
            sb.Append(pair.Value.ToArgb()).Append(';');
        }

        foreach (var mode in spec.ModeColorOverrides.OrderBy(p => (int)p.Key))
        {
            sb.Append('[').Append((int)mode.Key).Append(']');
            foreach (var pair in mode.Value.OrderBy(p => p.Key, StringComparer.Ordinal))
            {
                AppendText(sb, pair.Key);
                sb.Append(pair.Value.ToArgb()).Append(';');
            }
        }

        foreach (var pair in spec.ScalarOverrides.OrderBy(p => p.Key, StringComparer.Ordinal))
        {
            AppendText(sb, pair.Key);
            sb.Append(pair.Value.ToString("R", CultureInfo.InvariantCulture)).Append(';');
        }

        foreach (var pair in spec.ThicknessOverrides.OrderBy(p => p.Key, StringComparer.Ordinal))
        {
            AppendText(sb, pair.Key);
            var thickness = pair.Value;
            sb.Append(thickness.Left.ToString("R", CultureInfo.InvariantCulture)).Append(',')
                .Append(thickness.Top.ToString("R", CultureInfo.InvariantCulture)).Append(',')
                .Append(thickness.Right.ToString("R", CultureInfo.InvariantCulture)).Append(',')
                .Append(thickness.Bottom.ToString("R", CultureInfo.InvariantCulture)).Append(';');
        }

        return sb.ToString();
    }

    private static void AppendText(StringBuilder sb, string value) =>
        sb.Append(value.Length).Append(':').Append(value).Append('|');

    private static void AppendColor(StringBuilder sb, ElColor? color) =>
        sb.Append(color is { } value ? value.ToArgb().ToString(CultureInfo.InvariantCulture) : "-").Append('|');
}

/// <summary>WinForms 尺寸档位作用域（沿控件父链继承）。</summary>
public static class ElWinSizeScope
{
    private static readonly ConditionalWeakTable<Control, SizeBox> Scopes = new();

    private sealed class SizeBox
    {
        public ElSize? Size;
    }

    /// <summary>为控件设置局部尺寸档位；传 null 清除。</summary>
    public static void SetSize(Control control, ElSize? size)
    {
        ElGuard.ThrowIfNull(control);
        var box = Scopes.GetOrCreateValue(control);
        box.Size = size;
        ElWinThemeManager.InvalidateSubtree(control);
    }

    /// <summary>读取控件自身设置的尺寸档位。</summary>
    public static ElSize? GetOwnSize(Control control)
    {
        ElGuard.ThrowIfNull(control);
        return Scopes.TryGetValue(control, out var box) ? box.Size : null;
    }

    /// <summary>沿父链解析控件生效的尺寸档位，未设置时返回 <see cref="ElSize.Default"/>。</summary>
    public static ElSize Resolve(Control control)
    {
        ElGuard.ThrowIfNull(control);
        for (var current = control; current is not null; current = current.Parent)
        {
            if (Scopes.TryGetValue(current, out var box) && box.Size is { } size)
            {
                return size;
            }
        }

        return ElSize.Default;
    }
}
