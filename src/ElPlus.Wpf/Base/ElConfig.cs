namespace ElPlus;

/// <summary>
/// 全局配置入口（库级默认值）。局部覆盖用附加属性（如 <see cref="ElSizeScope"/>）。
/// 后续的 locale、浮层起始层级等全局开关也统一挂在这里，避免散落的静态字段。
/// </summary>
public static class ElConfig
{
    private static ElSize _defaultSize = ElSize.Default;

    /// <summary>
    /// 全局默认控件尺寸：整棵树都没有通过 <see cref="ElSizeScope.SizeProperty"/> 指定尺寸时使用，默认 <see cref="ElSize.Default"/>。
    /// 修改后会同步到当前所有已打开窗口的根作用域（不覆盖用户显式设置在窗口上的尺寸），新窗口在加载时应用。
    /// </summary>
    public static ElSize DefaultSize
    {
        get => _defaultSize;
        set
        {
            if (_defaultSize == value)
            {
                return;
            }

            _defaultSize = value;
            ElSizeScope.OnGlobalDefaultChanged();
            Changed?.Invoke(null, EventArgs.Empty);
        }
    }

    private static ElLocale? _defaultLocale;

    /// <summary>
    /// 全局默认语言包：未通过 <see cref="ElConfigScope.LocaleProperty"/> 指定局部语言时使用，默认 null（等同 <see cref="ElLocale.ZhCN"/>）。
    /// 修改后触发 <see cref="ElLocale.Changed"/> 与 <see cref="Changed"/>。
    /// </summary>
    public static ElLocale? DefaultLocale
    {
        get => _defaultLocale;
        set
        {
            if (ReferenceEquals(_defaultLocale, value))
            {
                return;
            }

            _defaultLocale = value;
            ElLocale.NotifyChanged();
            Changed?.Invoke(null, EventArgs.Empty);
        }
    }

    /// <summary>全局配置发生变化后触发（UI 线程）。</summary>
    public static event EventHandler? Changed;
}
