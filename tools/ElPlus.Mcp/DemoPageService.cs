using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace ElPlus.Mcp;

/// <summary>Demo 页面源码读取：按导航 key 解析 MainWindow / MainForm 的页面映射并返回对应源码文件。</summary>
internal static class DemoPageService
{
    private const int MaxCharsPerFile = 20000;

    private static readonly Regex WpfCaseRegex = new(
        "case\\s+\"(?<key>[^\"]+)\"\\s*:\\s*(?:\\r?\\n\\s*)?page\\s*=\\s*(?:_[A-Za-z0-9]+\\s*=\\s*)?new\\s+(?<page>[A-Za-z_][A-Za-z0-9_]*)\\s*\\(\\s*\\)",
        RegexOptions.Compiled);

    private static readonly Regex WinFormsSwitchRegex = new(
        "\"(?<key>[^\"]+)\"\\s*=>\\s*new\\s+(?<page>[A-Za-z_][A-Za-z0-9_]*)\\s*\\(\\s*\\)",
        RegexOptions.Compiled);

    /// <summary>读取 Demo 页面源码。</summary>
    public static JsonObject Get(RepositoryContext context, string key, string? framework)
    {
        var normalizedKey = (key ?? string.Empty).Trim();
        if (normalizedKey.Length == 0)
        {
            throw new McpToolException("缺少必填参数: key");
        }

        var fw = CatalogIndex.NormalizeFramework(framework);
        var root = context.RequireRoot();
        var matches = new JsonArray();
        if (fw is "all" or "wpf")
        {
            TryAddMatch(context, root, "wpf", normalizedKey, matches);
        }

        if (fw is "all" or "winforms")
        {
            TryAddMatch(context, root, "winforms", normalizedKey, matches);
        }

        if (matches.Count == 0)
        {
            var known = new List<string>();
            if (fw is "all" or "wpf")
            {
                known.AddRange(ReadKeys(root, "src/ElPlus.Demo/MainWindow.xaml.cs", WpfCaseRegex).Select(k => $"{k}[wpf]"));
            }

            if (fw is "all" or "winforms")
            {
                known.AddRange(ReadKeys(root, "src/ElPlus.WinForms.Demo/MainForm.cs", WinFormsSwitchRegex).Select(k => $"{k}[winforms]"));
            }

            var hint = known.Count > 0 ? $" 可用 key 示例：{string.Join("、", known.Take(24))}" : string.Empty;
            throw new McpToolException($"未找到 Demo 页 key: {normalizedKey}（framework={fw}）。{hint}");
        }

        return new JsonObject
        {
            ["key"] = normalizedKey,
            ["count"] = matches.Count,
            ["matches"] = matches,
        };
    }

    private static void TryAddMatch(RepositoryContext context, string root, string framework, string key, JsonArray matches)
    {
        var isWpf = framework == "wpf";
        var navRelative = isWpf ? "src/ElPlus.Demo/MainWindow.xaml.cs" : "src/ElPlus.WinForms.Demo/MainForm.cs";
        var navFull = Path.Combine(root, navRelative.Replace('/', Path.DirectorySeparatorChar));
        if (!File.Exists(navFull))
        {
            return;
        }

        var source = File.ReadAllText(navFull);
        var regex = isWpf ? WpfCaseRegex : WinFormsSwitchRegex;
        var entry = regex.Matches(source)
            .Cast<Match>()
            .FirstOrDefault(m => m.Groups["key"].Value == key);
        var pageClass = entry?.Groups["page"].Value;
        if (pageClass is null && key == "overview")
        {
            // 两端导航的默认分支均落到 OverviewPage，源码里没有显式 overview case。
            pageClass = "OverviewPage";
        }

        if (pageClass is null)
        {
            return;
        }
        var files = new List<string>();
        if (isWpf)
        {
            files.Add($"src/ElPlus.Demo/Pages/{pageClass}.xaml");
            files.Add($"src/ElPlus.Demo/Pages/{pageClass}.xaml.cs");
        }
        else
        {
            files.Add($"src/ElPlus.WinForms.Demo/Pages/{pageClass}.cs");
        }

        var fileNodes = new JsonArray();
        foreach (var relative in files)
        {
            var full = context.ResolveUnder(relative, "src");
            if (!File.Exists(full))
            {
                continue;
            }

            var text = File.ReadAllText(full);
            var truncated = text.Length > MaxCharsPerFile;
            fileNodes.Add(new JsonObject
            {
                ["path"] = relative,
                ["length"] = text.Length,
                ["truncated"] = truncated,
                ["content"] = truncated ? text[..MaxCharsPerFile] : text,
            });
        }

        var titles = CatalogIndex.All
            .Where(c => c.Framework == framework)
            .SelectMany(c => c.DemoPages)
            .Where(p => p.Key == key)
            .Select(p => p.Title)
            .Distinct(StringComparer.Ordinal)
            .OrderBy(t => t, StringComparer.Ordinal);
        var titlesNode = new JsonArray();
        foreach (var title in titles)
        {
            titlesNode.Add(title);
        }

        matches.Add(new JsonObject
        {
            ["framework"] = framework,
            ["pageClass"] = pageClass,
            ["demoTitles"] = titlesNode,
            ["files"] = fileNodes,
        });
    }

    private static IReadOnlyList<string> ReadKeys(string root, string navRelative, Regex regex)
    {
        var full = Path.Combine(root, navRelative.Replace('/', Path.DirectorySeparatorChar));
        if (!File.Exists(full))
        {
            return Array.Empty<string>();
        }

        var keys = regex.Matches(File.ReadAllText(full))
            .Cast<Match>()
            .Select(m => m.Groups["key"].Value)
            .Distinct(StringComparer.Ordinal)
            .ToList();
        if (!keys.Contains("overview", StringComparer.Ordinal))
        {
            keys.Insert(0, "overview");
        }

        return keys;
    }
}
