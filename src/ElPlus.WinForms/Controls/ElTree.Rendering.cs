using System.Collections;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Drawing;
using System.Reflection;

namespace ElPlus.WinForms;

public partial class ElTree
{
    /// <inheritdoc />
    protected override void Render(Graphics g, ElWinTheme theme, RectangleF bounds)
    {
        g.Clear(theme.Color("BgBase"));
        RebuildVisible();
        var scale = DpiScale;
        var rowHeight = RowHeight;
        var font = theme.GetFont((float)theme.Scalar(ElTokenKeys.FontSizeBase), FontStyle.Regular, scale);
        if (_visible.Count == 0)
        {
            ElPainter.DrawText(
                g,
                EmptyText,
                Rectangle.Round(bounds),
                font,
                theme.Color("TextPlaceholder"),
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
            return;
        }

        var contentHeight = _visible.Count * rowHeight;
        var maxScroll = Math.Max(0, (int)Math.Ceiling((double)contentHeight - bounds.Height));
        _scrollOffset = ElMath.Clamp(_scrollOffset, 0, maxScroll);
        var (firstRow, lastRow) = ComputeVisibleRowRange(_visible.Count, rowHeight, _scrollOffset, bounds.Height);
        var state = g.Save();
        g.SetClip(bounds);
        var padLeft = ScaleF(8f);
        var indent = ScaleF(Indent);
        var chevron = ScaleF(18f);
        var gap = ScaleF(4f);
        var checkBox = ScaleF(16f);
        var checkGap = ScaleF(6f);
        using var linePen = new Pen(theme.Color("BorderLight"), 1f);

        if (ShowLine && _visible.Count > 0)
        {
            for (var i = firstRow; i <= lastRow; i++)
            {
                var (_, depth, _) = _visible[i];
                if (depth == 0)
                {
                    continue;
                }

                var rowTop = bounds.Y + i * rowHeight - _scrollOffset;
                var x = padLeft + depth * indent - chevron / 2f - gap;
                g.DrawLine(linePen, x, rowTop, x, rowTop + rowHeight);
            }
        }

        for (var i = firstRow; i <= lastRow; i++)
        {
            var rowTop = bounds.Y + i * rowHeight - _scrollOffset;
            var (node, depth, _) = _visible[i];
            var rowRect = new RectangleF(bounds.X + ScaleF(4f), rowTop + ScaleF(1f), Math.Max(0, bounds.Width - ScaleF(8f)), rowHeight - ScaleF(2f));
            var selected = ReferenceEquals(node, _selectedNode);
            if (selected)
            {
                ElPainter.FillRounded(g, rowRect, ScaleF(3f), theme.Color("PrimaryLight9"));
            }
            else if (i == _hoverIndex)
            {
                ElPainter.FillRounded(g, rowRect, ScaleF(3f), theme.Color("FillLight"));
            }

            var x = padLeft + depth * indent;
            if (node.HasChildren)
            {
                DrawChevron(g, theme, new RectangleF(x + (chevron - ScaleF(10f)) / 2f, rowTop + (rowHeight - ScaleF(10f)) / 2f, ScaleF(10f), ScaleF(10f)), node.IsExpanded, node.Disabled);
            }

            var textLeft = x + chevron + gap;
            if (Checkable)
            {
                var boxRect = new RectangleF(textLeft, rowTop + (rowHeight - checkBox) / 2f, checkBox, checkBox);
                DrawCheckbox(g, theme, boxRect, node);
                textLeft += checkBox + checkGap;
            }

            if (node.IsLoading)
            {
                ElPainter.DrawText(
                    g,
                    ElWinLocale.Current.LoadingEllipsisText,
                    Rectangle.Round(new RectangleF(textLeft, rowTop, Math.Max(0, bounds.Right - textLeft - ScaleF(12f)), rowHeight)),
                    font,
                    theme.Color("TextPlaceholder"),
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
            }
            else
            {
                ElPainter.DrawText(
                    g,
                    node.Text,
                    Rectangle.Round(new RectangleF(textLeft, rowTop, Math.Max(0, bounds.Right - textLeft - ScaleF(12f)), rowHeight)),
                    font,
                    node.Disabled
                        ? theme.Color("DisabledText")
                        : selected && HighlightCurrent ? theme.Color("Primary") : theme.Color("TextRegular"),
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
            }

            if (_dragging && ReferenceEquals(node, _dragTarget))
            {
                DrawDropIndicator(g, theme, rowRect, _dragDropType);
            }
        }

        g.Restore(state);
        DrawScrollBar(g, theme, bounds, maxScroll);

        if (Focused && ShowFocusCues && Enabled)
        {
            ElPainter.DrawFocusRing(g, RectangleF.Inflate(bounds, -1, -1), ScaleF(2f), theme.Color("Primary"), ScaleF(1.5f));
        }
    }

    /// <summary>
    /// 计算当前视口内需要绘制的行区间（含上下各 1 行缓冲），避免对长列表逐行空转。
    /// </summary>
    internal static (int First, int Last) ComputeVisibleRowRange(int count, int rowHeight, int scrollOffset, float viewportHeight)
    {
        if (count <= 0 || rowHeight <= 0 || viewportHeight <= 0f)
        {
            return (0, -1);
        }

        var first = Math.Max(0, scrollOffset / rowHeight - 1);
        var last = Math.Min(count - 1, (int)((scrollOffset + viewportHeight) / rowHeight) + 1);
        return (first, last);
    }

    private void DrawChevron(Graphics g, ElWinTheme theme, RectangleF rect, bool expanded, bool disabled)
    {
        using var pen = new Pen(
            disabled ? theme.Color("DisabledText") : theme.Color("TextSecondary"),
            Math.Max(1.5f, ScaleF(1.5f)))
        {
            StartCap = System.Drawing.Drawing2D.LineCap.Round,
            EndCap = System.Drawing.Drawing2D.LineCap.Round,
            LineJoin = System.Drawing.Drawing2D.LineJoin.Round,
        };
        var cx = rect.X + rect.Width / 2f;
        var cy = rect.Y + rect.Height / 2f;
        var hw = rect.Width * 0.32f;
        var hh = rect.Height * 0.32f;
        PointF[] points = expanded
            ? new[] { new PointF(cx - hw, cy - hh * 0.5f), new PointF(cx, cy + hh * 0.6f), new PointF(cx + hw, cy - hh * 0.5f) }
            : new[] { new PointF(cx - hw * 0.5f, cy - hh), new PointF(cx + hw * 0.6f, cy), new PointF(cx - hw * 0.5f, cy + hh) };
        g.DrawLines(pen, points);
    }

    private void DrawCheckbox(Graphics g, ElWinTheme theme, RectangleF rect, ElTreeNode node)
    {
        var radius = ScaleF(2f);
        var active = node.IsChecked || node.IsIndeterminate;
        var background = node.Disabled
            ? theme.Color("DisabledBg")
            : active ? theme.Color("Primary") : theme.Color("BgBase");
        var border = node.Disabled
            ? theme.Color("DisabledBorder")
            : active ? theme.Color("Primary") : theme.Color("Border");
        ElPainter.FillRounded(g, rect, radius, background);
        ElPainter.DrawRounded(g, rect, radius, border, ScaleF(1f));

        var mark = node.Disabled
            ? theme.Color("DisabledText")
            : theme.Color("White");
        if (node.IsChecked)
        {
            using var pen = new Pen(mark, Math.Max(1.5f, ScaleF(1.6f)))
            {
                StartCap = System.Drawing.Drawing2D.LineCap.Round,
                EndCap = System.Drawing.Drawing2D.LineCap.Round,
                LineJoin = System.Drawing.Drawing2D.LineJoin.Round,
            };
            var left = rect.X + rect.Width * 0.24f;
            var midX = rect.X + rect.Width * 0.44f;
            var right = rect.X + rect.Width * 0.76f;
            var midY = rect.Y + rect.Height * 0.55f;
            g.DrawLines(pen, new[]
            {
                new PointF(left, midY),
                new PointF(midX, rect.Y + rect.Height * 0.74f),
                new PointF(right, rect.Y + rect.Height * 0.28f),
            });
        }
        else if (node.IsIndeterminate)
        {
            using var pen = new Pen(mark, Math.Max(1.5f, ScaleF(1.6f)));
            var y = rect.Y + rect.Height / 2f;
            g.DrawLine(pen, rect.X + rect.Width * 0.26f, y, rect.Right - rect.Width * 0.26f, y);
        }
    }

    private void DrawDropIndicator(Graphics g, ElWinTheme theme, RectangleF rowRect, ElTreeDropType dropType)
    {
        using var pen = new Pen(theme.Color("Primary"), Math.Max(2f, ScaleF(2f)));
        switch (dropType)
        {
            case ElTreeDropType.Inner:
                ElPainter.FillRounded(g, rowRect, ScaleF(3f), theme.Color("PrimaryLight9"));
                ElPainter.DrawRounded(g, rowRect, ScaleF(3f), theme.Color("Primary"), ScaleF(1.5f));
                break;
            case ElTreeDropType.Before:
                g.DrawLine(pen, rowRect.Left, rowRect.Top + ScaleF(1f), rowRect.Right, rowRect.Top + ScaleF(1f));
                break;
            default:
                g.DrawLine(pen, rowRect.Left, rowRect.Bottom - ScaleF(1f), rowRect.Right, rowRect.Bottom - ScaleF(1f));
                break;
        }
    }

    private void DrawScrollBar(Graphics g, ElWinTheme theme, RectangleF bounds, int maxScroll)
    {
        if (maxScroll <= 0)
        {
            return;
        }

        var contentHeight = _visible.Count * RowHeight;
        var width = ScaleF(8f);
        var track = new RectangleF(bounds.Right - width - ScaleF(2f), bounds.Y + ScaleF(2f), width, bounds.Height - ScaleF(4f));
        ElPainter.FillRounded(g, track, width / 2f, theme.Color("FillLight"));
        var ratio = ElMath.Clamp(bounds.Height / contentHeight, 0f, 1f);
        var thumbHeight = Math.Max(ScaleF(24f), track.Height * ratio);
        var maxTop = Math.Max(0, track.Height - thumbHeight);
        var top = track.Y + maxTop * ((float)_scrollOffset / maxScroll);
        ElPainter.FillRounded(g, new RectangleF(track.X, top, width, thumbHeight), width / 2f, theme.Color("Border"));
    }

}
