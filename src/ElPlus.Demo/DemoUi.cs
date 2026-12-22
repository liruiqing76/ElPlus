using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using ElPlus;

namespace ElPlus.Demo;

/// <summary>Demo 共用的小工具：令牌画刷、hex 格式化、色板单元。</summary>
internal static class DemoUi
{
    public static Brush TokenBrush(string token) =>
        Application.Current?.TryFindResource("ElBrush" + token) as Brush ?? Brushes.Transparent;

    public static string ToHex(Color color) => color.A == 0xFF
        ? $"#{color.R:X2}{color.G:X2}{color.B:X2}"
        : $"#{color.A:X2}{color.R:X2}{color.G:X2}{color.B:X2}";

    /// <summary>生成一个色板单元：色块 + 令牌名 + 实时 hex；hex 文本由调用方登记到刷新列表。</summary>
    public static FrameworkElement Swatch(string token, out TextBlock hexLabel, string? nameOverride = null)
    {
        var swatch = new Border
        {
            Height = 44,
            CornerRadius = new CornerRadius(4),
            BorderThickness = new Thickness(1),
        };
        swatch.SetResourceReference(Border.BackgroundProperty, "ElBrush" + token);
        swatch.SetResourceReference(Border.BorderBrushProperty, "ElBrushBorderLighter");

        var name = new TextBlock
        {
            Text = nameOverride ?? token,
            FontSize = 12,
            Margin = new Thickness(0, 6, 0, 0),
        };
        name.SetResourceReference(TextBlock.ForegroundProperty, "ElBrushTextRegular");

        hexLabel = new TextBlock
        {
            Text = ToHex(ElTheme.Palette[token]),
            FontSize = 11,
            Margin = new Thickness(0, 2, 0, 0),
        };
        hexLabel.SetResourceReference(TextBlock.ForegroundProperty, "ElBrushTextSecondary");

        var panel = new StackPanel { Margin = new Thickness(0, 0, 12, 0) };
        panel.Children.Add(swatch);
        panel.Children.Add(name);
        panel.Children.Add(hexLabel);
        return panel;
    }
}
