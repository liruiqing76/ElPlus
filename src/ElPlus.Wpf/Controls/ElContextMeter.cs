using System.Windows;
using System.Windows.Controls;

namespace ElPlus;

/// <summary>
/// AI 上下文用量计：以进度条与数值展示已用 / 上限 token 数，并按阈值切换正常 / 警告 / 危险状态。
/// <para>
/// 只读派生属性 <see cref="Ratio"/>、<see cref="State"/>、<see cref="DisplayText"/>、<see cref="PercentText"/>
/// 在 <see cref="Used"/>、<see cref="Limit"/> 与阈值变化时自动刷新；<see cref="Limit"/> 为 0 表示未设置上限。
/// </para>
/// </summary>
[TemplatePart(Name = PartBorder, Type = typeof(Border))]
[TemplatePart(Name = PartProgress, Type = typeof(ProgressBar))]
public class ElContextMeter : Control
{
    /// <summary>模板外框部件名。</summary>
    public const string PartBorder = "PART_Border";

    /// <summary>模板进度条部件名。</summary>
    public const string PartProgress = "PART_Progress";

    private static readonly DependencyPropertyKey RatioPropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(Ratio),
        typeof(double),
        typeof(ElContextMeter),
        new FrameworkPropertyMetadata(0d));

    private static readonly DependencyPropertyKey StatePropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(State),
        typeof(ElContextMeterState),
        typeof(ElContextMeter),
        new FrameworkPropertyMetadata(ElContextMeterState.Normal));

    private static readonly DependencyPropertyKey DisplayTextPropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(DisplayText),
        typeof(string),
        typeof(ElContextMeter),
        new FrameworkPropertyMetadata("0"));

    private static readonly DependencyPropertyKey PercentTextPropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(PercentText),
        typeof(string),
        typeof(ElContextMeter),
        new FrameworkPropertyMetadata("--"));

    /// <summary>只读依赖属性 <see cref="Ratio"/> 的标识。</summary>
    public static readonly DependencyProperty RatioProperty = RatioPropertyKey.DependencyProperty;

    /// <summary>只读依赖属性 <see cref="State"/> 的标识。</summary>
    public static readonly DependencyProperty StateProperty = StatePropertyKey.DependencyProperty;

    /// <summary>只读依赖属性 <see cref="DisplayText"/> 的标识。</summary>
    public static readonly DependencyProperty DisplayTextProperty = DisplayTextPropertyKey.DependencyProperty;

    /// <summary>只读依赖属性 <see cref="PercentText"/> 的标识。</summary>
    public static readonly DependencyProperty PercentTextProperty = PercentTextPropertyKey.DependencyProperty;

    /// <summary>标题，默认“上下文用量”。</summary>
    public static readonly DependencyProperty TitleProperty = DependencyProperty.Register(
        nameof(Title),
        typeof(string),
        typeof(ElContextMeter),
        new FrameworkPropertyMetadata("上下文用量"));

    /// <summary>已使用量（不能为负数），默认 0。</summary>
    public static readonly DependencyProperty UsedProperty = DependencyProperty.Register(
        nameof(Used),
        typeof(int),
        typeof(ElContextMeter),
        new FrameworkPropertyMetadata(0, OnMetricChanged), IsValidNonNegative);

    /// <summary>上限（不能为负数）；0 表示未设置上限，默认 0。</summary>
    public static readonly DependencyProperty LimitProperty = DependencyProperty.Register(
        nameof(Limit),
        typeof(int),
        typeof(ElContextMeter),
        new FrameworkPropertyMetadata(0, OnMetricChanged), IsValidNonNegative);

    /// <summary>警告阈值（占比 0–1），达到该比例进入 <see cref="ElContextMeterState.Warning"/>，默认 0.75。</summary>
    public static readonly DependencyProperty WarningThresholdProperty = DependencyProperty.Register(
        nameof(WarningThreshold),
        typeof(double),
        typeof(ElContextMeter),
        new FrameworkPropertyMetadata(0.75, OnMetricChanged));

    /// <summary>危险阈值（占比 0–1），达到该比例进入 <see cref="ElContextMeterState.Danger"/>，默认 0.9。</summary>
    public static readonly DependencyProperty DangerThresholdProperty = DependencyProperty.Register(
        nameof(DangerThreshold),
        typeof(double),
        typeof(ElContextMeter),
        new FrameworkPropertyMetadata(0.9, OnMetricChanged));

    static ElContextMeter()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(ElContextMeter), new FrameworkPropertyMetadata(typeof(ElContextMeter)));
    }

    /// <summary>初始化上下文用量计并刷新派生值。</summary>
    public ElContextMeter()
    {
        UpdateDerived();
    }

    /// <summary>标题。</summary>
    public string Title
    {
        get => (string)GetValue(TitleProperty);
        set => SetValue(TitleProperty, value);
    }

    /// <summary>已使用量，默认 0。</summary>
    public int Used
    {
        get => (int)GetValue(UsedProperty);
        set => SetValue(UsedProperty, value);
    }

    /// <summary>上限；0 表示未设置上限，默认 0。</summary>
    public int Limit
    {
        get => (int)GetValue(LimitProperty);
        set => SetValue(LimitProperty, value);
    }

    /// <summary>警告阈值（占比 0–1），默认 0.75。</summary>
    public double WarningThreshold
    {
        get => (double)GetValue(WarningThresholdProperty);
        set => SetValue(WarningThresholdProperty, value);
    }

    /// <summary>危险阈值（占比 0–1），默认 0.9。</summary>
    public double DangerThreshold
    {
        get => (double)GetValue(DangerThresholdProperty);
        set => SetValue(DangerThresholdProperty, value);
    }

    /// <summary>已用占比（0–1）；未设置上限时为 0，只读。</summary>
    public double Ratio => (double)GetValue(RatioProperty);

    /// <summary>当前用量状态，只读。</summary>
    public ElContextMeterState State => (ElContextMeterState)GetValue(StateProperty);

    /// <summary>用量展示文本（有上限时形如“86,400 / 128,000”，无上限时仅显示已用量），只读。</summary>
    public string DisplayText => (string)GetValue(DisplayTextProperty);

    /// <summary>百分比展示文本（有上限时形如“68%”，无上限时为“--”），只读。</summary>
    public string PercentText => (string)GetValue(PercentTextProperty);

    /// <inheritdoc />
    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        _ = GetTemplateChild(PartBorder);
        _ = GetTemplateChild(PartProgress);
    }

    private static bool IsValidNonNegative(object value) => value is int count && count >= 0;

    private static void OnMetricChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
        ((ElContextMeter)d).UpdateDerived();

    private void UpdateDerived()
    {
        var used = Used;
        var limit = Limit;
        var ratio = limit > 0 ? Math.Clamp((double)used / limit, 0d, 1d) : 0d;
        var state = limit <= 0
            ? ElContextMeterState.Normal
            : ratio >= DangerThreshold
                ? ElContextMeterState.Danger
                : ratio >= WarningThreshold
                    ? ElContextMeterState.Warning
                    : ElContextMeterState.Normal;
        var display = limit > 0 ? $"{used:N0} / {limit:N0}" : $"{used:N0}";
        var percent = limit > 0 ? $"{Math.Round(ratio * 100, MidpointRounding.AwayFromZero)}%" : "--";

        SetValue(RatioPropertyKey, ratio);
        SetValue(StatePropertyKey, state);
        SetValue(DisplayTextPropertyKey, display);
        SetValue(PercentTextPropertyKey, percent);
    }
}
