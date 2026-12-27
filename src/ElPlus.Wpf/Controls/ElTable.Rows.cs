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

    /// <summary>按当前排序状态重建视图（供数据源变化、排序变化调用）。</summary>
    internal object? GetViewItem(int index) => index >= 0 && index < _view.Count ? _view[index] : null;

    /// <summary>读取指定单元格的显示文本（供 UI 自动化网格模式读取）。</summary>
    /// <param name="rowIndex">视图行索引。</param>
    /// <param name="columnIndex">可见数据列索引；小于 0 时返回整行文本。</param>
    internal string? GetCellText(int rowIndex, int columnIndex)
    {
        var item = GetViewItem(rowIndex);
        if (item is null)
        {
            return null;
        }

        if (columnIndex < 0)
        {
            return item.ToString();
        }

        var columns = Columns.Where(c => c.IsVisible).ToList();
        if (columnIndex >= columns.Count)
        {
            return null;
        }

        return ElTableLayout.GetCellValue(item, columns[columnIndex].BindingPath)?.ToString() ?? string.Empty;
    }

    /// <summary>当前选中且在视图中的行索引（供 UI 自动化选择模式读取）。</summary>
    internal IReadOnlyList<int> GetSelectedViewRowIndices()
    {
        var indices = new List<int>();
        for (var i = 0; i < _view.Count; i++)
        {
            if (_view[i] is not null && _selected.Contains(_view[i]))
            {
                indices.Add(i);
            }
        }

        return indices;
    }

    internal void OnRowTemplateApplied(ElTableRow row)
    {
        if (row.IsHeader)
        {
            if (_headerLevels.TryGetValue(row, out var level))
            {
                BuildHeaderCells(row, level, _headerRows.Count);
            }

            return;
        }

        if (row.IsSummary)
        {
            UpdateSummary();
            return;
        }

        PrepareRow(row, row.RowIndex);
    }

    internal void PrepareRow(ElTableRow row, int index)
    {
        row.OwnerTable = this;
        row.RowIndex = index;
        row.IsHeader = false;
        row.IsSummary = false;
        var item = GetViewItem(index);
        row.IsSelected = item is not null && _selected.Contains(item);
        row.IsCurrent = item is not null && ReferenceEquals(item, _currentRow);
        row.IsEven = Stripe && (index & 1) == 1;
        row.RowClassName = RowClassName?.Invoke(item, index);
        ApplyRowStyle(row);
        ApplyRowClassBackground(row, row.RowClassName);
        row.Height = GetRowHeight(index);
        row.FontSize = CurrentFontSize();
        if (item is not null && IsTreeEnabled && _treeMeta.TryGetValue(item, out var meta))
        {
            row.Depth = meta.Depth;
            row.HasChildren = meta.HasChildren;
            row.IsTreeExpanded = _expandedTreeKeys.Contains(GetRowKey(item));
        }
        else
        {
            row.Depth = 0;
            row.HasChildren = false;
            row.IsTreeExpanded = false;
        }

        row.IsExpanded = item is not null && _expandedRows.Contains(item);
        if (row.MainCanvas is null)
        {
            return;
        }

        BuildBodyCells(row, item, index);
        if (row.IsExpanded && item is not null)
        {
            AppendExpandedContent(row, item);
        }

        row.OffsetX = _horizontalOffset;
        ApplyRowLayers(row);
    }

    private void ApplyRowStyle(ElTableRow row)
    {
        var style = ResolveRowStyle();
        if (style is not null && !ReferenceEquals(row.Style, style))
        {
            row.Style = style;
        }
    }

    private object? _mergedRowStyleSource;
    private Style? _mergedRowStyleBase;
    private Style? _mergedRowStyle;

    private Style? ResolveRowStyle()
    {
        var defaultStyle = TryFindResource(typeof(ElTableRow)) as Style;
        var custom = RowStyle;
        if (custom is null)
        {
            return defaultStyle;
        }

        if (defaultStyle is null || ReferenceEquals(custom, defaultStyle) || IsStyleBasedOn(custom, defaultStyle))
        {
            return custom;
        }

        if (ReferenceEquals(_mergedRowStyleSource, custom)
            && ReferenceEquals(_mergedRowStyleBase, defaultStyle)
            && _mergedRowStyle is not null)
        {
            return _mergedRowStyle;
        }

        // 以默认样式为基类合并自定义 RowStyle 的 Setter / Trigger，避免覆盖默认状态触发器
        var merged = new Style(typeof(ElTableRow), defaultStyle);
        CopyStyleInto(custom, merged);
        merged.Seal();
        _mergedRowStyleSource = custom;
        _mergedRowStyleBase = defaultStyle;
        _mergedRowStyle = merged;
        return merged;
    }

    private static bool IsStyleBasedOn(Style style, Style baseStyle)
    {
        for (var current = style.BasedOn; current is not null; current = current.BasedOn)
        {
            if (ReferenceEquals(current, baseStyle))
            {
                return true;
            }
        }

        return false;
    }

    private static void CopyStyleInto(Style source, Style target)
    {
        var chain = new List<Style>();
        for (var current = source; current is not null; current = current.BasedOn)
        {
            chain.Add(current);
        }

        for (var i = chain.Count - 1; i >= 0; i--)
        {
            var style = chain[i];
            foreach (var setterBase in style.Setters)
            {
                if (setterBase is Setter setter && setter.Property is not null)
                {
                    target.Setters.Add(new Setter(setter.Property, setter.Value));
                }
            }

            foreach (var triggerBase in style.Triggers)
            {
                var clone = CloneTrigger(triggerBase);
                if (clone is not null)
                {
                    target.Triggers.Add(clone);
                }
            }
        }
    }

    private static TriggerBase? CloneTrigger(TriggerBase triggerBase)
    {
        switch (triggerBase)
        {
            case Trigger trigger:
            {
                var clone = new Trigger { Property = trigger.Property, Value = trigger.Value, SourceName = trigger.SourceName };
                CopySetters(trigger.Setters, clone.Setters);
                return clone;
            }
            case MultiTrigger multi:
            {
                var clone = new MultiTrigger();
                foreach (var condition in multi.Conditions)
                {
                    if (condition.Property is not null)
                    {
                        clone.Conditions.Add(new Condition(condition.Property, condition.Value) { SourceName = condition.SourceName });
                    }
                    else if (condition.Binding is not null)
                    {
                        clone.Conditions.Add(new Condition(condition.Binding, condition.Value) { SourceName = condition.SourceName });
                    }
                }

                CopySetters(multi.Setters, clone.Setters);
                return clone;
            }
            case DataTrigger dataTrigger:
            {
                var clone = new DataTrigger { Binding = dataTrigger.Binding, Value = dataTrigger.Value };
                CopySetters(dataTrigger.Setters, clone.Setters);
                return clone;
            }
            case MultiDataTrigger multiData:
            {
                var clone = new MultiDataTrigger();
                foreach (var condition in multiData.Conditions)
                {
                    if (condition.Binding is not null)
                    {
                        clone.Conditions.Add(new Condition(condition.Binding, condition.Value) { SourceName = condition.SourceName });
                    }
                }

                CopySetters(multiData.Setters, clone.Setters);
                return clone;
            }
            default:
                return null;
        }
    }

    private static void CopySetters(SetterBaseCollection source, SetterBaseCollection target)
    {
        foreach (var setterBase in source)
        {
            if (setterBase is Setter setter && setter.Property is not null)
            {
                target.Add(new Setter(setter.Property, setter.Value));
            }
        }
    }

    internal void ApplyRowLayers(ElTableRow row)
    {
        var showShadow = _horizontalOffset > 0d && (_layout.FixedLeftWidth > 0d || _layout.FixedRightWidth > 0d);
        row.ApplyLayers(_layout.TotalWidth, _layout.FixedLeftWidth, _layout.FixedRightWidth, showShadow);
    }

    internal void OnHorizontalOffsetChanged(double offset)
    {
        _horizontalOffset = offset;
        foreach (var headerRow in _headerRows)
        {
            headerRow.OffsetX = offset;
            ApplyRowLayers(headerRow);
        }

        if (_summaryRow is not null)
        {
            _summaryRow.OffsetX = offset;
            ApplyRowLayers(_summaryRow);
        }

        _rowsPanel?.ApplyHorizontalOffset(offset);
    }

    internal void RaiseRowClick(int rowIndex)
    {
        if (rowIndex >= 0 && rowIndex < _view.Count)
        {
            SetCurrentRowCore(_view[rowIndex], updateKey: true);
            RowClick?.Invoke(this, new ElTableRowEventArgs(_view[rowIndex], rowIndex));
        }
    }

    internal void RaiseCellClick(int rowIndex, ElTableColumn? column)
    {
        if (rowIndex >= 0 && rowIndex < _view.Count)
        {
            CellClick?.Invoke(this, new ElTableCellEventArgs(_view[rowIndex], rowIndex, column, GetColumnIndex(column)));
        }
    }

    internal void RaiseCellDoubleClick(int rowIndex, ElTableColumn? column)
    {
        if (rowIndex >= 0 && rowIndex < _view.Count)
        {
            CellDoubleClick?.Invoke(this, new ElTableCellEventArgs(_view[rowIndex], rowIndex, column, GetColumnIndex(column)));
        }
    }

    internal void RaiseCellContextMenu(int rowIndex, ElTableColumn? column)
    {
        if (rowIndex >= 0 && rowIndex < _view.Count)
        {
            CellContextMenu?.Invoke(this, new ElTableCellEventArgs(_view[rowIndex], rowIndex, column, GetColumnIndex(column)));
        }
    }

    internal void RaiseRowDoubleClick(int rowIndex)
    {
        if (rowIndex >= 0 && rowIndex < _view.Count)
        {
            RowDoubleClick?.Invoke(this, new ElTableRowEventArgs(_view[rowIndex], rowIndex));
        }
    }

    internal void RaiseRowContextMenu(int rowIndex)
    {
        if (rowIndex >= 0 && rowIndex < _view.Count)
        {
            RowContextMenu?.Invoke(this, new ElTableRowEventArgs(_view[rowIndex], rowIndex));
        }
    }

    internal void RaiseHeaderClick(ElTableColumn? column) =>
        HeaderClick?.Invoke(this, new ElTableCellEventArgs(null, -1, column, GetColumnIndex(column)));

    internal void RaiseHeaderContextMenu(ElTableColumn? column) =>
        HeaderContextMenu?.Invoke(this, new ElTableCellEventArgs(null, -1, column, GetColumnIndex(column)));

    private int GetColumnIndex(ElTableColumn? column) => column is null ? -1 : Columns.IndexOf(column);

    private ElTableRow CreateRow()
    {
        var row = new ElTableRow();
        if (TryFindResource(typeof(ElTableRow)) is Style style)
        {
            row.Style = style;
        }

        row.ApplyTemplate();
        return row;
    }

    private void BuildBodyCells(ElTableRow row, object? item, int rowIndex)
    {
        var main = row.MainCanvas!;
        var left = row.FixedLeftCanvas!;
        var right = row.FixedRightCanvas!;
        main.Children.Clear();
        left.Children.Clear();
        right.Children.Clear();

        var height = RowHeight;
        var padding = CellPadding();
        var borderThickness = Border ? ReadThicknessToken("ElTableCellBorderThickness", new Thickness(0, 0, 1, 0)) : new Thickness(0);
        var layouts = _layout.Columns;
        var skipped = new HashSet<int>();
        var firstDataCell = true;
        for (var li = 0; li < layouts.Count; li++)
        {
            if (skipped.Contains(li))
            {
                continue;
            }

            var layout = layouts[li];
            if (IsCoveredByRowSpan(rowIndex, li, item))
            {
                continue;
            }

            var span = GetSpan(rowIndex, li, item, layout.Column);
            if (span.RowSpan <= 0 || span.ColumnSpan <= 0)
            {
                continue;
            }

            var cellWidth = layout.Width;
            if (span.ColumnSpan > 1)
            {
                cellWidth = 0d;
                var end = Math.Min(layouts.Count, li + span.ColumnSpan);
                for (var k = li; k < end; k++)
                {
                    cellWidth += layouts[k].Width;
                    if (k > li)
                    {
                        skipped.Add(k);
                    }
                }
            }

            var cell = new System.Windows.Controls.Border
            {
                Width = cellWidth,
                Height = height * Math.Max(1, span.RowSpan),
                Padding = layout.IsSelection ? new Thickness(0) : padding,
                BorderThickness = borderThickness,
                Background = null,
            };
            cell.SetResourceReference(System.Windows.Controls.Border.BorderBrushProperty, "ElBrushBorderLighter");

            var column = layout.Column;
            cell.Tag = column;
            var isSelectionCell = layout.IsSelection || column?.Type == ElTableColumnType.Selection;
            if (isSelectionCell)
            {
                var selectable = IsRowSelectable(item, rowIndex);
                var check = new ElCheckbox
                {
                    IsChecked = item is not null && _selected.Contains(item),
                    IsEnabled = selectable,
                    Size = ElSize.Small,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center,
                    Focusable = false,
                };
                check.Checked += (_, _) =>
                {
                    if (!_suppressCheck && item is not null && IsRowSelectable(item, rowIndex))
                    {
                        SetRowSelected(item, true);
                    }
                };
                check.Unchecked += (_, _) =>
                {
                    if (!_suppressCheck && item is not null && IsRowSelectable(item, rowIndex))
                    {
                        SetRowSelected(item, false);
                    }
                };
                cell.Child = check;
                cell.Padding = new Thickness(0);
            }
            else if (column is { Type: ElTableColumnType.Expand })
            {
                var expandIcon = new Path
                {
                    Name = "RowExpandIcon",
                    Data = row.IsExpanded ? ElIcons.ArrowDown : ElIcons.ArrowRight,
                    Width = ReadDoubleToken("ElTableSortIconSize", 10d),
                    Height = ReadDoubleToken("ElTableSortIconSize", 10d),
                    Stretch = Stretch.Uniform,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center,
                    Cursor = Cursors.Hand,
                };
                expandIcon.SetResourceReference(Shape.FillProperty, "ElBrushTextPlaceholder");
                cell.Child = expandIcon;
                cell.Padding = new Thickness(0);
            }
            else if (column is { Type: ElTableColumnType.Index })
            {
                var indexText = new TextBlock
                {
                    Text = (rowIndex + column.Index).ToString(CultureInfo.CurrentCulture),
                    VerticalAlignment = VerticalAlignment.Center,
                    TextAlignment = ToTextAlignment(column.Alignment),
                };
                indexText.SetResourceReference(TextBlock.ForegroundProperty, "ElBrushTextRegular");
                cell.Child = indexText;
            }
            else if (column is not null)
            {
                FrameworkElement content = BuildCellContent(column, item);
                if (IsTreeEnabled && firstDataCell)
                {
                    firstDataCell = false;
                    content = WrapTreeCell(content, row);
                }

                cell.Child = content;
                if (CellClassName is not null)
                {
                    var className = CellClassName(item, column, rowIndex);
                    var brush = ResolveClassBrush(className);
                    if (brush is not null)
                    {
                        cell.Background = brush;
                    }
                }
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
    }

    private FrameworkElement BuildCellContent(ElTableColumn column, object? item)
    {
        if (column.CellTemplate is not null)
        {
            return new ContentPresenter
            {
                Content = item,
                ContentTemplate = column.CellTemplate,
                HorizontalAlignment = column.Alignment,
                VerticalAlignment = VerticalAlignment.Center,
            };
        }

        var value = ElTableLayout.GetCellValue(item, column.BindingPath);
        var textValue = value is null ? string.Empty : Convert.ToString(value, CultureInfo.CurrentCulture) ?? string.Empty;
        var text = new TextBlock
        {
            Text = textValue,
            VerticalAlignment = VerticalAlignment.Center,
            TextTrimming = TextTrimming.CharacterEllipsis,
            TextAlignment = ToTextAlignment(column.Alignment),
        };
        text.SetResourceReference(TextBlock.ForegroundProperty, "ElBrushTextRegular");
        if ((ShowOverflowTooltip || column.ShowOverflowTooltip) && textValue.Length > 0)
        {
            AttachOverflowTip(text, textValue);
        }

        return text;
    }

    private FrameworkElement WrapTreeCell(FrameworkElement content, ElTableRow row)
    {
        var indent = TryFindResource("ElTreeIndent") is double value ? value : 16d;
        var iconSize = ReadDoubleToken("ElTableSortIconSize", 10d);
        var grid = new Grid
        {
            Margin = new Thickness(row.Depth * indent, 0d, 0d, 0d),
            VerticalAlignment = VerticalAlignment.Center,
        };
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1d, GridUnitType.Star) });

        if (row.HasChildren)
        {
            var toggle = new Path
            {
                Name = "TreeExpandIcon",
                Data = row.IsTreeExpanded ? ElIcons.ArrowDown : ElIcons.ArrowRight,
                Width = iconSize,
                Height = iconSize,
                Stretch = Stretch.Uniform,
                Margin = ReadThicknessToken("ElTableSortIconGap", new Thickness(4, 0, 0, 0)),
                VerticalAlignment = VerticalAlignment.Center,
                Cursor = Cursors.Hand,
            };
            toggle.SetResourceReference(Shape.FillProperty, "ElBrushTextPlaceholder");
            Grid.SetColumn(toggle, 0);
            grid.Children.Add(toggle);
        }
        else
        {
            var placeholder = new System.Windows.Controls.Border { Width = iconSize, Height = iconSize };
            Grid.SetColumn(placeholder, 0);
            grid.Children.Add(placeholder);
        }

        Grid.SetColumn(content, 1);
        if (content is FrameworkElement element)
        {
            element.VerticalAlignment = VerticalAlignment.Center;
        }

        grid.Children.Add(content);
        return grid;
    }

    private void AttachOverflowTip(TextBlock text, string content)
    {
        OverlayHandle? handle = null;
        text.MouseEnter += (_, _) =>
        {
            if (handle is not null || !IsTextTrimmed(text, content))
            {
                return;
            }

            var tipText = new TextBlock { Text = content };
            tipText.SetResourceReference(TextBlock.ForegroundProperty, "ElBrushTextRegular");
            tipText.FontSize = ReadDoubleToken("ElTooltipFontSize", 12d);
            var surface = new System.Windows.Controls.Border
            {
                Child = tipText,
                Padding = ReadThicknessToken("ElTooltipPadding", new Thickness(8, 6, 8, 6)),
                BorderThickness = ReadThicknessToken("ElTableRowBorderThickness", new Thickness(1)),
                CornerRadius = ReadCornerRadiusTokenSafe("ElTooltipRadius", new CornerRadius(4)),
            };
            surface.SetResourceReference(System.Windows.Controls.Border.BackgroundProperty, "ElBrushBgBase");
            surface.SetResourceReference(System.Windows.Controls.Border.BorderBrushProperty, "ElBrushBorderLight");
            handle = OverlayManager.Show(text, surface, new OverlayOptions
            {
                Placement = OverlayPlacement.Top,
                Offset = ReadDoubleToken("ElTooltipOffset", 10d),
                Padding = 0,
                Modal = false,
                DismissOnClickOutside = false,
                DismissOnEscape = true,
            });
        };
        text.MouseLeave += (_, _) =>
        {
            handle?.Close();
            handle = null;
        };
    }

    private static bool IsTextTrimmed(TextBlock text, string content)
    {
        if (text.ActualWidth <= 0d || string.IsNullOrEmpty(content))
        {
            return false;
        }

        try
        {
            var typeface = new Typeface(text.FontFamily, text.FontStyle, text.FontWeight, text.FontStretch);
            var formatted = new FormattedText(
                content,
                CultureInfo.CurrentCulture,
                FlowDirection.LeftToRight,
                typeface,
                text.FontSize,
                text.Foreground,
                VisualTreeHelper.GetDpi(text).PixelsPerDip);
            return formatted.Width > text.ActualWidth + 0.5d;
        }
        catch (Exception)
        {
            return false;
        }
    }

    private void AppendExpandedContent(ElTableRow row, object item)
    {
        if (row.MainCanvas is null)
        {
            return;
        }

        var expandColumn = Columns.FirstOrDefault(c => c.Type == ElTableColumnType.Expand);
        var template = expandColumn?.ExpandTemplate ?? expandColumn?.CellTemplate;
        var width = Math.Max(_layout.TotalWidth, _lastViewportWidth > 0d ? _lastViewportWidth : ActualWidth);
        var presenter = new ContentPresenter
        {
            Content = item,
            ContentTemplate = template,
            Width = width,
            Height = ExpandedRowHeight,
        };
        Canvas.SetTop(presenter, RowHeight);
        Canvas.SetLeft(presenter, 0d);
        row.MainCanvas.Children.Add(presenter);
    }

    private ElTableSpan GetSpan(int rowIndex, int columnIndex, object? item, ElTableColumn? column)
    {
        if (SpanMethod is null)
        {
            return ElTableSpan.Default;
        }

        var key = (rowIndex, columnIndex);
        if (_spanCache.TryGetValue(key, out var cached))
        {
            return cached;
        }

        var span = SpanMethod(new ElTableCellContext(item, rowIndex, columnIndex, column));
        if (span.RowSpan < 0)
        {
            span = new ElTableSpan(1, span.ColumnSpan);
        }

        if (span.ColumnSpan < 0)
        {
            span = new ElTableSpan(span.RowSpan, 1);
        }

        _spanCache[key] = span;
        return span;
    }

    private bool IsCoveredByRowSpan(int rowIndex, int columnIndex, object? item)
    {
        if (SpanMethod is null || rowIndex <= 0)
        {
            return false;
        }

        var layouts = _layout.Columns;
        if (columnIndex < 0 || columnIndex >= layouts.Count)
        {
            return false;
        }

        var column = layouts[columnIndex].Column;
        for (var k = rowIndex - 1; k >= 0 && k >= rowIndex - 100; k--)
        {
            var span = GetSpan(k, columnIndex, GetViewItem(k), column);
            if (span.RowSpan > rowIndex - k && span.ColumnSpan != 0)
            {
                return true;
            }
        }

        return false;
    }

    private bool IsRowSelectable(object? item, int rowIndex) =>
        item is not null && (Selectable is null || Selectable(item, rowIndex));

    private static string ToPascal(string value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return string.Empty;
        }

        return char.ToUpperInvariant(value[0]) + value.Substring(1);
    }

    private Brush? ResolveClassBrush(string? className)
    {
        if (string.IsNullOrWhiteSpace(className))
        {
            return null;
        }

        foreach (var part in className.Split(new[] { ' ', '\t', ',' }, StringSplitOptions.RemoveEmptyEntries))
        {
            var name = string.Equals(part, "error", StringComparison.OrdinalIgnoreCase) ? "danger" : part;
            if (TryFindResource("ElBrush" + ToPascal(name) + "Light9") is Brush brush)
            {
                return brush;
            }

            if (TryFindResource("ElBrush" + ToPascal(name)) is Brush solid)
            {
                return solid;
            }
        }

        return null;
    }

    private void ApplyRowClassBackground(ElTableRow row, string? className)
    {
        var brush = ResolveClassBrush(className);
        if (brush is not null)
        {
            row.Background = brush;
        }
        else
        {
            row.ClearValue(BackgroundProperty);
        }
    }
}
