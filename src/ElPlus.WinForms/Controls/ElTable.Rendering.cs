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
    /// <inheritdoc />
    protected override void Render(Graphics g, ElWinTheme theme, RectangleF bounds)
    {
        RebuildViewIfNeeded();
        var dpi = DpiScale;
        var h = ScaleF(HeaderHeight);
        var rowH = ScaleF(RowHeight);
        var selW = _showSelection ? ScaleF(36) : 0f;
        var bar = ScaleF(ScrollBarSize);
        var contentWidth = Math.Max(0, bounds.Width - bar);
        var bodyTop = _showHeader ? bounds.Top + h : bounds.Top;
        var bodyBottom = bounds.Bottom - (_showSummary ? rowH : 0);
        var bodyHeight = Math.Max(0, bodyBottom - bodyTop);
        var widths = Enumerable.Select(ComputeColumnWidths(), w => ScaleF(w)).ToList();
        var totalWidth = widths.Sum();
        var offsetX = ScaleF(_horizontalOffset);

        using var bgBrush = new SolidBrush(theme.Color("BgBase"));
        g.FillRectangle(bgBrush, Rectangle.Round(bounds));

        if (_border)
        {
            using var outerBorderPen = new Pen(theme.Color("BorderLight"), 1f);
            g.DrawRectangle(outerBorderPen, Rectangle.Round(new RectangleF(bounds.Left + 0.5f, bounds.Top + 0.5f, bounds.Width - 1, bounds.Height - 1)));
        }

        var font = theme.GetFont((float)theme.Scalar(ElTokenKeys.FontSizeBase, 14), FontStyle.Regular, dpi);
        var headFont = theme.GetFont((float)theme.Scalar(ElTokenKeys.FontSizeBase, 14), FontStyle.Bold, dpi);
        using var textBrush = new SolidBrush(theme.Color("TextPrimary"));
        using var headBrush = new SolidBrush(theme.Color("TextRegular"));
        using var borderPen = new Pen(theme.Color("BorderLight"), 1f);
        using var gridPen = new Pen(theme.Color("Border"), 1f);
        using var headBrushFill = new SolidBrush(theme.Color("FillLight"));
        using var hoverBrush = new SolidBrush(theme.Color("FillLight"));
        using var selectedBrush = new SolidBrush(theme.Color("PrimaryLight9"));
        using var stripeBrush = new SolidBrush(theme.Color("FillLight"));
        using var placeholderBrush = new SolidBrush(theme.Color("TextPlaceholder"));

        if (totalWidth > contentWidth + offsetX) offsetX = Math.Max(0, totalWidth - contentWidth);

        var visibleColumns = GetVisibleColumns();
        var colRects = new List<RectangleF>();
        var x = bounds.Left + selW - offsetX;
        foreach (var width in widths)
        {
            colRects.Add(new RectangleF(x, bounds.Top, width, _showHeader ? h : bodyHeight));
            x += width;
        }

        if (_showHeader)
        {
            g.FillRectangle(headBrushFill, new RectangleF(bounds.Left, bounds.Top, bounds.Width, h));
            if (selW > 0)
            {
                var selRect = new RectangleF(bounds.Left, bounds.Top, selW, h);
                g.FillRectangle(headBrushFill, selRect);
                g.DrawRectangle(borderPen, Rectangle.Round(selRect));
                DrawCheckBox(g, selRect, _view.Count > 0 && _view.All(v => v is not null && _selected.Contains(v)), theme, dpi);
            }
            for (var c = 0; c < colRects.Count; c++)
            {
                var rect = colRects[c];
                if (rect.Right < bounds.Left || rect.Left > bounds.Right) continue;
                var column = visibleColumns[c];
                g.DrawRectangle(borderPen, Rectangle.Round(rect));
                var label = column.Header ?? string.Empty;
                if (_sortColumnIndex >= 0 && ReferenceEquals(Columns[_sortColumnIndex], column) && _sortOrder != ElTableSortOrder.None)
                {
                    label += _sortOrder == ElTableSortOrder.Ascending ? " ↑" : " ↓";
                }
                var sortFlags = ResolveTextFlags(column.Align);
                ElPainter.DrawText(g, label, Rectangle.Round(rect), headFont, headBrush.Color, sortFlags);
                if (c == _hoverHeaderColumn && _columnDragEnabled)
                {
                    ElPainter.FillRounded(g, new RectangleF(rect.Left, rect.Top, ScaleF(3), rect.Height),
                        ScaleF(1), theme.Color("Primary"));
                }
            }
            g.DrawLine(gridPen, bounds.Left, bounds.Top + h, bounds.Right, bounds.Top + h);
        }

        var clip = new RectangleF(bounds.Left, bodyTop, contentWidth, bodyHeight);
        g.SetClip(Rectangle.Round(clip));
        try
        {
            var first = Math.Max(0, _scrollOffset / RowHeight);
            var last = Math.Min(_view.Count - 1, (int)Math.Ceiling((float)(_scrollOffset + bodyHeight) / RowHeight) + 1);
            var spanSkip = new HashSet<(int Row, int Col)>();
            for (var r = first; r <= last && r < _view.Count; r++)
            {
                var item = _view[r];
                var ry = bodyTop + ScaleF(r * RowHeight - _scrollOffset);
                var rowRect = new RectangleF(bounds.Left, ry, totalWidth + selW, rowH);
                var isCurrent = HighlightCurrentRow && item is not null && Equals(item, _currentRow);
                var isSelected = item is not null && _selected.Contains(item);
                if (isSelected || isCurrent) g.FillRectangle(selectedBrush, rowRect);
                else if (Stripe && r % 2 == 1) g.FillRectangle(stripeBrush, rowRect);
                else if (r == _hoverRow) g.FillRectangle(hoverBrush, rowRect);

                if (selW > 0)
                {
                    var cell = new RectangleF(bounds.Left, ry, selW, rowH);
                    g.DrawRectangle(gridPen, Rectangle.Round(cell));
                    DrawCheckBox(g, cell, isSelected, theme, dpi);
                }

                for (var c = 0; c < colRects.Count; c++)
                {
                    if (spanSkip.Contains((r, c))) continue;
                    var rect = new RectangleF(colRects[c].Left, ry, colRects[c].Width, rowH);
                    var column = visibleColumns[c];
                    var rowSpan = 1;
                    var colSpan = 1;
                    if (_spanMethod is not null)
                    {
                        var span = _spanMethod(new ElTableCellContext(item, r, c, column));
                        if (span.RowSpan == 0 || span.ColumnSpan == 0) continue;
                        rowSpan = Math.Max(1, span.RowSpan);
                        colSpan = Math.Max(1, Math.Min(span.ColumnSpan, colRects.Count - c));
                        for (var sr = r; sr < Math.Min(_view.Count, r + rowSpan); sr++)
                            for (var sc = c; sc < c + colSpan; sc++)
                                if (sr != r || sc != c) spanSkip.Add((sr, sc));
                        rect.Width = colRects.Skip(c).Take(colSpan).Sum(w => w.Width);
                        rect.Height = ScaleF(RowHeight * rowSpan);
                    }
                    g.DrawRectangle(gridPen, Rectangle.Round(rect));
                    var text = GetCellValue(item, column);
                    if (_treeDepth.TryGetValue(item!, out var depth) && depth > 0)
                    {
                        var indent = ScaleF(14 * depth);
                        rect.X += indent;
                        rect.Width -= indent;
                    }
                    var flags = ResolveTextFlags(column.Align);
                    ElPainter.DrawText(g, text, Rectangle.Round(rect), font, textBrush.Color, flags);
                }
                g.DrawLine(gridPen, bounds.Left, ry + rowH, bounds.Right, ry + rowH);
            }

            if (_view.Count == 0 && _emptyContent is not string)
            {
                var label = _isLoading ? ElWinLocale.Current.LoadingEllipsisText : _emptyText;
                ElPainter.DrawText(g, label, Rectangle.Round(new RectangleF(bounds.Left, bodyTop, contentWidth, bodyHeight)),
                    font, placeholderBrush.Color, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            }
            if (_emptyContent is string emptyText)
            {
                ElPainter.DrawText(g, emptyText, Rectangle.Round(new RectangleF(bounds.Left, bodyTop, contentWidth, bodyHeight)),
                    font, placeholderBrush.Color, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            }
            if (_appendContent is string appendText)
            {
                ElPainter.DrawText(g, appendText, Rectangle.Round(new RectangleF(bounds.Left, bodyBottom - rowH, contentWidth, rowH)),
                    font, placeholderBrush.Color, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            }
        }
        finally { g.ResetClip(); }

        if (_showSummary)
        {
            var summaryY = bodyBottom;
            using var summaryBrush = new SolidBrush(theme.Color("FillLight"));
            g.FillRectangle(summaryBrush, new RectangleF(bounds.Left, summaryY, bounds.Width, rowH));
            g.DrawLine(gridPen, bounds.Left, summaryY, bounds.Right, summaryY);
            var summaryValues = _summaryMethod?.Invoke(new ElTableSummaryContext(visibleColumns, _view));
            if (summaryValues is not null)
            {
                for (var c = 0; c < colRects.Count && c < summaryValues.Count; c++)
                {
                    var rect = new RectangleF(colRects[c].Left, summaryY, colRects[c].Width, rowH);
                    ElPainter.DrawText(g, FormatCell(summaryValues[c]), Rectangle.Round(rect), font, textBrush.Color,
                        ResolveTextFlags(visibleColumns[c].Align));
                }
            }
        }

        if (_view.Count * RowHeight > bodyHeight)
        {
            var trackH = Math.Max(20f, bodyHeight - ScaleF(24));
            var thumbH = Math.Max(16f, trackH * bodyHeight / (_view.Count * RowHeight));
            var ratio = _scrollOffset / (float)Math.Max(1, _view.Count * RowHeight - bodyHeight);
            var thumbY = bodyTop + ratio * (trackH - thumbH);
            var sb = new RectangleF(bounds.Right - bar, bodyTop, bar, bodyHeight);
            using var trackBrush = new SolidBrush(theme.Color("FillLight"));
            g.FillRectangle(trackBrush, sb);
            using var thumbBrush = new SolidBrush(theme.Color("Border"));
            ElPainter.FillRounded(g, new RectangleF(sb.Left + ScaleF(2), thumbY, sb.Width - ScaleF(4), thumbH), ScaleF(4), thumbBrush.Color);
        }
    }

    private static void DrawCheckBox(Graphics g, RectangleF cell, bool selected, ElWinTheme theme, float dpi)
    {
        var size = ScaleF(14, dpi);
        var box = new RectangleF(cell.Left + (cell.Width - size) / 2, cell.Top + (cell.Height - size) / 2, size, size);
        using var pen = new Pen(theme.Color(selected ? "Primary" : "Border"), 1.5f);
        using var fill = new SolidBrush(theme.Color(selected ? "Primary" : "BgBase"));
        g.FillRectangle(fill, Rectangle.Round(box));
        g.DrawRectangle(pen, Rectangle.Round(box));
        if (selected)
        {
            using var tick = new Pen(theme.Color("BgBase"), 1.8f);
            g.DrawLines(tick, new[]
            {
                new PointF(box.Left + size * 0.22f, box.Top + size * 0.52f),
                new PointF(box.Left + size * 0.43f, box.Top + size * 0.74f),
                new PointF(box.Left + size * 0.78f, box.Top + size * 0.28f),
            });
        }
    }

    private static float ScaleF(float dip, float dpi) => dip * dpi / 96f;

}
