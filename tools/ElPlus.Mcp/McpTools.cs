using System.Text.Json.Nodes;

namespace ElPlus.Mcp;

/// <summary>MCP 工具定义与执行器：search_components / get_component / get_demo_page / list_themes / list_tokens / search_docs / read_doc / list_screenshots / get_screenshot。</summary>
internal sealed class McpTools
{
    private static readonly HashSet<string> KnownTools = new(StringComparer.Ordinal)
    {
        "search_components",
        "get_component",
        "get_demo_page",
        "list_themes",
        "list_tokens",
        "search_docs",
        "read_doc",
        "list_screenshots",
        "get_screenshot",
    };

    private readonly RepositoryContext _context;

    /// <summary>使用指定仓库上下文创建工具执行器。</summary>
    public McpTools(RepositoryContext context)
    {
        _context = context;
    }

    /// <summary>返回 tools/list 的 tools 数组（含中文描述与 JSON Schema）。</summary>
    public static JsonArray BuildToolSchemas()
    {
        var tools = new JsonArray
        {
            Tool(
                "search_components",
                "搜索 ElPlus WPF / WinForms 控件 API 目录（匹配类名、摘要、成员说明与 Demo 页）。返回控件名、框架、摘要与 Demo 页入口；随后可用 get_component 查看成员详情。",
                new JsonObject
                {
                    ["query"] = PropString("搜索关键词，例如 Approval、Button、流式；留空时按名称返回前 limit 项。"),
                    ["framework"] = PropFramework("all"),
                    ["limit"] = PropInt("最多返回条数（1–100），默认 20。", 20, 1, 100),
                }),
            Tool(
                "get_component",
                "获取指定控件的完整中文 API 目录：类摘要、公共成员（属性 / 事件 / 方法）与 Demo 页入口；可指定 wpf / winforms / all。",
                new JsonObject
                {
                    ["name"] = PropString("控件类名，例如 ElApprovalCard 或 ApprovalCard（省略 El 前缀会自动补全）。"),
                    ["framework"] = PropFramework("all"),
                },
                "name"),
            Tool(
                "get_demo_page",
                "读取 Demo 页面源码（WPF .xaml / .xaml.cs 或 WinForms .cs），按导航 key 定位（例如 components、ai-m4、ai4）。需要仓库根目录。",
                new JsonObject
                {
                    ["key"] = PropString("Demo 页面导航 key，例如 components / ai-m4 / ai4。"),
                    ["framework"] = PropFramework("all"),
                },
                "key"),
            Tool(
                "list_themes",
                "列出 ElPlus 内置主题（13 套）：名称、浅 / 深模式、描述、语义色与标量覆盖。",
                new JsonObject()),
            Tool(
                "list_tokens",
                "列出设计令牌：核心标量 / 间距 / 字体键（ElTokenKeys）及 Light 默认值、语义颜色令牌（light / dark 十六进制，含 WPF 引用的 ElBrush* / ElColor* 键），以及仓库源码可读时的 WPF 组件令牌（ElComponentTokens.cs）。",
                new JsonObject
                {
                    ["keyword"] = PropString("可选过滤关键词（匹配键名、默认值或颜色值）。"),
                    ["kind"] = PropEnum("令牌类别：all / core / color / component。", "all", "all", "core", "color", "component"),
                }),
            Tool(
                "search_docs",
                "在仓库 README.md / AGENTS.md / CHANGELOG.md / docs/*.md 中搜索关键词，返回文件、行号与匹配片段。需要仓库根目录。",
                new JsonObject
                {
                    ["query"] = PropString("搜索关键词；多个词用空格分隔时要求同一行同时包含。"),
                    ["limit"] = PropInt("最多返回条数（1–100），默认 20。", 20, 1, 100),
                },
                "query"),
            Tool(
                "read_doc",
                "读取仓库 Markdown 文档（仅 README.md / AGENTS.md / CHANGELOG.md / docs/*.md）。拒绝绝对路径、目录穿越与其他文件。",
                new JsonObject
                {
                    ["path"] = PropString("相对仓库根的文档路径，例如 docs/STANDARDS.md。"),
                    ["maxChars"] = PropInt("最大返回字符数（1000–100000），默认 24000；超出会截断并标记 truncated。", 24000, 1000, 100000),
                },
                "path"),
            Tool(
                "list_screenshots",
                "列出视觉基线截图（artifacts/shots 的 WPF 与 artifacts/winforms-shots 的 WinForms PNG），可按文件名关键词与框架过滤。需要仓库根目录。",
                new JsonObject
                {
                    ["query"] = PropString("可选文件名关键词，例如 ai-m4 / dark。"),
                    ["framework"] = PropFramework("all"),
                }),
            Tool(
                "get_screenshot",
                "读取一张基线截图的 PNG 内容（按完整文件名、唯一前缀或关键词匹配），以 MCP image 内容返回，便于视觉核对。需要仓库根目录。",
                new JsonObject
                {
                    ["name"] = PropString("截图文件名、唯一前缀或关键词，例如 129-ai-m4-light.png。"),
                    ["framework"] = PropFramework("all"),
                },
                "name"),
        };
        return tools;
    }

    /// <summary>执行指定工具并返回 MCP tools/call 结果对象。</summary>
    public JsonObject Call(string name, JsonObject arguments)
    {
        if (!KnownTools.Contains(name))
        {
            throw new McpProtocolException(-32602, $"未知工具: {name}");
        }

        try
        {
            return name switch
            {
                "search_components" => ToolSearchComponents(arguments),
                "get_component" => ToolGetComponent(arguments),
                "get_demo_page" => ToolGetDemoPage(arguments),
                "list_themes" => ToolListThemes(),
                "list_tokens" => ToolListTokens(arguments),
                "search_docs" => ToolSearchDocs(arguments),
                "read_doc" => ToolReadDoc(arguments),
                "list_screenshots" => ToolListScreenshots(arguments),
                "get_screenshot" => ToolGetScreenshot(arguments),
                _ => throw new McpProtocolException(-32602, $"未知工具: {name}"),
            };
        }
        catch (McpToolException ex)
        {
            return McpJson.ErrorResult(ex.Message);
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"[elplus-mcp] 工具 {name} 执行失败: {ex}");
            return McpJson.ErrorResult($"工具 {name} 执行失败: {ex.Message}");
        }
    }

    private JsonObject ToolSearchComponents(JsonObject arguments)
    {
        var query = McpJson.OptionalString(arguments, "query");
        var framework = CatalogIndex.NormalizeFramework(McpJson.OptionalString(arguments, "framework"));
        var limit = McpJson.OptionalInt(arguments, "limit", 20, 1, 100);
        var result = CatalogIndex.Search(query, framework, limit);
        var items = new JsonArray();
        foreach (var component in result.Items)
        {
            items.Add(new JsonObject
            {
                ["framework"] = component.Framework,
                ["name"] = component.Name,
                ["summary"] = component.Summary,
                ["demoPages"] = DemoPagesNode(component.DemoPages),
            });
        }

        return McpJson.TextResult(new JsonObject
        {
            ["query"] = query?.Trim() ?? string.Empty,
            ["framework"] = framework,
            ["limit"] = limit,
            ["count"] = items.Count,
            ["totalMatched"] = result.TotalMatched,
            ["items"] = items,
        });
    }

    private JsonObject ToolGetComponent(JsonObject arguments)
    {
        var name = McpJson.RequiredString(arguments, "name");
        var framework = CatalogIndex.NormalizeFramework(McpJson.OptionalString(arguments, "framework"));
        var components = CatalogIndex.Get(name, framework);
        var nodes = new JsonArray();
        foreach (var component in components)
        {
            nodes.Add(ComponentNode(component));
        }

        return McpJson.TextResult(new JsonObject
        {
            ["name"] = name,
            ["framework"] = framework,
            ["count"] = nodes.Count,
            ["components"] = nodes,
        });
    }

    private JsonObject ToolGetDemoPage(JsonObject arguments)
    {
        var key = McpJson.RequiredString(arguments, "key");
        var framework = CatalogIndex.NormalizeFramework(McpJson.OptionalString(arguments, "framework"));
        return McpJson.TextResult(DemoPageService.Get(_context, key, framework));
    }

    private static JsonObject ToolListThemes()
    {
        var themes = TokenCatalog.BuildThemes();
        return McpJson.TextResult(new JsonObject
        {
            ["count"] = themes.Count,
            ["themes"] = themes,
        });
    }

    private JsonObject ToolListTokens(JsonObject arguments)
    {
        var keyword = McpJson.OptionalString(arguments, "keyword");
        var kind = McpJson.OptionalString(arguments, "kind");
        return McpJson.TextResult(TokenCatalog.BuildTokens(_context, keyword, kind));
    }

    private JsonObject ToolSearchDocs(JsonObject arguments)
    {
        var query = McpJson.RequiredString(arguments, "query");
        var limit = McpJson.OptionalInt(arguments, "limit", 20, 1, 100);
        return McpJson.TextResult(DocsService.Search(_context, query, limit));
    }

    private JsonObject ToolReadDoc(JsonObject arguments)
    {
        var path = McpJson.RequiredString(arguments, "path");
        var maxChars = McpJson.OptionalInt(arguments, "maxChars", 24000, 1000, 100000);
        return McpJson.TextResult(DocsService.Read(_context, path, maxChars));
    }

    private JsonObject ToolListScreenshots(JsonObject arguments)
    {
        var query = McpJson.OptionalString(arguments, "query");
        var framework = CatalogIndex.NormalizeFramework(McpJson.OptionalString(arguments, "framework"));
        return McpJson.TextResult(ScreenshotService.List(_context, query, framework));
    }

    private JsonObject ToolGetScreenshot(JsonObject arguments)
    {
        var name = McpJson.RequiredString(arguments, "name");
        var framework = CatalogIndex.NormalizeFramework(McpJson.OptionalString(arguments, "framework"));
        var (entry, bytes) = ScreenshotService.Get(_context, name, framework);
        var content = new JsonArray
        {
            new JsonObject
            {
                ["type"] = "image",
                ["data"] = Convert.ToBase64String(bytes),
                ["mimeType"] = "image/png",
            },
            new JsonObject
            {
                ["type"] = "text",
                ["text"] = $"ElPlus 基线截图 {entry.Framework}/{entry.Name}（{bytes.Length} 字节，{entry.RelativePath}）",
            },
        };
        return new JsonObject { ["content"] = content };
    }

    internal static JsonObject ComponentNode(CatalogComponent component)
    {
        var members = new JsonArray();
        foreach (var member in component.Members)
        {
            members.Add(new JsonObject
            {
                ["name"] = member.Name,
                ["kind"] = member.Kind,
                ["description"] = member.Description,
            });
        }

        return new JsonObject
        {
            ["framework"] = component.Framework,
            ["name"] = component.Name,
            ["summary"] = component.Summary,
            ["members"] = members,
            ["demoPages"] = DemoPagesNode(component.DemoPages),
        };
    }

    internal static JsonArray DemoPagesNode(IReadOnlyList<CatalogDemoPage> pages)
    {
        var nodes = new JsonArray();
        foreach (var page in pages)
        {
            nodes.Add(new JsonObject
            {
                ["key"] = page.Key,
                ["title"] = page.Title,
            });
        }

        return nodes;
    }

    private static JsonObject Tool(string name, string description, JsonObject properties, params string[] required)
    {
        var schema = new JsonObject
        {
            ["type"] = "object",
            ["properties"] = properties,
        };
        if (required.Length > 0)
        {
            var requiredNode = new JsonArray();
            foreach (var item in required)
            {
                requiredNode.Add(item);
            }

            schema["required"] = requiredNode;
        }

        return new JsonObject
        {
            ["name"] = name,
            ["description"] = description,
            ["inputSchema"] = schema,
        };
    }

    private static JsonObject PropString(string description) => new()
    {
        ["type"] = "string",
        ["description"] = description,
    };

    private static JsonObject PropInt(string description, int defaultValue, int minimum, int maximum) => new()
    {
        ["type"] = "integer",
        ["description"] = description,
        ["default"] = defaultValue,
        ["minimum"] = minimum,
        ["maximum"] = maximum,
    };

    private static JsonObject PropFramework(string defaultValue) =>
        PropEnum("目标框架：all（默认）/ wpf / winforms。", defaultValue, "all", "wpf", "winforms");

    private static JsonObject PropEnum(string description, string defaultValue, params string[] values)
    {
        var enumNode = new JsonArray();
        foreach (var value in values)
        {
            enumNode.Add(value);
        }

        return new JsonObject
        {
            ["type"] = "string",
            ["description"] = description,
            ["default"] = defaultValue,
            ["enum"] = enumNode,
        };
    }
}
