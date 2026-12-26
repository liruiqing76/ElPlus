using System.ComponentModel;
using System.Drawing;

namespace ElPlus.WinForms;

/// <summary>分栏方向。</summary>
public enum ElSplitterOrientation
{
    /// <summary>左右分栏（默认）。</summary>
    Horizontal,

    /// <summary>上下分栏。</summary>
    Vertical,
}

/// <summary>
/// WinForms 可拖拽分栏面板，对应 Element Plus 的 <c>el-splitter</c>。
/// 在 <see cref="First"/> 与 <see cref="Second"/> 之间绘制可拖拽分隔条，实时更新 <see cref="Ratio"/>。
/// </summary>
public class ElSplitter : ElControlBase
{
    private const int DividerDip = 6;
    private Control? _first;
    private Control? _second;
    private ElSplitterOrientation _orientation = ElSplitterOrientation.Horizontal;
    private double _ratio = 0.5;
    private int _minFirst;
    private int _minSecond;
    private bool _dragging;

    /// <summary>初始化分栏面板。</summary>
    public ElSplitter()
    {
        Size = new Size(420, 200);
        AccessibleRole = AccessibleRole.Pane;
    }

    /// <summary>第一栏控件，默认 null。</summary>
    [DefaultValue(null)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Control? First
    {
        get => _first;
        set => SetPane(ref _first, value);
    }

    /// <summary>第二栏控件，默认 null。</summary>
    [DefaultValue(null)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Control? Second
    {
        get => _second;
        set => SetPane(ref _second, value);
    }

    /// <summary>分栏方向，默认 <see cref="ElSplitterOrientation.Horizontal"/>（左右）。</summary>
    [DefaultValue(ElSplitterOrientation.Horizontal)]
    public ElSplitterOrientation Orientation
    {
        get => _orientation;
        set
        {
            if (_orientation == value)
            {
                return;
            }

            _orientation = value;
            PerformLayout();
            Invalidate();
        }
    }

    /// <summary>第一栏占比（0~1），默认 0.5；赋值会被钳制到 [0.05, 0.95]。</summary>
    [DefaultValue(0.5d)]
    public double Ratio
    {
        get => _ratio;
        set
        {
            var normalized = ElMath.Clamp(value, 0.05, 0.95);
            if (Math.Abs(_ratio - normalized) < 0.0001)
            {
                return;
            }

            _ratio = normalized;
            PerformLayout();
            Invalidate();
            RatioChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <summary>第一栏最小像素尺寸，默认 0。</summary>
    [DefaultValue(0)]
    public int MinFirst
    {
        get => _minFirst;
        set
        {
            _minFirst = Math.Max(0, value);
            PerformLayout();
        }
    }

    /// <summary>第二栏最小像素尺寸，默认 0。</summary>
    [DefaultValue(0)]
    public int MinSecond
    {
        get => _minSecond;
        set
        {
            _minSecond = Math.Max(0, value);
            PerformLayout();
        }
    }

    /// <summary>占比变化时触发。</summary>
    public event EventHandler? RatioChanged;

    /// <inheritdoc />
    protected override void OnLayout(LayoutEventArgs e)
    {
        base.OnLayout(e);
        LayoutPanes();
    }

    /// <inheritdoc />
    protected override void OnThemeChanged()
    {
        Invalidate();
        base.OnThemeChanged();
    }

    /// <inheritdoc />
    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button == MouseButtons.Left && Enabled && IsOnDivider(e.Location))
        {
            _dragging = true;
            Capture = true;
            Focus();
        }
    }

    /// <inheritdoc />
    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (_dragging)
        {
            UpdateRatioFromPoint(e.Location);
        }
        else if (IsHandleCreated)
        {
            Cursor = IsOnDivider(e.Location)
                ? _orientation == ElSplitterOrientation.Horizontal ? Cursors.VSplit : Cursors.HSplit
                : Cursors.Default;
        }
    }

    /// <inheritdoc />
    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (_dragging)
        {
            _dragging = false;
            Capture = false;
        }
    }

    /// <inheritdoc />
    protected override void Render(Graphics g, ElWinTheme theme, RectangleF bounds)
    {
        var divider = DividerRect();
        var hover = _dragging || divider.Contains(PointToClient(Cursor.Position));
        ElPainter.FillRounded(g, divider, ScaleF(2), hover ? theme.Color("PrimaryLight5") : theme.Color("BorderLight"));
    }

    private void SetPane(ref Control? field, Control? value)
    {
        if (ReferenceEquals(field, value))
        {
            return;
        }

        if (field is not null && Controls.Contains(field))
        {
            Controls.Remove(field);
        }

        field = value;
        if (value is not null)
        {
            Controls.Add(value);
        }

        PerformLayout();
        Invalidate();
    }

    private void LayoutPanes()
    {
        var divider = ScaleDip(DividerDip);
        var total = _orientation == ElSplitterOrientation.Horizontal ? Width : Height;
        var available = Math.Max(0, total - divider);
        var firstSize = (int)Math.Round(available * _ratio);
        firstSize = ElMath.Clamp(firstSize, Math.Min(_minFirst, available), Math.Max(0, available - _minSecond));
        var secondSize = Math.Max(0, available - firstSize);
        if (_orientation == ElSplitterOrientation.Horizontal)
        {
            if (_first is not null)
            {
                _first.Bounds = new Rectangle(0, 0, firstSize, Height);
            }

            if (_second is not null)
            {
                _second.Bounds = new Rectangle(firstSize + divider, 0, secondSize, Height);
            }
        }
        else
        {
            if (_first is not null)
            {
                _first.Bounds = new Rectangle(0, 0, Width, firstSize);
            }

            if (_second is not null)
            {
                _second.Bounds = new Rectangle(0, firstSize + divider, Width, secondSize);
            }
        }
    }

    private RectangleF DividerRect()
    {
        var divider = ScaleDip(DividerDip);
        var total = _orientation == ElSplitterOrientation.Horizontal ? Width : Height;
        var firstSize = (int)Math.Round(Math.Max(0, total - divider) * _ratio);
        return _orientation == ElSplitterOrientation.Horizontal
            ? new RectangleF(firstSize, 0, divider, Height)
            : new RectangleF(0, firstSize, Width, divider);
    }

    private bool IsOnDivider(Point point)
    {
        var rect = DividerRect();
        var expanded = RectangleF.Inflate(rect, 3, 3);
        return expanded.Contains(point);
    }

    private void UpdateRatioFromPoint(Point point)
    {
        var divider = ScaleDip(DividerDip);
        var total = _orientation == ElSplitterOrientation.Horizontal ? Width : Height;
        var available = Math.Max(1, total - divider);
        var coordinate = _orientation == ElSplitterOrientation.Horizontal ? point.X : point.Y;
        Ratio = coordinate / (double)available;
    }
}
