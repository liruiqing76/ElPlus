using System.IO;
using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace ElPlus.Tests;

/// <summary>Demo 交付守卫：每个非文档页都有 XAML 用法卡片、客户端示例齐全、ApiGen 索引与截图步骤同步。</summary>
public class DemoDeliveryTests
{
    private static readonly string Root = FindRoot();
    private static readonly XNamespace Presentation = "http://schemas.microsoft.com/winfx/2006/xaml/presentation";
    private static readonly XNamespace El = "https://elplus.dev/wpf";

    [Fact]
    public void AllWpfDemoPages_ExceptDocs_ShouldContainXamlSnippetCard()
    {
        var pagesDir = Path.Combine(Root, "src", "ElPlus.Demo", "Pages");
        var missing = new List<string>();
        foreach (var path in Directory.GetFiles(pagesDir, "*.xaml").OrderBy(p => p, StringComparer.Ordinal))
        {
            var name = Path.GetFileNameWithoutExtension(path);
            if (name == "DocsPage")
            {
                continue;
            }

            var doc = XDocument.Load(path);
            var hasSnippet = doc.Descendants(Presentation + "TextBlock")
                .Any(t => (t.Attribute("Text")?.Value ?? string.Empty).StartsWith("XAML", StringComparison.Ordinal));
            if (!hasSnippet)
            {
                missing.Add(name);
            }
        }

        Assert.True(missing.Count == 0, "以下 Demo 页面缺少 XAML 用法卡片：" + string.Join("、", missing));
    }

    [Fact]
    public void ClientPage_ShouldDemonstrateToolBarStatusBarAndSidePanel()
    {
        var path = Path.Combine(Root, "src", "ElPlus.Demo", "Pages", "ClientPage.xaml");
        var doc = XDocument.Load(path);
        Assert.NotEmpty(doc.Descendants(El + "ElToolBar"));
        Assert.NotEmpty(doc.Descendants(El + "ElStatusBar"));
        Assert.NotEmpty(doc.Descendants(El + "ElSidePanel"));
        var sidePanel = doc.Descendants(El + "ElSidePanel").First();
        Assert.Equal("True", sidePanel.Attribute("Closable")?.Value);
    }

    [Fact]
    public void ApiCatalog_ShouldMapClientControlsToClientDemoPage()
    {
        var path = Path.Combine(Root, "src", "ElPlus.Demo", "Generated", "ElApiCatalog.g.cs");
        var text = File.ReadAllText(path);
        foreach (var name in new[] { "ElToolBar", "ElStatusBar", "ElSidePanel" })
        {
            var start = text.IndexOf($"new(\"{name}\"", StringComparison.Ordinal);
            Assert.True(start >= 0, $"ApiGen 目录中未找到 {name} 条目。");
            var next = text.IndexOf("\n        new(\"El", start + 10, StringComparison.Ordinal);
            var block = next < 0 ? text[start..] : text[start..next];
            Assert.Contains("new(\"client\"", block);
        }
    }

    [Fact]
    public void MainWindowBranding_ShouldReflectCurrentReleaseAndAvoidColorLiterals()
    {
        var path = Path.Combine(Root, "src", "ElPlus.Demo", "MainWindow.xaml");
        var text = File.ReadAllText(path);
        Assert.DoesNotContain("地基", text);
        Assert.DoesNotContain("ElPlus 1.0.0", text);
        Assert.DoesNotContain("M6 · 交付与稳定化", text);
        Assert.Contains("v1.4.0 · 全端组件库", text);
        Assert.Contains("118 控件 · 13 主题 · 8 语言", text);
        Assert.Contains("293 图标", text);
        Assert.Contains("ElPlus 1.4.0", text);

        var doc = XDocument.Load(path);
        var icon = doc.Descendants(El + "ElIcon").First();
        Assert.Equal("{DynamicResource ElBrushWhite}", icon.Attribute("Foreground")?.Value);
    }

    [Fact]
    public void WinFormsScreenshotRunner_ShouldIncludeClientLightAndDarkSteps()
    {
        var path = Path.Combine(Root, "src", "ElPlus.WinForms.Demo", "ScreenshotRunner.cs");
        var text = File.ReadAllText(path);
        Assert.Contains("(\"wf-35-client-light.png\", \"client\", \"Light\")", text);
        Assert.Contains("(\"wf-36-client-dark.png\", \"client\", \"Dark\")", text);
    }

    [Fact]
    public void FourEndDemoWindows_ShouldShareUnified1180x800Size()
    {
        var wpf = File.ReadAllText(Path.Combine(Root, "src", "ElPlus.Demo", "MainWindow.xaml"));
        Assert.Contains("Width=\"1180\" Height=\"800\"", wpf);

        var winForms = File.ReadAllText(Path.Combine(Root, "src", "ElPlus.WinForms.Demo", "MainForm.cs"));
        Assert.Contains("Width = 1180;", winForms);
        Assert.Contains("Height = 800;", winForms);

        var qtCpp = File.ReadAllText(Path.Combine(Root, "src", "ElPlus.QtCpp", "demo", "main.cpp"));
        Assert.Contains("window.resize(1180, 800);", qtCpp);
        Assert.DoesNotContain("1380, 880", qtCpp);

        var elqt = File.ReadAllText(Path.Combine(Root, "src", "ElPlus.Qt", "elqt", "demo", "app.py"));
        Assert.Contains("self.resize(1180, 800)", elqt);
        Assert.Contains("window.resize(1180, 800)", elqt);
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
}
