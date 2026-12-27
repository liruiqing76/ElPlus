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
/// <para>
/// 信任边界：主题 JSON 视为可信输入。其中的 <c>styles</c> 会在应用主题时交给 WPF 作为 XAML
/// <see cref="ResourceDictionary"/> 加载（XAML 可实例化类型），因此不要反序列化来自不可信来源的主题 JSON；
/// <c>styles</c> 仅接受相对 URI 或 <c>pack://</c> URI。
/// </para>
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
    /// <remarks>
    /// 主题 JSON 视为可信输入：<c>styles</c> 中的样式字典 URI 会在应用主题时作为 XAML 资源字典加载。
    /// 出于纵深防御，<c>styles</c> 仅接受相对 URI 或 <c>pack://</c> URI，拒绝 <c>http</c> / <c>https</c> / <c>file</c> 等方案。
    /// </remarks>
    /// <exception cref="ArgumentException"><paramref name="json"/> 为空。</exception>
    /// <exception cref="FormatException">JSON 结构、字段类型、枚举、颜色、令牌值或 styles URI 非法。</exception>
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

        var name = ReadString(root, "name", "name");
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new FormatException("主题 JSON 缺少有效的 name。");
        }

        var modeText = ReadString(root, "mode", "mode") ?? nameof(ElThemeMode.Light);
        if (!Enum.TryParse<ElThemeMode>(modeText, ignoreCase: true, out var mode))
        {
            throw new FormatException($"未知主题模式：{modeText}。");
        }

        var primary = ParseColor(ReadString(root, "primary", "primary"), "primary");
        var theme = ElThemeDefinition.Create(name, mode, primary);
        if (ReadString(root, "description", "description") is { Length: > 0 } description)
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

        if (root.TryGetPropertyValue("colors", out var colorsNode) && colorsNode is not null)
        {
            if (colorsNode is not JsonObject colors)
            {
                throw new FormatException("字段 colors 必须是对象。");
            }

            foreach (var (key, node) in colors)
            {
                var field = $"colors.{key}";
                theme = theme.WithColor(key, ParseColor(node is null ? null : ReadStringNode(node, field), field));
            }
        }

        if (root.TryGetPropertyValue("modeColors", out var modeColorsNode) && modeColorsNode is not null)
        {
            if (modeColorsNode is not JsonObject modeColors)
            {
                throw new FormatException("字段 modeColors 必须是对象。");
            }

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
                    var field = $"modeColors.{modeKey}.{key}";
                    theme = theme.WithColor(key, ParseColor(node is null ? null : ReadStringNode(node, field), field), targetMode);
                }
            }
        }

        if (root.TryGetPropertyValue("tokens", out var tokensNode) && tokensNode is not null)
        {
            if (tokensNode is not JsonObject tokens)
            {
                throw new FormatException("字段 tokens 必须是对象。");
            }

            foreach (var (key, node) in tokens)
            {
                theme = theme.WithToken(key, FromNode(key, node));
            }
        }

        if (root.TryGetPropertyValue("styles", out var stylesNode) && stylesNode is not null)
        {
            if (stylesNode is not JsonArray styles)
            {
                throw new FormatException("字段 styles 必须是 URI 字符串数组。");
            }

            var uris = new List<Uri>();
            for (var i = 0; i < styles.Count; i++)
            {
                var node = styles[i];
                if (node is null)
                {
                    throw new FormatException($"styles[{i}] 的 URI 不能为空。");
                }

                var text = ReadStringNode(node, $"styles[{i}]");
                if (string.IsNullOrWhiteSpace(text))
                {
                    throw new FormatException($"styles[{i}] 的 URI 不能为空。");
                }

                uris.Add(ParseStyleUri(text, i));
            }

            theme = theme.WithStyle(uris.ToArray());
        }

        return theme;
    }

    /// <summary>把主题定义写入 JSON 文件（UTF-8，无 BOM）。</summary>
    /// <param name="theme">主题定义。</param>
    /// <param name="path">目标文件路径。</param>
    /// <exception cref="ArgumentNullException"><paramref name="theme"/> 为 null。</exception>
    /// <exception cref="ArgumentException"><paramref name="path"/> 为空或包含非法字符。</exception>
    /// <exception cref="DirectoryNotFoundException">目标目录不存在。</exception>
    /// <exception cref="IOException">写入文件失败（磁盘已满、文件被占用等）。</exception>
    /// <exception cref="UnauthorizedAccessException">没有写入权限。</exception>
    /// <exception cref="NotSupportedException"><paramref name="path"/> 格式不受支持。</exception>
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
    /// <exception cref="ArgumentException"><paramref name="path"/> 为空，或文件内容为空。</exception>
    /// <exception cref="FileNotFoundException">文件不存在。</exception>
    /// <exception cref="DirectoryNotFoundException">路径所在目录不存在。</exception>
    /// <exception cref="IOException">读取文件失败。</exception>
    /// <exception cref="UnauthorizedAccessException">没有读取权限。</exception>
    /// <exception cref="FormatException">JSON 结构、字段类型、枚举、颜色、令牌值或 styles URI 非法。</exception>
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

    private static string? ReadString(JsonObject root, string key, string field)
    {
        var node = root[key];
        return node is null ? null : ReadStringNode(node, field);
    }

    private static string ReadStringNode(JsonNode? node, string field)
    {
        if (node is JsonValue value && value.TryGetValue<string>(out var text))
        {
            return text;
        }

        throw new FormatException($"字段 {field} 必须是字符串。");
    }

    private static Uri ParseStyleUri(string text, int index)
    {
        if (!Uri.TryCreate(text, UriKind.RelativeOrAbsolute, out var uri))
        {
            throw new FormatException($"styles[{index}] 的 URI 非法：{text}。");
        }

        if (uri.IsAbsoluteUri)
        {
            if (!string.Equals(uri.Scheme, "pack", StringComparison.OrdinalIgnoreCase))
            {
                throw new FormatException($"styles[{index}] 仅允许相对 URI 或 pack:// URI，拒绝 {uri.Scheme} 方案：{text}。");
            }
        }
        else if (text.StartsWith("//", StringComparison.Ordinal) || text.Contains(':', StringComparison.Ordinal))
        {
            // 拒绝协议相对地址与带 scheme 前缀但无法识别为绝对 URI 的字符串。
            throw new FormatException($"styles[{index}] 的 URI 含有非法协议或网络路径：{text}。");
        }

        return uri;
    }

    private static Color? ParseOptionalColor(JsonObject root, string key)
    {
        var text = ReadString(root, key, key);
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

        var type = ReadString(obj, "$type", $"tokens.{key}.$type");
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
                var source = ReadString(obj, "value", $"tokens.{key}.value");
                if (string.IsNullOrWhiteSpace(source))
                {
                    throw new FormatException($"令牌 '{key}' 的字体名不能为空。");
                }

                return new FontFamily(source);
            }
            case "Color":
                return ParseColor(ReadString(obj, "value", $"tokens.{key}.value"), $"tokens.{key}");
            case "Shadow":
            {
                var color = ParseColor(ReadString(obj, "color", $"tokens.{key}.color"), $"tokens.{key}.color");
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
        if (node is not JsonValue value || !value.TryGetValue<double>(out var number))
        {
            throw new FormatException($"令牌 '{key}' 缺少数字字段 {property}。");
        }

        return number;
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
            if (array[i] is not JsonValue element || !element.TryGetValue<double>(out var value))
            {
                throw new FormatException($"令牌 '{key}' 的 {property}[{i}] 不是数字。");
            }

            result[i] = value;
        }

        return result;
    }
}
