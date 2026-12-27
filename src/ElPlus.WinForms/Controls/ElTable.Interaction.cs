using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Drawing;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace ElPlus.WinForms;

public partial class ElTable
{
    private (int Row, int Col, RectangleF Rect) HitTest(int x, int y)
    {
        RebuildViewIfNeeded();
        var widths = ComputeColumnWidths();
        var column = GetVisibleColumns();
        var selW = _showSelection ? 36 : 0;
        var headerH = _showHeader ? HeaderHeight : 0;
        var offsetX = _horizontalOffset;
        var totalWidth = widths.Sum(w => (int)w);
        if (totalWidth + selW - offsetX < ClientSize.Width - ScrollBarSize)
            offsetX = Math.Max(0, totalWidth + selW - ClientSize.Width + ScrollBarSize);

        var px = x + offsetX - selW;
        var col = -1;
        var cx = 0;
        for (var i = 0; i < widths.Count; i++)
        {
            if (px >= cx && px < cx + widths[i]) { col = i; break; }
            cx += (int)widths[i];
        }
        var row = y >= headerH ? (y - headerH + _scrollOffset) / RowHeight : -1;
        if (row >= _view.Count) row = -1;
        var rect = col >= 0
            ? new RectangleF(selW + cx - offsetX, headerH, widths[col], y < headerH ? headerH : RowHeight)
            : RectangleF.Empty;
        return (row, col, rect);
    }

    /// <inheritdoc />
    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        RebuildViewIfNeeded();
        var hit = HitTest(e.X, e.Y);
        var headerH = _showHeader ? HeaderHeight : 0;

        if (e.Button == MouseButtons.Left && e.Clicks == 2)
        {
            if (hit.Row < 0 && hit.Col >= 0 && e.Y < headerH)
            {
                var col = GetVisibleColumns()[hit.Col];
                CellDoubleClick?.Invoke(this, new ElTableCellEventArgs(-1, Columns.IndexOf(col), col, null, col.Header));
            }
            else if (hit.Row >= 0)
            {
                var item = _view[hit.Row];
                if (hit.Col >= 0)
                {
                    var col = GetVisibleColumns()[hit.Col];
                    CellDoubleClick?.Invoke(this, new ElTableCellEventArgs(hit.Row, Columns.IndexOf(col), col, item, GetCellValue(item, col)));
                }
                RowDoubleClick?.Invoke(this, new ElTableRowEventArgs(hit.Row, item));
            }
            return;
        }

        if (e.Button != MouseButtons.Left) return;

        if (e.Y < headerH)
        {
            _dragStartX = e.X;
            if (hit.Col >= 0)
            {
                _dragColumnIndex = hit.Col;
                _dragColumn = GetVisibleColumns()[hit.Col];
                _dragColumnTarget = hit.Col;
            }
            return;
        }

        if (_showSelection && e.X < 36)
        {
            if (hit.Row >= 0) ToggleRowSelection(_view[hit.Row]);
            return;
        }

        if (hit.Row >= 0)
        {
            SelectedIndex = hit.Row;
            SetCurrentRow(_view[hit.Row]);
            RowClick?.Invoke(this, new ElTableRowEventArgs(hit.Row, _view[hit.Row]));
            if (hit.Col >= 0)
            {
                var col = GetVisibleColumns()[hit.Col];
                CellClick?.Invoke(this, new ElTableCellEventArgs(hit.Row, Columns.IndexOf(col), col, _view[hit.Row], GetCellValue(_view[hit.Row], col)));
            }
            if (_treeProps is not null && _treeDepth.TryGetValue(_view[hit.Row]!, out var depth))
            {
                if (e.X >= 36 + depth * 14 && e.X < 36 + (depth + 1) * 14)
                {
                    ToggleRowExpansion(_view[hit.Row]!);
                    return;
                }
            }
            if (_rowDragEnabled)
            {
                _dragRowIndex = hit.Row;
                _dragRowTarget = hit.Row;
                _dragStartY = e.Y;
                _dragRowActive = false;
            }
        }
    }

    /// <inheritdoc />
    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        var hit = HitTest(e.X, e.Y);
        var headerH = _showHeader ? HeaderHeight : 0;
        var newHoverRow = e.Y < headerH ? -1 : hit.Row;
        var newHoverHeader = e.Y < headerH ? hit.Col : -1;
        if (newHoverRow != _hoverRow || newHoverHeader != _hoverHeaderColumn)
        {
            _hoverRow = newHoverRow;
            _hoverHeaderColumn = newHoverHeader;
            Invalidate();
        }

        if (_columnDragEnabled && _dragColumn is not null)
        {
            var widths = ComputeColumnWidths();
            var selW = _showSelection ? 36 : 0;
            var pos = e.X + _horizontalOffset - selW;
            var acc = 0;
            var target = 0;
            for (var i = 0; i < widths.Count; i++)
            {
                if (pos >= acc + widths[i] / 2) target = i + 1;
                acc += (int)widths[i];
            }
            _dragColumnTarget = Math.Min(GetVisibleColumns().Count - 1, Math.Max(0, target));
        }

        if (_rowDragEnabled && _dragRowIndex >= 0 && Math.Abs(e.Y - _dragStartY) > 4)
        {
            _dragRowActive = true;
            _dragRowTarget = Math.Max(0, Math.Min(_view.Count - 1, (e.Y - headerH + _scrollOffset) / RowHeight));
        }

        if (_showOverflowTooltip && e.Y >= headerH && hit.Row >= 0 && hit.Col >= 0)
        {
            var col = GetVisibleColumns()[hit.Col];
            var text = GetCellValue(_view[hit.Row], col);
            var font = Theme.GetFont((float)Theme.Scalar(ElTokenKeys.FontSizeBase, 14), FontStyle.Regular, DpiScale);
            if (!string.IsNullOrEmpty(text) && ElPainter.MeasureText(text, font).Width > hit.Rect.Width)
                ElWinOverlayManager.ShowTooltip(this, text!);
            else
                ElWinOverlayManager.HideTooltip();
        }
        else if (_showOverflowTooltip)
        {
            ElWinOverlayManager.HideTooltip();
        }
    }

    /// <inheritdoc />
    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        var hit = HitTest(e.X, e.Y);
        var headerH = _showHeader ? HeaderHeight : 0;

        if (e.Button == MouseButtons.Right)
        {
            if (e.Y < headerH)
            {
                if (hit.Col >= 0)
                {
                    var col = GetVisibleColumns()[hit.Col];
                    HeaderContextMenu?.Invoke(this, new ElTableCellEventArgs(-1, Columns.IndexOf(col), col, null, col.Header));
                }
            }
            else if (hit.Row >= 0)
            {
                var item = _view[hit.Row];
                if (hit.Col >= 0)
                {
                    var col = GetVisibleColumns()[hit.Col];
                    CellContextMenu?.Invoke(this, new ElTableCellEventArgs(hit.Row, Columns.IndexOf(col), col, item, GetCellValue(item, col)));
                }
                RowContextMenu?.Invoke(this, new ElTableRowEventArgs(hit.Row, item));
            }
            _dragColumn = null;
            _dragRowIndex = -1;
            return;
        }

        if (e.Button != MouseButtons.Left) return;

        if (_dragColumn is null && e.Y < headerH && hit.Col >= 0)
        {
            var column = GetVisibleColumns()[hit.Col];
            var index = Columns.IndexOf(column);
            HeaderClick?.Invoke(this, new ElTableCellEventArgs(-1, index, column, null, column.Header));
            if (column.Sortable) SortBy(index, !(_sortColumnIndex == index && _sortAscending));
            return;
        }

        if (_dragColumn is null && !_dragRowActive && e.Y >= headerH && hit.Row >= 0 && SelectedIndex != hit.Row)
        {
            SelectedIndex = hit.Row;
            RowClick?.Invoke(this, new ElTableRowEventArgs(hit.Row, _view[hit.Row]));
            if (hit.Col >= 0)
            {
                var col = GetVisibleColumns()[hit.Col];
                CellClick?.Invoke(this, new ElTableCellEventArgs(hit.Row, Columns.IndexOf(col), col, _view[hit.Row], GetCellValue(_view[hit.Row], col)));
            }
        }

        if (_dragColumn is not null)
        {
            var moved = _dragColumnIndex != _dragColumnTarget;
            if (moved)
            {
                SyncColumnOrder();
                var from = _columnOrder.IndexOf(_dragColumn);
                if (from >= 0)
                {
                    var to = Math.Max(0, Math.Min(_columnOrder.Count - 1, _dragColumnTarget));
                    _columnOrder.RemoveAt(from);
                    _columnOrder.Insert(to, _dragColumn);
                    _orderDirty = false;
                    Invalidate();
                }
            }
            if (!moved && e.Y < headerH)
            {
                var index = Columns.IndexOf(_dragColumn);
                HeaderClick?.Invoke(this, new ElTableCellEventArgs(-1, index, _dragColumn, null, _dragColumn.Header));
                if (_dragColumn.Sortable) SortBy(index, !(_sortColumnIndex == index && _sortAscending));
            }
            _dragColumn = null;
            _dragColumnIndex = -1;
            _dragColumnTarget = -1;
            return;
        }

        if (_dragRowActive && _dragRowIndex >= 0 && _dragRowTarget >= 0 && _dragRowIndex != _dragRowTarget)
        {
            var sourceIndex = _dragRowIndex;
            var targetIndex = _dragRowTarget;
            RowDrop?.Invoke(this, new ElTableRowDropEventArgs(sourceIndex, targetIndex));
            var list = (_itemsSource as IList) ?? _items;
            if (sourceIndex >= 0 && sourceIndex < list.Count && targetIndex >= 0 && targetIndex < list.Count)
            {
                var item = list[sourceIndex];
                list.RemoveAt(sourceIndex);
                list.Insert(targetIndex, item);
                InvalidateView();
            }
        }
        _dragRowIndex = -1;
        _dragRowActive = false;
    }

    /// <inheritdoc />
    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        _hoverRow = -1;
        _hoverHeaderColumn = -1;
        _dragColumn = null;
        _dragRowIndex = -1;
        _dragRowActive = false;
        if (_showOverflowTooltip) ElWinOverlayManager.HideTooltip();
        Invalidate();
    }

    /// <inheritdoc />
    protected override void OnMouseWheel(MouseEventArgs e)
    {
        base.OnMouseWheel(e);
        SetScroll(_scrollOffset - (e.Delta > 0 ? RowHeight : -RowHeight), _horizontalOffset);
    }

    /// <inheritdoc />
    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        RebuildViewIfNeeded();
        switch (e.KeyCode)
        {
            case Keys.Down:
                MoveSelection(1);
                break;
            case Keys.Up:
                MoveSelection(-1);
                break;
            case Keys.Home:
                if (_view.Count > 0)
                {
                    SelectedIndex = 0;
                    EnsureRowVisible(0);
                }

                break;
            case Keys.End:
                if (_view.Count > 0)
                {
                    SelectedIndex = _view.Count - 1;
                    EnsureRowVisible(_view.Count - 1);
                }

                break;
            case Keys.PageUp:
                MoveSelection(-VisibleRows);
                break;
            case Keys.PageDown:
                MoveSelection(VisibleRows);
                break;
            case Keys.Space:
                if (_selectedIndex >= 0)
                {
                    ToggleRowSelection(_view[_selectedIndex]);
                }

                break;
            default:
                return;
        }

        e.Handled = true;
    }

    /// <inheritdoc />
    protected override bool IsInputKey(Keys keyData) =>
        keyData is Keys.Up or Keys.Down or Keys.Home or Keys.End or Keys.PageUp or Keys.PageDown or Keys.Space
            || base.IsInputKey(keyData);

    /// <summary>按步进移动当前行（键盘 Down / Up / PageUp / PageDown），并把目标行滚进可视区。</summary>
    /// <param name="delta">步进行数，正值向下。</param>
    private void MoveSelection(int delta)
    {
        if (_view.Count == 0)
        {
            return;
        }

        var index = ElMath.Clamp((_selectedIndex < 0 ? (delta > 0 ? -1 : _view.Count) : _selectedIndex) + delta, 0, _view.Count - 1);
        SelectedIndex = index;
        EnsureRowVisible(index);
    }

    /// <summary>一页可见的行数（按当前主体高度估算，至少 1）。</summary>
    private int VisibleRows => Math.Max(1, BodyHeight / RowHeight);

    /// <summary>表格主体（表头 / 汇总行之外）的绘制高度。</summary>
    private int BodyHeight => Math.Max(0, ClientSize.Height - (_showHeader ? HeaderHeight : 0) - (ShowSummary ? RowHeight : 0));

    /// <summary>把指定行滚动进可视区（键盘导航跟随滚动）。</summary>
    /// <param name="index">行显示索引。</param>
    private void EnsureRowVisible(int index)
    {
        var bodyHeight = BodyHeight;
        if (bodyHeight <= 0)
        {
            return;
        }

        var top = index * RowHeight;
        if (top < _scrollOffset)
        {
            SetScroll(top, _horizontalOffset);
        }
        else if (top + RowHeight > _scrollOffset + bodyHeight)
        {
            SetScroll(top + RowHeight - bodyHeight, _horizontalOffset);
        }
    }
}
