using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;

namespace ElPlus;

/// <summary>
/// AI 快捷建议指令组：展示标题与可换行排列的指令 chip，点击 chip 触发 <see cref="ItemClicked"/>。
/// <para>
/// 每个 chip 由 <see cref="ElSuggestionItem"/> 描述；<see cref="Header"/> 为空时自动隐藏标题。
/// </para>
/// </summary>
[TemplatePart(Name = PartBorder, Type = typeof(Border))]
[TemplatePart(Name = PartItems, Type = typeof(ItemsControl))]
public class ElSuggestionChips : Control
{
    /// <summary>模板外框部件名。</summary>
    public const string PartBorder = "PART_Border";

    /// <summary>模板建议列表部件名。</summary>
    public const string PartItems = "PART_Items";

    private readonly RoutedEventHandler _buttonClickHandler;

    static ElSuggestionChips()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(ElSuggestionChips), new FrameworkPropertyMetadata(typeof(ElSuggestionChips)));
    }

    /// <summary>初始化快捷建议指令组并监听按钮点击。</summary>
    public ElSuggestionChips()
    {
        _buttonClickHandler = OnButtonClick;
        AddHandler(ButtonBase.ClickEvent, _buttonClickHandler);
    }

    /// <summary>分组标题，默认“试试这样问”；null 或空白表示不展示标题。</summary>
    public static readonly DependencyProperty HeaderProperty = DependencyProperty.Register(
        nameof(Header),
        typeof(string),
        typeof(ElSuggestionChips),
        new FrameworkPropertyMetadata("试试这样问"));

    /// <summary>分组标题。</summary>
    public string Header
    {
        get => (string)GetValue(HeaderProperty);
        set => SetValue(HeaderProperty, value);
    }

    /// <summary>建议指令集合（按顺序展示）。</summary>
    public ObservableCollection<ElSuggestionItem> Items { get; } = new();

    /// <summary>用户点击建议指令时触发。</summary>
    public event EventHandler<ElSuggestionEventArgs>? ItemClicked;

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
        if (button?.DataContext is ElSuggestionItem item &&
            string.Equals(button.Tag as string, "suggestion", StringComparison.Ordinal))
        {
            ItemClicked?.Invoke(this, new ElSuggestionEventArgs(item));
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
