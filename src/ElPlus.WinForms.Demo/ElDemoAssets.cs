namespace ElPlus.WinForms.Demo;

/// <summary>Demo 用图片素材：首次调用时在临时目录生成一张带渐变与文字的示例 PNG。</summary>
internal static class ElDemoAssets
{
    private static readonly Lazy<string> Sample = new(CreateSample);

    /// <summary>返回示例图片路径；重复调用返回同一路径。</summary>
    public static string SampleImage() => Sample.Value;

    private static string CreateSample()
    {
        var path = Path.Combine(Path.GetTempPath(), "elplus-demo-image.png");
        if (File.Exists(path))
        {
            return path;
        }

        var theme = ElWinThemeManager.Current;
        using var bitmap = new Bitmap(320, 200);
        using (var g = Graphics.FromImage(bitmap))
        {
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            using var brush = new System.Drawing.Drawing2D.LinearGradientBrush(
                new Rectangle(0, 0, 320, 200),
                theme.Color("Primary"),
                theme.Color("Success"),
                45f);
            g.FillRectangle(brush, 0, 0, 320, 200);
            using var font = new Font(FontFamily.GenericSansSerif, 28, FontStyle.Bold, GraphicsUnit.Pixel);
            TextRenderer.DrawText(
                g,
                "ElImage",
                font,
                new Rectangle(0, 70, 320, 60),
                theme.Color("White"),
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        }

        bitmap.Save(path, System.Drawing.Imaging.ImageFormat.Png);
        return path;
    }
}
