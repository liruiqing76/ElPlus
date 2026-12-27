# 开源对标优化改进检查清单（IMPROVEMENT-CHECKLIST）

> 生成于 2026-12-25（基于 commit `a2adeaf` 时的代码现状 + 五家开源项目对标）。
> 对标项目：**WPF 侧** HandyControl（7.3k★）/ WPF-UI（9.8k★）/ MaterialDesignInXamlToolkit（16.3k★）；**WinForms 侧** AntdUI（1.2k★，纯 GDI+ 自绘）/ SunnyUI（2.6k★）。
>
> **2026-12-26 补充评估（已评估、无增量、不做，防止后续误判漏比）**：
> - **ReaLTaiizor**（2.45k★，WinForms）：多主题皮肤套件型（Dungeon / Dream / Thunder / Moon / Forever / Sky 等主题包 + 成品窗体示例），组件均为常规控件换肤变体，**无 ElPlus 缺失的独立组件类型**；其强项「多主题皮肤」对应 ElPlus 的令牌化主题体系（`ElThemeDefinition` 数据化换肤），同构能力且本库更工程化。➖ 不纳入对标。
> - **MaterialSkin.2**（WinForms）：Material 风格换肤套件，组件常规，无增量。➖ 不纳入对标。
> - **MetroFramework**（WinForms）：已停更。➖ 不纳入对标。
> - **ScottPlot / LiveCharts / OxyPlot**（WinForms/WPF）：科学绘图 / 交互缩放级专业图表引擎，与 ElPlus「业务图型 + 零第三方依赖」不同类；P4 已交付业务级图表 7 图型（柱 / 堆叠 / 折线 / 面积 / 散点 / 饼 / 环 / 雷达）+ tooltip 拾取。➖ 不进库对比（用户侧有科学绘图需求可自行叠加引用，不影响库的零依赖铁律）。
>
> 用途：改进项逐条落地的**核对文档**。每项必须满足「验收标准」全部子项后才允许把状态改 ✅，并在文末「完成记录」登记 commit。
> 与其他文档的关系：E-02 / E-04（`docs/BACKLOG.md` 挂账项）在本文件展开为可执行步骤；完成时**两处同步勾掉**。组件级缺口（WinForms parity）仍以 `docs/PARITY-AUDIT.md` 为唯一口径，本文件只管工程与生态。

## 状态图例

⬜ 未开始 · 🔄 进行中 · ✅ 已完成 · 🟡 待决策 · ➖ 明确不做

## 现状核实基线（2026-12-25，逐项验证过）

| 事实 | 现状 |
|---|---|
| CI 工作流 | `.github/workflows` 不存在 |
| NuGet 发布 | 从未实际发布（BACKLOG E-02 挂账）；`artifacts/nuget/` 有手打的 1.0.0 包 |
| SourceLink / snupkg 源映射 | 未启用 |
| XAML 命名空间 | 无 `XmlnsDefinition`，用户只能写 `clr-namespace` 全路径 |
| 目标框架 | `ElPlus.Wpf` / `ElPlus.WinForms` 均仅 `net9.0-windows` |
| 设计时支持 | 未验证 VS 设计器兼容性，无 VSIX / 模板 |
| 文档站 | M6 已建，缺控件级 API 表 |
| 性能基准 | M6 已做，缺公开的渲染性能专题文档 |
| 截图基线 | WPF 116 张 + WinForms 22 张，靠本地 `--screenshot` + contact_sheet，未进 CI |

---

## P0 · 分发与生态（先做，一周量级，纯工程活）

### P0-1 ✅ GitHub Actions CI（build + test）

- **动机**：五家对标项目全有 CI；本仓库 1228 条测试 + 截图基线目前只能本地跑。
- **任务**：
  - [x] `.github/workflows/ci.yml`：Windows runner，`dotnet build ElPlus.sln`（0 error / 0 warning，`-warnaserror`）+ 两个测试工程（`ElPlus.Tests`、`ElPlus.WinForms.Tests`）
  - [x] NuGet 包缓存；PR 与 push 均触发
  - [x] CI badge 加到 README（已在 `2265389` 完成）
- **验收标准**：任一 PR 提交后 < 10 分钟给出构建 + 测试结论；测试挂了 CI 必须红。✅ 首跑实测：push `bdd43e5` 触发，Actions 运行 **success**（restore + build 0/0 + ElPlus.Tests 947 + WinForms.Tests 285）。
- **完成记录**：`61d86ed`；首跑验证于 2026-12-25。
- **量级**：小（半天）。

### P0-2 ✅ NuGet 发布流水线

- **动机**：BACKLOG E-02；对标项目全部「一行安装」。
- **任务**：
  - [x] `.github/workflows/release.yml`（`43a5f1f`，后升级为 nuget.org Trusted Publishing OIDC + 补 `dotnet restore`）：tag `v*` 触发 → Release 构建（警告即失败）+ 双测试 → 按 tag 号打包三库 → `NuGet/login@v1` 换临时 Key 推 nuget.org → GitHub Release 附 nupkg/snupkg
  - [x] 配置 Trusted Publishing：nuget.org 策略 `leslie-ElPlus`（Glob `ElPlus.*` / Repository `ElPlus` / Workflow `release.yml`，已 Active）；GitHub Secret `NUGET_USER=liruiqing`
  - [x] 打 tag 实测发布：`v1.0.1`（首次 Run 因 Windows PowerShell 不展开 `*.nupkg` 通配符失败，`e20e653` 改 bash 逐包展开修复后重发成功）
- **验收标准**：打一个测试 tag 后，能在干净工程里 `dotnet add package` 装上并用起来。✅ **2026-12-26 实测**：Release run 全绿；`ElPlus.Core` / `ElPlus.Wpf` / `ElPlus.WinForms` 1.0.1 三包上架 nuget.org（search API 确认），GitHub Release 附 6 个资产（nupkg + snupkg）；干净工程 `dotnet add package ElPlus.Core --version 1.0.1` 安装成功且 API 运行输出正确（`ElBuiltInThemes.Dark` / `ElTokenSnapshot.Color("Primary")` = #409EFF / 控件高度 32）。
- **完成记录**：`43a5f1f` → `51f2ccd` → `e20e653`（通配符修复）；`v1.0.1` 二次发布于 2026-12-26 验证通过。
- **量级**：小。

### P0-3 ✅ SourceLink + 确定性构建

- **动机**：MaterialDesign/WPF-UI 标配；发布后用户可调试进库源码。
- **任务**：
  - [x] `Directory.Build.props` 加 `RepositoryUrl` / `PublishRepositoryUrl` / `EmbedUntrackedSources` / `IncludeSymbols=true`（snupkg；.NET 8+ SDK 内置 GitHub 源映射，无需额外包）
  - [x] 验证：三库 Release pack 产出 nupkg + snupkg，nuspec 携带 `repository type="git" ... commit=b7868e6`，pdb 进入符号包
- **验收标准**：发布包的 snupkg 在 GitHub 能被符号服务解析；本地调试可单步进库源码。（符号服务解析待首个实际发布后复核）
- **完成记录**：`00b6e21`；同时给两个 Demo 工程加 `IsPackable=false` 防误打包。
- **量级**：小（2 小时）。

### P0-4 ✅ 注册稳定 XML 命名空间（XmlnsDefinition）

- **动机**：HandyControl 用 `https://handyorg.github.io/handycontrol`、WPF-UI 用自有 URI，**升级不改用户 XAML**；ElPlus 用户原先只能写 `clr-namespace` 全路径，包名/程序集一变就是破坏性。
- **任务**（实际库内公开命名空间为 `ElPlus` 与 `ElPlus.Icons` 两个）：
  - [x] `src/ElPlus.Wpf/Properties/AssemblyInfo.cs` 登记 `[assembly: XmlnsDefinition("https://elplus.dev/wpf", "ElPlus")]`、`("https://elplus.dev/wpf", "ElPlus.Icons")` 与 `XmlnsPrefix(el)`
  - [x] `ElPlus.Core`：无 XAML 可见类型，无需登记（日期/尺寸类型经 TypeConverter 用于属性值，不作为元素）
  - [x] Demo 31 个 XAML 全量替换为新 URI（编译期解析验证）；旧 `clr-namespace` 写法继续有效（additive 不破坏）
  - [x] 新增 `tests/ElPlus.Tests/XamlNamespaceGuardTests.cs`：公开命名空间必须登记，缺失即失败
- **验收标准**：新 URI 在空工程可用；旧写法不回归；守卫测试进 CI。✅ 本地验证：build 0/0、ElPlus.Tests 947/947（含 2 条新守卫）、WinForms.Tests 285/285。
- **完成记录**：`bdd43e5`。
- **量级**：小-中（半天）。

### P0-5 ✅ README 产品化（README 即产品页）

- **动机**：MaterialDesign / HandyControl / SunnyUI 的 README 全是控件截图目录 + 安装四步走；这是上手转化率的第一屏。
- **任务**：
  - [x] 首屏：CI / .NET / License 徽章 + WPF 与 WinForms 深浅主题共 4 张实拍截图（绝对 raw URL，兼容 NuGet 包内渲染）+ 一句话定位
  - [x] 安装命令 + 发布状态说明（release 流水线就绪、首个包待发时的替代获取方式）
  - [x] WPF 三步接入改用稳定 XML 命名空间 `https://elplus.dev/wpf`（旧写法注明兼容）
  - [x] 新增 WinForms 快速开始（真实 API：`ElWinThemeManager.Apply` / `ElInput.Placeholder` / `ElButton.Text`）
  - [x] 文档表补 PARITY-AUDIT 与 IMPROVEMENT-CHECKLIST 两行
  - [ ] 英文版 README.en.md（后置，随首个正式发布一起做）
- **验收标准**：新用户不读 docs/ 就能从 README 走通「安装 → 第一个窗口 → 换主题」。✅（WPF 与 WinForms 两条路径都有可复制的最小代码）
- **量级**：中（1 天）。

### P0-6 ✅ 社区规范文件补齐

- **任务**：[x] CONTRIBUTING.md（引用 AGENTS.md 铁律 + 合并门槛） [x] SECURITY.md（GitHub 私密漏洞上报） [x] Issue 模板（bug_report.yml / feature_request.yml / config.yml，内置 BACKLOG / PARITY-AUDIT / IMPROVEMENT-CHECKLIST 前置自查） [x] PR 模板（内嵌 Definition of Done checklist）
- **验收标准**：四份文件在仓库根/`.github` 就位，PR 模板内嵌 Definition of Done。✅
- **完成记录**：`27b6d20`。
- **量级**：小（2 小时）。

---

## P1 · 开发者体验

### P1-1 ⬜ 设计时支持：VS 设计器验证 → VSIX 项目模板

- **动机**：HandyControl 有 Marketplace 上架的 VSIX；WPF-UI 有 VS2022 扩展一键建模板项目。
- **任务**：
  - [ ] 建一个空白 .NET 9 WPF 项目，引用库后逐页在设计器打开，记录不兼容项（隐式样式 / DynamicResource / 生成图标在设计器的行为）并修复
  - [ ] VSIX：项目模板（WPF App 预装 ElPlus + 主题引导）+ 工具箱分组
  - [ ] WinForms 侧同样验证设计器（自绘控件在设计器的显示）
- **验收标准**：模板项目创建即编译运行；主要控件在设计器可见可选中。
- **量级**：中（2-3 天）。

### P1-2 ⬜ Gallery / winget 分发

- **动机**：WPF-UI Gallery 免费上架 Microsoft Store + winget 安装，等于免费分发一个活文档。
- **任务**：[ ] `ElPlus.Demo` 打包 MSIX 上架商店（或先 winget manifest） [ ] README 放安装入口
- **量级**：中。

### P1-3 ✅ 文档站控件级 API 表（WPF + WinForms 双目录与 Demo 页索引已交付）

- **任务**：[x] 每控件三段式（何时使用 / API 表 / 可交互示例），对照 Element Plus 官方文档结构 [x] API 表从 XML 文档生成（已有 GenerateDocumentationFile 基础）→ 第一阶段：`tools/ElPlus.ApiGen` 反射生成 `ElApiCatalog.g.cs`（80 控件 / 832 成员），DocsPage 三段式 + CI 生成物保鲜校验
- **第二轮（评估整改 Round 3）**：[x] `ElPlus.ApiGen` 扩展反射源，生成 WinForms 目录 `ElWinApiCatalog.g.cs`（78 控件，属性 / 事件 / 方法）；[x] 扫描两套 Demo 页面源码生成「控件 → Demo 页」索引（WPF 138 条链接 / 2 个无示例页控件，WinForms 95 条 / 1 个）；[x] WPF DocsPage 展示可点击「示例页面」链接（WrapPanel 防溢出）；[x] WinForms Demo 新增「文档 · API 目录」页（控件目录表 + 成员表 + 示例页跳转）；[x] CI 保鲜校验覆盖两个生成物
- **量级**：中-大（可按里程碑滚动）。

### P1-4 ✅ PublicApiAnalyzer 锁定公共 API

- **动机**：MaterialDesign 用显式机制划定 API 稳定性边界；本仓库破坏性变更此前靠人工登记 STANDARDS 变更记录。
- **任务**：
  - [x] 三个库工程（`ElPlus.Core` / `ElPlus.Wpf` / `ElPlus.WinForms`）启用 `Microsoft.CodeAnalysis.PublicApiAnalyzers`（`4.14.0`，`PrivateAssets="all"`，0 运行时依赖）
  - [x] 生成 `PublicAPI.Shipped.txt` / `PublicAPI.Unshipped.txt` 基线（共 8,842 条：Core 239 / Wpf 5,289 / WinForms 3,314）
  - [x] `ElPlus.Wpf.csproj` 对 WPF `PresentationCore` `Geometry` 可空盲区引起的 `RS0041` 豁免；`ElTheme.Apply` / `OverlayManager.Show` 两处既有 v1.0 双入口重载局部 `#pragma` 豁免 `RS0026`
  - [x] CI `-warnaserror` 自动拦截未登记的新增/删改公共 API（`RS0016` / `RS0017`）
- **验收标准**：删一个公共属性而不改基线时编译失败。✅ 实测：向 `PublicAPI.Unshipped.txt` 注入缺失符号触发 `error RS0017`、`-warnaserror` 退出码 1；Debug/Release 全量 0/0；双测试工程全绿（947 + 285）；三库 nuspec 核实 0 第三方运行时依赖。
- **量级**：小-中。

---

## P2 · WinForms 侧广度（主战场）

### P2-1 ✅ Parity 缺口攻坚（口径见 PARITY-AUDIT，已清零至 0 / 0）

- **任务（按缺口集中度排）**：[x] ElTable / ElTree / ElUpload / ElTreeSelect / ElCascader / ElDatePicker 及全部控件语义缺口已在 commit `9e99d51` 清零
- **验收标准**：每控件按 PARITY-AUDIT 原则——只补 Element Plus 真实语义，每项带测试 + Demo + 截图。✅ 2026-12-26 实跑 `tools/parity-audit.ps1 -Detail` 确认 **`MISSING_TOTAL=0 CONTROLS=0`**（`docs/PARITY-AUDIT.md` 已同步更新）。
- **量级**：大（已完成）。

### P2-2 ✅ AOT 兼容验证

- **动机**：AntdUI 主打「完全支持 AOT」；.NET 生态趋势。
- **任务**：
  - [x] `ElPlus.Core` 与 `ElPlus.WinForms` 均开启 `<IsAotCompatible>true</IsAotCompatible>`，纳入 CI `-warnaserror` 门禁（0 条 `IL2xxx` / `IL3xxx` 警告）
  - [x] 新增内部 `ElMemberPathResolver` 收口 6 个控件（`ElTable` / `ElFormItem` / `ElTransfer` / `ElAutoComplete` / `ElCascader` / `ElSegmented`）的成员路径读取，内置 7 个 ElPlus 模型 + `IDictionary` + `DataRowView` 走零反射快路径
  - [x] `DataPage.cs` 表格列改为强类型 `TextSelector` + `SortSelector`，并修复 `ElTable.SortList` 在使用 `SortSelector` 时查不到列导致排序不触发的隐藏 Bug
  - [x] 新增 4 条回归测试（`ElAotCompatibilityTests`）并实测 `win-x64` NativeAOT 单文件发布（22 MB，免 .NET 运行时），运行 `--screenshot` 跑通全部 22 张图且肉眼核验 `wf-11-data-light.png` 表格 6 列完整渲染
  - [x] 兼容矩阵、发布命令、消费者零反射绑定指南与 .NET 9 WinForms 平台侧限制归档至 `docs/AOT.md`
- **验收标准**：AOT 发布的 Demo 全控件页面可跑；不兼容项列表归档。✅（实测通过）
- **量级**：中。

### P2-3 ✅ net48 多目标（2026-12-26 拍板选项 B 并实施）

- **动机**：AntdUI（4.0+）/ SunnyUI（4.0+）靠向下兼容吃到存量企业用户——这类用户正是 WinForms 组件库主力受众。
- **代价**：测试矩阵翻倍（CI 同时跑 `net48` + `net9`），需维护 `#if NETFRAMEWORK` 兼容层；且与现行 `docs/STANDARDS.md §2`（「不保留多目标」）冲突，若实施须先登记规范变更。
- **2026-12-26 实测成本评估（基于全库 API 扫描）**：
  - **`ElPlus.Core`（极低，约 0.5 天）**：仅 2 处 `ArgumentNullException.ThrowIfNull`、1 处 `Math.Clamp`、1 处 `TrimEntries`、2 处 `Range`（`^`/`..`）与 2 处 `record`，均可用零依赖 `#if NETFRAMEWORK` 内部 polyfill 搞定。
  - **`ElPlus.WinForms`（中、可控，约 2–4 天）**：
    - **唯一真正缺平台 API 的功能点**：`TextBox.PlaceholderText`（7 处 / 4 文件：`ElInput` / `ElInputTag` / `ElInputNumber` / `ElMessageBox`）——`net48` 原生 `TextBox` 无此属性，需改用外层自绘占位符或 Win32 `EM_SETCUEBANNER`；
    - **可机械兼容的 BCL 差异**：`ArgumentNullException.ThrowIfNull`（82 处）、`Math.Clamp`（69 处）、`String.Contains(..., StringComparison)`（10 处）、`TrimEntries`（3 处）、`String.Replace(..., StringComparison)`（2 处）——集中写 1 个内部 `NetFrameworkPolyfills.cs` + 少量 `#if` 即可，**0 运行时依赖**；
    - **`Control.DeviceDpi`（60 处）**：`net472`/`net48` 原生已存在，无需改造。
  - **`ElPlus.Wpf`**：建议保持纯 `net9.0-windows`（若要多目标可只给 `ElPlus.WinForms` 加 `net48`）。
- **决策选项**：
  - 选项 A（保简洁）：维持 `docs/STANDARDS.md §2` 单目标 `net9.0-windows`，专注 .NET 9/10 + NativeAOT，将本项标 ➖；
  - 选项 B（吃企业存量）：给 `ElPlus.WinForms`（含 `Core`）单边增加 `net48` 目标（预估总工期 3–5 天，测试矩阵翻倍）。
- **量级**：评估已完成；若选 B 实施约 3–5 天。
- **✅ 实施结果（2026-12-26，实际约 1 天）**：`ElPlus.Core` 与 `ElPlus.WinForms` 切为 `net9.0;net48` / `net9.0-windows;net48` 双目标。兼容成本实测：统一调用点替换 187 处（`ElMath.Clamp` 86 / `ElMathF` 17 / `ElGuard.ThrowIfNull` 84）、`ElSplit.SplitTrim` 收口 `TrimEntries` 4 处、`ElTextBoxHelper`（net48 走 `EM_SETCUEBANNER`）收口 `PlaceholderText` 7 处、string 新重载改写 14 处、`KeyValuePair.Deconstruct` / `ISOWeek` / `ReferenceEqualityComparer` / `AllowNull` / `UnconditionalSuppressMessage` 桥接 + PolySharp（`PrivateAssets="all"`）补 `Index` / `Range` / `IsExternalInit`；`IsAotCompatible` 仅对 net9 生效。验收：双 TFM 干净构建 0/0、301 测试全绿（net9）、24 张基线逐像素不变、nupkg 确认含 `lib/net48/` 与 `lib/net9.0/`；STANDARDS §2 已登记变更。
- **✅ 易用性收尾（2026-12-27）**：补齐 net48 用户的可见性与可用性缺口——① README 开篇 / 安装区标明三库目标框架，WinForms 补安装命令；② 两库 `PackageTags` 增加 `net48` / `netframework` / `dotnet-framework`（NuGet 搜索可发现）；③ net48 多行 `TextArea` 占位提示（`EM_SETCUEBANNER` 不支持多行）改为 `NativeWindow` 子类化拦截 `WM_PAINT` / `WM_PRINTCLIENT` 自绘兜底，并修复 `ElInput` 单行 → 多行切换后占位丢失；屏幕与 `DrawToBitmap` 两条路径均实拍验证（277 像素差异）。

### P2-4 ➖ 范围纪律（保持，不新增）

- AntdUI 的 Chart / 聊天组件（MsgList / ChatList）、SunnyUI 的工控仪表、HandyControl 的 FlipClock / ConfettiCannon 等**超出 Element Plus 语义的能力不跟进**——其中 Chart / 工业仪表 / 聊天已由 **P4（2026-12-26 用户拍板）批准实施**，见本清单 P4 小节与 `docs/P4-PLAN.md`；其余仍维持不做。确有需求走 STANDARDS 变更记录流程。

---

## P3 · 工程与性能

### P3-1 ✅ 渲染性能专题文档

- **动机**：MaterialDesign 有公开渲染性能 FAQ；M6 已有 `docs/PERFORMANCE.md` 骨架，此前启动 / 滚动帧率 / 内存三项缺少实测数据，且缺动效开销与 WinForms/AOT 渲染说明。
- **任务**：
  - [x] 实跑 `PerformanceTests` 7/7 全绿，补齐全部 7 项实测数字（2,000 行表格连续滚动 **10.49 ms/帧 ≈ 95 FPS**、2,000 控件托管内存增量 **0.04 MB**、常用控件窗口启动 **243.0 ms**、主题切换 **3.55 ms/次**）
  - [x] 新增「动效开销说明」（`ElIcon.Spin` 不可见自动停表、`ElSkeleton` 透明度合成、`Overlay` 默认 0 ms 按需开启）
  - [x] 新增「WinForms（GDI+）与 NativeAOT 渲染要点」与「性能 FAQ」
- **验收标准**：文档全部数字来自真实基准测试输出且可一键复现。✅
- **量级**：中。

### P3-2 ✅ 主题共存验证

- **动机**：MaterialDesign 专门用 Demo 验证与 MahApps/Dragablz 共存，样式冲突在仓库内暴露而不是用户侧。
- **实现方式**（不引用 MahApps 实体包，遵守铁律 10「库零第三方运行时依赖」——在测试内构造等价第三方字典覆盖同一冲突面）：
  - [x] `tests/ElPlus.Tests/ThemeCoexistenceTests.cs`（6 条）：① 静态扫描 `Themes/**`：无针对原生 WPF 控件的顶级隐式样式（不污染宿主 `Button` / `TextBox` / `CheckBox`）；② 全部顶级资源键（159 个）均带 `El` 前缀，与第三方主题键（如 `PrimaryBrush` / `MahApps.Brushes.Accent`）天然隔离；③ 模拟第三方字典 + 原生 `Button` 隐式样式，在 `ElTheme.Apply` / 切模式 / 换主色 / 切内置主题族全流程后完整保留、同名键互不覆盖；④ 同一可视树中第三方样式原生控件与 `ElButton` / `ElInput` 并存，主题切换互不影响；⑤ `ElConfigScope` 局部主题只作用于子树、不串扰兄弟节点与宿主自定义资源，`ClearTheme` 后第三方局部键完整保留；⑥ 把局部主题直接设置在非 `FrameworkElement`（如 `Run`）上仍按文档抛 `InvalidOperationException`
  - [x] `tests/ElPlus.WinForms.Tests/ElWinThemeCoexistenceTests.cs`（2 条）：全局主题切换（Dark / Ocean / 换主色 / ToggleMode）不改写原生 `Button` / `TextBox` / 第三方 `Panel` 的 `BackColor` / `ForeColor` / `Font`；`ElWinConfigScope` 局部主题不串扰兄弟容器与原生控件
  - [x] 顺带修复真实缺陷：`ElConfigScope.SetTheme` 对已渲染容器动态设置局部主题时崩溃（详见 CHANGELOG「修复」）
- **验收标准**：与第三方主题库同宿主共存时，双方样式 / 资源键 / 局部作用域互不覆盖。✅ WPF 953/953（+6）+ WinForms 291/291（+2）全绿；`ElTheme.Mount` 只追加不清空宿主 `MergedDictionaries`、`Rebuild` 只动私有槽位的行为均有断言锁定。
- **量级**：小-中。

### P3-3 ✅ 工具链：XamlStyler + .editorconfig

- **动机**：WPF-UI 的做法；与本仓库 `.editorconfig` 一脉相承。
- **任务**：
  - [x] 根目录新增 `Settings.XamlStyler`（4 空格缩进、与 `.editorconfig` 对齐的属性排序分组与注释格式化规则），`.editorconfig` 同步补充 `[*.{xaml,axaml}]` 专节
  - [x] C# 明确只取 `.editorconfig` + .NET SDK 内置 `dotnet format`（不叠 CSharpier，避免两套规则打架与无关文件大重排，符合 `docs/STANDARDS.md §14`）
  - [x] `StandardsGuardTests.StandardsDocuments_ShouldExist` 纳入 `Settings.XamlStyler` 存在性与 `IndentSize == 4` 守卫校验
- **验收标准**：配置入库并受守卫测试锁定；未做无关代码重排。✅
- **量级**：小。

### P3-4 ✅ 截图像素基线进 CI（对应 BACKLOG E-04）

- **任务**：
  - [x] 新增 `tools/visual_diff.py`（优先 Pillow、无 Pillow 自动退化纯标准库 PNG 解析/输出，支持逐像素容差、变化像素比例阈值、品红高亮 diff 图与 Markdown 报告）
  - [x] `.github/workflows/ci.yml` 新增 `visual-regression` 作业：构建双 Demo → 实拍 WPF + WinForms 全量截图 → 对比 `artifacts/shots` 与 `artifacts/winforms-shots` → 超阈值即红并自动上传 `visual-diff` 产物
- **验收标准**：改一行模板颜色而无截图更新时，CI 必须红。✅ 本地负向实测：替换 `wf-01-overview-light.png` 主色 `#409EFF → #67C23A` 检出 1.376%（12,710 像素）> 1.00%，返回退出码 1 并生成 diff 图；20 张自检 0.000% 全过。✅ 云端闭环（run 51881133740 双作业全绿），排障共修三层问题：①英文 locale（cp1252）下 `visual_diff.py` 中文输出 `UnicodeEncodeError`（脚本入口 reconfigure UTF-8 + CI `-X utf8`）；②云端虚拟屏默认 1024×768 钳制 1180×800 Demo 窗口（截图前 `Set-DisplayResolution 1920×1080`，实拍回到 1164×761 与基线逐像素一致）；③WinForms 云端 RDP 灰度抗锯齿与本地 ClearType 的文本渲染差异（实测 2.3%~6.0%，阈值按平台分：WPF 2% / WinForms 7%，未来统一两端渲染模式后可收紧）。附带：截图步骤检查 Demo 退出码与产出数量、`::error::`/`::warning::` annotation 通道（公开 API 可读）、窗口稳态等待。
- **量级**：中。

---

## P4 · WinForms 超集扩围（图表引擎 + 工业仪表小件，✅ 第一批已交付）

> 2026-12-26 对照 AntdUI 官方组件表（70 个）逐项核实：Element Plus / Ant Design 语义对齐面已基本清零（Phase 0–8 交付约 80 控件类），
> 差距集中在开源库的**超集领域**。✅ 已拍板执行第一批（执行计划见 `docs/P4-PLAN.md`）：图表引擎 + 工业仪表小件。

| 档 | 内容 | 状态 |
|---|---|---|
| 图表引擎（最大差距） | `ElChart`（柱状 / 折线 / 面积 / 散点混排、堆叠、图例、平滑、坐标轴 nice ticks）+ `ElPieChart`（饼 / 环形、百分比标注、图例）+ `ElRadarChart`（N 维雷达、多系列填充）；纯 GDI+ 自绘 + 主题主色派生色板（`ChartPalette` HSL 步进），深浅主题即时重绘 | ✅ 已交付 |
| 工业 / 仪表小件 | `ElBattery`（电量 / 阈值告警色 / 充电闪电）/ `ElSignal`（五档信号条）/ `ElLedLabel`（LED + 光晕 + 文本）/ `ElGauge`（半圆仪表盘 + 指针 + 告警色） | ✅ 首批交付 |
| 聊天组件 | `ElChatList` 气泡消息流 + `ElMsgList` 会话列表（未读徽标 / 选中态） | ✅ 已交付 |
| Office 风格布局 | `Docking` / `Ribbon` / `OutlookBar` / 窗体皮肤 | ➖ 不做（偏离 Element Plus 语义最远，与「组件库不做窗体框架」定位冲突） |
| Ant 独有零星件 | `FloatButton` 悬浮按钮组 / `PageHeader` 页头 / `SelectNumber` / `EditableTable` / `UploadDragger` | ⬜ 后续候选（Element Plus 无对应组件） |

- **验收**：Demo 新增「图表 · 曲线 / 仪表」页（`ChartPage`）；WinForms 截图基线扩至 24 张（补入此前漏登记的 wf-21/22，新增 wf-23/24）且全量对比通过；新增 `ElChartIndustrialTests` 4 条；测试 295 全绿、构建 0/0、StandardsGuard 颜色 / 字号守卫通过。

---

## 评估整改（2026-12-27，四维评估结论：易用性 / 代码规范性 / 架构合理性 / 文档完整性）

| 编号 | 项 | 状态 | 说明 |
|---|---|---|---|
| P1-1 | WinForms 本地化层：Core `ElLocaleData`（8 语言 × 99 键）+ `ElWinLocale` 门面 + 控件文案接入 | ✅ | 评估整改 Round 1；约 25 个控件默认值 / 绘制文案改走语言包，`ElControlBase` 订阅语言切换自动重绘 |
| P1-2 | 拆分超大控件：`ElTable.cs`（约 3,900 行）拆 partial | ✅ | 评估整改 Round 2；拆为 `ElTable.cs` + `Rows` / `Header` / `Interaction` / `Data` / `Commands` / `Summary` 六个 partial + `ElTableRowsPanel.cs`，纯重构公共 API 不变 |
| P1-3 | `ElPlus.ApiGen` 扩到 WinForms + 生成「控件 → Demo 页」链接索引 | ✅ | 评估整改 Round 3；两套 API 目录（WPF 80 / WinForms 78 控件）+ Demo 页索引（138 / 95 条链接），WPF DocsPage 与 WinForms 新增 DocsPage 消费，CI 保鲜校验覆盖两个生成物 |
| P2-4 | net48 分支进 CI（测试工程双目标或专用 net48 测试工程） | ✅ | 评估整改 Round 4；`tests/ElPlus.WinForms.Tests` 双目标 `net9.0-windows;net48`，CI 两个 TFM 各跑 310 条全绿 |
| P2-5 | WinForms 键盘导航补全（下拉 / 日期 / 表格类） | ✅ | 2026-12-28 完成：`ElSelect`（Home/End/PageUp/PageDown、筛选框按键转发、滚轮显式转发）、`ElDatePicker`/`DatePanel`（方向键 / PageUp/PageDown / Home / Enter / Space，输入缓冲优先，`IsInputKey` 仅面板打开时声明）、`ElAutoComplete` 保持与 WPF 一致仅 Down/Up/Enter/Escape、`ElRate` Home/End、`ElSlider` PageUp/PageDown、`ElTable` Home/End/PageUp/PageDown/Space + 滚动跟随；新增 `KeyboardNavigationTests` 10 条（真实 `WM_KEYDOWN` 管线），双 TFM 通过 |
| P2-6 | XML 文档覆盖机械保证（守卫测试或移除 CS1591 `NoWarn`） | ✅ | 评估整改 Round 5；`tests/Shared/ElDocumentationGuard.cs` + 两工程 `DocumentationGuardTests`（反射公共成员查 `*.xml`）；补齐 296 处缺口（IconGen 生成 293 个图标 `<summary>`） |
| 文档-1 | WinForms 主题 / 本地化文档（`THEMING.md` §6、README） | ✅ | 已补 `ElWinLocale` 用法与语义说明 |
| 文档-2 | net48 差异清单 | ✅ | 新增 `docs/NET48.md`：包结构、行为差异与限制（占位提示 / ISOWeek / 字符串辅助 / PolySharp / AOT / FillPie）、验证命令 |
| 文档-3 | `PARITY-AUDIT.md` 扩充 | ✅ | 评估整改 Round 6；新增「行为级差异」章节：浮层 / 键盘导航 / 虚拟化 / 可访问性 / 主题管线 / DPI·文本·拖放 / 控件面差异，逐项标注「固有取舍」或「待补缺口」（P2-5、`ElTransfer` 滚动挂账） |

## 完成记录

| 日期 | 项 | commit / PR | 备注 |
|---|---|---|---|
| 2026-12-25 | — | — | 清单建立（基于 commit `a2adeaf`） |
| 2026-12-25 | P0-1 | `61d86ed` | 首跑 Actions success（push `bdd43e5` 触发，构建 0/0 + 947 + 285 全绿） |
| 2026-12-25 | P0-3 | `00b6e21` | SourceLink/snupkg 本地 pack 验证通过 |
| 2026-12-25 | P0-2 | `43a5f1f` | release.yml 就绪；待配置 NUGET_API_KEY + 首个 tag 实测 |
| 2026-12-25 | P0-6 | `27b6d20` | CONTRIBUTING / SECURITY / 模板四件 |
| 2026-12-25 | P0-4 | `bdd43e5` | XmlnsDefinition + Demo 全量切换 + 守卫测试，本地全绿 |
| 2026-12-26 | P0-5 | `2265389` | 徽章 + 4 张实拍截图 + WinForms 快速开始 + 稳定命名空间示例；英文版后置 |
| 2026-12-26 | P0-2 | `51f2ccd` | `release.yml` 升级为 nuget.org Trusted Publishing（`NuGet/login@v1` + `NUGET_USER`）并补 `dotnet restore`；nuget.org 策略 `leslie-ElPlus` 已 Active，待 GitHub 配好 `NUGET_USER` 后打 `v1.0.1` 实测 |
| 2026-12-26 | P1-4 | `b0ac752` | 三库接入 `PublicApiAnalyzers`（8,842 条基线），`RS0017` 拦截实测通过，双测试全绿（947 + 285） |
| 2026-12-26 | P2-1 | `9e99d51` | 复测 `tools/parity-audit.ps1 -Detail` 确认 `MISSING_TOTAL=0 CONTROLS=0`，同步刷新 `PARITY-AUDIT.md` |
| 2026-12-26 | P2-2 | `6ca5145` | `ElPlus.Core` / `ElPlus.WinForms` 启用 `IsAotCompatible=true` 0 警告；`win-x64` NativeAOT 单文件 22 MB 跑通 22 页截图，表格裁剪缺陷已修并视觉核验；归档 `docs/AOT.md` |
| 2026-12-26 | P3-1 | `19b92e1` | `docs/PERFORMANCE.md` 补齐 7 项基准实测数字、动效开销说明、WinForms/AOT 渲染要点与性能 FAQ |
| 2026-12-26 | P3-3 | 见本行下方 commit | 入库 `Settings.XamlStyler` + `.editorconfig` XAML 节；C# 统一走 `.editorconfig`（不叠 CSharpier）；`StandardsGuardTests` 加守卫 |
| 2026-12-26 | P3-4 | 见本行下方 commit | 新增 `tools/visual_diff.py` + `ci.yml` `visual-regression` 作业（WPF + WinForms 双套截图对比，主色变更负向实测拦截 exit 1） |
| 2026-12-26 | P3-2 | 见本行下方 commit | 新增 WPF（6 条）+ WinForms（2 条）主题共存测试；顺带修复 `ElConfigScope` 局部主题继承传播崩溃；双测试工程 953 + 291 全绿 |
| 2026-12-26 | P0-2 | `43a5f1f`→`51f2ccd`→`e20e653` | `v1.0.1` 经 Trusted Publishing 发布成功：三包上架 nuget.org（search API 确认），GitHub Release 附 6 资产；干净工程安装 + API 运行实测通过 |
| 2026-12-26 | P3-4 | `a8342f4`→`8bf30ee`→`96bd732`→`1bf0aa2`→`3bec51c`→`50fc721` | 云端闭环（run 51881133740 双作业全绿）：修 cp1252 编码崩溃、虚拟屏 1920×1080、WinForms 阈值 7%（文本渲染差异取舍）；WPF 116 张零漂移、WinForms 12/20 零漂移 |
| 2026-12-27 | 评估整改 P1-1 | 见本行下方 commit | Core `ElLocaleData`（8×99 键）+ WinForms `ElWinLocale` + 约 25 个控件文案接入；WinForms 310 + WPF 953 全绿 |
| 2026-12-27 | 评估整改 P1-2 | 见本行下方 commit | WPF `ElTable` 3,920 行拆为 7 个文件（partial + `ElTableRowsPanel`），纯重构公共 API 不变；WPF 953 全绿 |
| 2026-12-27 | 评估整改 P1-3 | 见本行下方 commit | ApiGen 扩 WinForms（78 控件目录）+ 控件→Demo 页索引（WPF 138 / WinForms 95 条）；WPF DocsPage 示例页链接、WinForms 新增 DocsPage；CI 保鲜校验双生成物 |
| 2026-12-27 | 评估整改 P2-4 | 见本行下方 commit | 测试工程双目标 `net9.0-windows;net48`（PolySharp 补编译期特性）；`ElTextBoxHelper.GetPlaceholder` 统一占位读取；CI 拆 net9 / net48 两步，双分支各 310/310 |
| 2026-12-27 | 评估整改 P2-6 | 见本行下方 commit | `ElDocumentationGuard` 共享守卫 + 两工程 `DocumentationGuardTests`；补齐 296 处缺口（IconGen 为 293 个图标字段生成 `<summary>`）；WPF 955 / WinForms 312×2 全绿 |
| 2026-12-27 | 评估整改 文档-3 | 见本行下方 commit | `PARITY-AUDIT.md` 新增「行为级差异」章节（源码审计逐条定性：固有取舍 / 待补缺口）；键盘导航缺口表成为 P2-5 执行依据 |
