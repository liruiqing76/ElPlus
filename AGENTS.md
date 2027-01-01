# AGENTS.md · ElPlus 开发约束入口

> 本文件是 **所有开发的最高约束入口**（人、AI 协作者都适用）。动手前先读完本文件，再读 `docs/STANDARDS.md`。
> 与本文件冲突的写法一律视为错误；如需放宽某条，先在 `docs/STANDARDS.md` 的「变更记录」登记并说明理由。

## 项目一句话

ElPlus = Element Plus 风格的桌面组件库：.NET 侧拆成 `ElPlus.Core`（纯公共核心）、`ElPlus.Wpf`（WPF 完整实现）、`ElPlus.WinForms`（WinForms 原生自绘）；Qt 侧拆成 `ElPlus.Qt`（PySide6，Python）与 `ElPlus.QtCpp`（Qt 6 C++17 原生自绘）；ElDiary 为独立 CMake 项目 `src/ElDiary`（仅依赖 `ElPlusQt` 静态库，可单独构建与测试）。各端共享同一套设计令牌 / 主题 / 图标 / 语言包数据，**行为 / API 对齐 Element Plus，底层用各自 UI 框架的原生机制重新实现**（不是照搬 CSS/DOM）。
仓库根：本仓库根目录（唯一开发目录，不要再往别处复制代码）。

## 铁律（违反即返工）

1. **令牌是唯一外观来源。** 控件样式 / 模板里禁止出现颜色字面量（`#RRGGBB`、`White`、`Black`…），禁止写死字号、圆角、内边距、控件高度。
   - 颜色只引用语义令牌 `ElBrush*`（画刷）/ `ElColor*`（非画刷场景，如阴影颜色）；
   - 尺寸 / 圆角 / 间距 / 字号 / 动效 / 阴影只引用 `Primitives.xaml` 的标量令牌或 `ElComponentTokens.cs` 的组件令牌；
   - 尺寸三档：控件 `Size`（`ElSize?`，经 `ElSizeScope.AddOwner` 暴露，未设时继承 `ElSizeScope.Size`）；样式默认用 `*Default` 令牌，`Size=Small / Large` 的触发器只允许引用同后缀（`*Small` / `*Large`）的组件令牌，且三档令牌必须成组定义（详见 `docs/STANDARDS.md` §4.6）；
   - 新令牌必须在 `Primitives.xaml` 或 `ElComponentTokens.cs` 定义（别处定义 = 主题覆盖时直接抛错）；
   - 景深与表面层次：投影必须画在独立底层 Border（如 `PART_Shadow`）上，正文表面不得直接挂 `Effect`（避免文字发虚）；悬停/按下的抬升与回落通过切换组件阴影令牌完成，内沿高光与内阴影透明度只引用 `ElHighlightOpacity` / `ElHighlightSubtleOpacity` / `ElInsetShadowOpacity` 等令牌（详见 `docs/STANDARDS.md` §11）。
2. **令牌一律 `{DynamicResource ...}`。** 在 `Themes/**` 的样式 / 模板里引用令牌，禁止 `{StaticResource}`（运行时换主题不刷新）。`StaticResource` 只允许用于引用非令牌资源（样式键如 `ElPopupSurface`、图标 `x:Static`、几何、模板本身）。
3. **三级令牌方向不可逆：** 组件令牌默认值优先写 `ElTokenRef.To("...")` 别名指向全局令牌；不得让全局令牌反向依赖组件令牌。
4. **主题是数据，不是代码。** 新主题 / 换肤 = 写一个 `ElThemeDefinition`（`.WithToken` / `.WithColor` / `.WithPrimary` / `.WithStyles`），并 `ElThemes.Register`。禁止为某个主题改控件模板或加 `if (主题 == ...)`。
5. **状态×类型的颜色映射不能写死在 C# 里。** 应通过 XAML 模板触发器 / VisualState / 额外样式字典完成；C# 只负责状态、属性、命令、事件。
6. **Element Plus 对齐层的浮层只有一个出口：`OverlayManager`。** 对齐层控件内禁止 `new Window`、`Popup`、`MessageBox.Show`、`ToolTip` 独立窗口等；Tooltip / Popover / Dropdown / Select / Dialog / Drawer / Message 全部挂在 `OverlayManager`（基于窗口 `AdornerLayer`）。**WPF / Windows 原生能力单独放在 `src/ElPlus.Wpf/Native/`**（`ElWindow` / `ElWindowService`、`ElSystemMessage`、`ElSystemNotification`），可使用原生窗口、`MessageBoxW` 与系统通知，不经过 `OverlayManager`，不监听系统事件；对齐层控件不得反向依赖 `Native/`。**WinForms 侧对应约束**：`ElPlus.WinForms` 的浮层只能通过 `ElWinOverlayManager` 创建（`ElDialog` 也只是它的门面），`Controls/` 内禁止 `new Form` / `MessageBox.Show`；`ElPlus.Core` 不得引用 WPF / WinForms，`ElPlus.WinForms` 不得引用 WPF。**Qt 侧对应约束**：`ElPlus.Qt` 与 `ElPlus.QtCpp` 的浮层只能通过 `ElOverlayManager` 创建（`ElOverlay` 为 `Qt::Popup` 无边框顶层），控件库内禁止 `QMessageBox` / `QDialog` 等系统对话框绕过；文件/目录选择系统对话框（Qt `QFileDialog` 与 .NET 的 `OpenFileDialog` / `SaveFileDialog` / `OpenFolderDialog`）属于明确例外，仅允许由提供选择入口的控件（`ElUpload` / `ElPathPicker` / `ElRichText` 等）直接调用，详见 `docs/STANDARDS.md` §5.4。
7. **每个控件必须成套交付（缺一不可）：**
   - `src/ElPlus.Wpf/Controls/ElXxx.cs`（行为 + 依赖属性）
   - `src/ElPlus.Wpf/Themes/Controls/ElXxx.xaml`（隐式默认样式：`Style TargetType="{x:Type el:ElXxx}"`，**不带 x:Key**）
   - `src/ElPlus.Wpf/Themes/Foundation.xaml` 的 `MergedDictionaries` 里注册该样式字典
   - `src/ElPlus.Demo` 对应页面/区块（可交互示例 + XAML 片段）
   - `tests/ElPlus.Tests/ElXxxTests.cs`（模板装载 + 行为）
   - `ScreenshotRunner` 截图步骤（视觉类改动）
8. **模板部件用 `PART_` 常量。** `[TemplatePart(Name = PartXxx, Type = ...)]` 列出所有部件，`OnApplyTemplate` 里 `GetTemplateChild`；模板换载时必须先退订旧部件事件再绑定新部件。仅用于样式/触发器、无 C# 访问的纯视觉层（如景深的 `PART_Shadow` / `PART_Highlight` / `PART_Inset`）可保留 `PART_` 命名，但须在 XAML 顶部注释注明为模板内部视觉层。
9. **图标只能来自 `assets/icons`。** 通过 `tools/ElPlus.IconGen` 生成 `ElIcons.g.cs`（WPF）与 `ElWinIcons.g.cs`（WinForms 原始路径数据，由 `ElIcon` 解析缓存）；不要手改生成物，新增图标就放 SVG 再重新生成。
10. **库零第三方运行时依赖。** 不引入任何 UI 库 / 工具库进 `ElPlus.Wpf.csproj`；确实需要时先写进 `docs/STANDARDS.md` 的依赖登记表并说明理由。`ElPlus.Qt` 仅依赖 Python 标准库 + PySide6，`ElPlus.QtCpp` 库仅依赖 Qt 6 官方模块（Core / Gui / Widgets / Svg）+ C++ 标准库（ElDiary 应用另用官方 `Qt6::Sql` / `Qt6::PrintSupport`），均不引入第三方运行时依赖。参考其它库（HandyControl 等）只能参考思路，不得复制其代码。
11. **UI 线程假设。** 所有控件、主题、浮层 API 只在 UI 线程调用，不做跨线程同步；后台线程先 `Dispatcher.Invoke`。
12. **失败必须原子。** 任何主题 / 令牌 / 样式应用先完成全部校验（未知令牌、类型不符、别名环）再写入；抛异常时不得留下半应用状态。
13. **公共 API 必须有中文 XML 文档**（`GenerateDocumentationFile=true`，无参数名缩写、写清默认值和异常）；标识符英文、注释中文。
14. **破坏性变更要登记。** 公共类型 / 属性 / 令牌键的重命名、删除、语义变化，在 `docs/STANDARDS.md` 末尾「变更记录」追加一行并写明替代方案。

## 常用命令（在仓库根目录下）

```powershell
dotnet build ElPlus.sln                                   # 必须 0 错误 0 警告
dotnet test tests\ElPlus.Tests\ElPlus.Tests.csproj        # 全绿，含 StandardsGuardTests
dotnet test tests\ElPlus.WinForms.Tests\ElPlus.WinForms.Tests.csproj  # WinForms 测试（net9.0-windows + net48 双 TFM）
dotnet test tests\ElPlus.Mcp.Tests\ElPlus.Mcp.Tests.csproj  # MCP 协议 / 工具 / stdio 集成测试
dotnet test tests\ElPlus.DiaryDemo.Tests\ElPlus.DiaryDemo.Tests.csproj
python -X utf8 -m unittest discover -s tests\ElPlus.Qt.Tests -t tests\ElPlus.Qt.Tests  # ElQT（PySide6）测试
dotnet run  --project tools\ElPlus.Mcp -- --stdio       # 启动面向编码 Agent 的 MCP stdio 服务端
dotnet run  --project tools\ElPlus.ApiGen               # 重新生成控件 API 目录（Demo 页索引）
dotnet run  --project tools\ElPlus.IconGen -- assets\icons src\ElPlus.Wpf\Icons\ElIcons.g.cs src\ElPlus.WinForms\Icons\ElWinIcons.g.cs
dotnet run  --project tools\ElPlus.Scaffold -- ElTag --base ContentControl   # 生成控件三件套并注册 Foundation
src\ElPlus.Demo\bin\Debug\net9.0-windows\ElPlus.Demo.exe --screenshot artifacts\shots
src\ElPlus.DiaryDemo\bin\Debug\net9.0-windows\ElPlus.DiaryDemo.exe --screenshot artifacts\diary-shots
src\ElPlus.WeChatDemo\bin\Debug\net9.0-windows\ElPlus.WeChatDemo.exe --screenshot artifacts\wechat-shots   # 1 张

# ElPlus.QtCpp（Qt 6 C++17 / MinGW；本机 Qt 6.8.3 + MinGW 13.1）
cmake -S src\ElPlus.QtCpp -B src\ElPlus.QtCpp\build -G Ninja -DCMAKE_BUILD_TYPE=Debug `
  -DCMAKE_PREFIX_PATH=C:/Qt/6.8.3/mingw_64 -DCMAKE_CXX_COMPILER=C:/Qt/Tools/mingw1310_64/bin/g++.exe `
  -DELPLUS_QT_BUILD_DEMO=ON
cmake --build src\ElPlus.QtCpp\build
ctest --test-dir src\ElPlus.QtCpp\build --output-on-failure   # 3 套件（37 个测试函数；QtTest 汇总含 init/cleanup 为 43）
src\ElPlus.QtCpp\build\demo\ElPlusQtDemo.exe --screenshot artifacts\qtcpp-shots   # 58 张

# ElDiary（独立 CMake 项目，只构建 ElPlusQt 静态库依赖 + ElDiary 自身，不构建库 Demo / 库测试）
cmake -S src\ElDiary -B src\ElDiary\build -G Ninja -DCMAKE_BUILD_TYPE=Debug `
  -DCMAKE_PREFIX_PATH=C:/Qt/6.8.3/mingw_64 -DCMAKE_CXX_COMPILER=C:/Qt/Tools/mingw1310_64/bin/g++.exe
cmake --build src\ElDiary\build
ctest --test-dir src\ElDiary\build --output-on-failure   # 2 套件（30 个测试函数 / 30 项）
src\ElDiary\build\ElDiary.exe --screenshot artifacts\ediary-shots      # 13 张（eDiary 1:1 复刻）
src\ElDiary\build\ElDiaryMcp.exe                                       # ElDiary MCP stdio 服务端（读写 SQLite .db）
python -X utf8 tools\elqt_cpp_guard.py
python -X utf8 tools\elqt_cpp_coverage.py
```

Windows 下 git-bash 里路径按 `/d/...` 形式书写。

## 合并门槛（Definition of Done）

- [ ] `dotnet build ElPlus.sln`：0 error / 0 warning
- [ ] `dotnet test`：全部通过（`ElPlus.Tests` / `ElPlus.WinForms.Tests` 双 TFM / `ElPlus.DiaryDemo.Tests` / `ElPlus.Mcp.Tests`；守卫测试会拦住硬编码颜色、静态令牌引用、未注册样式、未成套的控件）
- [ ] `cmake --build src/ElPlus.QtCpp/build` + `ctest` 全绿 + `python -X utf8 tools/elqt_cpp_guard.py` / `elqt_cpp_coverage.py` 通过（Qt C++ 改动）；ElDiary 改动：`cmake --build src/ElDiary/build` + `ctest --test-dir src/ElDiary/build` 全绿（独立项目，不全量构建库 Demo / 库测试）；`python -X utf8 -m unittest discover -s tests/ElPlus.Qt.Tests -t tests/ElPlus.Qt.Tests`（Qt Python 改动）
- [ ] 新 / 改控件：有模板装载测试 + 至少 1 个行为测试 + Demo 示例 + 截图确认（深浅两套主题都看）
- [ ] 无 `TODO` / 调试输出 / 注释掉的死代码残留
- [ ] 公共 API 变更同步 XML 文档；破坏性变更已登记

## 文件地图

| 路径 | 职责（一句话） |
|---|---|
| `src/ElPlus.Wpf/Controls/` | 控件行为：依赖属性、状态、命令、事件（**不放视觉**） |
| `src/ElPlus.Wpf/Themes/Controls/` | 每个控件的默认样式与模板（**唯一放控件视觉的地方**） |
| `src/ElPlus.Wpf/Themes/Primitives.xaml` | 第一级令牌：字号、圆角、间距、控件高度、动效、阴影、字体 |
| `src/ElPlus.Wpf/Themes/Foundation.xaml` | 合并所有控件样式 + 通用样式（如 `ElPopupSurface`） |
| `src/ElPlus.Wpf/Theme/` | 调色板推导、主题定义、主题引擎、内置主题、`ElTheme` 入口 |
| `src/ElPlus.Wpf/Base/` | 跨控件能力：`ElSizeScope`、`ElValidate`、`ElConfig` |
| `src/ElPlus.Wpf/Overlay/` | 浮层系统：定位算法、Adorner 宿主、层级与关闭策略 |
| `src/ElPlus.Wpf/Native/` | WPF / Windows 原生能力：独立窗口、系统消息框、系统通知（独立于 OverlayManager） |
| `src/ElPlus.Wpf/Icons/` | `ElIcons.g.cs`（生成物）+ `ElIcons.cs`（门面） |
| `src/ElPlus.Core/` | 与 UI 无关的公共核心：令牌 / 调色板 / 主题规格、日期时间引擎、尺寸与浮层定位基础（WPF 与 WinForms 共享） |
| `src/ElPlus.WinForms/` | WinForms 原生重写：GDI+ 自绘控件、主题服务、`ElWinOverlayManager` 浮层、原生 Dialog（已完成 Phase 0–9：基础 / 展示 / 表单 / 浮层与容器 / 数据展示 / 高级输入 / 导航与补充 / 交互与编辑器 / 浮层与辅助 / 对齐与富文本，持续补齐） |
| `src/ElPlus.WinForms.Demo/` | WinForms Demo 与 `--screenshot artifacts\winforms-shots` 截图验证 |
| `tests/ElPlus.WinForms.Tests/` | WinForms STA 测试 + Core / WinForms 规范守卫 |
| `src/ElPlus.Demo/` | 可运行的文档应用 + 离屏截图验证（`--screenshot`） |
| `src/ElPlus.DiaryDemo/` | 用 ElPlus.Wpf 搭建的 eDiary 风格本地日记应用（示例实战 + 缺陷回归验证） |
| `tests/ElPlus.DiaryDemo.Tests/` | DiaryDemo 的存储 / ViewModel / 真实窗口交互测试 |
| `src/ElPlus.WeChatDemo/` | 用 ElPlus.Wpf 搭建的微信风格示例（客户端提效组件实战：会话列表 / 右键菜单 / 命令面板等；README / 基础测试 / `--screenshot artifacts\wechat-shots`） |
| `src/ElPlus.Qt/` | Qt（PySide6）原生自绘组件库 ElQT：121/121 WPF 真实控件覆盖、13 套主题、15 页 Demo、共享数据源 |
| `src/ElPlus.QtCpp/` | Qt 6 C++17 原生自绘组件库 ElPlus.QtCpp（静态库 `ElPlusQt` + 24 页 Demo + 3 套 QtTest（37 个测试函数 / 43 项，含真实鼠标 / 键盘功能测试）+ 58 张截图） |
| `src/ElDiary/` | ElDiary：独立 CMake 项目（仅依赖 `ElPlusQt` 静态库），用 ElPlusQt + C++17 1:1 复刻 eDiary 4.4.4（标题栏 / 菜单 / 导航 / 侧栏 / Word 风格富文本 + Markdown 双模式 / 默认格式工具栏（字体 / 字号下拉、A+ A-）/ 样式下拉 / 自定义工具栏 / 格式刷 / 简繁转换 / 图片编辑器 / Word 分页视图 / 农历与人生月历 / 纸纹与模板宏管理 / 大纲 / 附件 / 10 模板 / 6 皮肤 / 6 页面 / 日历备忘 / 打印预览 / 导出图片 PDF / **SQLite 本地存储（`.db`，字段级加密）** / 备份合并 / 文件夹同步 / 本地写作助手 / `ElDiaryMcp` + 2 套 QtTest（30 个测试函数 / 30 项）+ 内存预算与 `--memory-limit-mb` 硬限制 + 13 张截图） |
| `docs/COVERAGE-QTCPP.md` | ElPlus.QtCpp 与 WPF 121 控件覆盖对照（由 `tools/elqt_cpp_coverage.py` 生成） |
| `artifacts/qtcpp-shots/` | ElPlus.QtCpp Demo 基线截图（24 页 × 深浅 + 8 额外主题 + 浮层展示，共 58 张）；ElQT 基线在 `artifacts/qt-shots-demo/`（15 页 × 深浅 + Dialog 2 张，共 32 张）；ElDiary 基线在 `artifacts/ediary-shots/`（6 皮肤 + 6 页面 + 格式工具栏，共 13 张） |
| `artifacts/wechat-shots/` | 微信风格示例核对截图（`wechat-light.png`，1 张，不纳入 CI 视觉基线） |
| `tools/elqt_export.py` | 从 .NET / XAML 源数据导出 tokens.json / locales.json / icons.json 与 SVG 资源 |
| `tools/elqt_cpp_guard.py` | ElPlus.QtCpp 静态规范守卫（颜色字面量 / 系统对话框 / 调试残留 / 令牌键 / 颜色名） |
| `tools/elqt_cpp_coverage.py` | 生成 ElPlus.QtCpp 覆盖对照表并校验控件 / Demo / 渲染测试覆盖 |
| `tools/elqt_coverage.py` | 生成 ElQT（PySide6）与 WPF 覆盖对照表 `docs/COVERAGE.md` |
| `tools/parity-audit.ps1` | 生成/校验 `WinForms ↔ WPF` 行为级差异审计数据（`docs/PARITY-AUDIT.md`） |
| `tests/ElPlus.Tests/` | xUnit 测试 + 规范守卫（WPF / Core；含 Demo 交付守卫与 WeChatDemo 基础测试） |
| `tools/ElPlus.IconGen/` | 构建期工具：官方 SVG → WPF Geometry 源码 + WinForms 原始 path 数据 |
| `tools/ElPlus.ApiGen/` | 生成 WPF / WinForms Demo 的控件 API 目录（`Generated/ElApiCatalog.g.cs`、`ElWinApiCatalog.g.cs`） |
| `tools/ElPlus.Mcp/` | 面向编码 Agent 的 stdio MCP 服务端（只读暴露 API 目录 / 令牌 / 文档 / Demo 源码 / 截图，零第三方依赖） |
| `tests/ElPlus.Mcp.Tests/` | MCP 协议、工具、资源与 stdio 集成测试 |
| `tools/contact_sheet.py` | 把 `artifacts/shots` 的基线截图（当前 138 张）拼成带标签的总览图（`artifacts/m1-contact-sheet.png`） |
| `assets/icons/` | Element Plus 官方图标 SVG（MIT，保留 LICENSE） |

## 延伸阅读

- **`docs/STANDARDS.md`**：完整规范（令牌、控件、命名、C# / XAML 风格、测试、Demo、依赖、变更记录）
- **`docs/ROADMAP.md`**：长期规划（里程碑、范围分级、风险、发布节奏；「下一步做什么」看这里）
- **`docs/COMPARISON.md`**：Element Plus ↔ ElPlus 对照表（通用映射、控件 props 对照、差异与取舍、未交付清单）
- **`docs/PARITY.md`**：逐组件对齐缺口清单（按 M0–M5 排序的补充开发执行表）
- **`docs/BACKLOG.md`**：未交付清单（未实现组件、能力缺口、i18n / 可访问性 / 工程待办、已实现防误判清单）
- **`docs/IMPROVEMENT-CHECKLIST.md`**：开源对标改进检查清单（CI / NuGet / 命名空间 / 开发者体验 / WinForms 广度等，逐项验收打勾）
- **`docs/AOT.md`**：NativeAOT 兼容验证报告与 WinForms 零反射绑定指南（`ElPlus.Core` / `ElPlus.WinForms` 均启用 `IsAotCompatible=true`）
- **`docs/MCP.md`**：MCP Server 操作手册（快速开始、各客户端配置、9 个工具 / 资源参考、排障与安全约束）
- **`docs/MCP-INTEGRATION.md`**：MCP Server 集成方案（架构与数据流、客户端矩阵、分发形态、分阶段落地路线与验收清单）
- **`docs/COVERAGE-QTCPP.md`**：ElPlus.QtCpp ↔ WPF 控件覆盖对照（生成物，由 `tools/elqt_cpp_coverage.py` 生成）
- **`docs/COVERAGE.md`**：ElQT（PySide6）↔ WPF 控件覆盖对照（生成物，由 `tools/elqt_coverage.py` 生成）
- **`docs/PARITY-AUDIT.md`**：WinForms ↔ WPF 行为级差异审计（键盘/交互/属性缺口与闭环状态）
- **`docs/NET48.md`**：net48 双目标兼容说明与限制
- **`docs/CLIENT-COMPONENT-GAP-SDD.md`**：客户端常用组件缺口审核与 SDD 实现记录
- **`docs/AUDIT-2026-12-30.md`**：2026-12-30 全仓库代码审核报告（P1/P2/P3 问题与整改状态）
- **`docs/AUDIT-FIX-SDD.md`**：上述审核问题的 SDD 整改计划与执行日志
- **`src/ElPlus.QtCpp/README.md`**：ElPlus.QtCpp 构建 / 测试 / 截图 / 24 页 Demo / 架构与取舍
- **`src/ElDiary/README.md`**：ElDiary（eDiary 1:1 复刻，独立 CMake 项目）界面对照 / 功能 / 皮肤 / 构建 / 测试 / 截图与已知取舍
- **`src/ElPlus.Qt/README.md`**：ElQT（PySide6）安装 / 用法 / 主题 / 与 WPF 共享数据说明
- **`CHANGELOG.md`**：按里程碑记新增 / 破坏性变更 / 修复 / 已知取舍
- **`docs/RELEASE_NOTES_M1.md`**：M1（v0.2）变更说明（逐批控件、破坏性变更与迁移、修复、取舍、49 张截图索引、验证命令）
- `.editorconfig`：格式化与风格规则
- `tests/ElPlus.Tests/StandardsGuardTests.cs`：可执行的规范检查（规则改了记得同步这里）
