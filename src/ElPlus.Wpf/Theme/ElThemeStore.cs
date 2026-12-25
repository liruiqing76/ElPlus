namespace ElPlus;

/// <summary>
/// 主题商店入口：统一列出 / 查找 / 注册 / 应用内置与自定义主题（底层复用 <see cref="ElThemes"/> 注册表）。
/// <para>
/// 与 Element Plus 主题商店概念对应：宿主可以列出 <see cref="Themes"/> 生成主题选择界面，
/// 通过 <see cref="Apply(string)"/> 按名称切换主题，通过 <see cref="Register"/> 上架自定义主题。
/// </para>
/// </summary>
public static class ElThemeStore
{
    /// <summary>当前已注册的全部主题快照（内置 + 自定义）。</summary>
    public static IReadOnlyList<ElThemeDefinition> Themes => ElThemes.All;

    /// <summary>按名称查找主题（不区分大小写），找不到抛 <see cref="KeyNotFoundException"/>。</summary>
    /// <param name="name">主题名称。</param>
    public static ElThemeDefinition Find(string name) => ElThemes.Find(name);

    /// <summary>按名称查找主题（不区分大小写）。</summary>
    /// <param name="name">主题名称。</param>
    /// <param name="theme">找到的主题定义。</param>
    public static bool TryFind(string name, out ElThemeDefinition theme) => ElThemes.TryFind(name, out theme);

    /// <summary>按名称应用主题到当前 UI 线程。</summary>
    /// <param name="name">主题名称。</param>
    /// <exception cref="KeyNotFoundException">主题不存在。</exception>
    public static void Apply(string name) => ElTheme.Apply(ElThemes.Find(name));

    /// <summary>注册（或按同名替换）一个自定义主题。</summary>
    /// <param name="theme">主题定义。</param>
    public static void Register(ElThemeDefinition theme) => ElThemes.Register(theme);
}
