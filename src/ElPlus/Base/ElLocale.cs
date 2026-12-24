using System.Globalization;
using System.Windows;

namespace ElPlus;

/// <summary>
/// 内置文案语言包。库内所有默认文案（空态、加载、分页、日期面板、上传、消息框等）都从这里读取，
/// 控件显式设置的 <c>EmptyText</c> / <c>Content</c> / <c>Placeholder</c> 等属性优先级更高。
/// <para>
/// 使用方式：启动时设置 <c>ElConfig.DefaultLocale = ElLocale.EnUS</c> 切换全局语言，
/// 或在局部子树用 <c>el:ElConfigScope.Locale="en-US"</c>（需要传入 <see cref="EnUS"/> 实例）覆盖。
/// </para>
/// </summary>
public sealed class ElLocale
{
    private static readonly IReadOnlyDictionary<string, string> ZhValues = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        ["el.common.empty"] = "暂无数据",
        ["el.common.noData"] = "无数据",
        ["el.common.loading"] = "加载中",
        ["el.common.loadingEllipsis"] = "加载中…",
        ["el.common.confirm"] = "确定",
        ["el.common.cancel"] = "取消",
        ["el.common.reset"] = "重置",
        ["el.common.clear"] = "清空",
        ["el.common.today"] = "今天",
        ["el.common.now"] = "此刻",
        ["el.common.preview"] = "预览",
        ["el.pagination.total"] = "共 {0} 条",
        ["el.pagination.goto"] = "前往",
        ["el.pagination.page"] = "页",
        ["el.datepicker.week"] = "{0} 年 第 {1} 周",
        ["el.datepicker.weekdays"] = "日,一,二,三,四,五,六",
        ["el.datepicker.time"] = "时间",
        ["el.datepicker.start"] = "开始",
        ["el.datepicker.end"] = "结束",
        ["el.calendar.year"] = "{0} 年",
        ["el.calendar.yearMonth"] = "{0} 年 {1} 月",
        ["el.messagebox.inputError"] = "输入的数据不合法!",
        ["el.upload.drag"] = "将文件拖到此处，或",
        ["el.upload.click"] = "点击上传",
        ["el.upload.noTransport"] = "未配置上传传输器",
        ["el.upload.allFiles"] = "所有文件|*.*",
        ["el.upload.allowedFiles"] = "允许的文件",
        ["el.table.filterReset"] = "重置",
        ["el.table.filterConfirm"] = "确定",
        ["el.input.minLength"] = "{0}长度不能少于 {1} 个字符",
        ["el.tabs.newTab"] = "新标签",
        ["el.colorpicker.eyedropper"] = "吸管取色",
    };

    private static readonly IReadOnlyDictionary<string, string> EnValues = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        ["el.common.empty"] = "No Data",
        ["el.common.noData"] = "No data",
        ["el.common.loading"] = "Loading",
        ["el.common.loadingEllipsis"] = "Loading…",
        ["el.common.confirm"] = "OK",
        ["el.common.cancel"] = "Cancel",
        ["el.common.reset"] = "Reset",
        ["el.common.clear"] = "Clear",
        ["el.common.today"] = "Today",
        ["el.common.now"] = "Now",
        ["el.common.preview"] = "Preview",
        ["el.pagination.total"] = "Total {0}",
        ["el.pagination.goto"] = "Go to",
        ["el.pagination.page"] = "page",
        ["el.datepicker.week"] = "Week {1} of {0}",
        ["el.datepicker.weekdays"] = "Sun,Mon,Tue,Wed,Thu,Fri,Sat",
        ["el.datepicker.time"] = "Time",
        ["el.datepicker.start"] = "Start",
        ["el.datepicker.end"] = "End",
        ["el.calendar.year"] = "{0}",
        ["el.calendar.yearMonth"] = "{1}/{0}",
        ["el.messagebox.inputError"] = "Invalid input!",
        ["el.upload.drag"] = "Drop files here, or",
        ["el.upload.click"] = "Click to upload",
        ["el.upload.noTransport"] = "No upload transport configured",
        ["el.upload.allFiles"] = "All files|*.*",
        ["el.upload.allowedFiles"] = "Allowed files",
        ["el.table.filterReset"] = "Reset",
        ["el.table.filterConfirm"] = "OK",
        ["el.input.minLength"] = "{0} must be at least {1} characters",
        ["el.tabs.newTab"] = "New Tab",
        ["el.colorpicker.eyedropper"] = "Pick color",
    };

    private readonly IReadOnlyDictionary<string, string> _values;

    /// <summary>创建语言包。</summary>
    /// <param name="name">语言标识（如 <c>zh-CN</c>、<c>en-US</c>）。</param>
    /// <param name="values">文案键值表；缺失的键会回落到 <see cref="ZhCN"/>。</param>
    /// <exception cref="ArgumentException"><paramref name="name"/> 为空。</exception>
    public ElLocale(string name, IReadOnlyDictionary<string, string> values)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("语言标识不能为空。", nameof(name));
        }

        ArgumentNullException.ThrowIfNull(values);
        Name = name.Trim();
        _values = new Dictionary<string, string>(values, StringComparer.Ordinal);
    }

    /// <summary>简体中文语言包（默认）。</summary>
    public static ElLocale ZhCN { get; } = new("zh-CN", ZhValues);

    /// <summary>英文语言包。</summary>
    public static ElLocale EnUS { get; } = new("en-US", EnValues);

    /// <summary>全局默认语言（来自 <see cref="ElConfig.DefaultLocale"/>，未设置时为 <see cref="ZhCN"/>）。</summary>
    public static ElLocale Current => ElConfig.DefaultLocale ?? ZhCN;

    /// <summary>语言或作用域语言发生变化后触发（UI 线程）。</summary>
    public static event EventHandler? Changed;

    /// <summary>语言包标识（如 <c>zh-CN</c>）。</summary>
    public string Name { get; }

    /// <summary>按语言标识查找内置语言包（zh / en 前缀匹配，未知标识返回 null）。</summary>
    public static ElLocale? FromName(string? name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return null;
        }

        if (name.StartsWith("en", StringComparison.OrdinalIgnoreCase))
        {
            return EnUS;
        }

        if (name.StartsWith("zh", StringComparison.OrdinalIgnoreCase))
        {
            return ZhCN;
        }

        return null;
    }

    /// <summary>取当前元素生效的语言包：优先本元素 / 祖先的 <see cref="ElConfigScope.LocaleProperty"/>，否则 <see cref="Current"/>。</summary>
    /// <param name="element">目标元素，可为 null。</param>
    public static ElLocale For(DependencyObject? element) =>
        element is null ? Current : ElConfigScope.GetEffectiveLocale(element);

    /// <summary>按语言包派生新语言包：以当前语言包为底，追加 / 覆盖指定键。</summary>
    public ElLocale With(params (string Key, string Value)[] overrides)
    {
        ArgumentNullException.ThrowIfNull(overrides);
        var merged = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var (key, value) in ZhValues)
        {
            merged[key] = Get(key);
        }

        foreach (var (key, value) in _values)
        {
            merged[key] = value;
        }

        foreach (var (key, value) in overrides)
        {
            merged[key] = value;
        }

        return new ElLocale(Name, merged);
    }

    /// <summary>取指定键的文案；缺失时回落到中文内置文案，再缺失返回键本身。</summary>
    /// <param name="key">文案键，如 <c>el.common.empty</c>。</param>
    public string Get(string key)
    {
        if (_values.TryGetValue(key, out var value))
        {
            return value;
        }

        if (ZhValues.TryGetValue(key, out var fallback))
        {
            return fallback;
        }

        return key;
    }

    /// <summary>取指定键并按 <see cref="CultureInfo.InvariantCulture"/> 格式化。</summary>
    /// <param name="key">文案键。</param>
    /// <param name="args">格式化参数。</param>
    public string Format(string key, params object?[] args) =>
        string.Format(CultureInfo.InvariantCulture, Get(key), args);

    /// <summary>空态文案，默认「暂无数据」。</summary>
    public string EmptyText => Get("el.common.empty");

    /// <summary>无数据文案，默认「无数据」。</summary>
    public string NoDataText => Get("el.common.noData");

    /// <summary>加载中文案，默认「加载中」。</summary>
    public string LoadingText => Get("el.common.loading");

    /// <summary>加载中（带省略号）文案，默认「加载中…」。</summary>
    public string LoadingEllipsisText => Get("el.common.loadingEllipsis");

    /// <summary>确认按钮文案，默认「确定」。</summary>
    public string ConfirmText => Get("el.common.confirm");

    /// <summary>取消按钮文案，默认「取消」。</summary>
    public string CancelText => Get("el.common.cancel");

    /// <summary>重置文案，默认「重置」。</summary>
    public string ResetText => Get("el.common.reset");

    /// <summary>清空文案，默认「清空」。</summary>
    public string ClearText => Get("el.common.clear");

    /// <summary>今天文案，默认「今天」。</summary>
    public string TodayText => Get("el.common.today");

    /// <summary>此刻文案，默认「此刻」。</summary>
    public string NowText => Get("el.common.now");

    /// <summary>预览文案，默认「预览」。</summary>
    public string PreviewText => Get("el.common.preview");

    /// <summary>分页总数文案，默认「共 {0} 条」。</summary>
    public string PaginationTotal(int total) => Format("el.pagination.total", total);

    /// <summary>分页跳转前缀，默认「前往」。</summary>
    public string PaginationGoto => Get("el.pagination.goto");

    /// <summary>分页跳转后缀，默认「页」。</summary>
    public string PaginationPage => Get("el.pagination.page");

    /// <summary>周选择显示文案，默认「{0} 年 第 {1} 周」。</summary>
    public string DateWeek(int isoYear, int week) => Format("el.datepicker.week", isoYear, week);

    /// <summary>星期表头（周日起 7 项）。</summary>
    public string[] WeekDayNames => Get("el.datepicker.weekdays").Split(',');

    /// <summary>日期面板时间标签，默认「时间」。</summary>
    public string DateTimeLabel => Get("el.datepicker.time");

    /// <summary>日期面板范围开始标签，默认「开始」。</summary>
    public string DateStartLabel => Get("el.datepicker.start");

    /// <summary>日期面板范围结束标签，默认「结束」。</summary>
    public string DateEndLabel => Get("el.datepicker.end");

    /// <summary>日历年份标题，默认「{0} 年」。</summary>
    public string CalendarYear(int year) => Format("el.calendar.year", year);

    /// <summary>日历年月标题，默认「{0} 年 {1} 月」。</summary>
    public string CalendarYearMonth(int year, int month) => Format("el.calendar.yearMonth", year, month);

    /// <summary>消息框输入校验失败提示，默认「输入的数据不合法!」。</summary>
    public string MessageBoxInputError => Get("el.messagebox.inputError");

    /// <summary>上传拖拽区提示，默认「将文件拖到此处，或」。</summary>
    public string UploadDragText => Get("el.upload.drag");

    /// <summary>上传按钮文案，默认「点击上传」。</summary>
    public string UploadClickText => Get("el.upload.click");

    /// <summary>上传未配置传输器的错误文案。</summary>
    public string UploadNoTransport => Get("el.upload.noTransport");

    /// <summary>上传文件选择框默认过滤条件。</summary>
    public string UploadAllFilesFilter => Get("el.upload.allFiles");

    /// <summary>表格表头筛选重置按钮文案。</summary>
    public string TableFilterReset => Get("el.table.filterReset");

    /// <summary>表格表头筛选确认按钮文案。</summary>
    public string TableFilterConfirm => Get("el.table.filterConfirm");

    /// <summary>输入框最小长度校验文案。</summary>
    public string InputMinLength(string label, int minLength) => Format("el.input.minLength", label, minLength);

    /// <summary>标签页新增按钮默认标题。</summary>
    public string TabsNewTab => Get("el.tabs.newTab");

    /// <summary>取色器吸管按钮文案。</summary>
    public string ColorPickerEyedropper => Get("el.colorpicker.eyedropper");

    /// <summary>通知语言变化（由 <see cref="ElConfig.DefaultLocale"/> 与 <see cref="ElConfigScope"/> 调用）。</summary>
    internal static void NotifyChanged() => Changed?.Invoke(null, EventArgs.Empty);

    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<DependencyObject, Dictionary<DependencyProperty, object?>> LocalizedDefaults = new();

    /// <summary>
    /// 把控件文本属性的默认值替换为当前语言包文案：仅当属性仍为默认值（或上次由本方法写入）时才替换，
    /// 用户显式设置过的值不会被覆盖。
    /// </summary>
    internal static void ApplyDefaultText(DependencyObject owner, DependencyProperty property, string key)
    {
        var map = LocalizedDefaults.GetOrCreateValue(owner);
        var current = owner.GetValue(property);
        var defaultValue = property.GetMetadata(owner.GetType()).DefaultValue;
        var hasPrevious = map.TryGetValue(property, out var previous);
        if (!Equals(current, defaultValue) && !(hasPrevious && Equals(current, previous)))
        {
            return;
        }

        var next = For(owner).Get(key);
        map[property] = next;
        if (!Equals(current, next))
        {
            owner.SetCurrentValue(property, next);
        }
    }

    /// <summary>读取文本属性：仍为默认值（或上次本地化写入的值）时返回当前语言包文案，否则返回用户显式设置的值。</summary>
    internal static string ReadDefaultText(DependencyObject owner, DependencyProperty property, string key)
    {
        var current = (string?)owner.GetValue(property) ?? string.Empty;
        var defaultValue = property.GetMetadata(owner.GetType()).DefaultValue as string;
        var isDefault = current == defaultValue
            || (LocalizedDefaults.TryGetValue(owner, out var map)
                && map.TryGetValue(property, out var previous)
                && Equals(previous, current));
        return isDefault ? For(owner).Get(key) : current;
    }
}
