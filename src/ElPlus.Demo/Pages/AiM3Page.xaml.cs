using System.Windows;
using System.Windows.Controls;
using ElPlus;

namespace ElPlus.Demo.Pages;

public partial class AiM3Page : UserControl
{
    private ElAgentStep _fetchStep = null!;
    private ElAgentStep _testStep = null!;
    private ElAgentStep _deployStep = null!;

    public AiM3Page()
    {
        InitializeComponent();
        SeedArtifact();
        SeedPlan();
        SeedMeter();
        SeedModels();
        SeedSuggestions();
        SeedToolbar();
    }

    private void SeedArtifact()
    {
        ArtifactDemo.Kind = ElArtifactKind.Chart;
        ArtifactDemo.Title = "营收趋势.png";
        ArtifactDemo.Subtitle = "近 12 个月 · 按季度汇总";
        ArtifactDemo.Preview = "Q1 128  Q2 164  Q3 192  Q4 231  (+22%)";
        ArtifactDemo.SizeText = "860 KB";
        ArtifactDemo.DownloadText = "导出";
        ArtifactEventText.Text = "点击“导出”触发 DownloadRequested";
    }

    private void SeedPlan()
    {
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
        PlanDemo.Items.Add(_fetchStep);
        PlanDemo.Items.Add(_testStep);
        PlanDemo.Items.Add(_deployStep);
        PlanEventText.Text = "点击失败步骤的“重新执行”";
    }

    private void SeedMeter()
    {
        MeterDemo.Title = "上下文用量 · 会话 #42";
        MeterDemo.Limit = 128000;
        MeterDemo.Used = 104320;
        MeterEventText.Text = $"State = {MeterDemo.State} · {MeterDemo.PercentText}";
    }

    private void SeedModels()
    {
        PickerDemo.Models.Add(new ElModelOption("ElPlus-Flash", "ElPlus", "32K · 快速"));
        PickerDemo.Models.Add(new ElModelOption("ElPlus-Pro", "ElPlus", "128K · 推理增强"));
        PickerDemo.Models.Add(new ElModelOption("DeepSeek", "DeepSeek", "64K · 通用"));
        PickerDemo.Models.Add(new ElModelOption("GPT-4o mini", "OpenAI", "128K · 多模态"));
        PickerDemo.SelectedModel = PickerDemo.Models[1];
        PickerEventText.Text = $"已选择：{PickerDemo.DisplayText}";
    }

    private void SeedSuggestions()
    {
        ChipsDemo.Header = "试试这样问";
        ChipsDemo.Items.Add(new ElSuggestionItem("总结这次变更", "按文件归纳 M3 交付内容"));
        ChipsDemo.Items.Add(new ElSuggestionItem("解释这段代码", "逐行说明实现思路"));
        ChipsDemo.Items.Add(new ElSuggestionItem("生成单元测试", "覆盖边界与异常路径"));
        ChipsDemo.Items.Add(new ElSuggestionItem("检查主题令牌", "确认无硬编码颜色"));
        ChipsDemo.Items.Add(new ElSuggestionItem("写发布说明", "生成 CHANGELOG 摘要"));
    }

    private void SeedToolbar()
    {
        ToolbarDemo.Label = "AI";
        ToolbarDemo.Actions.Add(new ElInlineAction("polish", "润色"));
        ToolbarDemo.Actions.Add(new ElInlineAction("translate", "翻译"));
        ToolbarDemo.Actions.Add(new ElInlineAction("explain", "解释"));
        ToolbarDemo.Actions.Add(new ElInlineAction("summarize", "总结"));
    }

    private void OnArtifactDownload(object? sender, EventArgs e)
    {
        ArtifactEventText.Text = $"DownloadRequested：{ArtifactDemo.Title}";
    }

    private void OnKindFile(object sender, RoutedEventArgs e)
    {
        ArtifactDemo.Kind = ElArtifactKind.File;
        ArtifactEventText.Text = $"Kind = {ArtifactDemo.Kind}";
    }

    private void OnKindChart(object sender, RoutedEventArgs e)
    {
        ArtifactDemo.Kind = ElArtifactKind.Chart;
        ArtifactEventText.Text = $"Kind = {ArtifactDemo.Kind}";
    }

    private void OnKindCode(object sender, RoutedEventArgs e)
    {
        ArtifactDemo.Kind = ElArtifactKind.Code;
        ArtifactEventText.Text = $"Kind = {ArtifactDemo.Kind}";
    }

    private void OnStepRetry(object? sender, ElAgentStepEventArgs e)
    {
        PlanEventText.Text = $"StepRetryRequested：{e.Step.Title}";
    }

    private void OnRetryFailed(object sender, RoutedEventArgs e)
    {
        var target = PlanDemo.Items.FirstOrDefault(step => step.IsRetryEnabled);
        if (target is null)
        {
            PlanEventText.Text = "当前没有可重试的步骤";
            return;
        }

        PlanDemo.Retry(target);
    }

    private void OnResetPlan(object sender, RoutedEventArgs e)
    {
        _fetchStep.Status = ElAgentStepStatus.Success;
        _fetchStep.DurationText = "0.8 秒";
        _testStep.Status = ElAgentStepStatus.Error;
        _testStep.DurationText = "1.4 秒";
        _deployStep.Status = ElAgentStepStatus.Skipped;
        PlanEventText.Text = "计划已重置为初始状态";
    }

    private void OnMeterNormal(object sender, RoutedEventArgs e)
    {
        MeterDemo.Used = 51200;
        MeterEventText.Text = $"State = {MeterDemo.State} · {MeterDemo.PercentText}";
    }

    private void OnMeterWarning(object sender, RoutedEventArgs e)
    {
        MeterDemo.Used = 104320;
        MeterEventText.Text = $"State = {MeterDemo.State} · {MeterDemo.PercentText}";
    }

    private void OnMeterDanger(object sender, RoutedEventArgs e)
    {
        MeterDemo.Used = 121600;
        MeterEventText.Text = $"State = {MeterDemo.State} · {MeterDemo.PercentText}";
    }

    private void OnModelChanged(object? sender, EventArgs e)
    {
        PickerEventText.Text = $"SelectionChanged：{PickerDemo.DisplayText} · {PickerDemo.DisplayDetail}";
    }

    private void OnSwitchModel(object sender, RoutedEventArgs e)
    {
        if (PickerDemo.Models.Count == 0)
        {
            return;
        }

        var current = PickerDemo.SelectedModel is null ? -1 : PickerDemo.Models.IndexOf(PickerDemo.SelectedModel);
        PickerDemo.SelectedModel = PickerDemo.Models[(current + 1) % PickerDemo.Models.Count];
    }

    private void OnSuggestionClicked(object? sender, ElSuggestionEventArgs e)
    {
        ChipsEventText.Text = $"ItemClicked：{e.Suggestion.Text}";
    }

    private void OnActionInvoked(object? sender, ElInlineActionEventArgs e)
    {
        ToolbarEventText.Text = $"ActionInvoked：{e.Action.Id} · {e.Action.Text}";
    }
}
