using System.Text.Json.Nodes;

namespace ElPlus.Mcp;

/// <summary>基线截图条目。</summary>
internal sealed record ScreenshotEntry(string Framework, string Name, string RelativePath, long SizeBytes);

/// <summary>基线截图枚举与读取（仅限 artifacts/shots 与 artifacts/winforms-shots 下的 PNG）。</summary>
internal static class ScreenshotService
{
    /// <summary>列出基线截图。</summary>
    public static JsonObject List(RepositoryContext context, string? query, string? framework)
    {
        var fw = CatalogIndex.NormalizeFramework(framework);
        var filter = (query ?? string.Empty).Trim();
        var entries = Enumerate(context, fw)
            .Where(e => filter.Length == 0 || e.Name.Contains(filter, StringComparison.OrdinalIgnoreCase))
            .ToList();
        var items = new JsonArray();
        foreach (var entry in entries)
        {
            items.Add(new JsonObject
            {
                ["framework"] = entry.Framework,
                ["name"] = entry.Name,
                ["path"] = entry.RelativePath,
                ["sizeBytes"] = entry.SizeBytes,
            });
        }

        return new JsonObject
        {
            ["query"] = filter,
            ["framework"] = fw,
            ["count"] = entries.Count,
            ["items"] = items,
        };
    }

    /// <summary>解析并读取一张截图（支持精确文件名、唯一前缀或唯一关键词）。</summary>
    public static (ScreenshotEntry Entry, byte[] Bytes) Get(RepositoryContext context, string name, string? framework)
    {
        var requested = (name ?? string.Empty).Trim();
        if (requested.Length == 0)
        {
            throw new McpToolException("缺少必填参数: name");
        }

        var fw = CatalogIndex.NormalizeFramework(framework);
        var entries = Enumerate(context, fw);
        var matches = entries.Where(e => e.Name.Equals(requested, StringComparison.OrdinalIgnoreCase)).ToList();
        if (matches.Count == 0)
        {
            matches = entries.Where(e => e.Name.StartsWith(requested, StringComparison.OrdinalIgnoreCase)).ToList();
        }

        if (matches.Count == 0)
        {
            matches = entries.Where(e => e.Name.Contains(requested, StringComparison.OrdinalIgnoreCase)).ToList();
        }

        if (matches.Count == 0)
        {
            throw new McpToolException($"未找到基线截图: {requested}（framework={fw}）。可先调用 list_screenshots 查看可用名称。");
        }

        if (matches.Count > 1)
        {
            var candidates = string.Join("、", matches.Take(12).Select(m => $"{m.Name}[{m.Framework}]"));
            throw new McpToolException($"截图名 {requested} 匹配到多张：{candidates}。请提供完整文件名或更精确的前缀。");
        }

        var entry = matches[0];
        var fullPath = context.ResolveUnder(entry.RelativePath, "artifacts");
        if (!File.Exists(fullPath))
        {
            throw new McpToolException($"截图文件不存在: {entry.RelativePath}");
        }

        return (entry, File.ReadAllBytes(fullPath));
    }

    private static List<ScreenshotEntry> Enumerate(RepositoryContext context, string framework)
    {
        var root = context.RequireRoot();
        var results = new List<ScreenshotEntry>();
        if (framework is "all" or "wpf")
        {
            AddDirectory(root, "wpf", "artifacts/shots", results);
        }

        if (framework is "all" or "winforms")
        {
            AddDirectory(root, "winforms", "artifacts/winforms-shots", results);
        }

        return results
            .OrderBy(e => e.Framework == "wpf" ? 0 : 1)
            .ThenBy(e => e.Name, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    private static void AddDirectory(string root, string framework, string relativeDirectory, List<ScreenshotEntry> results)
    {
        var directory = Path.Combine(root, relativeDirectory.Replace('/', Path.DirectorySeparatorChar));
        if (!Directory.Exists(directory))
        {
            return;
        }

        foreach (var file in Directory.GetFiles(directory, "*.png").OrderBy(Path.GetFileName, StringComparer.OrdinalIgnoreCase))
        {
            var info = new FileInfo(file);
            results.Add(new ScreenshotEntry(
                framework,
                info.Name,
                $"{relativeDirectory}/{info.Name}",
                info.Length));
        }
    }
}
