using System.Linq;
using System.Text.RegularExpressions;

namespace ElPlus.WinForms.Tests;

public class StandardsGuardTests
{
    private static readonly string Root = FindRoot();

    [Fact]
    public void Core_ShouldNotReferenceWpfOrWinForms()
    {
        var project = File.ReadAllText(Path.Combine(Root, "src/ElPlus.Core/ElPlus.Core.csproj"));
        Assert.DoesNotContain("<UseWPF>", project, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("<UseWindowsForms>", project, StringComparison.OrdinalIgnoreCase);

        foreach (var file in Directory.GetFiles(Path.Combine(Root, "src/ElPlus.Core"), "*.cs", SearchOption.AllDirectories))
        {
            var text = StripComments(File.ReadAllText(file));
            Assert.DoesNotMatch(new Regex(@"using\s+System\.Windows(?!\.Forms)"), text);
            Assert.DoesNotContain("PresentationFramework", text, StringComparison.Ordinal);
            Assert.DoesNotContain("PresentationCore", text, StringComparison.Ordinal);
            Assert.DoesNotContain("System.Windows.Forms", text, StringComparison.Ordinal);
            Assert.DoesNotContain("WindowsFormsIntegration", text, StringComparison.Ordinal);
        }
    }

    [Fact]
    public void WinForms_ShouldNotReferenceWpf()
    {
        var project = File.ReadAllText(Path.Combine(Root, "src/ElPlus.WinForms/ElPlus.WinForms.csproj"));
        Assert.DoesNotContain("<UseWPF>", project, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain(@"ElPlus.Wpf", project, StringComparison.OrdinalIgnoreCase);

        foreach (var file in Directory.GetFiles(Path.Combine(Root, "src/ElPlus.WinForms"), "*.cs", SearchOption.AllDirectories))
        {
            var text = StripComments(File.ReadAllText(file));
            Assert.DoesNotMatch(new Regex(@"using\s+System\.Windows(?!\.Forms(\.Integration)?\b)"), text);
            Assert.DoesNotContain("PresentationFramework", text, StringComparison.Ordinal);
            Assert.DoesNotContain("PresentationCore", text, StringComparison.Ordinal);
            Assert.DoesNotContain("WindowsFormsIntegration", text, StringComparison.Ordinal);
        }
    }

    private static readonly Regex WinFormsForbiddenColor = new(
        @"Color\s*\.\s*From(?:Argb|KnownColor|Name)\s*\(" +
        @"|\bColor\s*\.\s*(?:White|Black|Red|Green|Blue|Gray|Yellow|Orange|Purple|Pink|Brown|Cyan|Magenta|Gold|Silver|Lime|Navy|Teal|Maroon|Olive|Fuchsia|Aqua)\b" +
        @"|\bBrushes\s*\.|\bSystemColors\s*\.|\bSystemBrushes\s*\.|(?<![\w.])Colors\s*\.",
        RegexOptions.Compiled);

    // 语义透明 / 空色不是主题色：显式放行（控件透底、图表无颜色占位）。
    private static readonly Regex WinFormsAllowedSemanticColor = new(
        @"\bColor\s*\.\s*(?:Transparent|Empty)\b",
        RegexOptions.Compiled);

    // 聚合文件：文件名与主类名不一致（一个文件含多个公开控件 / 模型），逐文件登记理由。
    private static readonly Dictionary<string, string> AggregateControlFiles = new(StringComparer.Ordinal)
    {
        ["ElChat.cs"] = "聚合文件：ElChatMessage / ElChatMessageCollection / ElChatBubble / ElChatList",
        ["ElIndustrial.cs"] = "聚合文件：ElBattery / ElSignal / ElLedLabel / ElGauge",
    };

    [Fact]
    public void WinFormsControls_ShouldNotHardcodeColors()
    {
        var violations = new List<string>();
        foreach (var directory in new[] { "Controls", "Base", "Overlay", "Compat", "Native" })
        {
            var path = Path.Combine(Root, "src/ElPlus.WinForms", directory);
            if (!Directory.Exists(path))
            {
                continue;
            }

            foreach (var file in Directory.GetFiles(path, "*.cs"))
            {
                var text = StripComments(File.ReadAllText(file));
                foreach (var token in WinFormsHardcodedColorTokens(text))
                {
                    violations.Add($"{Path.GetFileName(file)} 中出现硬编码颜色 {token}");
                }
            }
        }

        Assert.True(violations.Count == 0, "WinForms 控件 / Base / Overlay 禁止硬编码颜色（应改用 theme.Color(\"令牌\")）：\n" + string.Join("\n", violations));
    }

    private static readonly Regex WinFormsColorTokenLiteral = new(
        @"\bColor\s*\(\s*""([^""]+)""\s*\)",
        RegexOptions.Compiled);

    [Fact]
    public void WinFormsColorTokenLiterals_ShouldExistInPalette()
    {
        // 所有 theme.Color("X") 字面量必须存在于 Core 调色板（曾出现 BgContainer / FillDark 这类未定义键，悬停绘制直接抛 KeyNotFoundException）。
        var valid = new HashSet<string>(new ElTokenSnapshot(ElBuiltInThemes.Light).Colors.Keys, StringComparer.Ordinal);
        var violations = new List<string>();
        foreach (var file in Directory.GetFiles(Path.Combine(Root, "src/ElPlus.WinForms"), "*.cs", SearchOption.AllDirectories))
        {
            var text = File.ReadAllText(file);
            foreach (var token in FindUnknownColorTokens(text, valid))
            {
                violations.Add($"{Path.GetFileName(file)} 引用了未定义颜色令牌 {token}");
            }
        }

        Assert.True(violations.Count == 0, "WinForms 代码引用了未定义的颜色令牌（theme.Color 字面量必须在 ElTokenPalette 中存在）：\n" + string.Join("\n", violations));
    }

    [Fact]
    public void WinFormsColorTokenGuard_ShouldCatchInjectedViolations()
    {
        var valid = new HashSet<string>(new ElTokenSnapshot(ElBuiltInThemes.Light).Colors.Keys, StringComparer.Ordinal);
        Assert.Single(FindUnknownColorTokens("var c = theme.Color(\"BgContainer\");", valid));
        Assert.Single(FindUnknownColorTokens("var c = theme.Color(\"FillDark\");", valid));
        Assert.Empty(FindUnknownColorTokens("var c = theme.Color(\"Primary\"); // theme.Color(\"NotAToken\") 注释不算", valid));
    }

    private static List<string> FindUnknownColorTokens(string text, ISet<string> valid)
    {
        var result = new List<string>();
        foreach (Match match in WinFormsColorTokenLiteral.Matches(StripComments(text, keepStrings: true)))
        {
            var token = match.Groups[1].Value;
            if (!valid.Contains(token))
            {
                result.Add(token);
            }
        }

        return result;
    }

    [Fact]
    public void WinFormsColorGuard_ShouldCatchInjectedViolations()
    {
        var samples = WinFormsHardcodedColorTokens(
            "var a = Color.FromArgb(1, 2, 3, 4); var b = Color.FromKnownColor(KnownColor.Red); var c = Brushes.Red; var d = SystemColors.Control; var e = Colors.White;");
        Assert.Equal(5, samples.Count);
        Assert.Empty(WinFormsHardcodedColorTokens("var a = Color.Transparent; var b = Color.Empty; var c = theme.Color(\"TextPrimary\");"));
    }

    [Fact]
    public void WinFormsCommentStripper_ShouldNotTreatUrlInStringAsComment()
    {
        // 字符串里的 https:// 不能被当成行注释截断，否则同一行后面的违规颜色会漏检。
        var samples = WinFormsHardcodedColorTokens("var url = \"https://example.com/a\"; var c = Color.FromArgb(1, 2, 3, 4); // Brushes.Red 只是注释");
        Assert.Single(samples);
    }

    [Fact]
    public void WinFormsControls_ShouldNotHardcodeFontSizes()
    {
        // 字号只能来自 ElTokenKeys.FontSize* 令牌；CreateFont / GetFont 的第一个实参写数字等于绕过令牌，主题换肤时不会跟随。
        var pattern = new Regex(@"\b(?:CreateFont|GetFont)\s*\(\s*\d|new\s+Font\s*\(", RegexOptions.Compiled);
        foreach (var directory in new[] { "src/ElPlus.WinForms/Controls", "src/ElPlus.WinForms/Base", "src/ElPlus.WinForms/Overlay", "src/ElPlus.WinForms/Compat" })
        {
            if (!Directory.Exists(Path.Combine(Root, directory)))
            {
                continue;
            }

            foreach (var file in Directory.GetFiles(Path.Combine(Root, directory), "*.cs"))
            {
                var text = StripComments(File.ReadAllText(file));
                Assert.False(
                    pattern.IsMatch(text),
                    $"{Path.GetFileName(file)} 用数字字面量作为字号或直接 new Font，应改为 theme.Scalar(ElTokenKeys.FontSizeXxx) + theme.GetFont/CreateFont");
            }
        }
    }

    [Fact]
    public void WinFormsOverlays_ShouldUseManagerInsteadOfAdHocForms()
    {
        var pattern = new Regex(@"new\s+Form\s*\(|MessageBox\s*\.\s*Show\s*\(|new\s+Popup", RegexOptions.Compiled);
        foreach (var file in Directory.GetFiles(Path.Combine(Root, "src/ElPlus.WinForms/Controls"), "*.cs"))
        {
            var text = StripComments(File.ReadAllText(file));
            Assert.False(pattern.IsMatch(text), $"{Path.GetFileName(file)} 绕过了 ElWinOverlayManager");
        }

        Assert.True(File.Exists(Path.Combine(Root, "src/ElPlus.WinForms/Overlay/ElWinOverlayManager.cs")));
        Assert.True(File.Exists(Path.Combine(Root, "src/ElPlus.WinForms/Overlay/TooltipForm.cs")));
        Assert.True(File.Exists(Path.Combine(Root, "src/ElPlus.WinForms/Overlay/DropdownForm.cs")));
        Assert.True(File.Exists(Path.Combine(Root, "src/ElPlus.WinForms/Overlay/PopoverForm.cs")));
        Assert.True(File.Exists(Path.Combine(Root, "src/ElPlus.WinForms/Overlay/MessageForm.cs")));
        Assert.True(File.Exists(Path.Combine(Root, "src/ElPlus.WinForms/Overlay/NotificationForm.cs")));
    }

    [Fact]
    public void WinFormsControls_ShouldHaveTestsAndDemoPages()
    {
        // 非控件交付物（模型 / 浮层 / 原生 Dialog / Demo 页面 / 测试文件）仍逐项登记；
        // Controls/El*.cs 改为动态遍历，新增控件漏测试 / 漏 Demo 会被直接拦住。
        var required = new[]
        {
            "src/ElPlus.WinForms/Models/ElExtraModels.cs",
            "src/ElPlus.WinForms/Models/ElPhase8Models.cs",
            "src/ElPlus.WinForms/Overlay/DrawerForm.cs",
            "src/ElPlus.WinForms/Native/ElDialog.cs",
            "src/ElPlus.WinForms.Demo/Pages/OverviewPage.cs",
            "src/ElPlus.WinForms.Demo/Pages/ControlsPage.cs",
            "src/ElPlus.WinForms.Demo/Pages/DisplayPage.cs",
            "src/ElPlus.WinForms.Demo/Pages/FormPage.cs",
            "src/ElPlus.WinForms.Demo/Pages/OverlayPage.cs",
            "src/ElPlus.WinForms.Demo/Pages/DataPage.cs",
            "src/ElPlus.WinForms.Demo/Pages/AdvancedPage.cs",
            "src/ElPlus.WinForms.Demo/Pages/NavigationPage.cs",
            "src/ElPlus.WinForms.Demo/Pages/Phase7Page.cs",
            "src/ElPlus.WinForms.Demo/Pages/Phase8Page.cs",
            "tests/ElPlus.WinForms.Tests/ControlTests.cs",
            "tests/ElPlus.WinForms.Tests/OverlayTests.cs",
            "tests/ElPlus.WinForms.Tests/Phase2ControlTests.cs",
            "tests/ElPlus.WinForms.Tests/Phase3ControlTests.cs",
            "tests/ElPlus.WinForms.Tests/Phase4ControlTests.cs",
            "tests/ElPlus.WinForms.Tests/Phase5ControlTests.cs",
            "tests/ElPlus.WinForms.Tests/Phase6ControlTests.cs",
            "tests/ElPlus.WinForms.Tests/Phase7ControlTests.cs",
            "tests/ElPlus.WinForms.Tests/Phase8ControlTests.cs",
        };
        foreach (var relative in required)
        {
            Assert.True(File.Exists(Path.Combine(Root, relative)), $"缺少 WinForms 交付文件 {relative}");
        }

        var testsDir = Path.Combine(Root, "tests/ElPlus.WinForms.Tests");
        var demoDir = Path.Combine(Root, "src/ElPlus.WinForms.Demo");
        // 排除守卫自身，避免守卫文件中的字符串「自证」控件已被测试引用。
        var testsCorpus = string.Join("\n", Directory.GetFiles(testsDir, "*.cs")
            .Where(f => !string.Equals(Path.GetFileName(f), "StandardsGuardTests.cs", StringComparison.OrdinalIgnoreCase))
            .Select(File.ReadAllText));
        var demoCorpus = string.Join("\n", Directory.GetFiles(demoDir, "*.cs", SearchOption.AllDirectories).Select(File.ReadAllText));

        var controlFiles = Directory.GetFiles(Path.Combine(Root, "src/ElPlus.WinForms/Controls"), "El*.cs")
            .OrderBy(f => f, StringComparer.Ordinal)
            .Select(f => (FileName: Path.GetFileName(f), Source: File.ReadAllText(f)))
            .ToArray();
        var violations = FindControlDeliverableViolations(controlFiles, testsCorpus, demoCorpus);
        Assert.True(
            violations.Count == 0,
            "WinForms 控件必须成套交付（测试引用 + Demo 引用；聚合文件需登记 AggregateControlFiles 并注明理由）：\n" + string.Join("\n", violations));
    }

    [Fact]
    public void WinFormsDeliveryGuard_ShouldCatchInjectedViolations()
    {
        var missing = FindControlDeliverableViolations(
            new[] { ("ElFakeNewControl.cs", "public sealed class ElFakeNewControl : ElControlBase { }") },
            testsCorpus: "new ElButton()",
            demoCorpus: "new ElButton()");
        Assert.Equal(2, missing.Count);
        Assert.Contains(missing, m => m.IndexOf("测试", StringComparison.Ordinal) >= 0);
        Assert.Contains(missing, m => m.IndexOf("Demo", StringComparison.Ordinal) >= 0);

        var notAControl = FindControlDeliverableViolations(
            new[] { ("ElNoPublicClass.cs", "internal sealed class ElNoPublicClass { }") },
            testsCorpus: "ElNoPublicClass",
            demoCorpus: "ElNoPublicClass");
        Assert.Single(notAControl);

        var aggregate = FindControlDeliverableViolations(
            new[] { ("ElChat.cs", "public class ElChatList { }") },
            testsCorpus: string.Empty,
            demoCorpus: string.Empty);
        Assert.Empty(aggregate);

        var partial = FindControlDeliverableViolations(
            new[]
            {
                ("ElFakeNewControl.cs", "public partial class ElFakeNewControl : ElControlBase { }"),
                ("ElFakeNewControl.Interaction.cs", "public partial class ElFakeNewControl { }"),
            },
            testsCorpus: "new ElFakeNewControl()",
            demoCorpus: "new ElFakeNewControl()");
        Assert.Empty(partial);

        var orphanPartial = FindControlDeliverableViolations(
            new[] { ("ElFakeNewControl.Interaction.cs", "public partial class ElFakeNewControl { }") },
            testsCorpus: "new ElFakeNewControl()",
            demoCorpus: "new ElFakeNewControl()");
        Assert.Single(orphanPartial);
    }

    private static List<string> FindControlDeliverableViolations(
        IEnumerable<(string FileName, string Source)> files,
        string testsCorpus,
        string demoCorpus)
    {
        var violations = new List<string>();
        var fileList = files.ToList();
        var mainStems = new HashSet<string>(
            fileList.Select(f => Path.GetFileNameWithoutExtension(f.FileName)),
            StringComparer.Ordinal);
        foreach (var (fileName, source) in fileList)
        {
            if (AggregateControlFiles.ContainsKey(fileName))
            {
                continue;
            }

            var stem = Path.GetFileNameWithoutExtension(fileName);
            var classes = Regex.Matches(source, @"public\s+(?:(?:sealed|abstract|static|partial)\s+)*class\s+(El\w+)")
                .Cast<Match>()
                .Select(m => m.Groups[1].Value)
                .ToList();
            if (stem.Contains('.') &&
                classes.Count == 1 &&
                stem.StartsWith(classes[0] + ".", StringComparison.Ordinal) &&
                mainStems.Contains(classes[0]))
            {
                // partial 拆分文件（如 ElSelect.Interaction.cs）随主类交付，由同名主文件统一校验测试 / Demo。
                continue;
            }

            if (!classes.Contains(stem, StringComparer.Ordinal))
            {
                violations.Add($"{fileName} 缺少与文件名同名的公开控件类 {stem}，或将聚合文件登记到 AggregateControlFiles 并注明理由");
                continue;
            }

            if (!Regex.IsMatch(testsCorpus, $@"\b{Regex.Escape(stem)}\b"))
            {
                violations.Add($"{fileName} 在 tests/ElPlus.WinForms.Tests 中没有引用（缺少测试）");
            }

            if (!Regex.IsMatch(demoCorpus, $@"\b{Regex.Escape(stem)}\b"))
            {
                violations.Add($"{fileName} 在 src/ElPlus.WinForms.Demo 中没有引用（缺少 Demo 示例）");
            }
        }

        return violations;
    }

    private static IReadOnlyList<string> WinFormsHardcodedColorTokens(string source)
    {
        var code = WinFormsAllowedSemanticColor.Replace(StripComments(source), string.Empty);
        return WinFormsForbiddenColor.Matches(code).Cast<Match>().Select(m => m.Value.Trim()).ToArray();
    }

    private static string StripComments(string source, bool keepStrings = false)
    {
        // 逐字符扫描：跳过字符串 / 字符字面量（字符串中的 //、/* 不是注释）与注释本身。
        var sb = new System.Text.StringBuilder(source.Length);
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
                i++;
                while (i < source.Length)
                {
                    if (source[i] == '\\')
                    {
                        i += 2;
                        continue;
                    }

                    if (source[i] == '\'' || source[i] == '\n')
                    {
                        if (source[i] == '\'')
                        {
                            i++;
                        }

                        break;
                    }

                    i++;
                }

                continue;
            }

            if (c == '"' || (c is '@' or '$' && i + 1 < source.Length &&
                (source[i + 1] == '"' || (source[i + 1] is '@' or '$' && i + 2 < source.Length && source[i + 2] == '"'))))
            {
                var literalStart = i;
                var verbatim = false;
                while (i < source.Length && (source[i] is '@' or '$'))
                {
                    if (source[i] == '@')
                    {
                        verbatim = true;
                    }

                    i++;
                }

                if (i < source.Length && source[i] == '"')
                {
                    i++;
                    while (i < source.Length)
                    {
                        if (verbatim)
                        {
                            if (source[i] == '"')
                            {
                                if (i + 1 < source.Length && source[i + 1] == '"')
                                {
                                    i += 2;
                                    continue;
                                }

                                i++;
                                break;
                            }

                            i++;
                            continue;
                        }

                        if (source[i] == '\\')
                        {
                            i += 2;
                            continue;
                        }

                        if (source[i] == '"' || source[i] == '\n')
                        {
                            if (source[i] == '"')
                            {
                                i++;
                            }

                            break;
                        }

                        i++;
                    }
                }

                if (keepStrings)
                {
                    sb.Append(source, literalStart, i - literalStart);
                }
                else
                {
                    sb.Append(' ');
                }

                continue;
            }

            sb.Append(c);
            i++;
        }

        return sb.ToString();
    }

    private static string FindRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "ElPlus.sln")))
        {
            dir = dir.Parent;
        }

        return dir?.FullName ?? throw new InvalidOperationException("无法定位仓库根目录。");
    }
}
