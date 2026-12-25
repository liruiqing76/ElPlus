using System.Windows;
using System.Windows.Media;

namespace ElPlus;

/// <summary>
/// 主题入口。应用启动时调用一次 <see cref="Apply(Application?, ElThemeMode, Color?)"/> 装载默认主题，
/// 之后可以：
/// <list type="bullet">
///   <item><description><see cref="ApplyTheme"/> / <see cref="Apply(ElThemeDefinition, Application?)"/> 切换整套主题（内置或自定义）；</description></item>
///   <item><description><see cref="SetMode"/> 只切浅色 / 深色，<see cref="SetPrimaryColor"/> 只换主色；</description></item>
///   <item><description><see cref="SetToken"/> / <see cref="ClearToken"/> 运行时微调任意单个令牌（如圆角、控件高度、某个组件令牌）。</description></item>
/// </list>
/// 所有用 <c>DynamicResource</c> 引用令牌的控件会随令牌变化自动刷新；切换只写入真正变化的键。
/// </summary>
public static class ElTheme
{
    private const string FoundationUri = "pack://application:,,,/ElPlus.Wpf;component/Themes/Foundation.xaml";

    private static ResourceDictionary? _host;
    private static ResourceDictionary? _foundation;
    private static ResourceDictionary? _styleSlot;
    private static ResourceDictionary? _tokens;
    private static Dictionary<string, object?> _applied = new(StringComparer.Ordinal);
    private static ElThemeDefinition? _current;
    private static ElPalette _palette = ElPalette.Create(ElPalette.DefaultPrimary, ElThemeMode.Light);

    /// <summary>是否已经调用过 <see cref="Apply(Application?, ElThemeMode, Color?)"/>。</summary>
    public static bool IsApplied => _host is not null;

    /// <summary>当前主题定义（尚未应用时返回 <see cref="ElThemes.Light"/>）。</summary>
    public static ElThemeDefinition CurrentTheme => _current ?? ElThemes.Light;

    /// <summary>当前主题模式（由 <see cref="CurrentTheme"/> 派生）。</summary>
    public static ElThemeMode Mode => CurrentTheme.Mode;

    /// <summary>当前主色（由 <see cref="CurrentTheme"/> 派生）。</summary>
    public static Color PrimaryColor => CurrentTheme.Primary;

    /// <summary>当前生效的调色板（只读快照，主题 / 主色 / 颜色覆盖变化时整体替换）。</summary>
    public static ElPalette Palette => _palette;

    /// <summary>主题（模式、主色、令牌或整套主题）变化后触发，在 UI 线程上。</summary>
    public static event EventHandler? Changed;

    /// <summary>
    /// 装载设计令牌与默认控件样式（Foundation），并应用默认主题族（<see cref="ElThemes.Light"/>）的指定模式与主色。
    /// 重复调用不会重复挂载字典；若当前是其它主题包（如 Compact），会重置回默认主题族。
    /// </summary>
    /// <param name="application">目标应用；缺省取 <see cref="Application.Current"/>。</param>
    /// <param name="mode">初始主题模式，默认浅色。</param>
    /// <param name="primaryColor">初始主色，缺省 #409EFF。</param>
#pragma warning disable RS0026 // v1.0 既有双入口重载，保留以兼容启动时简写与主题对象直传两种调用方式
    public static void Apply(Application? application = null, ElThemeMode mode = ElThemeMode.Light, Color? primaryColor = null)
    {
        var app = ResolveApplication(application);
        if (_host is not null && ReferenceEquals(_host, app.Resources) && IsDefaultTheme(CurrentTheme))
        {
            // 已处于默认主题族：只同步参数，不重复解析
            if (primaryColor.HasValue && primaryColor.Value != PrimaryColor)
            {
                SetPrimaryColor(primaryColor.Value);
            }

            if (mode != Mode)
            {
                SetMode(mode);
            }

            return;
        }

        var theme = ElThemes.Light.WithMode(mode);
        if (primaryColor.HasValue)
        {
            theme = theme.WithPrimary(primaryColor.Value);
        }

        ApplyCore(app, theme);
    }

    /// <summary>应用一套完整主题（内置或自定义的 <see cref="ElThemeDefinition"/>）。</summary>
    /// <param name="theme">主题定义。</param>
    /// <param name="application">目标应用；缺省取 <see cref="Application.Current"/>。</param>
    public static void Apply(ElThemeDefinition theme, Application? application = null)
    {
        ArgumentNullException.ThrowIfNull(theme);
        ApplyCore(ResolveApplication(application), theme);
    }
#pragma warning restore RS0026

    /// <summary>按名称应用已注册主题（内置主题：Light / Dark / Compact / Rounded / HighContrast，或 <see cref="ElThemes.Register"/> 注册的自定义主题）。</summary>
    public static void ApplyTheme(string name, Application? application = null) =>
        Apply(ElThemes.Find(name), application);

    /// <summary>切换浅色 / 深色主题（对应 Element Plus 的 html.dark 开关），保留当前主题的其它覆盖。</summary>
    public static void SetMode(ElThemeMode mode)
    {
        EnsureApplied();
        var next = CurrentTheme.WithMode(mode);
        if (ReferenceEquals(next, CurrentTheme))
        {
            return;
        }

        Rebuild(next);
    }

    /// <summary>设置主色，并重新推导 primary-light-3/5/7/8/9 与 primary-dark-2；保留当前主题的其它覆盖。</summary>
    public static void SetPrimaryColor(Color color)
    {
        EnsureApplied();
        var next = CurrentTheme.WithPrimary(color);
        if (ReferenceEquals(next, CurrentTheme))
        {
            return;
        }

        Rebuild(next);
    }

    /// <summary>
    /// 运行时覆盖单个令牌（标量或组件级），立即生效并记入当前主题定义。
    /// 例：<c>ElTheme.SetToken("ElCornerRadiusBase", 10d)</c>、<c>ElTheme.SetToken("ElButtonRadius", new CornerRadius(12))</c>。
    /// 未知令牌或类型不符会抛出异常，且不会改变当前状态。
    /// </summary>
    public static void SetToken(string key, object? value)
    {
        EnsureApplied();
        Rebuild(CurrentTheme.WithToken(key, value));
    }

    /// <summary>清除对某个令牌的运行时覆盖，回落到默认值 / 别名。</summary>
    public static void ClearToken(string key)
    {
        EnsureApplied();
        var next = CurrentTheme.WithoutToken(key);
        if (ReferenceEquals(next, CurrentTheme))
        {
            return;
        }

        Rebuild(next);
    }

    /// <summary>在浅色与深色之间切换，返回切换后的模式。</summary>
    public static ElThemeMode Toggle()
    {
        var next = Mode == ElThemeMode.Light ? ElThemeMode.Dark : ElThemeMode.Light;
        SetMode(next);
        return next;
    }

    private static Application ResolveApplication(Application? application) =>
        application ?? Application.Current
        ?? throw new InvalidOperationException("未找到 Application 实例：请在 App 启动后再调用 ElTheme.Apply()，或显式传入 application。");

    private static void ApplyCore(Application app, ElThemeDefinition theme)
    {
        if (_host is not null && ReferenceEquals(_host, app.Resources))
        {
            if (ReferenceEquals(theme, _current))
            {
                return;
            }

            Rebuild(theme);
            return;
        }

        Mount(app, theme);
    }

    private static void Mount(Application app, ElThemeDefinition theme)
    {
        var foundation = new ResourceDictionary { Source = new Uri(FoundationUri, UriKind.Absolute) };
        var styleSlot = new ResourceDictionary();
        var tokens = new ResourceDictionary();

        var merged = app.Resources.MergedDictionaries;
        merged.Add(foundation);
        merged.Add(styleSlot);
        merged.Add(tokens);

        _host = app.Resources;
        _foundation = foundation;
        _styleSlot = styleSlot;
        _tokens = tokens;
        _applied = new Dictionary<string, object?>(StringComparer.Ordinal);
        _current = null;
        Rebuild(theme);
    }

    private static void Rebuild(ElThemeDefinition theme)
    {
        // 先完成全部校验与解析，任何失败都不会留下半应用状态
        var resolved = ElThemeEngine.Resolve(theme);
        var styleDictionaries = new List<ResourceDictionary>(theme.StyleDictionaries.Count);
        foreach (var uri in theme.StyleDictionaries)
        {
            styleDictionaries.Add(new ResourceDictionary { Source = uri });
        }

        ElThemeEngine.Apply(_tokens!, resolved, _applied);

        var slot = _styleSlot!.MergedDictionaries;
        slot.Clear();
        foreach (var dictionary in styleDictionaries)
        {
            slot.Add(dictionary);
        }

        _current = theme;
        _palette = resolved.Palette;
        Changed?.Invoke(null, EventArgs.Empty);
    }

    private static bool IsDefaultTheme(ElThemeDefinition theme) =>
        theme.Name == ElThemes.Light.Name
        && theme.HasDefaultSemanticSeeds
        && theme.ColorOverrides.Count == 0
        && theme.ModeColorOverrides.Count == 0
        && theme.TokenOverrides.Count == 0
        && theme.StyleDictionaries.Count == 0;

    private static void EnsureApplied()
    {
        if (_host is null)
        {
            throw new InvalidOperationException("ElTheme 尚未初始化：请先在 App 启动时调用 ElTheme.Apply()。");
        }
    }

    /// <summary>样式字典槽位（测试用：验证 <see cref="ElThemeDefinition.StyleDictionaries"/> 的装载与替换）。</summary>
    internal static ResourceDictionary? StyleSlot => _styleSlot;

    /// <summary>当前写入令牌字典的键集合（测试用）。</summary>
    internal static IReadOnlyDictionary<string, object?> AppliedTokens => _applied;
}
