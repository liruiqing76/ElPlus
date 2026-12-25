using System.Windows;
using System.Windows.Media;

namespace ElPlus;

/// <summary>主题解析结果：调色板 + 全部标量 / 组件令牌（已展开别名并完成类型校验）。</summary>
internal sealed class ElResolvedTheme
{
    public ElResolvedTheme(ElPalette palette, IReadOnlyDictionary<string, object?> tokens)
    {
        Palette = palette;
        Tokens = tokens;
    }

    /// <summary>解析后的调色板（已应用主题的颜色覆盖）。</summary>
    public ElPalette Palette { get; }

    /// <summary>全部标量令牌（含组件级令牌）的最终值，键为资源键。</summary>
    public IReadOnlyDictionary<string, object?> Tokens { get; }
}

/// <summary>
/// 主题引擎：把 <see cref="ElThemeDefinition"/> 解析成可写入资源字典的最终令牌表，并以「差异写入」更新目标字典。
/// <para>三级令牌：</para>
/// <list type="number">
///   <item><description>Primitive（Primitives.xaml）：字号 / 圆角 / 间距 / 控件高度 / 动效 / 阴影 —— 与主题无关的设计尺子；</description></item>
///   <item><description>Semantic（ElPalette）：由种子色推导的颜色令牌；</description></item>
///   <item><description>Component（ElComponentTokens）：按钮 / 输入框 / 卡片 / 浮层等组件级令牌，默认是别名指向 1、2 级。</description></item>
/// </list>
/// <para>
/// 解析顺序：defaults(Primitive + Component) → 主题 TokenOverrides → 展开别名（带环检测）→ 按默认值类型做校验与转换。
/// 只有与默认值不同的令牌才会写进令牌字典，其余回落到 Foundation 里的 Primitive 默认值；
/// 切换主题时逐键比较，只写入真正变化的键（避免整字典替换造成的闪烁与重复解析）。
/// </para>
/// </summary>
internal static class ElThemeEngine
{
    private static readonly Uri PrimitivesUri = new("pack://application:,,,/ElPlus.Wpf;component/Themes/Primitives.xaml");

    private static readonly Lazy<IReadOnlyDictionary<string, object?>> BaselineLazy = new(LoadBaseline);
    private static readonly Lazy<IReadOnlyDictionary<string, object?>> DefaultsLazy = new(ResolveDefaults);

    /// <summary>Primitives.xaml 中的默认令牌表（只读）。</summary>
    public static IReadOnlyDictionary<string, object?> Baseline => BaselineLazy.Value;

    /// <summary>解析主题定义，返回调色板与最终令牌表；任何非法覆盖都会在这里抛出，不会留下半应用状态。</summary>
    public static ElResolvedTheme Resolve(ElThemeDefinition theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        var baseline = BaselineLazy.Value;
        var defaults = DefaultsLazy.Value;

        var palette = ElPalette.Create(theme);

        var raw = new Dictionary<string, object?>(baseline, StringComparer.Ordinal);
        foreach (var (key, value) in ElComponentTokens.Defaults)
        {
            raw[key] = value;
        }

        foreach (var (key, value) in theme.TokenOverrides)
        {
            if (!raw.ContainsKey(key))
            {
                throw new InvalidOperationException(
                    $"主题 '{theme.Name}' 覆盖了未知令牌 '{key}'。可覆盖的令牌见 Themes/Primitives.xaml 与 ElComponentTokens。");
            }

            raw[key] = value;
        }

        var resolved = new Dictionary<string, object?>(raw.Count, StringComparer.Ordinal);
        foreach (var key in raw.Keys)
        {
            ResolveKey(key, raw, defaults, resolved, new HashSet<string>(StringComparer.Ordinal));
        }

        return new ElResolvedTheme(palette, resolved);
    }

    /// <summary>
    /// 把解析结果写入 <paramref name="target"/>（令牌字典），并用 <paramref name="applied"/> 记录当前已写入的键做差异比较。
    /// </summary>
    public static void Apply(ResourceDictionary target, ElResolvedTheme resolved, Dictionary<string, object?> applied)
    {
        var baseline = BaselineLazy.Value;
        var desired = new Dictionary<string, object?>(StringComparer.Ordinal);

        // 颜色令牌：每个令牌产出 ElColor* 与冻结的 ElBrush*
        foreach (var (token, color) in resolved.Palette.Colors)
        {
            desired["ElColor" + token] = color;
            desired["ElBrush" + token] = CreateBrush(color);
        }

        // 标量 / 组件令牌：只保留与 Primitive 默认值不同的项
        foreach (var (key, value) in resolved.Tokens)
        {
            if (baseline.TryGetValue(key, out var baseValue) && TokenEquals(baseValue, value))
            {
                continue;
            }

            desired[key] = value;
        }

        // 先删掉不再需要的键（回落默认），再写入新增 / 变化的键
        foreach (var key in applied.Keys)
        {
            if (!desired.ContainsKey(key))
            {
                target.Remove(key);
            }
        }

        foreach (var (key, value) in desired)
        {
            if (applied.TryGetValue(key, out var old) && TokenEquals(old, value))
            {
                continue;
            }

            target[key] = value;
        }

        applied.Clear();
        foreach (var (key, value) in desired)
        {
            applied[key] = value;
        }
    }

    private static object? ResolveKey(
        string key,
        IReadOnlyDictionary<string, object?> source,
        IReadOnlyDictionary<string, object?> defaults,
        Dictionary<string, object?> resolved,
        HashSet<string> visiting)
    {
        if (resolved.TryGetValue(key, out var cached))
        {
            return cached;
        }

        if (!visiting.Add(key))
        {
            throw new InvalidOperationException($"令牌 '{key}' 的别名出现循环引用。");
        }

        try
        {
            var raw = source[key];
            var expectedType = defaults.TryGetValue(key, out var def) ? def?.GetType() : null;
            object? value;
            if (raw is ElTokenRef reference)
            {
                if (!source.ContainsKey(reference.Key))
                {
                    throw new InvalidOperationException($"令牌 '{key}' 引用了不存在的令牌 '{reference.Key}'。");
                }

                var target = ResolveKey(reference.Key, source, defaults, resolved, visiting);
                value = expectedType is null || target is null ? target : Coerce(key, target, expectedType);
            }
            else
            {
                value = expectedType is null ? raw : Coerce(key, raw, expectedType);
            }

            resolved[key] = value;
            return value;
        }
        finally
        {
            visiting.Remove(key);
        }
    }

    private static IReadOnlyDictionary<string, object?> LoadBaseline()
    {
        var dictionary = new ResourceDictionary { Source = PrimitivesUri };
        var map = new Dictionary<string, object?>(StringComparer.Ordinal);
        foreach (var key in dictionary.Keys)
        {
            if (key is string name)
            {
                map[name] = dictionary[name];
            }
        }

        return map;
    }

    private static IReadOnlyDictionary<string, object?> ResolveDefaults()
    {
        var raw = new Dictionary<string, object?>(BaselineLazy.Value, StringComparer.Ordinal);
        foreach (var (key, value) in ElComponentTokens.Defaults)
        {
            raw[key] = value;
        }

        var resolved = new Dictionary<string, object?>(raw.Count, StringComparer.Ordinal);
        foreach (var key in raw.Keys)
        {
            ResolveDefault(key, raw, resolved, new HashSet<string>(StringComparer.Ordinal));
        }

        return resolved;
    }

    private static object? ResolveDefault(
        string key,
        IReadOnlyDictionary<string, object?> raw,
        Dictionary<string, object?> resolved,
        HashSet<string> visiting)
    {
        if (resolved.TryGetValue(key, out var cached))
        {
            return cached;
        }

        if (!visiting.Add(key))
        {
            throw new InvalidOperationException($"令牌 '{key}' 的别名出现循环引用。");
        }

        try
        {
            var value = raw[key];
            if (value is ElTokenRef reference)
            {
                if (!raw.ContainsKey(reference.Key))
                {
                    throw new InvalidOperationException($"令牌 '{key}' 引用了不存在的令牌 '{reference.Key}'。");
                }

                value = ResolveDefault(reference.Key, raw, resolved, visiting);
            }

            resolved[key] = value;
            return value;
        }
        finally
        {
            visiting.Remove(key);
        }
    }

    private static object? Coerce(string key, object? value, Type expectedType)
    {
        if (value is null)
        {
            return null;
        }

        if (expectedType.IsInstanceOfType(value))
        {
            return value;
        }

        if (IsNumeric(value) && (expectedType == typeof(double) || expectedType == typeof(CornerRadius) || expectedType == typeof(Thickness)))
        {
            var number = Convert.ToDouble(value, System.Globalization.CultureInfo.InvariantCulture);
            if (expectedType == typeof(double))
            {
                return number;
            }

            return expectedType == typeof(CornerRadius) ? new CornerRadius(number) : (object)new Thickness(number);
        }

        if (value is string s && expectedType == typeof(FontFamily))
        {
            return new FontFamily(s);
        }

        throw new InvalidOperationException(
            $"令牌 '{key}' 需要 {expectedType.Name} 类型的值，实际传入 {value.GetType().Name}。");
    }

    private static bool IsNumeric(object value) => value switch
    {
        double or float or int or long or short or byte or decimal => true,
        _ => false,
    };

    private static SolidColorBrush CreateBrush(Color color)
    {
        var brush = new SolidColorBrush(color);
        brush.Freeze();
        return brush;
    }

    private static bool TokenEquals(object? a, object? b)
    {
        if (ReferenceEquals(a, b))
        {
            return true;
        }

        if (a is SolidColorBrush ba && b is SolidColorBrush bb)
        {
            return ba.Color == bb.Color;
        }

        return Equals(a, b);
    }
}
