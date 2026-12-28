using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;

namespace ElPlus;

/// <summary>
/// AI 推理 / 执行轨迹：默认折叠的头部（标题、摘要、运行中指示）与可展开的步骤列表。
/// <para>
/// 每个步骤由 <see cref="ElReasoningStep"/> 描述，状态（待处理 / 进行中 / 成功 / 失败 / 跳过）在样式里映射到语义色；
/// 点击头部或键盘 Space / Enter 切换 <see cref="IsExpanded"/>，变化时触发 <see cref="ExpandedChanged"/>。
/// </para>
/// </summary>
[TemplatePart(Name = PartBorder, Type = typeof(Border))]
[TemplatePart(Name = PartHeaderToggle, Type = typeof(System.Windows.Controls.Primitives.ToggleButton))]
[TemplatePart(Name = PartBody, Type = typeof(Border))]
[TemplatePart(Name = PartSteps, Type = typeof(ItemsControl))]
public class ElReasoningTrace : Control
{
    /// <summary>模板外框部件名。</summary>
    public const string PartBorder = "PART_Border";

    /// <summary>模板头部展开切换部件名。</summary>
    public const string PartHeaderToggle = "PART_HeaderToggle";

    /// <summary>模板步骤区域部件名。</summary>
    public const string PartBody = "PART_Body";

    /// <summary>模板步骤列表部件名。</summary>
    public const string PartSteps = "PART_Steps";

    /// <summary>头部标题，默认“思考过程”。</summary>
    public static readonly DependencyProperty TitleProperty = DependencyProperty.Register(
        nameof(Title),
        typeof(string),
        typeof(ElReasoningTrace),
        new FrameworkPropertyMetadata("思考过程"));

    /// <summary>头部摘要（如“共 3 步 · 1.8 秒”），默认空字符串（不显示）。</summary>
    public static readonly DependencyProperty SummaryProperty = DependencyProperty.Register(
        nameof(Summary),
        typeof(string),
        typeof(ElReasoningTrace),
        new FrameworkPropertyMetadata(string.Empty));

    /// <summary>是否展开步骤列表（双向绑定默认开启），默认 false。</summary>
    public static readonly DependencyProperty IsExpandedProperty = DependencyProperty.Register(
        nameof(IsExpanded),
        typeof(bool),
        typeof(ElReasoningTrace),
        new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnIsExpandedChanged));

    /// <summary>是否正在执行，默认 false；为 true 时头部显示主色运行指示点。</summary>
    public static readonly DependencyProperty IsRunningProperty = DependencyProperty.Register(
        nameof(IsRunning),
        typeof(bool),
        typeof(ElReasoningTrace),
        new FrameworkPropertyMetadata(false));

    static ElReasoningTrace()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(ElReasoningTrace), new FrameworkPropertyMetadata(typeof(ElReasoningTrace)));
    }

    /// <summary>推理 / 执行步骤集合（按顺序展示）。</summary>
    public ObservableCollection<ElReasoningStep> Items { get; } = new();

    /// <summary>头部标题，默认“思考过程”。</summary>
    public string Title
    {
        get => (string?)GetValue(TitleProperty) ?? string.Empty;
        set => SetValue(TitleProperty, value ?? string.Empty);
    }

    /// <summary>头部摘要，默认空字符串（不显示）。</summary>
    public string Summary
    {
        get => (string?)GetValue(SummaryProperty) ?? string.Empty;
        set => SetValue(SummaryProperty, value ?? string.Empty);
    }

    /// <summary>是否展开步骤列表，默认 false。</summary>
    public bool IsExpanded
    {
        get => (bool)GetValue(IsExpandedProperty);
        set => SetValue(IsExpandedProperty, value);
    }

    /// <summary>是否正在执行，默认 false。</summary>
    public bool IsRunning
    {
        get => (bool)GetValue(IsRunningProperty);
        set => SetValue(IsRunningProperty, value);
    }

    /// <summary>展开状态变化时触发。</summary>
    public event EventHandler? ExpandedChanged;

    /// <inheritdoc />
    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        _ = GetTemplateChild(PartBorder);
        _ = GetTemplateChild(PartHeaderToggle);
        _ = GetTemplateChild(PartBody);
        _ = GetTemplateChild(PartSteps);
    }

    private static void OnIsExpandedChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((ElReasoningTrace)d).ExpandedChanged?.Invoke(d, EventArgs.Empty);
    }
}
