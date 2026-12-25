using System.ComponentModel;

namespace ElPlus.WinForms;

/// <summary>
/// 间距布局容器，对应 Element Plus 的 <c>el-space</c>。
/// 按统一间距排列子控件，支持水平 / 垂直方向与自动换行。
/// </summary>
public class ElSpace : Panel
{
    private int _spacing = -1;
    private Orientation _direction = Orientation.Horizontal;
    private bool _wrap;

    /// <summary>初始化间距容器。</summary>
    public ElSpace()
    {
        DoubleBuffered = true;
        AutoSize = true;
        AutoSizeMode = AutoSizeMode.GrowAndShrink;
    }

    /// <summary>间距（DIP），默认使用主题 <c>ElSpacingSm</c> 令牌。</summary>
    [DefaultValue(-1)]
    public int Spacing
    {
        get => _spacing;
        set
        {
            _spacing = value;
            PerformLayout();
            Invalidate();
        }
    }

    /// <summary>排列方向，默认水平。</summary>
    [DefaultValue(Orientation.Horizontal)]
    public Orientation Direction
    {
        get => _direction;
        set
        {
            _direction = value;
            PerformLayout();
            Invalidate();
        }
    }

    /// <summary>是否在空间不足时换行（仅水平方向有效），默认 false。</summary>
    [DefaultValue(false)]
    public bool Wrap
    {
        get => _wrap;
        set
        {
            _wrap = value;
            PerformLayout();
            Invalidate();
        }
    }

    private bool _layingOut;

    private ElSpaceAlignment _alignment = ElSpaceAlignment.Center;

    /// <summary>交叉轴对齐方式，默认 <see cref="ElSpaceAlignment.Center"/>。</summary>
    [DefaultValue(ElSpaceAlignment.Center)]
    public ElSpaceAlignment Alignment
    {
        get => _alignment;
        set
        {
            if (_alignment == value)
            {
                return;
            }

            _alignment = value;
            PerformLayout();
            Invalidate();
        }
    }

    /// <summary>按 <see cref="Alignment"/> 计算子控件在交叉轴上的偏移。</summary>
    /// <param name="child">子控件。</param>
    /// <param name="lineThickness">交叉轴可用厚度（像素）。</param>
    /// <param name="crossSize">子控件交叉轴尺寸（像素）。</param>
    /// <returns>交叉轴起始偏移（像素）。</returns>
    private int ResolveCrossOffset(Control child, int lineThickness, int crossSize)
    {
        var extra = Math.Max(0, lineThickness - crossSize);
        return Alignment switch
        {
            ElSpaceAlignment.Start => 0,
            ElSpaceAlignment.End => extra,
            ElSpaceAlignment.Stretch => 0,
            ElSpaceAlignment.Baseline => Math.Min(extra, child.Margin.Top),
            _ => extra / 2,
        };
    }

    /// <summary>拉伸模式下把子控件撑满交叉轴。</summary>
    private void ApplyStretch(Control child, Orientation direction, int lineThickness)
    {
        if (Alignment != ElSpaceAlignment.Stretch)
        {
            return;
        }

        if (direction == Orientation.Vertical)
        {
            var target = Math.Max(1, lineThickness);
            if (child.Width != target)
            {
                child.Width = target;
            }
        }
        else
        {
            var target = Math.Max(1, lineThickness);
            if (child.Height != target)
            {
                child.Height = target;
            }
        }
    }

    /// <inheritdoc />
    protected override void OnLayout(LayoutEventArgs levent)
    {
        if (_layingOut)
        {
            return;
        }

        base.OnLayout(levent);
        _layingOut = true;
        try
        {
            LayoutChildren();
        }
        finally
        {
            _layingOut = false;
        }
    }

    private void LayoutChildren()
    {
        var spacing = ResolveSpacing();
        var children = Controls.Cast<Control>().Where(c => c.Visible).ToList();
        if (children.Count == 0)
        {
            return;
        }

        if (Direction == Orientation.Vertical)
        {
            var y = Padding.Top;
            var width = Padding.Horizontal;
            var lineThickness = Math.Max(1, ClientSize.Width - Padding.Horizontal);
            foreach (var child in children)
            {
                ApplyStretch(child, Orientation.Vertical, lineThickness);
                child.Location = new Point(Padding.Left + ResolveCrossOffset(child, lineThickness, child.Width), y);
                y += child.Height + spacing;
                width = Math.Max(width, child.Width);
            }

            SetAutoSizeCore(width, y - spacing + Padding.Bottom);
            return;
        }

        var maxWidth = Wrap ? Math.Max(1, ClientSize.Width - Padding.Horizontal) : int.MaxValue;
        var x = Padding.Left;
        var rowY = Padding.Top;
        var rowHeight = 0;
        var usedWidth = 0;
        var row = new List<Control>();
        void FlushRow()
        {
            if (row.Count == 0)
            {
                return;
            }

            var lineThickness = Math.Max(1, rowHeight);
            foreach (var item in row)
            {
                ApplyStretch(item, Orientation.Horizontal, lineThickness);
                item.Top = rowY + ResolveCrossOffset(item, lineThickness, item.Height);
            }

            row.Clear();
        }

        foreach (var child in children)
        {
            if (Wrap && x > Padding.Left && x + child.Width > Padding.Left + maxWidth)
            {
                FlushRow();
                x = Padding.Left;
                rowY += rowHeight + spacing;
                rowHeight = 0;
            }

            child.Location = new Point(x, rowY);
            row.Add(child);
            x += child.Width + spacing;
            rowHeight = Math.Max(rowHeight, child.Height);
            usedWidth = Math.Max(usedWidth, x - spacing);
        }

        FlushRow();
        SetAutoSizeCore(usedWidth + Padding.Right, rowY + rowHeight + Padding.Bottom);
    }

    private void SetAutoSizeCore(int width, int height)
    {
        if (AutoSize && (Width != width || Height != height))
        {
            Size = new Size(Math.Max(1, width), Math.Max(1, height));
        }
    }

    private int ResolveSpacing()
    {
        if (_spacing >= 0)
        {
            return Math.Max(1, (int)Math.Round(_spacing * DpiScaleValue));
        }

        var dip = ElWinThemeManager.ResolveFor(this).Scalar(ElTokenKeys.SpacingSm, 8);
        return Math.Max(1, (int)Math.Round(dip * DpiScaleValue));
    }

    private float DpiScaleValue => DeviceDpi <= 0 ? 1f : DeviceDpi / 96f;
}
