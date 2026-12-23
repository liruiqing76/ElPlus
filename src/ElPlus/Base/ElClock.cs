namespace ElPlus;

/// <summary>
/// 可注入时钟。日期 / 时间类控件一律通过它读取「今天 / 现在」，不在控件内直接调用系统时间，
/// 以便测试固定时间、模拟跨年 / 闰年 / 时区场景。默认使用系统本地时间。
/// </summary>
public static class ElClock
{
    private static Func<DateTime>? _provider;

    /// <summary>当前本地时间（默认 <see cref="DateTime.Now"/>；可通过 <see cref="SetProvider"/> 注入）。</summary>
    public static DateTime Now => _provider?.Invoke() ?? DateTime.Now;

    /// <summary>当前日期（时间部分为 00:00:00）。</summary>
    public static DateTime Today => Now.Date;

    /// <summary>设置当前时间提供器；传 null 恢复系统时钟。仅供测试或模拟场景使用。</summary>
    /// <param name="provider">返回当前本地时间的委托；null 表示恢复系统时钟。</param>
    public static void SetProvider(Func<DateTime>? provider) => _provider = provider;
}
