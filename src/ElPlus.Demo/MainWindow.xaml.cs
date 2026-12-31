using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using ElPlus.Demo.Pages;
using ElPlus.Icons;

namespace ElPlus.Demo;

public partial class MainWindow : Window
{
    private readonly Dictionary<string, (UserControl Page, string Title, string Subtitle)> _pages = new();
    private bool _syncingTheme;
    private bool _syncingNav;
    private OverlayPage? _overlayPage;
    private SelectPage? _selectPage;
    private FeedbackPage? _feedbackPage;
    private DateTimePage? _dateTimePage;
    private AdvancedPage? _advancedPage;
    private TablePage? _tablePage;
    private TreePage? _treePage;
    private NavigationPage? _navigationPage;
    private ModernPage? _modernPage;
    private ChartPage? _chartPage;

    public MainWindow()
    {
        InitializeComponent();
        SourceInitialized += (_, _) => ApplyTitleBarTheme();
        Loaded += (_, _) =>
        {
            Navigate("overview");
            SyncThemeRadios();
        };
        ElTheme.Changed += OnThemeChanged;
        Closed += (_, _) => ElTheme.Changed -= OnThemeChanged;
    }

    /// <summary>切换到指定页面（overview / theme / overlay / icons）。</summary>
    public void Navigate(string key)
    {
        if (!_pages.TryGetValue(key, out var entry))
        {
            UserControl page;
            switch (key)
            {
                case "theme":
                    page = new ThemePage();
                    entry = (page, "主题", "主题包 / 明暗 / 主色 / 组件令牌 · 运行时切换");
                    break;
                case "overlay":
                    page = _overlayPage = new OverlayPage();
                    entry = (page, "浮层", "OverlayManager · 12 向定位 · 翻转 · 模态遮罩");
                    break;
                case "icons":
                    page = new IconPage();
                    entry = (page, "图标", $"{ElIcons.Names.Count} 个 Element Plus 官方图标 · SVG 构建期转 Geometry");
                    break;
                case "components":
                    page = new ComponentPage();
                    entry = (page, "组件", "ElButton · 类型 / 朴素 / 圆角 / 圆形 / 加载 / 图标 / 禁用 / 三档尺寸");
                    break;
                case "tag":
                    page = new TagPage();
                    entry = (page, "组件", "ElTag · 类型 / 主题效果 / 可关闭 / 胶囊 / 高亮边框 / 三档尺寸");
                    break;
                case "new":
                    page = new NewComponentsPage();
                    entry = (page, "新增组件", "ElKbd / ElNoticeBar / ElPinBox · 键帽 / 公告条 / 分格验证码");
                    break;
                case "link":
                    page = new LinkPage();
                    entry = (page, "组件", "ElLink · 类型 / 下划线 / 图标 / 禁用 / Href 导航 / 三档字号");
                    break;
                case "typography":
                    page = new TypographyPage();
                    entry = (page, "组件", "ElText / ElTitle / ElParagraph · 语义色 / 强调 / 六档标题 / 三档字号");
                    break;
                case "layout":
                    page = new LayoutPage();
                    entry = (page, "组件", "ElSpace / ElDivider · 方向 / 换行 / 对齐 / 三档间距 / 文字位置");
                    break;
                case "badge-avatar":
                    page = new BadgeAvatarPage();
                    entry = (page, "组件", "ElBadge / ElAvatar · 值 / 上限 / 小圆点 / 配色 · 形状 / 三档尺寸 / 图标");
                    break;
                case "card-alert":
                    page = new CardAlertPage();
                    entry = (page, "组件", "ElCard / ElAlert · 头部 / 阴影策略 / 类型 / 效果 / 可关闭 / 居中");
                    break;
                case "empty-result":
                    page = new EmptyResultPage();
                    entry = (page, "组件", "ElEmpty / ElResult · 内置空状态 / 操作区 · 四种结果图标");
                    break;
                case "progress":
                    page = new ProgressPage();
                    entry = (page, "组件", "ElProgress · 直线 / 圆环 / 仪表盘 / TextInside / 状态色 / 自定义文字");
                    break;
                case "skeleton":
                    page = new SkeletonPage();
                    entry = (page, "组件", "ElSkeleton / ElSkeletonItem · 占位形态 / Animated / 自定义 SkeletonContent");
                    break;
                case "segmented":
                    page = new SegmentedPage();
                    entry = (page, "组件", "ElSegmented · 三档尺寸 / 禁用 / Block / Direction=Vertical / SelectionChanged");
                    break;
                case "composite":
                    page = new CompositePage();
                    entry = (page, "组合样例", "ElCard + ElSegmented + ElAlert + ElDivider + ElSpace + ElButton · 表单卡片与按钮组");
                    break;
                case "form":
                    page = new FormPage();
                    entry = (page, "表单", "ElForm / ElFormItem · 规则 / 触发时机 / Model 路径 / 异步校验 / 登录与注册");
                    break;
                case "input":
                    page = new InputPage();
                    entry = (page, "输入", "ElInput / ElInputNumber · 文本 / 密码 / 文本域 / 清除 / 字数统计 / 步进与精度");
                    break;
                case "choice":
                    page = new ChoicePage();
                    entry = (page, "选择", "ElRadio / ElCheckbox / ElSwitch · 单选 / 多选 / 半选 / 按钮样式 / 开关");
                    break;
                case "select":
                    page = _selectPage = new SelectPage();
                    entry = (page, "选择", "ElSelect · OverlayManager 下拉 / 多选 / 搜索 / 远程 / 分组 / 自定义模板 / 虚拟化");
                    break;
                case "slider-rate":
                    page = new SliderRatePage();
                    entry = (page, "输入", "ElSlider / ElRate · 拖动与键盘 / 半星 / 分数 / 三档尺寸");
                    break;
                case "feedback":
                    page = _feedbackPage = new FeedbackPage();
                    entry = (page, "反馈", "ElTooltip / Popover / Dropdown / Dialog / Drawer / MessageBox / Message / Notification / Loading");
                    break;
                case "datetime":
                    page = _dateTimePage = new DateTimePage();
                    entry = (page, "日期与时间", "ElDatePicker / ElTimePicker / ElTimeSelect / ElCalendar · 面板引擎 / 范围 / 禁用 / 快捷 / 键盘");
                    break;
                case "advanced":
                    page = _advancedPage = new AdvancedPage();
                    entry = (page, "高级录入", "ElCascader / ElTreeSelect / ElAutoComplete / ElUpload / ElTransfer / ElColorPicker");
                    break;
                case "table":
                    page = _tablePage = new TablePage();
                    entry = (page, "表格", "ElTable / ElPagination / ElDescriptions / ElTimeline / ElStatistic / ElCollapse / ElImage");
                    break;
                case "tree":
                    page = _treePage = new TreePage();
                    entry = (page, "树", "ElTree · 展开 / 勾选半选 / 懒加载 / 过滤 / 选中 / 虚拟化");
                    break;
                case "navigation":
                    page = _navigationPage = new NavigationPage();
                    entry = (page, "导航", "ElTabs / ElBreadcrumb / ElSteps / ElMenu / ElCarousel / ElAffix / ElBacktop");
                    break;
                case "admin":
                    page = new AdminPage();
                    entry = (page, "样例", "后台管理样例 · 登录表单 / 数据表格 / 筛选 / 分页 / 弹窗 / 主题与语言切换");
                    break;
                case "extras":
                    page = new ExtrasPage();
                    entry = (page, "补齐组件", "ElPopconfirm / ElButtonGroup / ElInputTag / ElMention / ElSplitter / ElAnchor / ElWatermark / ElTour / ElInfiniteScroll");
                    break;
                case "client":
                    page = new ClientPage();
                    entry = (page, "客户端", "ElSearchBox / ElPathPicker / ElListBox / ElToolBar / ElStatusBar / ElSidePanel / ElCommandPalette / ElNotificationCenter / ElWizard / ElImageCropper");
                    break;
                case "chart":
                    page = _chartPage = new ChartPage();
                    entry = (page, "图表", "ElChart / ElPieChart / ElRadarChart · 柱 / 折线 / 面积 / 散点 / 堆叠 / 饼 / 环 / 雷达 / 工业小件");
                    break;
                case "docs":
                    page = new DocsPage();
                    entry = (page, "文档", "API 表 / 可复制代码 / Vue → ElPlus 对照");
                    break;
                case "modern":
                    page = _modernPage = new ModernPage();
                    entry = (page, "现代", "布局容器 / 24 栅格 / Scrollbar / TableV2 / TreeV2 / SelectV2 / Affix / Rate / Segmented / RichText / Markdown");
                    break;
                case "native":
                    page = new NativePage();
                    entry = (page, "WPF 原生", "ElWindow / ElSystemMessage / ElSystemNotification · 独立于 OverlayManager 的 WPF / Windows 原生能力");
                    break;
                case "ai":
                    page = new AiPage();
                    entry = (page, "AI 场景", "ElPromptComposer / ElReasoningTrace · 多行提示词 / 附件 / 流式停止 / 推理轨迹");
                    break;
                case "ai-m2":
                    page = new AiM2Page();
                    entry = (page, "AI 场景", "ElChatStream / ElToolCallCard / ElDiffView / ElCitationList · 流式消息 / 工具调用 / 差异审核 / 引用来源");
                    break;
                case "ai-m3":
                    page = new AiM3Page();
                    entry = (page, "AI 场景", "产物 / 计划 / 用量 / 模型 / 建议 / 内联操作 · 6 个 M3 AI 场景控件");
                    break;
                case "ai-m4":
                    page = new AiM4Page();
                    entry = (page, "AI 场景", "人工审批 / 终端输出 / Agent 协作树 / 流式 Markdown · Agent 工作台闭环");
                    break;
                default:
                    page = new OverviewPage();
                    entry = (page, "概览", "设计令牌：颜色 / 字体 / 圆角 / 阴影 / 间距");
                    break;
            }

            _pages[key] = entry;
        }

        PageHost.Content = entry.Page;
        PageTitleText.Text = entry.Title;
        PageSubtitleText.Text = entry.Subtitle;

        _syncingNav = true;
        foreach (var radio in NavPanel.Children.OfType<RadioButton>())
        {
            radio.IsChecked = Equals(radio.Tag, key);
        }

        _syncingNav = false;
    }

    /// <summary>切换主题并同步顶栏分段开关（供截图脚本与外部调用）。</summary>
    public void SetTheme(ElThemeMode mode)
    {
        _syncingTheme = true;
        LightRadio.IsChecked = mode == ElThemeMode.Light;
        DarkRadio.IsChecked = mode == ElThemeMode.Dark;
        _syncingTheme = false;
        ElTheme.SetMode(mode);
    }

    public OverlayPage? OverlayPage => _overlayPage;

    /// <summary>当前缓存的 ElSelect 演示页（供截图脚本展开下拉面板）。</summary>
    public SelectPage? SelectPage => _selectPage;

    /// <summary>当前缓存的 M3 反馈演示页（供截图脚本切换浮层状态）。</summary>
    public FeedbackPage? FeedbackPage => _feedbackPage;

    /// <summary>当前缓存的 M4 日期与时间演示页（供截图脚本展开下拉面板）。</summary>
    public DateTimePage? DateTimePage => _dateTimePage;

    /// <summary>当前缓存的 M4 高级录入演示页（供截图脚本展开下拉面板）。</summary>
    public AdvancedPage? AdvancedPage => _advancedPage;

    /// <summary>当前缓存的 M5 表格演示页（供截图脚本选中行）。</summary>
    public TablePage? TablePage => _tablePage;

    /// <summary>当前缓存的 M5 树演示页（供截图脚本展开 / 勾选节点）。</summary>
    public TreePage? TreePage => _treePage;

    /// <summary>当前缓存的 M5 导航演示页（供截图脚本展开菜单与切换标签）。</summary>
    public NavigationPage? NavigationPage => _navigationPage;

    /// <summary>滚动现代演示页到底部（供截图脚本捕获富文本与 Markdown 区块）。</summary>
    public void ScrollModernToEnd() => _modernPage?.ScrollToEnd();

    /// <summary>滚动到图表页的工业小件区域（供离屏截图步骤使用）。</summary>
    public void ScrollChartToIndustrial() => _chartPage?.ScrollToIndustrial();

    private void OnNavChecked(object sender, RoutedEventArgs e)
    {
        if (_syncingNav || !IsLoaded || sender is not RadioButton { Tag: string key })
        {
            return;
        }

        Navigate(key);
    }

    private void OnLightChecked(object sender, RoutedEventArgs e)
    {
        if (_syncingTheme || !IsLoaded)
        {
            return;
        }

        ElTheme.SetMode(ElThemeMode.Light);
    }

    private void OnDarkChecked(object sender, RoutedEventArgs e)
    {
        if (_syncingTheme || !IsLoaded)
        {
            return;
        }

        ElTheme.SetMode(ElThemeMode.Dark);
    }

    private void SyncThemeRadios()
    {
        _syncingTheme = true;
        LightRadio.IsChecked = ElTheme.Mode == ElThemeMode.Light;
        DarkRadio.IsChecked = ElTheme.Mode == ElThemeMode.Dark;
        _syncingTheme = false;
    }

    private void OnThemeChanged(object? sender, EventArgs e)
    {
        SyncThemeRadios();
        ApplyTitleBarTheme();
    }

    [DllImport("dwmapi.dll", PreserveSig = true)]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);

    /// <summary>让原生标题栏跟随深浅主题：属性 20（Win10 2004+/Win11），失败回退 19。</summary>
    private void ApplyTitleBarTheme()
    {
        var hwnd = new WindowInteropHelper(this).Handle;
        if (hwnd == IntPtr.Zero)
        {
            return;
        }

        var dark = ElTheme.Mode == ElThemeMode.Dark ? 1 : 0;
        if (DwmSetWindowAttribute(hwnd, 20, ref dark, sizeof(int)) != 0 && dark == 1)
        {
            DwmSetWindowAttribute(hwnd, 19, ref dark, sizeof(int));
        }
    }
}
