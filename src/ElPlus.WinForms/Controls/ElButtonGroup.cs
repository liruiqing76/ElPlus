using System.ComponentModel;
using System.Drawing;

namespace ElPlus.WinForms;

/// <summary>按钮组排列方向，对应 Element Plus <c>el-button-group</c> 的纵向 / 横向。</summary>
public enum ElGroupDirection
{
    /// <summary>横向排列（默认）。</summary>
    Horizontal,

    /// <summary>纵向排列。</summary>
    Vertical,
}

/// <summary>
/// WinForms 按钮组容器，对应 Element Plus 的 <c>el-button-group</c>。
/// 横向或纵向紧密排列子控件，不改变子控件自身尺寸与外观。
/// </summary>
public class ElButtonGroup : Control
{
    private bool _vertical;
    private int _spacing;
    private ElSize? _size;

    /// <summary>初始化按钮组。</summary>
    public ElButtonGroup()
    {
        SetStyle(
            ControlStyles.UserPaint |
            ControlStyles.AllPaintingInWmPaint |
            ControlStyles.OptimizedDoubleBuffer |
            ControlStyles.SupportsTransparentBackColor,
            true);
        BackColor = Color.Transparent;
        base.Size = new Size(220, 32);
        Margin = new Padding(0);
        Padding = new Padding(0);
    }

    /// <summary>是否纵向排列，默认 false（横向）。</summary>
    [DefaultValue(false)]
    public bool Vertical
    {
        get => _vertical;
        set
        {
            if (_vertical == value)
            {
                return;
            }

            _vertical = value;
            ArrangeChildren();
        }
    }

    /// <summary>相邻子控件之间的间距（像素），默认 0。</summary>
    [DefaultValue(0)]
    public int Spacing
    {
        get => _spacing;
        set
        {
            var normalized = Math.Max(0, value);
            if (_spacing == normalized)
            {
                return;
            }

            _spacing = normalized;
            ArrangeChildren();
        }
    }

    /// <summary>排列方向，默认 <see cref="ElGroupDirection.Horizontal"/>；与 <see cref="Vertical"/> 联动。</summary>
    [DefaultValue(ElGroupDirection.Horizontal)]
    public ElGroupDirection Direction
    {
        get => _vertical ? ElGroupDirection.Vertical : ElGroupDirection.Horizontal;
        set => Vertical = value == ElGroupDirection.Vertical;
    }

    /// <summary>
    /// 尺寸档位，默认 null（继承 <see cref="ElWinSizeScope"/> 的作用域尺寸）；设置后同步到子按钮。
    /// 对齐 WPF ElButtonGroup 的 Size 属性：WinForms 中 Size 已被控件尺寸占用，故沿用 <see cref="ElControlBase.ControlSize"/> 命名。
    /// </summary>
    [DefaultValue(null)]
    public ElSize? ControlSize
    {
        get => _size;
        set
        {
            if (_size == value)
            {
                return;
            }

            _size = value;
            ApplySizeToChildren();
        }
    }

    /// <inheritdoc />
    protected override void OnControlAdded(ControlEventArgs e)
    {
        base.OnControlAdded(e);
        ApplySizeToChild(e.Control);
        ArrangeChildren();
    }

    private void ApplySizeToChildren()
    {
        foreach (Control child in Controls)
        {
            ApplySizeToChild(child);
        }

        ArrangeChildren();
    }

    private void ApplySizeToChild(Control? child)
    {
        if (child is ElButton button)
        {
            button.ControlSize = _size;
        }
    }

    /// <inheritdoc />
    protected override void OnControlRemoved(ControlEventArgs e)
    {
        base.OnControlRemoved(e);
        ArrangeChildren();
    }

    /// <summary>按当前方向与间距重新排列子控件。</summary>
    public void ArrangeChildren()
    {
        var offset = 0;
        foreach (Control child in Controls)
        {
            if (!child.Visible)
            {
                continue;
            }

            if (_vertical)
            {
                child.Location = new Point(0, offset);
                offset += child.Height + _spacing;
            }
            else
            {
                child.Location = new Point(offset, 0);
                offset += child.Width + _spacing;
            }
        }
    }
}
