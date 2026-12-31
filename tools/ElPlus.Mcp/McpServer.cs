using System.Text.Json;
using System.Text.Json.Nodes;

namespace ElPlus.Mcp;

/// <summary>
/// 极简 MCP（Model Context Protocol）/ JSON-RPC 2.0 stdio 服务端：
/// 支持 initialize、ping、tools/list、tools/call、resources/list、resources/read、prompts/list，
/// stdout 只输出单行 JSON-RPC 消息，诊断信息走 stderr。
/// </summary>
internal sealed class McpServer
{
    private const string DefaultProtocolVersion = "2024-11-05";
    private static readonly HashSet<string> SupportedProtocolVersions = new(StringComparer.Ordinal)
    {
        "2024-11-05",
        "2025-03-26",
        "2025-06-18",
    };

    private readonly RepositoryContext _context;
    private readonly McpTools _tools;

    /// <summary>使用指定仓库上下文创建服务端。</summary>
    public McpServer(RepositoryContext context)
    {
        _context = context;
        _tools = new McpTools(context);
    }

    /// <summary>服务端版本（取自程序集版本，去掉修订号）。</summary>
    public static string ServerVersion { get; } =
        typeof(McpServer).Assembly.GetName().Version is { } v && v.Build >= 0
            ? $"{v.Major}.{v.Minor}.{v.Build}"
            : "1.0.0";

    /// <summary>处理单行 JSON-RPC 请求；通知返回 null，其余返回单行 JSON 响应。永不向 stdout 写日志。</summary>
    public string? HandleLine(string? line)
    {
        if (string.IsNullOrWhiteSpace(line))
        {
            return null;
        }

        JsonNode? parsed;
        try
        {
            parsed = JsonNode.Parse(line);
        }
        catch (JsonException)
        {
            return McpJson.Serialize(McpJson.Error(null, -32700, "Parse error"));
        }

        if (parsed is not JsonObject request)
        {
            return McpJson.Serialize(McpJson.Error(null, -32600, "Invalid Request"));
        }

        var hasId = request.TryGetPropertyValue("id", out var idNode);
        var id = hasId ? idNode?.DeepClone() : null;
        if (!TryReadString(request, "jsonrpc", out var version) || version != "2.0"
            || !TryReadString(request, "method", out var method) || string.IsNullOrEmpty(method))
        {
            return hasId
                ? McpJson.Serialize(McpJson.Error(id, -32600, "Invalid Request"))
                : McpJson.Serialize(McpJson.Error(null, -32600, "Invalid Request"));
        }

        if (!hasId)
        {
            // JSON-RPC 通知（notifications/initialized 等）不返回响应。
            return null;
        }

        JsonObject? parameters = null;
        if (request.TryGetPropertyValue("params", out var paramsNode) && paramsNode is not null)
        {
            if (paramsNode is not JsonObject paramsObject)
            {
                return McpJson.Serialize(McpJson.Error(id, -32602, "Invalid params: 必须是对象"));
            }

            parameters = paramsObject;
        }

        try
        {
            var result = Dispatch(method, parameters);
            return McpJson.Serialize(McpJson.Success(id, result));
        }
        catch (McpProtocolException ex)
        {
            return McpJson.Serialize(McpJson.Error(id, ex.Code, ex.Message));
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"[elplus-mcp] 处理 {method} 时发生内部错误: {ex}");
            return McpJson.Serialize(McpJson.Error(id, -32603, $"Internal error: {ex.Message}"));
        }
    }

    /// <summary>从输入流逐行读取 JSON-RPC 消息并写出响应，直到 EOF 或取消。</summary>
    public void Run(TextReader input, TextWriter output, CancellationToken cancellationToken = default)
    {
        string? line;
        while (!cancellationToken.IsCancellationRequested && (line = input.ReadLine()) is not null)
        {
            var response = HandleLine(line);
            if (response is not null)
            {
                output.WriteLine(response);
                output.Flush();
            }
        }
    }

    private JsonObject Dispatch(string method, JsonObject? parameters)
    {
        switch (method)
        {
            case "initialize":
                return BuildInitialize(parameters);
            case "ping":
                return new JsonObject();
            case "tools/list":
                return new JsonObject
                {
                    ["tools"] = McpTools.BuildToolSchemas(),
                };
            case "tools/call":
                return HandleToolsCall(parameters);
            case "resources/list":
                return new JsonObject
                {
                    ["resources"] = BuildResourcesList(),
                };
            case "resources/read":
                return HandleResourcesRead(parameters);
            case "prompts/list":
                return new JsonObject
                {
                    ["prompts"] = new JsonArray(),
                };
            default:
                throw new McpProtocolException(-32601, $"Method not found: {method}");
        }
    }

    private static JsonObject BuildInitialize(JsonObject? parameters)
    {
        var requested = parameters is not null && TryReadString(parameters, "protocolVersion", out var value)
            ? value
            : null;
        var protocol = requested is not null && SupportedProtocolVersions.Contains(requested)
            ? requested
            : DefaultProtocolVersion;
        return new JsonObject
        {
            ["protocolVersion"] = protocol,
            ["capabilities"] = new JsonObject
            {
                ["tools"] = new JsonObject
                {
                    ["listChanged"] = false,
                },
                ["resources"] = new JsonObject
                {
                    ["subscribe"] = false,
                    ["listChanged"] = false,
                },
            },
            ["serverInfo"] = new JsonObject
            {
                ["name"] = "elplus-mcp",
                ["version"] = ServerVersion,
            },
            ["instructions"] = "ElPlus 是 Element Plus 风格的 .NET 组件库（ElPlus.Core / ElPlus.Wpf / ElPlus.WinForms）。先调用 search_components 查找控件，再用 get_component 查看中文 API 成员与 Demo 页；可配合 list_tokens、list_themes、search_docs、read_doc、get_demo_page、list_screenshots、get_screenshot 获取设计令牌、规范文档、Demo 源码与视觉基线。所有工具只读。",
        };
    }

    private JsonObject HandleToolsCall(JsonObject? parameters)
    {
        if (parameters is null || !TryReadString(parameters, "name", out var name) || string.IsNullOrWhiteSpace(name))
        {
            throw new McpProtocolException(-32602, "Invalid params: 缺少工具名称 name");
        }

        var arguments = new JsonObject();
        if (parameters.TryGetPropertyValue("arguments", out var argsNode) && argsNode is not null)
        {
            if (argsNode is not JsonObject argsObject)
            {
                throw new McpProtocolException(-32602, "Invalid params: arguments 必须是对象");
            }

            arguments = argsObject;
        }

        return _tools.Call(name, arguments);
    }

    private JsonObject HandleResourcesRead(JsonObject? parameters)
    {
        if (parameters is null || !TryReadString(parameters, "uri", out var uri) || string.IsNullOrWhiteSpace(uri))
        {
            throw new McpProtocolException(-32602, "Invalid params: 缺少资源 uri");
        }

        try
        {
            return ReadResource(uri);
        }
        catch (McpToolException ex)
        {
            throw new McpProtocolException(-32602, ex.Message);
        }
    }

    private JsonArray BuildResourcesList()
    {
        var resources = new JsonArray
        {
            Resource("elplus://catalog/wpf", "ElPlus WPF 控件 API 目录", "application/json", "ApiGen 生成的 WPF 控件目录：类摘要、公共成员与 Demo 页索引。"),
            Resource("elplus://catalog/winforms", "ElPlus WinForms 控件 API 目录", "application/json", "ApiGen 生成的 WinForms 控件目录：类摘要、公共成员与 Demo 页索引。"),
            Resource("elplus://themes", "ElPlus 内置主题", "application/json", "13 套内置主题及其语义色、描述与标量覆盖。"),
            Resource("elplus://tokens", "ElPlus 设计令牌", "application/json", "核心令牌键、语义颜色令牌与组件令牌默认值。"),
        };
        if (_context.HasRoot)
        {
            foreach (var (relativePath, _) in _context.ListMarkdownDocs())
            {
                if (relativePath.StartsWith("docs/", StringComparison.OrdinalIgnoreCase))
                {
                    var fileName = relativePath["docs/".Length..];
                    resources.Add(Resource(
                        $"elplus://docs/{fileName}",
                        fileName,
                        "text/markdown",
                        $"仓库文档 {relativePath}。"));
                }
                else
                {
                    resources.Add(Resource(
                        $"elplus://repo/{relativePath}",
                        relativePath,
                        "text/markdown",
                        $"仓库根文档 {relativePath}。"));
                }
            }
        }

        return resources;
    }

    private JsonObject ReadResource(string uri)
    {
        switch (uri)
        {
            case "elplus://catalog/wpf":
                return ResourceContents(uri, "application/json", McpJson.Serialize(BuildCatalogResource("wpf")));
            case "elplus://catalog/winforms":
                return ResourceContents(uri, "application/json", McpJson.Serialize(BuildCatalogResource("winforms")));
            case "elplus://themes":
                return ResourceContents(uri, "application/json", McpJson.Serialize(new JsonObject
                {
                    ["count"] = ElBuiltInThemes.All.Count,
                    ["themes"] = TokenCatalog.BuildThemes(),
                }));
            case "elplus://tokens":
                return ResourceContents(uri, "application/json", McpJson.Serialize(TokenCatalog.BuildTokens(_context, null, "all")));
        }

        if (uri.StartsWith("elplus://docs/", StringComparison.Ordinal))
        {
            var fileName = uri["elplus://docs/".Length..];
            if (fileName.Length == 0 || fileName.Contains('/') || fileName.Contains('\\') || fileName.Contains("..", StringComparison.Ordinal))
            {
                throw new McpToolException($"非法文档资源: {uri}");
            }

            var payload = DocsService.Read(_context, "docs/" + fileName, 1_000_000);
            var text = payload["content"]?.GetValue<string>() ?? string.Empty;
            return ResourceContents(uri, "text/markdown", text);
        }

        if (uri.StartsWith("elplus://repo/", StringComparison.Ordinal))
        {
            var fileName = uri["elplus://repo/".Length..];
            var payload = DocsService.Read(_context, fileName, 1_000_000);
            var text = payload["content"]?.GetValue<string>() ?? string.Empty;
            return ResourceContents(uri, "text/markdown", text);
        }

        throw new McpToolException($"未知资源: {uri}");
    }

    private static JsonObject BuildCatalogResource(string framework)
    {
        var controls = new JsonArray();
        foreach (var component in CatalogIndex.Filter(framework))
        {
            controls.Add(McpTools.ComponentNode(component));
        }

        return new JsonObject
        {
            ["framework"] = framework,
            ["count"] = controls.Count,
            ["controls"] = controls,
        };
    }

    private static JsonObject ResourceContents(string uri, string mimeType, string text) => new()
    {
        ["contents"] = new JsonArray
        {
            new JsonObject
            {
                ["uri"] = uri,
                ["mimeType"] = mimeType,
                ["text"] = text,
            },
        },
    };

    private static JsonObject Resource(string uri, string name, string mimeType, string description) => new()
    {
        ["uri"] = uri,
        ["name"] = name,
        ["mimeType"] = mimeType,
        ["description"] = description,
    };

    private static bool TryReadString(JsonObject obj, string propertyName, out string value)
    {
        value = string.Empty;
        if (!obj.TryGetPropertyValue(propertyName, out var node) || node is not JsonValue jsonValue)
        {
            return false;
        }

        if (jsonValue.TryGetValue<string>(out var text) && text is not null)
        {
            value = text;
            return true;
        }

        return false;
    }
}
