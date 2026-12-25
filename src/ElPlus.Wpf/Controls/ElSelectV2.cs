using System.Collections;
using System.Windows;

namespace ElPlus;

/// <summary>
/// 虚拟化下拉选择 V2 入口，对应 Element Plus 的 <c>el-select-v2</c>。
/// 用法：<c>&lt;el:ElSelectV2 Data="{Binding Options}" DisplayMemberPath="Label" ValueMemberPath="Value" /&gt;</c>。
/// <para>
/// 复用 <see cref="ElSelect"/> 的虚拟化下拉面板（<c>VirtualizingStackPanel</c>）、单选 / 多选、过滤、
/// 远程搜索、分组与可清空能力，提供 V2 风格的 <see cref="Data"/> 属性别名（与 <see cref="ElSelect.ItemsSource"/> 同步）。
/// </para>
/// </summary>
public class ElSelectV2 : ElSelect
{
    /// <summary>选项数据源（对应 Element Plus SelectV2 的 <c>options</c> / <c>data</c>），默认 null；与 <see cref="ElSelect.ItemsSource"/> 同步。</summary>
    public static readonly DependencyProperty DataProperty = DependencyProperty.Register(
        nameof(Data),
        typeof(IEnumerable),
        typeof(ElSelectV2),
        new FrameworkPropertyMetadata(null, OnDataChanged));

    static ElSelectV2()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(ElSelectV2), new FrameworkPropertyMetadata(typeof(ElSelectV2)));
    }

    /// <summary>选项数据源（对应 Element Plus SelectV2 的 <c>options</c> / <c>data</c>），默认 null。</summary>
    public IEnumerable? Data
    {
        get => (IEnumerable?)GetValue(DataProperty);
        set => SetValue(DataProperty, value);
    }

    private static void OnDataChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var select = (ElSelectV2)d;
        if (!ReferenceEquals(select.ItemsSource, e.NewValue))
        {
            select.ItemsSource = e.NewValue as IEnumerable;
        }
    }
}
