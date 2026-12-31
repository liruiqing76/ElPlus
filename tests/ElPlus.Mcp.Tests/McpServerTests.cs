using System.Diagnostics;
using System.Text;
using System.Text.Json.Nodes;
using ElPlus.Mcp;

namespace ElPlus.Mcp.Tests;

/// <summary>ElPlus MCP Server 协议、工具与 stdio 集成测试。</summary>
public class McpServerTests
{
    private static readonly string[] ExpectedTools =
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

    [Fact]
    public void Initialize_ShouldNegotiateProtocolAndDeclareCapabilities()
    {
        var server = new McpServer(RepositoryContext.ForRoot(null));
        var response = Request(server, "initialize", new JsonObject
        {
            ["protocolVersion"] = "2024-11-05",
            ["capabilities"] = new JsonObject(),
            ["clientInfo"] = new JsonObject { ["name"] = "tests", ["version"] = "1.0" },
        });
        Assert.Equal("2.0", response["jsonrpc"]!.GetValue<string>());
        var result = response["result"]!.AsObject();
        Assert.Equal("2024-11-05", result["protocolVersion"]!.GetValue<string>());
        Assert.Equal("elplus-mcp", result["serverInfo"]!["name"]!.GetValue<string>());
        Assert.False(string.IsNullOrWhiteSpace(result["serverInfo"]!["version"]!.GetValue<string>()));
        Assert.False(result["capabilities"]!["tools"]!["listChanged"]!.GetValue<bool>());
        Assert.False(result["capabilities"]!["resources"]!["subscribe"]!.GetValue<bool>());
        Assert.Contains("search_components", result["instructions"]!.GetValue<string>());

        var fallback = Request(server, "initialize", new JsonObject { ["protocolVersion"] = "1999-01-01" });
        Assert.Equal("2024-11-05", fallback["result"]!["protocolVersion"]!.GetValue<string>());

        var newer = Request(server, "initialize", new JsonObject { ["protocolVersion"] = "2025-06-18" });
        Assert.Equal("2025-06-18", newer["result"]!["protocolVersion"]!.GetValue<string>());
    }

    [Fact]
    public void ToolsList_ShouldExposeExpectedToolsWithSchemas()
    {
        var server = new McpServer(RepositoryContext.ForRoot(null));
        var names = Request(server, "tools/list")["result"]!["tools"]!.AsArray()
            .Select(t => t!["name"]!.GetValue<string>())
            .ToList();
        Assert.Equal(ExpectedTools.Length, names.Count);
        Assert.Equal(ExpectedTools.OrderBy(n => n, StringComparer.Ordinal), names.OrderBy(n => n, StringComparer.Ordinal));

        var tools = Request(server, "tools/list")["result"]!["tools"]!.AsArray();
        foreach (var tool in tools)
        {
            Assert.False(string.IsNullOrWhiteSpace(tool!["description"]!.GetValue<string>()));
            Assert.Equal("object", tool["inputSchema"]!["type"]!.GetValue<string>());
            Assert.NotNull(tool["inputSchema"]!["properties"]);
        }

        var search = tools.Single(t => t!["name"]!.GetValue<string>() == "search_components")!;
        var props = search["inputSchema"]!["properties"]!.AsObject();
        Assert.True(props.ContainsKey("query"));
        Assert.True(props.ContainsKey("framework"));
        Assert.True(props.ContainsKey("limit"));
        var getComponent = tools.Single(t => t!["name"]!.GetValue<string>() == "get_component")!;
        Assert.Equal("name", getComponent["inputSchema"]!["required"]![0]!.GetValue<string>());
    }

    [Fact]
    public void SearchComponents_ShouldFindWpfAndWinForms()
    {
        var server = new McpServer(RepositoryContext.ForRoot(null));
        var all = ToolJson(CallTool(server, "search_components", new JsonObject { ["query"] = "ApprovalCard" }));
        var items = all["items"]!.AsArray();
        Assert.Contains(items, i => i!["framework"]!.GetValue<string>() == "wpf" && i["name"]!.GetValue<string>() == "ElApprovalCard");
        Assert.Contains(items, i => i!["framework"]!.GetValue<string>() == "winforms" && i["name"]!.GetValue<string>() == "ElApprovalCard");
        Assert.True(all["totalMatched"]!.GetValue<int>() >= 2);

        var wpfOnly = ToolJson(CallTool(server, "search_components", new JsonObject
        {
            ["query"] = "ApprovalCard",
            ["framework"] = "wpf",
        }));
        Assert.All(wpfOnly["items"]!.AsArray(), i => Assert.Equal("wpf", i!["framework"]!.GetValue<string>()));

        var capped = ToolJson(CallTool(server, "search_components", new JsonObject { ["limit"] = 5 }));
        Assert.Equal(5, capped["items"]!.AsArray().Count);
        Assert.True(capped["totalMatched"]!.GetValue<int>() > 5);

        var badFramework = CallTool(server, "search_components", new JsonObject { ["framework"] = "uwp" });
        Assert.True(badFramework["isError"]!.GetValue<bool>());
        Assert.Contains("framework", badFramework["content"]![0]!["text"]!.GetValue<string>());
    }

    [Fact]
    public void GetComponent_ShouldReturnMembersDemoPagesAndErrors()
    {
        var server = new McpServer(RepositoryContext.ForRoot(null));
        var payload = ToolJson(CallTool(server, "get_component", new JsonObject
        {
            ["name"] = "ApprovalCard",
            ["framework"] = "wpf",
        }));
        Assert.Equal(1, payload["count"]!.GetValue<int>());
        var component = payload["components"]![0]!;
        Assert.Equal("ElApprovalCard", component["name"]!.GetValue<string>());
        var members = component["members"]!.AsArray();
        Assert.Contains(members, m => m!["name"]!.GetValue<string>() == "RiskLevel" && m["kind"]!.GetValue<string>() == "属性");
        Assert.Contains(component["demoPages"]!.AsArray(), p => p!["key"]!.GetValue<string>() == "ai-m4");

        var both = ToolJson(CallTool(server, "get_component", new JsonObject { ["name"] = "ElApprovalCard" }));
        Assert.Equal(2, both["count"]!.GetValue<int>());
        var winForms = both["components"]!.AsArray().Single(c => c!["framework"]!.GetValue<string>() == "winforms")!;
        var winMembers = winForms["members"]!.AsArray();
        Assert.Contains(winMembers, m => m!["name"]!.GetValue<string>() == "RiskLevel" && m["kind"]!.GetValue<string>() == "属性");
        Assert.Contains(winMembers, m => m!["name"]!.GetValue<string>() == "Decided" && m["kind"]!.GetValue<string>() == "事件");
        Assert.Contains(winMembers, m => m!["name"]!.GetValue<string>() == "Approve" && m["kind"]!.GetValue<string>() == "方法");

        var missing = CallTool(server, "get_component", new JsonObject { ["name"] = "ElNotExists" });
        Assert.True(missing["isError"]!.GetValue<bool>());
        Assert.Contains("未找到控件", missing["content"]![0]!["text"]!.GetValue<string>());
    }

    [Fact]
    public void GetDemoPage_ShouldReadWpfAndWinFormsPageSources()
    {
        var repo = RepositoryContext.ForRoot(FindRepoRoot());
        var server = new McpServer(repo);

        var wpf = ToolJson(CallTool(server, "get_demo_page", new JsonObject
        {
            ["key"] = "ai-m4",
            ["framework"] = "wpf",
        }));
        var wpfMatch = wpf["matches"]![0]!;
        Assert.Equal("wpf", wpfMatch["framework"]!.GetValue<string>());
        Assert.Equal("AiM4Page", wpfMatch["pageClass"]!.GetValue<string>());
        var wpfFiles = wpfMatch["files"]!.AsArray();
        Assert.Contains(wpfFiles, f => f!["path"]!.GetValue<string>() == "src/ElPlus.Demo/Pages/AiM4Page.xaml");
        Assert.Contains("ElApprovalCard", wpfFiles.Select(f => f!["content"]!.GetValue<string>()).Aggregate((a, b) => a + b));
        Assert.Contains("AI · 审批 / 终端 / 协作树", wpfMatch["demoTitles"]!.AsArray().Select(t => t!.GetValue<string>()));

        var winForms = ToolJson(CallTool(server, "get_demo_page", new JsonObject
        {
            ["key"] = "ai4",
            ["framework"] = "winforms",
        }));
        var winFormsMatch = winForms["matches"]![0]!;
        Assert.Equal("AiM4Page", winFormsMatch["pageClass"]!.GetValue<string>());
        Assert.Contains("ElApprovalCard", winFormsMatch["files"]![0]!["content"]!.GetValue<string>());

        var overviewWpf = ToolJson(CallTool(server, "get_demo_page", new JsonObject
        {
            ["key"] = "overview",
            ["framework"] = "wpf",
        }));
        Assert.Equal("OverviewPage", overviewWpf["matches"]![0]!["pageClass"]!.GetValue<string>());
        Assert.Contains(overviewWpf["matches"]![0]!["files"]!.AsArray(), f => f!["path"]!.GetValue<string>().EndsWith("OverviewPage.xaml"));

        var overviewWf = ToolJson(CallTool(server, "get_demo_page", new JsonObject
        {
            ["key"] = "overview",
            ["framework"] = "winforms",
        }));
        Assert.Equal("OverviewPage", overviewWf["matches"]![0]!["pageClass"]!.GetValue<string>());
        Assert.Contains(overviewWf["matches"]![0]!["files"]!.AsArray(), f => f!["path"]!.GetValue<string>().EndsWith("OverviewPage.cs"));

        var unknown = CallTool(server, "get_demo_page", new JsonObject { ["key"] = "not-a-page" });
        Assert.True(unknown["isError"]!.GetValue<bool>());
        Assert.Contains("未找到 Demo 页", unknown["content"]![0]!["text"]!.GetValue<string>());

        var noRoot = new McpServer(RepositoryContext.ForRoot(null));
        var missingRoot = CallTool(noRoot, "get_demo_page", new JsonObject { ["key"] = "ai-m4" });
        Assert.True(missingRoot["isError"]!.GetValue<bool>());
        Assert.Contains("仓库根目录", missingRoot["content"]![0]!["text"]!.GetValue<string>());
    }

    [Fact]
    public void ListThemes_ShouldReturnBuiltInThemes()
    {
        var server = new McpServer(RepositoryContext.ForRoot(null));
        var payload = ToolJson(CallTool(server, "list_themes"));
        Assert.Equal(13, payload["count"]!.GetValue<int>());
        var themes = payload["themes"]!.AsArray();
        var names = themes.Select(t => t!["name"]!.GetValue<string>()).ToList();
        Assert.Contains("Light", names);
        Assert.Contains("Dark", names);
        Assert.Contains("Compact", names);
        Assert.Contains("HighContrast", names);
        Assert.Contains("Midnight", names);
        Assert.Contains("Material", names);
        Assert.Contains("Carbon", names);
        Assert.Contains("Nord", names);
        Assert.Contains("Catppuccin", names);
        var light = themes.Single(t => t!["name"]!.GetValue<string>() == "Light")!;
        Assert.Equal("Light", light["mode"]!.GetValue<string>());
        Assert.Equal("#409EFF", light["primary"]!.GetValue<string>());
        Assert.False(string.IsNullOrWhiteSpace(light["description"]!.GetValue<string>()));
        var dark = themes.Single(t => t!["name"]!.GetValue<string>() == "Dark")!;
        Assert.Equal("Dark", dark["mode"]!.GetValue<string>());
        var material = themes.Single(t => t!["name"]!.GetValue<string>() == "Material")!;
        Assert.Equal("Light", material["mode"]!.GetValue<string>());
        Assert.Equal("#6750A4", material["primary"]!.GetValue<string>());
        var catppuccin = themes.Single(t => t!["name"]!.GetValue<string>() == "Catppuccin")!;
        Assert.Equal("Dark", catppuccin["mode"]!.GetValue<string>());
        Assert.Equal("#7287FD", catppuccin["primary"]!.GetValue<string>());
    }

    [Fact]
    public void ListTokens_ShouldReturnCoreColorsAndComponentTokens()
    {
        var repo = RepositoryContext.ForRoot(FindRepoRoot());
        var server = new McpServer(repo);

        var core = ToolJson(CallTool(server, "list_tokens", new JsonObject { ["kind"] = "core" }));
        Assert.False(core.AsObject().ContainsKey("colors"));
        var coreItems = core["core"]!.AsArray();
        var fontSize = coreItems.Single(i => i!["key"]!.GetValue<string>() == "ElFontSizeBase")!;
        Assert.Equal("FontSizeBase", fontSize["name"]!.GetValue<string>());
        Assert.Equal(14d, fontSize["lightDefault"]!.GetValue<double>());
        Assert.Contains(coreItems, i => i!["key"]!.GetValue<string>() == "ElControlHeightDefault");

        var colors = ToolJson(CallTool(server, "list_tokens", new JsonObject { ["kind"] = "color" }));
        var colorItems = colors["colors"]!.AsArray();
        var primary = colorItems.Single(i => i!["key"]!.GetValue<string>() == "Primary")!;
        Assert.Equal("ElBrushPrimary", primary["brushKey"]!.GetValue<string>());
        Assert.Equal("ElColorPrimary", primary["colorKey"]!.GetValue<string>());
        Assert.Equal("#409EFF", primary["light"]!.GetValue<string>());
        Assert.StartsWith("#", primary["dark"]!.GetValue<string>());

        var component = ToolJson(CallTool(server, "list_tokens", new JsonObject
        {
            ["kind"] = "component",
            ["keyword"] = "ElAgentTreePadding",
        }));
        var treePadding = component["componentTokens"]!.AsArray()
            .Single(t => t!["key"]!.GetValue<string>() == "ElAgentTreePadding")!;
        Assert.Contains("Thickness(14, 12, 14, 12)", treePadding["default"]!.GetValue<string>());

        var filtered = ToolJson(CallTool(server, "list_tokens", new JsonObject { ["keyword"] = "FontSize" }));
        Assert.All(filtered["core"]!.AsArray(), i => Assert.Contains("FontSize", i!["key"]!.GetValue<string>()
            + i["name"]!.GetValue<string>()));

        var badKind = CallTool(server, "list_tokens", new JsonObject { ["kind"] = "bogus" });
        Assert.True(badKind["isError"]!.GetValue<bool>());
    }

    [Fact]
    public void SearchDocs_AndReadDoc_ShouldRespectWhitelistAndTruncation()
    {
        var temp = CreateFakeRepo();
        try
        {
            var server = new McpServer(RepositoryContext.ForRoot(temp));
            var found = ToolJson(CallTool(server, "search_docs", new JsonObject { ["query"] = "MCP 测试行" }));
            Assert.Equal(1, found["count"]!.GetValue<int>());
            var hit = found["results"]![0]!;
            Assert.Equal("docs/guide.md", hit["path"]!.GetValue<string>());
            Assert.Equal(2, hit["line"]!.GetValue<int>());
            Assert.Contains("MCP 测试行", hit["text"]!.GetValue<string>());

            var read = ToolJson(CallTool(server, "read_doc", new JsonObject { ["path"] = "docs/guide.md" }));
            Assert.Equal("docs/guide.md", read["path"]!.GetValue<string>());
            Assert.False(read["truncated"]!.GetValue<bool>());
            Assert.Contains("# Guide", read["content"]!.GetValue<string>());

            var truncated = ToolJson(CallTool(server, "read_doc", new JsonObject
            {
                ["path"] = "README.md",
                ["maxChars"] = 1000,
            }));
            Assert.True(truncated["truncated"]!.GetValue<bool>());
            Assert.Equal(1000, truncated["content"]!.GetValue<string>().Length);

            Assert.True(CallTool(server, "read_doc", new JsonObject { ["path"] = "../README.md" })["isError"]!.GetValue<bool>());
            Assert.True(CallTool(server, "read_doc", new JsonObject { ["path"] = "src/ElPlus.Wpf/Controls/ElButton.cs" })["isError"]!.GetValue<bool>());
            Assert.True(CallTool(server, "read_doc", new JsonObject { ["path"] = "docs/missing.md" })["isError"]!.GetValue<bool>());
            Assert.True(CallTool(server, "read_doc", new JsonObject { ["path"] = temp + "/README.md" })["isError"]!.GetValue<bool>());

            var noRoot = new McpServer(RepositoryContext.ForRoot(null));
            Assert.True(CallTool(noRoot, "search_docs", new JsonObject { ["query"] = "x" })["isError"]!.GetValue<bool>());
        }
        finally
        {
            Directory.Delete(temp, recursive: true);
        }
    }

    [Fact]
    public void Screenshots_ShouldListAndReturnPngImage()
    {
        var repoRoot = FindRepoRoot();
        var wpfFiles = Directory.GetFiles(Path.Combine(repoRoot, "artifacts", "shots"), "*.png")
            .Select(Path.GetFileName)
            .Where(n => n is not null)
            .Select(n => n!)
            .OrderBy(n => n, StringComparer.OrdinalIgnoreCase)
            .ToList();
        var wfFiles = Directory.GetFiles(Path.Combine(repoRoot, "artifacts", "winforms-shots"), "*.png")
            .Select(Path.GetFileName)
            .Where(n => n is not null)
            .Select(n => n!)
            .OrderBy(n => n, StringComparer.OrdinalIgnoreCase)
            .ToList();
        Assert.NotEmpty(wpfFiles);
        Assert.NotEmpty(wfFiles);

        var server = new McpServer(RepositoryContext.ForRoot(repoRoot));
        const string query = "ai-m4";
        var expected = wpfFiles.Count(n => n.Contains(query, StringComparison.OrdinalIgnoreCase))
            + wfFiles.Count(n => n.Contains(query, StringComparison.OrdinalIgnoreCase));
        Assert.True(expected > 0);
        var listed = ToolJson(CallTool(server, "list_screenshots", new JsonObject { ["query"] = query }));
        Assert.Equal(expected, listed["count"]!.GetValue<int>());
        var items = listed["items"]!.AsArray();

        var wpfSample = wpfFiles.First(n => n.Contains(query, StringComparison.OrdinalIgnoreCase));
        var wfSample = wfFiles.First(n => n.Contains(query, StringComparison.OrdinalIgnoreCase));
        Assert.Contains(items, i => i!["framework"]!.GetValue<string>() == "wpf" && i["name"]!.GetValue<string>() == wpfSample);
        Assert.Contains(items, i => i!["framework"]!.GetValue<string>() == "winforms" && i["name"]!.GetValue<string>() == wfSample);
        Assert.All(items, i => Assert.True(i!["sizeBytes"]!.GetValue<long>() > 1000));

        foreach (var sample in new[] { wpfSample, wfSample })
        {
            var result = CallTool(server, "get_screenshot", new JsonObject { ["name"] = sample });
            var content = result["content"]!.AsArray();
            Assert.Equal("image", content[0]!["type"]!.GetValue<string>());
            Assert.Equal("image/png", content[0]!["mimeType"]!.GetValue<string>());
            var bytes = Convert.FromBase64String(content[0]!["data"]!.GetValue<string>());
            Assert.True(bytes.Length > 1000);
            Assert.Equal(new byte[] { 0x89, 0x50, 0x4E, 0x47 }, bytes.Take(4).ToArray());
            Assert.Equal("text", content[1]!["type"]!.GetValue<string>());
            Assert.Contains(sample, content[1]!["text"]!.GetValue<string>());
        }

        var allNames = wpfFiles.Concat(wfFiles).ToList();
        var uniquePrefix = allNames
            .SelectMany(name => Enumerable.Range(3, Math.Max(0, name.Length - 3)).Select(len => name[..len]))
            .FirstOrDefault(prefix => allNames.Count(name => name.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)) == 1);
        Assert.NotNull(uniquePrefix);
        var byPrefix = CallTool(server, "get_screenshot", new JsonObject { ["name"] = uniquePrefix! });
        Assert.Equal("image", byPrefix["content"]![0]!["type"]!.GetValue<string>());

        var missing = CallTool(server, "get_screenshot", new JsonObject { ["name"] = "no-such-shot.png" });
        Assert.True(missing["isError"]!.GetValue<bool>());

        var noRoot = new McpServer(RepositoryContext.ForRoot(null));
        Assert.True(CallTool(noRoot, "list_screenshots")["isError"]!.GetValue<bool>());
    }

    [Fact]
    public void Resources_ShouldListAndReadCatalogsThemesTokensAndDocs()
    {
        var temp = CreateFakeRepo();
        try
        {
            var server = new McpServer(RepositoryContext.ForRoot(temp));
            var resources = Request(server, "resources/list")["result"]!["resources"]!.AsArray();
            var uris = resources.Select(r => r!["uri"]!.GetValue<string>()).ToList();
            Assert.Contains("elplus://catalog/wpf", uris);
            Assert.Contains("elplus://catalog/winforms", uris);
            Assert.Contains("elplus://themes", uris);
            Assert.Contains("elplus://tokens", uris);
            Assert.Contains("elplus://docs/guide.md", uris);
            Assert.Contains("elplus://repo/README.md", uris);

            var wpfCatalog = ReadResource(server, "elplus://catalog/wpf");
            var wpfJson = JsonNode.Parse(wpfCatalog)!.AsObject();
            Assert.True(wpfJson["count"]!.GetValue<int>() >= 112);
            Assert.Contains(wpfJson["controls"]!.AsArray(), c => c!["name"]!.GetValue<string>() == "ElApprovalCard");

            var themes = JsonNode.Parse(ReadResource(server, "elplus://themes"))!.AsObject();
            Assert.Equal(13, themes["count"]!.GetValue<int>());

            var tokens = JsonNode.Parse(ReadResource(server, "elplus://tokens"))!.AsObject();
            Assert.NotNull(tokens["core"]);
            Assert.NotNull(tokens["colors"]);
            Assert.NotNull(tokens["componentTokens"]);

            var guide = ReadResource(server, "elplus://docs/guide.md");
            Assert.Contains("MCP 测试行", guide);
            var readme = ReadResource(server, "elplus://repo/README.md");
            Assert.Contains("hello", readme);

            var unknown = Request(server, "resources/read", new JsonObject { ["uri"] = "elplus://nope" });
            Assert.Equal(-32602, unknown["error"]!["code"]!.GetValue<int>());
        }
        finally
        {
            Directory.Delete(temp, recursive: true);
        }
    }

    [Fact]
    public void JsonRpc_ShouldHandleNotificationsPingAndErrors()
    {
        var server = new McpServer(RepositoryContext.ForRoot(null));
        Assert.Empty(Request(server, "ping")["result"]!.AsObject());
        Assert.Null(server.HandleLine("{\"jsonrpc\":\"2.0\",\"method\":\"notifications/initialized\"}"));
        Assert.Null(server.HandleLine(""));

        var unknown = Request(server, "no/such/method");
        Assert.Equal(-32601, unknown["error"]!["code"]!.GetValue<int>());

        var unknownTool = Request(server, "tools/call", new JsonObject { ["name"] = "nope", ["arguments"] = new JsonObject() });
        Assert.Equal(-32602, unknownTool["error"]!["code"]!.GetValue<int>());

        var parseError = JsonNode.Parse(server.HandleLine("{not json")!)!.AsObject();
        Assert.Equal(-32700, parseError["error"]!["code"]!.GetValue<int>());
        Assert.Null(parseError["id"]);

        var invalid = JsonNode.Parse(server.HandleLine("[]")!)!.AsObject();
        Assert.Equal(-32600, invalid["error"]!["code"]!.GetValue<int>());

        var prompts = Request(server, "prompts/list")["result"]!["prompts"]!.AsArray();
        Assert.Empty(prompts);

        var missingArg = CallTool(server, "get_component", new JsonObject());
        Assert.True(missingArg["isError"]!.GetValue<bool>());
        Assert.Contains("name", missingArg["content"]![0]!["text"]!.GetValue<string>());
    }

    [Fact]
    public void UnexpectedIoFailures_ShouldReturnProtocolAndToolErrors()
    {
        var temp = CreateFakeRepo();
        try
        {
            var server = new McpServer(RepositoryContext.ForRoot(temp));
            using (new FileStream(Path.Combine(temp, "README.md"), FileMode.Open, FileAccess.ReadWrite, FileShare.None))
            {
                var protocol = Request(server, "resources/read", new JsonObject { ["uri"] = "elplus://repo/README.md" });
                Assert.Equal(-32603, protocol["error"]!["code"]!.GetValue<int>());
                Assert.Contains("Internal error", protocol["error"]!["message"]!.GetValue<string>());

                var tool = CallTool(server, "read_doc", new JsonObject { ["path"] = "README.md" });
                Assert.True(tool["isError"]!.GetValue<bool>());
                Assert.Contains("read_doc", tool["content"]![0]!["text"]!.GetValue<string>());
            }
        }
        finally
        {
            Directory.Delete(temp, recursive: true);
        }
    }

    [Fact]
    public async Task StdioServer_ShouldHandleInitializeListAndToolCall()
    {
        var repo = RepositoryContext.ForRoot(FindRepoRoot());
        var toolDll = Path.Combine(repo.Root!, "tools", "ElPlus.Mcp", "bin", FindConfiguration(), "net9.0", "ElPlus.Mcp.dll");
        Assert.True(File.Exists(toolDll), $"未找到 ElPlus.Mcp 程序集：{toolDll}");

        var psi = new ProcessStartInfo("dotnet")
        {
            WorkingDirectory = repo.Root!,
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            StandardInputEncoding = Encoding.UTF8,
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8,
        };
        psi.ArgumentList.Add(toolDll);
        psi.ArgumentList.Add("--stdio");
        psi.ArgumentList.Add("--root");
        psi.ArgumentList.Add(repo.Root!);

        using var process = Process.Start(psi)!;
        try
        {
            await process.StandardInput.WriteLineAsync("{\"jsonrpc\":\"2.0\",\"id\":1,\"method\":\"initialize\",\"params\":{\"protocolVersion\":\"2024-11-05\",\"capabilities\":{},\"clientInfo\":{\"name\":\"tests\",\"version\":\"1.0\"}}}");
            await process.StandardInput.WriteLineAsync("{\"jsonrpc\":\"2.0\",\"method\":\"notifications/initialized\"}");
            await process.StandardInput.WriteLineAsync("{\"jsonrpc\":\"2.0\",\"id\":2,\"method\":\"tools/list\"}");
            await process.StandardInput.WriteLineAsync("{\"jsonrpc\":\"2.0\",\"id\":3,\"method\":\"tools/call\",\"params\":{\"name\":\"search_components\",\"arguments\":{\"query\":\"ApprovalCard\",\"limit\":5}}}");
            await process.StandardInput.FlushAsync();

            var line1 = await process.StandardOutput.ReadLineAsync().WaitAsync(TimeSpan.FromSeconds(20));
            var line2 = await process.StandardOutput.ReadLineAsync().WaitAsync(TimeSpan.FromSeconds(20));
            var line3 = await process.StandardOutput.ReadLineAsync().WaitAsync(TimeSpan.FromSeconds(20));
            Assert.NotNull(line1);
            Assert.NotNull(line2);
            Assert.NotNull(line3);

            var init = JsonNode.Parse(line1!)!.AsObject();
            Assert.Equal(1, init["id"]!.GetValue<int>());
            Assert.Equal("2024-11-05", init["result"]!["protocolVersion"]!.GetValue<string>());

            var tools = JsonNode.Parse(line2!)!.AsObject();
            Assert.Equal(2, tools["id"]!.GetValue<int>());
            Assert.Equal(ExpectedTools.Length, tools["result"]!["tools"]!.AsArray().Count);

            var call = JsonNode.Parse(line3!)!.AsObject();
            Assert.Equal(3, call["id"]!.GetValue<int>());
            var text = call["result"]!["content"]![0]!["text"]!.GetValue<string>();
            var payload = JsonNode.Parse(text)!.AsObject();
            Assert.Contains(payload["items"]!.AsArray(), i => i!["name"]!.GetValue<string>() == "ElApprovalCard");

            process.StandardInput.Close();
            await process.WaitForExitAsync().WaitAsync(TimeSpan.FromSeconds(15));
            Assert.Equal(0, process.ExitCode);
        }
        finally
        {
            if (!process.HasExited)
            {
                process.Kill(entireProcessTree: true);
            }
        }
    }

    private static JsonObject Request(McpServer server, string method, JsonObject? parameters = null, int id = 1)
    {
        var payload = new JsonObject
        {
            ["jsonrpc"] = "2.0",
            ["id"] = id,
            ["method"] = method,
        };
        if (parameters is not null)
        {
            payload["params"] = parameters;
        }

        var response = server.HandleLine(payload.ToJsonString());
        Assert.NotNull(response);
        return JsonNode.Parse(response!)!.AsObject();
    }

    private static JsonObject CallTool(McpServer server, string name, JsonObject? arguments = null) =>
        Request(server, "tools/call", new JsonObject
        {
            ["name"] = name,
            ["arguments"] = arguments ?? new JsonObject(),
        })["result"]!.AsObject();

    private static JsonObject ToolJson(JsonObject result)
    {
        if (result["isError"]?.GetValue<bool>() == true)
        {
            Assert.Fail("工具返回错误: " + result["content"]![0]!["text"]!.GetValue<string>());
        }

        var text = result["content"]![0]!["text"]!.GetValue<string>();
        return JsonNode.Parse(text)!.AsObject();
    }

    private static string ReadResource(McpServer server, string uri)
    {
        var response = Request(server, "resources/read", new JsonObject { ["uri"] = uri });
        Assert.Null(response["error"]);
        return response["result"]!["contents"]![0]!["text"]!.GetValue<string>();
    }

    private static string FindRepoRoot()
    {
        var context = RepositoryContext.Detect();
        Assert.True(context.HasRoot, "测试需要 ElPlus 仓库根目录");
        return context.Root!;
    }

    private static string FindConfiguration()
    {
        var parts = AppContext.BaseDirectory.Split(new[] { Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar }, StringSplitOptions.RemoveEmptyEntries);
        return parts.LastOrDefault(p => p.Equals("Debug", StringComparison.OrdinalIgnoreCase) || p.Equals("Release", StringComparison.OrdinalIgnoreCase)) ?? "Debug";
    }

    private static string CreateFakeRepo()
    {
        var root = Path.Combine(Path.GetTempPath(), "elplus-mcp-tests-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Path.Combine(root, "docs"));
        File.WriteAllText(Path.Combine(root, "ElPlus.sln"), string.Empty, new UTF8Encoding(false));
        File.WriteAllText(Path.Combine(root, "README.md"), "hello elplus\n" + new string('x', 5000), new UTF8Encoding(false));
        File.WriteAllText(Path.Combine(root, "docs", "guide.md"), "# Guide\nElPlus MCP 测试行\n", new UTF8Encoding(false));
        return root;
    }
}
