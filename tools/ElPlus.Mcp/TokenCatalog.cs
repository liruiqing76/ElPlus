using System.Reflection;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace ElPlus.Mcp;

/// <summary>主题与设计令牌目录：复用 ElPlus.Core 的内置主题 / 调色板 / 标量默认值，并解析仓库内组件令牌源码。</summary>
internal static class TokenCatalog
{
    private static readonly Regex ComponentTokenRegex = new(
        "^\\s*\\[\"(?<key>El[A-Za-z0-9]+)\"\\]\\s*=\\s*(?<value>.+?),\\s*$",
        RegexOptions.Multiline | RegexOptions.Compiled);

    /// <summary>构造内置主题列表。</summary>
    public static JsonArray BuildThemes()
    {
        var themes = new JsonArray();
        foreach (var spec in ElBuiltInThemes.All.OrderBy(t => t.Name, StringComparer.OrdinalIgnoreCase))
        {
            var palette = ElTokenPalette.Create(spec);
            var overrides = new JsonObject();
            foreach (var pair in spec.ScalarOverrides.OrderBy(p => p.Key, StringComparer.Ordinal))
            {
                overrides[pair.Key] = pair.Value;
            }

            themes.Add(new JsonObject
            {
                ["name"] = spec.Name,
                ["mode"] = spec.Mode.ToString(),
                ["description"] = spec.Description,
                ["primary"] = palette.Primary.ToHex(),
                ["success"] = palette.Success.ToHex(),
                ["warning"] = palette.Warning.ToHex(),
                ["danger"] = palette.Danger.ToHex(),
                ["info"] = palette.Info.ToHex(),
                ["fontFamily"] = spec.FontFamily ?? "Microsoft YaHei UI, Segoe UI, Arial",
                ["scalarOverrides"] = overrides,
            });
        }

        return themes;
    }

    /// <summary>构造令牌清单（核心键 / 语义颜色 / 组件令牌）。</summary>
    public static JsonObject BuildTokens(RepositoryContext context, string? keyword, string? kind)
    {
        var normalizedKind = NormalizeKind(kind);
        var filter = (keyword ?? string.Empty).Trim();
        var light = new ElTokenSnapshot(ElBuiltInThemes.Light);
        var dark = new ElTokenSnapshot(ElBuiltInThemes.Dark);
        var result = new JsonObject
        {
            ["theme"] = "Light",
            ["kind"] = normalizedKind,
            ["keyword"] = filter,
        };

        if (normalizedKind is "all" or "core")
        {
            var core = new JsonArray();
            var fields = typeof(ElTokenKeys)
                .GetFields(BindingFlags.Public | BindingFlags.Static)
                .Where(f => f.IsLiteral && !f.IsInitOnly && f.FieldType == typeof(string))
                .OrderBy(f => f.MetadataToken);
            foreach (var field in fields)
            {
                var key = (string)(field.GetValue(null) ?? string.Empty);
                var defaultValue = ResolveCoreDefault(light, key);
                if (!Matches(filter, field.Name, key, defaultValue?.ToJsonString() ?? string.Empty))
                {
                    continue;
                }

                core.Add(new JsonObject
                {
                    ["name"] = field.Name,
                    ["key"] = key,
                    ["lightDefault"] = defaultValue?.DeepClone(),
                });
            }

            result["core"] = core;
        }

        if (normalizedKind is "all" or "color")
        {
            var colors = new JsonArray();
            foreach (var pair in light.Colors.OrderBy(p => p.Key, StringComparer.Ordinal))
            {
                var darkHex = dark.Colors.TryGetValue(pair.Key, out var darkColor) ? darkColor.ToHex() : null;
                var brushKey = "ElBrush" + pair.Key;
                var colorKey = "ElColor" + pair.Key;
                var lightHex = pair.Value.ToHex();
                if (!Matches(filter, pair.Key, brushKey, colorKey, lightHex, darkHex ?? string.Empty))
                {
                    continue;
                }

                colors.Add(new JsonObject
                {
                    ["key"] = pair.Key,
                    ["brushKey"] = brushKey,
                    ["colorKey"] = colorKey,
                    ["light"] = lightHex,
                    ["dark"] = darkHex,
                });
            }

            result["colors"] = colors;
        }

        if (normalizedKind is "all" or "component")
        {
            var components = new JsonArray();
            string? note = null;
            if (!context.HasRoot)
            {
                note = "未检测到仓库根目录，无法读取 src/ElPlus.Wpf/Theme/ElComponentTokens.cs。";
            }
            else
            {
                var tokenFile = Path.Combine(context.Root!, "src", "ElPlus.Wpf", "Theme", "ElComponentTokens.cs");
                if (!File.Exists(tokenFile))
                {
                    note = "未找到 src/ElPlus.Wpf/Theme/ElComponentTokens.cs。";
                }
                else
                {
                    var source = File.ReadAllText(tokenFile);
                    foreach (Match match in ComponentTokenRegex.Matches(source))
                    {
                        var key = match.Groups["key"].Value;
                        var value = match.Groups["value"].Value.Trim();
                        if (!Matches(filter, key, value))
                        {
                            continue;
                        }

                        components.Add(new JsonObject
                        {
                            ["key"] = key,
                            ["default"] = value,
                        });
                    }
                }
            }

            result["componentTokens"] = components;
            if (note is not null)
            {
                result["componentTokensNote"] = note;
            }
        }

        return result;
    }

    private static string NormalizeKind(string? kind)
    {
        if (string.IsNullOrWhiteSpace(kind) || kind.Trim().Equals("all", StringComparison.OrdinalIgnoreCase))
        {
            return "all";
        }

        var value = kind.Trim().ToLowerInvariant();
        return value switch
        {
            "core" => "core",
            "color" or "colors" => "color",
            "component" or "components" => "component",
            _ => throw new McpToolException($"未知 kind: {kind}（可选 all / core / color / component）"),
        };
    }

    private static JsonNode? ResolveCoreDefault(ElTokenSnapshot snapshot, string key)
    {
        if (key == ElTokenKeys.FontFamily)
        {
            return JsonValue.Create(snapshot.DefaultFontFamily);
        }

        if (key == ElTokenKeys.FontFamilyMono)
        {
            return JsonValue.Create(snapshot.MonoFontFamily);
        }

        if (key.Contains("Padding", StringComparison.Ordinal))
        {
            var thickness = snapshot.Thickness(key);
            return JsonValue.Create($"{thickness.Left:0.##},{thickness.Top:0.##},{thickness.Right:0.##},{thickness.Bottom:0.##}");
        }

        var scalar = snapshot.Scalar(key, double.NaN);
        return double.IsNaN(scalar) ? null : JsonValue.Create(scalar);
    }

    private static bool Matches(string filter, params string[] values)
    {
        if (filter.Length == 0)
        {
            return true;
        }

        return values.Any(v => v.Contains(filter, StringComparison.OrdinalIgnoreCase));
    }
}
