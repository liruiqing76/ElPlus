using System.Drawing;

namespace ElPlus.WinForms.Demo.Pages;

internal sealed class OverlayPage : PageBase
{
    private readonly DemoStatusBanner _resultLabel;

    public OverlayPage()
        : base("浮层与容器 · 第三阶段", "ElMessage / ElNotification / ElPopover / ElPopconfirm / ElDropdown / ElCollapse / ElTabs（全部浮层均经 ElWinOverlayManager 统一管理）")
    {
        _resultLabel = CreateStatusBanner("交互结果将显示在这里。");
        Body.Controls.Add(_resultLabel);

        BuildToastCard();
        BuildOverlayCard();
        BuildCollapseCard();
        BuildTabsCard();
    }

    private void BuildToastCard()
    {
        var content = CreateCard("轻提示与通知", "ElMessage 顶部居中堆叠，ElNotification 右上角堆叠；支持语义类型、自动关闭与手动关闭。");
        var success = new ElButton { Text = "成功 Message", Type = ElButtonType.Success, Width = 120, Margin = new Padding(0, 0, 10, 8) };
        success.Click += (_, _) => ElMessage.Success(this, "操作成功");
        content.Controls.Add(success);

        var warning = new ElButton { Text = "警告 Message", Type = ElButtonType.Warning, Width = 120, Margin = new Padding(0, 0, 10, 8) };
        warning.Click += (_, _) => ElMessage.Warning(this, "请注意检查输入内容", 0, true);
        content.Controls.Add(warning);

        var error = new ElButton { Text = "错误 Message", Type = ElButtonType.Danger, Width = 120, Margin = new Padding(0, 0, 10, 8) };
        error.Click += (_, _) => ElMessage.Error(this, "操作失败，请稍后重试", 2500, true);
        content.Controls.Add(error);

        var notify = new ElButton { Text = "显示 Notification", Type = ElButtonType.Primary, Width = 150, Margin = new Padding(0, 0, 10, 8) };
        notify.Click += (_, _) => ElNotification.Success(this, "提交成功", "表单数据已保存，可在右上角关闭本通知。");
        content.Controls.Add(notify);

        var notifyError = new ElButton { Text = "错误 Notification", Width = 150, Margin = new Padding(0, 0, 10, 8) };
        notifyError.Click += (_, _) => ElNotification.Error(this, "同步失败", "网络异常，请稍后重试。", 0, true);
        content.Controls.Add(notifyError);

        var closeAll = new ElButton { Text = "关闭全部浮层", Width = 120, Margin = new Padding(0, 0, 10, 8) };
        closeAll.Click += (_, _) =>
        {
            ElWinOverlayManager.CloseAll();
            SetResult("已关闭全部浮层");
        };
        content.Controls.Add(closeAll);
    }

    private void BuildOverlayCard()
    {
        var content = CreateCard("弹出框 / 确认框 / 下拉菜单", "ElPopover 点击内容保持打开、点击外部自动关闭；ElPopconfirm 提供确认与取消事件；ElDropdown 支持禁用项与分割线。");

        var popoverContent = new Panel
        {
            Size = new Size(220, 56),
            BackColor = ElWinThemeManager.Current.Color("BgOverlay"),
        };
        var popoverText = new ElText
        {
            Text = "点击外部或目标按钮可关闭",
            Width = 216,
            Height = 24,
            Location = new Point(0, 4),
        };
        var popoverButton = new ElButton
        {
            Text = "点我试试",
            ControlSize = ElSize.Small,
            Width = 90,
            Height = 24,
            Location = new Point(0, 28),
        };
        popoverButton.Click += (_, _) => SetResult("Popover 内部按钮被点击");
        popoverContent.Controls.Add(popoverText);
        popoverContent.Controls.Add(popoverButton);
        OnTheme(theme => popoverContent.BackColor = theme.Color("BgOverlay"));

        var popoverTarget = new ElButton { Text = "显示 Popover", Width = 130, Margin = new Padding(0, 0, 10, 8) };
        var popover = new ElPopover(popoverTarget)
        {
            Title = "Popover 标题",
            Content = popoverContent,
            Trigger = ElOverlayTrigger.Click,
            Placement = OverlayPlacement.Bottom,
        };
        popover.Opened += (_, _) => SetResult("ElPopover 已打开");
        popover.Closed += (_, _) => SetResult("ElPopover 已关闭");
        content.Controls.Add(popoverTarget);

        var confirmTarget = new ElButton { Text = "删除文件", Type = ElButtonType.Danger, Width = 120, Margin = new Padding(0, 0, 10, 8) };
        var confirm = new ElPopconfirm(confirmTarget)
        {
            Title = "确定要删除该文件吗？",
            ConfirmText = "删除",
            CancelText = "取消",
            Placement = OverlayPlacement.Bottom,
        };
        confirm.Confirm += (_, _) => SetResult("ElPopconfirm 已确认");
        confirm.Cancel += (_, _) => SetResult("ElPopconfirm 已取消");
        content.Controls.Add(confirmTarget);

        var dropdownTarget = new ElButton { Text = "更多操作 ▾", Width = 130, Margin = new Padding(0, 0, 10, 8) };
        var dropdown = new ElDropdown(dropdownTarget)
        {
            Placement = OverlayPlacement.BottomStart,
        };
        dropdown.Items.Add(new ElDropdownItem("编辑", "edit"));
        dropdown.Items.Add(new ElDropdownItem("复制", "copy"));
        dropdown.Items.Add(new ElDropdownItem("已禁用项", "disabled") { Disabled = true });
        dropdown.Items.Add(new ElDropdownItem("删除", "delete") { Divided = true });
        dropdown.Command += (_, e) => SetResult($"ElDropdown 命令：{e.Command}（{e.Item.Label}）");
        dropdown.Opened += (_, _) => SetResult("ElDropdown 已展开");
        content.Controls.Add(dropdownTarget);
    }

    private void BuildCollapseCard()
    {
        var content = CreateCard("折叠面板", "ElCollapse / ElCollapseItem 支持多开与手风琴模式；内容控件放入 item.Content.Controls。");
        var collapse = new ElCollapse { Width = 780, Height = 210, Margin = new Padding(0, 0, 12, 8) };

        var first = new ElCollapseItem { Header = "一致性 Consistency", ItemName = "1" };
        var firstText = CreateLabel("与现实生活一致：与现实生活的流程、逻辑保持一致，遵循用户习惯的语言和概念。");
        firstText.Location = new Point(0, 0);
        first.Content.Controls.Add(firstText);

        var second = new ElCollapseItem { Header = "反馈 Feedback", ItemName = "2" };
        var secondText = CreateLabel("控制反馈：通过界面样式和交互动效让用户可以清晰的感知自己的操作。");
        secondText.Location = new Point(0, 0);
        second.Content.Controls.Add(secondText);

        var third = new ElCollapseItem { Header = "效率 Efficiency", ItemName = "3" };
        var thirdText = CreateLabel("简化流程：设计简洁直观的操作流程，帮助用户快速完成任务。");
        thirdText.Location = new Point(0, 0);
        third.Content.Controls.Add(thirdText);

        collapse.Controls.Add(first);
        collapse.Controls.Add(second);
        collapse.Controls.Add(third);
        collapse.ExpandedChanged += (_, e) => SetResult($"ElCollapse：{e.Item.ItemName} {(e.IsExpanded ? "展开" : "收起")}");
        first.IsExpanded = true;
        content.Controls.Add(collapse);

        var accordion = new ElCheckbox { Text = "手风琴模式", Width = 120, Margin = new Padding(0, 0, 0, 8) };
        accordion.CheckedChanged += (_, _) =>
        {
            collapse.Accordion = accordion.Checked;
            if (accordion.Checked)
            {
                collapse.Collapse("2");
                collapse.Collapse("3");
            }

            SetResult($"ElCollapse.Accordion = {collapse.Accordion}");
        };
        content.Controls.Add(accordion);
        content.SetFlowBreak(accordion, true);
    }

    private void BuildTabsCard()
    {
        var content = CreateCard("标签页", "ElTabs / ElTabPane 支持默认与卡片风格、禁用项、可关闭（× 触发 TabRemove，可取消）与键盘左右切换。");

        var tabs = new ElTabs { Width = 780, Height = 170, Closable = true, Margin = new Padding(0, 0, 12, 10) };
        var overview = new ElTabPane { Header = "概览", Name = "overview" };
        var overviewLabel = CreateLabel("默认风格标签页，当前面板内容通过 pane.Controls 添加。");
        overviewLabel.Location = new Point(12, 12);
        overview.Controls.Add(overviewLabel);
        var disabled = new ElTabPane { Header = "已禁用", Name = "disabled", Disabled = true };
        var detail = new ElTabPane { Header = "详情", Name = "detail" };
        var detailLabel = CreateLabel("切换到详情页签后展示此内容。");
        detailLabel.Location = new Point(12, 12);
        detail.Controls.Add(detailLabel);
        tabs.Items.Add(overview);
        tabs.Items.Add(disabled);
        tabs.Items.Add(detail);
        tabs.TabChange += (_, e) => SetResult($"ElTabs 切换到：{e.NewPane?.Header}");
        tabs.TabRemove += (_, e) => SetResult($"ElTabs 关闭请求：{e.Pane.Header}");
        content.Controls.Add(tabs);

        var cardTabs = new ElTabs { Width = 780, Height = 150, Type = ElTabsType.Card };
        var account = new ElTabPane { Header = "用户管理", Name = "account" };
        var accountLabel = CreateLabel("卡片风格标签页，未选中项使用浅色底。");
        accountLabel.Location = new Point(12, 12);
        account.Controls.Add(accountLabel);
        var role = new ElTabPane { Header = "角色管理", Name = "role" };
        var roleLabel = CreateLabel("通过类型切换即可获得卡片风格的页签标题。");
        roleLabel.Location = new Point(12, 12);
        role.Controls.Add(roleLabel);
        cardTabs.Items.Add(account);
        cardTabs.Items.Add(role);
        content.Controls.Add(cardTabs);
    }

    private void SetResult(string text) => _resultLabel.Text = text;
}
