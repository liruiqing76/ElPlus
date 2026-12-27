using System.Collections;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using ElPlus.Icons;

namespace ElPlus;

/// <summary>
/// Element Plus 风格表格。用法：
/// <c>&lt;el:ElTable ItemsSource="{Binding Rows}" ShowSelection="True"&gt;&lt;el:ElTable.Columns&gt;…&lt;/el:ElTable.Columns&gt;&lt;/el:ElTable&gt;</c>。
/// <para>
/// 对应 Element Plus <c>el-table</c> 的核心能力：列定义（<see cref="ElTableColumn"/>，支持固定宽度 / 自适应 / 最小宽度 /
/// 对齐 / 自定义单元格与表头模板 / 固定列）、本地或受控排序（<see cref="AutoSort"/> + <see cref="SortChanged"/>）、
/// 行选择（<see cref="ShowSelection"/> + <see cref="SelectedItems"/>）、行点击事件、空态与加载态。
/// 行容器按可视区域虚拟化并回收；固定列由每行的独立固定层渲染，横向滚动时与主内容层同步平移且不错位。
/// </para>
/// </summary>
public partial class ElTable : Control
{

    private void UpdateSummary()
    {
        if (_summaryHost is null || _summaryRow is null)
        {
            return;
        }

        var show = ShowSummary;
        _summaryHost.Visibility = show ? Visibility.Visible : Visibility.Collapsed;
        if (!show)
        {
            return;
        }

        var dataColumns = new List<ElTableColumn>();
        foreach (var layout in _layout.Columns)
        {
            if (layout.Column is { Type: ElTableColumnType.Default } column)
            {
                dataColumns.Add(column);
            }
        }

        var data = new List<object?>(_view);
        var values = SummaryMethod is not null
            ? SummaryMethod(new ElTableSummaryContext(dataColumns, data)) ?? Array.Empty<object?>()
            : BuildDefaultSummary(dataColumns, data);
        BuildSummaryCells(_summaryRow, values);
    }

    private static IReadOnlyList<object?> BuildDefaultSummary(IReadOnlyList<ElTableColumn> columns, IReadOnlyList<object?> data)
    {
        var values = new object?[columns.Count];
        for (var columnIndex = 0; columnIndex < columns.Count; columnIndex++)
        {
            var bindingPath = columns[columnIndex].BindingPath;
            var sum = 0m;
            var hasNumeric = false;
            foreach (var item in data)
            {
                if (item is null)
                {
                    continue;
                }

                var cell = ElTableLayout.GetCellValue(item, bindingPath);
                if (!TryConvertToDecimal(cell, out var number))
                {
                    continue;
                }

                sum += number;
                hasNumeric = true;
            }

            values[columnIndex] = hasNumeric
                ? Convert.ToString(decimal.Truncate(sum) == sum ? decimal.Truncate(sum) : sum, CultureInfo.CurrentCulture)
                : string.Empty;
        }

        return values;
    }

    private static bool TryConvertToDecimal(object? value, out decimal result)
    {
        result = 0m;
        if (value is null)
        {
            return false;
        }

        switch (value)
        {
            case byte or sbyte or short or ushort or int or uint or long or ulong or float or double or decimal:
                try
                {
                    result = Convert.ToDecimal(value, CultureInfo.InvariantCulture);
                    return true;
                }
                catch (OverflowException)
                {
                    return false;
                }
                catch (InvalidCastException)
                {
                    return false;
                }
            default:
                return false;
        }
    }

    private void BuildSummaryCells(ElTableRow row, IReadOnlyList<object?> values)
    {
        if (row.MainCanvas is null)
        {
            return;
        }

        row.OwnerTable = this;
        row.IsSummary = true;
        row.Height = RowHeight;
        row.FontSize = CurrentFontSize();
        ApplyRowStyle(row);
        var main = row.MainCanvas;
        var left = row.FixedLeftCanvas!;
        var right = row.FixedRightCanvas!;
        main.Children.Clear();
        left.Children.Clear();
        right.Children.Clear();

        var borderThickness = Border ? ReadThicknessToken("ElTableCellBorderThickness", new Thickness(0, 0, 1, 0)) : new Thickness(0);
        var padding = CellPadding();
        var valueIndex = 0;
        foreach (var layout in _layout.Columns)
        {
            var cell = new System.Windows.Controls.Border
            {
                Width = layout.Width,
                Height = RowHeight,
                Padding = layout.IsSelection ? new Thickness(0) : padding,
                BorderThickness = borderThickness,
                Background = null,
            };
            cell.SetResourceReference(System.Windows.Controls.Border.BorderBrushProperty, "ElBrushBorderLighter");
            if (layout.Column is { Type: ElTableColumnType.Default } column)
            {
                var value = valueIndex < values.Count ? values[valueIndex] : null;
                valueIndex++;
                var text = new TextBlock
                {
                    Text = value is null ? string.Empty : Convert.ToString(value, CultureInfo.CurrentCulture) ?? string.Empty,
                    VerticalAlignment = VerticalAlignment.Center,
                    TextTrimming = TextTrimming.CharacterEllipsis,
                    TextAlignment = ToTextAlignment(column.Alignment),
                };
                text.SetResourceReference(TextBlock.ForegroundProperty, "ElBrushTextRegular");
                text.SetResourceReference(TextBlock.FontWeightProperty, "ElTableHeaderFontWeight");
                cell.Child = text;
            }

            Canvas.SetTop(cell, 0d);
            switch (layout.Fixed)
            {
                case ElTableColumnFixed.Left:
                    Canvas.SetLeft(cell, layout.FixedOffset);
                    left.Children.Add(cell);
                    break;
                case ElTableColumnFixed.Right:
                    Canvas.SetLeft(cell, _layout.FixedRightWidth - layout.FixedOffset - layout.Width);
                    right.Children.Add(cell);
                    break;
                default:
                    Canvas.SetLeft(cell, layout.Left);
                    main.Children.Add(cell);
                    break;
            }
        }

        row.OffsetX = _horizontalOffset;
        ApplyRowLayers(row);
    }

    private void UpdateEmptyState()
    {
        if (_emptyBorder is not null)
        {
            _emptyBorder.Visibility = !IsLoading && _view.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        }

        var hasCustomEmpty = EmptyContent is not null;
        if (_emptyView is not null)
        {
            _emptyView.Visibility = hasCustomEmpty ? Visibility.Collapsed : Visibility.Visible;
        }

        if (_emptyContentHost is not null)
        {
            _emptyContentHost.Content = EmptyContent;
            _emptyContentHost.Visibility = hasCustomEmpty ? Visibility.Visible : Visibility.Collapsed;
        }

        if (_loadingBorder is not null)
        {
            _loadingBorder.Visibility = IsLoading ? Visibility.Visible : Visibility.Collapsed;
        }
    }

    private void UpdateAppendContent()
    {
        if (_appendHost is null)
        {
            return;
        }

        _appendHost.Content = AppendContent;
        _appendHost.Visibility = AppendContent is null ? Visibility.Collapsed : Visibility.Visible;
    }

    private static void OnEmptyOrAppendChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var table = (ElTable)d;
        table.UpdateEmptyState();
        table.UpdateAppendContent();
    }
}
