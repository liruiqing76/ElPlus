using System.IO;
using System.Text;
using System.Text.RegularExpressions;

namespace ElPlus.Tests;

/// <summary>
/// 规范守卫：把 <c>AGENTS.md</c> / <c>docs/STANDARDS.md</c> 中可被程序判断的条款变成测试。
/// 规则变更时三处必须同步：AGENTS.md、docs/STANDARDS.md、本文件。
/// </summary>
public class StandardsGuardTests
{
    private static readonly string Root = FindRoot();

    private static readonly Regex ColorLiteral = new(
        "=\\s*\"\\s*(#[0-9a-fA-F]{3,8}|White|Black|Red|Green|Blue|Yellow|Orange|Gray|Grey|Purple|Pink|Brown|Cyan|Magenta|Silver|Gold|Transparent)\\s*\"",
        RegexOptions.Compiled);

    private static readonly Regex StaticResourceRef = new(
        "\\{StaticResource\\s+([A-Za-z0-9_.]+)\\s*\\}",
        RegexOptions.Compiled);

    // 模板/样式里直接写死的尺寸类属性（值不以 { 开头）；全 0 的值放行
    private static readonly Regex HardcodedShapeAttribute = new(
        "\\b(?:FontSize|CornerRadius|Padding|Margin|BorderThickness|FontWeight)\\s*=\\s*\"([^{\"]+)\"",
        RegexOptions.Compiled);

    private static readonly Regex HardcodedShapeSetter = new(
        "Property=\"(?:FontSize|CornerRadius|Padding|Margin|BorderThickness|FontWeight)\"\\s+Value=\"([^{\"]+)\"",
        RegexOptions.Compiled);

    // 模板/样式里直接写死的尺寸类属性（值不以 { 开头）；Auto / * / 0 属于布局结构值，放行
    private static readonly Regex HardcodedSizeAttribute = new(
        "\\b(?:Width|Height|MinWidth|MaxWidth|MinHeight|MaxHeight)\\s*=\\s*\"([^{\"]+)\"",
        RegexOptions.Compiled);

    private static readonly Regex HardcodedSizeSetter = new(
        "Property=\"(?:Width|Height|MinWidth|MaxWidth|MinHeight|MaxHeight)\"\\s+Value=\"([^{\"]+)\"",
        RegexOptions.Compiled);

    private static readonly Regex InlineDropShadowEffect = new(
        "<DropShadowEffect\\b",
        RegexOptions.Compiled);

    private static readonly Regex InlinePathData = new(
        "<Path\\b[^>]*\\bData=\"([^{\"][^\"]*)\"",
        RegexOptions.Compiled | RegexOptions.Singleline);

    private static readonly Regex BaseOverlayTypeRef = new(
        "\\b(?:OverlayManager|OverlayOptions|OverlayHandle|OverlayPlacement|OverlayLayer)\\b",
        RegexOptions.Compiled);

    private static readonly Regex ForbiddenUiCall = new(
        @"MessageBox\s*\.\s*Show\s*\(" +
        @"|\bnew\s+(?:System\.Windows\.)?(?:Window|Popup|ToolTip)\s*\(" +
        @"|\bConsole\s*\.\s*Write(?:Line)?\s*\(" +
        @"|\bDebug\s*\.\s*Write(?:Line)?\s*\(",
        RegexOptions.Compiled);

    private static readonly Regex DynamicResourceKey = new(
        "\\{DynamicResource\\s+([A-Za-z0-9_]+)\\s*\\}",
        RegexOptions.Compiled);

    private static readonly Regex SizeTriggerBlock = new(
        "<Trigger[^>]*Property=\"Size\"[^>]*Value=\"(?<size>Small|Large)\"[^>]*>(?<body>.*?)</Trigger>",
        RegexOptions.Compiled | RegexOptions.Singleline);

    private static readonly Regex SizeMultiTriggerBlock = new(
        "<MultiTrigger>(?<body>.*?)</MultiTrigger>",
        RegexOptions.Compiled | RegexOptions.Singleline);

    private static readonly Regex SizeCondition = new(
        "<Condition[^>]*Property=\"Size\"[^>]*Value=\"(?<size>Small|Large)\"[^>]*/>",
        RegexOptions.Compiled);

    private static readonly Regex ForbiddenHardcodedColorInCSharp = new(
        @"(?<![\w.])(?:Brushes|Colors|SystemColors)\s*\.\s*[A-Za-z_]" +
        @"|\bColor\s*\.\s*From(?:Rgb|Argb|ScRgb|Hex|KnownColor|Name)\s*\(",
        RegexOptions.Compiled);

    // 语义透明不是主题色：允许 Brushes.Transparent 作为资源缺失时的回退（ElValidate）。
    private static readonly Regex AllowedSemanticTransparent = new(
        @"\bBrushes\s*\.\s*Transparent\b",
        RegexOptions.Compiled);

    // 颜色数据 / 颜色算法 / 主题定义的合法归属地（逐文件白名单，新增文件需在此说明理由）。
    private static readonly Dictionary<string, string> ColorAlgorithmWhitelist = new(StringComparer.OrdinalIgnoreCase)
    {
        ["src/ElPlus.Wpf/Theme/ElPalette.cs"] = "默认调色板数据与 mix 混色算法（语义颜色的唯一数据源）",
        ["src/ElPlus.Wpf/Theme/ElThemes.cs"] = "内置主题定义数据（含高对比度颜色覆盖）",
        ["src/ElPlus.Wpf/Models/ElColorUtil.cs"] = "颜色字符串解析 / 格式化工具",
        ["src/ElPlus.Wpf/Models/ElColorPickerMath.cs"] = "取色器 HSV / RGB 颜色空间与渐变算法",
        ["src/ElPlus.Wpf/Theme/ElChartPalette.cs"] = "图表系列色板从主题主色派生（纯计算，无硬编码颜色字面量）",
        ["src/ElPlus.Wpf/Theme/ElTextColorNormalizer.cs"] = "富文本载入后识别 WPF 默认黑色前景并还原为继承（颜色归一化算法，避免深色主题出现黑字）",
    };

    [Fact]
    public void ThemeXaml_ShouldNotHardcodeColors()
    {
        var violations = new List<string>();
        foreach (var file in ThemeXamlFiles().Where(f => !IsPrimitives(f)))
        {
            var text = StripXamlComments(File.ReadAllText(file));
            foreach (Match match in ColorLiteral.Matches(text))
            {
                violations.Add($"{Relative(file)}:{LineOf(text, match.Index)} 出现颜色字面量 {match.Value.Trim()}，应改用 {{DynamicResource ElBrush*}}");
            }
        }

        Assert.True(violations.Count == 0, "控件样式 / 模板禁止硬编码颜色：\n" + string.Join("\n", violations));
    }

    [Fact]
    public void ThemeXaml_ShouldNotUseStaticResourceForTokens()
    {
        var tokens = TokenKeys();
        var violations = new List<string>();
        foreach (var file in ThemeXamlFiles().Where(f => !IsPrimitives(f)))
        {
            var text = StripXamlComments(File.ReadAllText(file));
            foreach (Match match in StaticResourceRef.Matches(text))
            {
                var key = match.Groups[1].Value;
                if (tokens.Contains(key) || IsSemanticColorTokenKey(key))
                {
                    violations.Add($"{Relative(file)}:{LineOf(text, match.Index)} 用 StaticResource 引用了令牌 {key}，应改为 DynamicResource（否则换主题不刷新）");
                }
            }
        }

        Assert.True(violations.Count == 0, "令牌引用必须用 DynamicResource：\n" + string.Join("\n", violations));
    }

    [Fact]
    public void ControlStyles_ShouldNotHardcodeShapeValues()
    {
        var violations = new List<string>();
        foreach (var file in ThemeXamlFiles().Where(f => !IsPrimitives(f)))
        {
            var text = StripXamlComments(File.ReadAllText(file));
            CollectHardcodedShape(text, HardcodedShapeAttribute, file, violations);
            CollectHardcodedShape(text, HardcodedShapeSetter, file, violations);
        }

        Assert.True(violations.Count == 0, "模板 / 样式的字号、圆角、间距、边框、字重不能写字面量，应引用令牌：\n" + string.Join("\n", violations));
    }

    [Fact]
    public void ThemeXaml_ShouldNotHardcodeSizeValues()
    {
        var violations = new List<string>();
        foreach (var file in ThemeXamlFiles().Where(f => !IsPrimitives(f)))
        {
            var text = StripXamlComments(File.ReadAllText(file));
            CollectSizeViolations(text, file, violations);
        }

        Assert.True(violations.Count == 0, "模板 / 样式的 Width / Height / MinWidth / MaxHeight 等尺寸不能写字面量，应引用令牌：\n" + string.Join("\n", violations));
    }

    [Fact]
    public void ThemeXaml_ShouldNotInlineShadowOrPathData()
    {
        var violations = new List<string>();
        foreach (var file in ThemeXamlFiles().Where(f => !IsPrimitives(f)))
        {
            var text = StripXamlComments(File.ReadAllText(file));
            CollectInlineVisualViolations(text, file, violations);
        }

        Assert.True(violations.Count == 0, "模板里禁止内联 DropShadowEffect 与 Path Data 字面量，阴影用 ElShadow*/ElPopupShadow 令牌、路径用 ElIcons：\n" + string.Join("\n", violations));
    }

    [Fact]
    public void ThemeXaml_ShouldHaveHeaderComment()
    {
        var violations = new List<string>();
        foreach (var file in Directory.GetFiles(Path.Combine(Root, "src/ElPlus.Wpf/Themes/Controls"), "*.xaml"))
        {
            var text = File.ReadAllText(file);
            var comment = text.IndexOf("<!--", StringComparison.Ordinal);
            var style = text.IndexOf("<Style", StringComparison.Ordinal);
            if (comment < 0 || style < 0 || comment > style)
            {
                violations.Add($"{Relative(file)} 缺少位于首个 <Style> 之前的顶部注释块");
            }
        }

        Assert.True(violations.Count == 0, "控件样式字典必须有顶部注释块：\n" + string.Join("\n", violations));
    }

    [Fact]
    public void BaseFolder_ShouldNotReferenceOverlayTypes()
    {
        var violations = new List<string>();
        foreach (var file in Directory.GetFiles(Path.Combine(Root, "src/ElPlus.Wpf/Base"), "*.cs", SearchOption.AllDirectories))
        {
            var text = StripCSharpNoise(File.ReadAllText(file));
            CollectBaseOverlayViolations(Relative(file), text, violations);
        }

        Assert.True(violations.Count == 0, "Base/ 禁止反向依赖浮层类型（ElContextMenu 等浮层实现应放在 Overlay/ 或 Controls/）：\n" + string.Join("\n", violations));
    }

    [Fact]
    public void NewVisualGuards_ShouldCatchInjectedViolations()
    {
        var file = Path.Combine(Root, "src/ElPlus.Wpf/Themes/Controls/ElFake.xaml");
        var sizeViolations = new List<string>();
        CollectSizeViolations("<Border Width=\"42\" Height=\"Auto\" MaxHeight=\"320\" />", file, sizeViolations);
        Assert.Equal(2, sizeViolations.Count);

        var sizeAllowed = new List<string>();
        CollectSizeViolations("<Grid.ColumnDefinition Width=\"*\" /><RowDefinition Height=\"Auto\" /><Border Width=\"{DynamicResource ElX}\" />", file, sizeAllowed);
        Assert.Empty(sizeAllowed);

        var inlineViolations = new List<string>();
        CollectInlineVisualViolations("<Border><Border.Effect><DropShadowEffect BlurRadius=\"18\" /></Border.Effect></Border><Path Data=\"M0 0 L1 1\" />", file, inlineViolations);
        Assert.Equal(2, inlineViolations.Count);

        var inlineAllowed = new List<string>();
        CollectInlineVisualViolations("<Path Data=\"{x:Static icons:ElIcons.Close}\" /><Border Effect=\"{DynamicResource ElPopupShadow}\" />", file, inlineAllowed);
        Assert.Empty(inlineAllowed);

        var baseViolations = new List<string>();
        CollectBaseOverlayViolations("src/ElPlus.Wpf/Base/ElFake.cs", "var h = OverlayManager.ShowForWindow(window, this, new OverlayOptions());", baseViolations);
        Assert.Equal(2, baseViolations.Count);

        var baseAllowed = new List<string>();
        CollectBaseOverlayViolations("src/ElPlus.Wpf/Base/ElFake.cs", "var brush = TryFindResource(\"ElBrushBgOverlay\");", baseAllowed);
        Assert.Empty(baseAllowed);
    }

    [Fact]
    public void EveryControlStyle_ShouldBeMergedInFoundation_AndViceVersa()
    {
        var foundation = StripXamlComments(File.ReadAllText(Path.Combine(Root, "src/ElPlus.Wpf/Themes/Foundation.xaml")));
        var merged = Regex.Matches(foundation, "Source=\"/ElPlus.Wpf;component/Themes/Controls/([^\"]+)\"")
            .Select(m => m.Groups[1].Value)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var files = Directory.GetFiles(Path.Combine(Root, "src/ElPlus.Wpf/Themes/Controls"), "*.xaml")
            .Select(f => Path.GetFileName(f)!)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var notMerged = files.Where(f => !merged.Contains(f)).OrderBy(f => f).ToArray();
        var missingFiles = merged.Where(f => !files.Contains(f)).OrderBy(f => f).ToArray();

        Assert.True(notMerged.Length == 0, "以下控件样式字典没有在 Themes/Foundation.xaml 中合并：" + string.Join("、", notMerged));
        Assert.True(missingFiles.Length == 0, "Themes/Foundation.xaml 引用了不存在的样式字典：" + string.Join("、", missingFiles));
    }

    [Fact]
    public void EveryConcreteControl_ShouldHaveDefaultStyle()
    {
        // 无模板控件（纯逻辑 / 布局容器）必须在此登记并写明理由，否则一律要求有默认样式
        var noTemplateControls = new HashSet<string>(StringComparer.Ordinal)
        {
            // 纯布局面板（Panel 派生）：只负责子元素间距排布，没有模板与样式，间距取组件令牌
            "ElSpace",
            // 单选框组 / 复选框组（Panel 派生）：横向排布子项并同步选中值，没有模板与样式
            "ElRadioGroup",
            "ElCheckboxGroup",
            // 按钮组（Panel 派生）：按方向紧密排布子按钮，没有模板与样式
            "ElButtonGroup",
            // 24 栅格行容器（Panel 派生）：按列跨度排布子 ElCol，没有模板与样式
            "ElRow",
            // 布局容器（Panel 派生）：按方向排布头部 / 侧栏 / 主体 / 尾部，没有模板与样式
            "ElContainer",
            // 数据模型 / 事件参数：非控件，只是随控件文件放置的公共类型
            "ElCommandPaletteItem",
            "ElCommandPaletteExecutedEventArgs",
            "ElNotificationItem",
            // 图表数据模型：非控件，只是随控件文件放置的公共类型
            "ElChartSeries",
            // PIN 输入分格状态模型：只读数据模型，供 ElPinBox 模板绑定，不是控件
            "ElPinBoxCell",
            "ElPieSlice",
            "ElRadarSeries",
        };

        var violations = new List<string>();
        foreach (var file in Directory.GetFiles(Path.Combine(Root, "src/ElPlus.Wpf/Controls"), "*.cs"))
        {
            var text = StripCSharpNoise(File.ReadAllText(file));
            foreach (Match match in Regex.Matches(text, @"public\s+(?<mods>(?:(?:sealed|partial|abstract)\s+)*)class\s+(?<name>El\w+)"))
            {
                var mods = match.Groups["mods"].Value;
                var name = match.Groups["name"].Value;
                if (mods.Contains("abstract", StringComparison.Ordinal) || noTemplateControls.Contains(name))
                {
                    continue;
                }

                var stylePath = Path.Combine(Root, "src/ElPlus.Wpf/Themes/Controls", name + ".xaml");
                if (!File.Exists(stylePath))
                {
                    violations.Add($"{name} 缺少 Themes/Controls/{name}.xaml（或其应登记到 noTemplateControls 白名单并注明理由）");
                    continue;
                }

                var styleText = StripXamlComments(File.ReadAllText(stylePath));
                if (!styleText.Contains($"TargetType=\"{{x:Type el:{name}}}\"", StringComparison.Ordinal))
                {
                    violations.Add($"{name}.xaml 的默认样式必须使用 TargetType=\"{{x:Type el:{name}}}\"");
                }
            }
        }

        Assert.True(violations.Count == 0, "控件必须三件套齐全（控件类 + 样式字典 + Foundation 注册）：\n" + string.Join("\n", violations));
    }

    [Fact]
    public void LibraryCode_ShouldNotCallForbiddenUiApis()
    {
        var violations = new List<string>();
        foreach (var file in Directory.GetFiles(Path.Combine(Root, "src/ElPlus.Wpf"), "*.cs", SearchOption.AllDirectories))
        {
            if (IsGenerated(file))
            {
                continue;
            }

            var relative = Relative(file);
            var text = StripCSharpNoise(File.ReadAllText(file));
            foreach (Match match in ForbiddenUiCall.Matches(text))
            {
                violations.Add($"{relative}:{LineOf(text, match.Index)} 禁止调用 {match.Value.Trim()}（浮层必须走 OverlayManager，库内禁止弹窗与调试输出）");
            }

            if (ColorAlgorithmWhitelist.ContainsKey(relative))
            {
                continue;
            }

            var colorCode = AllowedSemanticTransparent.Replace(text, string.Empty);
            foreach (Match match in ForbiddenHardcodedColorInCSharp.Matches(colorCode))
            {
                violations.Add($"{relative}:{LineOf(colorCode, match.Index)} 出现硬编码颜色（{match.Value.Trim()}），颜色只能放进调色板 / 主题数据或模板 DynamicResource 令牌");
            }
        }

        Assert.True(violations.Count == 0, "库代码命中禁用项：\n" + string.Join("\n", violations));
    }

    [Fact]
    public void LibraryColorGuard_ShouldCatchInjectedViolations()
    {
        // 规则自检：确保扩展后的颜色守卫能拦截常见写法，同时放行语义透明与白名单归属地。
        Assert.Equal(4, HardcodedColorTokens(@"var a = Color.FromArgb(255, 0, 0, 0); var b = Brushes.Red; var c = Colors.White; var d = SystemColors.Control;").Count);
        Assert.Empty(HardcodedColorTokens(@"var fallback = Brushes.Transparent;"));
        Assert.Empty(HardcodedColorTokens(@"var colors = palette.Colors;"));
        Assert.True(ColorAlgorithmWhitelist.ContainsKey("src/ElPlus.Wpf/Theme/ElPalette.cs"));
    }

    [Fact]
    public void GuardSourceStripper_ShouldNotTreatUrlInStringAsComment()
    {
        // 字符串里的 https:// 不能被当成行注释截断，否则同一行后面的违规代码会漏检。
        var tokens = HardcodedColorTokens(@"var url = ""https://example.com/a""; var c = Color.FromArgb(1, 2, 3, 4); // Brushes.Red 只是注释");
        Assert.Single(tokens);
    }

    [Fact]
    public void ComponentTokens_ShouldBePrefixed_AndNotShadowPrimitives()
    {
        var primitiveKeys = Regex.Matches(
                StripXamlComments(File.ReadAllText(Path.Combine(Root, "src/ElPlus.Wpf/Themes/Primitives.xaml"))),
                "x:Key=\"([^\"]+)\"")
            .Select(m => m.Groups[1].Value)
            .ToHashSet(StringComparer.Ordinal);

        var badPrefix = ElComponentTokens.Defaults.Keys
            .Where(k => !k.StartsWith("El", StringComparison.Ordinal) || IsSemanticColorTokenKey(k))
            .ToArray();
        Assert.True(badPrefix.Length == 0, "组件令牌键必须以 El 开头且不得使用 ElBrush / ElColor 前缀：" + string.Join("、", badPrefix));

        var shadowed = ElComponentTokens.Defaults.Keys.Where(primitiveKeys.Contains).OrderBy(k => k).ToArray();
        Assert.True(shadowed.Length == 0, "组件令牌与 Primitives.xaml 的键重名（同一键不能定义两处）：" + string.Join("、", shadowed));
    }

    [Fact]
    public void PrimitiveTokens_ShouldAllStartWithEl()
    {
        var primitiveKeys = Regex.Matches(
                StripXamlComments(File.ReadAllText(Path.Combine(Root, "src/ElPlus.Wpf/Themes/Primitives.xaml"))),
                "x:Key=\"([^\"]+)\"")
            .Select(m => m.Groups[1].Value)
            .ToArray();

        Assert.NotEmpty(primitiveKeys);
        var bad = primitiveKeys.Where(k => !k.StartsWith("El", StringComparison.Ordinal)).ToArray();
        Assert.True(bad.Length == 0, "Primitives.xaml 的令牌键必须以 El 开头：" + string.Join("、", bad));
    }

    [Fact]
    public void ComponentSizeTokens_ShouldComeInCompleteSmallDefaultLargeTriples()
    {
        var keys = ElComponentTokens.Defaults.Keys.ToHashSet(StringComparer.Ordinal);
        var violations = new List<string>();
        foreach (var key in keys)
        {
            foreach (var suffix in new[] { "Small", "Default", "Large" })
            {
                if (!key.EndsWith(suffix, StringComparison.Ordinal))
                {
                    continue;
                }

                var baseKey = key[..^suffix.Length];
                foreach (var needed in new[] { "Small", "Default", "Large" })
                {
                    var groupKey = baseKey + needed;
                    if (!keys.Contains(groupKey))
                    {
                        violations.Add($"{key} 缺少同组令牌 {groupKey}");
                    }
                }
            }
        }

        Assert.True(violations.Count == 0, "组件令牌的三档尺寸必须成组定义（Small / Default / Large）：\n" + string.Join("\n", violations));
    }

    [Fact]
    public void ThemeXaml_SizeTriggers_ShouldMapToMatchingComponentTokens()
    {
        var componentTokens = ElComponentTokens.Defaults.Keys.ToHashSet(StringComparer.Ordinal);
        var violations = new List<string>();
        foreach (var file in Directory.GetFiles(Path.Combine(Root, "src/ElPlus.Wpf/Themes/Controls"), "*.xaml"))
        {
            var text = StripXamlComments(File.ReadAllText(file));
            foreach (Match trigger in SizeTriggerBlock.Matches(text))
            {
                CheckSizeMapping(trigger.Groups["body"].Value, trigger.Groups["size"].Value, componentTokens, file, violations);
            }

            foreach (Match multi in SizeMultiTriggerBlock.Matches(text))
            {
                var condition = SizeCondition.Match(multi.Groups["body"].Value);
                if (condition.Success)
                {
                    CheckSizeMapping(multi.Groups["body"].Value, condition.Groups["size"].Value, componentTokens, file, violations);
                }
            }
        }

        Assert.True(
            violations.Count == 0,
            "Size 三档触发器必须映射到同后缀的组件令牌（Small → *Small，Large → *Large），且令牌要定义在 ElComponentTokens：\n"
            + string.Join("\n", violations));
    }

    private static void CheckSizeMapping(string body, string size, HashSet<string> componentTokens, string file, List<string> violations)
    {
        foreach (Match reference in DynamicResourceKey.Matches(body))
        {
            var key = reference.Groups[1].Value;
            if (!componentTokens.Contains(key))
            {
                violations.Add($"{Relative(file)} Size={size} 引用了非组件令牌 {key}");
            }
            else if (!key.EndsWith(size, StringComparison.Ordinal))
            {
                violations.Add($"{Relative(file)} Size={size} 引用了不匹配后缀的令牌 {key}（应为 *{size}）");
            }
        }
    }

    [Fact]
    public void Controls_ShouldNotResolveValidationColorsInCSharp()
    {
        var violations = new List<string>();
        var controlsDir = Path.Combine(Root, "src/ElPlus.Wpf/Controls");
        foreach (var file in Directory.GetFiles(controlsDir, "*.cs"))
        {
            var text = StripCSharpNoise(File.ReadAllText(file));
            foreach (Match match in Regex.Matches(text, @"ElValidate\s*\.\s*Get(?:Border|Light|Accent)Brush\s*\("))
            {
                violations.Add($"{Relative(file)}:{LineOf(text, match.Index)} 禁止在控件 C# 中解析校验颜色，状态 → 颜色应交给模板触发器 / VisualState");
            }
        }

        Assert.True(violations.Count == 0, "状态 × 类型的颜色映射不能写死在 C# 里：\n" + string.Join("\n", violations));
    }

    [Fact]
    public void ElSelect_ShouldUseOverlayManagerForDropDown()
    {
        var file = Path.Combine(Root, "src/ElPlus.Wpf/Controls/ElSelect.cs");
        var text = StripCSharpNoise(File.ReadAllText(file));
        Assert.Contains("OverlayManager.Show", text, StringComparison.Ordinal);
        Assert.DoesNotContain("new Window", text, StringComparison.Ordinal);
        Assert.DoesNotContain("new Popup", text, StringComparison.Ordinal);
        Assert.DoesNotContain("ToolTip", text, StringComparison.Ordinal);
    }

    [Fact]
    public void OverlayComponentsAndServices_ShouldOnlyUseOverlayManager()
    {
        var names = new[]
        {
            "ElTooltip", "ElPopover", "ElDropdown", "ElDialog", "ElDrawer",
            "ElMessage", "ElNotification", "ElMessageBox", "ElLoading",
        };

        var violations = new List<string>();
        foreach (var name in names)
        {
            var file = Path.Combine(Root, "src/ElPlus.Wpf/Controls", name + ".cs");
            if (!File.Exists(file))
            {
                violations.Add($"缺少 {name}.cs");
                continue;
            }

            var text = StripCSharpNoise(File.ReadAllText(file));
            if (!text.Contains("OverlayManager.", StringComparison.Ordinal))
            {
                violations.Add($"{name}.cs 未通过 OverlayManager 显示浮层");
            }

            foreach (var forbidden in new[] { "new Window", "new Popup", "new ToolTip", "MessageBox.Show" })
            {
                if (text.Contains(forbidden, StringComparison.Ordinal))
                {
                    violations.Add($"{name}.cs 绕过了 OverlayManager（出现 {forbidden}）");
                }
            }
        }

        Assert.True(violations.Count == 0, "浮层组件与命令式服务必须只通过 OverlayManager 显示：\n" + string.Join("\n", violations));
    }

    [Fact]
    public void DateControls_ShouldNotReadSystemClockDirectly()
    {
        var clockFile = Path.Combine(Root, "src/ElPlus.Wpf/Base/ElClock.cs");
        var directClock = new Regex(@"DateTime\s*\.\s*(?:Now|Today|UtcNow)|DateTimeOffset\s*\.\s*(?:Now|UtcNow)", RegexOptions.Compiled);
        var violations = new List<string>();
        foreach (var file in Directory.GetFiles(Path.Combine(Root, "src/ElPlus.Wpf"), "*.cs", SearchOption.AllDirectories))
        {
            if (IsGenerated(file) || string.Equals(Path.GetFullPath(file), Path.GetFullPath(clockFile), StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            var text = StripCSharpNoise(File.ReadAllText(file));
            foreach (Match match in directClock.Matches(text))
            {
                violations.Add($"{Relative(file)}:{LineOf(text, match.Index)} 直接读取系统时间（{match.Value.Trim()}），日期 / 时间控件必须走可注入的 ElClock");
            }
        }

        Assert.True(violations.Count == 0, "日期控件不得直接使用 DateTime.Now（统一走 ElClock）：\n" + string.Join("\n", violations));
    }

    [Fact]
    public void DropdownControls_ShouldUseOverlayManager()
    {
        var names = new[]
        {
            "ElDatePicker", "ElTimePicker", "ElTimeSelect", "ElCascader",
            "ElTreeSelect", "ElAutoComplete", "ElColorPicker",
        };

        var violations = new List<string>();
        foreach (var name in names)
        {
            // 控件可能按 partial 拆分到 ElDatePicker.*.cs；必须合并全部文件检查，避免把浮层调用移到 partial 后漏检。
            var files = Directory.GetFiles(Path.Combine(Root, "src/ElPlus.Wpf/Controls"), name + "*.cs")
                .OrderBy(f => f, StringComparer.Ordinal)
                .ToArray();
            if (files.Length == 0)
            {
                violations.Add($"缺少 {name}.cs");
                continue;
            }

            var text = string.Concat(files.Select(f => StripCSharpNoise(File.ReadAllText(f))));
            if (!text.Contains("OverlayManager.", StringComparison.Ordinal) &&
                !text.Contains("ElDropDown.Show", StringComparison.Ordinal))
            {
                violations.Add($"{name} 未通过 OverlayManager 显示下拉面板");
            }

            foreach (var forbidden in new[] { "new Window", "new Popup", "new ToolTip", "MessageBox.Show" })
            {
                if (text.Contains(forbidden, StringComparison.Ordinal))
                {
                    violations.Add($"{name} 绕过了 OverlayManager（出现 {forbidden}）");
                }
            }
        }

        Assert.True(violations.Count == 0, "日期 / 级联 / 树选 / 自动补全 / 颜色选择器的下拉必须走 OverlayManager：\n" + string.Join("\n", violations));
    }

    [Fact]
    public void FormInputControls_ShouldBindValidationStateInTemplates()
    {
        foreach (var name in new[]
                 {
                     "ElInput", "ElInputNumber", "ElSelect", "ElDatePicker", "ElTimePicker", "ElTimeSelect",
                     "ElCascader", "ElTreeSelect", "ElAutoComplete", "ElColorPicker",
                 })
        {
            var file = Path.Combine(Root, "src/ElPlus.Wpf/Themes/Controls", name + ".xaml");
            var text = StripXamlComments(File.ReadAllText(file));
            Assert.Contains("el:ElValidate.State", text, StringComparison.Ordinal);
        }
    }

    [Fact]
    public void Controls_ShouldNotAssembleColorsInCSharp()
    {
        var forbidden = new[]
        {
            "SolidColorBrush", "Brushes.", "Color.From", "BrushConverter", "GradientBrush", "new Color",
        };
        var violations = new List<string>();
        foreach (var file in Directory.GetFiles(Path.Combine(Root, "src/ElPlus.Wpf/Controls"), "*.cs", SearchOption.AllDirectories))
        {
            var code = StripCSharpNoise(File.ReadAllText(file));
            foreach (var token in forbidden)
            {
                if (code.Contains(token, StringComparison.Ordinal))
                {
                    violations.Add($"{Relative(file)} 出现 {token}（状态 × 类型颜色必须由 XAML 模板 / 令牌决定）");
                }
            }
        }

        Assert.True(violations.Count == 0, "控件代码不得直接拼颜色：\n" + string.Join("\n", violations));
    }

    [Fact]
    public void TableAndTreeStyles_ShouldKeepVirtualizationEnabled()
    {
        var table = StripXamlComments(File.ReadAllText(Path.Combine(Root, "src/ElPlus.Wpf/Themes/Controls/ElTable.xaml")));
        Assert.Contains("CanContentScroll=\"True\"", table, StringComparison.Ordinal);
        Assert.DoesNotContain("IsVirtualizing=\"False\"", table, StringComparison.Ordinal);

        var tree = StripXamlComments(File.ReadAllText(Path.Combine(Root, "src/ElPlus.Wpf/Themes/Controls/ElTree.xaml")));
        Assert.Contains("CanContentScroll=\"True\"", tree, StringComparison.Ordinal);
        Assert.Contains("VirtualizingPanel.IsVirtualizing=\"True\"", tree, StringComparison.Ordinal);
        Assert.Contains("VirtualizingPanel.VirtualizationMode=\"Recycling\"", tree, StringComparison.Ordinal);
        Assert.DoesNotContain("IsVirtualizing=\"False\"", tree, StringComparison.Ordinal);
    }

    [Fact]
    public void StandardsDocuments_ShouldExist()
    {
        foreach (var relative in new[] { "AGENTS.md", "docs/STANDARDS.md", "docs/ROADMAP.md", ".editorconfig", "Settings.XamlStyler" })
        {
            Assert.True(File.Exists(Path.Combine(Root, relative)), $"缺少规范文件 {relative}（三处约束必须同步存在）");
        }

        using var doc = System.Text.Json.JsonDocument.Parse(File.ReadAllText(Path.Combine(Root, "Settings.XamlStyler")));
        Assert.Equal(4, doc.RootElement.GetProperty("IndentSize").GetInt32());
    }

    [Fact]
    public void Documentation_ShouldMatchRepositoryCountsAndAvoidLocalPaths()
    {
        var wpfControlFiles = Directory.GetFiles(Path.Combine(Root, "src/ElPlus.Wpf/Controls"), "El*.cs");
        var wpfAllFiles = Directory.GetFiles(Path.Combine(Root, "src/ElPlus.Wpf/Controls"), "*.cs");
        var wpfClasses = wpfControlFiles
            .SelectMany(file => Regex.Matches(
                    File.ReadAllText(file),
                    @"^\s*public\s+(?:(?:sealed|abstract|static|partial)\s+)*class\s+(El\w+)",
                    RegexOptions.Multiline)
                .Cast<Match>()
                .Select(match => match.Groups[1].Value))
            .Distinct(StringComparer.Ordinal)
            .ToList();
        var wfElFiles = Directory.GetFiles(Path.Combine(Root, "src/ElPlus.WinForms/Controls"), "El*.cs");
        var wfAllFiles = Directory.GetFiles(Path.Combine(Root, "src/ElPlus.WinForms/Controls"), "*.cs");

        var readme = File.ReadAllText(Path.Combine(Root, "README.md"));
        var agents = File.ReadAllText(Path.Combine(Root, "AGENTS.md"));
        Assert.Contains($"{wpfClasses.Count} 个公开 `El*` 类型", readme, StringComparison.Ordinal);
        Assert.Contains($"共 {wpfAllFiles.Length} 个源文件", readme, StringComparison.Ordinal);
        Assert.Contains($"{wfElFiles.Length} 个控件源文件", readme, StringComparison.Ordinal);
        Assert.Contains($"共 {wfAllFiles.Length} 个源文件", readme, StringComparison.Ordinal);

        foreach (var (name, text) in new[] { ("README.md", readme), ("AGENTS.md", agents) })
        {
            Assert.Contains("Phase 0–9", text, StringComparison.Ordinal);
            Assert.DoesNotContain("Phase 0–8", text, StringComparison.Ordinal);
        }

        var markdownFiles = Directory.GetFiles(Root, "*.md")
            .Concat(Directory.GetFiles(Path.Combine(Root, "docs"), "*.md"));
        var forbiddenPaths = new[] { @"D:\code\ElPlus", "D:/code/ElPlus", "/d/code/ElPlus", @"C:\Users\", "WorkBuddy" };
        foreach (var file in markdownFiles)
        {
            // 审计文档允许引用「原始问题证据」中的本机路径。
            if (Path.GetFileName(file).StartsWith("AUDIT-", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            var text = File.ReadAllText(file);
            foreach (var forbidden in forbiddenPaths)
            {
                Assert.True(
                    text.IndexOf(forbidden, StringComparison.OrdinalIgnoreCase) < 0,
                    $"{Relative(file)} 不应包含本机路径 {forbidden}，请改为「仓库根目录」等通用表述");
            }
        }
    }

    [Fact]
    public void NativeCapabilities_ShouldBeSeparateFromOverlay()
    {
        var required = new[]
        {
            "src/ElPlus.Wpf/Native/ElWindow.cs",
            "src/ElPlus.Wpf/Native/ElWindowService.cs",
            "src/ElPlus.Wpf/Native/ElSystemMessage.cs",
            "src/ElPlus.Wpf/Native/ElSystemNotification.cs",
            "src/ElPlus.Wpf/Themes/Controls/ElWindow.xaml",
        };
        foreach (var relative in required)
        {
            Assert.True(File.Exists(Path.Combine(Root, relative)), $"缺少 WPF 原生能力文件 {relative}");
        }

        var window = StripCSharpNoise(File.ReadAllText(Path.Combine(Root, "src/ElPlus.Wpf/Native/ElWindow.cs")));
        Assert.Contains(": Window", window, StringComparison.Ordinal);

        var message = StripCSharpNoise(File.ReadAllText(Path.Combine(Root, "src/ElPlus.Wpf/Native/ElSystemMessage.cs")));
        Assert.Contains("MessageBoxW", message, StringComparison.Ordinal);
        Assert.DoesNotContain("OverlayManager.", message, StringComparison.Ordinal);

        var notification = StripCSharpNoise(File.ReadAllText(Path.Combine(Root, "src/ElPlus.Wpf/Native/ElSystemNotification.cs")));
        Assert.Contains("NotifyIcon", notification, StringComparison.Ordinal);
        Assert.DoesNotContain("OverlayManager.", notification, StringComparison.Ordinal);

        var project = File.ReadAllText(Path.Combine(Root, "src/ElPlus.Wpf/ElPlus.Wpf.csproj"));
        Assert.Contains("Microsoft.WindowsDesktop.App.WindowsForms", project, StringComparison.Ordinal);
    }

    // ── 令牌解析完整性 / 模板部件契约 ─────────────────────────────────────────

    [Fact]
    public void ThemeXaml_DynamicResourceKeys_ShouldAllBeDefined()
    {
        var defined = AllDefinedResourceKeys();
        var violations = new List<string>();
        foreach (var file in ThemeXamlFiles())
        {
            var text = StripXamlComments(File.ReadAllText(file));
            foreach (Match match in DynamicResourceKey.Matches(text))
            {
                var key = match.Groups[1].Value;
                if (!defined.Contains(key))
                {
                    violations.Add($"{Relative(file)}:{LineOf(text, match.Index)} 引用未定义的令牌/资源 {key}（DynamicResource 解析失败会静默取 null，外观静默失效）");
                }
            }
        }

        Assert.True(
            violations.Count == 0,
            "Themes 中 DynamicResource 引用的键必须已定义（Primitives.xaml / ElComponentTokens / ElPalette 推导 / Foundation 样式键 / 同文件资源）：\n" +
            string.Join("\n", violations));
    }

    // 铁律 8 的「用常量」方向：C# 读取模板部件时只能引用 PART_ 常量，不得写 "PART_Xxx" 字面量。
    // 反方向（XAML 里每个 PART_ 都要有 C# 常量）不成立：大量部件只由模板触发器 TargetName 驱动，C# 无需感知。
    [Fact]
    public void Controls_ShouldReferenceTemplatePartsByConstant()
    {
        var violations = new List<string>();
        var constantDeclaration = new Regex(@"const\s+string\s+Part[A-Za-z0-9_]*\s*=\s*""PART_[A-Za-z0-9_]+""", RegexOptions.Compiled);
        foreach (var file in Directory.GetFiles(Path.Combine(Root, "src/ElPlus.Wpf/Controls"), "*.cs", SearchOption.AllDirectories)
                     .Concat(Directory.GetFiles(Path.Combine(Root, "src/ElPlus.Wpf/Overlay"), "*.cs", SearchOption.AllDirectories))
                     .Concat(Directory.GetFiles(Path.Combine(Root, "src/ElPlus.Wpf/Native"), "*.cs", SearchOption.AllDirectories)))
        {
            if (IsGenerated(file))
            {
                continue;
            }

            var text = StripXamlComments(File.ReadAllText(file));
            // 先移除常量声明行，剩下的 "PART_*" 字面量都是绕过常量的用法。
            var withoutConstants = constantDeclaration.Replace(text, string.Empty);
            foreach (Match match in Regex.Matches(withoutConstants, "\"(PART_[A-Za-z0-9_]+)\""))
            {
                violations.Add($"{Relative(file)}:{LineOf(withoutConstants, match.Index)} 直接使用字面量 {match.Groups[1].Value}，应改为引用 PART_ 常量");
            }
        }

        Assert.True(
            violations.Count == 0,
            "读取模板部件必须通过 PART_ 常量，不得内联字符串字面量（AGENTS.md 铁律 8）：\n" + string.Join("\n", violations));
    }

    // 已定义的资源键全集：Primitives.xaml + ElComponentTokens + ElPalette 推导的语义色 + Foundation/控件字典内同文件定义的样式键。
    private static HashSet<string> AllDefinedResourceKeys()
    {
        var keys = TokenKeys();

        // ElPalette 的 ToResourceDictionary 对每个语义色 token 产出 ElColor* 与 ElBrush*，必须按真实推导结果纳入。
        foreach (var theme in ElThemes.BuiltIn)
        {
            foreach (var token in ElPalette.Create(theme).Colors.Keys)
            {
                keys.Add("ElColor" + token);
                keys.Add("ElBrush" + token);
            }
        }

        // Foundation 与各控件样式字典里以 x:Key 直接定义的资源（如 ElFocusVisual、ElPopupSurface、ElProgressStripedBrush）。
        foreach (var file in ThemeXamlFiles())
        {
            var text = StripXamlComments(File.ReadAllText(file));
            foreach (Match match in Regex.Matches(text, "x:Key=\"([^\"]+)\""))
            {
                keys.Add(match.Groups[1].Value);
            }
        }

        return keys;
    }

    // ── helpers ──────────────────────────────────────────────────────────────

    private static IReadOnlyList<string> HardcodedColorTokens(string source)
    {
        var code = AllowedSemanticTransparent.Replace(StripCSharpNoise(source), string.Empty);
        return ForbiddenHardcodedColorInCSharp.Matches(code).Select(m => m.Value.Trim()).ToArray();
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

        throw new InvalidOperationException("找不到 ElPlus.sln，无法定位仓库根目录。");
    }

    private static IEnumerable<string> ThemeXamlFiles() =>
        Directory.GetFiles(Path.Combine(Root, "src/ElPlus.Wpf/Themes"), "*.xaml", SearchOption.AllDirectories);

    private static bool IsPrimitives(string file) =>
        string.Equals(Path.GetFileName(file), "Primitives.xaml", StringComparison.OrdinalIgnoreCase);

    private static bool IsGenerated(string file) =>
        file.EndsWith(".g.cs", StringComparison.OrdinalIgnoreCase);

    private static bool IsUnder(string file, string directory) =>
        Path.GetFullPath(file).StartsWith(Path.GetFullPath(directory) + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase);

    private static string Relative(string file) =>
        Path.GetRelativePath(Root, file).Replace('\\', '/');

    // 语义色令牌（ElBrush* / ElColor*）不得被组件令牌或样式键复用；
    // 例外：ElColorPicker 是组件名（不是颜色语义令牌），允许其前缀。
    private static bool IsSemanticColorTokenKey(string key) =>
        (key.StartsWith("ElBrush", StringComparison.Ordinal) || key.StartsWith("ElColor", StringComparison.Ordinal)) &&
        !key.StartsWith("ElColorPicker", StringComparison.Ordinal);

    private static HashSet<string> TokenKeys()
    {
        var text = StripXamlComments(File.ReadAllText(Path.Combine(Root, "src/ElPlus.Wpf/Themes/Primitives.xaml")));
        var keys = Regex.Matches(text, "x:Key=\"([^\"]+)\"")
            .Select(m => m.Groups[1].Value)
            .ToHashSet(StringComparer.Ordinal);
        foreach (var key in ElComponentTokens.Defaults.Keys)
        {
            keys.Add(key);
        }

        return keys;
    }

    private static string StripXamlComments(string text) =>
        Regex.Replace(text, "<!--.*?-->", string.Empty, RegexOptions.Singleline);

    private static int LineOf(string text, int index)
    {
        var line = 1;
        for (var i = 0; i < index && i < text.Length; i++)
        {
            if (text[i] == '\n')
            {
                line++;
            }
        }

        return line;
    }

    private static void CollectSizeViolations(string text, string file, List<string> violations)
    {
        foreach (Match match in HardcodedSizeAttribute.Matches(text))
        {
            var value = match.Groups[1].Value.Trim();
            if (IsAllowedDimensionLiteral(value))
            {
                continue;
            }

            violations.Add($"{Relative(file)}:{LineOf(text, match.Index)} 尺寸属性写死 {value}，应改用 {{DynamicResource El*}} 令牌");
        }

        foreach (Match match in HardcodedSizeSetter.Matches(text))
        {
            var value = match.Groups[1].Value.Trim();
            if (IsAllowedDimensionLiteral(value))
            {
                continue;
            }

            violations.Add($"{Relative(file)}:{LineOf(text, match.Index)} 尺寸 Setter 写死 {value}，应改用 {{DynamicResource El*}} 令牌");
        }
    }

    private static bool IsAllowedDimensionLiteral(string value) =>
        value.Length == 0
        || value == "0"
        || string.Equals(value, "Auto", StringComparison.OrdinalIgnoreCase)
        || value == "*"
        || value.EndsWith("*", StringComparison.Ordinal);

    private static void CollectInlineVisualViolations(string text, string file, List<string> violations)
    {
        foreach (Match match in InlineDropShadowEffect.Matches(text))
        {
            violations.Add($"{Relative(file)}:{LineOf(text, match.Index)} 内联 DropShadowEffect，应改用 ElShadow* / ElPopupShadow 令牌（并放在独立阴影层）");
        }

        foreach (Match match in InlinePathData.Matches(text))
        {
            violations.Add($"{Relative(file)}:{LineOf(text, match.Index)} 内联 Path Data {match.Groups[1].Value.Trim()}，应改用 ElIcons / 几何资源");
        }
    }

    private static void CollectBaseOverlayViolations(string relativePath, string text, List<string> violations)
    {
        foreach (Match match in BaseOverlayTypeRef.Matches(text))
        {
            violations.Add($"{relativePath}:{LineOf(text, match.Index)} Base/ 引用了浮层类型 {match.Value}，应迁移到 Overlay/ 或 Controls/");
        }
    }

    private static void CollectHardcodedShape(string text, Regex regex, string file, List<string> violations)
    {
        foreach (Match match in regex.Matches(text))
        {
            var value = match.Groups[1].Value;
            if (IsAllZero(value))
            {
                continue;
            }

            // 绑定表达式（如 TemplateBinding / Binding）是正则的负向先行遗漏不了的情况，统一放行以 { 开头的值
            if (value.TrimStart().StartsWith('{'))
            {
                continue;
            }

            violations.Add($"{Relative(file)}:{LineOf(text, match.Index)} 写死为 \"{value.Trim()}\"");
        }
    }

    private static bool IsAllZero(string value)
    {
        foreach (var c in value)
        {
            if (c is not ('0' or '.' or ',' or ' '))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>去掉 C# 注释与字符串/字符字面量，只保留代码骨架用于关键字扫描。</summary>
    private static string StripCSharpNoise(string source)
    {
        var sb = new StringBuilder(source.Length);
        var i = 0;
        while (i < source.Length)
        {
            var c = source[i];
            if (c == '/' && i + 1 < source.Length && source[i + 1] == '/')
            {
                while (i < source.Length && source[i] != '\n')
                {
                    i++;
                }

                continue;
            }

            if (c == '/' && i + 1 < source.Length && source[i + 1] == '*')
            {
                i += 2;
                while (i + 1 < source.Length && !(source[i] == '*' && source[i + 1] == '/'))
                {
                    i++;
                }

                i = Math.Min(source.Length, i + 2);
                continue;
            }

            if (c == '\'')
            {
                i = SkipToEndOfCharLiteral(source, i);
                continue;
            }

            if (c == '"' || (c is '@' or '$' && i + 1 < source.Length && (source[i + 1] == '"' || (source[i + 1] is '@' or '$' && i + 2 < source.Length && source[i + 2] == '"'))))
            {
                i = SkipToEndOfStringLiteral(source, i);
                sb.Append(' ');
                continue;
            }

            sb.Append(c);
            i++;
        }

        return sb.ToString();
    }

    private static int SkipToEndOfCharLiteral(string source, int start)
    {
        var i = start + 1;
        while (i < source.Length)
        {
            if (source[i] == '\\')
            {
                i += 2;
                continue;
            }

            if (source[i] == '\'')
            {
                return i + 1;
            }

            if (source[i] == '\n')
            {
                return i;
            }

            i++;
        }

        return i;
    }

    private static int SkipToEndOfStringLiteral(string source, int start)
    {
        var i = start;
        var verbatim = false;

        // 前缀：@ / $ / $@ / @$
        while (i < source.Length && (source[i] is '@' or '$'))
        {
            if (source[i] == '@')
            {
                verbatim = true;
            }

            i++;
        }

        if (i >= source.Length || source[i] != '"')
        {
            return start + 1;
        }

        i++; // 开引号
        while (i < source.Length)
        {
            var c = source[i];
            if (verbatim)
            {
                if (c == '"')
                {
                    if (i + 1 < source.Length && source[i + 1] == '"')
                    {
                        i += 2;
                        continue;
                    }

                    return i + 1;
                }

                i++;
                continue;
            }

            if (c == '\\')
            {
                i += 2;
                continue;
            }

            if (c == '"')
            {
                return i + 1;
            }

            if (c == '\n')
            {
                return i;
            }

            i++;
        }

        return i;
    }
}
