using System.Collections.Specialized;
using System.Windows;
using System.Windows.Controls;

namespace ElPlus;

/// <summary>
/// Element Plus 风格步骤条。用法：
/// <c>&lt;el:ElSteps Active="1"&gt;&lt;el:ElStep Title="填写信息" /&gt;&lt;el:ElStep Title="确认" /&gt;&lt;/el:ElSteps&gt;</c>。
/// <para>
/// 对应 Element Plus <c>el-steps</c>：按 <see cref="Active"/> 自动计算每个步骤状态
/// （已完成 / 进行中 / 等待，可通过 <see cref="FinishStatus"/> 与 <see cref="ProcessStatus"/> 覆盖），
/// 支持水平 / 垂直方向（<see cref="Direction"/>）。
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
        nameof(Direction), typeof(ElStepsDirection), typeof(ElSteps), new FrameworkPropertyMetadata(ElStepsDirection.Horizontal));

    /// <summary>已完成步骤使用的状态，默认 <see cref="ElStepStatus.Finish"/>。</summary>
    public static readonly DependencyProperty FinishStatusProperty = DependencyProperty.Register(
        nameof(FinishStatus), typeof(ElStepStatus), typeof(ElSteps),
        new FrameworkPropertyMetadata(ElStepStatus.Finish, OnSyncPropertyChanged));

    /// <summary>当前步骤使用的状态，默认 <see cref="ElStepStatus.Process"/>。</summary>
    public static readonly DependencyProperty ProcessStatusProperty = DependencyProperty.Register(
        nameof(ProcessStatus), typeof(ElStepStatus), typeof(ElSteps),
        new FrameworkPropertyMetadata(ElStepStatus.Process, OnSyncPropertyChanged));

    static ElSteps()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(ElSteps), new FrameworkPropertyMetadata(typeof(ElSteps)));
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

    /// <inheritdoc />
    protected override void OnItemsChanged(NotifyCollectionChangedEventArgs e)
    {
        base.OnItemsChanged(e);
        SyncSteps();
    }

    private void SyncSteps()
    {
        var steps = Items.OfType<ElStep>().ToList();
        for (var i = 0; i < steps.Count; i++)
        {
            var step = steps[i];
            step.Index = i;
            step.Number = i + 1;
            step.IsFirst = i == 0;
            step.IsLast = i == steps.Count - 1;
            step.Status = i < Active ? FinishStatus : i == Active ? ProcessStatus : ElStepStatus.Wait;
        }
    }

    private static void OnSyncPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
        ((ElSteps)d).SyncSteps();
}
