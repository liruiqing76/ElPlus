using System.Globalization;

namespace ElPlus.WinForms;

/// <summary>
/// WinForms 内置文案语言包：与 WPF 的 <c>ElLocale</c> 共用 <see cref="ElLocaleData"/> 的 8 套文案数据，
/// 保证两端默认文案一致。控件内置文案（占位、空态、分页、日期面板、上传、消息框等）都从这里读取；
/// 控件显式设置的 <c>Placeholder</c> / <c>EmptyText</c> / <c>Text</c> 等属性优先级更高。
/// <para>使用方式：启动时调用 <see cref="Apply(string)"/>（如 <c>ElWinLocale.Apply("en-US")</c>）切换全局语言。</para>
/// </summary>
public sealed class ElWinLocale
{
    private readonly IReadOnlyDictionary<string, string> _values;

    /// <summary>创建语言包。</summary>
    /// <param name="name">语言标识（如 <c>zh-CN</c>、<c>en-US</c>）。</param>
    /// <param name="values">文案键值表；缺失的键会回落到简体中文。</param>
    /// <exception cref="ArgumentException"><paramref name="name"/> 为空。</exception>
    /// <exception cref="ArgumentNullException"><paramref name="values"/> 为 null。</exception>
    public ElWinLocale(string name, IReadOnlyDictionary<string, string> values)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("语言标识不能为空。", nameof(name));
        }

        ElGuard.ThrowIfNull(values);
        Name = name!.Trim();
        var copy = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var pair in values)
        {
            copy[pair.Key] = pair.Value;
        }

        _values = copy;
    }

    /// <summary>简体中文语言包（默认）。</summary>
    public static ElWinLocale ZhCN { get; } = new("zh-CN", ElLocaleData.ZhCN);

    /// <summary>英文语言包。</summary>
    public static ElWinLocale EnUS { get; } = new("en-US", ElLocaleData.EnUS);

    /// <summary>繁体中文语言包。</summary>
    public static ElWinLocale ZhTW { get; } = new("zh-TW", ElLocaleData.ZhTW);

    /// <summary>日文语言包。</summary>
    public static ElWinLocale JaJP { get; } = new("ja-JP", ElLocaleData.JaJP);

    /// <summary>韩文语言包。</summary>
    public static ElWinLocale KoKR { get; } = new("ko-KR", ElLocaleData.KoKR);

    /// <summary>法文语言包。</summary>
    public static ElWinLocale FrFR { get; } = new("fr-FR", ElLocaleData.FrFR);

    /// <summary>德文语言包。</summary>
    public static ElWinLocale DeDE { get; } = new("de-DE", ElLocaleData.DeDE);

    /// <summary>西班牙文语言包。</summary>
    public static ElWinLocale EsES { get; } = new("es-ES", ElLocaleData.EsES);

    private static ElWinLocale _current = ZhCN;

    /// <summary>当前生效的语言包，默认 <see cref="ZhCN"/>。</summary>
    public static ElWinLocale Current => _current;

    /// <summary>语言切换后触发（UI 线程），所有已创建的控件会自动重绘。</summary>
    public static event EventHandler? Changed;

    /// <summary>切换全局语言包。</summary>
    /// <param name="locale">目标语言包。</param>
    /// <exception cref="ArgumentNullException"><paramref name="locale"/> 为 null。</exception>
    public static void Apply(ElWinLocale locale)
    {
        ElGuard.ThrowIfNull(locale);
        if (ReferenceEquals(_current, locale))
        {
            return;
        }

        _current = locale;
        Changed?.Invoke(null, EventArgs.Empty);
    }

    /// <summary>按语言标识切换全局语言包（未知标识回落到简体中文）。</summary>
    /// <param name="name">语言标识，如 <c>en-US</c>。</param>
    public static void Apply(string? name) => Apply(FromName(name) ?? ZhCN);

    /// <summary>恢复简体中文。</summary>
    public static void Reset() => Apply(ZhCN);

    /// <summary>按语言标识查找内置语言包（大小写不敏感的前缀匹配，未知标识返回 null）。</summary>
    /// <param name="name">语言标识，如 <c>zh-TW</c>。</param>
    public static ElWinLocale? FromName(string? name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return null;
        }

        var normalized = name!.Trim();
        if (normalized.StartsWith("zh", StringComparison.OrdinalIgnoreCase))
        {
            return normalized.IndexOf("TW", StringComparison.OrdinalIgnoreCase) >= 0
                || normalized.IndexOf("HK", StringComparison.OrdinalIgnoreCase) >= 0
                || normalized.IndexOf("Hant", StringComparison.OrdinalIgnoreCase) >= 0
                ? ZhTW
                : ZhCN;
        }

        if (normalized.StartsWith("en", StringComparison.OrdinalIgnoreCase))
        {
            return EnUS;
        }

        if (normalized.StartsWith("ja", StringComparison.OrdinalIgnoreCase))
        {
            return JaJP;
        }

        if (normalized.StartsWith("ko", StringComparison.OrdinalIgnoreCase))
        {
            return KoKR;
        }

        if (normalized.StartsWith("fr", StringComparison.OrdinalIgnoreCase))
        {
            return FrFR;
        }

        if (normalized.StartsWith("de", StringComparison.OrdinalIgnoreCase))
        {
            return DeDE;
        }

        if (normalized.StartsWith("es", StringComparison.OrdinalIgnoreCase))
        {
            return EsES;
        }

        return null;
    }

    /// <summary>语言包标识（如 <c>zh-CN</c>）。</summary>
    public string Name { get; }

    /// <summary>按语言包派生新语言包：以当前语言包为底，追加 / 覆盖指定键。</summary>
    /// <param name="overrides">要覆盖的键值对。</param>
    public ElWinLocale With(params (string Key, string Value)[] overrides)
    {
        ElGuard.ThrowIfNull(overrides);
        var merged = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var (key, _) in ElLocaleData.ZhCN)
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

        return new ElWinLocale(Name, merged);
    }

    /// <summary>取指定键的文案；缺失时回落到中文内置文案，再缺失返回键本身。</summary>
    /// <param name="key">文案键，如 <c>el.common.empty</c>。</param>
    public string Get(string key)
    {
        if (_values.TryGetValue(key, out var value))
        {
            return value;
        }

        return ElLocaleData.ZhCN.TryGetValue(key, out var fallback) ? fallback : key;
    }

    /// <summary>取指定键并按 <see cref="CultureInfo.InvariantCulture"/> 格式化。</summary>
    /// <param name="key">文案键。</param>
    /// <param name="args">格式化参数。</param>
    public string Format(string key, params object?[] args) =>
        string.Format(CultureInfo.InvariantCulture, Get(key), args);

    /// <summary>空态文案（“暂无数据”）。</summary>
    public string EmptyText => Get("el.common.empty");

    /// <summary>无选项文案（“无数据”）。</summary>
    public string NoDataText => Get("el.common.noData");

    /// <summary>筛选无结果文案（“无匹配数据”）。</summary>
    public string NoMatchText => Get("el.common.noMatch");

    /// <summary>无内容文案（“暂无内容”）。</summary>
    public string NoContentText => Get("el.common.noContent");

    /// <summary>加载中文案（“加载中”）。</summary>
    public string LoadingText => Get("el.common.loading");

    /// <summary>加载中文案（带省略号）。</summary>
    public string LoadingEllipsisText => Get("el.common.loadingEllipsis");

    /// <summary>“更多”文案。</summary>
    public string MoreText => Get("el.common.more");

    /// <summary>搜索框占位文案。</summary>
    public string SearchPlaceholderText => Get("el.common.searchPlaceholder");

    /// <summary>确定按钮文案。</summary>
    public string ConfirmText => Get("el.common.confirm");

    /// <summary>取消按钮文案。</summary>
    public string CancelText => Get("el.common.cancel");

    /// <summary>重置按钮文案。</summary>
    public string ResetText => Get("el.common.reset");

    /// <summary>清空按钮文案。</summary>
    public string ClearText => Get("el.common.clear");

    /// <summary>今天按钮文案。</summary>
    public string TodayText => Get("el.common.today");

    /// <summary>此刻按钮文案。</summary>
    public string NowText => Get("el.common.now");

    /// <summary>预览文案。</summary>
    public string PreviewText => Get("el.common.preview");

    /// <summary>选择框占位文案（“请选择”）。</summary>
    public string SelectPlaceholderText => Get("el.select.placeholder");

    /// <summary>消息框提示标题。</summary>
    public string AlertTitleText => Get("el.messagebox.alertTitle");

    /// <summary>消息框确认标题。</summary>
    public string ConfirmTitleText => Get("el.messagebox.confirmTitle");

    /// <summary>消息框输入标题。</summary>
    public string PromptTitleText => Get("el.messagebox.promptTitle");

    /// <summary>气泡确认文案（“确定执行此操作吗？”）。</summary>
    public string PopconfirmText => Get("el.popconfirm.confirm");

    /// <summary>上传按钮文案（“选择文件”）。</summary>
    public string UploadSelectFileText => Get("el.upload.selectFile");

    /// <summary>上传提示文案（“支持一次选择多个本地文件”）。</summary>
    public string UploadMultipleHintText => Get("el.upload.multipleHint");

    /// <summary>上传缩略图上的预览按钮短文案（中文为“预”）。</summary>
    public string UploadPreviewShortText => Get("el.upload.previewShort");

    /// <summary>上传缩略图上的重试按钮短文案（中文为“重”）。</summary>
    public string UploadRetryShortText => Get("el.upload.retryShort");

    /// <summary>拖拽释放文案（“松开鼠标以添加文件”）。</summary>
    public string UploadReleaseToAddText => Get("el.upload.releaseToAdd");

    /// <summary>拖拽区文案（“将文件拖到此处，或”）。</summary>
    public string UploadDragText => Get("el.upload.drag");

    /// <summary>点击上传文案。</summary>
    public string UploadClickText => Get("el.upload.click");

    /// <summary>文件对话框“所有文件”过滤器。</summary>
    public string UploadAllFilesFilterText => Get("el.upload.filterAll");

    /// <summary>文件对话框“允许的文件”过滤器模板（<c>{0}</c> 为扩展名模式）。</summary>
    public string UploadAllowedFilesFilterText => Get("el.upload.filterAllowed");

    /// <summary>日期占位文案（“请选择日期”）。</summary>
    public string DatePlaceholderText => Get("el.datepicker.placeholder");

    /// <summary>日期时间占位文案（“请选择日期时间”）。</summary>
    public string DateTimePlaceholderText => Get("el.datepicker.dateTimePlaceholder");

    /// <summary>时间占位文案（“请选择时间”）。</summary>
    public string TimePlaceholderText => Get("el.timepicker.placeholder");

    /// <summary>选色占位文案（“选择颜色”）。</summary>
    public string ColorSelectText => Get("el.colorpicker.select");

    /// <summary>吸管取色文案。</summary>
    public string EyedropperText => Get("el.colorpicker.eyedropper");

    /// <summary>吸管按钮短文案（“吸管”）。</summary>
    public string EyedropperShortText => Get("el.colorpicker.eyedropperShort");

    /// <summary>星期名称数组（周日开头，7 项）。</summary>
    public string[] WeekDayNames => Get("el.datepicker.weekdays").Split(',');

    /// <summary>周选择器的标题（如“2026 年 第 1 周”）。</summary>
    /// <param name="year">年份。</param>
    /// <param name="week">周序号（1-53）。</param>
    public string DateWeekText(int year, int week) => Format("el.datepicker.week", year, week);

    /// <summary>年标题（如“2026 年”）。</summary>
    /// <param name="year">年份。</param>
    public string CalendarYear(int year) => Format("el.calendar.year", year);

    /// <summary>年月标题（如“2026 年 12 月”）。</summary>
    /// <param name="year">年份。</param>
    /// <param name="month">月份（1-12）。</param>
    public string CalendarYearMonth(int year, int month) => Format("el.calendar.yearMonth", year, month);

    /// <summary>月份标签（如“12 月”）。</summary>
    /// <param name="month">月份（1-12）。</param>
    public string CalendarMonth(int month) => Format("el.calendar.month", month);

    /// <summary>分页总数文案（如“共 120 条”）。</summary>
    /// <param name="total">总条数。</param>
    public string PaginationTotal(int total) => Format("el.pagination.total", total);

    /// <summary>分页跳转文案（“前往”）。</summary>
    public string PaginationGotoText => Get("el.pagination.goto");

    /// <summary>分页页码文案（“页”）。</summary>
    public string PaginationPageText => Get("el.pagination.page");

    /// <summary>每页条数文案（如“20 条/页”）。</summary>
    /// <param name="pageSize">每页条数。</param>
    public string PaginationPageSize(int pageSize) => Format("el.pagination.pageSize", pageSize);

    /// <summary>Markdown 编辑文案。</summary>
    public string MarkdownEditText => Get("el.markdown.edit");

    /// <summary>Markdown 预览文案。</summary>
    public string MarkdownPreviewText => Get("el.markdown.preview");

    /// <summary>Markdown 分屏文案。</summary>
    public string MarkdownSplitText => Get("el.markdown.split");

    /// <summary>Markdown 粗体提示。</summary>
    public string MarkdownBoldText => Get("el.markdown.bold");

    /// <summary>Markdown 斜体提示。</summary>
    public string MarkdownItalicText => Get("el.markdown.italic");

    /// <summary>Markdown 链接提示。</summary>
    public string MarkdownLinkText => Get("el.markdown.link");

    /// <summary>图片加载失败文案。</summary>
    public string ImageErrorText => Get("el.image.error");

    /// <summary>图片加载中文案。</summary>
    public string ImageLoadingText => Get("el.image.loading");

    /// <summary>富文本图片占位标记（如“[图片: 封面]”）。</summary>
    /// <param name="label">图片说明。</param>
    public string RichTextImageToken(string label) => Format("el.richText.imageToken", label);

    /// <summary>图表默认系列名（“系列”）。</summary>
    public string ChartSeriesText => Get("el.chart.series");

    /// <summary>引导上一步文案。</summary>
    public string TourPrevText => Get("el.tour.prev");

    /// <summary>引导下一步文案。</summary>
    public string TourNextText => Get("el.tour.next");

    /// <summary>引导完成文案。</summary>
    public string TourFinishText => Get("el.tour.finish");

    /// <summary>引导跳过文案。</summary>
    public string TourSkipText => Get("el.tour.skip");

    /// <summary>穿梭框左栏标题。</summary>
    public string TransferLeftTitleText => Get("el.transfer.leftTitle");

    /// <summary>穿梭框右栏标题。</summary>
    public string TransferRightTitleText => Get("el.transfer.rightTitle");

    /// <summary>穿梭框筛选占位文案。</summary>
    public string TransferFilterPlaceholderText => Get("el.transfer.filterPlaceholder");

    /// <summary>标签页新建标签文案。</summary>
    public string NewTabText => Get("el.tabs.newTab");

    /// <summary>标签输入框占位文案。</summary>
    public string InputTagPlaceholderText => Get("el.inputTag.placeholder");

    /// <summary>富文本占位文案。</summary>
    public string RichTextPlaceholderText => Get("el.richText.placeholder");

    /// <summary>上传超限文案。</summary>
    /// <param name="max">最大大小文本。</param>
    public string UploadExceedText(string max) => Format("el.upload.exceed", max);

    /// <summary>上传类型不合法文案。</summary>
    public string UploadTypeInvalidText => Get("el.upload.typeInvalid");

    /// <summary>上传失败文案。</summary>
    public string UploadFailedText => Get("el.upload.failed");

    /// <summary>上传被取消文案。</summary>
    public string UploadCancelledText => Get("el.upload.cancelled");

    /// <summary>未配置上传传输器文案。</summary>
    public string UploadNoTransportText => Get("el.upload.noTransport");

    /// <summary>表单必填文案（<c>{0}</c> 为字段名）。</summary>
    /// <param name="label">字段名。</param>
    public string FormRequiredText(string label) => Format("el.form.required", label);

    /// <summary>表单长度不合法文案。</summary>
    /// <param name="label">字段名。</param>
    public string FormLengthText(string label) => Format("el.form.len", label);

    /// <summary>表单最小长度文案。</summary>
    /// <param name="label">字段名。</param>
    /// <param name="min">最小长度。</param>
    public string FormMinLengthText(string label, int min) => Format("el.form.minLen", label, min);

    /// <summary>表单最大长度文案。</summary>
    /// <param name="label">字段名。</param>
    /// <param name="max">最大长度。</param>
    public string FormMaxLengthText(string label, int max) => Format("el.form.maxLen", label, max);

    /// <summary>表单格式不合法文案。</summary>
    /// <param name="label">字段名。</param>
    public string FormPatternText(string label) => Format("el.form.pattern", label);

    /// <summary>表单必须为数字文案。</summary>
    /// <param name="label">字段名。</param>
    public string FormNumberText(string label) => Format("el.form.number", label);

    /// <summary>表单最小值文案。</summary>
    /// <param name="label">字段名。</param>
    /// <param name="min">最小值。</param>
    public string FormMinText(string label, object? min) => Format("el.form.min", label, min);

    /// <summary>表单最大值文案。</summary>
    /// <param name="label">字段名。</param>
    /// <param name="max">最大值。</param>
    public string FormMaxText(string label, object? max) => Format("el.form.max", label, max);
}
