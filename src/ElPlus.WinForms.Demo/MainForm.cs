using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using ElPlus.WinForms.Demo.Pages;

namespace ElPlus.WinForms.Demo;

internal sealed class MainForm : Form
{
    private const int SidebarWidth = 224;
    private const int HeaderHeight = 56;
    private const int FooterHeight = 88;

    private static readonly (string Group, (string Key, string Text)[] Items)[] NavGroups =
    {
        ("基础", new[]
        {
            ("overview", "概览 · 设计令牌"),
            ("new", "新增 · Kbd / NoticeBar / PinBox"),
            ("controls", "控件 · Button / Input"),
            ("display", "展示 · 文本 / 容器"),
        }),
        ("表单 · M2", new[]
        {
            ("form", "输入 · 表单 / 校验"),
        }),
        ("浮层与反馈 · M3", new[]
        {
            ("overlay", "浮层 · 消息 / 对话框"),
        }),
        ("数据与导航 · M5", new[]
        {
            ("data", "数据 · 表格 / 树 / 步骤"),
            ("navigation", "导航 · 菜单 / 日历"),
        }),
        ("高级录入 · M4", new[]
        {
            ("advanced", "日期 / 上传 / 穿梭框"),
            ("phase7", "补充 · 编辑器 / 交互"),
            ("phase8", "浮层 · 抽屉 / 引导"),
            ("phase9", "对齐 · 步骤 / 富文本"),
        }),
        ("交付与扩展 · M6", new[]
        {
            ("chart", "图表 · 曲线 / 仪表"),
            ("docs", "文档 · API 目录"),
            ("client", "客户端 · 搜索 / 面板"),
        }),
        ("AI 场景", new[]
        {
            ("ai", "AI · 提示词 / 轨迹"),
            ("ai2", "AI · 对话 / 工具 / 差异"),
            ("ai3", "AI · 产物 / 计划 / 用量"),
            ("ai4", "AI · 审批 / 终端 / 树"),
        }),
    };

    private readonly Panel _sidebar;
    private readonly Panel _rightHost;
    private readonly Panel _content;
    private readonly Panel _header;
    private readonly Panel _brandHeader;
    private readonly Panel _footer;
    private readonly Label _brandTitle;
    private readonly Label _brandSubtitle;
    private readonly Label _pageTitle;
    private readonly Label _pageSubtitle;
    private readonly Label _footerTitle;
    private readonly Label _footerDesc;
    private readonly Label _modeLabel;
    private readonly ElSegmented _themeSegment;
    private readonly FlowLayoutPanel _navStack;
    private readonly List<Label> _navGroupLabels = new();
    private static readonly Dictionary<string, string> NavIcons = new(StringComparer.Ordinal)
    {
        ["overview"] = "house",
        ["new"] = "grid",
        ["controls"] = "grid",
        ["display"] = "view",
        ["form"] = "edit",
        ["overlay"] = "message",
        ["data"] = "data-analysis",
        ["navigation"] = "menu",
        ["advanced"] = "clock",
        ["phase7"] = "operation",
        ["phase8"] = "magic-stick",
        ["phase9"] = "document",
        ["chart"] = "histogram",
        ["docs"] = "notebook",
        ["client"] = "tools",
        ["ai"] = "magic-stick",
        ["ai2"] = "chat-dot-round",
        ["ai3"] = "pie-chart",
        ["ai4"] = "monitor",
    };

    private readonly Font _brandTitleFont;
    private readonly Font _brandSubtitleFont;
    private readonly Font _pageTitleFont;
    private readonly Font _pageSubtitleFont;
    private readonly Font _footerTitleFont;
    private readonly Font _footerSubtitleFont;
    private readonly Dictionary<string, PageBase> _pages = new();
    private readonly Dictionary<string, NavItem> _navItems = new();
    private PageBase? _currentPage;
    private bool _syncingThemeSegment;

    public MainForm()
    {
        Text = "ElPlus · WinForms 组件库";
        Width = 1180;
        Height = 800;
        MinimumSize = new Size(1020, 680);
        StartPosition = FormStartPosition.CenterScreen;
        Font = new Font("Microsoft YaHei UI", 9.5f);
        DoubleBuffered = true;

        _brandTitleFont = new Font("Microsoft YaHei UI", 13f, FontStyle.Bold);
        _brandSubtitleFont = new Font("Microsoft YaHei UI", 8.5f);
        _pageTitleFont = new Font("Microsoft YaHei UI", 12f, FontStyle.Bold);
        _pageSubtitleFont = new Font("Microsoft YaHei UI", 8.5f);
        _footerTitleFont = new Font("Microsoft YaHei UI", 9f, FontStyle.Bold);
        _footerSubtitleFont = new Font("Microsoft YaHei UI", 8f);

        _sidebar = new Panel { Dock = DockStyle.Left, Width = SidebarWidth };
        _sidebar.Paint += (_, e) =>
        {
            var theme = ElWinThemeManager.ResolveFor(_sidebar);
            using var pen = new Pen(theme.Color("BorderLighter"));
            e.Graphics.DrawLine(pen, _sidebar.Width - 1, 0, _sidebar.Width - 1, _sidebar.Height);
        };

        _brandHeader = new BufferedPanel { Dock = DockStyle.Top, Height = 76 };
        _brandHeader.Paint += (_, e) =>
        {
            var theme = ElWinThemeManager.ResolveFor(_brandHeader);
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            var mark = new RectangleF(18, 20, 32, 32);
            ElPainter.FillRounded(e.Graphics, mark, 9f, theme.Color("Primary"));
            ElIcon.DrawIcon(e.Graphics, "element-plus", new RectangleF(22, 24, 24, 24), theme.Color("White"));
        };
        _brandTitle = new Label
        {
            Text = "ElPlus",
            AutoSize = true,
            Font = _brandTitleFont,
            Location = new Point(60, 16),
        };
        _brandSubtitle = new Label
        {
            Text = "WinForms · v1.4.0",
            AutoSize = true,
            Font = _brandSubtitleFont,
            Location = new Point(60, 41),
        };
        _brandHeader.Controls.Add(_brandTitle);
        _brandHeader.Controls.Add(_brandSubtitle);

        _navItems.Clear();
        var navStack = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            AutoScroll = true,
            Padding = new Padding(12, 4, 8, 12),
        };
        _navStack = navStack;
        foreach (var (group, items) in NavGroups)
        {
            var groupLabel = new Label
            {
                Text = group,
                AutoSize = true,
                Font = _brandSubtitleFont,
                Margin = new Padding(8, 10, 0, 4),
            };
            _navGroupLabels.Add(groupLabel);
            navStack.Controls.Add(groupLabel);
            foreach (var (key, text) in items)
            {
                var item = new NavItem(key, text, NavIcons.TryGetValue(key, out var iconName) ? iconName : "document")
                {
                    Width = 180,
                    Margin = new Padding(0, 0, 0, 2),
                };
                item.Clicked += (_, _) => NavigateTo(item.Key);
                _navItems[key] = item;
                navStack.Controls.Add(item);
            }
        }

        _footer = new Panel { Dock = DockStyle.Bottom, Height = FooterHeight };
        _footer.Paint += (_, e) =>
        {
            var theme = ElWinThemeManager.ResolveFor(_footer);
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            var card = new RectangleF(14, 6, Math.Max(0, _footer.Width - 28), _footer.Height - 12);
            ElPainter.FillRounded(e.Graphics, card, 8f, theme.Color("FillLight"));
        };
        _footerTitle = new Label
        {
            Text = "v1.4.0 · 全端组件库",
            AutoSize = true,
            Font = _footerTitleFont,
            Location = new Point(26, 16),
        };
        _footerDesc = new Label
        {
            Text = "121 控件 · 13 主题 · 8 语言",
            AutoSize = true,
            Font = _footerSubtitleFont,
            Location = new Point(26, 36),
        };
        _modeLabel = new Label
        {
            AutoSize = true,
            Font = _footerSubtitleFont,
            Location = new Point(26, 53),
        };
        _footer.Controls.Add(_footerTitle);
        _footer.Controls.Add(_footerDesc);
        _footer.Controls.Add(_modeLabel);

        _sidebar.Controls.Add(navStack);
        _sidebar.Controls.Add(_footer);
        _sidebar.Controls.Add(_brandHeader);

        _rightHost = new Panel { Dock = DockStyle.Fill };
        _header = new Panel { Dock = DockStyle.Top, Height = HeaderHeight };
        _header.Paint += (_, e) =>
        {
            var theme = ElWinThemeManager.ResolveFor(_header);
            using var pen = new Pen(theme.Color("BorderLighter"));
            e.Graphics.DrawLine(pen, 0, _header.Height - 1, _header.Width, _header.Height - 1);
        };
        _pageTitle = new Label
        {
            AutoSize = false,
            AutoEllipsis = true,
            Font = _pageTitleFont,
            Location = new Point(24, 9),
            Height = 22,
        };
        _pageSubtitle = new Label
        {
            AutoSize = false,
            AutoEllipsis = true,
            Font = _pageSubtitleFont,
            Location = new Point(24, 31),
            Height = 18,
        };
        _themeSegment = new ElSegmented
        {
            Width = 120,
            Height = 30,
            Anchor = AnchorStyles.Top | AnchorStyles.Right,
        };
        _themeSegment.Items.Add(new ElOption("浅色"));
        _themeSegment.Items.Add(new ElOption("深色"));
        _themeSegment.SelectedIndex = ElWinThemeManager.Current.Mode == ElThemeMode.Light ? 0 : 1;
        _themeSegment.SelectedIndexChanged += (_, _) =>
        {
            if (!_syncingThemeSegment)
            {
                ElWinThemeManager.SetMode(_themeSegment.SelectedIndex == 1 ? ElThemeMode.Dark : ElThemeMode.Light);
            }
        };
        _header.Controls.Add(_pageTitle);
        _header.Controls.Add(_pageSubtitle);
        _header.Controls.Add(_themeSegment);
        _header.Resize += (_, _) => LayoutHeader();
        _header.Layout += (_, _) => LayoutHeader();

        _content = new Panel { Dock = DockStyle.Fill };
        _rightHost.Controls.Add(_content);
        _rightHost.Controls.Add(_header);
        Controls.Add(_rightHost);
        Controls.Add(_sidebar);

        LayoutHeader();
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
                "new" => new NewComponentsPage(),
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

        _pageTitle.Text = page.PageTitle;
        _pageSubtitle.Text = page.PageDescription;
        foreach (var (navKey, item) in _navItems)
        {
            item.Selected = navKey == key;
        }
    }

    private void LayoutHeader()
    {
        if (_header is null || _pageTitle is null || _pageSubtitle is null || _themeSegment is null)
        {
            return;
        }

        var segmentLeft = Math.Max(24, _header.ClientSize.Width - _themeSegment.Width - 24);
        _themeSegment.Location = new Point(segmentLeft, (_header.Height - _themeSegment.Height) / 2);
        var textWidth = Math.Max(120, segmentLeft - 24 - 16);
        _pageTitle.Width = textWidth;
        _pageSubtitle.Width = textWidth;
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
        _brandHeader.BackColor = theme.Color("BgBase");
        _footer.BackColor = theme.Color("BgBase");
        _navStack.BackColor = theme.Color("BgBase");
        _rightHost.BackColor = theme.Color("BgPage");
        _content.BackColor = theme.Color("BgPage");
        _header.BackColor = theme.Color("BgBase");
        _brandTitle.ForeColor = theme.Color("TextPrimary");
        _brandTitle.BackColor = theme.Color("BgBase");
        _brandSubtitle.ForeColor = theme.Color("TextSecondary");
        _brandSubtitle.BackColor = theme.Color("BgBase");
        _pageTitle.ForeColor = theme.Color("TextPrimary");
        _pageTitle.BackColor = theme.Color("BgBase");
        _pageSubtitle.ForeColor = theme.Color("TextSecondary");
        _pageSubtitle.BackColor = theme.Color("BgBase");
        _footerTitle.ForeColor = theme.Color("TextPrimary");
        _footerTitle.BackColor = theme.Color("FillLight");
        _footerDesc.ForeColor = theme.Color("TextSecondary");
        _footerDesc.BackColor = theme.Color("FillLight");
        _modeLabel.ForeColor = theme.Color("TextSecondary");
        _modeLabel.BackColor = theme.Color("FillLight");
        _modeLabel.Text = $"主题：{theme.Name} · {(theme.Mode == ElThemeMode.Light ? "浅色" : "深色")}模式";
        foreach (var groupLabel in _navGroupLabels)
        {
            groupLabel.ForeColor = theme.Color("TextSecondary");
            groupLabel.BackColor = theme.Color("BgBase");
        }
        _syncingThemeSegment = true;
        try
        {
            _themeSegment.SelectedIndex = theme.Mode == ElThemeMode.Light ? 0 : 1;
        }
        finally
        {
            _syncingThemeSegment = false;
        }

        _sidebar.Invalidate(true);
        _brandHeader.Invalidate(true);
        _footer.Invalidate(true);
        _header.Invalidate(true);
        _content.Invalidate(true);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            ElWinThemeManager.ThemeChanged -= OnThemeChanged;
            _brandTitleFont.Dispose();
            _brandSubtitleFont.Dispose();
            _pageTitleFont.Dispose();
            _pageSubtitleFont.Dispose();
            _footerTitleFont.Dispose();
            _footerSubtitleFont.Dispose();
        }

        base.Dispose(disposing);
    }

    /// <summary>侧栏扁平导航项：选中态使用 PrimaryLight9 圆角底，悬停使用 FillLight。</summary>
    private sealed class NavItem : Control
    {
        private readonly string _icon;
        private bool _hover;
        private bool _selected;

        public NavItem(string key, string text, string icon)
        {
            Key = key;
            Text = text;
            _icon = icon;
            SetStyle(
                ControlStyles.UserPaint |
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw |
                ControlStyles.Selectable,
                true);
            Height = 34;
            TabStop = false;
            Cursor = Cursors.Hand;
            AccessibleName = text;
        }

        public string Key { get; }

        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public bool Selected
        {
            get => _selected;
            set
            {
                if (_selected != value)
                {
                    _selected = value;
                    Invalidate();
                }
            }
        }

        public event EventHandler? Clicked;

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            var theme = ElWinThemeManager.ResolveFor(this);
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            var bounds = new RectangleF(0, 0, Width - 1, Height - 1);
            if (_selected)
            {
                ElPainter.FillRounded(g, bounds, 6f, theme.Color("PrimaryLight9"));
            }
            else if (_hover)
            {
                ElPainter.FillRounded(g, bounds, 6f, theme.Color("FillLight"));
            }

            var color = _selected ? theme.Color("Primary") : theme.Color("TextRegular");
            var iconColor = _selected ? theme.Color("Primary") : theme.Color("TextSecondary");
            ElIcon.DrawIcon(g, _icon, new RectangleF(12f, (Height - 16f) / 2f, 16f, 16f), iconColor);
            ElPainter.DrawText(
                g,
                Text,
                new Rectangle(38, 0, Math.Max(0, Width - 44), Height),
                Font,
                color,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            base.OnMouseEnter(e);
            _hover = true;
            Invalidate();
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            _hover = false;
            Invalidate();
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (e.Button == MouseButtons.Left && ClientRectangle.Contains(e.Location))
            {
                Clicked?.Invoke(this, EventArgs.Empty);
            }
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.KeyCode is Keys.Enter or Keys.Space)
            {
                e.Handled = true;
                Clicked?.Invoke(this, EventArgs.Empty);
            }
        }
    }

    /// <summary>品牌区自绘面板：开启双缓冲，避免非缓冲外壳直接向窗口 DC 绘制 GDI+ 抗锯齿路径时末条指令被合成器吞掉。</summary>
    private sealed class BufferedPanel : Panel
    {
        public BufferedPanel()
        {
            DoubleBuffered = true;
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint, true);
        }
    }
}
