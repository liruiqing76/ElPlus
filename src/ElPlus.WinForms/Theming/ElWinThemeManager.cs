using System.Runtime.CompilerServices;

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
    public static void Apply(ElThemeSpec spec)
    {
        ArgumentNullException.ThrowIfNull(spec);
        lock (Gate)
        {
            _spec = spec;
            _current = new ElWinTheme(spec);
        }

        ThemeChanged?.Invoke(null, EventArgs.Empty);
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
        ArgumentNullException.ThrowIfNull(control);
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
    }

    /// <summary>为控件设置局部主题；传 null 清除。作用于该控件及其子树。</summary>
    public static void SetTheme(Control control, ElThemeSpec? theme)
    {
        ArgumentNullException.ThrowIfNull(control);
        var box = Scopes.GetOrCreateValue(control);
        box.Theme = theme;
        box.CachedTheme = null;
        ElWinThemeManager.InvalidateSubtree(control);
    }

    /// <summary>读取控件自身设置的局部主题（不向父链查找）。</summary>
    public static ElThemeSpec? GetOwnTheme(Control control)
    {
        ArgumentNullException.ThrowIfNull(control);
        return Scopes.TryGetValue(control, out var box) ? box.Theme : null;
    }

    /// <summary>沿父链解析控件生效的主题。</summary>
    public static ElWinTheme ResolveTheme(Control control)
    {
        ArgumentNullException.ThrowIfNull(control);
        for (var current = control; current is not null; current = current.Parent)
        {
            if (Scopes.TryGetValue(current, out var box) && box.Theme is not null)
            {
                if (box.CachedTheme is null || !ReferenceEquals(box.CachedTheme.Snapshot.Spec, box.Theme))
                {
                    box.CachedTheme = new ElWinTheme(box.Theme);
                }

                return box.CachedTheme;
            }
        }

        return ElWinThemeManager.Current;
    }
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
        ArgumentNullException.ThrowIfNull(control);
        var box = Scopes.GetOrCreateValue(control);
        box.Size = size;
        ElWinThemeManager.InvalidateSubtree(control);
    }

    /// <summary>读取控件自身设置的尺寸档位。</summary>
    public static ElSize? GetOwnSize(Control control)
    {
        ArgumentNullException.ThrowIfNull(control);
        return Scopes.TryGetValue(control, out var box) ? box.Size : null;
    }

    /// <summary>沿父链解析控件生效的尺寸档位，未设置时返回 <see cref="ElSize.Default"/>。</summary>
    public static ElSize Resolve(Control control)
    {
        ArgumentNullException.ThrowIfNull(control);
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
