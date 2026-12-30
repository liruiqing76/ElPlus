using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Effects;

namespace ElPlus.Tests;

/// <summary>景深视觉体系：分级阴影令牌、模板层次部件与浮层表面独立投影。</summary>
public class DepthVisualTests
{
    [Fact]
    public void ElevationTokens_ShouldFormIncreasingDepth_AndBeAliasedByComponents()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var app = Application.Current!;
            var lighter = Assert.IsType<DropShadowEffect>(app.TryFindResource("ElShadowLighter"));
            var light = Assert.IsType<DropShadowEffect>(app.TryFindResource("ElShadowLight"));
            var baseShadow = Assert.IsType<DropShadowEffect>(app.TryFindResource("ElShadowBase"));
            var dark = Assert.IsType<DropShadowEffect>(app.TryFindResource("ElShadowDark"));
            var pressed = Assert.IsType<DropShadowEffect>(app.TryFindResource("ElShadowPressed"));

            Assert.True(light.BlurRadius > lighter.BlurRadius);
            Assert.True(baseShadow.BlurRadius > light.BlurRadius);
            Assert.True(dark.BlurRadius > baseShadow.BlurRadius);
            Assert.True(light.ShadowDepth > lighter.ShadowDepth);
            Assert.True(baseShadow.ShadowDepth > light.ShadowDepth);
            Assert.True(dark.ShadowDepth > baseShadow.ShadowDepth);
            Assert.True(lighter.Opacity > 0);
            Assert.True(pressed.BlurRadius < lighter.BlurRadius);

            Assert.Equal(lighter.BlurRadius, ShadowOf(app, "ElButtonShadow").BlurRadius);
            Assert.Equal(light.BlurRadius, ShadowOf(app, "ElButtonShadowHover").BlurRadius);
            Assert.Equal(pressed.BlurRadius, ShadowOf(app, "ElButtonShadowActive").BlurRadius);
            Assert.Equal(lighter.BlurRadius, ShadowOf(app, "ElInputShadow").BlurRadius);
            Assert.Equal(light.BlurRadius, ShadowOf(app, "ElInputShadowFocus").BlurRadius);
            Assert.Equal(baseShadow.BlurRadius, ShadowOf(app, "ElCardShadow").BlurRadius);
            Assert.Equal(dark.BlurRadius, ShadowOf(app, "ElCardShadowHover").BlurRadius);
            Assert.Equal(baseShadow.BlurRadius, ShadowOf(app, "ElPopupShadow").BlurRadius);
            Assert.Equal(dark.BlurRadius, ShadowOf(app, "ElDialogShadow").BlurRadius);
            Assert.Equal(baseShadow.BlurRadius, ShadowOf(app, "ElMessageShadow").BlurRadius);
            Assert.Equal(baseShadow.BlurRadius, ShadowOf(app, "ElNotificationShadow").BlurRadius);

            Assert.Equal(0.18d, Assert.IsType<double>(app.TryFindResource("ElHighlightOpacity")), 3);
            Assert.Equal(0.08d, Assert.IsType<double>(app.TryFindResource("ElHighlightSubtleOpacity")), 3);
            Assert.Equal(0.06d, Assert.IsType<double>(app.TryFindResource("ElInsetShadowOpacity")), 3);
        });
    }

    [Fact]
    public void Button_ShouldExposeShadowAndHighlight_AndCollapseForTextOrDisabled()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var app = Application.Current!;
            var button = new ElButton { Content = "确定" };
            var window = Wpf.ShowOffscreen(button);
            try
            {
                Wpf.DoEvents();
                var shadow = Assert.IsType<Border>(button.Template!.FindName("PART_Shadow", button));
                var root = Assert.IsType<Border>(button.Template.FindName(ElButton.PartRoot, button));
                var highlight = Assert.IsType<Border>(button.Template.FindName("PART_Highlight", button));
                Assert.Equal(ColorOf("ElBrushBgBase"), ColorOf(root.Background));
                var effect = Assert.IsType<DropShadowEffect>(shadow.Effect);
                Assert.Equal(ShadowOf(app, "ElButtonShadow").BlurRadius, effect.BlurRadius);
                Assert.Equal(0.18d, highlight.Opacity, 3);

                button.IsEnabled = false;
                Wpf.DoEvents();
                Assert.Equal(Visibility.Collapsed, shadow.Visibility);
                Assert.Equal(Visibility.Collapsed, highlight.Visibility);

                button.IsEnabled = true;
                button.Text = true;
                Wpf.DoEvents();
                Assert.Equal(Visibility.Collapsed, shadow.Visibility);
                Assert.Equal(Visibility.Collapsed, highlight.Visibility);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void Card_ShouldExposeHighlightAndTintedHeader_AndUseBaseShadow()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var app = Application.Current!;
            var card = new ElCard { Header = "标题", Content = "正文" };
            var window = Wpf.ShowOffscreen(card, 320, 200);
            try
            {
                Wpf.DoEvents();
                var shadow = Assert.IsType<Border>(card.Template!.FindName(ElCard.PartShadow, card));
                var header = Assert.IsType<Border>(card.Template.FindName(ElCard.PartHeader, card));
                var highlight = Assert.IsType<Border>(card.Template.FindName("PART_Highlight", card));
                Assert.Equal(ShadowOf(app, "ElCardShadow").BlurRadius, Assert.IsType<DropShadowEffect>(shadow.Effect).BlurRadius);
                Assert.Equal(ColorOf("ElBrushFillLighter"), ColorOf(header.Background));
                Assert.Equal(0.08d, highlight.Opacity, 3);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void Input_ShouldExposeShadowAndInset_AndCollapseWhenDisabled()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var app = Application.Current!;
            var input = new ElInput { Text = "内容" };
            var window = Wpf.ShowOffscreen(input, 300, 120);
            try
            {
                Wpf.DoEvents();
                var shadow = Assert.IsType<Border>(input.Template!.FindName("PART_Shadow", input));
                var inset = Assert.IsType<Border>(input.Template.FindName("PART_Inset", input));
                Assert.Equal(ShadowOf(app, "ElInputShadow").BlurRadius, Assert.IsType<DropShadowEffect>(shadow.Effect).BlurRadius);
                Assert.Equal(new Thickness(0, 1, 0, 0), inset.BorderThickness);
                Assert.Equal(0.06d, inset.Opacity, 3);

                input.IsEnabled = false;
                Wpf.DoEvents();
                Assert.Equal(Visibility.Collapsed, shadow.Visibility);
                Assert.Equal(Visibility.Collapsed, inset.Visibility);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void SegmentedItem_ShouldOnlyShowShadowWhenSelectedAndEnabled()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var item = new ElSegmentedItem { Content = "日报" };
            var segmented = new ElSegmented();
            segmented.Items.Add(item);
            var window = Wpf.ShowOffscreen(segmented, 300, 120);
            try
            {
                Wpf.DoEvents();
                var shadow = Assert.IsType<Border>(item.Template!.FindName("PART_Shadow", item));
                var highlight = Assert.IsType<Border>(item.Template.FindName("PART_Highlight", item));
                var root = Assert.IsType<Border>(item.Template.FindName("PART_Root", item));
                Assert.Equal(Visibility.Collapsed, shadow.Visibility);

                segmented.SelectedIndex = 0;
                Wpf.DoEvents();
                Assert.Equal(Visibility.Visible, shadow.Visibility);
                Assert.Equal(ColorOf("ElBrushPrimary"), ColorOf(shadow.Background));
                Assert.NotNull(shadow.Effect);
                Assert.Equal(0.18d, highlight.Opacity, 3);

                item.IsEnabled = false;
                Wpf.DoEvents();
                Assert.Equal(Visibility.Collapsed, shadow.Visibility);
                Assert.Equal(0d, highlight.Opacity, 3);
                Assert.Equal(ColorOf("ElBrushPrimaryLight5"), ColorOf(root.Background));
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void FormTriggers_ShouldExposeSharedDepthLayers_AndCollapseWhenDisabled()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var controls = new Control[]
            {
                new ElSelect(),
                new ElInputNumber(),
                new ElDatePicker(),
                new ElTimePicker(),
                new ElTimeSelect(),
                new ElCascader(),
                new ElAutoComplete(),
                new ElColorPicker(),
                new ElTreeSelect(),
            };

            foreach (var control in controls)
            {
                var window = Wpf.ShowOffscreen(control, 300, 140);
                try
                {
                    Wpf.DoEvents();
                    var shadow = Assert.IsType<Border>(control.Template!.FindName("PART_Shadow", control));
                    var inset = Assert.IsType<Border>(control.Template.FindName("PART_Inset", control));
                    Assert.NotNull(shadow.Effect);
                    Assert.Equal(new Thickness(0, 1, 0, 0), inset.BorderThickness);
                    Assert.Equal(0.06d, inset.Opacity, 3);

                    control.IsEnabled = false;
                    Wpf.DoEvents();
                    Assert.Equal(Visibility.Collapsed, shadow.Visibility);
                    Assert.Equal(Visibility.Collapsed, inset.Visibility);
                }
                finally
                {
                    window.Close();
                    Wpf.DoEvents();
                }
            }
        });
    }

    [Fact]
    public void OverlaySurfaces_ShouldKeepProjectionOnDedicatedShadowLayer()
    {
        Wpf.EnsureTheme();
        var app = Application.Current!;
        var cases = new[]
        {
            ("ElDialogSurface", "ElDialogShadow"),
            ("ElDrawerSurface", "ElDrawerShadow"),
            ("ElMessageBoxSurface", "ElDialogShadow"),
            ("ElPopoverSurface", "ElPopupShadow"),
            ("ElTooltipSurface", "ElPopupShadow"),
        };

        foreach (var (styleKey, shadowToken) in cases)
        {
            Wpf.Run(() =>
            {
                var style = Assert.IsType<Style>(app.TryFindResource(styleKey));
                var surface = new ContentControl { Style = style, Content = "内容" };
                var window = Wpf.ShowOffscreen(surface, 320, 200);
                try
                {
                    Wpf.DoEvents();
                    var shadow = Assert.IsType<Border>(surface.Template!.FindName("PART_Shadow", surface));
                    var border = Assert.IsType<Border>(surface.Template.FindName("PART_Surface", surface));
                    Assert.Null(border.Effect);
                    Assert.Equal(
                        ShadowOf(app, shadowToken).BlurRadius,
                        Assert.IsType<DropShadowEffect>(shadow.Effect).BlurRadius);
                }
                finally
                {
                    window.Close();
                    Wpf.DoEvents();
                }
            });
        }

        foreach (var styleKey in new[] { "ElMessageItem", "ElNotificationItem" })
        {
            Wpf.Run(() =>
            {
                var style = Assert.IsType<Style>(app.TryFindResource(styleKey));
                var item = new ContentControl { Style = style, Content = "消息" };
                var window = Wpf.ShowOffscreen(item, 360, 120);
                try
                {
                    Wpf.DoEvents();
                    var shadow = Assert.IsType<Border>(item.Template!.FindName("PART_Shadow", item));
                    var border = Assert.IsType<Border>(item.Template.FindName("PART_Surface", item));
                    var highlight = Assert.IsType<Border>(item.Template.FindName("PART_Highlight", item));
                    Assert.NotNull(shadow.Effect);
                    Assert.Null(border.Effect);
                    Assert.Equal(0.08d, highlight.Opacity, 3);
                }
                finally
                {
                    window.Close();
                    Wpf.DoEvents();
                }
            });
        }
    }

    private static DropShadowEffect ShadowOf(Application app, string key) =>
        Assert.IsType<DropShadowEffect>(app.TryFindResource(key));

    private static Color ColorOf(object? value) =>
        Assert.IsType<SolidColorBrush>(value).Color;

    private static Color ColorOf(string token) =>
        ((SolidColorBrush)Application.Current!.TryFindResource(token)!).Color;
}
