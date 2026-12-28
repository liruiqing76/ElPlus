using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;

namespace ElPlus;

/// <summary>
/// 文本选区上的内联 AI 操作条：展示 AI 徽标与一组水平排列的快捷操作，点击触发 <see cref="ActionInvoked"/>。
/// <para>
/// 控件自身只负责外观与交互，不直接定位；宿主可把它放在选区旁，或作为 <see cref="OverlayManager"/> 浮层内容展示。
/// </para>
/// </summary>
[TemplatePart(Name = PartBorder, Type = typeof(Border))]
[TemplatePart(Name = PartActions, Type = typeof(ItemsControl))]
public class ElInlineAiToolbar : Control
{
    /// <summary>模板外框部件名。</summary>
    public const string PartBorder = "PART_Border";

    /// <summary>模板操作列表部件名。</summary>
    public const string PartActions = "PART_Actions";

    private readonly RoutedEventHandler _buttonClickHandler;

    static ElInlineAiToolbar()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(ElInlineAiToolbar), new FrameworkPropertyMetadata(typeof(ElInlineAiToolbar)));
    }

    /// <summary>初始化内联 AI 操作条并监听按钮点击。</summary>
    public ElInlineAiToolbar()
    {
        _buttonClickHandler = OnButtonClick;
        AddHandler(ButtonBase.ClickEvent, _buttonClickHandler);
    }

    /// <summary>左侧 AI 徽标文案，默认“AI”；null 或空白表示不展示徽标。</summary>
    public static readonly DependencyProperty LabelProperty = DependencyProperty.Register(
        nameof(Label),
        typeof(string),
        typeof(ElInlineAiToolbar),
        new FrameworkPropertyMetadata("AI"));

    /// <summary>左侧 AI 徽标文案。</summary>
    public string Label
    {
        get => (string)GetValue(LabelProperty);
        set => SetValue(LabelProperty, value);
    }

    /// <summary>内联操作集合（按顺序展示）。</summary>
    public ObservableCollection<ElInlineAction> Actions { get; } = new();

    /// <summary>用户触发某个内联操作时触发。</summary>
    public event EventHandler<ElInlineActionEventArgs>? ActionInvoked;

    /// <inheritdoc />
    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        _ = GetTemplateChild(PartBorder);
        _ = GetTemplateChild(PartActions);
    }

    private void OnButtonClick(object sender, RoutedEventArgs e)
    {
        if (e.OriginalSource is not DependencyObject source)
        {
            return;
        }

        var button = FindVisualParent<Button>(source);
        if (button?.DataContext is ElInlineAction action &&
            string.Equals(button.Tag as string, "action", StringComparison.Ordinal))
        {
            ActionInvoked?.Invoke(this, new ElInlineActionEventArgs(action));
            e.Handled = true;
        }
    }

    private static T? FindVisualParent<T>(DependencyObject node) where T : DependencyObject
    {
        for (var current = node; current is not null; current = VisualTreeHelper.GetParent(current))
        {
            if (current is T match)
            {
                return match;
            }
        }

        return null;
    }
}
