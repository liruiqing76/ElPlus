using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;

namespace ElPlus;

/// <summary>
/// AI 引用来源列表：逐条展示编号、标题、域名、摘要与跳转指示；点击条目触发 <see cref="ItemClicked"/>。
/// <para>
/// 控件只负责展示与事件，不会自行打开 URL；由消费方根据 <see cref="ElCitationItem.Url"/> 决定打开方式。
/// </para>
/// </summary>
[TemplatePart(Name = PartBorder, Type = typeof(Border))]
[TemplatePart(Name = PartItems, Type = typeof(ItemsControl))]
public class ElCitationList : Control
{
    /// <summary>模板外框部件名。</summary>
    public const string PartBorder = "PART_Border";

    /// <summary>模板引用列表部件名。</summary>
    public const string PartItems = "PART_Items";

    private readonly RoutedEventHandler _buttonClickHandler;

    static ElCitationList()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(ElCitationList), new FrameworkPropertyMetadata(typeof(ElCitationList)));
    }

    /// <summary>初始化引用来源列表。</summary>
    public ElCitationList()
    {
        _buttonClickHandler = OnButtonClick;
        AddHandler(ButtonBase.ClickEvent, _buttonClickHandler);
    }

    /// <summary>引用来源集合（按展示顺序）。</summary>
    public ObservableCollection<ElCitationItem> Items { get; } = new();

    /// <summary>用户点击引用条目时触发。</summary>
    public event EventHandler<ElCitationEventArgs>? ItemClicked;

    /// <inheritdoc />
    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        _ = GetTemplateChild(PartBorder);
        _ = GetTemplateChild(PartItems);
    }

    private void OnButtonClick(object sender, RoutedEventArgs e)
    {
        if (e.OriginalSource is not DependencyObject source)
        {
            return;
        }

        var button = FindVisualParent<Button>(source);
        if (button?.DataContext is ElCitationItem item)
        {
            ItemClicked?.Invoke(this, new ElCitationEventArgs(item));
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
