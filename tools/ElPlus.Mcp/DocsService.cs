using System.Text.Json.Nodes;

namespace ElPlus.Mcp;

/// <summary>仓库 Markdown 文档的检索与受控读取（只读，限制在白名单文档路径）。</summary>
internal static class DocsService
{
    /// <summary>按关键词搜索仓库文档。</summary>
    public static JsonObject Search(RepositoryContext context, string query, int limit)
    {
        if (string.IsNullOrWhiteSpace(query))
        {
            throw new McpToolException("query 不能为空。");
        }

        var tokens = query.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var results = new JsonArray();
        var truncated = false;
        foreach (var (relativePath, fullPath) in context.ListMarkdownDocs())
        {
            string[] lines;
            try
            {
                lines = File.ReadAllLines(fullPath);
            }
            catch (IOException)
            {
                continue;
            }

            for (var i = 0; i < lines.Length; i++)
            {
                var line = lines[i];
                if (!tokens.All(t => line.Contains(t, StringComparison.OrdinalIgnoreCase)))
                {
                    continue;
                }

                if (results.Count >= limit)
                {
                    truncated = true;
                    break;
                }

                results.Add(new JsonObject
                {
                    ["path"] = relativePath,
                    ["line"] = i + 1,
                    ["text"] = Truncate(line.Trim(), 260),
                });
            }

            if (truncated)
            {
                break;
            }
        }

        return new JsonObject
        {
            ["query"] = query.Trim(),
            ["count"] = results.Count,
            ["truncated"] = truncated,
            ["results"] = results,
        };
    }

    /// <summary>读取单篇白名单文档（超过 maxChars 截断并标记）。</summary>
    public static JsonObject Read(RepositoryContext context, string relativePath, int maxChars)
    {
        var root = context.RequireRoot();
        var fullPath = context.ResolveDocPath(relativePath);
        var text = File.ReadAllText(fullPath);
        var normalizedPath = Path.GetRelativePath(root, fullPath).Replace('\\', '/');
        var truncated = text.Length > maxChars;
        return new JsonObject
        {
            ["path"] = normalizedPath,
            ["length"] = text.Length,
            ["truncated"] = truncated,
            ["maxChars"] = maxChars,
            ["content"] = truncated ? text[..maxChars] : text,
        };
    }

    private static string Truncate(string value, int maxLength) =>
        value.Length <= maxLength ? value : value[..maxLength] + "…";
}
