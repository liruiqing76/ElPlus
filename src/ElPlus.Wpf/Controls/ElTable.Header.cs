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

    private void EnsureHeaderRows()
    {
        if (_headerPanel is null)
        {
            return;
        }

        var levels = GetHeaderLevels();
        while (_headerRows.Count < levels)
        {
            var created = CreateRow();
            created.IsHeader = true;
            created.OwnerTable = this;
            var index = _headerRows.Count;
            _headerRows.Add(created);
            _headerLevels[created] = index;
            _headerPanel.Children.Add(created);
        }

        while (_headerRows.Count > levels)
        {
            var last = _headerRows[^1];
            _headerRows.RemoveAt(_headerRows.Count - 1);
            _headerLevels.Remove(last);
            _headerPanel.Children.Remove(last);
        }

        for (var i = 0; i < _headerRows.Count; i++)
        {
            _headerRows[i].OwnerTable = this;
            _headerRows[i].IsHeader = true;
            _headerLevels[_headerRows[i]] = i;
        }

        _headerRow = _headerRows[0];
    }

    private int GetHeaderLevels()
    {
        var levels = 1;
        Visit(Columns, 0);
        return levels;

        void Visit(IEnumerable<ElTableColumn> columns, int depth)
        {
            foreach (var column in columns)
            {
                if (!column.IsVisible)
                {
                    continue;
                }

                if (column.Children.Count > 0)
                {
                    Visit(column.Children, depth + 1);
                }
                else
                {
                    levels = Math.Max(levels, depth + 1);
                }
            }
        }
    }

    private Dictionary<ElTableColumn, List<ElTableColumn>> BuildLeafChains()
    {
        var map = new Dictionary<ElTableColumn, List<ElTableColumn>>();
        Visit(Columns, new List<ElTableColumn>());
        return map;

        void Visit(IEnumerable<ElTableColumn> columns, List<ElTableColumn> chain)
        {
            foreach (var column in columns)
            {
                if (!column.IsVisible)
                {
                    continue;
                }

                if (column.Children.Count > 0)
                {
                    var next = new List<ElTableColumn>(chain) { column };
                    Visit(column.Children, next);
                }
                else
                {
                    map[column] = chain;
                }
            }
        }
    }

    private void RebuildHeaderCells()
    {
        EnsureHeaderRows();
        _sortIndicators.Clear();
        _headerCheckBox = null;
        for (var i = 0; i < _headerRows.Count; i++)
        {
            BuildHeaderCells(_headerRows[i], i, _headerRows.Count);
        }

        UpdateSortIndicators();
        UpdateHeaderSelectionState();
    }

    private void BuildHeaderCells(ElTableRow row, int level, int totalLevels)
    {
        if (row.MainCanvas is null)
        {
            return;
        }

        row.OwnerTable = this;
        row.IsHeader = true;
        row.Height = ReadDoubleToken("ElTableHeaderHeight", 40d);
        row.FontSize = CurrentFontSize();
        var main = row.MainCanvas;
        var left = row.FixedLeftCanvas!;
        var right = row.FixedRightCanvas!;
        main.Children.Clear();
        left.Children.Clear();
        right.Children.Clear();

        var height = row.Height;
        var padding = CellPadding();
        var borderThickness = Border ? ReadThicknessToken("ElTableCellBorderThickness", new Thickness(0, 0, 1, 0)) : new Thickness(0);
        var sortIconSize = ReadDoubleToken("ElTableSortIconSize", 10d);
        var sortIconGap = ReadThicknessToken("ElTableSortIconGap", new Thickness(4, 0, 0, 0));
        var bottomLevel = Math.Max(0, totalLevels - 1);
        if (level < bottomLevel)
        {
            BuildGroupHeaderCells(row, level, height, padding, borderThickness);
            row.OffsetX = _horizontalOffset;
            ApplyRowLayers(row);
            return;
        }

        foreach (var layout in _layout.Columns)
        {
            var cell = new System.Windows.Controls.Border
            {
                Width = layout.Width,
                Height = height,
                Padding = layout.IsSelection ? new Thickness(0) : padding,
                BorderThickness = borderThickness,
                Background = null,
            };
            cell.SetResourceReference(System.Windows.Controls.Border.BorderBrushProperty, "ElBrushBorderLighter");
            if (HeaderCellStyle is not null)
            {
                cell.Style = HeaderCellStyle;
            }

            var column = layout.Column;
            cell.Tag = column;
            var isSelectionCell = layout.IsSelection || column?.Type == ElTableColumnType.Selection;
            if (isSelectionCell)
            {
                var check = new ElCheckbox
                {
                    Size = ElSize.Small,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center,
                    Focusable = false,
                };
                check.Checked += OnHeaderCheckChanged;
                check.Unchecked += OnHeaderCheckChanged;
                _headerCheckBox = check;
                cell.Child = check;
                cell.Padding = new Thickness(0);
            }
            else if (column is { Type: ElTableColumnType.Expand })
            {
                if (!string.IsNullOrEmpty(column.Header))
                {
                    cell.Child = new TextBlock
                    {
                        Text = column.Header,
                        VerticalAlignment = VerticalAlignment.Center,
                        HorizontalAlignment = column.EffectiveHeaderAlignment,
                        TextAlignment = ToTextAlignment(column.EffectiveHeaderAlignment),
                    };
                }
            }
            else if (column is not null)
            {
                var headerAlignment = column.EffectiveHeaderAlignment;
                if (column.HeaderTemplate is not null)
                {
                    cell.Child = new ContentPresenter
                    {
                        Content = column,
                        ContentTemplate = column.HeaderTemplate,
                        HorizontalAlignment = headerAlignment,
                        VerticalAlignment = VerticalAlignment.Center,
                    };
                }
                else
                {
                    var panel = new StackPanel
                    {
                        Orientation = Orientation.Horizontal,
                        HorizontalAlignment = headerAlignment,
                        VerticalAlignment = VerticalAlignment.Center,
                    };
                    var text = new TextBlock
                    {
                        Text = column.EffectiveHeader,
                        VerticalAlignment = VerticalAlignment.Center,
                    };
                    text.SetResourceReference(TextBlock.ForegroundProperty, "ElBrushTextSecondary");
                    text.SetResourceReference(TextBlock.FontWeightProperty, "ElTableHeaderFontWeight");
                    panel.Children.Add(text);

                    if (column.Sortable)
                    {
                        var arrows = new StackPanel
                        {
                            Orientation = Orientation.Vertical,
                            Margin = sortIconGap,
                            VerticalAlignment = VerticalAlignment.Center,
                        };
                        var up = new Path
                        {
                            Data = ElIcons.CaretTop,
                            Stretch = Stretch.Uniform,
                            Width = sortIconSize,
                            Height = sortIconSize,
                        };
                        var down = new Path
                        {
                            Data = ElIcons.CaretBottom,
                            Stretch = Stretch.Uniform,
                            Width = sortIconSize,
                            Height = sortIconSize,
                        };
                        up.SetResourceReference(Shape.FillProperty, "ElBrushTextPlaceholder");
                        down.SetResourceReference(Shape.FillProperty, "ElBrushTextPlaceholder");
                        arrows.Children.Add(up);
                        arrows.Children.Add(down);
                        panel.Children.Add(arrows);
                        _sortIndicators.Add((column, up, down));
                    }

                    if (column.Filters is not null)
                    {
                        var filterIcon = new Path
                        {
                            Data = ElIcons.Filter,
                            Stretch = Stretch.Uniform,
                            Width = sortIconSize,
                            Height = sortIconSize,
                            Margin = sortIconGap,
                            Cursor = Cursors.Hand,
                            VerticalAlignment = VerticalAlignment.Center,
                        };
                        filterIcon.SetResourceReference(
                            Shape.FillProperty,
                            column.FilteredValue is { Count: > 0 } ? "ElBrushPrimary" : "ElBrushTextPlaceholder");
                        filterIcon.MouseLeftButtonDown += (_, e) =>
                        {
                            OpenFilterPopup(column, filterIcon);
                            e.Handled = true;
                        };
                        panel.Children.Add(filterIcon);
                    }

                    cell.Child = panel;
                }

                if (column.Sortable || column.Resizable)
                {
                    cell.Cursor = column.Sortable ? Cursors.Hand : Cursors.SizeWE;
                    var capturedColumn = column;
                    var capturedLayout = layout;
                    var capturedCell = cell;
                    cell.MouseLeftButtonDown += (_, e) => OnHeaderMouseDown(capturedColumn, capturedLayout, capturedCell, e);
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

        row.OffsetX = _horizontalOffset;
        ApplyRowLayers(row);
    }

    private void BuildGroupHeaderCells(ElTableRow row, int level, double height, Thickness padding, Thickness borderThickness)
    {
        var chains = BuildLeafChains();
        var rendered = new HashSet<ElTableColumn>();
        for (var i = 0; i < _layout.Columns.Count; i++)
        {
            var layout = _layout.Columns[i];
            if (layout.Column is null || !chains.TryGetValue(layout.Column, out var chain) || level >= chain.Count)
            {
                continue;
            }

            var group = chain[level];
            if (!rendered.Add(group))
            {
                continue;
            }

            var width = layout.Width;
            for (var j = i + 1; j < _layout.Columns.Count; j++)
            {
                var next = _layout.Columns[j];
                if (next.Column is null
                    || !chains.TryGetValue(next.Column, out var nextChain)
                    || level >= nextChain.Count
                    || !ReferenceEquals(nextChain[level], group))
                {
                    break;
                }

                width += next.Width;
            }

            var cell = new System.Windows.Controls.Border
            {
                Width = width,
                Height = height,
                Padding = padding,
                BorderThickness = borderThickness,
                Background = null,
                Tag = group,
            };
            cell.SetResourceReference(System.Windows.Controls.Border.BorderBrushProperty, "ElBrushBorderLighter");
            if (HeaderCellStyle is not null)
            {
                cell.Style = HeaderCellStyle;
            }

            if (group.HeaderTemplate is not null)
            {
                cell.Child = new ContentPresenter
                {
                    Content = group,
                    ContentTemplate = group.HeaderTemplate,
                    HorizontalAlignment = group.EffectiveHeaderAlignment,
                    VerticalAlignment = VerticalAlignment.Center,
                };
            }
            else
            {
                var text = new TextBlock
                {
                    Text = group.EffectiveHeader,
                    VerticalAlignment = VerticalAlignment.Center,
                    HorizontalAlignment = group.EffectiveHeaderAlignment,
                    TextAlignment = ToTextAlignment(group.EffectiveHeaderAlignment),
                };
                text.SetResourceReference(TextBlock.ForegroundProperty, "ElBrushTextSecondary");
                text.SetResourceReference(TextBlock.FontWeightProperty, "ElTableHeaderFontWeight");
                cell.Child = text;
            }

            Canvas.SetTop(cell, 0d);
            switch (layout.Fixed)
            {
                case ElTableColumnFixed.Left:
                    Canvas.SetLeft(cell, layout.Left);
                    row.FixedLeftCanvas!.Children.Add(cell);
                    break;
                case ElTableColumnFixed.Right:
                    Canvas.SetLeft(cell, layout.Left + _layout.FixedRightWidth - _layout.TotalWidth);
                    row.FixedRightCanvas!.Children.Add(cell);
                    break;
                default:
                    Canvas.SetLeft(cell, layout.Left);
                    row.MainCanvas!.Children.Add(cell);
                    break;
            }
        }
    }

    private void OpenFilterPopup(ElTableColumn column, FrameworkElement anchor)
    {
        _filterHandle?.Close();
        var values = new List<object?>();
        if (column.Filters is not null)
        {
            foreach (var value in column.Filters)
            {
                values.Add(value);
            }
        }

        var current = new List<object?>();
        if (column.FilteredValue is not null)
        {
            foreach (var value in column.FilteredValue)
            {
                current.Add(value);
            }
        }

        var checks = new List<ElCheckbox>();
        var list = new StackPanel { Orientation = Orientation.Vertical };
        foreach (var value in values)
        {
            var selected = column.FilteredValue is null || current.Any(candidate => Equals(candidate, value));
            var check = new ElCheckbox
            {
                Content = value?.ToString() ?? string.Empty,
                IsChecked = selected,
                Tag = value,
                Size = ElSize.Small,
            };
            checks.Add(check);
            list.Children.Add(check);
        }

        var actions = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Right,
            Margin = ReadThicknessToken("ElTableFilterActionsGap", new Thickness(0, 8, 0, 0)),
        };
        var locale = ElLocale.For(this);
        var reset = new ElButton { Content = locale.TableFilterReset, Size = ElSize.Small };
        var confirm = new ElButton { Content = locale.TableFilterConfirm, Size = ElSize.Small };
        reset.Click += (_, _) =>
        {
            column.FilteredValue = null;
            _filterHandle?.Close();
            _filterHandle = null;
        };
        confirm.Click += (_, _) =>
        {
            var selected = new List<object?>();
            foreach (var check in checks)
            {
                if (check.IsChecked == true)
                {
                    selected.Add(check.Tag);
                }
            }

            column.FilteredValue = selected.Count == values.Count ? null : selected;
            _filterHandle?.Close();
            _filterHandle = null;
        };
        actions.Children.Add(reset);
        actions.Children.Add(confirm);
        list.Children.Add(actions);

        var panel = new Border
        {
            Child = list,
            Padding = ReadThicknessToken("ElTableFilterPadding", new Thickness(12)),
            MinWidth = ReadDoubleToken("ElTableFilterMinWidth", 160d),
        };
        panel.SetResourceReference(System.Windows.Controls.Border.BackgroundProperty, "ElBrushBgOverlay");
        var surface = ElDropDown.CreateSurface(this);
        surface.Child = panel;
        surface.Tag = "ElTableFilterPopup";
        _filterHandle = OverlayManager.Show(anchor, surface, new OverlayOptions
        {
            Placement = OverlayPlacement.BottomStart,
            Offset = ReadDoubleToken("ElTableFilterOffset", 4d),
        });
    }

    private void OnHeaderMouseDown(ElTableColumn column, ElTableColumnLayout layout, System.Windows.Controls.Border cell, MouseButtonEventArgs e)
    {
        if (column.Resizable && cell.IsMouseOver && e.GetPosition(cell).X >= layout.Width - 6d)
        {
            _resizingColumn = column;
            _resizeStartX = e.GetPosition(this).X;
            _resizeStartWidth = layout.Width;
            CaptureMouse();
            e.Handled = true;
            return;
        }

        if (ColumnDragEnabled && column.Children.Count == 0)
        {
            _dragColumn = column;
            _dragColumnStartX = e.GetPosition(this).X;
            _dragColumnTarget = null;
            CaptureMouse();
        }

        if (column.Sortable)
        {
            OnHeaderClick(column, e);
        }
    }

    private void OnHeaderClick(ElTableColumn column, MouseButtonEventArgs e)
    {
        if (!column.Sortable)
        {
            return;
        }

        var next = column.SortOrder switch
        {
            ElTableSortOrder.None => ElTableSortOrder.Ascending,
            ElTableSortOrder.Ascending => ElTableSortOrder.Descending,
            _ => ElTableSortOrder.None,
        };

        _suppressingSort = true;
        try
        {
            foreach (var other in Columns)
            {
                if (!ReferenceEquals(other, column) && other.SortOrder != ElTableSortOrder.None)
                {
                    other.SortOrder = ElTableSortOrder.None;
                }
            }
        }
        finally
        {
            _suppressingSort = false;
        }

        column.SortOrder = next;
        e.Handled = true;
    }

    private void OnHeaderCheckChanged(object sender, RoutedEventArgs e)
    {
        if (_suppressCheck || _headerCheckBox is null)
        {
            return;
        }

        SelectAll(_headerCheckBox.IsChecked == true);
    }

    private void UpdateSortIndicators()
    {
        foreach (var (column, up, down) in _sortIndicators)
        {
            up.SetResourceReference(
                Shape.FillProperty,
                column.SortOrder == ElTableSortOrder.Ascending ? "ElBrushPrimary" : "ElBrushTextPlaceholder");
            down.SetResourceReference(
                Shape.FillProperty,
                column.SortOrder == ElTableSortOrder.Descending ? "ElBrushPrimary" : "ElBrushTextPlaceholder");
        }
    }

    private void UpdateHeaderSelectionState()
    {
        if (_headerCheckBox is null)
        {
            return;
        }

        var total = 0;
        var selectedCount = 0;
        for (var i = 0; i < _view.Count; i++)
        {
            if (!IsRowSelectable(_view[i], i))
            {
                continue;
            }

            total++;
            if (_view[i] is not null && _selected.Contains(_view[i]))
            {
                selectedCount++;
            }
        }

        _suppressCheck = true;
        try
        {
            _headerCheckBox.IsChecked = total > 0 && selectedCount == total;
            _headerCheckBox.IsIndeterminate = selectedCount > 0 && selectedCount < total;
        }
        finally
        {
            _suppressCheck = false;
        }
    }
}
