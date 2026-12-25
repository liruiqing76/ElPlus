using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Media;

namespace ElPlus;

/// <summary>
/// 配置作用域（对应 Element Plus 的 <c>el-config-provider</c>）：在任意元素上设置附加属性，
/// 其子树通过属性继承自动取到局部配置，覆盖 <see cref="ElConfig"/> 的全局设置。
/// <list type="bullet">
///   <item><description><see cref="LocaleProperty"/>：局部语言包（如 <c>el:ElConfigScope.Locale="{x:Static el:ElLocale.EnUS}"</c>）；</description></item>
///   <item><description><see cref="ThemeProperty"/>：局部主题（把主题令牌写入该元素的资源字典，子树内 DynamicResource 优先命中）；</description></item>
///   <item><description>尺寸档位沿用 <see cref="ElSizeScope.SizeProperty"/>（同样是继承式附加属性）。</description></item>
/// </list>
/// </summary>
public static class ElConfigScope
{
    private static readonly ConditionalWeakTable<DependencyObject, ResourceDictionary> AppliedThemes = new();

    /// <summary>局部语言包附加属性（沿可视树向下继承），默认 null（回落到 <see cref="ElConfig.DefaultLocale"/>）。</summary>
    public static readonly DependencyProperty LocaleProperty = DependencyProperty.RegisterAttached(
        "Locale",
        typeof(ElLocale),
        typeof(ElConfigScope),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.Inherits, OnLocaleChanged));

    /// <summary>局部主题附加属性（沿可视树向下继承），默认 null（使用应用级主题）。</summary>
    public static readonly DependencyProperty ThemeProperty = DependencyProperty.RegisterAttached(
        "Theme",
        typeof(ElThemeDefinition),
        typeof(ElConfigScope),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.Inherits, OnThemeChanged));

    /// <summary>读取元素上直接设置或继承的语言包；都没有时返回 null。</summary>
    /// <param name="element">目标元素。</param>
    public static ElLocale? GetLocale(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (ElLocale?)element.GetValue(LocaleProperty);
    }

    /// <summary>在元素上设置局部语言包；传 null 等价于 <see cref="ClearLocale"/>。</summary>
    /// <param name="element">目标元素。</param>
    /// <param name="value">语言包；null 表示清除本层设置。</param>
    public static void SetLocale(DependencyObject element, ElLocale? value)
    {
        ArgumentNullException.ThrowIfNull(element);
        if (value is null)
        {
            element.ClearValue(LocaleProperty);
        }
        else
        {
            element.SetValue(LocaleProperty, value);
        }
    }

    /// <summary>清除元素上的本层语言包设置，使其重新继承上级 / 全局默认。</summary>
    /// <param name="element">目标元素。</param>
    public static void ClearLocale(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.ClearValue(LocaleProperty);
    }

    /// <summary>取元素最终生效的语言包：本层 / 继承自祖先，都没有则回落到 <see cref="ElConfig.DefaultLocale"/>，再回落到 <see cref="ElLocale.ZhCN"/>。</summary>
    /// <param name="element">目标元素。</param>
    public static ElLocale GetEffectiveLocale(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return GetLocale(element) ?? ElConfig.DefaultLocale ?? ElLocale.ZhCN;
    }

    /// <summary>读取元素上直接设置或继承的局部主题；都没有时返回 null。</summary>
    /// <param name="element">目标元素。</param>
    public static ElThemeDefinition? GetTheme(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (ElThemeDefinition?)element.GetValue(ThemeProperty);
    }

    /// <summary>在元素上设置局部主题；传 null 等价于 <see cref="ClearTheme"/>。主题令牌会写入该元素的资源字典，作用于整个子树。</summary>
    /// <param name="element">目标元素（需为 <see cref="FrameworkElement"/> 才能承载资源字典）。</param>
    /// <param name="value">主题定义；null 表示清除本层设置。</param>
    /// <exception cref="InvalidOperationException">主题包含未知令牌、类型不符或别名环，或元素无法承载资源字典。</exception>
    public static void SetTheme(DependencyObject element, ElThemeDefinition? value)
    {
        ArgumentNullException.ThrowIfNull(element);
        if (value is null)
        {
            element.ClearValue(ThemeProperty);
        }
        else
        {
            element.SetValue(ThemeProperty, value);
        }
    }

    /// <summary>清除元素上的本层主题设置，子树重新使用应用级主题。</summary>
    /// <param name="element">目标元素。</param>
    public static void ClearTheme(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.ClearValue(ThemeProperty);
    }

    private static void OnLocaleChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
        ElLocale.NotifyChanged();

    private static void OnThemeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not FrameworkElement element)
        {
            // 仅当调用方直接把局部主题设置在非 FrameworkElement 上时拒绝；
            // 父容器的局部主题向下继承穿过模板内 FrameworkContentElement（如 Run / AccessText）属于正常属性继承，安全跳过。
            if (e.NewValue is not null && d.ReadLocalValue(ThemeProperty) != DependencyProperty.UnsetValue)
            {
                throw new InvalidOperationException("局部主题只能设置在 FrameworkElement 及其子类上。");
            }

            return;
        }

        var hasLocal = element.ReadLocalValue(ThemeProperty) != DependencyProperty.UnsetValue;
        var previous = AppliedThemes.TryGetValue(element, out var old) ? old : null;

        if (!hasLocal)
        {
            // 继承值变化：只有此前本层承载过局部主题（例如被清除）时才移除
            if (previous is not null)
            {
                element.Resources.MergedDictionaries.Remove(previous);
                AppliedThemes.Remove(element);
            }

            return;
        }

        if (e.NewValue is not ElThemeDefinition theme)
        {
            if (previous is not null)
            {
                element.Resources.MergedDictionaries.Remove(previous);
                AppliedThemes.Remove(element);
            }

            return;
        }

        // 先完成解析（失败抛出时旧状态不变），再替换资源字典
        var resolved = ElThemeEngine.Resolve(theme);
        var dictionary = BuildLocalDictionary(resolved);

        if (previous is not null)
        {
            element.Resources.MergedDictionaries.Remove(previous);
        }

        element.Resources.MergedDictionaries.Add(dictionary);
        AppliedThemes.AddOrUpdate(element, dictionary);
    }

    private static ResourceDictionary BuildLocalDictionary(ElResolvedTheme resolved)
    {
        var dictionary = new ResourceDictionary();
        foreach (var (token, color) in resolved.Palette.Colors)
        {
            dictionary["ElColor" + token] = color;
            var brush = new SolidColorBrush(color);
            brush.Freeze();
            dictionary["ElBrush" + token] = brush;
        }

        foreach (var (key, value) in resolved.Tokens)
        {
            if (value is not null)
            {
                dictionary[key] = value;
            }
        }

        return dictionary;
    }
}
