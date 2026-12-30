namespace ElPlus;

/// <summary>
/// 与 UI 技术无关的主题规格：包含主题名、模式、种子色、颜色覆盖、标量覆盖与字体族。
/// WPF 侧现有 <c>ElThemeDefinition</c> 保持兼容；WinForms 及后续公共内核直接消费本类型。
/// </summary>
public sealed class ElThemeSpec
{
    /// <summary>主题名称。</summary>
    public string Name { get; }

    /// <summary>主题模式。</summary>
    public ElThemeMode Mode { get; }

    /// <summary>主色；未设置时使用 <see cref="ElTokenPalette.DefaultPrimary"/>。</summary>
    public ElColor? Primary { get; private set; }

    /// <summary>成功色。</summary>
    public ElColor? Success { get; private set; }

    /// <summary>警告色。</summary>
    public ElColor? Warning { get; private set; }

    /// <summary>危险色。</summary>
    public ElColor? Danger { get; private set; }

    /// <summary>信息色。</summary>
    public ElColor? Info { get; private set; }

    /// <summary>主题描述。</summary>
    public string Description { get; private set; } = string.Empty;

    /// <summary>与模式无关的颜色令牌覆盖。</summary>
    public Dictionary<string, ElColor> ColorOverrides { get; } = new(StringComparer.Ordinal);

    /// <summary>按主题模式区分的颜色令牌覆盖。</summary>
    public Dictionary<ElThemeMode, Dictionary<string, ElColor>> ModeColorOverrides { get; } = new();

    /// <summary>标量令牌覆盖（字号、圆角、间距、控件高度等）。</summary>
    public Dictionary<string, double> ScalarOverrides { get; } = new(StringComparer.Ordinal);

    /// <summary>四边内边距令牌覆盖。</summary>
    public Dictionary<string, ElThickness> ThicknessOverrides { get; } = new(StringComparer.Ordinal);

    /// <summary>字体族覆盖；null 表示使用默认字体栈。</summary>
    public string? FontFamily { get; private set; }

    private ElThemeSpec(string name, ElThemeMode mode, ElColor? primary)
    {
        Name = name;
        Mode = mode;
        Primary = primary;
    }

    /// <summary>创建一个主题规格。</summary>
    /// <param name="name">主题名称，不能为空。</param>
    /// <param name="mode">浅色或深色。</param>
    /// <param name="primary">主色；null 表示默认 #409EFF。</param>
    public static ElThemeSpec Create(string name, ElThemeMode mode, ElColor? primary = null)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("主题名称不能为空。", nameof(name));
        }

        return new ElThemeSpec(name, mode, primary);
    }

    /// <summary>设置主题描述。</summary>
    /// <param name="description">主题描述文本；null 按空字符串处理。</param>
    /// <returns>当前主题规格（链式调用）。</returns>
    public ElThemeSpec WithDescription(string description)
    {
        Description = description ?? string.Empty;
        return this;
    }

    /// <summary>设置主色。</summary>
    /// <param name="primary">主色种子颜色。</param>
    /// <returns>当前主题规格（链式调用）。</returns>
    public ElThemeSpec WithPrimary(ElColor primary)
    {
        Primary = primary;
        return this;
    }

    /// <summary>设置语义种子色。</summary>
    /// <param name="success">成功色；null 保持未覆盖。</param>
    /// <param name="warning">警告色；null 保持未覆盖。</param>
    /// <param name="danger">危险色；null 保持未覆盖。</param>
    /// <param name="info">信息色；null 保持未覆盖。</param>
    /// <returns>当前主题规格（链式调用）。</returns>
    public ElThemeSpec WithSemanticColors(ElColor? success = null, ElColor? warning = null, ElColor? danger = null, ElColor? info = null)
    {
        Success = success;
        Warning = warning;
        Danger = danger;
        Info = info;
        return this;
    }

    /// <summary>添加颜色令牌覆盖；<paramref name="mode"/> 为 null 时对所有模式生效。</summary>
    public ElThemeSpec WithColor(string token, ElColor color, ElThemeMode? mode = null)
    {
        if (mode is { } m)
        {
            if (!ModeColorOverrides.TryGetValue(m, out var map))
            {
                map = new Dictionary<string, ElColor>(StringComparer.Ordinal);
                ModeColorOverrides[m] = map;
            }

            map[token] = color;
        }
        else
        {
            ColorOverrides[token] = color;
        }

        return this;
    }

    /// <summary>添加标量令牌覆盖。</summary>
    public ElThemeSpec WithToken(string key, double value)
    {
        ScalarOverrides[key] = value;
        return this;
    }

    /// <summary>添加四边内边距令牌覆盖。</summary>
    public ElThemeSpec WithPadding(string key, ElThickness value)
    {
        ThicknessOverrides[key] = value;
        return this;
    }

    /// <summary>设置字体族。</summary>
    public ElThemeSpec WithFontFamily(string fontFamily)
    {
        FontFamily = fontFamily;
        return this;
    }

    /// <summary>复制当前主题规格，可同时替换模式或主色。</summary>
    /// <param name="mode">新模式；null 表示沿用。</param>
    /// <param name="primary">新主色；null 表示沿用。</param>
    public ElThemeSpec Clone(ElThemeMode? mode = null, ElColor? primary = null)
    {
        var copy = Create(Name, mode ?? Mode, primary ?? Primary)
            .WithDescription(Description)
            .WithSemanticColors(Success, Warning, Danger, Info);
        if (FontFamily is not null)
        {
            copy.WithFontFamily(FontFamily);
        }

        foreach (var (token, color) in ColorOverrides)
        {
            copy.ColorOverrides[token] = color;
        }

        foreach (var (m, map) in ModeColorOverrides)
        {
            copy.ModeColorOverrides[m] = new Dictionary<string, ElColor>(map, StringComparer.Ordinal);
        }

        foreach (var (key, value) in ScalarOverrides)
        {
            copy.ScalarOverrides[key] = value;
        }

        foreach (var (key, value) in ThicknessOverrides)
        {
            copy.ThicknessOverrides[key] = value;
        }

        return copy;
    }
}
