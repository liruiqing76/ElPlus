using WpfApiCatalog = global::ElPlus.Demo.ElApiCatalog;
using WinFormsApiCatalog = global::ElPlus.WinForms.Demo.ElWinApiCatalog;

namespace ElPlus.Mcp;

/// <summary>统一的控件目录 Demo 页条目。</summary>
internal sealed record CatalogDemoPage(string Key, string Title);

/// <summary>统一的控件目录成员条目。</summary>
internal sealed record CatalogMember(string Name, string Kind, string Description);

/// <summary>统一的控件目录条目（framework 为 wpf / winforms）。</summary>
internal sealed record CatalogComponent(
    string Framework,
    string Name,
    string Summary,
    IReadOnlyList<CatalogMember> Members,
    IReadOnlyList<CatalogDemoPage> DemoPages);

/// <summary>控件搜索的返回结果。</summary>
internal sealed record CatalogSearchResult(IReadOnlyList<CatalogComponent> Items, int TotalMatched);

/// <summary>把 ApiGen 生成的 WPF / WinForms 目录合并成统一索引，提供搜索与按名称解析。</summary>
internal static class CatalogIndex
{
    private static readonly Lazy<IReadOnlyList<CatalogComponent>> Components = new(Build, LazyThreadSafetyMode.ExecutionAndPublication);

    /// <summary>全部控件（WPF 在前，WinForms 在后，各自按名称排序）。</summary>
    public static IReadOnlyList<CatalogComponent> All => Components.Value;

    /// <summary>按框架筛选（all / wpf / winforms）。</summary>
    public static IReadOnlyList<CatalogComponent> Filter(string? framework)
    {
        var normalized = NormalizeFramework(framework);
        if (normalized == "all")
        {
            return All;
        }

        return All.Where(c => c.Framework == normalized).ToList();
    }

    /// <summary>归一化 framework 参数；未知值抛出工具错误。</summary>
    public static string NormalizeFramework(string? framework)
    {
        if (string.IsNullOrWhiteSpace(framework) || framework.Trim().Equals("all", StringComparison.OrdinalIgnoreCase))
        {
            return "all";
        }

        var value = framework.Trim().ToLowerInvariant();
        if (value is "wpf" or "winforms")
        {
            return value;
        }

        throw new McpToolException($"未知 framework: {framework}（可选 all / wpf / winforms）");
    }

    /// <summary>按关键词搜索控件目录。</summary>
    public static CatalogSearchResult Search(string? query, string? framework, int limit)
    {
        var pool = Filter(framework);
        var raw = (query ?? string.Empty).Trim();
        var tokens = raw.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var matches = new List<(int Score, CatalogComponent Component)>();
        foreach (var component in pool)
        {
            if (tokens.Length == 0)
            {
                matches.Add((0, component));
                continue;
            }

            var haystack = BuildHaystack(component);
            if (!tokens.All(t => haystack.Contains(t, StringComparison.OrdinalIgnoreCase)))
            {
                continue;
            }

            var score = 0;
            foreach (var token in tokens)
            {
                if (component.Name.Equals(token, StringComparison.OrdinalIgnoreCase)
                    || component.Name.Equals("El" + token, StringComparison.OrdinalIgnoreCase))
                {
                    score += 1000;
                }
                else if (component.Name.StartsWith(token, StringComparison.OrdinalIgnoreCase)
                    || component.Name.StartsWith("El" + token, StringComparison.OrdinalIgnoreCase))
                {
                    score += 100;
                }
                else if (component.Name.Contains(token, StringComparison.OrdinalIgnoreCase))
                {
                    score += 50;
                }

                if (component.Summary.Contains(token, StringComparison.OrdinalIgnoreCase))
                {
                    score += 10;
                }

                if (component.Members.Any(m => m.Name.Contains(token, StringComparison.OrdinalIgnoreCase)
                    || m.Description.Contains(token, StringComparison.OrdinalIgnoreCase)))
                {
                    score += 3;
                }

                if (component.DemoPages.Any(p => p.Key.Contains(token, StringComparison.OrdinalIgnoreCase)
                    || p.Title.Contains(token, StringComparison.OrdinalIgnoreCase)))
                {
                    score += 2;
                }
            }

            matches.Add((score, component));
        }

        var ordered = matches
            .OrderByDescending(m => m.Score)
            .ThenBy(m => m.Component.Framework == "wpf" ? 0 : 1)
            .ThenBy(m => m.Component.Name, StringComparer.OrdinalIgnoreCase)
            .ToList();
        var items = ordered.Take(limit).Select(m => m.Component).ToList();
        return new CatalogSearchResult(items, ordered.Count);
    }

    /// <summary>按控件名解析（支持省略 El 前缀与唯一包含匹配），失败抛出带候选列表的工具错误。</summary>
    public static IReadOnlyList<CatalogComponent> Get(string name, string? framework)
    {
        var requested = (name ?? string.Empty).Trim();
        if (requested.Length == 0)
        {
            throw new McpToolException("缺少必填参数: name");
        }

        var pool = Filter(framework);
        var exact = pool.Where(c => c.Name.Equals(requested, StringComparison.OrdinalIgnoreCase)).ToList();
        if (exact.Count == 0 && !requested.StartsWith("El", StringComparison.OrdinalIgnoreCase))
        {
            exact = pool.Where(c => c.Name.Equals("El" + requested, StringComparison.OrdinalIgnoreCase)).ToList();
        }

        if (exact.Count == 0)
        {
            var probe = requested.StartsWith("El", StringComparison.OrdinalIgnoreCase) ? requested : "El" + requested;
            exact = pool.Where(c => c.Name.Contains(probe, StringComparison.OrdinalIgnoreCase)).ToList();
        }

        if (exact.Count == 0)
        {
            throw new McpToolException($"未找到控件: {requested}（framework={NormalizeFramework(framework)}）。可先调用 search_components 查找名称。");
        }

        var distinct = exact
            .GroupBy(c => (c.Framework, c.Name))
            .Select(g => g.First())
            .OrderBy(c => c.Framework == "wpf" ? 0 : 1)
            .ThenBy(c => c.Name, StringComparer.OrdinalIgnoreCase)
            .ToList();
        if (distinct.Count > 1 && !distinct.Any(c => c.Name.Equals(requested, StringComparison.OrdinalIgnoreCase)
            || c.Name.Equals("El" + requested, StringComparison.OrdinalIgnoreCase)))
        {
            var candidates = string.Join("、", distinct.Take(12).Select(c => $"{c.Name}[{c.Framework}]"));
            throw new McpToolException($"控件名 {requested} 匹配到多个结果：{candidates}。请提供更完整的控件名。");
        }

        return distinct;
    }

    private static IReadOnlyList<CatalogComponent> Build()
    {
        var list = new List<CatalogComponent>();
        list.AddRange(WpfApiCatalog.Controls.Select(c => new CatalogComponent(
            "wpf",
            c.Name,
            c.Summary,
            c.Members.Select(m => new CatalogMember(m.Name, m.Kind, m.Description)).ToList(),
            c.DemoPages.Select(p => new CatalogDemoPage(p.Key, p.Title)).ToList())));
        list.AddRange(WinFormsApiCatalog.Controls.Select(c => new CatalogComponent(
            "winforms",
            c.Name,
            c.Summary,
            c.Members.Select(m => new CatalogMember(m.Name, m.Kind, m.Description)).ToList(),
            c.DemoPages.Select(p => new CatalogDemoPage(p.Key, p.Title)).ToList())));
        return list;
    }

    private static string BuildHaystack(CatalogComponent component)
    {
        var parts = new List<string> { component.Name, component.Summary };
        parts.AddRange(component.Members.Select(m => m.Name + " " + m.Description));
        parts.AddRange(component.DemoPages.Select(p => p.Key + " " + p.Title));
        return string.Join('\n', parts);
    }
}
