using System.Drawing;
using ElPlus.WinForms.Demo.Pages;

namespace ElPlus.WinForms.Demo;

internal sealed class MainForm : Form
{
    private readonly Panel _sidebar;
    private readonly Panel _content;
    private readonly Label _brandTitle;
    private readonly Label _brandSubtitle;
    private readonly Label _modeLabel;
    private readonly ElButton _themeToggle;
    private readonly Font _brandTitleFont;
    private readonly Font _brandSubtitleFont;
    private readonly Font _brandMarkFont;
    private readonly Dictionary<string, PageBase> _pages = new();
    private readonly Dictionary<string, ElButton> _navButtons = new();
    private PageBase? _currentPage;

    public MainForm()
    {
        Text = "ElPlus.WinForms Demo";
        Width = 1100;
        Height = 840;
        MinimumSize = new Size(900, 600);
        StartPosition = FormStartPosition.CenterScreen;
        Font = new Font("Microsoft YaHei UI", 9.5f);
        DoubleBuffered = true;

        _brandTitleFont = new Font("Microsoft YaHei UI", 13f, FontStyle.Bold);
        _brandSubtitleFont = new Font("Microsoft YaHei UI", 8.5f);
        _brandMarkFont = new Font("Microsoft YaHei UI", 14f, FontStyle.Bold);

        _sidebar = new Panel { Dock = DockStyle.Left, Width = 200, Padding = new Padding(14, 16, 14, 14) };
        _sidebar.Paint += (_, e) =>
        {
            var theme = ElWinThemeManager.ResolveFor(_sidebar);
            using var pen = new Pen(theme.Color("BorderLighter"));
            e.Graphics.DrawLine(pen, _sidebar.Width - 1, 0, _sidebar.Width - 1, _sidebar.Height);
            e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            var mark = new RectangleF(16, 18, 34, 34);
            ElPainter.FillRounded(e.Graphics, mark, 10f, theme.Color("Primary"));
            ElPainter.DrawText(
                e.Graphics,
                "E",
                Rectangle.Round(mark),
                _brandMarkFont,
                theme.Color("White"),
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
        };
        _content = new Panel { Dock = DockStyle.Fill, Padding = new Padding(0) };

        _brandTitle = new Label
        {
            Text = "ElPlus",
            AutoSize = true,
            Font = _brandTitleFont,
            Location = new Point(58, 17),
        };
        _brandSubtitle = new Label
        {
            Text = "WinForms · v1.4.0",
            AutoSize = true,
            Font = _brandSubtitleFont,
            Location = new Point(58, 41),
        };

        var navStack = new FlowLayoutPanel
        {
            Location = new Point(12, 78),
            Size = new Size(176, 630),
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            BackColor = Color.Transparent,
        };
        var overviewButton = CreateNavButton("overview", "概览 · 主题令牌");
        var controlsButton = CreateNavButton("controls", "控件 · Button / Input");
        var displayButton = CreateNavButton("display", "展示 · 文本 / 容器");
        var formButton = CreateNavButton("form", "表单 · 输入控件");
        var overlayButton = CreateNavButton("overlay", "反馈 · 浮层 / 容器");
        var dataButton = CreateNavButton("data", "数据 · 表格 / 树 / 步骤");
        var advancedButton = CreateNavButton("advanced", "高级 · 日期 / 上传");
        var navButton = CreateNavButton("navigation", "导航 · 菜单 / 日历");
        var phase7Button = CreateNavButton("phase7", "补充 · 编辑器 / 交互");
        var phase8Button = CreateNavButton("phase8", "浮层 · 抽屉 / 引导");
        var phase9Button = CreateNavButton("phase9", "对齐 · 步骤 / 富文本");
        var chartButton = CreateNavButton("chart", "图表 · 曲线 / 仪表");
        var docsButton = CreateNavButton("docs", "文档 · API 目录");
        var clientButton = CreateNavButton("client", "客户端 · 搜索 / 面板");
        var aiButton = CreateNavButton("ai", "AI · 提示词 / 轨迹");
        var ai2Button = CreateNavButton("ai2", "AI · 对话 / 工具 / 差异");
        var ai3Button = CreateNavButton("ai3", "AI · 产物 / 计划 / 用量");
        var ai4Button = CreateNavButton("ai4", "AI · 审批 / 终端 / 树");
        navStack.Controls.Add(overviewButton);
        navStack.Controls.Add(controlsButton);
        navStack.Controls.Add(displayButton);
        navStack.Controls.Add(formButton);
        navStack.Controls.Add(overlayButton);
        navStack.Controls.Add(dataButton);
        navStack.Controls.Add(advancedButton);
        navStack.Controls.Add(navButton);
        navStack.Controls.Add(phase7Button);
        navStack.Controls.Add(phase8Button);
        navStack.Controls.Add(phase9Button);
        navStack.Controls.Add(chartButton);
        navStack.Controls.Add(docsButton);
        navStack.Controls.Add(clientButton);
        navStack.Controls.Add(aiButton);
        navStack.Controls.Add(ai2Button);
        navStack.Controls.Add(ai3Button);
        navStack.Controls.Add(ai4Button);

        _modeLabel = new Label
        {
            AutoSize = true,
            Font = new Font("Microsoft YaHei UI", 8.5f),
            Location = new Point(16, 720),
        };
        _themeToggle = new ElButton
        {
            Text = "切换浅色 / 深色",
            Width = 166,
            Location = new Point(16, 744),
        };
        _themeToggle.Click += (_, _) => ElWinThemeManager.ToggleMode();

        _sidebar.Controls.Add(_brandTitle);
        _sidebar.Controls.Add(_brandSubtitle);
        _sidebar.Controls.Add(navStack);
        _sidebar.Controls.Add(_modeLabel);
        _sidebar.Controls.Add(_themeToggle);

        Controls.Add(_content);
        Controls.Add(_sidebar);

        ElWinThemeManager.ThemeChanged += OnThemeChanged;
        ApplyTheme(ElWinThemeManager.Current);
        NavigateTo("overview");
    }

    public void NavigateTo(string key)
    {
        if (!_pages.TryGetValue(key, out var page))
        {
            page = key switch
            {
                "controls" => new ControlsPage(),
                "display" => new DisplayPage(),
                "form" => new FormPage(),
                "overlay" => new OverlayPage(),
                "data" => new DataPage(),
                "advanced" => new AdvancedPage(),
                "navigation" => new NavigationPage(),
                "phase7" => new Phase7Page(),
                "phase8" => new Phase8Page(),
                "phase9" => new Phase9StepsRichTextPage(),
                "chart" => new ChartPage(),
                "docs" => new DocsPage(),
                "client" => new ClientPage(),
                "ai" => new AiPage(),
                "ai2" => new AiM2Page(),
                "ai3" => new AiM3Page(),
                "ai4" => new AiM4Page(),
                _ => new OverviewPage(),
            };
            _pages[key] = page;
            page.Visible = false;
            _content.Controls.Add(page);
        }

        foreach (Control control in _content.Controls)
        {
            control.Visible = false;
        }

        page.Visible = true;
        page.Dock = DockStyle.Fill;
        page.BringToFront();
        _currentPage = page;
        page.ApplyTheme(ElWinThemeManager.Current);
        (_currentPage as OverviewPage)?.RefreshThemeLabel();

        foreach (var (navKey, button) in _navButtons)
        {
            button.Type = navKey == key ? ElButtonType.Primary : ElButtonType.Default;
        }
    }

    private ElButton CreateNavButton(string key, string text)
    {
        var button = new ElButton
        {
            Text = text,
            Width = 176,
            ControlSize = ElSize.Small,
            Margin = new Padding(0, 6, 0, 0),
        };
        button.Click += (_, _) => NavigateTo(key);
        _navButtons[key] = button;
        return button;
    }

    private void OnThemeChanged(object? sender, EventArgs e)
    {
        ApplyTheme(ElWinThemeManager.Current);
        if (_currentPage is not null)
        {
            _currentPage.ApplyTheme(ElWinThemeManager.Current);
            (_currentPage as OverviewPage)?.RefreshThemeLabel();
        }

        Invalidate(true);
    }

    private void ApplyTheme(ElWinTheme theme)
    {
        BackColor = theme.Color("BgPage");
        ForeColor = theme.Color("TextRegular");
        _sidebar.BackColor = theme.Color("BgBase");
        _content.BackColor = theme.Color("BgPage");
        _brandTitle.ForeColor = theme.Color("TextPrimary");
        _brandSubtitle.ForeColor = theme.Color("TextSecondary");
        _modeLabel.ForeColor = theme.Color("TextSecondary");
        _modeLabel.Text = $"主题：{theme.Name} · {(theme.Mode == ElThemeMode.Light ? "浅色" : "深色")}模式";
        _sidebar.Invalidate(true);
        _content.Invalidate(true);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            ElWinThemeManager.ThemeChanged -= OnThemeChanged;
            _brandTitleFont.Dispose();
            _brandSubtitleFont.Dispose();
            _brandMarkFont.Dispose();
        }

        base.Dispose(disposing);
    }
}
