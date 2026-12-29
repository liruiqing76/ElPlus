namespace ElPlus.Mcp;

/// <summary>可预期的工具执行错误（返回 MCP tool result 的 isError=true，而不是协议级错误）。</summary>
internal sealed class McpToolException : Exception
{
    /// <summary>创建工具错误。</summary>
    public McpToolException(string message)
        : base(message)
    {
    }
}

/// <summary>JSON-RPC 协议级错误（映射到 error.code / error.message）。</summary>
internal sealed class McpProtocolException : Exception
{
    /// <summary>创建协议错误并指定 JSON-RPC 错误码。</summary>
    public McpProtocolException(int code, string message)
        : base(message)
    {
        Code = code;
    }

    /// <summary>JSON-RPC 错误码。</summary>
    public int Code { get; }
}

/// <summary>仓库上下文：定位 ElPlus 仓库根目录并提供只读、受限于白名单目录的文件访问。</summary>
internal sealed class RepositoryContext
{
    private RepositoryContext(string? root)
    {
        Root = root;
    }

    /// <summary>仓库根目录（绝对路径）；未检测到时为 null。</summary>
    public string? Root { get; }

    /// <summary>是否已检测到仓库根目录。</summary>
    public bool HasRoot => Root is not null;

    /// <summary>按显式参数 / 环境变量 / 当前目录 / 程序目录依次定位仓库根目录（含 ElPlus.sln）。</summary>
    public static RepositoryContext Detect(string? explicitRoot = null)
    {
        if (!string.IsNullOrWhiteSpace(explicitRoot))
        {
            return new RepositoryContext(Path.GetFullPath(explicitRoot));
        }

        var envRoot = Environment.GetEnvironmentVariable("ELPLUS_REPO_ROOT");
        if (!string.IsNullOrWhiteSpace(envRoot) && Directory.Exists(envRoot))
        {
            var found = FindRoot(envRoot);
            if (found is not null)
            {
                return new RepositoryContext(found);
            }
        }

        foreach (var start in new[] { Directory.GetCurrentDirectory(), AppContext.BaseDirectory })
        {
            var found = FindRoot(start);
            if (found is not null)
            {
                return new RepositoryContext(found);
            }
        }

        return new RepositoryContext(null);
    }

    /// <summary>直接以指定目录作为仓库根目录（测试用，不要求存在 ElPlus.sln）。</summary>
    public static RepositoryContext ForRoot(string? root) =>
        new(string.IsNullOrWhiteSpace(root) ? null : Path.GetFullPath(root));

    /// <summary>要求存在仓库根目录，否则抛出 <see cref="McpToolException"/>。</summary>
    public string RequireRoot() =>
        Root ?? throw new McpToolException("未找到 ElPlus 仓库根目录（缺少 ElPlus.sln）。请在仓库内运行，或使用 --root <目录> / 环境变量 ELPLUS_REPO_ROOT 指定。");

    /// <summary>把仓库内相对路径解析为绝对路径，并限制在指定白名单目录下。</summary>
    public string ResolveUnder(string relativePath, string allowedDirectory)
    {
        var root = RequireRoot();
        var normalized = relativePath.Replace('\\', '/').Trim();
        if (string.IsNullOrEmpty(normalized))
        {
            throw new McpToolException("路径不能为空。");
        }

        if (Path.IsPathRooted(normalized) || normalized.StartsWith('/') || normalized.Contains(':'))
        {
            throw new McpToolException($"不允许绝对路径: {relativePath}");
        }

        var segments = normalized.Split('/', StringSplitOptions.RemoveEmptyEntries);
        if (segments.Any(s => s is "." or ".."))
        {
            throw new McpToolException($"路径不允许包含 . 或 ..: {relativePath}");
        }

        var rootFull = Path.GetFullPath(root);
        var baseDir = Path.GetFullPath(Path.Combine(rootFull, allowedDirectory));
        var full = Path.GetFullPath(Path.Combine(rootFull, string.Join(Path.DirectorySeparatorChar, segments)));
        var prefix = baseDir.TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
        if (!full.StartsWith(prefix, PathComparison()))
        {
            throw new McpToolException($"路径超出允许目录: {relativePath}");
        }

        return full;
    }

    /// <summary>解析 Markdown 文档路径（仅允许 README / AGENTS / CHANGELOG 与 docs/*.md）。</summary>
    public string ResolveDocPath(string relativePath)
    {
        var root = RequireRoot();
        var normalized = relativePath.Replace('\\', '/').Trim();
        if (string.IsNullOrEmpty(normalized))
        {
            throw new McpToolException("path 不能为空。");
        }

        if (Path.IsPathRooted(normalized) || normalized.StartsWith('/') || normalized.Contains(':'))
        {
            throw new McpToolException($"不允许绝对路径: {relativePath}");
        }

        var segments = normalized.Split('/', StringSplitOptions.RemoveEmptyEntries);
        if (segments.Any(s => s is "." or ".."))
        {
            throw new McpToolException($"路径不允许包含 . 或 ..: {relativePath}");
        }

        var isRootDoc = segments.Length == 1 &&
            (segments[0].Equals("README.md", StringComparison.OrdinalIgnoreCase)
             || segments[0].Equals("AGENTS.md", StringComparison.OrdinalIgnoreCase)
             || segments[0].Equals("CHANGELOG.md", StringComparison.OrdinalIgnoreCase));
        var isDocsMarkdown = segments.Length == 2
            && segments[0].Equals("docs", StringComparison.OrdinalIgnoreCase)
            && segments[1].EndsWith(".md", StringComparison.OrdinalIgnoreCase);
        if (!isRootDoc && !isDocsMarkdown)
        {
            throw new McpToolException("只允许读取 README.md / AGENTS.md / CHANGELOG.md 与 docs/*.md。");
        }

        var full = Path.GetFullPath(Path.Combine(root, string.Join(Path.DirectorySeparatorChar, segments)));
        var rootPrefix = Path.GetFullPath(root).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
        if (!full.StartsWith(rootPrefix, PathComparison()))
        {
            throw new McpToolException("路径超出仓库目录。");
        }

        if (!File.Exists(full))
        {
            throw new McpToolException($"文档不存在: {string.Join('/', segments)}");
        }

        return full;
    }

    /// <summary>枚举可搜索的 Markdown 文档（仓库相对路径 + 绝对路径）。</summary>
    public IReadOnlyList<(string RelativePath, string FullPath)> ListMarkdownDocs()
    {
        var root = RequireRoot();
        var docs = new List<(string RelativePath, string FullPath)>();
        foreach (var name in new[] { "README.md", "AGENTS.md", "CHANGELOG.md" })
        {
            var path = Path.Combine(root, name);
            if (File.Exists(path))
            {
                docs.Add((name, path));
            }
        }

        var docsDir = Path.Combine(root, "docs");
        if (Directory.Exists(docsDir))
        {
            foreach (var file in Directory.GetFiles(docsDir, "*.md").OrderBy(Path.GetFileName, StringComparer.OrdinalIgnoreCase))
            {
                docs.Add(($"docs/{Path.GetFileName(file)}", file));
            }
        }

        return docs;
    }

    private static string? FindRoot(string? start)
    {
        if (string.IsNullOrWhiteSpace(start))
        {
            return null;
        }

        var dir = Path.GetFullPath(start);
        while (!string.IsNullOrEmpty(dir))
        {
            if (File.Exists(Path.Combine(dir, "ElPlus.sln")))
            {
                return dir;
            }

            dir = Path.GetDirectoryName(dir);
        }

        return null;
    }

    private static StringComparison PathComparison() =>
        OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
}
