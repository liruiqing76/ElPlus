namespace ElPlus;

/// <summary>与 UI 技术无关的 ARGB 颜色值，供 Core 调色板推导以及 WPF / WinForms 渲染层转换。</summary>
public readonly record struct ElColor(byte A, byte R, byte G, byte B)
{
    /// <summary>解析 <c>#RRGGBB</c> 或 <c>#AARRGGBB</c> 颜色字符串。</summary>
    /// <param name="hex">十六进制颜色字符串，允许前导 #。</param>
    /// <returns>解析后的颜色。</returns>
    /// <exception cref="ArgumentException"><paramref name="hex"/> 为 null、空串或仅空白字符。</exception>
    /// <exception cref="FormatException">字符串不是合法的 6 位或 8 位十六进制颜色。</exception>
    public static ElColor FromHex(string hex)
    {
        if (string.IsNullOrWhiteSpace(hex))
        {
            throw new ArgumentException("颜色字符串不能为空。", nameof(hex));
        }

        var s = hex.Trim().TrimStart('#');
        if (s.Length == 6)
        {
            s = "FF" + s;
        }

        if (s.Length != 8 || !uint.TryParse(s, System.Globalization.NumberStyles.HexNumber, System.Globalization.CultureInfo.InvariantCulture, out var value))
        {
            throw new FormatException($"无法解析颜色: {hex}");
        }

        return new ElColor((byte)(value >> 24), (byte)(value >> 16), (byte)(value >> 8), (byte)value);
    }

    /// <summary>转为 0xAARRGGBB 无符号整数。</summary>
    public uint ToArgb() => ((uint)A << 24) | ((uint)R << 16) | ((uint)G << 8) | B;

    /// <summary>输出 <c>#RRGGBB</c>（忽略透明度）。</summary>
    public string ToHex() => $"#{R:X2}{G:X2}{B:X2}";

    /// <summary>返回替换透明度后的颜色。</summary>
    public ElColor WithAlpha(byte alpha) => this with { A = alpha };

    /// <summary>按 Sass <c>mix</c> 语义线性混色，<paramref name="weightOfA"/> 为第一个颜色的占比（0～1）。</summary>
    public static ElColor Mix(ElColor a, ElColor b, double weightOfA)
    {
        weightOfA = ElMath.Clamp(weightOfA, 0, 1);
        static byte Blend(byte ca, byte cb, double wa) =>
            (byte)Math.Round(ca * wa + cb * (1 - wa), MidpointRounding.AwayFromZero);

        return new ElColor(255, Blend(a.R, b.R, weightOfA), Blend(a.G, b.G, weightOfA), Blend(a.B, b.B, weightOfA));
    }
}
