using System.IO;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace ElPlus.Tests;

/// <summary>
/// 主题共存验证（P3-2）：确保 ElPlus.Wpf 与原生 WPF 控件及第三方主题库（如 MahApps / MaterialDesign / 宿主自定义字典）
/// 在同一应用与同一可视树中共存时互不覆盖、互不串扰。
/// </summary>
public class ThemeCoexistenceTests
{
    private static readonly string Root = FindRoot();

    private static readonly Regex TopLevelImplicitStyle = new(
        @"^    <Style\b(?![^>]*\bx:Key=)[^>]*\bTargetType\s*=\s*""(?<target>[^""]+)""",
        RegexOptions.Compiled | RegexOptions.Multiline);

    private static readonly Regex TopLevelKeyedElement = new(
        @"^    <[A-Za-z0-9_:{ }\t]+[^>]*\bx:Key\s*=\s*""(?<key>[^""]+)""",
        RegexOptions.Compiled | RegexOptions.Multiline);

    [Fact]
    public void ThemeXaml_ShouldNotDeclareImplicitStylesForNativeWpfControls()
    {
        var violations = new List<string>();
        var themesDir = Path.Combine(Root, "src", "ElPlus.Wpf", "Themes");

        foreach (var file in Directory.EnumerateFiles(themesDir, "*.xaml", SearchOption.AllDirectories))
        {
            var text = File.ReadAllText(file);
            foreach (Match match in TopLevelImplicitStyle.Matches(text))
            {
                var target = match.Groups["target"].Value.Trim();
                if (!target.Contains("el:El", StringComparison.Ordinal))
                {
                    violations.Add($"{Path.GetRelativePath(Root, file)}: 顶级隐式样式 TargetType={target} 会污染宿主原生/第三方控件");
                }
            }
        }

        Assert.True(violations.Count == 0, "发现针对非 ElPlus 控件的顶级隐式样式：\n" + string.Join("\n", violations));
    }

    [Fact]
    public void ThemeXaml_TopLevelResourceKeys_ShouldAllUseElPrefix()
    {
        var violations = new List<string>();
        var themesDir = Path.Combine(Root, "src", "ElPlus.Wpf", "Themes");

        foreach (var file in Directory.EnumerateFiles(themesDir, "*.xaml", SearchOption.AllDirectories))
        {
            var text = File.ReadAllText(file);
            foreach (Match match in TopLevelKeyedElement.Matches(text))
            {
                var key = match.Groups["key"].Value.Trim();
                if (!key.StartsWith("El", StringComparison.Ordinal))
                {
                    violations.Add($"{Path.GetRelativePath(Root, file)}: 顶级资源键 '{key}' 缺少 El 前缀，易与第三方主题键冲突");
                }
            }
        }

        Assert.True(violations.Count == 0, "发现未带 El 前缀的顶级资源键：\n" + string.Join("\n", violations));
    }

    [Fact]
    public void ThirdPartyDictionaries_ShouldSurviveElThemeApply_AndRuntimeSwitches()
    {
        Wpf.Run(() =>
        {
            var app = Application.Current!;
            ElTheme.Apply(app, ElThemeMode.Light, ElPalette.DefaultPrimary);

            var thirdPartyPrimary = new SolidColorBrush(Color.FromRgb(0x00, 0x78, 0xD4));
            var thirdPartyAccent = new SolidColorBrush(Color.FromRgb(0xE8, 0x11, 0x23));
            var thirdPartyButtonBg = new SolidColorBrush(Color.FromRgb(0x20, 0x20, 0x20));
            thirdPartyPrimary.Freeze();
            thirdPartyAccent.Freeze();
            thirdPartyButtonBg.Freeze();

            var thirdPartyDict = new ResourceDictionary();
            thirdPartyDict["PrimaryBrush"] = thirdPartyPrimary;
            thirdPartyDict["MahApps.Brushes.Accent"] = thirdPartyAccent;
            thirdPartyDict["ThirdPartyToken"] = "keep-me";

            var nativeButtonStyle = new Style(typeof(Button));
            nativeButtonStyle.Setters.Add(new Setter(Control.BackgroundProperty, thirdPartyButtonBg));
            nativeButtonStyle.Setters.Add(new Setter(Control.ForegroundProperty, Brushes.White));
            thirdPartyDict[typeof(Button)] = nativeButtonStyle;

            app.Resources.MergedDictionaries.Add(thirdPartyDict);
            try
            {
                ElTheme.Apply(app, ElThemeMode.Light, ElPalette.DefaultPrimary);
                Assert.Contains(thirdPartyDict, app.Resources.MergedDictionaries);
                Assert.Same(thirdPartyPrimary, app.TryFindResource("PrimaryBrush"));
                Assert.Same(thirdPartyAccent, app.TryFindResource("MahApps.Brushes.Accent"));

                // 切深色 + 换主色 + 切内置主题族再切回，第三方字典与键始终完整保留
                ElTheme.SetMode(ElThemeMode.Dark);
                ElTheme.SetPrimaryColor(ElPalette.FromHex("#722ED1"));
                ElTheme.ApplyTheme("Compact");
                ElTheme.Apply(app, ElThemeMode.Light, ElPalette.FromHex("#67C23A"));

                Assert.Contains(thirdPartyDict, app.Resources.MergedDictionaries);
                Assert.Equal("keep-me", app.TryFindResource("ThirdPartyToken"));
                Assert.Same(thirdPartyPrimary, app.TryFindResource("PrimaryBrush"));
                Assert.Same(thirdPartyAccent, app.TryFindResource("MahApps.Brushes.Accent"));

                // 同名语义键完全隔离：第三方 PrimaryBrush 未被 ElPlus 覆盖，ElBrushPrimary 准确响应主色
                var elPrimary = Assert.IsType<SolidColorBrush>(app.TryFindResource("ElBrushPrimary"));
                Assert.Equal("#FF67C23A", Wpf.Hex(elPrimary.Color));
                Assert.Equal("#FF0078D4", Wpf.Hex(Assert.IsType<SolidColorBrush>(app.TryFindResource("PrimaryBrush")).Color));
            }
            finally
            {
                app.Resources.MergedDictionaries.Remove(thirdPartyDict);
                ElTheme.Apply(app, ElThemeMode.Light, ElPalette.DefaultPrimary);
            }
        });
    }

    [Fact]
    public void ElControls_AndThirdPartyStyledNativeControls_ShouldCoexistInSameVisualTree()
    {
        Wpf.Run(() =>
        {
            var app = Application.Current!;
            ElTheme.Apply(app, ElThemeMode.Light, ElPalette.DefaultPrimary);

            var thirdPartyButtonBg = new SolidColorBrush(Color.FromRgb(0x11, 0x22, 0x33));
            thirdPartyButtonBg.Freeze();

            var thirdPartyDict = new ResourceDictionary();
            var nativeButtonStyle = new Style(typeof(Button));
            nativeButtonStyle.Setters.Add(new Setter(Control.BackgroundProperty, thirdPartyButtonBg));
            nativeButtonStyle.Setters.Add(new Setter(Control.PaddingProperty, new Thickness(11, 7, 11, 7)));
            thirdPartyDict[typeof(Button)] = nativeButtonStyle;

            app.Resources.MergedDictionaries.Add(thirdPartyDict);
            var host = new StackPanel();
            var nativeButton = new Button { Content = "Host Native Button" };
            var nativeTextBox = new TextBox { Text = "Host Native Input" };
            var elPrimaryButton = new ElButton { Content = "ElPlus Primary", Type = ElButtonType.Primary };
            var elDefaultButton = new ElButton { Content = "ElPlus Default" };
            var elInput = new ElInput { Placeholder = "ElPlus Input" };
            host.Children.Add(nativeButton);
            host.Children.Add(nativeTextBox);
            host.Children.Add(elPrimaryButton);
            host.Children.Add(elDefaultButton);
            host.Children.Add(elInput);

            var window = Wpf.ShowOffscreen(host, 360, 300);
            try
            {
                Assert.NotNull(elPrimaryButton.Template);
                Assert.NotNull(elDefaultButton.Template);
                Assert.NotNull(elInput.Template);

                // 原生 Button 沿用第三方样式，不被 ElPlus 劫持
                Assert.Same(thirdPartyButtonBg, nativeButton.Background);
                Assert.Equal(new Thickness(11, 7, 11, 7), nativeButton.Padding);

                // ElButton 随 ElTheme 切换主色与明暗模式，原生 Button 颜色不受影响
                ElTheme.SetPrimaryColor(ElPalette.FromHex("#9C27B0"));
                ElTheme.SetMode(ElThemeMode.Dark);
                Wpf.DoEvents();

                Assert.Same(thirdPartyButtonBg, nativeButton.Background);
                Assert.Equal("#FF9C27B0", Wpf.Hex(Assert.IsType<SolidColorBrush>(elPrimaryButton.Background).Color));
                Assert.Equal("#FF141414", Wpf.Hex(Assert.IsType<SolidColorBrush>(elDefaultButton.Background).Color));
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
                app.Resources.MergedDictionaries.Remove(thirdPartyDict);
                ElTheme.Apply(app, ElThemeMode.Light, ElPalette.DefaultPrimary);
            }
        });
    }

    [Fact]
    public void ElConfigScope_LocalTheme_ShouldIsolateFromThirdPartyAndSiblingResources()
    {
        Wpf.Run(() =>
        {
            var app = Application.Current!;
            ElTheme.Apply(app, ElThemeMode.Light, ElPalette.DefaultPrimary);

            var thirdPartyBadge = new SolidColorBrush(Color.FromRgb(0xFF, 0x98, 0x00));
            thirdPartyBadge.Freeze();

            var scopedHost = new Border();
            scopedHost.Resources["ThirdPartyBadgeBrush"] = thirdPartyBadge;
            scopedHost.Resources["PrimaryBrush"] = thirdPartyBadge;

            var innerElCard = new ElCard();
            var siblingCard = new ElCard();
            scopedHost.Child = innerElCard;

            var root = new StackPanel();
            root.Children.Add(scopedHost);
            root.Children.Add(siblingCard);

            var window = Wpf.ShowOffscreen(root, 320, 220);
            try
            {
                ElConfigScope.SetTheme(scopedHost, ElThemes.Dark);
                Wpf.DoEvents();

                // 局部作用域内：ElPlus 令牌切到深色，第三方局部资源完好无损
                var scopedBg = Assert.IsType<SolidColorBrush>(innerElCard.TryFindResource("ElBrushBgBase"));
                Assert.Equal("#FF141414", Wpf.Hex(scopedBg.Color));
                Assert.Same(thirdPartyBadge, innerElCard.TryFindResource("ThirdPartyBadgeBrush"));
                Assert.Same(thirdPartyBadge, innerElCard.TryFindResource("PrimaryBrush"));

                // 同级兄弟节点继续命中应用级浅色主题
                var siblingBg = Assert.IsType<SolidColorBrush>(siblingCard.TryFindResource("ElBrushBgBase"));
                Assert.Equal("#FFFFFFFF", Wpf.Hex(siblingBg.Color));

                // 清除局部主题后仅移除 ElPlus 令牌字典，宿主自定义资源完整保留
                ElConfigScope.ClearTheme(scopedHost);
                Wpf.DoEvents();

                var restoredBg = Assert.IsType<SolidColorBrush>(innerElCard.TryFindResource("ElBrushBgBase"));
                Assert.Equal("#FFFFFFFF", Wpf.Hex(restoredBg.Color));
                Assert.Same(thirdPartyBadge, scopedHost.Resources["ThirdPartyBadgeBrush"]);
                Assert.Same(thirdPartyBadge, scopedHost.Resources["PrimaryBrush"]);
            }
            finally
            {
                ElConfigScope.ClearTheme(scopedHost);
                window.Close();
                Wpf.DoEvents();
                ElTheme.Apply(app, ElThemeMode.Light, ElPalette.DefaultPrimary);
            }
        });
    }

    [Fact]
    public void ElConfigScope_SetTheme_OnNonFrameworkElement_ShouldStillThrow()
    {
        Wpf.Run(() =>
        {
            var run = new System.Windows.Documents.Run("inline");
            Assert.Throws<InvalidOperationException>(() => ElConfigScope.SetTheme(run, ElThemes.Dark));
        });
    }

    private static string FindRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null)
        {
            if (File.Exists(Path.Combine(dir.FullName, "ElPlus.sln")))
            {
                return dir.FullName;
            }

            dir = dir.Parent;
        }

        throw new InvalidOperationException("未找到仓库根目录（ElPlus.sln）。");
    }
}
