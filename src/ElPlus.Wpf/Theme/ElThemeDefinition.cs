using System.Windows;
using System.Windows.Media;

namespace ElPlus;

/// <summary>
/// 主题定义：一套「主题样式」的不可变数据描述（主题是数据，不是代码）。
/// 组成：<br/>
/// ① <see cref="Mode"/> 浅色 / 深色（决定中性色schema与色阶混色基色）；
/// ② 5 个语义种子色（Primary / Success / Warning / Danger / Info），其 light-3..9 与 dark-2 由 ElPalette 按 mix 公式自动推导；
/// ③ <see cref="ColorOverrides"/> 颜色令牌级覆盖（按 <see cref="Mode"/> 细分可用 <see cref="WithColor"/> 的 <c>onlyForMode</c>）；
/// ④ <see cref="TokenOverrides"/> 标量/组件令牌覆盖（圆角、高度、字号、间距、阴影、组件级令牌…）；
/// ⑤ <see cref="StyleDictionaries"/> 样式字典（需要换模板变体而非仅换令牌时使用）。
/// <para>
/// 所有 <c>With*</c> 方法返回新实例，原实例不变，因此可以安全地做「基础主题 + 差异化覆盖」的派生：
/// <code>ElThemes.Light.WithPrimary(ElPalette.FromHex("#722ED1")).WithToken("ElCornerRadiusBase", 10d)</code>
/// </para>
/// </summary>
public sealed class ElThemeDefinition
{
    private static readonly IReadOnlyDictionary<string, Color> NoColors = new Dictionary<string, Color>();
    private static readonly IReadOnlyDictionary<ElThemeMode, IReadOnlyDictionary<string, Color>> NoModeColors =
        new Dictionary<ElThemeMode, IReadOnlyDictionary<string, Color>>();
    private static readonly IReadOnlyDictionary<string, object?> NoTokens = new Dictionary<string, object?>();
    private static readonly IReadOnlyList<Uri> NoStyles = Array.Empty<Uri>();

    private ElThemeDefinition(
        string name,
        string? description,
        ElThemeMode mode,
        Color primary,
        Color? success,
        Color? warning,
        Color? danger,
        Color? info,
        IReadOnlyDictionary<string, Color> colorOverrides,
        IReadOnlyDictionary<ElThemeMode, IReadOnlyDictionary<string, Color>> modeColorOverrides,
        IReadOnlyDictionary<string, object?> tokenOverrides,
        IReadOnlyList<Uri> styleDictionaries)
    {
        Name = name;
        Description = description;
        Mode = mode;
        Primary = primary;
        Success = success;
        Warning = warning;
        Danger = danger;
        Info = info;
        ColorOverrides = colorOverrides;
        ModeColorOverrides = modeColorOverrides;
        TokenOverrides = tokenOverrides;
        StyleDictionaries = styleDictionaries;
    }

    /// <summary>主题名（注册表里的唯一键，不区分大小写）。</summary>
    public string Name { get; }

    /// <summary>主题说明，用于文档与 Demo 展示。</summary>
    public string? Description { get; }

    /// <summary>浅色 / 深色模式；决定中性色与色阶混色基色。</summary>
    public ElThemeMode Mode { get; }

    /// <summary>主色种子。</summary>
    public Color Primary { get; }

    /// <summary>成功色种子；null 表示使用 <see cref="ElPalette.DefaultSuccess"/>。</summary>
    public Color? Success { get; }

    /// <summary>警告色种子；null 表示使用 <see cref="ElPalette.DefaultWarning"/>。</summary>
    public Color? Warning { get; }

    /// <summary>危险色种子；null 表示使用 <see cref="ElPalette.DefaultDanger"/>。</summary>
    public Color? Danger { get; }

    /// <summary>信息色种子；null 表示使用 <see cref="ElPalette.DefaultInfo"/>。</summary>
    public Color? Info { get; }

    /// <summary>四个语义种子色是否均未自定义（仍使用 Element Plus 默认值）。</summary>
    public bool HasDefaultSemanticSeeds => Success is null && Warning is null && Danger is null && Info is null;

    /// <summary>与模式无关的颜色令牌覆盖（键为调色板令牌名，如 <c>Border</c>、<c>PrimaryLight3</c>）。</summary>
    public IReadOnlyDictionary<string, Color> ColorOverrides { get; }

    /// <summary>只对指定模式生效的颜色令牌覆盖；与 <see cref="ColorOverrides"/> 叠加，优先级更高。</summary>
    public IReadOnlyDictionary<ElThemeMode, IReadOnlyDictionary<string, Color>> ModeColorOverrides { get; }

    /// <summary>标量与组件令牌覆盖（键为资源键，如 <c>ElCornerRadiusBase</c>、<c>ElButtonRadius</c>）。</summary>
    public IReadOnlyDictionary<string, object?> TokenOverrides { get; }

    /// <summary>在基础样式之后、令牌字典之前插入的样式字典（用于需要换模板变体的主题）。</summary>
    public IReadOnlyList<Uri> StyleDictionaries { get; }

    /// <summary>创建主题定义（默认种子色与 Element Plus 一致）。</summary>
    public static ElThemeDefinition Create(string name, ElThemeMode mode = ElThemeMode.Light, Color? primary = null)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("主题名不能为空。", nameof(name));
        }

        return new ElThemeDefinition(
            name.Trim(), null, mode, primary ?? ElPalette.DefaultPrimary,
            null, null, null, null,
            NoColors, NoModeColors, NoTokens, NoStyles);
    }

    /// <summary>切换浅色 / 深色模式，保留其余覆盖。</summary>
    public ElThemeDefinition WithMode(ElThemeMode mode) =>
        mode == Mode
            ? this
            : new ElThemeDefinition(Name, Description, mode, Primary, Success, Warning, Danger, Info,
                ColorOverrides, ModeColorOverrides, TokenOverrides, StyleDictionaries);

    /// <summary>更换主色种子，保留其余覆盖；主色色阶会在解析时重算。</summary>
    public ElThemeDefinition WithPrimary(Color color) =>
        color == Primary
            ? this
            : new ElThemeDefinition(Name, Description, Mode, color, Success, Warning, Danger, Info,
                ColorOverrides, ModeColorOverrides, TokenOverrides, StyleDictionaries);

    /// <summary>设置四个语义种子色（Success / Warning / Danger / Info），其浅深色阶随之重算。</summary>
    public ElThemeDefinition WithSemanticColors(Color success, Color warning, Color danger, Color info) =>
        new(Name, Description, Mode, Primary, success, warning, danger, info,
            ColorOverrides, ModeColorOverrides, TokenOverrides, StyleDictionaries);

    /// <summary>
    /// 覆盖一个颜色令牌。
    /// </summary>
    /// <param name="token">调色板令牌名，如 <c>TextPrimary</c>、<c>Border</c>、<c>PrimaryLight3</c>；未知令牌在应用主题时报错。</param>
    /// <param name="color">目标颜色。</param>
    /// <param name="onlyForMode">仅对该模式生效；传 null 表示浅色与深色都生效。</param>
    public ElThemeDefinition WithColor(string token, Color color, ElThemeMode? onlyForMode = null)
    {
        if (string.IsNullOrWhiteSpace(token))
        {
            throw new ArgumentException("颜色令牌名不能为空。", nameof(token));
        }

        if (onlyForMode is { } mode)
        {
            var perMode = new Dictionary<ElThemeMode, IReadOnlyDictionary<string, Color>>(ModeColorOverrides);
            var set = perMode.TryGetValue(mode, out var existing)
                ? new Dictionary<string, Color>(existing, StringComparer.Ordinal)
                : new Dictionary<string, Color>(StringComparer.Ordinal);
            set[token] = color;
            perMode[mode] = set;
            return new ElThemeDefinition(Name, Description, Mode, Primary, Success, Warning, Danger, Info,
                ColorOverrides, perMode, TokenOverrides, StyleDictionaries);
        }

        var colors = new Dictionary<string, Color>(ColorOverrides, StringComparer.Ordinal) { [token] = color };
        return new ElThemeDefinition(Name, Description, Mode, Primary, Success, Warning, Danger, Info,
            colors, ModeColorOverrides, TokenOverrides, StyleDictionaries);
    }

    /// <summary>
    /// 覆盖一个标量或组件令牌，如 <c>ElCornerRadiusBase</c>、<c>ElControlHeightDefault</c>、<c>ElButtonRadius</c>。
    /// 数值支持自动转换：double → <see cref="CornerRadius"/> / <see cref="Thickness"/>（按该令牌默认类型决定）。
    /// </summary>
    public ElThemeDefinition WithToken(string key, object? value)
    {
        if (string.IsNullOrWhiteSpace(key))
        {
            throw new ArgumentException("令牌键不能为空。", nameof(key));
        }

        var tokens = new Dictionary<string, object?>(TokenOverrides, StringComparer.Ordinal) { [key] = value };
        return new ElThemeDefinition(Name, Description, Mode, Primary, Success, Warning, Danger, Info,
            ColorOverrides, ModeColorOverrides, tokens, StyleDictionaries);
    }

    /// <summary>移除对某个令牌的覆盖，回落到默认值 / 别名。</summary>
    public ElThemeDefinition WithoutToken(string key)
    {
        if (!TokenOverrides.ContainsKey(key))
        {
            return this;
        }

        var tokens = new Dictionary<string, object?>(TokenOverrides, StringComparer.Ordinal);
        tokens.Remove(key);
        return new ElThemeDefinition(Name, Description, Mode, Primary, Success, Warning, Danger, Info,
            ColorOverrides, ModeColorOverrides, tokens, StyleDictionaries);
    }

    /// <summary>追加样式字典（pack URI），应用主题时排在 Foundation 之后、令牌字典之前。</summary>
    public ElThemeDefinition WithStyle(params Uri[] styleDictionaries)
    {
        ArgumentNullException.ThrowIfNull(styleDictionaries);
        if (styleDictionaries.Length == 0)
        {
            return this;
        }

        var styles = new List<Uri>(StyleDictionaries);
        styles.AddRange(styleDictionaries);
        return new ElThemeDefinition(Name, Description, Mode, Primary, Success, Warning, Danger, Info,
            ColorOverrides, ModeColorOverrides, TokenOverrides, styles);
    }

    /// <summary>设置主题说明。</summary>
    public ElThemeDefinition WithDescription(string? description) =>
        new(Name, description, Mode, Primary, Success, Warning, Danger, Info,
            ColorOverrides, ModeColorOverrides, TokenOverrides, StyleDictionaries);
}
