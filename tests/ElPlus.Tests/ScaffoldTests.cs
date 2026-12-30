using System.Diagnostics;
using System.IO;
using System.Text.RegularExpressions;
using ElPlus.Scaffold;

namespace ElPlus.Tests;

public class ScaffoldTests
{
    [Fact]
    public void Generate_ShouldCreateThreeFiles_AndMergeFoundation()
    {
        var root = CreateTempRepo();
        try
        {
            var result = ElScaffold.Generate(new ElScaffoldRequest("ElTag", ElScaffoldBase.ContentControl, root));

            Assert.True(File.Exists(result.ControlPath));
            Assert.True(File.Exists(result.StylePath));
            Assert.True(File.Exists(result.TestPath));
            Assert.True(result.FoundationUpdated);

            var control = File.ReadAllText(result.ControlPath);
            Assert.Contains("public class ElTag : ContentControl", control);
            Assert.Contains("ElSizeScope.AddOwner(typeof(ElTag))", control);
            Assert.Contains("public const string PartRoot = \"PART_Root\";", control);
            Assert.Contains("public const string PartContent = \"PART_Content\";", control);

            var style = File.ReadAllText(result.StylePath);
            Assert.Contains("<Style TargetType=\"{x:Type el:ElTag}\">", style);
            Assert.Contains("<ControlTemplate TargetType=\"{x:Type el:ElTag}\">", style);
            Assert.Contains("x:Name=\"PART_Root\"", style);
            Assert.Contains("x:Name=\"PART_Content\"", style);
            Assert.DoesNotContain("x:Key=", style, StringComparison.Ordinal);
            Assert.DoesNotMatch(new Regex("\\b(?:FontSize|CornerRadius|Padding|Margin|BorderThickness|FontWeight)\\s*=\\s*\"\\s*[0-9]"), style);

            var test = File.ReadAllText(result.TestPath);
            Assert.Contains("public class ElTagTests", test);
            Assert.Contains("ElSizeScope.SetSize(panel, ElSize.Small)", test);

            var foundation = File.ReadAllText(result.FoundationPath);
            Assert.Single(Regex.Matches(foundation, "Themes/Controls/ElTag\\.xaml").Cast<Match>());
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Theory]
    [InlineData(ElScaffoldBase.Control, "Control", "PartRoot", "PART_Root")]
    [InlineData(ElScaffoldBase.ContentControl, "ContentControl", "PartContent", "PART_Content")]
    [InlineData(ElScaffoldBase.Button, "Button", "PartContent", "PART_Content")]
    [InlineData(ElScaffoldBase.ToggleButton, "ToggleButton", "PartContent", "PART_Content")]
    [InlineData(ElScaffoldBase.ItemsControl, "ItemsControl", "PartItems", "PART_Items")]
    public void Generate_ShouldSupportEveryBaseType(ElScaffoldBase baseType, string expectedBase, string expectedConstant, string expectedPart)
    {
        var root = CreateTempRepo();
        try
        {
            var result = ElScaffold.Generate(new ElScaffoldRequest("ElSample", baseType, root));
            var control = File.ReadAllText(result.ControlPath);
            var style = File.ReadAllText(result.StylePath);

            Assert.Contains($"public class ElSample : {expectedBase}", control);
            Assert.Contains($"public const string {expectedConstant} = \"{expectedPart}\";", control);
            Assert.Contains($"x:Name=\"{expectedPart}\"", style);
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public void Generate_ShouldRefuseExistingFiles_UnlessForced_AndBeIdempotentOnFoundation()
    {
        var root = CreateTempRepo();
        try
        {
            var first = ElScaffold.Generate(new ElScaffoldRequest("ElTag", ElScaffoldBase.ContentControl, root));
            Assert.True(first.FoundationUpdated);

            var existing = Assert.Throws<InvalidOperationException>(
                () => ElScaffold.Generate(new ElScaffoldRequest("ElTag", ElScaffoldBase.ContentControl, root)));
            Assert.Contains("--force", existing.Message);

            var forced = ElScaffold.Generate(new ElScaffoldRequest("ElTag", ElScaffoldBase.ContentControl, root, Force: true));
            Assert.False(forced.FoundationUpdated);
            var foundation = File.ReadAllText(first.FoundationPath);
            Assert.Single(Regex.Matches(foundation, "Themes/Controls/ElTag\\.xaml").Cast<Match>());
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Theory]
    [InlineData("Button")]
    [InlineData("El")]
    [InlineData("Elbutton")]
    [InlineData("El按钮")]
    public void Generate_ShouldRejectInvalidNames(string name)
    {
        var root = CreateTempRepo();
        try
        {
            Assert.Throws<ArgumentException>(
                () => ElScaffold.Generate(new ElScaffoldRequest(name, ElScaffoldBase.Control, root)));
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Theory]
    [InlineData("1")]
    [InlineData("999")]
    [InlineData("-1")]
    public void Cli_ShouldRejectNumericOrUndefinedBaseArgument(string baseValue)
    {
        var exe = Path.Combine(AppContext.BaseDirectory, "ElPlus.Scaffold.exe");
        Assert.True(File.Exists(exe), $"找不到脚手架可执行文件：{exe}");
        var root = CreateTempRepo();
        try
        {
            var startInfo = new ProcessStartInfo(exe, $"ElSample --base {baseValue} --root \"{root}\"")
            {
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
            };
            using var process = Process.Start(startInfo)!;
            var stderr = process.StandardError.ReadToEnd();
            _ = process.StandardOutput.ReadToEnd();
            Assert.True(process.WaitForExit(10000), "脚手架进程超时未退出。");
            Assert.Equal(2, process.ExitCode);
            Assert.Contains("--base", stderr);
            Assert.Empty(Directory.GetFiles(Path.Combine(root, "src", "ElPlus.Wpf", "Controls")));
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public void ResolveRoot_ShouldThrow_WhenNotARepository()
    {
        Assert.Throws<InvalidOperationException>(() => ElScaffold.ResolveRoot(Path.GetTempPath()));
    }

    private static string CreateTempRepo()
    {
        var root = Path.Combine(Path.GetTempPath(), "ElPlusScaffoldTests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Path.Combine(root, "src", "ElPlus.Wpf", "Controls"));
        Directory.CreateDirectory(Path.Combine(root, "src", "ElPlus.Wpf", "Themes", "Controls"));
        Directory.CreateDirectory(Path.Combine(root, "tests", "ElPlus.Tests"));
        File.WriteAllText(Path.Combine(root, "ElPlus.sln"), "");
        File.WriteAllText(
            Path.Combine(root, "src", "ElPlus.Wpf", "Themes", "Foundation.xaml"),
            """
            <ResourceDictionary xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                                xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">
                <ResourceDictionary.MergedDictionaries>
                    <ResourceDictionary Source="/ElPlus.Wpf;component/Themes/Primitives.xaml" />
                </ResourceDictionary.MergedDictionaries>
            </ResourceDictionary>
            """);
        return root;
    }
}
