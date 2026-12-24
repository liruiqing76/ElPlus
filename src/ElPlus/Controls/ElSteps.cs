using System.Collections.Specialized;
using System.Windows;
using System.Windows.Controls;

namespace ElPlus;

/// <summary>
/// Element Plus 风格步骤条。用法：
/// <c>&lt;el:ElSteps Active="1"&gt;&lt;el:ElStep Title="填写信息" /&gt;&lt;el:ElStep Title="确认" /&gt;&lt;/el:ElSteps&gt;</c>。
/// <para>
/// 对应 Element Plus <c>el-steps</c>：按 <see cref="Active"/> 自动计算每个步骤状态
/// （已完成 / 进行中 / 等待，可通过 <see cref="FinishStatus"/> 与 <see cref="ProcessStatus"/> 覆盖；
/// 显式设置了 <see cref="ElStep.Status"/> 的步骤保持其显式状态，不被 Active 覆盖），
/// 支持水平 / 垂直方向、简化模式（<see cref="Simple"/>）、居中对齐（<see cref="AlignCenter"/>）、
/// 步骤间距（<see cref="Space"/>）以及按状态自定义图标模板与步骤标题 / 描述模板。
/// </para>
/// </summary>
public class ElSteps : ItemsControl
{
    /// <summary>当前激活步骤索引（从 0 开始），默认 0。</summary>
    public static readonly DependencyProperty ActiveProperty = DependencyProperty.Register(
        nameof(Active), typeof(int), typeof(ElSteps),
        new FrameworkPropertyMetadata(0, OnSyncPropertyChanged));

    /// <summary>步骤条方向，默认 <see cref="ElStepsDirection.Horizontal"/>。</summary>
    public static readonly DependencyProperty DirectionProperty = DependencyProperty.Register(
        nameof(Direction), typeof(ElStepsDirection), typeof(ElSteps),
        new FrameworkPropertyMetadata(ElStepsDirection.Horizontal, OnSyncPropertyChanged));

    /// <summary>已完成步骤使用的状态，默认 <see cref="ElStepStatus.Finish"/>。</summary>
    public static readonly DependencyProperty FinishStatusProperty = DependencyProperty.Register(
        nameof(FinishStatus), typeof(ElStepStatus), typeof(ElSteps),
        new FrameworkPropertyMetadata(ElStepStatus.Finish, OnSyncPropertyChanged));

    /// <summary>当前步骤使用的状态，默认 <see cref="ElStepStatus.Process"/>。</summary>
    public static readonly DependencyProperty ProcessStatusProperty = DependencyProperty.Register(
        nameof(ProcessStatus), typeof(ElStepStatus), typeof(ElSteps),
        new FrameworkPropertyMetadata(ElStepStatus.Process, OnSyncPropertyChanged));

    /// <summary>是否使用简化模式（仅标题与箭头），默认 false。</summary>
    public static readonly DependencyProperty SimpleProperty = DependencyProperty.Register(
        nameof(Simple), typeof(bool), typeof(ElSteps), new FrameworkPropertyMetadata(false));

    /// <summary>水平模式下是否将标题与描述居中对齐，默认 false。</summary>
    public static readonly DependencyProperty AlignCenterProperty = DependencyProperty.Register(
        nameof(AlignCenter), typeof(bool), typeof(ElSteps), new FrameworkPropertyMetadata(false));

    /// <summary>步骤之间的额外间距（DIP）；<see cref="double.NaN"/> 表示使用默认紧凑布局，默认 <see cref="double.NaN"/>。</summary>
    public static readonly DependencyProperty SpaceProperty = DependencyProperty.Register(
        nameof(Space), typeof(double), typeof(ElSteps),
        new FrameworkPropertyMetadata(double.NaN, OnSyncPropertyChanged));

    /// <summary>已完成状态的自定义图标模板（DataContext 为 <see cref="ElStep"/>），默认 null。</summary>
    public static readonly DependencyProperty FinishIconTemplateProperty = DependencyProperty.Register(
        nameof(FinishIconTemplate), typeof(DataTemplate), typeof(ElSteps),
        new FrameworkPropertyMetadata(null, OnSyncPropertyChanged));

    /// <summary>进行中状态的自定义图标模板，默认 null。</summary>
    public static readonly DependencyProperty ProcessIconTemplateProperty = DependencyProperty.Register(
        nameof(ProcessIconTemplate), typeof(DataTemplate), typeof(ElSteps),
        new FrameworkPropertyMetadata(null, OnSyncPropertyChanged));

    /// <summary>错误状态的自定义图标模板，默认 null。</summary>
    public static readonly DependencyProperty ErrorIconTemplateProperty = DependencyProperty.Register(
        nameof(ErrorIconTemplate), typeof(DataTemplate), typeof(ElSteps),
        new FrameworkPropertyMetadata(null, OnSyncPropertyChanged));

    /// <summary>等待状态的自定义图标模板，默认 null。</summary>
    public static readonly DependencyProperty WaitIconTemplateProperty = DependencyProperty.Register(
        nameof(WaitIconTemplate), typeof(DataTemplate), typeof(ElSteps),
        new FrameworkPropertyMetadata(null, OnSyncPropertyChanged));

    private static readonly DependencyPropertyKey StepSpacingPropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(StepSpacing), typeof(Thickness), typeof(ElSteps), new FrameworkPropertyMetadata(default(Thickness)));

    /// <summary>由 <see cref="Space"/> 与 <see cref="Direction"/> 推导出的条目间距（只读），默认 0。</summary>
    public static readonly DependencyProperty StepSpacingProperty = StepSpacingPropertyKey.DependencyProperty;

    static ElSteps()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(ElSteps), new FrameworkPropertyMetadata(typeof(ElSteps)));
    }

    /// <summary>初始化步骤条并监听加载事件以应用间距。</summary>
    public ElSteps()
    {
        Loaded += (_, _) => SyncSteps();
    }

    /// <summary>当前激活步骤索引（从 0 开始），默认 0。</summary>
    public int Active
    {
        get => (int)GetValue(ActiveProperty);
        set => SetValue(ActiveProperty, value);
    }

    /// <summary>步骤条方向，默认 <see cref="ElStepsDirection.Horizontal"/>。</summary>
    public ElStepsDirection Direction
    {
        get => (ElStepsDirection)GetValue(DirectionProperty);
        set => SetValue(DirectionProperty, value);
    }

    /// <summary>已完成步骤使用的状态，默认 <see cref="ElStepStatus.Finish"/>。</summary>
    public ElStepStatus FinishStatus
    {
        get => (ElStepStatus)GetValue(FinishStatusProperty);
        set => SetValue(FinishStatusProperty, value);
    }

    /// <summary>当前步骤使用的状态，默认 <see cref="ElStepStatus.Process"/>。</summary>
    public ElStepStatus ProcessStatus
    {
        get => (ElStepStatus)GetValue(ProcessStatusProperty);
        set => SetValue(ProcessStatusProperty, value);
    }

    /// <summary>是否使用简化模式，默认 false。</summary>
    public bool Simple
    {
        get => (bool)GetValue(SimpleProperty);
        set => SetValue(SimpleProperty, value);
    }

    /// <summary>水平模式下是否居中对齐标题与描述，默认 false。</summary>
    public bool AlignCenter
    {
        get => (bool)GetValue(AlignCenterProperty);
        set => SetValue(AlignCenterProperty, value);
    }

    /// <summary>步骤之间的额外间距（DIP），默认 <see cref="double.NaN"/>。</summary>
    public double Space
    {
        get => (double)GetValue(SpaceProperty);
        set => SetValue(SpaceProperty, value);
    }

    /// <summary>已完成状态的自定义图标模板，默认 null。</summary>
    public DataTemplate? FinishIconTemplate
    {
        get => (DataTemplate?)GetValue(FinishIconTemplateProperty);
        set => SetValue(FinishIconTemplateProperty, value);
    }

    /// <summary>进行中状态的自定义图标模板，默认 null。</summary>
    public DataTemplate? ProcessIconTemplate
    {
        get => (DataTemplate?)GetValue(ProcessIconTemplateProperty);
        set => SetValue(ProcessIconTemplateProperty, value);
    }

    /// <summary>错误状态的自定义图标模板，默认 null。</summary>
    public DataTemplate? ErrorIconTemplate
    {
        get => (DataTemplate?)GetValue(ErrorIconTemplateProperty);
        set => SetValue(ErrorIconTemplateProperty, value);
    }

    /// <summary>等待状态的自定义图标模板，默认 null。</summary>
    public DataTemplate? WaitIconTemplate
    {
        get => (DataTemplate?)GetValue(WaitIconTemplateProperty);
        set => SetValue(WaitIconTemplateProperty, value);
    }

    /// <summary>由 <see cref="Space"/> 与 <see cref="Direction"/> 推导出的条目间距（只读）。</summary>
    public Thickness StepSpacing => (Thickness)GetValue(StepSpacingProperty);

    /// <inheritdoc />
    protected override void OnItemsChanged(NotifyCollectionChangedEventArgs e)
    {
        base.OnItemsChanged(e);
        SyncSteps();
    }

    private void SyncSteps()
    {
        var space = double.IsNaN(Space) || Space <= 0d ? 0d : Space;
        var spacing = Direction == ElStepsDirection.Vertical
            ? new Thickness(0d, 0d, 0d, space)
            : new Thickness(0d, 0d, space, 0d);
        SetValue(StepSpacingPropertyKey, spacing);

        var steps = Items.OfType<ElStep>().ToList();
        for (var i = 0; i < steps.Count; i++)
        {
            var step = steps[i];
            step.Index = i;
            step.Number = i + 1;
            step.IsFirst = i == 0;
            step.IsLast = i == steps.Count - 1;
            if (!step.IsStatusExplicit)
            {
                step.ApplyDerivedStatus(i < Active ? FinishStatus : i == Active ? ProcessStatus : ElStepStatus.Wait);
            }

            var statusTemplate = step.Status switch
            {
                ElStepStatus.Finish or ElStepStatus.Success => FinishIconTemplate,
                ElStepStatus.Process => ProcessIconTemplate,
                ElStepStatus.Error => ErrorIconTemplate,
                _ => WaitIconTemplate,
            };
            step.StatusIconTemplate = step.IconTemplate ?? statusTemplate;
            step.HasCustomIcon = step.StatusIconTemplate is not null;
        }
    }

    private static void OnSyncPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
        ((ElSteps)d).SyncSteps();
}
