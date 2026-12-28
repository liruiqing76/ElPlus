using System.Drawing;
using System.Windows.Forms;

namespace ElPlus.WinForms.Demo.Pages;

/// <summary>AI 场景展示页：ElArtifactCard / ElAgentPlan / ElContextMeter / ElModelPicker / ElSuggestionChips / ElInlineAiToolbar（M3）。</summary>
internal sealed class AiM3Page : PageBase
{
    private readonly ElArtifactCard _artifact;
    private readonly ElAgentPlan _plan;
    private readonly ElContextMeter _meter;
    private readonly ElModelPicker _picker;
    private readonly ElSuggestionChips _chips;
    private readonly ElInlineAiToolbar _toolbar;
    private readonly Label _artifactStatus;
    private readonly Label _planStatus;
    private readonly Label _meterStatus;
    private readonly Label _pickerStatus;
    private readonly Label _chipsStatus;
    private readonly Label _toolbarStatus;
    private readonly ElAgentStep _fetchStep;
    private readonly ElAgentStep _testStep;
    private readonly ElAgentStep _deployStep;

    public AiM3Page()
        : base(
            "AI 场景 · 产物 / 计划 / 用量 / 模型 / 建议 / 内联操作",
            "ElArtifactCard（类型徽标 / 预览 / 下载事件）、ElAgentPlan（步骤状态 / 依赖 / 重新执行）、ElContextMeter（阈值三态进度）、ElModelPicker（浮层模型选择）、ElSuggestionChips（可换行建议指令）、ElInlineAiToolbar（内联操作条）。")
    {
        _artifactStatus = CreateStatusLabel("点击“导出”触发下载事件");
        _artifact = new ElArtifactCard
        {
            Width = 378,
            Kind = ElArtifactKind.Chart,
            Title = "营收趋势.png",
            Subtitle = "近 12 个月 · 按季度汇总",
            Preview = "Q1 128  Q2 164  Q3 192  Q4 231  (+22%)",
            SizeText = "860 KB",
            DownloadText = "导出",
            Margin = new Padding(0, 0, 0, 6),
        };
        _artifact.DownloadRequested += (_, _) =>
        {
            _artifactStatus.Text = $"DownloadRequested：{_artifact.Title}";
        };

        _planStatus = CreateStatusLabel("点击失败步骤的“重新执行”");
        _plan = new ElAgentPlan
        {
            Width = 378,
            Title = "发布前检查",
            Summary = "3 步 · 1 完成 · 1 失败",
            Margin = new Padding(0, 0, 0, 6),
        };
        _fetchStep = new ElAgentStep("拉取最新代码", status: ElAgentStepStatus.Success, durationText: "0.8 秒");
        _testStep = new ElAgentStep(
            "运行单元测试",
            "2 个用例失败：ElArtifactCard / ElAgentPlan",
            ElAgentStepStatus.Error,
            "1.4 秒",
            "拉取最新代码");
        _deployStep = new ElAgentStep(
            "发布预发环境",
            null,
            ElAgentStepStatus.Skipped,
            null,
            "运行单元测试");
        _plan.Items.Add(_fetchStep);
        _plan.Items.Add(_testStep);
        _plan.Items.Add(_deployStep);
        _plan.StepRetryRequested += (_, e) =>
        {
            _planStatus.Text = $"StepRetryRequested：{e.Step.Title}";
        };

        _meterStatus = CreateStatusLabel("按阈值映射三态");
        _meter = new ElContextMeter
        {
            Size = new Size(378, 58),
            Title = "上下文用量 · 会话 #42",
            Limit = 128000,
            Used = 104320,
            Margin = new Padding(0, 0, 0, 6),
        };
        _meterStatus.Text = $"State = {_meter.State} · {_meter.PercentText}";

        _pickerStatus = CreateStatusLabel("已选择：ElPlus-Pro");
        _picker = new ElModelPicker
        {
            Width = 378,
            Title = "选择模型",
            Placeholder = "选择模型",
            Margin = new Padding(0, 0, 0, 6),
        };
        _picker.Models.Add(new ElModelOption("ElPlus-Flash", "ElPlus", "32K · 快速"));
        _picker.Models.Add(new ElModelOption("ElPlus-Pro", "ElPlus", "128K · 推理增强"));
        _picker.Models.Add(new ElModelOption("DeepSeek", "DeepSeek", "64K · 通用"));
        _picker.Models.Add(new ElModelOption("GPT-4o mini", "OpenAI", "128K · 多模态"));
        _picker.SelectedModel = _picker.Models[1];
        _picker.SelectionChanged += (_, _) =>
        {
            _pickerStatus.Text = $"SelectionChanged：{_picker.DisplayText} · {_picker.DisplayDetail}";
        };

        _chipsStatus = CreateStatusLabel("点击 chip 触发 ItemClicked");
        _chips = new ElSuggestionChips
        {
            Width = 378,
            Header = "试试这样问",
            Margin = new Padding(0, 0, 0, 2),
        };
        _chips.Items.Add(new ElSuggestionItem("总结这次变更", "按文件归纳 M3 交付内容"));
        _chips.Items.Add(new ElSuggestionItem("解释这段代码", "逐行说明实现思路"));
        _chips.Items.Add(new ElSuggestionItem("生成单元测试", "覆盖边界与异常路径"));
        _chips.Items.Add(new ElSuggestionItem("检查主题令牌", "确认无硬编码颜色"));
        _chips.Items.Add(new ElSuggestionItem("写发布说明", "生成 CHANGELOG 摘要"));
        _chips.ItemClicked += (_, e) =>
        {
            _chipsStatus.Text = $"ItemClicked：{e.Suggestion.Text}";
        };

        _toolbarStatus = CreateStatusLabel("点击操作触发 ActionInvoked");
        _toolbar = new ElInlineAiToolbar
        {
            Width = 378,
            Label = "AI",
            Margin = new Padding(0, 0, 0, 2),
        };
        _toolbar.Actions.Add(new ElInlineAction("polish", "润色"));
        _toolbar.Actions.Add(new ElInlineAction("translate", "翻译"));
        _toolbar.Actions.Add(new ElInlineAction("explain", "解释"));
        _toolbar.Actions.Add(new ElInlineAction("summarize", "总结"));
        _toolbar.ActionInvoked += (_, e) =>
        {
            _toolbarStatus.Text = $"ActionInvoked：{e.Action.Id} · {e.Action.Text}";
        };

        BuildLayout();
    }

    private void BuildLayout()
    {
        var row = new FlowLayoutPanel
        {
            Width = 852,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            BackColor = Color.Transparent,
            Margin = new Padding(0, 0, 0, 12),
        };
        var left = new FlowLayoutPanel
        {
            Width = 410,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            BackColor = Color.Transparent,
            Margin = new Padding(0, 0, 12, 0),
        };
        var right = new FlowLayoutPanel
        {
            Width = 410,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            BackColor = Color.Transparent,
            Margin = new Padding(0),
        };

        BuildArtifactCard(left);
        BuildPlanCard(left);
        BuildPickerCard(right);
        BuildMeterCard(right);
        BuildChipsCard(right);
        BuildToolbarCard(right);
        row.Controls.Add(left);
        row.Controls.Add(right);
        Body.Controls.Add(row);
        Body.SetFlowBreak(row, true);

        BuildUsageCard();
    }

    private void BuildArtifactCard(FlowLayoutPanel column)
    {
        var content = CreateNarrowCard(column, "ElArtifactCard · 产物卡片", "类型徽标（文件 / 图表 / 代码）、尺寸、预览块与下载事件。");
        content.Controls.Add(_artifact);
        var actions = CreateToolbar();
        var fileButton = new ElButton { Text = "文件", Width = 56, Margin = new Padding(0, 0, 6, 0) };
        fileButton.Click += (_, _) =>
        {
            _artifact.Kind = ElArtifactKind.File;
            _artifactStatus.Text = $"Kind = {_artifact.Kind}";
        };
        var chartButton = new ElButton { Text = "图表", Width = 56, Margin = new Padding(0, 0, 6, 0) };
        chartButton.Click += (_, _) =>
        {
            _artifact.Kind = ElArtifactKind.Chart;
            _artifactStatus.Text = $"Kind = {_artifact.Kind}";
        };
        var codeButton = new ElButton { Text = "代码", Width = 56, Margin = new Padding(0, 0, 6, 0) };
        codeButton.Click += (_, _) =>
        {
            _artifact.Kind = ElArtifactKind.Code;
            _artifactStatus.Text = $"Kind = {_artifact.Kind}";
        };
        actions.Controls.Add(fileButton);
        actions.Controls.Add(chartButton);
        actions.Controls.Add(codeButton);
        actions.Controls.Add(_artifactStatus);
        content.Controls.Add(actions);
    }

    private void BuildPlanCard(FlowLayoutPanel column)
    {
        var content = CreateNarrowCard(column, "ElAgentPlan · 任务计划", "步骤状态语义色、依赖说明；仅失败 / 跳过步骤可重新执行。");
        content.Controls.Add(_plan);
        var actions = CreateToolbar();
        var retryButton = new ElButton { Text = "重试失败步骤", Width = 110, Margin = new Padding(0, 0, 6, 0) };
        retryButton.Click += (_, _) =>
        {
            var target = _plan.Items.FirstOrDefault(step => step.IsRetryEnabled);
            if (target is null)
            {
                _planStatus.Text = "当前没有可重试的步骤";
                return;
            }

            _plan.Retry(target);
        };
        var resetButton = new ElButton { Text = "重置计划", Width = 84, Margin = new Padding(0, 0, 6, 0) };
        resetButton.Click += (_, _) =>
        {
            _fetchStep.Status = ElAgentStepStatus.Success;
            _fetchStep.DurationText = "0.8 秒";
            _testStep.Status = ElAgentStepStatus.Error;
            _testStep.DurationText = "1.4 秒";
            _deployStep.Status = ElAgentStepStatus.Skipped;
            _planStatus.Text = "计划已重置为初始状态";
        };
        actions.Controls.Add(retryButton);
        actions.Controls.Add(resetButton);
        actions.Controls.Add(_planStatus);
        content.Controls.Add(actions);
    }

    private void BuildPickerCard(FlowLayoutPanel column)
    {
        var content = CreateNarrowCard(column, "ElModelPicker · 模型选择器", "点击展开浮层；选中变化触发 SelectionChanged。");
        content.Controls.Add(_picker);
        var actions = CreateToolbar();
        var switchButton = new ElButton { Text = "切换模型", Width = 96, Margin = new Padding(0, 0, 6, 0) };
        switchButton.Click += (_, _) =>
        {
            if (_picker.Models.Count == 0)
            {
                return;
            }

            var current = _picker.SelectedModel is null ? -1 : _picker.Models.IndexOf(_picker.SelectedModel);
            _picker.SelectedModel = _picker.Models[(current + 1) % _picker.Models.Count];
        };
        actions.Controls.Add(switchButton);
        actions.Controls.Add(_pickerStatus);
        content.Controls.Add(actions);
    }

    private void BuildMeterCard(FlowLayoutPanel column)
    {
        var content = CreateNarrowCard(column, "ElContextMeter · 上下文用量", "按警告 / 危险阈值映射正常、警告与危险三态。");
        content.Controls.Add(_meter);
        var actions = CreateToolbar();
        var normalButton = new ElButton { Text = "正常", Width = 56, Margin = new Padding(0, 0, 6, 0) };
        normalButton.Click += (_, _) =>
        {
            _meter.Used = 51200;
            _meterStatus.Text = $"State = {_meter.State} · {_meter.PercentText}";
        };
        var warningButton = new ElButton { Text = "警告", Width = 56, Margin = new Padding(0, 0, 6, 0) };
        warningButton.Click += (_, _) =>
        {
            _meter.Used = 104320;
            _meterStatus.Text = $"State = {_meter.State} · {_meter.PercentText}";
        };
        var dangerButton = new ElButton { Text = "危险", Width = 56, Margin = new Padding(0, 0, 6, 0) };
        dangerButton.Click += (_, _) =>
        {
            _meter.Used = 121600;
            _meterStatus.Text = $"State = {_meter.State} · {_meter.PercentText}";
        };
        actions.Controls.Add(normalButton);
        actions.Controls.Add(warningButton);
        actions.Controls.Add(dangerButton);
        actions.Controls.Add(_meterStatus);
        content.Controls.Add(actions);
    }

    private void BuildChipsCard(FlowLayoutPanel column)
    {
        var content = CreateNarrowCard(column, "ElSuggestionChips · 快捷建议", "自动换行，点击触发 ItemClicked。");
        content.Controls.Add(_chips);
        content.Controls.Add(_chipsStatus);
    }

    private void BuildToolbarCard(FlowLayoutPanel column)
    {
        var content = CreateNarrowCard(column, "ElInlineAiToolbar · 内联操作", "点击操作触发 ActionInvoked。");
        content.Controls.Add(_toolbar);
        content.Controls.Add(_toolbarStatus);
    }

    private void BuildUsageCard()
    {
        var card = new FlowLayoutPanel
        {
            Width = 836,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            Padding = new Padding(14, 12, 14, 14),
            Margin = new Padding(0),
            BackColor = ElWinThemeManager.Current.Color("BgBase"),
        };
        var heading = new Label
        {
            Text = "原生用法",
            AutoSize = true,
            Font = new Font("Microsoft YaHei UI", 11.5f, FontStyle.Bold),
            Margin = new Padding(0, 0, 0, 8),
        };
        card.Controls.Add(heading);
        OnTheme(theme =>
        {
            card.BackColor = theme.Color("BgBase");
            heading.ForeColor = theme.Color("TextPrimary");
            card.Invalidate();
        });
        card.Paint += (_, e) =>
        {
            var theme = ElWinThemeManager.ResolveFor(card);
            using var pen = new Pen(theme.Color("BorderLight"));
            e.Graphics.DrawRectangle(pen, 0, 0, card.Width - 1, card.Height - 1);
        };
        var code = new Label
        {
            AutoSize = true,
            Font = new Font("Consolas", 9f),
            Margin = new Padding(0),
            Text = "var artifact = new ElArtifactCard { Title = \"营收趋势.png\", Kind = ElArtifactKind.Chart, Preview = \"…\" };\r\nartifact.DownloadRequested += (_, _) => Export();\r\nvar plan = new ElAgentPlan(); plan.Items.Add(new ElAgentStep(\"运行单元测试\", status: ElAgentStepStatus.Error)); plan.Retry(step);\r\nvar meter = new ElContextMeter { Limit = 128000, Used = 104320 }; // State = Warning\r\nvar picker = new ElModelPicker(); picker.Models.Add(new ElModelOption(\"ElPlus-Pro\", \"ElPlus\", \"128K · 推理增强\"));\r\nvar chips = new ElSuggestionChips(); chips.Items.Add(new ElSuggestionItem(\"总结这次变更\"));\r\nvar toolbar = new ElInlineAiToolbar(); toolbar.Actions.Add(new ElInlineAction(\"polish\", \"润色\"));",
        };
        OnTheme(theme => code.ForeColor = theme.Color("TextRegular"));
        card.Controls.Add(code);
        Body.Controls.Add(card);
        Body.SetFlowBreak(card, true);
    }

    private FlowLayoutPanel CreateNarrowCard(FlowLayoutPanel column, string heading, string description)
    {
        var card = new FlowLayoutPanel
        {
            Width = 410,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            Padding = new Padding(14, 10, 14, 10),
            Margin = new Padding(0, 0, 0, 8),
            BackColor = ElWinThemeManager.Current.Color("BgBase"),
        };
        var headingLabel = new Label
        {
            Text = heading,
            AutoSize = true,
            Font = new Font("Microsoft YaHei UI", 11.5f, FontStyle.Bold),
            Margin = new Padding(0, 0, 0, 2),
        };
        var descLabel = new Label
        {
            Text = description,
            AutoSize = true,
            MaximumSize = new Size(370, 0),
            Font = new Font("Microsoft YaHei UI", 9f),
            Margin = new Padding(0, 0, 0, 6),
        };
        var content = new FlowLayoutPanel
        {
            Width = 378,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            BackColor = Color.Transparent,
            Margin = new Padding(0),
        };
        card.Controls.Add(headingLabel);
        card.Controls.Add(descLabel);
        card.Controls.Add(content);
        OnTheme(theme =>
        {
            card.BackColor = theme.Color("BgBase");
            headingLabel.ForeColor = theme.Color("TextPrimary");
            descLabel.ForeColor = theme.Color("TextSecondary");
            card.Invalidate();
        });
        card.Paint += (_, e) =>
        {
            var theme = ElWinThemeManager.ResolveFor(card);
            using var pen = new Pen(theme.Color("BorderLight"));
            e.Graphics.DrawRectangle(pen, 0, 0, card.Width - 1, card.Height - 1);
        };
        column.Controls.Add(card);
        return content;
    }

    private static FlowLayoutPanel CreateToolbar() => new()
    {
        AutoSize = true,
        AutoSizeMode = AutoSizeMode.GrowAndShrink,
        FlowDirection = FlowDirection.LeftToRight,
        WrapContents = false,
        BackColor = Color.Transparent,
        Margin = new Padding(0),
    };

    private Label CreateStatusLabel(string text)
    {
        var label = new Label
        {
            Text = text,
            AutoSize = true,
            MaximumSize = new Size(200, 0),
            Font = new Font("Microsoft YaHei UI", 9f),
            Margin = new Padding(4, 4, 0, 0),
        };
        OnTheme(theme => label.ForeColor = theme.Color("TextSecondary"));
        return label;
    }
}
