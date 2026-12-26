using System.Drawing;

namespace ElPlus.WinForms;

/// <summary>时间列选择器：以时 / 分 / 秒三列滚动列表呈现可点选的时间，由时间面板与日期时间面板复用。</summary>
internal sealed class TimeSelector
{
    private const int VisibleRows = 7;
    private const int RowDip = 28;
    private const int ColumnDip = 64;

    private readonly float _scale;
    private readonly bool _showSeconds;
    private readonly int[] _offsets = new int[3];
    private Func<int, bool>? _disabledHours;
    private Func<int, bool>? _disabledMinutes;
    private Func<int, bool>? _disabledSeconds;
    private Func<TimeSpan, bool>? _disabledTime;
    private int _hour;
    private int _minute;
    private int _second;

    public TimeSelector(float scale, bool showSeconds)
    {
        _scale = scale <= 0 ? 1f : scale;
        _showSeconds = showSeconds;
        EnsureVisible(0);
        EnsureVisible(1);
        EnsureVisible(2);
    }

    /// <summary>是否显示秒列。</summary>
    public bool ShowSeconds => _showSeconds;

    /// <summary>列数（2 或 3）。</summary>
    public int ColumnCount => _showSeconds ? 3 : 2;

    /// <summary>整段时间禁用判定；返回 true 的时间不可选，默认 null 表示全部可选。</summary>
    public Func<TimeSpan, bool>? DisabledTime
    {
        get => _disabledTime;
        set => _disabledTime = value;
    }

    /// <summary>小时禁用判定（参数 0–23），默认 null。</summary>
    public Func<int, bool>? DisabledHours
    {
        get => _disabledHours;
        set
        {
            _disabledHours = value;
            EnsureVisible(0);
        }
    }

    /// <summary>分钟禁用判定（参数 0–59），默认 null。</summary>
    public Func<int, bool>? DisabledMinutes
    {
        get => _disabledMinutes;
        set
        {
            _disabledMinutes = value;
            EnsureVisible(1);
        }
    }

    /// <summary>秒禁用判定（参数 0–59），默认 null。</summary>
    public Func<int, bool>? DisabledSeconds
    {
        get => _disabledSeconds;
        set
        {
            _disabledSeconds = value;
            EnsureVisible(2);
        }
    }

    /// <summary>判断某一列的某个值是否被禁用。</summary>
    /// <param name="column">列索引：0 时、1 分、2 秒。</param>
    /// <param name="value">列内取值。</param>
    /// <returns>被禁用返回 true。</returns>
    public bool IsDisabled(int column, int value)
    {
        var partDisabled = column switch
        {
            0 => _disabledHours?.Invoke(value) == true,
            1 => _disabledMinutes?.Invoke(value) == true,
            2 => _disabledSeconds?.Invoke(value) == true,
            _ => false,
        };
        if (partDisabled)
        {
            return true;
        }

        if (_disabledTime is null)
        {
            return false;
        }

        var probe = column switch
        {
            0 => new TimeSpan(value, _minute, _second),
            1 => new TimeSpan(_hour, value, _second),
            _ => new TimeSpan(_hour, _minute, value),
        };
        return _disabledTime(probe);
    }

    /// <summary>当前时间是否被整体禁用。</summary>
    /// <returns>被禁用返回 true。</returns>
    public bool IsCurrentDisabled() =>
        IsDisabled(0, _hour) || IsDisabled(1, _minute) || (_showSeconds && IsDisabled(2, _second));

    /// <summary>首选尺寸（DIP 换算）。</summary>
    public Size PreferredSize => new(Px(ColumnDip * ColumnCount), Px(RowDip * VisibleRows));

    /// <summary>当前时间值（时 / 分 / 秒均被钳制在合法范围内）。</summary>
    public TimeSpan Value
    {
        get => new(_hour, _minute, _second);
        set
        {
            var normalized = Normalize(value);
            _hour = normalized.Hours;
            _minute = normalized.Minutes;
            _second = normalized.Seconds;
            for (var i = 0; i < ColumnCount; i++)
            {
                EnsureVisible(i);
            }
        }
    }

    /// <summary>把时间规范到 00:00:00 - 23:59:59（截断秒以下小数）。</summary>
    public static TimeSpan Normalize(TimeSpan value)
    {
        if (value < TimeSpan.Zero)
        {
            return TimeSpan.Zero;
        }

        var max = new TimeSpan(23, 59, 59);
        if (value > max)
        {
            return max;
        }

        return new TimeSpan(value.Hours, value.Minutes, value.Seconds);
    }

    /// <summary>绘制三列时间列表。</summary>
    public void Render(Graphics g, RectangleF area, ElWinTheme theme, float? hoverColumn = null)
    {
        var rowH = area.Height / VisibleRows;
        var colW = area.Width / ColumnCount;
        using var font = theme.CreateFont((float)theme.Scalar(ElTokenKeys.FontSizeBase), FontStyle.Regular, _scale);
        using var boldFont = theme.CreateFont((float)theme.Scalar(ElTokenKeys.FontSizeBase), FontStyle.Bold, _scale);
        using var divider = new Pen(theme.Color("BorderLight"), 1f);

        for (var col = 0; col < ColumnCount; col++)
        {
            var x = area.X + col * colW;
            if (col > 0)
            {
                g.DrawLine(divider, x, area.Y + PxF(6), x, area.Bottom - PxF(6));
            }

            var total = TotalValues(col);
            var selected = SelectedPart(col);
            var offset = _offsets[col];
            for (var row = 0; row < VisibleRows; row++)
            {
                var value = offset + row;
                if (value >= total)
                {
                    break;
                }

                var rect = new RectangleF(x, area.Y + row * rowH, colW, rowH);
                var inner = RectangleF.Inflate(rect, -PxF(8), -PxF(1));
                var isSelected = value == selected;
                var isDisabled = IsDisabled(col, value);
                if (isSelected)
                {
                    ElPainter.FillRounded(g, inner, PxF(4), isDisabled ? theme.Color("DisabledBg") : theme.Color("PrimaryLight9"));
                }

                ElPainter.DrawText(
                    g,
                    value.ToString("00"),
                    Rectangle.Round(rect),
                    isSelected ? boldFont : font,
                    isDisabled
                        ? theme.Color("DisabledText")
                        : isSelected ? theme.Color("Primary") : theme.Color("TextRegular"),
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
            }
        }
    }

    /// <summary>处理点击：命中某一列的一行时更新对应时间部分。</summary>
    /// <returns>命中有效行返回 true 并输出新时间。</returns>
    public bool HandleClick(PointF point, RectangleF area, out TimeSpan value)
    {
        value = Value;
        if (!area.Contains(point))
        {
            return false;
        }

        var colW = area.Width / ColumnCount;
        var rowH = area.Height / VisibleRows;
        var col = (int)((point.X - area.X) / colW);
        var row = (int)((point.Y - area.Y) / rowH);
        if (col < 0 || col >= ColumnCount || row < 0 || row >= VisibleRows)
        {
            return false;
        }

        var total = TotalValues(col);
        var target = _offsets[col] + row;
        if (target < 0 || target >= total)
        {
            return false;
        }

        if (IsDisabled(col, target))
        {
            return false;
        }

        SetPart(col, target);
        value = Value;
        return true;
    }

    /// <summary>处理滚轮：按列滚动可视行（不改变选中值）。</summary>
    public bool HandleWheel(PointF point, RectangleF area, int delta)
    {
        if (!area.Contains(point) || delta == 0)
        {
            return false;
        }

        var colW = area.Width / ColumnCount;
        var col = (int)((point.X - area.X) / colW);
        if (col < 0 || col >= ColumnCount)
        {
            return false;
        }

        var step = delta > 0 ? -1 : 1;
        var maxOffset = Math.Max(0, TotalValues(col) - VisibleRows);
        var next = ElMath.Clamp(_offsets[col] + step, 0, maxOffset);
        if (next == _offsets[col])
        {
            return false;
        }

        _offsets[col] = next;
        return true;
    }

    /// <summary>设置某一列的值（列为 0 时、1 分、2 秒），自动钳制并保证选中行可见。</summary>
    public void SetPart(int column, int value)
    {
        switch (column)
        {
            case 0:
                _hour = ElMath.Clamp(value, 0, 23);
                break;
            case 1:
                _minute = ElMath.Clamp(value, 0, 59);
                break;
            case 2:
                _second = ElMath.Clamp(value, 0, 59);
                break;
            default:
                return;
        }

        EnsureVisible(column);
    }

    /// <summary>取某一列当前值。</summary>
    public int GetPart(int column) => column switch
    {
        0 => _hour,
        1 => _minute,
        2 => _second,
        _ => 0,
    };

    private int TotalValues(int column) => column == 0 ? 24 : 60;

    private int SelectedPart(int column) => GetPart(column);

    private void EnsureVisible(int column)
    {
        if (column >= ColumnCount)
        {
            return;
        }

        var total = TotalValues(column);
        var maxOffset = Math.Max(0, total - VisibleRows);
        var selected = SelectedPart(column);
        var offset = _offsets[column];
        if (selected < offset)
        {
            offset = selected;
        }
        else if (selected >= offset + VisibleRows)
        {
            offset = selected - VisibleRows + 1;
        }

        _offsets[column] = ElMath.Clamp(offset, 0, maxOffset);
    }

    private int Px(float dip) => Math.Max(1, (int)Math.Round(dip * _scale));

    private float PxF(float dip) => dip * _scale;
}
