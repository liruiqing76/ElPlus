using System.Collections;
using System.Windows;
using System.Windows.Controls;

namespace ElPlus;

/// <summary>
/// Element Plus 风格列表框。用法：<c>&lt;el:ElListBox ItemsSource="{Binding Items}" SelectedItem="{Binding Selected}" /&gt;</c>。
/// <para>
/// 基于 WPF 原生 <see cref="ListBox"/>（保留选择、键盘导航、虚拟化），提供统一令牌样式与空状态文本。
/// </para>
/// </summary>
[TemplatePart(Name = PartRoot, Type = typeof(Border))]
[TemplatePart(Name = PartEmpty, Type = typeof(TextBlock))]
public class ElListBox : ListBox
{
    /// <summary>模板根元素部件名。</summary>
    public const string PartRoot = "PART_Root";

    /// <summary>空状态文本部件名。</summary>
    public const string PartEmpty = "PART_Empty";

    static ElListBox()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(ElListBox), new FrameworkPropertyMetadata(typeof(ElListBox)));
    }

    /// <summary>列表为空时显示的文本，默认 "暂无数据"。</summary>
    public static readonly DependencyProperty EmptyTextProperty = DependencyProperty.Register(
        nameof(EmptyText),
        typeof(string),
        typeof(ElListBox),
        new FrameworkPropertyMetadata("暂无数据"));

    /// <summary>控件尺寸；null 表示继承 <see cref="ElSizeScope"/> 作用域，默认 null。</summary>
    public static readonly DependencyProperty SizeProperty = ElSizeScope.AddOwner(typeof(ElListBox));

    /// <summary>列表为空时显示的文本，默认 "暂无数据"。</summary>
    public string? EmptyText
    {
        get => (string?)GetValue(EmptyTextProperty);
        set => SetValue(EmptyTextProperty, value);
    }

    /// <summary>
    /// 控件尺寸，对应 Element Plus 的 size；未设置（null）时继承 <see cref="ElSizeScope"/> 作用域，
    /// 最终回退到 <see cref="ElSize.Default"/>。
    /// </summary>
    public ElSize? Size
    {
        get => ElSizeScope.GetSize(this);
        set => ElSizeScope.SetSize(this, value);
    }

    /// <inheritdoc />
    protected override void OnItemsSourceChanged(IEnumerable oldValue, IEnumerable newValue)
    {
        base.OnItemsSourceChanged(oldValue, newValue);
        UpdateEmptyState();
    }

    /// <inheritdoc />
    protected override void OnItemsChanged(System.Collections.Specialized.NotifyCollectionChangedEventArgs e)
    {
        base.OnItemsChanged(e);
        UpdateEmptyState();
    }

    /// <inheritdoc />
    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        UpdateEmptyState();
    }

    private void UpdateEmptyState()
    {
        if (GetTemplateChild(PartEmpty) is not UIElement empty)
        {
            return;
        }

        var hasItems = Items.Count > 0;
        empty.Visibility = hasItems ? Visibility.Collapsed : Visibility.Visible;
    }
}
