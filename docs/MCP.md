# ElPlus MCP Server 操作手册（给编码 Agent 用）

> `tools/ElPlus.Mcp` 是一个基于 **stdio** 的 [Model Context Protocol](https://modelcontextprotocol.io/) 服务端，把 ElPlus 的控件 API 目录、设计令牌、主题、规范文档、Demo 源码与视觉基线截图以**只读**方式暴露给编码 Agent。
> 实现零第三方运行时依赖（仅 .NET 9 与 `System.Text.Json`，引用 `ElPlus.Core` 复用令牌 / 主题数据），不修改仓库文件，不执行命令，不访问网络。
> 客户端接入矩阵、分阶段落地与团队分发方案见 [docs/MCP-INTEGRATION.md](MCP-INTEGRATION.md)。

## 前置条件与快速开始

前置条件：.NET SDK 9.0（Windows 下可构建并运行），以及本仓库工作副本。

```powershell
# 1. 构建（Debug 或 Release；正式客户端配置建议 Release）
dotnet build tools\ElPlus.Mcp\ElPlus.Mcp.csproj -c Release

# 2. 验证版本与工具清单
dotnet tools\ElPlus.Mcp\bin\Release\net9.0\ElPlus.Mcp.dll --version
dotnet tools\ElPlus.Mcp\bin\Release\net9.0\ElPlus.Mcp.dll --list-tools

# 3. 直接以 MCP stdio 模式运行（Ctrl+C 或关闭 stdin 结束）
dotnet run --project tools\ElPlus.Mcp -- --stdio

# 4. 运行 MCP 自动化测试（协议 / 工具 / 资源 / stdio 子进程集成）
dotnet test tests\ElPlus.Mcp.Tests\ElPlus.Mcp.Tests.csproj
```

## 启动参数与运行行为

| 参数 | 说明 |
|---|---|
| `--stdio` | 以 MCP stdio 模式运行（默认；逐行 JSON-RPC 2.0，stdout 只输出协议消息） |
| `--root <目录>` | 指定 ElPlus 仓库根目录；目录必须存在 |
| `--version` | 输出版本（取自程序集版本，如 `ElPlus.Mcp 1.4.0`） |
| `--list-tools` | 列出全部工具名称（每行一个） |
| `--help` / `-h` | 输出用法 |

**仓库根目录解析优先级**（从高到低）：

1. 命令行 `--root <目录>`；
2. 环境变量 `ELPLUS_REPO_ROOT`；
3. 从当前工作目录与程序所在目录分别向上查找 `ElPlus.sln`。

未检测到仓库根目录时服务端仍可启动：`search_components` / `get_component` / `list_themes` / `list_tokens` 的 core、color 部分可用；`list_tokens` 的 `component` 部分返回空列表并带 `componentTokensNote` 说明；`get_demo_page`、`search_docs`、`read_doc`、`list_screenshots`、`get_screenshot` 返回可读的 `isError` 提示，并提醒使用 `--root` 或 `ELPLUS_REPO_ROOT`。

**退出码**：

| 退出码 | 含义 |
|---|---|
| `0` | 正常结束（stdin EOF 或 `--version` / `--list-tools` / `--help`） |
| `1` | 启动或运行期未处理异常（错误信息写 stderr） |
| `2` | 命令行参数错误（未知参数、`--root` 缺值或目录不存在） |

**流约定**：stdout 只输出单行 JSON-RPC 消息，以 `\n` 分隔并自动刷新；所有诊断信息只写 stderr，避免污染协议流。协议版本支持 `initialize` 时客户端可传 `2024-11-05` / `2025-03-26` / `2025-06-18`，未知版本回落到 `2024-11-05`。

## 客户端集成

所有示例中的 `<仓库根>` 都必须替换为**仓库根目录的绝对路径**。JSON 字符串中 Windows 路径建议使用正斜杠 `/`（或双反斜杠 `\\`）；GUI 客户端启动的进程可能没有完整 `PATH`，找不到 `dotnet` 时请把 `command` 改为 `dotnet` 可执行文件的绝对路径。配置文件通常**不展开** `${...}` 模板变量，请直接写实际路径。

### ZCode

ZCode 的工作区配置为 `<仓库根>/.zcode/config.json`（用户级为 `~/.zcode/cli/config.json`），顶层键是 `mcp.servers`，不要与通用的 `mcpServers` 混用。建议把配置放在工作区并在 `Settings → MCP` 中确认状态：

```json
{
  "mcp": {
    "servers": {
      "elplus": {
        "type": "stdio",
        "command": "dotnet",
        "args": [
          "<仓库根>/tools/ElPlus.Mcp/bin/Release/net9.0/ElPlus.Mcp.dll",
          "--stdio",
          "--root",
          "<仓库根>"
        ],
        "timeoutMs": 60000
      }
    }
  }
}
```

ZCode 注意事项：

- `mcp.servers` 下每个服务器 Schema **严格**，未知字段会导致该服务器被静默丢弃；只使用 `type` / `command` / `args` / `cwd` / `env` / `enabled` / `timeoutMs` 等受支持字段；
- 用户级配置与工作区级配置同名时**用户级覆盖工作区级**，修改工作区不生效时检查 `~/.zcode/cli/config.json`；
- 兼容回退 `<仓库根>/.agents/mcp.json`（顶层 `mcpServers`）只在同作用域 `.zcode` 没有任何 MCP 服务器时读取；
- 工作区服务器默认自动连接，只打开可信仓库；改完配置后重启会话或客户端，再到 `Settings → MCP` 确认状态。

### Claude Desktop

配置文件：Windows 为 `%APPDATA%\Claude\claude_desktop_config.json`，macOS 为 `~/Library/Application Support/Claude/claude_desktop_config.json`。顶层键为 `mcpServers`：

```json
{
  "mcpServers": {
    "elplus": {
      "command": "dotnet",
      "args": [
        "<仓库根>/tools/ElPlus.Mcp/bin/Release/net9.0/ElPlus.Mcp.dll",
        "--stdio",
        "--root",
        "<仓库根>"
      ]
    }
  }
}
```

修改后重启 Claude Desktop。

### Claude Code

在项目根目录创建 `.mcp.json`（或按客户端文档放入用户级配置），顶层键为 `mcpServers`：

```json
{
  "mcpServers": {
    "elplus": {
      "type": "stdio",
      "command": "dotnet",
      "args": [
        "<仓库根>/tools/ElPlus.Mcp/bin/Release/net9.0/ElPlus.Mcp.dll",
        "--stdio",
        "--root",
        "<仓库根>"
      ],
      "env": {
        "ELPLUS_REPO_ROOT": "<仓库根>"
      }
    }
  }
}
```

### Cursor

项目级配置 `.cursor/mcp.json`（用户级 `~/.cursor/mcp.json`），顶层键为 `mcpServers`，内容与 Claude Desktop 的 `mcpServers` 对象相同：

```json
{
  "mcpServers": {
    "elplus": {
      "command": "dotnet",
      "args": [
        "<仓库根>/tools/ElPlus.Mcp/bin/Release/net9.0/ElPlus.Mcp.dll",
        "--stdio",
        "--root",
        "<仓库根>"
      ]
    }
  }
}
```

### VS Code

项目级配置 `.vscode/mcp.json`，顶层键是 **`servers`**（不是 `mcpServers`），并显式写 `"type": "stdio"`：

```json
{
  "servers": {
    "elplus": {
      "type": "stdio",
      "command": "dotnet",
      "args": [
        "<仓库根>/tools/ElPlus.Mcp/bin/Release/net9.0/ElPlus.Mcp.dll",
        "--stdio",
        "--root",
        "<仓库根>"
      ]
    }
  }
}
```

### Codex CLI

`~/.codex/config.toml` 使用 TOML 表：

```toml
[mcp_servers.elplus]
command = "dotnet"
args = [
  "<仓库根>/tools/ElPlus.Mcp/bin/Release/net9.0/ElPlus.Mcp.dll",
  "--stdio",
  "--root",
  "<仓库根>",
]
```

### Cline / Roo Code / Windsurf 等其他客户端

在客户端的 MCP Servers 设置（JSON 编辑器）中添加一个 stdio 服务器，结构与 Claude Desktop 的 `mcpServers` 对象一致；如果客户端使用其他顶层键（如 VS Code 的 `servers`），按其文档调整并保留相同的 `command` / `args`。

### `dotnet run` 与 `dotnet publish` 形态

临时试用可以让客户端执行 `dotnet run`（首次会检查构建，可能触发启动超时）：

```json
{
  "mcpServers": {
    "elplus": {
      "command": "dotnet",
      "args": ["run", "--project", "<仓库根>/tools/ElPlus.Mcp", "--", "--stdio", "--root", "<仓库根>"]
    }
  }
}
```

团队共享或不想让每个客户端现场构建时，先发布到只读目录，再让客户端指向其中的 DLL 或 Windows 下的 `ElPlus.Mcp.exe`（整个发布目录需一起保留）：

```powershell
dotnet publish tools\ElPlus.Mcp\ElPlus.Mcp.csproj -c Release -o <发布目录>
```

```json
{
  "mcpServers": {
    "elplus": {
      "command": "dotnet",
      "args": [
        "<发布目录>/ElPlus.Mcp.dll",
        "--stdio",
        "--root",
        "<仓库根>"
      ]
    }
  }
}
```

## 握手与手工验证

查看客户端实际发出的协议交互时，可在终端进行 stdio 冒烟测试（每行一条 JSON-RPC 消息；下面会输出两行响应：`initialize` 与 `tools/list`）：

```powershell
@(
  '{"jsonrpc":"2.0","id":1,"method":"initialize","params":{"protocolVersion":"2025-06-18","capabilities":{},"clientInfo":{"name":"smoke","version":"1.0"}}}'
  '{"jsonrpc":"2.0","id":2,"method":"tools/list","params":{}}'
) | dotnet tools\ElPlus.Mcp\bin\Debug\net9.0\ElPlus.Mcp.dll --stdio --root .
```

协议支持：`initialize`、`ping`、`notifications/initialized`、`tools/list`、`tools/call`、`resources/list`、`resources/read`、`prompts/list`（返回空数组）；`resources/subscribe` 不支持，能力声明 `listChanged=false`。

## 工具（9 个）

| 工具 | 主要参数 | 作用 |
|---|---|---|
| `search_components` | `query?`、`framework?`（`all` / `wpf` / `winforms`，默认 `all`）、`limit?`（1–100，默认 20） | 搜索 WPF / WinForms 控件 API 目录（类名、摘要、成员说明、Demo 页）；返回名称、框架、摘要、Demo 页入口与被匹配总数 |
| `get_component` | `name`（必填，可省略 `El` 前缀）、`framework?`（默认 `all`） | 返回控件完整中文 API 目录：类摘要、公共成员（属性 / 事件 / 方法 / 命令）与 Demo 页 |
| `get_demo_page` | `key`（必填，如 `components` / `ai-m4` / `ai4`）、`framework?`（默认 `all`） | 按导航 key 解析 `MainWindow` / `MainForm` 映射并读取 Demo 页面源码（WPF `.xaml` + `.xaml.cs` 或 WinForms `.cs`）；每文件最多返回 20000 字符并标记截断 |
| `list_themes` | 无 | 列出 13 套内置主题：名称、模式、描述、语义色（含 `#RRGGBB`）与标量覆盖 |
| `list_tokens` | `keyword?`、`kind?`（`all` / `core` / `color` / `component`，默认 `all`） | 列出核心令牌键与 Light 默认值、语义颜色令牌（含 Light / Dark 十六进制与 `ElBrush*` / `ElColor*` 引用名），以及源码可读时的 WPF 组件令牌默认表达式 |
| `search_docs` | `query`（必填；多个词用空格分隔时要求同一行同时包含）、`limit?`（1–100，默认 20） | 在 `README.md` / `AGENTS.md` / `CHANGELOG.md` / `docs/*.md` 中搜索关键词，返回文件、行号与片段 |
| `read_doc` | `path`（必填，相对仓库根）、`maxChars?`（1000–100000，默认 24000） | 读取白名单内的 Markdown 文档；超出 `maxChars` 截断并标记 `truncated` |
| `list_screenshots` | `query?`、`framework?`（默认 `all`） | 列出基线截图（`artifacts/shots` 的 WPF 与 `artifacts/winforms-shots` 的 WinForms PNG）及大小 |
| `get_screenshot` | `name`（必填，文件名 / 唯一前缀 / 关键词）、`framework?`（默认 `all`） | 以 MCP `image` 内容（base64 PNG）返回一张基线截图，并附文字说明；多候选时提示具体候选名 |

### 调用示例

```json
{"jsonrpc":"2.0","id":1,"method":"tools/call","params":{"name":"get_component","arguments":{"name":"ElApprovalCard","framework":"wpf"}}}
```

工具返回 `content: [{ "type": "text", "text": "<pretty JSON>" }]`；可预期的参数 / 查找错误返回 `isError: true` 与可读中文说明，未知工具名返回 JSON-RPC `-32602`。

`list_tokens` 的 `kind=color` 示例输出片段：

```json
{
  "key": "Primary",
  "brushKey": "ElBrushPrimary",
  "colorKey": "ElColorPrimary",
  "light": "#409EFF",
  "dark": "#409EFF"
}
```

`get_screenshot` 返回内容数组：第一项为 `{ "type": "image", "data": "<base64>", "mimeType": "image/png" }`，第二项为文字说明（框架 / 文件名 / 字节数 / 相对路径）。

### 协议错误与工具错误

| 情况 | 返回形式 |
|---|---|
| JSON 解析失败 | JSON-RPC error `-32700` |
| 非 JSON 对象 / 缺少 `jsonrpc: "2.0"` / 缺少 `method` 或类型不符 | JSON-RPC error `-32600` |
| 未知方法 | JSON-RPC error `-32601` |
| 缺少工具 `name`、未知工具、无效 `params` / `arguments`、未知资源 URI、框架参数非法 | JSON-RPC error `-32602` |
| 工具可预期错误：未知控件、Demo key 不存在、文档越权/缺失、无仓库根、截图不存在或多候选 | `tools/call` 结果中 `isError: true`（协议层正常响应） |
| 工具内部异常（如文件 I/O 失败） | `tools/call` 结果中 `isError: true`，正文含“工具 … 执行失败”说明；诊断写 stderr |
| 服务端内部异常（如资源读取 I/O 失败等非预期异常） | JSON-RPC error `-32603`（Internal error）；诊断写 stderr |

无 `id` 的 JSON-RPC 通知（如 `notifications/initialized`）不返回响应；空行忽略。

## 资源（Resources）

| URI | MIME | 内容 |
|---|---|---|
| `elplus://catalog/wpf` | `application/json` | 完整 WPF 控件 API 目录（由 `ElPlus.ApiGen` 生成物编译链接，随公共 API 同步） |
| `elplus://catalog/winforms` | `application/json` | 完整 WinForms 控件 API 目录 |
| `elplus://themes` | `application/json` | 13 套内置主题及语义色 / 标量覆盖 |
| `elplus://tokens` | `application/json` | 核心令牌、语义颜色、组件令牌默认值 |
| `elplus://docs/<file>.md` | `text/markdown` | `docs/` 下的 Markdown 文档（如 `elplus://docs/STANDARDS.md`） |
| `elplus://repo/README.md` 等 | `text/markdown` | 仓库根文档（`README.md` / `AGENTS.md` / `CHANGELOG.md`） |

文档资源仅在检测到仓库根目录时出现在 `resources/list` 中；`resources/read` 对未知 URI 返回 `-32602`。读取文档资源的返回结构为：

```json
{
  "contents": [
    {
      "uri": "elplus://docs/MCP.md",
      "mimeType": "text/markdown",
      "text": "# ElPlus MCP Server ..."
    }
  ]
}
```

## Agent 常用工作流

- **查控件 API**：`search_components`（如 `Approval`）→ `get_component`（双端成员与摘要）→ `get_demo_page`（页面源码）→ `list_screenshots` / `get_screenshot`（基线视觉）。
- **改主题或令牌**：`list_themes` → `list_tokens`（`core` / `color` / `component`，可用 `keyword` 过滤）→ `read_doc` 读取 `docs/THEMING.md` 或 `docs/STANDARDS.md`。
- **核对开发规范**：`search_docs` 搜关键词（如 `令牌`、`控件 成套` 不会跨词匹配，建议单词搜索）→ `read_doc` 读完整章节。
- **查 Demo 页面**：先 `search_components` 看 `demoPages` 里的 key，再 `get_demo_page`；WinForms 页面 key 常用 `ai4` 这类短名。
- **核对截图**：`list_screenshots` 过滤 `ai-m4` / `dark`，再用 `get_screenshot` 取图；多候选时用完整文件名。

## 设计、安全与维护

- **只读无副作用**：所有工具只读取目录数据、Markdown、Demo 源码与基线 PNG，不写文件、不执行命令、不访问网络。
- **路径白名单**：`read_doc` 仅允许 `README.md` / `AGENTS.md` / `CHANGELOG.md` 与 `docs/*.md`；`get_demo_page` 与截图工具限制在仓库 `src/` 与 `artifacts/` 白名单目录；拒绝绝对路径与 `.` / `..` 路径段。
- **目录数据同源**：`ElApiCatalog.g.cs` / `ElWinApiCatalog.g.cs` 由 `tools/ElPlus.ApiGen` 生成，MCP 工程通过链接编译直接复用，不手写重复 API 列表；CI 的 API 目录新鲜度检查同样保护 MCP 返回结果。
- **零第三方运行时依赖**：协议帧、JSON-RPC 调度与参数 Schema 均由 `System.Text.Json` 手写实现（工具工程引用 `ElPlus.Core` 复用令牌 / 主题数据）。
- **公共 API 变化后**：运行 `dotnet run --project tools\ElPlus.ApiGen` 并提交生成物，再重新构建 / 发布 MCP；`dotnet test tests\ElPlus.Mcp.Tests\ElPlus.Mcp.Tests.csproj` 验证。
- **文档守卫**：所有 Markdown 不得包含本机绝对路径；`StandardsGuardTests.Documentation_ShouldMatchRepositoryCountsAndAvoidLocalPaths` 会检查。

## 排障

| 现象 | 可能原因 | 处理 |
|---|---|---|
| 客户端显示 `failed` / `Connection closed` | 路径不存在、`dotnet` 不在 GUI 进程 PATH、配置了 Debug 路径但未构建、或 JSON 语法错误 | 在终端直接运行 `dotnet <DLL> --version` 与 `--stdio --root <仓库根>` 看 stderr；确认 DLL 所在配置目录已构建；使用绝对路径 |
| 客户端连接成功但工具数为 0 | ZCode 严格 Schema 丢弃未知字段；工作区配置被用户级同名服务覆盖；顶层键写错（`mcpServers` vs `servers` vs `mcp.servers`） | 按客户端接入矩阵检查字段与顶层键；ZCode 查看 `Settings → MCP`，确认 `~/.zcode/cli/config.json` 是否有同名条目 |
| `--root` 报目录不存在 / 启动退出码 2 | 占位符 `<仓库根>` 没有替换成绝对路径，或路径指向了仓库子目录 | 修改客户端配置为仓库根绝对路径（包含 `ElPlus.sln` 的目录） |
| 工具返回 `isError`：需要仓库根 | 启动目录不是仓库，且未传 `--root` / `ELPLUS_REPO_ROOT` | 添加 `--root` 参数或设置环境变量；`--root` 必须是实际存在的目录 |
| `read_doc` 报拒绝访问 / 路径非法 | 传了绝对路径、`..` 路径段，或不在白名单文档中 | 使用相对仓库根的 `docs/xxx.md`、`README.md`、`AGENTS.md`、`CHANGELOG.md` |
| `get_screenshot` 提示多个候选 | 关键词同时匹配 WPF 与 WinForms 或多张截图 | 传入完整文件名（如 `129-ai-m4-light.png`）或加 `framework` 过滤 |
| 客户端启动超时 | 使用了 `dotnet run` 触发首次编译，或客户端超时时间过短 | 预构建 / `dotnet publish` 后指向 DLL / EXE；ZCode 可设 `"timeoutMs": 60000` |
| 更新代码后 MCP 仍返回旧数据 | 客户端进程仍在使用旧 DLL | 重新 build / publish 并重启客户端会话；用 `--version` 和 `search_components` 验证 |
| 配置里 `${...}` 被原样当成路径 | ZCode 配置文件不展开模板变量（仅插件服务器展开） | 写绝对路径，不使用模板变量 |

## 测试

```powershell
dotnet test tests\ElPlus.Mcp.Tests\ElPlus.Mcp.Tests.csproj
```

`tests/ElPlus.Mcp.Tests` 覆盖：协议握手与协议版本回落、通知 / ping / 解析错误 / 未知方法与未知工具、9 个工具的参数校验与返回（含双端目录搜索、Demo 源码读取、主题 / 令牌 / 组件令牌、文档白名单与目录穿越拒绝、截图枚举与 PNG 解码）、资源列表与读取、以及真实拉起的 `dotnet .../ElPlus.Mcp.dll --stdio` 集成测试。CI（`.github/workflows/ci.yml`）与 Release（`.github/workflows/release.yml`）均在构建后执行该测试。

## 后续可扩展

- 打包为 `dotnet tool`（需要单独的 NuGet 发布流程与包名）
- 提供 `--print-config` 或配置模板脚本，自动生成各客户端配置
- `prompts/list` 提供常用提示词模板（例如「按规范新增一个 ElPlus 控件」「迁移 Element Plus 页面」）
- `resource` 订阅变更通知与截图差异查询

分阶段规划、客户端矩阵与验收清单见 [docs/MCP-INTEGRATION.md](MCP-INTEGRATION.md)。
