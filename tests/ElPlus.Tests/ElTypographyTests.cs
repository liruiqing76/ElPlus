using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace ElPlus.Tests;

public class ElTypographyTests
{
    [Fact]
    public void Text_Defaults_ShouldApplyImplicitStyle()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var text = new ElText { Text = "文字" };
            var window = Wpf.ShowOffscreen(text, 200, 80);
            try
            {
                Assert.Equal(ElTextType.Default, text.Type);
                Assert.Equal(14d, text.FontSize);
                Assert.Equal(ColorOf("ElBrushTextRegular"), ColorOf(text.Foreground));
                Assert.False(text.Bold);
                Assert.False(text.Italic);
                Assert.False(text.Underline);
                Assert.False(text.Truncated);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void Text_TypeAndEmphasis_ShouldSwitchTokensAndTextFormatting()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var text = new ElText { Text = "文字" };
            var window = Wpf.ShowOffscreen(text, 200, 80);
            try
            {
                text.Type = ElTextType.Primary;
                Wpf.DoEvents();
                Assert.Equal(ColorOf("ElBrushPrimary"), ColorOf(text.Foreground));

                text.Type = ElTextType.Danger;
                text.Bold = true;
                text.Italic = true;
                text.Underline = true;
                Wpf.DoEvents();
                Assert.Equal(ColorOf("ElBrushDanger"), ColorOf(text.Foreground));
                Assert.Equal(FontWeights.Bold, text.FontWeight);
                Assert.Equal(FontStyles.Italic, text.FontStyle);
                Assert.NotNull(text.TextDecorations);
                Assert.NotEmpty(text.TextDecorations);

                text.Truncated = true;
                Wpf.DoEvents();
                Assert.Equal(TextTrimming.CharacterEllipsis, text.TextTrimming);
                Assert.Equal(TextWrapping.NoWrap, text.TextWrapping);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void Text_Size_ShouldComeInThreeTiers_AndFollowThemeSwitch()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var app = Application.Current!;
            var text = new ElText { Text = "文字" };
            var window = Wpf.ShowOffscreen(text, 200, 80);
            try
            {
                Assert.Equal(14d, text.FontSize);
                text.Size = ElSize.Small;
                Wpf.DoEvents();
                Assert.Equal(13d, text.FontSize);
                text.Size = ElSize.Large;
                Wpf.DoEvents();
                Assert.Equal(18d, text.FontSize);

                text.Size = null;
                text.Type = ElTextType.Default;
                Wpf.DoEvents();
                var light = ColorOf(text.Foreground);
                ElTheme.SetMode(ElThemeMode.Dark);
                Wpf.DoEvents();
                Assert.Equal(ColorOf("ElBrushTextRegular"), ColorOf(text.Foreground));
                Assert.NotEqual(light, ColorOf(text.Foreground));
            }
            finally
            {
                window.Close();
                ElTheme.Apply(app, ElThemeMode.Light, ElPalette.DefaultPrimary);
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void Title_Levels_ShouldMapToSixFontSizes()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var title = new ElTitle { Text = "标题" };
            var window = Wpf.ShowOffscreen(title, 240, 80);
            try
            {
                Assert.Equal(ElTitleLevel.H1, title.Level);
                Assert.Equal(20d, title.FontSize);
                Assert.Equal(FontWeights.SemiBold, title.FontWeight);
                Assert.Equal(ColorOf("ElBrushTextPrimary"), ColorOf(title.Foreground));

                var expected = new (ElTitleLevel Level, double Size)[]
                {
                    (ElTitleLevel.H2, 18),
                    (ElTitleLevel.H3, 16),
                    (ElTitleLevel.H4, 14),
                    (ElTitleLevel.H5, 13),
                    (ElTitleLevel.H6, 12),
                    (ElTitleLevel.H1, 20),
                };

                foreach (var (level, size) in expected)
                {
                    title.Level = level;
                    Wpf.DoEvents();
                    Assert.Equal(size, title.FontSize);
                }
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void Paragraph_ShouldWrapByDefault_AndRespectSizeAndTruncate()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var paragraph = new ElParagraph { Text = "一段较长的说明文字" };
            var window = Wpf.ShowOffscreen(paragraph, 200, 100);
            try
            {
                Assert.Equal(14d, paragraph.FontSize);
                Assert.Equal(TextWrapping.Wrap, paragraph.TextWrapping);
                Assert.Equal(ColorOf("ElBrushTextRegular"), ColorOf(paragraph.Foreground));

                paragraph.Size = ElSize.Small;
                Wpf.DoEvents();
                Assert.Equal(13d, paragraph.FontSize);

                paragraph.Size = ElSize.Large;
                Wpf.DoEvents();
                Assert.Equal(18d, paragraph.FontSize);

                paragraph.Truncated = true;
                Wpf.DoEvents();
                Assert.Equal(TextTrimming.CharacterEllipsis, paragraph.TextTrimming);
                Assert.Equal(TextWrapping.NoWrap, paragraph.TextWrapping);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }

            var host = new StackPanel();
            var scoped = new ElParagraph { Text = "继承" };
            host.Children.Add(scoped);
            var window2 = Wpf.ShowOffscreen(host, 200, 80);
            try
            {
                ElSizeScope.SetSize(host, ElSize.Small);
                Wpf.DoEvents();
                Assert.Equal(ElSize.Small, scoped.Size);
                Assert.Equal(13d, scoped.FontSize);
            }
            finally
            {
                ElSizeScope.ClearSize(host);
                window2.Close();
                Wpf.DoEvents();
            }
        });
    }

    private static Color ColorOf(string tokenKey) =>
        ColorOf(Assert.IsType<SolidColorBrush>(Application.Current!.TryFindResource(tokenKey)));

    private static Color ColorOf(Brush brush) =>
        Assert.IsType<SolidColorBrush>(brush).Color;
}
