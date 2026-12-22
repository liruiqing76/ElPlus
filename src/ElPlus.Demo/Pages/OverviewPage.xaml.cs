using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using ElPlus;

namespace ElPlus.Demo.Pages;

public partial class OverviewPage : UserControl
{
    private readonly List<(TextBlock Label, string Token)> _hexLabels = new();

    public OverviewPage()
    {
        InitializeComponent();
        BuildPrimary();
        BuildSemantic();
        BuildNeutrals();
        BuildFonts();
        BuildRadiusAndShadows();
        BuildSpacing();
        Loaded += (_, _) => ElTheme.Changed += OnThemeChanged;
        Unloaded += (_, _) => ElTheme.Changed -= OnThemeChanged;
    }

    private void OnThemeChanged(object? sender, EventArgs e) => RefreshHex();

    private void RefreshHex()
    {
        foreach (var (label, token) in _hexLabels)
        {
            if (ElTheme.Palette.Colors.ContainsKey(token))
            {
                label.Text = DemoUi.ToHex(ElTheme.Palette[token]);
            }
        }
    }

    private void BuildPrimary()
    {
        foreach (var token in new[] { "PrimaryDark2", "Primary", "PrimaryLight3", "PrimaryLight5", "PrimaryLight7", "PrimaryLight8", "PrimaryLight9" })
        {
            var view = DemoUi.Swatch(token, out var hex);
            if (hex is not null)
            {
                _hexLabels.Add((hex, token));
            }

            PrimaryRow.Children.Add(view);
        }
    }

    private void BuildSemantic()
    {
        foreach (var type in new[] { "Success", "Warning", "Danger", "Info" })
        {
            var view = DemoUi.Swatch(type, out var hexBase);
            if (hexBase is not null)
            {
                _hexLabels.Add((hexBase, type));
            }

            if (view is StackPanel panel)
            {
                // 在基础色下面补一条 light-9 浅底，展示成对使用方式
                var light9 = new Border { Height = 6, CornerRadius = new CornerRadius(3), Margin = new Thickness(0, 4, 0, 0) };
                light9.SetResourceReference(Border.BackgroundProperty, "ElBrush" + type + "Light9");
                panel.Children.Insert(1, light9);

                var lightLabel = new TextBlock { FontSize = 11, Margin = new Thickness(0, 2, 0, 0) };
                lightLabel.SetResourceReference(TextBlock.ForegroundProperty, "ElBrushTextSecondary");
                lightLabel.Text = "light-9 " + DemoUi.ToHex(ElTheme.Palette[type + "Light9"]);
                _hexLabels.Add((lightLabel, type + "Light9"));
                panel.Children.Add(lightLabel);
            }

            SemanticRow.Children.Add(view);
        }
    }

    private void BuildNeutrals()
    {
        AddRow(TextRow, "TextPrimary", "TextRegular", "TextSecondary", "TextPlaceholder", "TextDisabled");
        AddRow(BorderRow, "Border", "BorderLight", "BorderLighter", "BorderExtraLight");
        AddRow(FillRow, "Fill", "FillLight", "FillLighter", "FillExtraLight");
        AddRow(BgRow, "BgPage", "BgBase", "BgOverlay");
    }

    private void AddRow(Panel row, params string[] tokens)
    {
        foreach (var token in tokens)
        {
            var view = DemoUi.Swatch(token, out var hex);
            if (hex is not null)
            {
                _hexLabels.Add((hex, token));
            }

            row.Children.Add(view);
        }
    }

    private void BuildFonts()
    {
        var samples = new (string Token, string Sample, double Size)[]
        {
            ("ExtraLarge", "ElPlus 组件库", 20),
            ("Large", "标题 · Large", 18),
            ("Medium", "小标题 · Medium", 16),
            ("Base", "正文示例：让 WPF 拥有 Element Plus 的观感与手感。", 14),
            ("Small", "辅助文字 · Small", 13),
            ("ExtraSmall", "说明与标注 · Extra Small", 12),
        };

        foreach (var (token, sample, size) in samples)
        {
            var grid = new Grid { Margin = new Thickness(0, 0, 0, 10) };
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(150) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var name = new TextBlock
            {
                Text = $"ElFontSize{token}",
                FontFamily = (FontFamily)FindResource("ElFontFamilyMono"),
                FontSize = 12,
                VerticalAlignment = VerticalAlignment.Center,
            };
            name.SetResourceReference(TextBlock.ForegroundProperty, "ElBrushTextSecondary");
            Grid.SetColumn(name, 0);
            grid.Children.Add(name);

            var sampleText = new TextBlock
            {
                Text = sample,
                FontSize = size,
                TextWrapping = TextWrapping.Wrap,
                VerticalAlignment = VerticalAlignment.Center,
            };
            sampleText.SetResourceReference(TextBlock.ForegroundProperty, "ElBrushTextPrimary");
            Grid.SetColumn(sampleText, 1);
            grid.Children.Add(sampleText);

            var px = new TextBlock
            {
                Text = $"{size:0} px",
                FontFamily = (FontFamily)FindResource("ElFontFamilyMono"),
                FontSize = 12,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(12, 0, 0, 0),
            };
            px.SetResourceReference(TextBlock.ForegroundProperty, "ElBrushTextSecondary");
            Grid.SetColumn(px, 2);
            grid.Children.Add(px);

            FontPanel.Children.Add(grid);
        }
    }

    private void BuildRadiusAndShadows()
    {
        var radii = new (string Resource, string Label, double Width, double Height)[]
        {
            ("ElCornerRadiusSmall", "Small · 2", 64, 44),
            ("ElCornerRadiusBase", "Base · 4", 64, 44),
            ("ElCornerRadiusRound", "Round · 20", 64, 44),
            ("ElCornerRadiusCircle", "Circle", 44, 44),
        };

        foreach (var (resource, label, width, height) in radii)
        {
            var box = new Border
            {
                Width = width,
                Height = height,
                CornerRadius = (CornerRadius)FindResource(resource),
                BorderThickness = new Thickness(1),
            };
            box.SetResourceReference(Border.BackgroundProperty, "ElBrushFillLight");
            box.SetResourceReference(Border.BorderBrushProperty, "ElBrushBorder");

            var caption = new TextBlock { Text = label, FontSize = 11, Margin = new Thickness(0, 6, 0, 0), HorizontalAlignment = HorizontalAlignment.Center };
            caption.SetResourceReference(TextBlock.ForegroundProperty, "ElBrushTextSecondary");

            var item = new StackPanel { Margin = new Thickness(0, 0, 16, 0), VerticalAlignment = VerticalAlignment.Bottom };
            item.Children.Add(box);
            item.Children.Add(caption);
            RadiusRow.Children.Add(item);
        }

        var shadows = new (string Resource, string Label)[]
        {
            ("ElShadowLight", "Light"),
            ("ElShadowBase", "Base"),
            ("ElShadowDark", "Dark"),
        };

        foreach (var (resource, label) in shadows)
        {
            var tile = new Border
            {
                Width = 88,
                Height = 52,
                CornerRadius = new CornerRadius(6),
                Effect = (System.Windows.Media.Effects.Effect)FindResource(resource),
                Margin = new Thickness(0, 0, 18, 0),
            };
            tile.SetResourceReference(Border.BackgroundProperty, "ElBrushBgOverlay");
            var text = new TextBlock { Text = "ElShadow" + label, FontSize = 11, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
            text.SetResourceReference(TextBlock.ForegroundProperty, "ElBrushTextSecondary");
            tile.Child = text;
            ShadowRow.Children.Add(tile);
        }
    }

    private void BuildSpacing()
    {
        var steps = new (string Name, double Value)[]
        {
            ("Xs", 4), ("Sm", 8), ("Md", 12), ("Lg", 16), ("Xl", 20), ("Xxl", 24),
        };

        foreach (var (name, value) in steps)
        {
            var row = new Grid { Margin = new Thickness(0, 0, 0, 10) };
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(38) });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var nameText = new TextBlock { Text = name, FontSize = 12, VerticalAlignment = VerticalAlignment.Center };
            nameText.SetResourceReference(TextBlock.ForegroundProperty, "ElBrushTextSecondary");
            row.Children.Add(nameText);

            var bar = new Border { Width = value * 7, Height = 10, CornerRadius = new CornerRadius(5), VerticalAlignment = VerticalAlignment.Center };
            bar.SetResourceReference(Border.BackgroundProperty, "ElBrushPrimaryLight5");
            Grid.SetColumn(bar, 1);
            row.Children.Add(bar);

            var valueText = new TextBlock
            {
                Text = $"{value:0}   ElSpacing{name}",
                FontFamily = (FontFamily)FindResource("ElFontFamilyMono"),
                FontSize = 11,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(10, 0, 0, 0),
            };
            valueText.SetResourceReference(TextBlock.ForegroundProperty, "ElBrushTextSecondary");
            Grid.SetColumn(valueText, 2);
            row.Children.Add(valueText);

            SpacingPanel.Children.Add(row);
        }
    }
}
