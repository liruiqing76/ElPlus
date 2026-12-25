using System.Reflection;

namespace ElPlus;

/// <summary>单列的布局结果：左偏移、宽度与固定偏移。</summary>
public sealed class ElTableColumnLayout
{
    /// <summary>对应的列定义；选择列时为 null。</summary>
    public ElTableColumn? Column { get; init; }

    /// <summary>是否为内置选择列。</summary>
    public bool IsSelection { get; init; }

    /// <summary>列左边缘相对表格内容左边缘的偏移（DIP）。</summary>
    public double Left { get; init; }

    /// <summary>列宽（DIP）。</summary>
    public double Width { get; init; }

    /// <summary>固定方向。</summary>
    public ElTableColumnFixed Fixed { get; init; }

    /// <summary>固定列相对固定层的偏移（DIP）：左固定列等于 <see cref="Left"/>，右固定列为 <see cref="ElTableLayoutResult.TotalWidth"/> - (Left + Width)，非固定列为 0。</summary>
    public double FixedOffset { get; init; }
}

/// <summary>整张表的布局结果。</summary>
public sealed class ElTableLayoutResult
{
    /// <summary>按从左到右顺序排列的列布局。</summary>
    public IReadOnlyList<ElTableColumnLayout> Columns { get; init; } = Array.Empty<ElTableColumnLayout>();

    /// <summary>所有列宽之和（DIP），也是横向滚动范围。</summary>
    public double TotalWidth { get; init; }

    /// <summary>左侧固定列总宽（DIP）。</summary>
    public double FixedLeftWidth { get; init; }

    /// <summary>右侧固定列总宽（DIP）。</summary>
    public double FixedRightWidth { get; init; }
}

/// <summary>
/// 表格纯函数引擎：列宽计算（固定 / 自适应 / 最小最大约束）与单元格取值。
/// 不依赖任何可视元素，便于单元测试与复用。
/// </summary>
public static class ElTableLayout
{
    /// <summary>默认最小列宽（DIP）。</summary>
    public const double DefaultMinWidth = 80d;

    /// <summary>默认选择列宽（DIP）。</summary>
    public const double DefaultSelectionWidth = 48d;

    /// <summary>
    /// 计算列布局。
    /// 规则：显式宽度列按 <see cref="ElTableColumn.MinWidth"/> / <see cref="ElTableColumn.MaxWidth"/> 夹取；
    /// 自适应列（Width 为 NaN 或 ≤ 0）均分剩余宽度且不小于最小列宽；若总宽小于可用宽度且没有自适应列，则保持原宽。
    /// </summary>
    /// <param name="columns">列定义集合（隐藏列会被跳过）。</param>
    /// <param name="availableWidth">表格可视宽度（DIP）；≤ 0 时视为未知，自适应列取最小列宽。</param>
    /// <param name="showSelection">是否在左侧插入选择列（选择列固定在左侧）。</param>
    /// <param name="selectionWidth">选择列宽度（DIP）。</param>
    public static ElTableLayoutResult Compute(
        IReadOnlyList<ElTableColumn>? columns,
        double availableWidth,
        bool showSelection = false,
        double selectionWidth = DefaultSelectionWidth)
    {
        var result = new List<ElTableColumnLayout>();
        var visible = new List<ElTableColumn>();
        if (columns is not null)
        {
            CollectLeaves(columns, visible);
        }

        var selection = showSelection ? Math.Max(0d, selectionWidth) : 0d;
        var fixedSum = selection;
        var autoColumns = new List<ElTableColumn>();
        var widths = new double[visible.Count];
        for (var i = 0; i < visible.Count; i++)
        {
            var column = visible[i];
            if (IsAutoWidth(column.Width))
            {
                autoColumns.Add(column);
                widths[i] = 0d;
            }
            else
            {
                widths[i] = ClampExplicitWidth(column.Width, column);
                fixedSum += widths[i];
            }
        }

        if (autoColumns.Count > 0)
        {
            var remaining = availableWidth > 0d ? Math.Max(0d, availableWidth - fixedSum) : 0d;
            var share = remaining / autoColumns.Count;
            for (var i = 0; i < visible.Count; i++)
            {
                if (IsAutoWidth(visible[i].Width))
                {
                    widths[i] = ClampWidth(Math.Max(share, MinOf(visible[i])), visible[i]);
                }
            }
        }

        var left = 0d;
        if (showSelection)
        {
            result.Add(new ElTableColumnLayout
            {
                IsSelection = true,
                Left = 0d,
                Width = selection,
                Fixed = ElTableColumnFixed.Left,
                FixedOffset = 0d,
            });
            left += selection;
        }

        for (var i = 0; i < visible.Count; i++)
        {
            var column = visible[i];
            result.Add(new ElTableColumnLayout
            {
                Column = column,
                Left = left,
                Width = widths[i],
                Fixed = column.Fixed,
                FixedOffset = 0d,
            });
            left += widths[i];
        }

        var total = left;
        var fixedLeft = 0d;
        var fixedRight = 0d;
        for (var i = 0; i < result.Count; i++)
        {
            var item = result[i];
            switch (item.Fixed)
            {
                case ElTableColumnFixed.Left:
                    result[i] = new ElTableColumnLayout
                    {
                        Column = item.Column,
                        IsSelection = item.IsSelection,
                        Left = item.Left,
                        Width = item.Width,
                        Fixed = item.Fixed,
                        FixedOffset = item.Left,
                    };
                    fixedLeft += item.Width;
                    break;
                case ElTableColumnFixed.Right:
                    result[i] = new ElTableColumnLayout
                    {
                        Column = item.Column,
                        IsSelection = item.IsSelection,
                        Left = item.Left,
                        Width = item.Width,
                        Fixed = item.Fixed,
                        FixedOffset = total - (item.Left + item.Width),
                    };
                    fixedRight += item.Width;
                    break;
            }
        }

        return new ElTableLayoutResult
        {
            Columns = result,
            TotalWidth = total,
            FixedLeftWidth = fixedLeft,
            FixedRightWidth = fixedRight,
        };
    }

    private static void CollectLeaves(IEnumerable<ElTableColumn> columns, List<ElTableColumn> leaves)
    {
        foreach (var column in columns)
        {
            if (!column.IsVisible)
            {
                continue;
            }

            if (column.Children.Count > 0)
            {
                CollectLeaves(column.Children, leaves);
            }
            else
            {
                leaves.Add(column);
            }
        }
    }

    /// <summary>按点分路径读取单元格值；路径为空或对象为 null 时返回 null。</summary>
    /// <param name="item">行数据对象。</param>
    /// <param name="bindingPath">属性路径（如 <c>Name</c> 或 <c>Dept.Name</c>）。</param>
    public static object? GetCellValue(object? item, string? bindingPath)
    {
        if (item is null || string.IsNullOrWhiteSpace(bindingPath))
        {
            return item;
        }

        var current = item;
        var type = current.GetType();
        foreach (var segment in bindingPath.Split('.', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            if (current is null)
            {
                return null;
            }

            var property = type.GetProperty(segment, BindingFlags.Public | BindingFlags.Instance | BindingFlags.IgnoreCase);
            if (property is not null)
            {
                current = property.GetValue(current);
                type = current?.GetType() ?? property.PropertyType;
                continue;
            }

            var field = type.GetField(segment, BindingFlags.Public | BindingFlags.Instance | BindingFlags.IgnoreCase);
            if (field is not null)
            {
                current = field.GetValue(current);
                type = current?.GetType() ?? field.FieldType;
                continue;
            }

            return null;
        }

        return current;
    }

    /// <summary>
    /// 默认排序比较器：按列的 <see cref="ElTableColumn.BindingPath"/> 取值，
    /// 数值按数值比较、字符串按忽略大小写比较、其它按字符串比较；null 始终排在后面（升序时）。
    /// </summary>
    /// <param name="left">左侧行数据。</param>
    /// <param name="right">右侧行数据。</param>
    /// <param name="column">排序列。</param>
    /// <param name="order">排序方向。</param>
    public static int CompareRows(object? left, object? right, ElTableColumn column, ElTableSortOrder order)
    {
        ArgumentNullException.ThrowIfNull(column);
        var a = GetCellValue(left, column.BindingPath);
        var b = GetCellValue(right, column.BindingPath);
        if (ReferenceEquals(a, b))
        {
            return 0;
        }

        if (a is null)
        {
            return 1;
        }

        if (b is null)
        {
            return -1;
        }

        var comparison = CompareValues(a, b);
        return order == ElTableSortOrder.Descending ? -comparison : comparison;
    }

    private static int CompareValues(object a, object b)
    {
        if (a is IComparable comparable && a.GetType() == b.GetType())
        {
            return comparable.CompareTo(b);
        }

        if (TryToDouble(a, out var da) && TryToDouble(b, out var db))
        {
            return da.CompareTo(db);
        }

        return string.Compare(a.ToString(), b.ToString(), StringComparison.OrdinalIgnoreCase);
    }

    private static bool TryToDouble(object value, out double number)
    {
        switch (value)
        {
            case byte or sbyte or short or ushort or int or uint or long or ulong or float or double or decimal:
                number = Convert.ToDouble(value, System.Globalization.CultureInfo.InvariantCulture);
                return true;
            default:
                number = 0d;
                return false;
        }
    }

    private static bool IsAutoWidth(double width) => double.IsNaN(width) || width <= 0d;

    private static double MinOf(ElTableColumn column) => double.IsNaN(column.MinWidth) ? DefaultMinWidth : Math.Max(0d, column.MinWidth);

    private static double MaxOf(ElTableColumn column) => double.IsNaN(column.MaxWidth) ? double.PositiveInfinity : Math.Max(0d, column.MaxWidth);

    private static double ClampExplicitWidth(double width, ElTableColumn column)
    {
        var max = MaxOf(column);
        var value = Math.Max(0d, width);
        return double.IsInfinity(max) ? value : Math.Min(value, max);
    }

    private static double ClampWidth(double width, ElTableColumn column)
    {
        var min = MinOf(column);
        var max = Math.Max(min, MaxOf(column));
        if (double.IsNaN(width) || double.IsInfinity(width))
        {
            return min;
        }

        return Math.Clamp(width, min, max);
    }
}
