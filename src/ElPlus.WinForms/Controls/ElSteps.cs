using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Drawing;

namespace ElPlus.WinForms;

/// <summary>
/// WinForms 原生自绘步骤条，对应 Element Plus 的 <c>el-steps</c>。
/// 支持激活索引、状态推导（等待 / 进行 / 完成 / 错误 / 成功）、标题与描述。
/// </summary>
public class ElSteps : ElControlBase
{
    private int _active;
    private bool _reflowing;
    private ElStepsDirection _direction = ElStepsDirection.Horizontal;
    private ElStepStatus _finishStatus = ElStepStatus.Finish;
    private ElStepStatus _processStatus = ElStepStatus.Process;
    private bool _simple;
    private bool _alignCenter;
    private double _space = double.NaN;

    /// <summary>初始化步骤条。</summary>
    public ElSteps()
    {
        TabStop = false;
        Size = new Size(540, 84);
        AccessibleRole = AccessibleRole.List;
        Items.CollectionChanged += OnItemsChanged;
    }

    /// <summary>步骤条目集合。</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public ObservableCollection<ElStep> Items { get; } = new();

    /// <summary>当前激活步骤索引（从 0 开始，超过末项表示全部完成），默认 0。</summary>
    [DefaultValue(0)]
    public int Active
    {
        get => _active;
        set
        {
            _active = Math.Max(0, value);
            Invalidate();
        }
    }

    /// <summary>激活步骤变化时触发。</summary>
    public event EventHandler? ActiveChanged;

    /// <summary>排列方向，默认 <see cref="ElStepsDirection.Horizontal"/>。</summary>
    [DefaultValue(ElStepsDirection.Horizontal)]
    public ElStepsDirection Direction
    {
        get => _direction;
        set
        {
            if (_direction == value)
            {
                return;
            }

            _direction = value;
            Reflow();
        }
    }

    /// <summary>已完成步骤使用的状态，默认 <see cref="ElStepStatus.Finish"/>。</summary>
    [DefaultValue(ElStepStatus.Finish)]
    public ElStepStatus FinishStatus
    {
        get => _finishStatus;
        set
        {
            if (_finishStatus == value)
            {
                return;
            }

            _finishStatus = value;
            Invalidate();
        }
    }

    /// <summary>当前步骤使用的状态，默认 <see cref="ElStepStatus.Process"/>。</summary>
    [DefaultValue(ElStepStatus.Process)]
    public ElStepStatus ProcessStatus
    {
        get => _processStatus;
        set
        {
            if (_processStatus == value)
            {
                return;
            }

            _processStatus = value;
            Invalidate();
        }
    }

    /// <summary>是否使用简化模式（仅标题，不画描述），默认 <see langword="false"/>。</summary>
    [DefaultValue(false)]
    public bool Simple
    {
        get => _simple;
        set
        {
            if (_simple == value)
            {
                return;
            }

            _simple = value;
            Reflow();
        }
    }

    /// <summary>水平模式下是否将标题与描述居中对齐，默认 <see langword="false"/>。</summary>
    [DefaultValue(false)]
    public bool AlignCenter
    {
        get => _alignCenter;
        set
        {
            if (_alignCenter == value)
            {
                return;
            }

            _alignCenter = value;
            Invalidate();
        }
    }

    /// <summary>步骤之间的额外间距（DIP）；<see cref="double.NaN"/> 表示使用默认紧凑布局，默认 <see cref="double.NaN"/>。</summary>
    [DefaultValue(double.NaN)]
    public double Space
    {
        get => _space;
        set
        {
            if (double.IsNaN(_space) && double.IsNaN(value))
            {
                return;
            }

            if (_space.Equals(value))
            {
                return;
            }

            _space = value;
            Invalidate();
        }
    }

    /// <summary>跳转到指定步骤（自动钳制到 [0, Items.Count]）。</summary>
    /// <param name="index">目标索引。</param>
    public void SetActive(int index)
    {
        var normalized = ElMath.Clamp(index, 0, Items.Count);
        if (_active == normalized)
        {
            return;
        }

        _active = normalized;
        Invalidate();
        ActiveChanged?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>当前条目生效状态：优先条目自身 <see cref="ElStep.Status"/>，否则按 <see cref="Active"/> 与
    /// <see cref="FinishStatus"/> / <see cref="ProcessStatus"/> 推导。</summary>
    /// <param name="index">步骤索引。</param>
    public ElStepStatus GetStatus(int index)
    {
        if (index < 0 || index >= Items.Count)
        {
            return ElStepStatus.Wait;
        }

        var explicitStatus = Items[index].Status;
        if (explicitStatus.HasValue)
        {
            return explicitStatus.Value;
        }

        if (index < _active)
        {
            return _finishStatus;
        }

        return index == _active ? _processStatus : ElStepStatus.Wait;
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        Reflow();
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        if (IsHandleCreated && !_reflowing)
        {
            Reflow();
        }
    }

    protected override void OnThemeChanged()
    {
        Reflow();
        base.OnThemeChanged();
    }

    protected override void Render(Graphics g, ElWinTheme theme, RectangleF bounds)
    {
        if (Items.Count == 0)
        {
            return;
        }

        if (Simple)
        {
            RenderSimple(g, theme, bounds);
            return;
        }

        if (Direction == ElStepsDirection.Vertical)
        {
            RenderVertical(g, theme, bounds);
            return;
        }

        RenderHorizontal(g, theme, bounds);
    }

    /// <summary>简化模式：只画标题与箭头，不画圆圈。</summary>
    private void RenderSimple(Graphics g, ElWinTheme theme, RectangleF bounds)
    {
        var scale = DpiScale;
        var padX = ScaleF(8f);
        var width = Math.Max(1, bounds.Width - padX * 2);
        var stepWidth = width / Items.Count;
        using var titleFont = theme.CreateFont((float)theme.Scalar(ElTokenKeys.FontSizeBase), FontStyle.Regular, scale);

        for (var i = 0; i < Items.Count; i++)
        {
            var step = Items[i];
            var status = GetStatus(i);
            var left = bounds.X + padX + stepWidth * i;
            var textWidth = Math.Max(0, stepWidth - ScaleF(24f));
            var foreground = status switch
            {
                ElStepStatus.Process => theme.Color("Primary"),
                ElStepStatus.Error => theme.Color("Danger"),
                ElStepStatus.Wait => theme.Color("TextSecondary"),
                _ => theme.Color("TextRegular"),
            };

            ElPainter.DrawText(
                g,
                step.Title,
                new Rectangle((int)left, (int)bounds.Y, (int)textWidth, (int)bounds.Height),
                titleFont,
                foreground,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);

            if (i < Items.Count - 1)
            {
                var arrowLeft = left + textWidth + ScaleF(4f);
                ElPainter.DrawText(
                    g,
                    "›",
                    new Rectangle((int)arrowLeft, (int)bounds.Y, (int)ScaleF(20f), (int)bounds.Height),
                    titleFont,
                    theme.Color("TextPlaceholder"),
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
            }
        }
    }

    /// <summary>垂直模式：圆圈在左，标题与描述在右。</summary>
    private void RenderVertical(Graphics g, ElWinTheme theme, RectangleF bounds)
    {
        var scale = DpiScale;
        var circle = ScaleF(28f);
        var rowHeight = Math.Max(circle + ScaleF(16f), bounds.Height / Items.Count);
        var circleX = bounds.X + ScaleF(8f);
        var textLeft = circleX + circle + ScaleF(12f);
        using var numberFont = theme.CreateFont((float)theme.Scalar(ElTokenKeys.FontSizeSmall), FontStyle.Bold, scale);
        using var titleFont = theme.CreateFont((float)theme.Scalar(ElTokenKeys.FontSizeBase), FontStyle.Bold, scale);
        using var descFont = theme.CreateFont((float)theme.Scalar(ElTokenKeys.FontSizeSmall), FontStyle.Regular, scale);

        for (var i = 0; i < Items.Count; i++)
        {
            var step = Items[i];
            var status = GetStatus(i);
            var rowTop = bounds.Y + rowHeight * i;
            var circleRect = new RectangleF(circleX, rowTop + ScaleF(2f), circle, circle);

            if (i < Items.Count - 1)
            {
                var lineX = circleRect.X + circle / 2f;
                var finished = status is ElStepStatus.Finish or ElStepStatus.Success;
                using var linePen = new Pen(finished ? theme.Color("Success") : theme.Color("Border"), Math.Max(1f, ScaleF(1.5f)));
                g.DrawLine(linePen, lineX, circleRect.Bottom + ScaleF(4f), lineX, rowTop + rowHeight + ScaleF(2f));
            }

            var (foreground, background, border) = ResolveColors(theme, status);
            if (background.HasValue)
            {
                using var brush = new SolidBrush(background.Value);
                g.FillEllipse(brush, circleRect);
            }

            if (border.HasValue)
            {
                using var pen = new Pen(border.Value, Math.Max(1f, ScaleF(1.5f)));
                g.DrawEllipse(pen, circleRect);
            }

            var symbol = status switch
            {
                ElStepStatus.Finish or ElStepStatus.Success => "✓",
                ElStepStatus.Error => "×",
                _ => (i + 1).ToString(),
            };
            ElPainter.DrawText(
                g,
                symbol,
                Rectangle.Round(circleRect),
                numberFont,
                foreground,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);

            var textWidth = Math.Max(0, bounds.Width - textLeft - ScaleF(8f));
            ElPainter.DrawText(
                g,
                step.Title,
                new Rectangle((int)textLeft, (int)(rowTop + ScaleF(4f)), (int)textWidth, (int)ScaleF(20f)),
                titleFont,
                status == ElStepStatus.Wait ? theme.Color("TextSecondary") : theme.Color("TextPrimary"),
                TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);

            if (!string.IsNullOrEmpty(step.Description))
            {
                ElPainter.DrawText(
                    g,
                    step.Description,
                    new Rectangle((int)textLeft, (int)(rowTop + ScaleF(24f)), (int)textWidth, (int)ScaleF(20f)),
                    descFont,
                    theme.Color("TextSecondary"),
                    TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
            }
        }
    }

    /// <summary>水平模式：圆圈在上，标题与描述在下（可居中对齐）。</summary>
    private void RenderHorizontal(Graphics g, ElWinTheme theme, RectangleF bounds)
    {
        var scale = DpiScale;
        var circle = ScaleF(28f);
        var padX = ScaleF(8f);
        var width = Math.Max(1, bounds.Width - padX * 2);
        // Space 表示相邻步骤之间的额外间距：从每个槽位中扣除，使圆圈之间的空隙变大。
        var gap = double.IsNaN(_space) ? 0f : ScaleF((float)Math.Max(0, _space));
        var stepWidth = Math.Max(1f, width / Items.Count - gap);
        var circleY = bounds.Y + ScaleF(4f);
        using var numberFont = theme.CreateFont((float)theme.Scalar(ElTokenKeys.FontSizeSmall), FontStyle.Bold, scale);
        using var titleFont = theme.CreateFont((float)theme.Scalar(ElTokenKeys.FontSizeBase), FontStyle.Bold, scale);
        using var descFont = theme.CreateFont((float)theme.Scalar(ElTokenKeys.FontSizeSmall), FontStyle.Regular, scale);

        for (var i = 0; i < Items.Count; i++)
        {
            var step = Items[i];
            var status = GetStatus(i);
            var centerX = bounds.X + padX + (stepWidth + gap) * i + circle / 2f;
            var circleRect = new RectangleF(centerX - circle / 2f, circleY, circle, circle);

            if (i < Items.Count - 1)
            {
                var lineY = circleY + circle / 2f;
                var lineStart = centerX + circle / 2f + ScaleF(6f);
                var lineEnd = bounds.X + padX + (stepWidth + gap) * (i + 1) + circle / 2f - ScaleF(6f);
                var finished = status is ElStepStatus.Finish or ElStepStatus.Success;
                using var linePen = new Pen(finished ? theme.Color("Success") : theme.Color("Border"), Math.Max(1f, ScaleF(1.5f)));
                g.DrawLine(linePen, lineStart, lineY, Math.Max(lineStart, lineEnd), lineY);
            }

            var (foreground, background, border) = ResolveColors(theme, status);
            if (background.HasValue)
            {
                using var brush = new SolidBrush(background.Value);
                g.FillEllipse(brush, circleRect);
            }

            if (border.HasValue)
            {
                using var pen = new Pen(border.Value, Math.Max(1f, ScaleF(1.5f)));
                g.DrawEllipse(pen, circleRect);
            }

            var symbol = status switch
            {
                ElStepStatus.Finish or ElStepStatus.Success => "✓",
                ElStepStatus.Error => "×",
                _ => (i + 1).ToString(),
            };
            ElPainter.DrawText(
                g,
                symbol,
                Rectangle.Round(circleRect),
                numberFont,
                foreground,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);

            var textLeft = bounds.X + padX + (stepWidth + gap) * i;
            var textTop = circleRect.Bottom + ScaleF(6f);
            var textWidth = Math.Max(0, stepWidth - ScaleF(8f));
            // 居中对齐时把文本框扩展为整个步骤槽位（含左右间距），使文字围绕圆圈中心居中。
            if (AlignCenter)
            {
                var slotLeft = bounds.X + padX + (stepWidth + gap) * i - gap / 2f;
                textLeft = slotLeft;
                textWidth = Math.Max(0, stepWidth + gap);
            }

            var horizontalAlign = AlignCenter ? TextFormatFlags.HorizontalCenter : TextFormatFlags.Left;
            ElPainter.DrawText(
                g,
                step.Title,
                new Rectangle((int)textLeft, (int)textTop, (int)textWidth, (int)ScaleF(22f)),
                titleFont,
                status == ElStepStatus.Wait ? theme.Color("TextSecondary") : theme.Color("TextPrimary"),
                horizontalAlign | TextFormatFlags.Top | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);

            if (!string.IsNullOrEmpty(step.Description))
            {
                ElPainter.DrawText(
                    g,
                    step.Description,
                    new Rectangle((int)textLeft, (int)(textTop + ScaleF(22f)), (int)textWidth, (int)ScaleF(20f)),
                    descFont,
                    theme.Color("TextSecondary"),
                    horizontalAlign | TextFormatFlags.Top | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
            }
        }
    }

    private static (Color Foreground, Color? Background, Color? Border) ResolveColors(ElWinTheme theme, ElStepStatus status) =>
        status switch
        {
            ElStepStatus.Process => (theme.Color("White"), theme.Color("Primary"), null),
            ElStepStatus.Finish => (theme.Color("White"), theme.Color("Success"), null),
            ElStepStatus.Success => (theme.Color("White"), theme.Color("Success"), null),
            ElStepStatus.Error => (theme.Color("White"), theme.Color("Danger"), null),
            _ => (theme.Color("TextSecondary"), null, theme.Color("Border")),
        };

    private void OnItemsChanged(object? sender, NotifyCollectionChangedEventArgs e) => Reflow();

    private void Reflow()
    {
        if (!IsHandleCreated || IsDisposed)
        {
            return;
        }

        var maxDescription = !Simple && Items.Any(i => !string.IsNullOrEmpty(i.Description));
        var target = Direction == ElStepsDirection.Vertical
            ? ScaleDip(Math.Max(1, Items.Count) * (maxDescription ? 64 : 44))
            : Simple
                ? ScaleDip(32)
                : ScaleDip(maxDescription ? 84 : 62);
        if (Height != target)
        {
            _reflowing = true;
            try
            {
                Height = target;
            }
            finally
            {
                _reflowing = false;
            }
        }

        Invalidate();
    }
}
