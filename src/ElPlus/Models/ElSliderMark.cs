namespace ElPlus;

/// <summary>滑块刻度标记，对应 Element Plus <c>el-slider</c> 的 <c>marks</c> 项。</summary>
public sealed class ElSliderMark
{
    /// <summary>刻度所在数值。</summary>
    public double Value { get; set; }

    /// <summary>刻度显示文本；null 时显示数值。</summary>
    public string? Label { get; set; }
}
