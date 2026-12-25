using System.Collections;
using System.Windows;

namespace ElPlus;

/// <summary>
/// 虚拟化表格 V2 入口，对应 Element Plus 的 <c>el-table-v2</c>。
/// 用法：<c>&lt;el:ElTableV2 Data="{Binding Rows}"&gt;…列定义…&lt;/el:ElTableV2&gt;</c>。
/// <para>
/// 复用 <see cref="ElTable"/> 的行虚拟化面板（<c>IScrollInfo</c> + 容器回收）、固定列与列布局引擎，
/// 提供 V2 风格的 <see cref="Data"/> 属性别名；行为、事件、列定义与 <see cref="ElTable"/> 完全一致。
/// </para>
/// </summary>
public class ElTableV2 : ElTable
{
    /// <summary>数据源（对应 Element Plus TableV2 的 <c>data</c>），默认 null；与 <see cref="ElTable.ItemsSource"/> 同步。</summary>
    public static readonly DependencyProperty DataProperty = DependencyProperty.Register(
        nameof(Data),
        typeof(IEnumerable),
        typeof(ElTableV2),
        new FrameworkPropertyMetadata(null, OnDataChanged));

    static ElTableV2()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(ElTableV2), new FrameworkPropertyMetadata(typeof(ElTableV2)));
    }

    /// <summary>数据源（对应 Element Plus TableV2 的 <c>data</c>），默认 null。</summary>
    public IEnumerable? Data
    {
        get => (IEnumerable?)GetValue(DataProperty);
        set => SetValue(DataProperty, value);
    }

    private static void OnDataChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var table = (ElTableV2)d;
        if (!ReferenceEquals(table.ItemsSource, e.NewValue))
        {
            table.ItemsSource = e.NewValue as IEnumerable;
        }
    }
}
