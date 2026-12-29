using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace ElPlus.Mcp;

/// <summary>JSON-RPC / MCP 响应与参数解析辅助。</summary>
internal static class McpJson
{
    private static readonly JsonSerializerOptions CompactOptions = new()
    {
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        WriteIndented = false,
    };

    private static readonly JsonSerializerOptions PrettyOptions = new()
    {
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        WriteIndented = true,
    };

    /// <summary>序列化 JsonNode（单行 JSON 用于 stdio 传输；pretty 用于工具返回正文）。</summary>
    public static string Serialize(JsonNode node, bool pretty = false) =>
        node.ToJsonString(pretty ? PrettyOptions : CompactOptions);

    /// <summary>构造 JSON-RPC 成功响应。</summary>
    public static JsonObject Success(JsonNode? id, JsonNode result) => new()
    {
        ["jsonrpc"] = "2.0",
        ["id"] = id?.DeepClone(),
        ["result"] = result,
    };

    /// <summary>构造 JSON-RPC 错误响应。</summary>
    public static JsonObject Error(JsonNode? id, int code, string message) => new()
    {
        ["jsonrpc"] = "2.0",
        ["id"] = id?.DeepClone(),
        ["error"] = new JsonObject
        {
            ["code"] = code,
            ["message"] = message,
        },
    };

    /// <summary>构造 MCP tools/call 的文本成功结果。</summary>
    public static JsonObject TextResult(JsonObject payload) => new()
    {
        ["content"] = new JsonArray
        {
            new JsonObject
            {
                ["type"] = "text",
                ["text"] = Serialize(payload, pretty: true),
            },
        },
    };

    /// <summary>构造 MCP tools/call 的文本错误结果。</summary>
    public static JsonObject ErrorResult(string message) => new()
    {
        ["content"] = new JsonArray
        {
            new JsonObject
            {
                ["type"] = "text",
                ["text"] = message,
            },
        },
        ["isError"] = true,
    };

    /// <summary>读取可选字符串参数。</summary>
    public static string? OptionalString(JsonObject? arguments, string name)
    {
        if (arguments is null || !arguments.TryGetPropertyValue(name, out var node) || node is null)
        {
            return null;
        }

        if (node is JsonValue value && value.TryGetValue<string>(out var text))
        {
            return text;
        }

        throw new McpToolException($"参数 {name} 必须是字符串。");
    }

    /// <summary>读取必填字符串参数。</summary>
    public static string RequiredString(JsonObject? arguments, string name)
    {
        var value = OptionalString(arguments, name);
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new McpToolException($"缺少必填参数: {name}");
        }

        return value.Trim();
    }

    /// <summary>读取可选整数参数并夹紧到 [min, max]。</summary>
    public static int OptionalInt(JsonObject? arguments, string name, int defaultValue, int min, int max)
    {
        if (arguments is null || !arguments.TryGetPropertyValue(name, out var node) || node is null)
        {
            return defaultValue;
        }

        if (node is JsonValue value)
        {
            if (value.TryGetValue<int>(out var intValue))
            {
                return Math.Clamp(intValue, min, max);
            }

            if (value.TryGetValue<double>(out var doubleValue) && !double.IsNaN(doubleValue))
            {
                return Math.Clamp((int)Math.Round(doubleValue, MidpointRounding.AwayFromZero), min, max);
            }
        }

        throw new McpToolException($"参数 {name} 必须是整数。");
    }
}
