using System.Windows;

namespace ElPlus.DiaryDemo;

/// <summary>应用 ElPlus 主题并叠加日记本自己的主色与紧凑日历令牌覆盖。</summary>
internal static class DiaryTheme
{
    /// <summary>在指定 Application 上装载主题与日记本令牌覆盖（幂等）。</summary>
    public static void Apply(Application application)
    {
        ArgumentNullException.ThrowIfNull(application);
        ElTheme.Apply(application);
        ElTheme.SetPrimaryColor(ElPalette.FromHex("#2E7DD1"));
        ConfigureDiaryTokens();
    }

    private static void ConfigureDiaryTokens()
    {
        ElTheme.SetToken("ElCalendarCellHeight", 26d);
        ElTheme.SetToken("ElCalendarCellMargin", new Thickness(1));
        ElTheme.SetToken("ElCalendarHeaderHeight", 28d);
        ElTheme.SetToken("ElCalendarHeaderPadding", new Thickness(0, 0, 0, 4));
        ElTheme.SetToken("ElCalendarPadding", new Thickness(8, 6, 8, 8));
        ElTheme.SetToken("ElCalendarWeekHeight", 24d);
        ElTheme.SetToken("ElCalendarCellFontSize", 12d);
        ElTheme.SetToken("ElCalendarWeekFontSize", 11d);
        ElTheme.SetToken("ElCalendarTitleFontSize", 15d);
        ElTheme.SetToken("ElCalendarIconSize", 12d);
        ElTheme.SetToken("ElCalendarNavButtonSize", 22d);
        ElTheme.SetToken("ElCalendarTodayPadding", new Thickness(6, 2, 6, 2));
    }
}
