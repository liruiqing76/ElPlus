using System.Drawing;

namespace ElPlus.WinForms.Demo.Pages;

internal sealed class Phase8Page : PageBase
{
    private readonly DemoStatusBanner _resultLabel;
    private readonly ElTour _tour;
    private readonly Panel _loadingHost;

    public Phase8Page()
        : base(
            "浮层与辅助 · 第八阶段",
            "ElDrawer / ElMessageBox / ElLoading / ElTour / ElAffix")
    {
        _resultLabel = CreateStatusBanner("操作结果将显示在这里。");
        Body.Controls.Add(_resultLabel);

        _tour = new ElTour
        {
            Location = new Point(560, 470),
            Width = 320,
            Height = 164,
        };
        _tour.Steps.Add(new ElTourStep("固钉与滚动", "在左侧滚动区域向下滚动，ElAffix 会固定在容器顶部。"));
        _tour.Steps.Add(new ElTourStep("抽屉与消息框", "点击下方按钮通过 OverlayManager 打开抽屉或消息框。"));
        _tour.Finished += (_, _) => SetResult("ElTour：引导完成");
        _tour.Closed += (_, _) => SetResult("ElTour：引导已关闭");
        Controls.Add(_tour);

        BuildAffixAndTourCard();
        BuildOverlayAndLoadingCard();

        _loadingHost = new Panel { Width = 240, Height = 84, Margin = new Padding(0, 0, 20, 10) };
        _loadingHost.Controls.Add(new Label
        {
            Dock = DockStyle.Fill,
            Text = "内容区域",
            TextAlign = ContentAlignment.MiddleCenter,
        });
        ElLoading.Show(_loadingHost, "加载中...");
    }

    protected override void OnVisibleChanged(EventArgs e)
    {
        base.OnVisibleChanged(e);
        if (Visible && IsHandleCreated && !_tour.IsOpen)
        {
            _tour.Open();
        }
    }

    private void BuildAffixAndTourCard()
    {
        var content = CreateCard(
            "固钉、引导与加载",
            "ElAffix 监听滚动容器，滚出视口后固定在顶部 / 底部；ElTour 展示分步引导卡片；ElLoading 在容器上覆盖自绘加载遮罩。");

        var scroll = new Panel
        {
            Width = 520,
            Height = 170,
            AutoScroll = true,
            Margin = new Padding(0, 0, 20, 10),
        };
        var tall = new Panel { Width = 480, Height = 520 };
        scroll.Controls.Add(tall);
        var affix = new ElAffix
        {
            Left = 16,
            Top = 30,
            Width = 120,
            Height = 32,
            Offset = 8,
            Target = scroll,
        };
        var affixButton = new ElButton { Text = "固钉按钮", Dock = DockStyle.Fill };
        affixButton.Click += (_, _) => SetResult("ElAffix：固钉按钮被点击");
        affix.Controls.Add(affixButton);
        scroll.Controls.Add(affix);
        affix.BringToFront();
        OnTheme(theme => scroll.BackColor = theme.Color("FillLight"));
        content.Controls.Add(scroll);

        var side = new Panel { Width = 300, Height = 170, Margin = new Padding(0, 0, 0, 10) };
        var tourButton = new ElButton
        {
            Text = "开始引导",
            Left = 0,
            Top = 0,
            Width = 120,
            Height = 32,
        };
        tourButton.Click += (_, _) => _tour.Open();
        var loadingHost = new Panel
        {
            Left = 0,
            Top = 48,
            Width = 240,
            Height = 84,
        };
        loadingHost.Controls.Add(new Label { Dock = DockStyle.Fill, Text = "加载区域", TextAlign = ContentAlignment.MiddleCenter });
        ElLoading.Show(loadingHost, "加载中...");
        OnTheme(theme =>
        {
            side.BackColor = theme.Color("BgBase");
            loadingHost.BackColor = theme.Color("FillLight");
        });
        side.Controls.Add(tourButton);
        side.Controls.Add(loadingHost);
        content.Controls.Add(side);
    }

    private void BuildOverlayAndLoadingCard()
    {
        var content = CreateCard(
            "抽屉与消息框",
            "ElDrawer 经 ElWinOverlayManager 展示侧边抽屉；ElMessageBox 提供 Alert / Confirm / Prompt 三种消息框，均不直接创建窗体。");

        var drawer = new ElButton { Text = "打开抽屉", Width = 110, Height = 32, Margin = new Padding(0, 0, 12, 10) };
        drawer.Click += (_, _) =>
        {
            var owner = FindForm();
            if (owner is null)
            {
                return;
            }

            var result = ElDrawer.ShowDialog(owner, new ElDrawerOptions
            {
                Title = "抽屉详情",
                Direction = ElDrawerDirection.Right,
                Size = 320,
                ContentFactory = () => new Label
                {
                    Dock = DockStyle.Fill,
                    Text = "这里是抽屉内容，按 Esc 或右上角关闭。",
                    TextAlign = ContentAlignment.MiddleCenter,
                },
            });
            SetResult($"ElDrawer：{(result ? "确认" : "关闭")}");
        };
        content.Controls.Add(drawer);

        var drawerAdvanced = new ElButton { Text = "底部抽屉", Width = 110, Height = 32, Margin = new Padding(0, 0, 12, 10) };
        drawerAdvanced.Click += (_, _) =>
        {
            var owner = FindForm();
            if (owner is null)
            {
                return;
            }

            var result = ElDrawer.ShowDialog(owner, new ElDrawerOptions
            {
                Title = "高级选项",
                Direction = ElDrawerDirection.Bottom,
                Size = 220,
                Resizable = true,
                CloseOnClickModal = false,
                CloseIcon = "✕",
                Opened = () => SetResult("ElDrawer：已打开"),
                Closed = () => SetResult("ElDrawer：已关闭"),
                BeforeClose = () => Task.FromResult(true),
                ContentFactory = () => new Label
                {
                    Dock = DockStyle.Fill,
                    Text = "可拖拽上边缘调整高度；点遮罩不关闭，按 Esc 或右上角关闭。",
                    TextAlign = ContentAlignment.MiddleCenter,
                },
                Footer = new Panel { BackColor = ElWinThemeManager.Current.Color("FillLight") },
            });
            SetResult($"ElDrawer：{(result ? "确认" : "关闭")}");
        };
        content.Controls.Add(drawerAdvanced);

        var alert = new ElButton { Text = "提示框", Width = 96, Height = 32, Margin = new Padding(0, 0, 12, 10) };
        alert.Click += (_, _) =>
        {
            var owner = FindForm();
            if (owner is not null)
            {
                ElMessageBox.Alert(owner, "操作已成功完成。", "提示");
                SetResult("ElMessageBox：Alert 已关闭");
            }
        };
        content.Controls.Add(alert);

        var confirm = new ElButton { Text = "确认框", Width = 96, Height = 32, Margin = new Padding(0, 0, 12, 10) };
        confirm.Click += (_, _) =>
        {
            var owner = FindForm();
            if (owner is not null)
            {
                var result = ElMessageBox.Confirm(owner, "确定要删除这条记录吗？", "确认删除");
                SetResult($"ElMessageBox：{(result ? "确认" : "取消")}");
            }
        };
        content.Controls.Add(confirm);

        var prompt = new ElButton { Text = "输入框", Width = 96, Height = 32, Margin = new Padding(0, 0, 0, 10) };
        prompt.Click += (_, _) =>
        {
            var owner = FindForm();
            if (owner is not null)
            {
                var value = ElMessageBox.Prompt(owner, "请输入名称：", "输入", "ElPlus");
                SetResult(value is null ? "ElMessageBox：已取消" : $"ElMessageBox：输入 {value}");
            }
        };
        content.Controls.Add(prompt);
    }

    private void SetResult(string text) => _resultLabel.Text = text;
}
