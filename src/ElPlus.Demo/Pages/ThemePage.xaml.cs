using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Effects;
using ElPlus;

namespace ElPlus.Demo.Pages;

public partial class ThemePage : UserControl
{
    private static readonly (string Name, string Label)[] ThemePacks =
    {
        ("Light", "默认"),
        ("Dark", "深色"),
        ("Compact", "紧凑"),
        ("Rounded", "圆角"),
        ("HighContrast", "高对比"),
        ("Ocean", "海蓝"),
        ("Violet", "紫罗兰"),
        ("Fluent", "Fluent"),
        ("Midnight", "子夜"),
        ("Material", "Material"),
        ("Carbon", "Carbon"),
        ("Nord", "Nord"),
        ("Catppuccin", "Catppuccin"),
    };

    private static readonly (string Hex, string Name)[] Presets =
    {
        ("#409EFF", "拂晓蓝"),
        ("#722ED1", "酱紫"),
        ("#13C2C2", "明青"),
        ("#52C41A", "极光绿"),
        ("#FAAD14", "日暮黄"),
        ("#F5222D", "薄暮红"),
        ("#EB2F96", "洋红"),
        ("#FA541C", "火山橙"),
    };

    private static readonly string[] DerivedTokens =
    {
        "PrimaryDark2", "Primary", "PrimaryLight3", "PrimaryLight5", "PrimaryLight7", "PrimaryLight8", "PrimaryLight9",
    };

    /// <summary>右侧令牌清单；与 TokenValuePanel 里生成的标签一一对应。</summary>
    private static readonly string[] PreviewTokens =
    {
        "ElControlHeightDefault",
        "ElFontSizeBase",
        "ElCornerRadiusBase",
        "ElCornerRadiusLarge",
        "ElButtonHeightDefault",
        "ElButtonRadius",
        "ElButtonPaddingDefault",
        "ElInputHeightDefault",
        "ElInputPadding",
        "ElCardRadius",
        "ElCardPadding",
        "ElPopupPadding",
    };

    private readonly List<RadioButton> _presetButtons = new();
    private readonly Dictionary<string, RadioButton> _packButtons = new(StringComparer.OrdinalIgnoreCase);
    private readonly List<TextBlock> _tokenValueLabels = new();
    private bool _syncing = true;

    public ThemePage()
    {
        InitializeComponent();
        BuildThemePacks();
        BuildPresets();
        BuildTokenRows();
        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        ElTheme.Changed += OnThemeChanged;
        Sync();
    }

    private void OnUnloaded(object sender, RoutedEventArgs e) => ElTheme.Changed -= OnThemeChanged;

    private void OnThemeChanged(object? sender, EventArgs e) => Sync();

    private void BuildThemePacks()
    {
        foreach (var (name, label) in ThemePacks)
        {
            var button = new RadioButton
            {
                Style = (Style)FindResource("SegmentRadioStyle"),
                GroupName = "ThemePack",
                Content = label,
                Tag = name,
                Margin = new Thickness(0, 0, 6, 0),
            };
            button.Checked += OnPackChecked;
            _packButtons[name] = button;
            ThemePackRow.Children.Add(button);
        }
    }

    private void BuildPresets()
    {
        foreach (var (hex, name) in Presets)
        {
            var color = ElPalette.FromHex(hex);
            var button = new RadioButton
            {
                Style = (Style)FindResource("SwatchRadioStyle"),
                GroupName = "PrimaryPreset",
                Background = new SolidColorBrush(color),
                Tag = color,
                ToolTip = $"{name} {hex}",
            };
            button.Checked += OnPresetChecked;
            _presetButtons.Add(button);
            PresetRow.Children.Add(button);
        }

        var reset = new Button
        {
            Style = (Style)FindResource("DemoButtonStyle"),
            Content = "恢复默认 #409EFF",
            Margin = new Thickness(8, 0, 0, 0),
            VerticalAlignment = VerticalAlignment.Center,
        };
        reset.Click += (_, _) => ElTheme.SetPrimaryColor(ElPalette.DefaultPrimary);
        PresetRow.Children.Add(reset);
    }

    private void BuildTokenRows()
    {
        foreach (var key in PreviewTokens)
        {
            var row = new Grid { Margin = new Thickness(0, 0, 0, 5) };
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var name = new TextBlock
            {
                Text = key,
                FontFamily = (FontFamily)FindResource("ElFontFamilyMono"),
                FontSize = 12,
                VerticalAlignment = VerticalAlignment.Center,
            };
            name.SetResourceReference(TextBlock.ForegroundProperty, "ElBrushTextSecondary");

            var value = new TextBlock
            {
                FontSize = 12,
                VerticalAlignment = VerticalAlignment.Center,
            };
            value.SetResourceReference(TextBlock.ForegroundProperty, "ElBrushTextPrimary");
            Grid.SetColumn(value, 1);

            row.Children.Add(name);
            row.Children.Add(value);
            _tokenValueLabels.Add(value);
            TokenValuePanel.Children.Add(row);
        }
    }

    private void OnPackChecked(object sender, RoutedEventArgs e)
    {
        if (_syncing || sender is not RadioButton { Tag: string name })
        {
            return;
        }

        ElTheme.ApplyTheme(name);
    }

    private void OnPresetChecked(object sender, RoutedEventArgs e)
    {
        if (_syncing || sender is not RadioButton { Tag: Color color })
        {
            return;
        }

        ElTheme.SetPrimaryColor(color);
    }

    private void OnModeChecked(object sender, RoutedEventArgs e)
    {
        if (_syncing || sender is not RadioButton { Tag: string tag })
        {
            return;
        }

        ElTheme.SetMode(tag == "Dark" ? ElThemeMode.Dark : ElThemeMode.Light);
    }

    private void OnRadiusChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (_syncing || !IsLoaded)
        {
            return;
        }

        ElTheme.SetToken("ElCornerRadiusBase", new CornerRadius(Math.Round(e.NewValue)));
    }

    private void OnHeightChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (_syncing || !IsLoaded)
        {
            return;
        }

        ElTheme.SetToken("ElControlHeightDefault", Math.Round(e.NewValue));
    }

    private void OnResetTokensClick(object sender, RoutedEventArgs e)
    {
        _syncing = true;
        try
        {
            ElTheme.ClearToken("ElCornerRadiusBase");
            ElTheme.ClearToken("ElControlHeightDefault");
        }
        finally
        {
            Sync();
        }
    }

    private void Sync()
    {
        _syncing = true;
        try
        {
            var theme = ElTheme.CurrentTheme;

            foreach (var (name, button) in _packButtons)
            {
                button.IsChecked = string.Equals(name, theme.Name, StringComparison.OrdinalIgnoreCase);
            }

            ThemePackDesc.Text = theme.Description ?? string.Empty;
            ComponentThemeText.Text = $"主题：{theme.Name} · 模式：{theme.Mode}";

            LightCard.IsChecked = ElTheme.Mode == ElThemeMode.Light;
            DarkCard.IsChecked = ElTheme.Mode == ElThemeMode.Dark;

            foreach (var button in _presetButtons)
            {
                button.IsChecked = button.Tag is Color c && c == ElTheme.PrimaryColor;
            }

            CurrentPrimaryText.Text = $"当前主色 {DemoUi.ToHex(ElTheme.PrimaryColor)}";

            // 令牌清单：读最终解析值（含主题覆盖与运行时 SetToken）
            for (var i = 0; i < PreviewTokens.Length; i++)
            {
                _tokenValueLabels[i].Text = FormatToken(Application.Current?.TryFindResource(PreviewTokens[i]));
            }

            // 运行时调参滑杆与文案
            var radius = Application.Current?.TryFindResource("ElCornerRadiusBase") is CornerRadius cr ? cr.TopLeft : 4;
            var height = Application.Current?.TryFindResource("ElControlHeightDefault") is double h ? h : 32;
            RadiusSlider.Value = radius;
            HeightSlider.Value = height;
            RadiusValueText.Text = $"  {radius:0} px";
            HeightValueText.Text = $"  {height:0} px";

            // 派生色阶随主色变化：整体重建 7 个色块（hex 直接读取最新调色板）
            DerivedRow.Children.Clear();
            foreach (var token in DerivedTokens)
            {
                DerivedRow.Children.Add(DemoUi.Swatch(token, out _));
            }
        }
        finally
        {
            _syncing = false;
        }
    }

    private static string FormatToken(object? value) => value switch
    {
        null => "null",
        CornerRadius r => $"CornerRadius({r.TopLeft:0})",
        Thickness t => $"Thickness({t.Left:0},{t.Top:0},{t.Right:0},{t.Bottom:0})",
        double d => d.ToString("0.##", CultureInfo.InvariantCulture),
        DropShadowEffect s => $"Blur {s.BlurRadius:0} · {s.Opacity:0.##}",
        _ => value.ToString() ?? string.Empty,
    };
}
