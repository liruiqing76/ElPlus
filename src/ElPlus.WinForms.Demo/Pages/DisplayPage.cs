using System.Drawing;

namespace ElPlus.WinForms.Demo.Pages;

internal sealed class DisplayPage : PageBase
{
    public DisplayPage()
        : base("基础展示 · 第二阶段", "ElLink / ElText / ElTitle / ElParagraph / ElDivider / ElSpace / ElBadge / ElAvatar / ElCard / ElAlert / ElEmpty / ElResult / ElProgress / ElSkeleton / ElSegmented / ElWatermark / ElImage")
    {
        BuildTextCard();
        BuildContainerCard();
        BuildDataCard();
        BuildStatusCard();
    }

    private void BuildTextCard()
    {
        var content = CreateCard("文字与布局", "ElLink、ElText、ElTitle、ElParagraph、ElDivider、ElSpace 展示语义色、字号档位与排版。");
        foreach (var type in Enum.GetValues<ElLinkType>())
        {
            var link = new ElLink { Text = type.ToString(), Type = type, Width = 80, Margin = new Padding(0, 0, 8, 8) };
            link.Click += (_, _) => LastAction = $"点击链接：{link.Text}";
            content.Controls.Add(link);
        }

        content.Controls.Add(new ElLink { Text = "始终下划线", Underline = true, Width = 100, Margin = new Padding(0, 0, 8, 8) });
        content.Controls.Add(new ElLink { Text = "禁用链接", Enabled = false, Width = 90, Margin = new Padding(0, 0, 8, 8) });

        foreach (var type in Enum.GetValues<ElTextType>())
        {
            content.Controls.Add(new ElText { Text = type.ToString(), Type = type, Width = 76, Margin = new Padding(0, 0, 10, 8) });
        }

        content.Controls.Add(new ElText { Text = "Small 省略文本很长很长很长", ControlSize = ElSize.Small, Truncated = true, Width = 160, Margin = new Padding(0, 0, 8, 8) });
        content.Controls.Add(new ElText { Text = "大号文本", ControlSize = ElSize.Large, Width = 100, Margin = new Padding(0, 0, 8, 8) });

        content.Controls.Add(new ElTitle { Text = "ElTitle Level 1", Level = 1, Width = 320, Margin = new Padding(0, 4, 0, 0) });
        content.Controls.Add(new ElTitle { Text = "ElTitle Level 2", Level = 2, Width = 320, Margin = new Padding(0, 0, 0, 0) });
        content.Controls.Add(new ElTitle { Text = "ElTitle Level 3", Level = 3, Width = 320 });
        content.Controls.Add(new ElParagraph
        {
            Text = "ElParagraph 支持按宽度自动换行与自适应高度，行高倍数默认为 1.6，可随主题令牌切换颜色。",
            Width = 420,
            Margin = new Padding(0, 6, 12, 6),
        });

        var divider = new ElDivider { Text = "居中分割线", Width = 320, Margin = new Padding(0, 4, 8, 4) };
        content.Controls.Add(divider);
        content.Controls.Add(new ElDivider { Text = "靠左", ContentPosition = ElDividerContentPosition.Left, Width = 240, Margin = new Padding(0, 4, 8, 4) });
        content.Controls.Add(new ElDivider { Direction = ElDividerDirection.Vertical, Width = 12, Height = 24, Margin = new Padding(0, 4, 8, 4) });

        var space = new ElSpace { Spacing = 12, Margin = new Padding(0, 6, 0, 0) };
        space.Controls.Add(new ElButton { Text = "间距布局 1", Width = 104 });
        space.Controls.Add(new ElButton { Text = "间距布局 2", Type = ElButtonType.Primary, Width = 104 });
        space.Controls.Add(new ElTag { Text = "Tag", Width = 64, Margin = new Padding(0, 4, 0, 4) });
        content.Controls.Add(space);
    }

    private void BuildContainerCard()
    {
        var content = CreateCard("容器与小组件", "ElCard、ElBadge、ElAvatar、ElImage、ElAlert。");
        var card = new ElCard
        {
            Header = "ElCard 标题",
            Shadow = ElCardShadow.Always,
            Width = 280,
            Height = 150,
            Margin = new Padding(0, 0, 12, 10),
        };
        card.Controls.Add(new ElText { Text = "卡片内容区自动避让标题栏与内边距令牌。", Width = 230, Height = 44, Dock = DockStyle.Top });
        content.Controls.Add(card);

        var badgeTypes = Enum.GetValues<ElBadgeType>();
        for (var i = 0; i < badgeTypes.Length; i++)
        {
            content.Controls.Add(new ElBadge { Value = 5 + i * 30, Type = badgeTypes[i], Margin = new Padding(0, 4, 10, 10) });
        }

        content.Controls.Add(new ElBadge { Value = 150, Max = 99, Margin = new Padding(0, 4, 10, 10) });
        content.Controls.Add(new ElBadge { IsDot = true, Margin = new Padding(0, 8, 10, 10) });
        content.Controls.Add(new ElBadge { Value = 9, Hidden = true, Margin = new Padding(0, 4, 10, 10) });

        content.Controls.Add(new ElAvatar { Text = "EP", Margin = new Padding(0, 0, 10, 10) });
        content.Controls.Add(new ElAvatar { Text = "方", Shape = ElAvatarShape.Square, Margin = new Padding(0, 0, 10, 10) });
        content.Controls.Add(new ElAvatar { Text = "小", ControlSize = ElSize.Small, Margin = new Padding(0, 0, 10, 10) });
        content.Controls.Add(new ElAvatar { Text = "大", ControlSize = ElSize.Large, Margin = new Padding(0, 0, 10, 10) });
        content.Controls.Add(new ElImage { Width = 120, Height = 80, CornerRadius = 6, Margin = new Padding(0, 0, 10, 10) });

        var previewable = new ElImage
        {
            Src = ElDemoAssets.SampleImage(),
            Alt = "示例图片",
            Previewable = true,
            Width = 160,
            Height = 100,
            CornerRadius = 6,
            Margin = new Padding(0, 0, 10, 10),
        };
        content.Controls.Add(previewable);

        content.Controls.Add(new ElImage
        {
            Width = 120,
            Height = 80,
            CornerRadius = 6,
            ErrorText = "暂无图片",
            Margin = new Padding(0, 0, 10, 10),
        });

        var alerts = new FlowLayoutPanel
        {
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            AutoSize = true,
            Margin = new Padding(0, 6, 0, 0),
        };
        alerts.Controls.Add(new ElAlert { Type = ElAlertType.Info, Title = "信息提示", Description = "由令牌驱动的浅色底与语义前景色。", Width = 420, Margin = new Padding(0, 0, 0, 8) });
        alerts.Controls.Add(new ElAlert { Type = ElAlertType.Success, Title = "操作成功", Closable = true, Width = 420, Margin = new Padding(0, 0, 0, 8) });
        alerts.Controls.Add(new ElAlert { Type = ElAlertType.Warning, Title = "警告", ShowIcon = false, Width = 420, Margin = new Padding(0, 0, 0, 8) });
        var errorAlert = new ElAlert { Type = ElAlertType.Error, Title = "错误", Description = "点击右上角 × 触发 Close 事件。", Closable = true, Width = 420 };
        errorAlert.Close += (_, _) => LastAction = "ElAlert 关闭按钮被点击";
        alerts.Controls.Add(errorAlert);
        content.Controls.Add(alerts);
    }

    private void BuildDataCard()
    {
        var content = CreateCard("状态与进度", "ElEmpty、ElResult、ElProgress、ElSkeleton、ElSegmented。");
        content.Controls.Add(new ElEmpty { Width = 180, Height = 130, Margin = new Padding(0, 0, 10, 10) });
        content.Controls.Add(new ElResult { Status = ElResultStatus.Success, Title = "提交成功", SubTitle = "结果页副标题", Width = 220, Height = 130, Margin = new Padding(0, 0, 10, 10) });
        content.Controls.Add(new ElResult { Status = ElResultStatus.Error, Title = "失败", SubTitle = "请稍后重试", Width = 220, Height = 130, Margin = new Padding(0, 0, 10, 10) });

        var progressStack = new FlowLayoutPanel
        {
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            AutoSize = true,
            Margin = new Padding(0, 0, 10, 0),
        };
        progressStack.Controls.Add(new ElProgress { Percentage = 40, Width = 280, Height = 22, Margin = new Padding(0, 0, 0, 8) });
        progressStack.Controls.Add(new ElProgress { Percentage = 100, Status = ElProgressStatus.Success, Width = 280, Height = 22, Margin = new Padding(0, 0, 0, 8) });
        progressStack.Controls.Add(new ElProgress { Percentage = 35, Status = ElProgressStatus.Warning, Width = 280, Height = 22, Margin = new Padding(0, 0, 0, 8) });
        progressStack.Controls.Add(new ElProgress { Percentage = 18, Status = ElProgressStatus.Exception, Width = 280, Height = 22 });
        progressStack.Controls.Add(new ElProgress { Percentage = 65, Striped = true, StripedFlow = true, TextInside = true, Width = 280, Height = 22 });
        progressStack.Controls.Add(new ElProgress { Indeterminate = true, Striped = true, Width = 280, Height = 22 });
        content.Controls.Add(progressStack);

        content.Controls.Add(new ElProgress { Type = ElProgressType.Circle, Percentage = 72, Width = 120, Height = 120, Margin = new Padding(0, 0, 10, 10) });
        content.Controls.Add(new ElProgress { Type = ElProgressType.Dashboard, Percentage = 60, Width = 120, Height = 120, Margin = new Padding(0, 0, 10, 10) });
        content.Controls.Add(new ElSkeleton { Rows = 3, Width = 220, Margin = new Padding(0, 0, 10, 10) });

        var segmented = new ElSegmented { Width = 260, Margin = new Padding(0, 0, 10, 10) };
        segmented.Items.Add(new ElOption("日"));
        segmented.Items.Add(new ElOption("周"));
        segmented.Items.Add(new ElOption("月"));
        segmented.Items.Add(new ElOption("年", null));
        segmented.SelectedIndex = 1;
        segmented.SelectedIndexChanged += (_, _) => LastAction = $"ElSegmented 选中：{segmented.SelectedItem?.Label}";
        content.Controls.Add(segmented);

        var watermark = new ElWatermark
        {
            WatermarkText = "ElPlus",
            Size = new Size(300, 110),
            Margin = new Padding(0, 0, 10, 10),
        };
        watermark.Controls.Add(new ElButton { Text = "水印容器内的控件", Width = 150, Location = new Point(20, 36) });
        content.Controls.Add(watermark);
    }

    private void BuildStatusCard()
    {
        var content = CreateCard("交互反馈", "点击或切换任意控件后，最后动作会显示在这里。");
        content.Controls.Add(CreateLabel("切换左侧导航可查看表单输入控件。"));
    }

    /// <summary>最近一次交互动作描述。</summary>
    public static string LastAction { get; set; } = string.Empty;
}
