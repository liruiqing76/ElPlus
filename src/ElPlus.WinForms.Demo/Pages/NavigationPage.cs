using System.Drawing;

namespace ElPlus.WinForms.Demo.Pages;

internal sealed class NavigationPage : PageBase
{
    private readonly DemoStatusBanner _resultLabel;

    public NavigationPage()
        : base("导航与补充 · 第六阶段", "ElMenu / ElBreadcrumb / ElStatistic / ElCalendar / ElTimeSelect / ElAutoComplete")
    {
        _resultLabel = CreateStatusBanner("交互结果将显示在这里。");
        Body.Controls.Add(_resultLabel);

        BuildMenuCard();
        BuildBreadcrumbCard();
        BuildCalendarCard();
        BuildTimeSelectCard();
        BuildAutoCompleteCard();
    }

    private void BuildMenuCard()
    {
        var content = CreateCard("导航菜单", "ElMenu：垂直模式内联展开子菜单，水平模式以浮层展示子项；支持选中项、唯一展开、禁用项与键盘上下 / 左右 / 回车导航。");

        var menu = new ElMenu
        {
            Width = 220,
            Height = 290,
            Margin = new Padding(0, 0, 20, 8),
            SelectedName = "table",
            UniqueOpened = false,
        };
        menu.DefaultOpeneds.Add("components");
        menu.Items.Add(new ElMenuItem("首页", "home"));
        var components = new ElMenuItem("组件", "components",
            new ElMenuItem("按钮", "button"),
            new ElMenuItem("表单", "form"),
            new ElMenuItem("数据表格", "table"));
        menu.Items.Add(components);
        menu.Items.Add(new ElMenuItem("文档", "docs",
            new ElMenuItem("快速开始", "quickstart"),
            new ElMenuItem("发布记录", "changelog")));
        menu.Items.Add(new ElMenuItem("禁用项", "disabled") { Disabled = true });
        menu.SelectionChanged += (_, _) => SetResult($"ElMenu（垂直）：{menu.SelectedItem?.Label ?? "未选择"}");
        content.Controls.Add(menu);

        var horizontal = new ElMenu
        {
            Mode = ElMenuMode.Horizontal,
            Width = 560,
            Height = 48,
            Margin = new Padding(0, 0, 0, 12),
            SelectedName = "discover",
        };
        horizontal.Items.Add(new ElMenuItem("发现", "discover"));
        horizontal.Items.Add(new ElMenuItem("推荐", "recommend",
            new ElMenuItem("后端", "backend"),
            new ElMenuItem("前端", "frontend"),
            new ElMenuItem("移动端", "mobile")));
        horizontal.Items.Add(new ElMenuItem("关注", "follow"));
        horizontal.Items.Add(new ElMenuItem("禁用", "disabled") { Disabled = true });
        horizontal.SelectionChanged += (_, _) => SetResult($"ElMenu（水平）：{horizontal.SelectedItem?.Label ?? "未选择"}");
        content.Controls.Add(horizontal);
    }

    private void BuildBreadcrumbCard()
    {
        var content = CreateCard("面包屑与统计数值", "ElBreadcrumb：条目 + 分隔符与点击通知；ElStatistic：标题、前后缀、小数位、千分位与日期格式。");

        var breadcrumb = new ElBreadcrumb { Width = 620, Margin = new Padding(0, 0, 12, 14) };
        breadcrumb.Items.Add(new ElBreadcrumbItem("首页", "/"));
        breadcrumb.Items.Add(new ElBreadcrumbItem("组件", "/components"));
        breadcrumb.Items.Add(new ElBreadcrumbItem("导航菜单", "/components/menu"));
        breadcrumb.ItemClick += (_, item) => SetResult($"ElBreadcrumb：{item.Text}（{item.Value}）");
        content.Controls.Add(breadcrumb);

        var sales = new ElStatistic
        {
            Width = 230,
            Height = 72,
            Title = "累计销售额",
            Value = 1234567.891m,
            Precision = 2,
            GroupSeparator = ",",
            Prefix = "¥",
            Suffix = "元",
            Margin = new Padding(0, 0, 18, 8),
        };
        content.Controls.Add(sales);

        var uptime = new ElStatistic
        {
            Width = 190,
            Height = 72,
            Title = "服务可用率",
            Value = 99.95,
            Precision = 2,
            GroupSeparator = "",
            Suffix = "%",
            Margin = new Padding(0, 0, 18, 8),
        };
        content.Controls.Add(uptime);

        var updated = new ElStatistic
        {
            Width = 250,
            Height = 72,
            Title = "最近更新",
            Value = new DateTime(2026, 12, 24, 18, 30, 0),
            Format = "yyyy-MM-dd HH:mm",
            Margin = new Padding(0, 0, 0, 8),
        };
        content.Controls.Add(updated);
    }

    private void BuildCalendarCard()
    {
        var content = CreateCard("日历", "ElCalendar：整月日期网格，支持翻月、回到今天、禁用日期与键盘方向键 / PageUp / PageDown 切换（周末禁用）。");

        var calendar = new ElCalendar
        {
            Width = 420,
            Height = 330,
            Value = new DateTime(2026, 12, 24),
            DisabledDate = date => date.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday,
            Margin = new Padding(0, 0, 20, 8),
        };
        calendar.ValueChanged += (_, _) => SetResult($"ElCalendar：{calendar.Value:yyyy-MM-dd}");
        calendar.DateSelected += (_, _) => SetResult($"ElCalendar 选择：{calendar.Value:yyyy-MM-dd}");
        content.Controls.Add(calendar);
    }

    private void BuildTimeSelectCard()
    {
        var content = CreateCard("固定步长时间", "ElTimeSelect：按开始 / 结束 / 步进生成候选时间，浮层支持滚轮滚动与清空。");

        var timeSelect = new ElTimeSelect
        {
            Width = 200,
            Start = new TimeSpan(9, 0, 0),
            End = new TimeSpan(18, 0, 0),
            Step = new TimeSpan(0, 30, 0),
            Value = new TimeSpan(9, 30, 0),
            Margin = new Padding(0, 0, 14, 8),
        };
        timeSelect.ValueChanged += (_, _) => SetResult($"ElTimeSelect：{timeSelect.DisplayText}");
        content.Controls.Add(timeSelect);

        var fortyFive = new ElTimeSelect
        {
            Width = 200,
            Start = new TimeSpan(8, 0, 0),
            End = new TimeSpan(12, 0, 0),
            Step = new TimeSpan(0, 45, 0),
            Placeholder = "步长 45 分钟",
            Margin = new Padding(0, 0, 14, 8),
        };
        fortyFive.ValueChanged += (_, _) => SetResult($"ElTimeSelect(45min)：{fortyFive.DisplayText}");
        content.Controls.Add(fortyFive);
        content.Controls.Add(new ElTimeSelect { Width = 180, Enabled = false, Margin = new Padding(0, 0, 0, 8) });
    }

    private void BuildAutoCompleteCard()
    {
        var content = CreateCard("自动补全", "ElAutoComplete：输入时按候选做包含过滤，同宽下拉展示；方向键选择、回车确认、Esc 关闭、悬停清除。");

        var auto = new ElAutoComplete
        {
            Width = 320,
            Placeholder = "输入 W 试试（如 WPF / WinForms）",
            Clearable = true,
            Margin = new Padding(0, 0, 16, 8),
        };
        foreach (var text in new[] { "Element Plus", "ElPlus.WPF", "ElPlus.WinForms", "ElPlus.Core", "WinForms 自绘", "WPF 主题" })
        {
            auto.Suggestions.Add(new ElOption(text));
        }

        auto.ValueChanged += (_, _) => SetResult($"ElAutoComplete 文本：{auto.Text}");
        auto.SuggestionSelected += (_, item) => SetResult($"ElAutoComplete 选中：{item.Label}");
        content.Controls.Add(auto);

        var fixedList = new ElAutoComplete
        {
            Width = 240,
            Placeholder = "展示全部候选",
            FilterSuggestions = false,
            TriggerOnFocus = true,
            Margin = new Padding(0, 0, 0, 8),
        };
        fixedList.Suggestions.Add(new ElOption("选项 A"));
        fixedList.Suggestions.Add(new ElOption("选项 B"));
        fixedList.Suggestions.Add(new ElOption("选项 C"));
        content.Controls.Add(fixedList);
    }

    private void SetResult(string text) => _resultLabel.Text = text;
}
