# ElPlus MCP Server 集成方案

> 面向希望把 ElPlus 接入编码 Agent（ZCode / Claude Desktop / Claude Code / Cursor / VS Code / Codex 等）的个人开发者与团队。
> 操作手册（构建、启动参数、9 个工具 / 资源的完整参考、排障）见 [docs/MCP.md](MCP.md)；本文回答「怎么接、接完怎么用、团队怎么分发、分几步落地」。

## 1. 目标与边界

**目标**：让编码 Agent 在写 ElPlus 代码前，通过标准 MCP 协议只读获取与源码同源的上下文：控件公共 API、设计令牌与内置主题、开发规范文档、Demo 源码与视觉基线截图，减少猜测 API、硬编码颜色和漏改规范。

**非目标（当前版本明确不做）**：

- 不写入文件、不执行命令、不访问网络（无工具执行、无 Shell、无 HTTP 抓取）；
- 不替代 `dotnet build` / `dotnet test` / 截图脚本，Agent 仍通过正常工程命令实现与验证；
- 不提供 HTTP / SSE 远程服务，只支持本地 stdio 传输；
- 暂不打包为 `dotnet tool`（当前是仓库内工具工程，`IsPackable=false`）。

**设计原则**：只读、零第三方运行时依赖、数据同源（复用 ApiGen 生成目录与 `ElPlus.Core` 数据，不手写第二份 API 清单）、路径白名单、协议流与诊断流分离。

## 2. 架构与数据流

```text
┌─────────────────────────────┐
│ 编码 Agent / MCP Client     │  （ZCode / Claude / Cursor / VS Code / Codex …）
└──────────────┬──────────────┘
               │ stdio：逐行 JSON-RPC 2.0
               │ stdout = 协议消息；stderr = 诊断日志
┌──────────────▼──────────────┐
│ tools/ElPlus.Mcp (net9.0)   │
│  ├─ McpServer                │  握手 / 版本协商 / 方法分发 / 错误码
│  ├─ McpTools                 │  9 个只读工具 + JSON Schema
│  ├─ Resources                │  elplus://catalog|themes|tokens|docs|repo
│  └─ RepositoryContext        │  --root / ELPLUS_REPO_ROOT / 向上查找 ElPlus.sln
└──────────────┬──────────────┘
               │
   ┌───────────┼──────────────────────────────┐
   ▼           ▼                              ▼
链接编译生成物  ElPlus.Core                仓库白名单文件（只读）
ElApiCatalog    ElTokenKeys /               README / AGENTS / CHANGELOG / docs/*.md
ElWinApiCatalog ElBuiltInThemes /           src/ElPlus.Demo/Pages/* 与 WinForms Demo 页
（ApiGen 产出） ElTokenPalette /             src/ElPlus.Wpf/Theme/ElComponentTokens.cs
               ElTokenSnapshot              artifacts/shots 与 artifacts/winforms-shots 的 PNG
```

| 数据类型 | 来源 | 依赖仓库根目录 | 更新方式 |
|---|---|---|---|
| WPF / WinForms 控件 API 目录 | `src/ElPlus.Demo/Generated/ElApiCatalog.g.cs`、`ElWinApiCatalog.g.cs`（编译链接进 MCP） | 否（已编译进程序集） | 改公共 API 后运行 `tools/ElPlus.ApiGen` 并提交，重新构建 MCP |
| 内置主题（13 套） | `ElPlus.Core` 的 `ElBuiltInThemes` + `ElTokenPalette` | 否 | 随 `ElPlus.Core` 构建 |
| 核心 / 语义颜色令牌 | `ElPlus.Core` 的 `ElTokenKeys`、`ElTokenSnapshot` | 否 | 随 `ElPlus.Core` 构建 |
| 组件令牌默认值 | 解析 `src/ElPlus.Wpf/Theme/ElComponentTokens.cs` | 是 | 运行时读取源码 |
| 规范 / 设计文档 | `README.md` / `AGENTS.md` / `CHANGELOG.md` / `docs/*.md` | 是 | 运行时读取 |
| Demo 页面源码 | 解析 `MainWindow` / `MainForm` 导航映射，再读取页面对应文件 | 是 | 运行时读取 |
| 视觉基线截图 | `artifacts/shots/*.png`、`artifacts/winforms-shots/*.png` | 是 | 重拍基线后自动可见 |

## 3. 集成形态

| 形态 | 做法 | 启动速度 | 适用场景 | 现状 |
|---|---|---|---|---|
| A. 直接指向构建产物 | 仓库内 `dotnet build` 后，客户端指向 `tools/ElPlus.Mcp/bin/<Debug\|Release>/net9.0/ElPlus.Mcp.dll` | 快 | 单仓日常开发、Agent 与控件库同仓 | ✅ 推荐，已可用 |
| B. 团队共享发布目录 | `dotnet publish tools\ElPlus.Mcp\ElPlus.Mcp.csproj -c Release -o <发布目录>`，客户端指向发布目录中的 DLL / EXE | 快 | 团队成员不构建整个仓库、只读查询控件 API | ✅ 已可用 |
| C. `dotnet run --project tools/ElPlus.Mcp -- --stdio` | 客户端启动时调用 `dotnet run` | 较慢（可能首次编译） | 临时试用 | ✅ 可用，不建议长期配置 |
| D. `dotnet tool` / 单文件分发 | 打包并发布到 NuGet 或内部源 | 快 | 跨仓库通用安装 | ⏳ 规划中（需独立包名与发布流程） |

> 配置客户端时统一建议：**先 build 或 publish，再指向 DLL / EXE 的绝对路径**；不要依赖 `dotnet run` 作为正式配置，避免首次构建触发客户端 30 秒启动超时。

## 4. 客户端接入矩阵

| 客户端 | 配置文件 | 顶层键 | 备注 |
|---|---|---|---|
| ZCode | 工作区 `<仓库根>/.zcode/config.json`；用户 `~/.zcode/cli/config.json` | `mcp.servers` | 严格 Schema，未知字段会导致该服务器被丢弃；用户级同名服务器覆盖工作区级；工作区服务器默认自动连接，只打开可信仓库；配置文件不展开 `${...}`，请写绝对路径。兼容回退 `<仓库根>/.agents/mcp.json`（顶层 `mcpServers`），但同一作用域存在 `.zcode` 配置时忽略回退文件 |
| Claude Desktop | Windows `%APPDATA%\Claude\claude_desktop_config.json`；macOS `~/Library/Application Support/Claude/claude_desktop_config.json` | `mcpServers` | 修改后重启客户端 |
| Claude Code | 项目 `.mcp.json` | `mcpServers` | 随仓库版本化时注意替换为实际路径，或改用用户级配置 |
| Cursor | 项目 `.cursor/mcp.json` 或用户 `~/.cursor/mcp.json` | `mcpServers` | 保存后在 MCP 面板确认绿色/已连接 |
| VS Code | 项目 `.vscode/mcp.json` 或用户配置 | `servers` | 注意顶层键是 `servers` 而不是 `mcpServers`，并写 `"type": "stdio"` |
| Codex CLI | `~/.codex/config.toml` | `[mcp_servers.elplus]` 表 | TOML 格式，`command` / `args` |
| Cline / Roo Code / Windsurf 等 | 客户端 MCP 设置面板或 JSON | 通常为 `mcpServers` | 使用下方通用 stdio 对象即可，以客户端实际文档为准 |

各客户端的具体 JSON / TOML 配置片段见 [docs/MCP.md](MCP.md) 的「客户端集成」章节。所有示例中的 `<仓库根>` 与 `<发布目录>` 都要替换为**绝对路径**；Windows 下建议在 JSON 里使用正斜杠 `/`，避免反斜杠转义问题。

## 5. 分阶段落地路线

### 阶段 0：仓库内只读服务端（✅ 已交付）

- `tools/ElPlus.Mcp` 零第三方依赖 stdio 服务端，支持协议版本 `2024-11-05` / `2025-03-26` / `2025-06-18`；
- 9 个工具：`search_components`、`get_component`、`get_demo_page`、`list_themes`、`list_tokens`、`search_docs`、`read_doc`、`list_screenshots`、`get_screenshot`；
- 资源：`elplus://catalog/wpf`、`elplus://catalog/winforms`、`elplus://themes`、`elplus://tokens`、`elplus://docs/<file>.md`、`elplus://repo/<README|AGENTS|CHANGELOG>.md`；
- `tests/ElPlus.Mcp.Tests` 13 条测试（协议 / 9 工具 / 资源 / 白名单 / 真实 stdio 子进程集成 / I/O 内部错误兜底），已纳入 `ci.yml` 与 `release.yml`；
- 文档：`docs/MCP.md`（操作手册）与本文件（集成方案）。

### 阶段 1：仓库内标准化接入（✅ 现在即可执行）

1. `dotnet build ElPlus.sln -c Release -warnaserror`（或只构建 `tools\ElPlus.Mcp`）；
2. 按「客户端接入矩阵」写入工作区或用户配置，指向绝对路径；
3. 用「第 9 节验收清单」确认 9 个工具与资源可见；
4. 团队共享时把 `dotnet publish` 输出目录放到只读共享位置，客户端配置统一指向该目录，升级即替换目录并重启会话。

### 阶段 2：分发与零配置（⏳ 待排期）

- 提供配置生成能力（例如 `--print-config`）或模板脚本，自动填入构建产物与仓库根绝对路径；
- 将 MCP 打包为 `dotnet tool` 或随 Release 附件提供发布压缩包，支持跨仓库安装；
- 在 `docs/MCP.md` 与客户端配置中统一版本号口径（`--version` 与 `Directory.Build.props` 同步）。

### 阶段 3：Agent 工作流增强（⏳ 待排期，保持只读边界）

- `prompts/list` 提供常用提示词模板（按规范新增控件、排查令牌硬编码、迁移 Element Plus 页面）；
- 资源变更通知与截图差异查询（例如按页面/主题对比基线）；
- 可选的受控写入工具必须单独做安全设计（默认不开启、显式授权、失败原子），不进入当前只读服务端。

## 6. Agent 使用闭环

推荐把 MCP 工具嵌入既有的「先查后写」流程：

1. **查 API**：`search_components`（关键词，可限定 `wpf` / `winforms`）→ `get_component`（完整成员、摘要、Demo 页入口）。
2. **查规范与令牌**：`search_docs` / `read_doc` 读取 `docs/STANDARDS.md`、`docs/THEMING.md`；`list_themes`、`list_tokens`（`core` / `color` / `component`）确认语义令牌与组件令牌键。
3. **查 Demo**：`get_demo_page` 按导航 key（如 `components`、`ai-m4`、`ai4`）读取 WPF / WinForms 示例源码。
4. **查视觉**：`list_screenshots` 过滤页面/主题 → `get_screenshot` 直接拿到基线 PNG（MCP `image` 内容）做视觉核对。
5. **实现与验证**：Agent 按仓库规则改代码，随后运行本地 `dotnet build`、定向测试与截图脚本；MCP 不替代这些验证步骤。
6. **闭环**：如改动公共 API 或基线，先运行 ApiGen / 重拍基线并提交，再重新构建或发布 MCP，使下次会话返回最新数据。

## 7. 安全与治理

- **只读**：全部工具只读，不提供写文件、执行命令或网络访问能力；
- **路径白名单**：文档仅允许根目录三份文档与 `docs/*.md`；Demo 与截图限制在 `src/` 与 `artifacts/`，拒绝绝对路径与 `.` / `..` 路径段；
- **进程隔离**：服务端由客户端以子进程方式拉起，仅通过 stdio 通信，诊断信息输出到 stderr；
- **客户端配置信任**：ZCode 等客户端会自动连接工作区 MCP 配置，只打开可信仓库；不要把密钥/token 写进配置文件或文档；
- **数据同源性**：控件目录来自 ApiGen 生成物，主题 / 核心令牌来自 `ElPlus.Core`；CI 的 ApiGen 新鲜度检查与 MCP 测试共同兜底；
- **脱离仓库降级**：找不到仓库根时，目录 / 主题 / 核心令牌工具仍可用，依赖源码 / 文档 / 截图的工具返回可读 `isError` 提示，不崩溃、不越权。

## 8. 运维与升级

| 场景 | 操作 | 验证 |
|---|---|---|
| 新增 / 修改公共 API | 运行 `dotnet run --project tools\ElPlus.ApiGen` → 提交生成物 → 重新 build / publish MCP | `dotnet test tests\ElPlus.Mcp.Tests`（搜索新控件可命中） |
| 修改 MCP 工具或协议 | 修改 `tools/ElPlus.Mcp` → 跑 MCP 测试 + 全量构建 | `--version`、`--list-tools`、客户端 `tools/list` |
| 更新文档 / Demo / 截图 | 无需重新编译（运行时读取），但需重启会话或重新读取资源 | `search_docs` / `get_demo_page` / `get_screenshot` 返回新内容 |
| 团队共享发布 | `dotnet publish tools\ElPlus.Mcp\ElPlus.Mcp.csproj -c Release -o <发布目录>`，替换共享目录 | 客户端重启后 `--version` 与工具列表正常 |
| 客户端报错 | 先在终端直接运行 `dotnet <DLL 路径> --stdio --root <仓库根>` 观察 stderr；按 `docs/MCP.md` 排障表定位 | `Failed` 状态恢复为已连接 |

## 9. 验证与验收清单

### 工程门禁

- [ ] `dotnet build ElPlus.sln --no-incremental -warnaserror`：0 警告 0 错误；
- [ ] `dotnet build ElPlus.sln -c Release --no-incremental -warnaserror`：0 警告 0 错误；
- [ ] `dotnet test tests\ElPlus.Mcp.Tests\ElPlus.Mcp.Tests.csproj`：12/12 通过；
- [ ] 全量回归：`tests\ElPlus.Tests`（含规范守卫）、`tests\ElPlus.WinForms.Tests` 双 TFM 通过；
- [ ] ApiGen 重跑后 `ElApiCatalog.g.cs` / `ElWinApiCatalog.g.cs` 无 diff。

### 客户端接入验收

- [ ] `dotnet <构建产物>/ElPlus.Mcp.dll --version` 输出当前版本（如 `ElPlus.Mcp 1.4.0`）；
- [ ] `--list-tools` 列出 9 个工具；
- [ ] 客户端 MCP 状态为已连接，工具列表出现 9 个 `search_components` / `get_component` / `get_demo_page` / `list_themes` / `list_tokens` / `search_docs` / `read_doc` / `list_screenshots` / `get_screenshot`；
- [ ] 资源列表包含 `elplus://catalog/wpf`、`elplus://catalog/winforms`、`elplus://themes`、`elplus://tokens` 与文档资源；
- [ ] `search_components` 搜 `Approval` 能返回 `ElApprovalCard`；
- [ ] `list_themes` 返回 13 套主题；`list_tokens` 的 `kind=color` 返回 `ElBrush*` / `ElColor*` 键；
- [ ] `get_screenshot` 传入 `129-ai-m4-light.png` 返回 `image/png` 内容；
- [ ] 脱离仓库（不传 `--root` 且不在仓库内启动）时，目录 / 主题 / 核心令牌仍可用，文档 / 截图工具返回明确 `isError`。

## 10. 风险与对策

| 风险 | 影响 | 对策 |
|---|---|---|
| 客户端用 `dotnet run` 首次编译超时 | 服务器显示 failed / 超时 | 预构建或 publish，配置指向 DLL / EXE；必要时把客户端超时调到 60000ms |
| 客户端配置字段不匹配（`servers` vs `mcpServers` vs `mcp.servers`，ZCode 严格 Schema） | 服务器未加载或被丢弃 | 按「客户端接入矩阵」使用对应顶层键；ZCode 只写受支持字段并检查 JSON |
| 工作区配置被用户级同名服务器覆盖 | 改了工作区无效果 | 检查 `~/.zcode/cli/config.json` 是否已有同名 `elplus`，改名或改用户级配置 |
| 指南中的 `<仓库根>` 占位符未替换 / 配置模板不展开 | 路径不存在、启动失败 | 配置里写绝对路径；`--root` 必须指向仓库根目录 |
| 读取源码 / 文档 / 截图时没有仓库根 | 对应工具返回 `isError` | 在客户端配置 `--root` 或设置 `ELPLUS_REPO_ROOT` |
| 公共 API 更新后忘记重跑 ApiGen | MCP 返回旧控件目录 | CI/release 的新鲜度检查拦截；发版前按「运维与升级」执行 |
| 视觉基线重拍后目录内容变化 | 截图列表与基线一致，但旧路径引用失效 | 用 `list_screenshots` 搜索最新文件名，基线随仓库版本管理 |
| 端口 / 网络暴露 | 无（stdio 子进程，不监听端口） | 保持 stdio 模式，不改为未授权的网络服务 |
