# ElPlus

![CI](https://github.com/liruiqing76/ElPlus/actions/workflows/ci.yml/badge.svg)
![.NET](https://img.shields.io/badge/.NET-9.0--windows%20%7C%20net48-512BD4)
![License](https://img.shields.io/badge/license-MIT-green)

Element Plus 风格的桌面组件库（.NET + Qt），零第三方运行时依赖。**行为 / API 对齐 Element Plus，底层用 WPF / WinForms / Qt 各自的原生机制重新实现。**

| WPF · Light | WPF · Dark |
|---|---|
| <img src="https://raw.githubusercontent.com/liruiqing76/ElPlus/main/artifacts/shots/01-overview-light.png" width="420" alt="WPF 浅色主题"/> | <img src="https://raw.githubusercontent.com/liruiqing76/ElPlus/main/artifacts/shots/02-overview-dark.png" width="420" alt="WPF 深色主题"/> |

| WinForms · Light | WinForms · Dark |
|---|---|
| <img src="https://raw.githubusercontent.com/liruiqing76/ElPlus/main/artifacts/winforms-shots/wf-01-overview-light.png" width="420" alt="WinForms 浅色主题"/> | <img src="https://raw.githubusercontent.com/liruiqing76/ElPlus/main/artifacts/winforms-shots/wf-02-overview-dark.png" width="420" alt="WinForms 深色主题"/> |

| Qt C++ · Light | Qt C++ · Dark |
|---|---|
| <img src="https://raw.githubusercontent.com/liruiqing76/ElPlus/main/artifacts/qtcpp-shots/01-overview-light.png" width="420" alt="Qt C++ 浅色主题"/> | <img src="https://raw.githubusercontent.com/liruiqing76/ElPlus/main/artifacts/qtcpp-shots/01-overview-dark.png" width="420" alt="Qt C++ 深色主题"/> |

仓库拆成以下可独立引用的实现：

| 工程 | 用途 | 引用方式 |
|---|---|---|
| `ElPlus.Wpf` | WPF 组件库（现有完整实现） | `dotnet add package ElPlus.Wpf` |
| `ElPlus.WinForms` | WinForms 原生自绘组件库（Phase 0–9 已交付，持续补齐） | `dotnet add package ElPlus.WinForms` |
| `ElPlus.Core` | 与 UI 无关的公共核心：令牌 / 调色板 / 日期时间 / 浮层定位 | 由上面两个包自动带入，也可单独引用 |
| `ElPlus.Qt` | Qt（PySide6）原生自绘组件库 ElQT（121/121 真实控件覆盖、13 套主题） | `pip install` / 直接 `import elqt` |
| `ElPlus.QtCpp` | Qt 6 C++17 原生自绘静态库 `ElPlusQt`（121/121 真实控件覆盖、24 页 Demo；ElDiary 实战应用为仓库外独立项目 `../ElDiary`（本机 `D:\code\ElDiary`）） | CMake `add_subdirectory` 后链接 `ElPlus::Qt` |

**目标框架**：`ElPlus.Wpf` 为 `net9.0-windows`；`ElPlus.Core` 与 `ElPlus.WinForms` 双目标 `net9.0` / `net9.0-windows` + `net48`，NuGet 会按项目的目标框架自动选取对应程序集（老项目 .NET Framework 4.8 可直接 `dotnet add package ElPlus.WinForms`，无需改动代码；net48 下多行 TextArea 的占位提示由 `WM_PAINT` 自绘兜底）。WinForms 测试工程同为 `net9.0-windows;net48` 双目标，CI 对两个分支各跑一遍全量测试。

- WPF 侧：132 个公开 `El*` 类型（121 个控件类 + 11 个模型 / 静态服务类型；`src/ElPlus.Wpf/Controls/` 共 126 个源文件，含 `ElDatePicker` 等 partial 拆分文件与 `ElTableRowsPanel` 内部辅助面板；按钮 / 表单 / 输入 / 选择 / 日期时间 / 浮层 / 反馈 / 表格 / 树 / 导航 / 数据展示 / 图表 / AI 场景 / 客户端提效组件 / 工业小件）
- WinForms 侧：119 个控件源文件（`src/ElPlus.WinForms/Controls/El*.cs`，含 2 个聚合文件与 `ElSelect` / `ElTable` / `ElTree` 等 partial 拆分文件；`Controls/` 共 123 个源文件，另含 `DatePanel` / `TimeSelector` / `SelectDropdownList` / `ModelDropdownList` 辅助面板），GDI+ 自绘，共享 13 套主题，浮层统一走 `ElWinOverlayManager`；已覆盖 Phase 0–9 并补齐矢量图标控件 `ElIcon`
- Qt 侧：`ElPlus.Qt`（PySide6，Python）与 `ElPlus.QtCpp`（Qt 6 C++17，静态库 `ElPlusQt`）均实现 121/121 WPF 真实控件对照（另 11 个模型 / 静态服务类型单列），复用同一套令牌 / 语言 / 图标数据；`ElPlus.QtCpp` 含 13 套主题、`ElOverlayManager` 浮层系统、24 页 Demo、3 套 QtTest（37 个测试函数 / 43 项）与 58 张 Demo 离屏截图；ElDiary（eDiary 1:1 复刻应用，6 皮肤 / 6 页面 / 13 张截图，完整本地功能：Word 风格富文本 + Markdown（含代码块语法高亮）、字体/颜色/行距/缩进、打印预览、导出图片 PDF、附件、日历备忘、SQLite 本地存储（`.db`，字段级加密）、备份合并、文件夹同步、本地写作助手、MCP 服务端 `ElDiaryMcp`）为仓库外独立 CMake 项目（本机 `D:\code\ElDiary`，相对本仓库 `../ElDiary`，仅依赖 `ElPlusQt`，2 套 QtTest 30 个测试函数 / 30 项）；`ElPlus.Qt` 含 15 页 Demo 与 32 张离屏截图，详见 [src/ElPlus.QtCpp/README.md](src/ElPlus.QtCpp/README.md)、[../ElDiary/README.md](../ElDiary/README.md) 与 [docs/COVERAGE-QTCPP.md](docs/COVERAGE-QTCPP.md)
- WPF 原生能力单独成模块：`ElWindow` / `ElWindowService`（独立窗口）、`ElSystemMessage`（Win32 系统消息框）、`ElSystemNotification`（Windows 系统通知）
- 三级设计令牌 + 运行时主题切换（内置 Light / Dark / Compact / Rounded / HighContrast / Ocean / Violet / Fluent / Midnight / Material / Carbon / Nord / Catppuccin，支持 JSON 导入导出）
- 浮层统一走 `OverlayManager`（基于窗口 `AdornerLayer`，不创建 `Popup` / `Window`）
- i18n（`ElLocale`：8 套内置语言包 `zh-CN` / `en-US` / `zh-TW` / `ja-JP` / `ko-KR` / `fr-FR` / `de-DE` / `es-ES`，可自定义）与 `ElConfigScope` 局部配置作用域
- UI 自动化（AutomationPeer）覆盖输入、选择、日期、菜单、对话框、表格、标签页、树、分页等主要控件
- AI 场景组件（M1 + M2 + M3 + M4）：输入与过程 —— `ElPromptComposer`（多行提示词输入 / 附件 chip / IME 安全 Enter 提交 / 流式停止）与 `ElReasoningTrace`（可折叠推理与执行轨迹、步骤状态语义色）；对话与核验 —— `ElChatStream`（流式消息 / 光标 / 失败重试 / 滚动跟随）、`ElToolCallCard`（工具调用入参 / 结果折叠与状态耗时）、`ElDiffView`（差异行高亮 / 逐块接受拒绝）、`ElCitationList`（编号 / 域名 / 摘要 / 点击事件）；产物与编排 —— `ElArtifactCard`（产物卡片：文件 / 图表 / 代码预览与导出事件）、`ElAgentPlan`（Agent 步骤计划 / 依赖 / 失败重试）、`ElContextMeter`（上下文用量计 / 阈值状态）、`ElModelPicker`（模型选择浮层 / 键盘选择）、`ElSuggestionChips`（快捷建议指令 / 点击事件）、`ElInlineAiToolbar`（文本内联 AI 操作条）；审批与执行闭环 —— `ElApprovalCard`（人工审批卡片：风险徽标 / 工具参数 / 允许本次 · 始终允许 · 拒绝）、`ElTerminalView`（终端输出视图：运行状态 / 退出码 / 分块追加 / 自动滚动）、`ElAgentTree`（多 Agent 协作树：层级缩进 / 展开收起 / 五态状态点）、`ElMarkdown` 流式增强（流式光标 / 代码块语言标签与复制事件），详见 [docs/AI-UI-PLAN.md](docs/AI-UI-PLAN.md)
- 微信风格示例（`src/ElPlus.WeChatDemo`）：用 `ElListBox` / `ElContextMenu` / `ElCommandPalette` 等客户端组件搭建的聊天壳层示例（示例项目，不计入核心包；说明与运行方式见 [src/ElPlus.WeChatDemo/README.md](src/ElPlus.WeChatDemo/README.md)，含基础测试与 `--screenshot artifacts\wechat-shots` 核对截图）
- 本地日记应用示例（`src/ElPlus.DiaryDemo`）：eDiary 风格本地日记工具，覆盖菜单 / 搜索 / 日历标记 / 标签 / 年-月-日记树 / 回收站 / 富文本与 Markdown 双编辑器 / 自动保存 / 明暗主题；富文本工具栏支持字号、文字颜色、链接与本地 / 剪贴板 / 远程图片附件（`attachments/<noteId>`），支持富文本 ⇄ Markdown 互转、HTML 导出与每篇笔记光标 / 滚动位置记忆，`--screenshot` 可输出 7 张验证截图
- MCP Server（`tools/ElPlus.Mcp`）：面向编码 Agent 的 stdio Model Context Protocol 服务端，只读暴露双端控件 API 目录、设计令牌 / 主题、规范文档、Demo 源码与视觉基线截图；零第三方运行时依赖，详见 [docs/MCP.md](docs/MCP.md)

## 三步接入（WPF）

> NuGet 包由 release 流水线按 tag 经 Trusted Publishing（OIDC）自动发布：`ElPlus.Core` / `ElPlus.Wpf` / `ElPlus.WinForms` 的 `1.4.0` 及后续版本可直接 `dotnet add package` 安装（含 `net48` 双目标）；也可从 [GitHub Releases](https://github.com/liruiqing76/ElPlus/releases) 手动获取 nupkg / snupkg。

```powershell
dotnet add package ElPlus.Wpf
```

```csharp
// App.xaml.cs
protected override void OnStartup(StartupEventArgs e)
{
    base.OnStartup(e);
    ElTheme.Apply();            // 1. 装载令牌与默认控件样式（Light）
    // ElConfig.DefaultLocale = ElLocale.EnUS;   // 可选：切换内置文案语言
}
```

```xml
<!-- 2. 任意 Window / UserControl 中直接使用
     （https://elplus.dev/wpf 是稳定 XML 命名空间，升级不改 XAML；
       旧写法 xmlns:el="clr-namespace:ElPlus;assembly=ElPlus.Wpf" 仍有效） -->
<Window xmlns:el="https://elplus.dev/wpf">
    <StackPanel Margin="24">
        <el:ElButton Type="Primary" Content="保存" />
        <el:ElInput Text="{Binding Name}" Placeholder="请输入名称" />
    </StackPanel>
</Window>
```

## WinForms 快速开始

```powershell
dotnet add package ElPlus.WinForms
```

```csharp
using ElPlus.WinForms;   // 控件、主题、浮层都在这一个命名空间

public partial class MainForm : Form
{
    public MainForm()
    {
        Text = "我的应用";
        Size = new Size(800, 600);
        ElWinThemeManager.Apply("Material");   // 内置 13 套主题，运行时随时切换

        var input = new ElInput { Placeholder = "请输入名称", Left = 24, Top = 24, Width = 220 };
        var button = new ElButton { Text = "保存", Left = 258, Top = 22 };
        button.Click += (_, _) => MessageBox.Show($"你好，{input.Text}");
        Controls.Add(input);
        Controls.Add(button);
    }
}
```

控件自动跟随主题切换（自绘 + 自动重绘）；浮层（Tooltip / Popover / Dialog / Drawer / Message 等）统一由 `ElWinOverlayManager` 托管，不创建独立窗体。

## Qt C++ 快速开始

```bash
cmake -S src/ElPlus.QtCpp -B src/ElPlus.QtCpp/build -G Ninja -DCMAKE_BUILD_TYPE=Debug \
  -DCMAKE_PREFIX_PATH=C:/Qt/6.8.3/mingw_64 \
  -DCMAKE_CXX_COMPILER=C:/Qt/Tools/mingw1310_64/bin/g++.exe \
  -DELPLUS_QT_BUILD_DEMO=ON
cmake --build src/ElPlus.QtCpp/build
# 运行 Demo 或离屏截图（58 张）
src/ElPlus.QtCpp/build/demo/ElPlusQtDemo.exe --screenshot artifacts/qtcpp-shots
```

ElDiary 为仓库外独立 CMake 项目（本机 `D:\code\ElDiary`，相对本仓库 `../ElDiary`），只构建 `ElPlusQt` 静态库依赖与 ElDiary 自身目标（不构建库 Demo / 库测试）：

```bash
cmake -S ../ElDiary -B ../ElDiary/build -G Ninja -DCMAKE_BUILD_TYPE=Debug \
  -DCMAKE_PREFIX_PATH=C:/Qt/6.8.3/mingw_64 \
  -DCMAKE_CXX_COMPILER=C:/Qt/Tools/mingw1310_64/bin/g++.exe
cmake --build ../ElDiary/build
# 运行 ElDiary（eDiary 1:1 复刻）或离屏截图（13 张）
../ElDiary/build/ElDiary.exe
../ElDiary/build/ElDiary.exe --screenshot ../ElDiary/artifacts/ediary-shots
```

最小用法：在 `CMakeLists.txt` 中 `add_subdirectory(src/ElPlus.QtCpp)` 后 `target_link_libraries(app PRIVATE ElPlus::Qt)`，代码中 `ElTheme::apply("Light")`，然后使用 `ElButton` / `ElInput` / `ElTable` 等控件；浮层统一通过 `ElOverlayManager` 管理。完整说明见 [src/ElPlus.QtCpp/README.md](src/ElPlus.QtCpp/README.md)。

## 主题与语言

```csharp
ElTheme.ApplyTheme("Dark");                  // 内置主题切换
ElTheme.SetPrimaryColor(ElPalette.FromHex("#722ED1"));

// 自定义主题：数据即主题
var brand = ElThemes.Light
    .WithPrimary(ElPalette.FromHex("#0E7C86"))
    .WithToken("ElCornerRadiusBase", 8d);
ElThemes.Register(brand);
ElTheme.ApplyTheme("brand");

// JSON 导入导出
var json = ElThemeSerializer.Serialize(brand);
ElThemes.Register(ElThemeSerializer.Deserialize(json));
```

```xml
<!-- 局部作用域：覆盖全局语言 / 主题，沿子树继承 -->
<StackPanel el:ElConfigScope.Locale="{x:Static el:ElLocale.EnUS}"
            el:ElConfigScope.Theme="{x:Static el:ElThemes.Compact}"
            el:ElSizeScope.Size="Small">
    <el:ElPagination Total="120" />
</StackPanel>
```

```csharp
// WinForms：8 套语言包，与 WPF 共用同一份文案数据（ElPlus.Core.ElLocaleData）
ElWinLocale.Apply("en-US");                  // 未知标识回落到 zh-CN
ElWinLocale.Apply(ElWinLocale.ZhCN.With(("el.common.empty", "空空如也")));
ElWinLocale.Reset();
```

详见 [docs/THEMING.md](docs/THEMING.md)。

## MCP Server（给编码 Agent 用）

仓库内置独立的 stdio MCP 服务端 `tools/ElPlus.Mcp`，零第三方运行时依赖，提供 9 个只读工具（控件 API 搜索 / 详情、主题、令牌、文档检索 / 读取、Demo 源码、基线截图列表 / 图片）与 4 个目录 / 主题 / 令牌资源；MCP 客户端（ZCode / Claude Desktop / Claude Code / Cursor / VS Code / Codex 等）指向 `ElPlus.Mcp.dll --stdio --root <仓库根>` 即可使用。完整工具表、资源 URI、客户端配置、排障与安全约束见操作手册 [docs/MCP.md](docs/MCP.md)；客户端接入矩阵、分发形态与分阶段落地路线见集成方案 [docs/MCP-INTEGRATION.md](docs/MCP-INTEGRATION.md)。

## 文档

| 文档 | 内容 |
|---|---|
| [docs/THEMING.md](docs/THEMING.md) | 如何做一套自己的主题（令牌体系、派生、JSON、局部作用域） |
| [docs/MIGRATION.md](docs/MIGRATION.md) | 0.x → 1.0 迁移与 API 冻结说明 |
| [docs/PERFORMANCE.md](docs/PERFORMANCE.md) | 性能基准与预算（主题切换、虚拟化表格 / 树） |
| [docs/AOT.md](docs/AOT.md) | NativeAOT 兼容验证报告与 WinForms 零反射绑定指南 |
| [docs/NET48.md](docs/NET48.md) | net48 与 net9 的行为差异、已知限制与验证方式 |
| [docs/BACKLOG.md](docs/BACKLOG.md) | 未交付清单（未实现组件、能力缺口、i18n / 可访问性 / 工程待办） |
| [docs/PARITY-AUDIT.md](docs/PARITY-AUDIT.md) | WinForms ↔ WPF 对齐缺口统计（可执行脚本口径，已清零至 0 / 0） |
| [docs/IMPROVEMENT-CHECKLIST.md](docs/IMPROVEMENT-CHECKLIST.md) | 开源对标改进清单（CI / 分发 / 开发者体验，逐项验收打勾） |
| [docs/STANDARDS.md](docs/STANDARDS.md) | 开发规范（令牌、控件、测试、依赖、变更记录） |
| [docs/COMPARISON.md](docs/COMPARISON.md) | Element Plus ↔ ElPlus 对照表 |
| [docs/AI-UI-PLAN.md](docs/AI-UI-PLAN.md) | AI 场景界面元素方案（M1 / M2 / M3 / M4 已交付） |
| [docs/MCP.md](docs/MCP.md) | ElPlus MCP Server 操作手册（快速开始、客户端配置、9 个工具 / 资源参考、排障与安全约束） |
| [docs/MCP-INTEGRATION.md](docs/MCP-INTEGRATION.md) | ElPlus MCP Server 集成方案（架构与数据流、客户端矩阵、分发形态、分阶段路线与验收清单） |
| [docs/COVERAGE-QTCPP.md](docs/COVERAGE-QTCPP.md) | ElPlus.QtCpp ↔ WPF 121 控件覆盖对照（生成物） |
| [src/ElPlus.WeChatDemo/README.md](src/ElPlus.WeChatDemo/README.md) | 微信风格示例说明（结构 / 颜色约定 / 测试与截图） |
| [src/ElPlus.QtCpp/README.md](src/ElPlus.QtCpp/README.md) | ElPlus.QtCpp（Qt 6 C++）构建 / 测试 / 截图 / 架构说明 |
| [../ElDiary/README.md](../ElDiary/README.md) | ElDiary（仓库外独立项目，本机 `D:\code\ElDiary`）：用 ElPlusQt + C++17 1:1 复刻 eDiary 4.4.4（界面 / 功能 / 皮肤 / 构建 / 截图） |
| [docs/ROADMAP.md](docs/ROADMAP.md) | 路线图与里程碑 |
| [CHANGELOG.md](CHANGELOG.md) | 版本更新日志 |

## 本地构建与验证

```powershell
dotnet build ElPlus.sln                                   # 0 错误 0 警告
dotnet test ElPlus.sln                                    # WPF / WinForms / DiaryDemo / MCP 全量测试（含规范守卫与性能基准）
dotnet pack src\ElPlus.Wpf\ElPlus.Wpf.csproj -c Release           # 生成 NuGet 包（lib + XML 文档 + README + LICENSE + THIRD-PARTY-NOTICES + 图标）
dotnet run --project src\ElPlus.Demo                      # 运行 WPF 文档站 / 示例应用
src\ElPlus.Demo\bin\Debug\net9.0-windows\ElPlus.Demo.exe --screenshot artifacts\shots
dotnet run --project src\ElPlus.WinForms.Demo             # 运行 WinForms 原型 Demo
src\ElPlus.WinForms.Demo\bin\Debug\net9.0-windows\ElPlus.WinForms.Demo.exe --screenshot artifacts\winforms-shots
src\ElPlus.WeChatDemo\bin\Debug\net9.0-windows\ElPlus.WeChatDemo.exe --screenshot artifacts\wechat-shots
dotnet test tests\ElPlus.Tests\ElPlus.Tests.csproj
dotnet test tests\ElPlus.WinForms.Tests\ElPlus.WinForms.Tests.csproj
dotnet test tests\ElPlus.DiaryDemo.Tests\ElPlus.DiaryDemo.Tests.csproj
dotnet test tests\ElPlus.Mcp.Tests\ElPlus.Mcp.Tests.csproj
python -X utf8 -m unittest discover -s tests\ElPlus.Qt.Tests -t tests\ElPlus.Qt.Tests
cmake --build src\ElPlus.QtCpp\build                            # Qt 6 C++（先按 README 配置）
ctest --test-dir src\ElPlus.QtCpp\build --output-on-failure
cmake -S ..\ElDiary -B ..\ElDiary\build -G Ninja -DCMAKE_BUILD_TYPE=Debug -DCMAKE_PREFIX_PATH=C:/Qt/6.8.3/mingw_64 -DCMAKE_CXX_COMPILER=C:/Qt/Tools/mingw1310_64/bin/g++.exe
cmake --build ..\ElDiary\build
ctest --test-dir ..\ElDiary\build --output-on-failure
..\ElDiary\build\ElDiary.exe --screenshot ..\ElDiary\artifacts\ediary-shots
python -X utf8 tools\elqt_cpp_guard.py
python -X utf8 tools\elqt_coverage.py
python -X utf8 tools\elqt_export.py
```

## 许可

- 代码：MIT，见 [LICENSE](LICENSE)。
- 第三方声明：随 NuGet 包分发，见 [THIRD-PARTY-NOTICES.txt](THIRD-PARTY-NOTICES.txt)。
- 图标：来自 [Element Plus Icons](https://github.com/element-plus/element-plus-icons)，MIT，见 [assets/icons/LICENSE](assets/icons/LICENSE)。
