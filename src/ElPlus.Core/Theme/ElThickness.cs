namespace ElPlus;

/// <summary>与 UI 技术无关的四边内边距值（DIP），WPF 转 <c>Thickness</c>、WinForms 转 <c>Padding</c>。</summary>
public readonly record struct ElThickness(double Left, double Top, double Right, double Bottom)
{
    /// <summary>四边相同的间距。</summary>
    public ElThickness(double uniform) : this(uniform, uniform, uniform, uniform)
    {
    }

    /// <summary>水平与垂直分别的间距。</summary>
    public ElThickness(double horizontal, double vertical) : this(horizontal, vertical, horizontal, vertical)
    {
    }

    /// <summary>水平总内边距（左 + 右）。</summary>
    public double Horizontal => Left + Right;

    /// <summary>垂直总内边距（上 + 下）。</summary>
    public double Vertical => Top + Bottom;
}
