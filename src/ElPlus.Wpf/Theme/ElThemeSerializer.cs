using System.Globalization;
using System.IO;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Effects;

namespace ElPlus;

/// <summary>
/// 主题 JSON 序列化：把 <see cref="ElThemeDefinition"/> 导出为可读 JSON，或从 JSON 导入为新的主题定义。
/// <para>
/// 支持全部主题数据：名称 / 说明 / 模式 / 五个语义种子色 / 颜色令牌覆盖 / 分模式颜色覆盖 /
/// 标量与组件令牌覆盖（double、Thickness、CornerRadius、FontFamily、颜色、阴影）/ 样式字典 URI。
/// </para>
/// <para>用法：<c>File.WriteAllText("brand.json", ElThemeSerializer.Serialize(theme));</c>，
/// 导入后调用 <c>ElThemes.Register(ElThemeSerializer.Deserialize(json))</c> 即可用 <c>ElTheme.ApplyTheme("名称")</c> 切换。</para>
/// </summary>
public static class ElThemeSerializer
{
    private static readonly JsonSerializerOptions WriteOptions = new()
    {
        WriteIndented = true,
    };

    /// <summary>把主题定义序列化为 JSON 字符串。</summary>
    /// <param name="theme">主题定义。</param>
    /// <returns>缩进格式的 JSON 文本。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="theme"/> 为 null。</exception>
    /// <exception cref="NotSupportedException">令牌值包含不支持序列化的类型。</exception>
    public static string Serialize(ElThemeDefinition theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        var root = new JsonObject
        {
            ["name"] = theme.Name,
            ["description"] = theme.Description,
            ["mode"] = theme.Mode.ToString(),
            ["primary"] = ToHex(theme.Primary),
        };

        if (theme.Success is { } success)
        {
            root["success"] = ToHex(success);
        }

        if (theme.Warning is { } warning)
        {
            root["warning"] = ToHex(warning);
        }

        if (theme.Danger is { } danger)
        {
            root["danger"] = ToHex(danger);
        }

        if (theme.Info is { } info)
        {
            root["info"] = ToHex(info);
        }

        if (theme.ColorOverrides.Count > 0)
        {
            var colors = new JsonObject();
            foreach (var (key, color) in theme.ColorOverrides)
            {
                colors[key] = ToHex(color);
            }

            root["colors"] = colors;
        }

        if (theme.ModeColorOverrides.Count > 0)
        {
            var modeColors = new JsonObject();
            foreach (var (mode, map) in theme.ModeColorOverrides)
            {
                var perMode = new JsonObject();
                foreach (var (key, color) in map)
                {
                    perMode[key] = ToHex(color);
                }

                modeColors[mode.ToString()] = perMode;
            }

            root["modeColors"] = modeColors;
        }

        if (theme.TokenOverrides.Count > 0)
        {
            var tokens = new JsonObject();
            foreach (var (key, value) in theme.TokenOverrides)
            {
                tokens[key] = ToNode(key, value);
            }

            root["tokens"] = tokens;
        }

        if (theme.StyleDictionaries.Count > 0)
        {
            var styles = new JsonArray();
            foreach (var uri in theme.StyleDictionaries)
            {
                styles.Add(uri.OriginalString);
            }

            root["styles"] = styles;
        }

        return root.ToJsonString(WriteOptions);
    }

    /// <summary>从 JSON 字符串导入主题定义（不自动注册，需要时再调用 <see cref="ElThemes.Register"/>）。</summary>
    /// <param name="json">主题 JSON 文本。</param>
    /// <returns>解析出的主题定义。</returns>
    /// <exception cref="ArgumentException"><paramref name="json"/> 为空。</exception>
    /// <exception cref="FormatException">JSON 结构、枚举或颜色 / 令牌值非法。</exception>
    public static ElThemeDefinition Deserialize(string json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            throw new ArgumentException("主题 JSON 不能为空。", nameof(json));
        }

        JsonObject root;
        try
        {
            root = JsonNode.Parse(json) as JsonObject
                ?? throw new FormatException("主题 JSON 根节点必须是对象。");
        }
        catch (JsonException ex)
        {
            throw new FormatException($"主题 JSON 解析失败：{ex.Message}", ex);
        }

        var name = ReadString(root, "name");
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new FormatException("主题 JSON 缺少有效的 name。");
        }

        var modeText = ReadString(root, "mode") ?? nameof(ElThemeMode.Light);
        if (!Enum.TryParse<ElThemeMode>(modeText, ignoreCase: true, out var mode))
        {
            throw new FormatException($"未知主题模式：{modeText}。");
        }

        var primary = ParseColor(ReadString(root, "primary"), "primary");
        var theme = ElThemeDefinition.Create(name, mode, primary);
        if (ReadString(root, "description") is { Length: > 0 } description)
        {
            theme = theme.WithDescription(description);
        }

        var success = ParseOptionalColor(root, "success");
        var warning = ParseOptionalColor(root, "warning");
        var danger = ParseOptionalColor(root, "danger");
        var info = ParseOptionalColor(root, "info");
        if (success.HasValue && warning.HasValue && danger.HasValue && info.HasValue)
        {
            theme = theme.WithSemanticColors(success.Value, warning.Value, danger.Value, info.Value);
        }
        else if (success.HasValue || warning.HasValue || danger.HasValue || info.HasValue)
        {
            throw new FormatException("success / warning / danger / info 四个语义色必须同时提供。");
        }

        if (root["colors"] is JsonObject colors)
        {
            foreach (var (key, node) in colors)
            {
                theme = theme.WithColor(key, ParseColor(node?.GetValue<string>(), $"colors.{key}"));
            }
        }

        if (root["modeColors"] is JsonObject modeColors)
        {
            foreach (var (modeKey, modeNode) in modeColors)
            {
                if (!Enum.TryParse<ElThemeMode>(modeKey, ignoreCase: true, out var targetMode))
                {
                    throw new FormatException($"未知主题模式：{modeKey}。");
                }

                if (modeNode is not JsonObject map)
                {
                    throw new FormatException($"modeColors.{modeKey} 必须是对象。");
                }

                foreach (var (key, node) in map)
                {
                    theme = theme.WithColor(key, ParseColor(node?.GetValue<string>(), $"modeColors.{modeKey}.{key}"), targetMode);
                }
            }
        }

        if (root["tokens"] is JsonObject tokens)
        {
            foreach (var (key, node) in tokens)
            {
                theme = theme.WithToken(key, FromNode(key, node));
            }
        }

        if (root["styles"] is JsonArray styles)
        {
            var uris = new List<Uri>();
            foreach (var node in styles)
            {
                var text = node?.GetValue<string>();
                if (string.IsNullOrWhiteSpace(text))
                {
                    throw new FormatException("styles 中的 URI 不能为空。");
                }

                uris.Add(new Uri(text, UriKind.RelativeOrAbsolute));
            }

            theme = theme.WithStyle(uris.ToArray());
        }

        return theme;
    }

    /// <summary>把主题定义写入 JSON 文件（UTF-8，无 BOM）。</summary>
    /// <param name="theme">主题定义。</param>
    /// <param name="path">目标文件路径。</param>
    public static void Save(ElThemeDefinition theme, string path)
    {
        ArgumentNullException.ThrowIfNull(theme);
        if (string.IsNullOrWhiteSpace(path))
        {
            throw new ArgumentException("文件路径不能为空。", nameof(path));
        }

        File.WriteAllText(path, Serialize(theme));
    }

    /// <summary>从 JSON 文件读取主题定义。</summary>
    /// <param name="path">JSON 文件路径。</param>
    /// <returns>解析出的主题定义。</returns>
    public static ElThemeDefinition Load(string path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            throw new ArgumentException("文件路径不能为空。", nameof(path));
        }

        return Deserialize(File.ReadAllText(path));
    }

    /// <summary>把颜色转为 <c>#AARRGGBB</c>（不透明时为 <c>#RRGGBB</c>）。</summary>
    private static string ToHex(Color color) =>
        color.A == 255
            ? string.Format(CultureInfo.InvariantCulture, "#{0:X2}{1:X2}{2:X2}", color.R, color.G, color.B)
            : string.Format(CultureInfo.InvariantCulture, "#{0:X2}{1:X2}{2:X2}{3:X2}", color.A, color.R, color.G, color.B);

    private static string? ReadString(JsonObject root, string key)
    {
        var node = root[key];
        if (node is null)
        {
            return null;
        }

        return node.GetValue<string>();
    }

    private static Color? ParseOptionalColor(JsonObject root, string key)
    {
        var text = ReadString(root, key);
        return string.IsNullOrWhiteSpace(text) ? null : ParseColor(text, key);
    }

    private static Color ParseColor(string? hex, string field)
    {
        if (string.IsNullOrWhiteSpace(hex))
        {
            throw new FormatException($"缺少颜色值：{field}。");
        }

        try
        {
            return ElPalette.FromHex(hex);
        }
        catch (FormatException ex)
        {
            throw new FormatException($"{field} 的颜色值非法：{hex}。", ex);
        }
    }

    private static JsonNode? ToNode(string key, object? value)
    {
        switch (value)
        {
            case null:
                return null;
            case double number:
                return JsonValue.Create(number);
            case float number:
                return JsonValue.Create((double)number);
            case int number:
                return JsonValue.Create((double)number);
            case bool flag:
                return JsonValue.Create(flag);
            case string text:
                return JsonValue.Create(text);
            case Thickness thickness:
                return new JsonObject
                {
                    ["$type"] = "Thickness",
                    ["value"] = new JsonArray(thickness.Left, thickness.Top, thickness.Right, thickness.Bottom),
                };
            case CornerRadius radius:
                return new JsonObject
                {
                    ["$type"] = "CornerRadius",
                    ["value"] = new JsonArray(radius.TopLeft, radius.TopRight, radius.BottomRight, radius.BottomLeft),
                };
            case FontFamily family:
                return new JsonObject
                {
                    ["$type"] = "FontFamily",
                    ["value"] = family.Source,
                };
            case Color color:
                return new JsonObject
                {
                    ["$type"] = "Color",
                    ["value"] = ToHex(color),
                };
            case DropShadowEffect shadow:
                return new JsonObject
                {
                    ["$type"] = "Shadow",
                    ["blur"] = shadow.BlurRadius,
                    ["depth"] = shadow.ShadowDepth,
                    ["direction"] = shadow.Direction,
                    ["opacity"] = shadow.Opacity,
                    ["color"] = ToHex(shadow.Color),
                };
            default:
                throw new NotSupportedException($"令牌 '{key}' 的值类型 {value.GetType().Name} 不支持序列化。");
        }
    }

    private static object? FromNode(string key, JsonNode? node)
    {
        if (node is null)
        {
            return null;
        }

        if (node is JsonValue value)
        {
            if (value.TryGetValue<double>(out var number))
            {
                return number;
            }

            if (value.TryGetValue<bool>(out var flag))
            {
                return flag;
            }

            if (value.TryGetValue<string>(out var text))
            {
                return text;
            }

            throw new FormatException($"令牌 '{key}' 的值无法识别。");
        }

        if (node is not JsonObject obj)
        {
            throw new FormatException($"令牌 '{key}' 的值必须是数字、字符串、布尔或带 $type 的对象。");
        }

        var type = ReadString(obj, "$type");
        switch (type)
        {
            case "Thickness":
            {
                var values = ReadNumbers(obj, "value", 4, key);
                return new Thickness(values[0], values[1], values[2], values[3]);
            }
            case "CornerRadius":
            {
                var values = ReadNumbers(obj, "value", 4, key);
                return new CornerRadius(values[0], values[1], values[2], values[3]);
            }
            case "FontFamily":
            {
                var source = ReadString(obj, "value");
                if (string.IsNullOrWhiteSpace(source))
                {
                    throw new FormatException($"令牌 '{key}' 的字体名不能为空。");
                }

                return new FontFamily(source);
            }
            case "Color":
                return ParseColor(ReadString(obj, "value"), $"tokens.{key}");
            case "Shadow":
            {
                var color = ParseColor(ReadString(obj, "color"), $"tokens.{key}.color");
                var shadow = new DropShadowEffect
                {
                    BlurRadius = ReadNumber(obj, "blur", key),
                    ShadowDepth = ReadNumber(obj, "depth", key),
                    Direction = ReadNumber(obj, "direction", key),
                    Opacity = ReadNumber(obj, "opacity", key),
                    Color = color,
                };
                shadow.Freeze();
                return shadow;
            }
            default:
                throw new FormatException($"令牌 '{key}' 使用了未知的 $type：{type ?? "(空)"}。");
        }
    }

    private static double ReadNumber(JsonObject obj, string property, string key)
    {
        var node = obj[property];
        if (node is null || !node.AsValue().TryGetValue<double>(out var value))
        {
            throw new FormatException($"令牌 '{key}' 缺少数字字段 {property}。");
        }

        return value;
    }

    private static double[] ReadNumbers(JsonObject obj, string property, int count, string key)
    {
        if (obj[property] is not JsonArray array || array.Count != count)
        {
            throw new FormatException($"令牌 '{key}' 的 {property} 必须是 {count} 个数字的数组。");
        }

        var result = new double[count];
        for (var i = 0; i < count; i++)
        {
            if (array[i] is null || !array[i]!.AsValue().TryGetValue<double>(out var value))
            {
                throw new FormatException($"令牌 '{key}' 的 {property}[{i}] 不是数字。");
            }

            result[i] = value;
        }

        return result;
    }
}
