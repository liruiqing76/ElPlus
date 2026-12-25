using System.IO;
using System.Text;
using System.Text.RegularExpressions;

namespace ElPlus.Scaffold;

/// <summary>脚手架生成的控件可选择的基类。</summary>
public enum ElScaffoldBase
{
    /// <summary>继承 <c>Control</c>：纯自绘 / 状态控件，模板自带根容器。</summary>
    Control,

    /// <summary>继承 <c>ContentControl</c>：有单一内容的容器型控件。</summary>
    ContentControl,

    /// <summary>继承 <c>Button</c>：按钮类控件（可点击、有命令）。</summary>
    Button,

    /// <summary>继承 <c>ToggleButton</c>：可切换选中态的按钮类控件。</summary>
    ToggleButton,

    /// <summary>继承 <c>ItemsControl</c>：列表 / 集合类控件。</summary>
    ItemsControl,
}

/// <summary>生成控件骨架的请求。</summary>
/// <param name="Name">控件名，必须形如 <c>ElXxx</c>（El + 大写字母开头）。</param>
/// <param name="BaseType">控件基类，默认 <see cref="ElScaffoldBase.Control"/>。</param>
/// <param name="Root">仓库根目录（包含 <c>ElPlus.sln</c>）；为空时从当前目录向上查找。</param>
/// <param name="Force">目标文件已存在时是否覆盖，默认 false。</param>
public sealed record ElScaffoldRequest(
    string Name,
    ElScaffoldBase BaseType = ElScaffoldBase.Control,
    string? Root = null,
    bool Force = false);

/// <summary>生成结果：各交付文件的绝对路径。</summary>
/// <param name="ControlPath">控件类文件路径。</param>
/// <param name="StylePath">默认样式字典路径。</param>
/// <param name="TestPath">单元测试文件路径。</param>
/// <param name="FoundationPath">Foundation.xaml 路径。</param>
/// <param name="FoundationUpdated">是否修改了 Foundation.xaml（已合并过则不改动，返回 false）。</param>
public sealed record ElScaffoldResult(
    string ControlPath,
    string StylePath,
    string TestPath,
    string FoundationPath,
    bool FoundationUpdated);

/// <summary>
/// 控件脚手架：一条命令生成「控件类 + 默认样式字典 + 单元测试」三件套，并把样式字典注册进
/// <c>Themes/Foundation.xaml</c>。生成物满足 <c>docs/STANDARDS.md</c> 的硬约束：
/// 令牌全 DynamicResource、样式无 x:Key、Size 三档走 <see cref="ElSizeScope"/>。
/// </summary>
public static class ElScaffold
{
    private static readonly UTF8Encoding Utf8NoBom = new(encoderShouldEmitUTF8Identifier: false);
    private static readonly Regex NamePattern = new("^El[A-Z][A-Za-z0-9]*$", RegexOptions.Compiled);

    /// <summary>执行脚手架生成。</summary>
    /// <param name="request">生成请求。</param>
    /// <returns>生成结果（已实际写入磁盘）。</returns>
    /// <exception cref="ArgumentException">控件名不合法。</exception>
    /// <exception cref="InvalidOperationException">找不到仓库根目录 / 缺少目标结构 / 目标文件已存在且未指定 Force。</exception>
    public static ElScaffoldResult Generate(ElScaffoldRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        var name = request.Name;
        if (!NamePattern.IsMatch(name))
        {
            throw new ArgumentException(
                $"控件名 '{name}' 不合法：必须以 El 开头、后接大写字母，仅含字母和数字（如 ElButton）。",
                nameof(request));
        }

        var root = ResolveRoot(request.Root);
        var controlsDir = Path.Combine(root, "src", "ElPlus.Wpf", "Controls");
        var stylesDir = Path.Combine(root, "src", "ElPlus.Wpf", "Themes", "Controls");
        var testsDir = Path.Combine(root, "tests", "ElPlus.Tests");
        var foundationPath = Path.Combine(root, "src", "ElPlus.Wpf", "Themes", "Foundation.xaml");

        if (!Directory.Exists(controlsDir) || !Directory.Exists(stylesDir) || !Directory.Exists(testsDir) || !File.Exists(foundationPath))
        {
            throw new InvalidOperationException(
                $"根目录 '{root}' 看起来不是 ElPlus 仓库（缺少 src/ElPlus.Wpf/Controls、Themes/Controls、tests/ElPlus.Tests 或 Themes/Foundation.xaml）。");
        }

        var controlPath = Path.Combine(controlsDir, name + ".cs");
        var stylePath = Path.Combine(stylesDir, name + ".xaml");
        var testPath = Path.Combine(testsDir, name + "Tests.cs");

        if (!request.Force)
        {
            var existing = new[] { controlPath, stylePath, testPath }.Where(File.Exists).Select(p => Path.GetRelativePath(root, p)).ToArray();
            if (existing.Length > 0)
            {
                throw new InvalidOperationException(
                    $"以下文件已存在：{string.Join("、", existing)}。确认要覆盖请加 --force。");
            }
        }

        File.WriteAllText(controlPath, BuildControlSource(name, request.BaseType), Utf8NoBom);
        File.WriteAllText(stylePath, BuildStyleSource(name, request.BaseType), Utf8NoBom);
        File.WriteAllText(testPath, BuildTestSource(name), Utf8NoBom);

        var foundationUpdated = MergeFoundation(foundationPath, name);

        return new ElScaffoldResult(controlPath, stylePath, testPath, foundationPath, foundationUpdated);
    }

    /// <summary>解析仓库根目录：显式传入优先，否则从当前目录逐级向上找 ElPlus.sln。</summary>
    public static string ResolveRoot(string? root)
    {
        if (!string.IsNullOrWhiteSpace(root))
        {
            var full = Path.GetFullPath(root);
            if (!File.Exists(Path.Combine(full, "ElPlus.sln")))
            {
                throw new InvalidOperationException($"指定的根目录 '{full}' 下找不到 ElPlus.sln。");
            }

            return full;
        }

        var dir = new DirectoryInfo(Directory.GetCurrentDirectory());
        while (dir is not null)
        {
            if (File.Exists(Path.Combine(dir.FullName, "ElPlus.sln")))
            {
                return dir.FullName;
            }

            dir = dir.Parent;
        }

        throw new InvalidOperationException("从当前目录向上找不到 ElPlus.sln，请用 --root <仓库根目录> 指定。");
    }

    private static string BuildControlSource(string name, ElScaffoldBase baseType)
    {
        var hasContent = baseType is ElScaffoldBase.ContentControl or ElScaffoldBase.Button or ElScaffoldBase.ToggleButton;
        var hasItems = baseType is ElScaffoldBase.ItemsControl;

        var sb = new StringBuilder();
        sb.Append("using System.Windows;\n");
        sb.Append("using System.Windows.Controls;\n\n");
        sb.Append("namespace ElPlus;\n\n");
        sb.Append("/// <summary>\n");
        sb.Append($"/// {name} 控件骨架（由 tools/ElPlus.Scaffold 生成）：请在此补充控件语义、依赖属性与中文 XML 文档。\n");
        sb.Append("/// </summary>\n");
        sb.Append("[TemplatePart(Name = PartRoot, Type = typeof(Border))]\n");
        if (hasContent)
        {
            sb.Append("[TemplatePart(Name = PartContent, Type = typeof(ContentPresenter))]\n");
        }
        else if (hasItems)
        {
            sb.Append("[TemplatePart(Name = PartItems, Type = typeof(ItemsPresenter))]\n");
        }

        sb.Append($"public class {name} : {baseType}\n");
        sb.Append("{\n");
        sb.Append("    /// <summary>模板根元素部件名。</summary>\n");
        sb.Append("    public const string PartRoot = \"PART_Root\";\n");

        if (hasContent)
        {
            sb.Append('\n');
            sb.Append("    /// <summary>模板内容承载部件名。</summary>\n");
            sb.Append("    public const string PartContent = \"PART_Content\";\n");
        }
        else if (hasItems)
        {
            sb.Append('\n');
            sb.Append("    /// <summary>模板集合承载部件名。</summary>\n");
            sb.Append("    public const string PartItems = \"PART_Items\";\n");
        }

        sb.Append('\n');
        sb.Append($"    static {name}()\n");
        sb.Append("    {\n");
        sb.Append($"        DefaultStyleKeyProperty.OverrideMetadata(typeof({name}), new FrameworkPropertyMetadata(typeof({name})));\n");
        sb.Append("    }\n");
        sb.Append('\n');
        sb.Append("    /// <summary>控件尺寸；null 表示继承 <see cref=\"ElSizeScope\"/> 作用域，默认 null。</summary>\n");
        sb.Append($"    public static readonly DependencyProperty SizeProperty = ElSizeScope.AddOwner(typeof({name}));\n");
        sb.Append('\n');
        sb.Append("    /// <summary>\n");
        sb.Append("    /// 控件尺寸，对应 Element Plus 的 size；未设置（null）时继承 <see cref=\"ElSizeScope\"/> 作用域，\n");
        sb.Append("    /// 最终回退到 <see cref=\"ElSize.Default\"/>（全局默认见 <see cref=\"ElConfig.DefaultSize\"/>）。\n");
        sb.Append("    /// </summary>\n");
        sb.Append("    public ElSize? Size\n");
        sb.Append("    {\n");
        sb.Append("        get => ElSizeScope.GetSize(this);\n");
        sb.Append("        set => ElSizeScope.SetSize(this, value);\n");
        sb.Append("    }\n");
        sb.Append("}\n");
        return sb.ToString();
    }

    private static string BuildStyleSource(string name, ElScaffoldBase baseType)
    {
        var templateBody = baseType switch
        {
            ElScaffoldBase.Button or ElScaffoldBase.ToggleButton => string.Join('\n',
                "                    <Border x:Name=\"PART_Root\"",
                "                            Background=\"{TemplateBinding Background}\"",
                "                            BorderBrush=\"{TemplateBinding BorderBrush}\"",
                "                            BorderThickness=\"{TemplateBinding BorderThickness}\"",
                "                            Padding=\"{TemplateBinding Padding}\">",
                "                        <ContentPresenter x:Name=\"PART_Content\"",
                "                                          HorizontalAlignment=\"Center\"",
                "                                          VerticalAlignment=\"Center\"",
                "                                          TextElement.Foreground=\"{TemplateBinding Foreground}\" />",
                "                    </Border>"),
            ElScaffoldBase.ContentControl => string.Join('\n',
                "                    <Border x:Name=\"PART_Root\">",
                "                        <ContentPresenter x:Name=\"PART_Content\" />",
                "                    </Border>"),
            ElScaffoldBase.ItemsControl => string.Join('\n',
                "                    <Border x:Name=\"PART_Root\">",
                "                        <ItemsPresenter x:Name=\"PART_Items\" />",
                "                    </Border>"),
            _ => "                    <Border x:Name=\"PART_Root\" />",
        };

        var sb = new StringBuilder();
        sb.Append("<ResourceDictionary xmlns=\"http://schemas.microsoft.com/winfx/2006/xaml/presentation\"\n");
        sb.Append("                    xmlns:x=\"http://schemas.microsoft.com/winfx/2006/xaml\"\n");
        sb.Append("                    xmlns:el=\"clr-namespace:ElPlus\">\n\n");
        sb.Append("    <!--\n");
        sb.Append($"        {name} 的默认样式（由 tools/ElPlus.Scaffold 生成）。\n");
        sb.Append($"        约束：TargetType 固定为 el:{name} 且不带 x:Key；颜色 / 尺寸 / 圆角一律引用令牌（DynamicResource），\n");
        sb.Append("        Size 三档用 <Trigger Property=\"Size\" Value=\"Small|Large\"> 映射到同后缀组件令牌。\n");
        sb.Append("    -->\n\n");
        sb.Append($"    <Style TargetType=\"{{x:Type el:{name}}}\">\n");
        sb.Append("        <Setter Property=\"SnapsToDevicePixels\" Value=\"True\" />\n");
        sb.Append("        <Setter Property=\"UseLayoutRounding\" Value=\"True\" />\n");
        sb.Append("        <Setter Property=\"FocusVisualStyle\" Value=\"{DynamicResource ElFocusVisual}\" />\n");
        sb.Append("        <Setter Property=\"Template\">\n");
        sb.Append("            <Setter.Value>\n");
        sb.Append($"                <ControlTemplate TargetType=\"{{x:Type el:{name}}}\">\n");
        sb.Append(templateBody).Append('\n');
        sb.Append("                </ControlTemplate>\n");
        sb.Append("            </Setter.Value>\n");
        sb.Append("        </Setter>\n");
        sb.Append("    </Style>\n\n");
        sb.Append("</ResourceDictionary>\n");
        return sb.ToString();
    }

    private static string BuildTestSource(string name) =>
        $$"""
        using System.Windows;
        using System.Windows.Controls;

        namespace ElPlus.Tests;

        public class {{name}}Tests
        {
            [Fact]
            public void Defaults_ShouldBeExpected()
            {
                Wpf.Run(() =>
                {
                    var control = new {{name}}();
                    Assert.Null(control.Size);
                    Assert.Equal(ElSize.Default, ElSizeScope.GetEffectiveSize(control));
                });
            }

            [Fact]
            public void Template_ShouldLoad_AndExposeRootPart()
            {
                Wpf.EnsureTheme();
                Wpf.Run(() =>
                {
                    var control = new {{name}}();
                    var window = new Window
                    {
                        Content = control,
                        Width = 120,
                        Height = 80,
                        WindowStyle = WindowStyle.None,
                        ShowInTaskbar = false,
                        ShowActivated = false,
                        Left = -3000,
                        Top = -3000,
                        WindowStartupLocation = WindowStartupLocation.Manual,
                    };
                    window.Show();
                    Wpf.DoEvents();
                    try
                    {
                        Assert.NotNull(control.Template);
                        Assert.IsType<Border>(control.Template!.FindName({{name}}.PartRoot, control));
                    }
                    finally
                    {
                        window.Close();
                        Wpf.DoEvents();
                    }
                });
            }

            [Fact]
            public void Size_InheritsFromScope_LocalOverrideWins_AndClearRestores()
            {
                Wpf.Run(() =>
                {
                    var panel = new StackPanel();
                    var control = new {{name}}();
                    panel.Children.Add(control);
                    try
                    {
                        ElSizeScope.SetSize(panel, ElSize.Small);
                        Assert.Equal(ElSize.Small, control.Size);

                        control.Size = ElSize.Large;
                        Assert.Equal(ElSize.Large, ElSizeScope.GetEffectiveSize(control));

                        control.Size = null;
                        Assert.Equal(ElSize.Small, ElSizeScope.GetEffectiveSize(control));

                        ElSizeScope.ClearSize(panel);
                        Assert.Null(control.Size);
                    }
                    finally
                    {
                        ElSizeScope.ClearSize(panel);
                        control.Size = null;
                    }
                });
            }
        }
        """;

    private static bool MergeFoundation(string foundationPath, string name)
    {
        var text = File.ReadAllText(foundationPath);
        var marker = $"Themes/Controls/{name}.xaml";
        if (text.Contains(marker, StringComparison.Ordinal))
        {
            return false;
        }

        const string closing = "</ResourceDictionary.MergedDictionaries>";
        var closingIndex = text.IndexOf(closing, StringComparison.Ordinal);
        if (closingIndex < 0)
        {
            throw new InvalidOperationException("Foundation.xaml 中找不到 </ResourceDictionary.MergedDictionaries>，无法注册控件样式字典。");
        }

        var newline = text.Contains("\r\n", StringComparison.Ordinal) ? "\r\n" : "\n";
        var lineStart = text.LastIndexOf('\n', closingIndex) + 1;
        var entry = $"        <ResourceDictionary Source=\"/ElPlus.Wpf;component/{marker}\" />{newline}";
        text = text.Insert(lineStart, entry);
        File.WriteAllText(foundationPath, text, Utf8NoBom);
        return true;
    }
}
