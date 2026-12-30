# 代码审核整改 SDD（2026-12-30）

> 本文是 `docs/AUDIT-2026-12-30.md` 问题清单的 SDD（Spec → Design → Implementation → Verification）执行计划与记录。
> 状态：已完成（2026-12-30，S0–S6 全部 ✅）。
> 目标：按优先级清理 P1 正确性/规范违规，再处理高价值 P2 与文档/CI 漂移，所有改动均以「补测试 + 扩展守卫 + 全量验证」收口。

## 1. SDD 总规则（每批必须走）

1. **Spec**：把审核条目转成可验收的行为/约束；明确不做什么（非目标）。
2. **Design**：确定文件落点、API/令牌/数据源、是否影响 `PublicAPI.*.txt`、`tokens.json`/`locales.json` 导出与守卫。
3. **Implementation**：最小改动实现；涉及公共 API 变更同步 XML 文档并在 `docs/STANDARDS.md` 变更记录登记（破坏性变更必须写迁移方式）。
4. **Verification**：新增/修改测试（默认值 + 模板装载 + 行为/断言能失败）；`dotnet build -warnaserror` 0 警告；相关测试通过；Qt 侧构建/ctest/守卫；导出/覆盖新鲜度 `git diff` 为空；视觉类改动核对浅/深截图。
5. **Documentation**：修复完成后更新 `docs/AUDIT-2026-12-30.md` 对应状态列、`CHANGELOG.md`、必要时 `STANDARDS.md §15` 与 README/AGENTS 计数。

## 2. 批次总览

| 批次 | 范围 | 对应审核条目 | 状态 |
|---|---|---|---|
| S0 | 文档与 CI 门禁地基 | DOC-01、DOC-02、DOC-03、DOC-04（同步部分） | ✅ |
| S1 | Core + WinForms 正确性、令牌、本地化与生命周期 | WF-01～WF-06、QTP-03（规则口径） | ✅ |
| S2 | WPF 正确性、分层、样式令牌化与测试补强 | WPF-01～WPF-05、TL-02（WPF 部分） | ✅ |
| S3 | QtCpp：本地化、弹层、覆盖统计、视觉与守卫 | QTC-01～QTC-06 | ✅ |
| S4 | PySide6 ElQT：浮层统一出口、令牌、文档与测试 | QTP-01、QTP-02、QTP-04 | ✅ |
| S5 | 工具 / Demo / WeChatDemo 治理 | TL-01～TL-05 | ✅ |
| S6 | 全量回归、生成物新鲜度、最终文档回填 | 全部验收项 | ✅ |

> 说明：本计划中若某条需要大规模重构（如 QtCpp 的 DatePicker 多模式/Table 滚动虚拟化、PySide6 6000 行文件拆分），在对应批次的 Design 中给出最小可交付闭环；确实无法在本轮完成的，必须将「空壳 API」改为文档明确的限制说明并在审核文档中保留未关闭状态，不得静默略过。

---

## 3. 各批次 SDD 规格

### S0 文档与 CI 门禁

**Spec**
- CI（`.github/workflows/ci.yml`）与 Release（`release.yml`）增加 `tests/ElPlus.DiaryDemo.Tests` 测试步骤；`CONTRIBUTING.md` / PR 模板同步为全部测试工程。
- `CHANGELOG.md` 版本标题与 git tag 对齐：补 `v1.0.1`、`v1.1.0` 小节；已随 tag 发布的小节从 `[未发布]` 归入对应版本；仅 v1.4.0 之后内容保持 `[未发布]`。
- `docs/STANDARDS.md`：
  - §2/§3 扩写为多实现技术基线（Core/WPF/WinForms 双 TFM、Qt PySide6、QtCpp、测试体系、程序集清单）；
  - §10 视觉基线数量修正为 130/34（或改为动态口径）；
  - §12 依赖登记表补 PolySharp 1.15.0 / PublicApiAnalyzers 4.14.0（`PrivateAssets=all`）；
  - §13 版本规则修正为 0.x 历史 + 1.0 起 SemVer（破坏性 = major）；
  - §15 变更记录补登 v1.2.0、M4、MCP、DiaryDemo、Qt/QtCpp、景深（含「默认视觉值变化」登记）；
  - §8 `PART_` 规则与实现统一：样式专用层（如 `PART_Shadow`/`PART_Highlight`/`PART_Inset`）允许保留但要由控件类声明 `public const` / `[TemplatePart]`，或改为非 `PART_` 名称；本轮先统一规则并在 Batch S2 把新增层纳入声明，批量清理列入守卫；
  - §5.4/§5.6 明确文件/目录选择系统对话框（`OpenFileDialog`/`QFileDialog`）豁免，仅禁止替代应用内浮层的系统对话框（与 QTP-03 同步）。
- `AGENTS.md`：铁律 6 同步文件对话框口径；补景深条款摘要；文件地图补 `src/ElPlus.WeChatDemo/`、`tools/ElPlus.ApiGen/`、`tools/elqt_coverage.py`、`docs/PARITY-AUDIT.md`、`docs/COVERAGE.md`、`docs/NET48.md` 等。
- `README.md`：计数口径与 125/128/118 事实统一（按 S3 确定的新覆盖过滤结果回填）；补 MCP/DiaryDemo/Qt/QtCpp 命令与 WeChatDemo 说明；工程表补 `ElPlus.WeChatDemo` 与 ApiGen。
- 修正：`THEMING.md` 99→102 键；`NET48.md` 312→372 及占位颜色描述；`BACKLOG.md` 首段基线；`COMPARISON.md:332`；`MIGRATION.md` 标注 1.0 时点/更新限制；`ROADMAP.md` 补 1.0 后里程碑；`PARITY-AUDIT.md` 键盘状态 + 破坏性重命名登记；`PARITY.md` Progress `Duration`；`P4-PLAN.md` 状态；`Directory.Build.props` 版本注释/版本号；`PARITY-AUDIT.md:28` 声称已登记的 `TextButton`/`ShowControls` 补入 `STANDARDS.md §15` 与 `CHANGELOG`。
- 生成物/守卫新鲜度：确保 `tools/elqt_export.py` 重新导出后的 `locales.json`/`tokens.json` 同步提交。

**Design**
- 文档改动不影响运行时；版本号本轮不改 `VersionPrefix`（仅把注释改为「最近已发布版本；下一版本发布前调整」），避免打包语义变更。
- `CHANGELOG` 归类依据 `git tag --contains`/提交历史（v1.0.1 对应审计整改前修复；v1.1.0 对应 AI M1–M3 + 审计整改 + Round 系列；以 tag 指向提交为准）。

**Verification**
- YAML 语法检查（CI 步骤含 5 个 dotnet test + Qt job 不变）；`grep` 校验 CHANGELOG 版本标题；文档中数字与仓库实测一致（脚本抽查）。

---

### S1 Core + WinForms 正确性

**Spec**
- WF-01：图表 tooltip 背景改用已定义语义令牌；`ElCitationList` 滚动分支改用有效令牌或删除死滚动代码；任何 `theme.Color("X")` 的键必须存在于 `ElTokenPalette`（或 `ElPalette` 允许集合）。
- WF-02：`ElWinThemeManager.Apply` 先构造/校验再提交；失败时 `CurrentSpec` 与 `Current` 保持原值。
- WF-06：`ElThemeSpec.WithToken/WithPadding`（或 `ElTokenSnapshot` 构造）对未知标量/间距键抛 `ArgumentException`（中文消息），不再静默返回 0/default；保留既有合法行为。
- WF-03：为 AI M1–M4 与客户端新控件补本地化：优先复用 `ElLocaleData` 既有键，缺失键在 8 种语言中补齐并重跑 `tools/elqt_export.py`；`ElDateEngine` 月份标签改为可传入格式/locale（默认兼容现有中文行为并更新测试为通过参数断言，不再固化隐式中文）。
- WF-04：AI 控件 `Dispose(bool)` 退订模型事件；`ElControlBase` 静态事件改生命周期安全（`HandleCreated/HandleDestroyed` 或在 `Disposed` 清理），避免未 Dispose 移除即泄漏；`ElWinTheme` 实现 `IDisposable` 并在替换时释放字体缓存。
- WF-05：`ElListBox.EmptyText` 空态可见化；`ElModelPicker.Title` 同步 `AccessibleName`；`ElToolBar`/`ElStatusBar` 订阅主题与局部主题；`ElWizard/ElSidePanel/ElPathPicker` 固定像素改 `ScaleDip`/令牌，子 Panel 主题化；AI 控件 DIP 常量改令牌（可先修明显项）。
- QTP-03 规则口径：按 S0 统一文档；WinForms 守卫同步放行文件对话框（本来就允许）。

**Design**
- 令牌：不新增 Core 调色板键，优先修正到既有令牌（`BgOverlay` 用于 tooltip 背景、`Fill`/`FillLight` 用于滚动条拇指）；新增守卫遍历 `ElPlus.WinForms` 中 `theme.Color("...")` 字面量并校验对 `ElTokenPalette` 的允许颜色集合（含派生色），同时扫描 `ElPlus.Wpf` 等值字符串。
- `ElWinThemeManager`：在锁内 `var next = new ElWinTheme(spec); var old = _current; _spec = spec; _current = next; old?.Dispose();` 并在构造失败时直接抛出。
- `ElDateEngine`：保持公共方法重载/默认参数向后兼容（如有公共 API 变化需更新 `PublicAPI.*.txt`）；测试改为显式断言本地化/格式。
- 本地化键：`ElLocaleData` 是 Core 公共类型（检查是否 public 并同步 PublicAPI）；新增键后 `elqt/data/locales.json` 必须重新导出，QtCpp locale 键检查需对应。
- 测试：新增/更新 `tests/ElPlus.WinForms.Tests` 的原子性、生命周期、空态、主题刷新、locale 测试；WPF Core 测试更新月份断言。

**Verification**
- `dotnet build ElPlus.sln -warnaserror` 0/0；`ElPlus.Tests`、`ElPlus.WinForms.Tests` 双 TFM、`ElPlus.DiaryDemo.Tests`、`ElPlus.Mcp.Tests` 全绿；`elqt_export.py` 后无未提交漂移（随批提交）。

---

### S2 WPF 正确性

**Spec**
- WPF-01：`ElCommandPalette.Open()` 在「控件已挂到可视树」时也能正常通过 `OverlayManager` 打开；关闭后恢复原父级与可见性；`Open` 失败不得留半状态、不得裸 catch；`Unloaded` 关闭 `_handle`。补窗口内真实打开集成测试。
- WPF-02：`Base/ElContextMenu.cs` 迁出 Base（目标 `Overlay/`），命名空间不变；新增 `Base/` 禁止引用 `OverlayManager` 的守卫（含负向自检）。
- WPF-03：新增组件令牌并替换 `ElCommandPalette/ElSidePanel/ElPathPicker/ElSearchBox/ElImageCropper/ElNotificationCenter/ElRichText` 的尺寸/阴影/内联路径字面量；9 个 XAML 补顶部注释块；`ElSidePanel` 关闭图标用 `ElIcons.Close`（若缺失则补官方 SVG 并重跑 IconGen）。
- WPF-04：修 `ElToolBar`/`ElStatusBar` 令牌引用；`ElToolBar.Spacing` 生效；`ElListBox` 补三档尺寸令牌与 Size Trigger；`ElWizard.CanGoNext` 绑定 `PART_Next.IsEnabled` 且不被覆盖，文本变更刷新按钮。
- WPF-05：新控件测试补模板装载 + 行为；`ElSearchBox` Unloaded 停 timer；`ElRichText` 工具栏测试去字符串反射（内部钩子）；`M4FixTests` 改轮询等待；图表 `OnRender` 缓存资源/画笔/格式化文本；`ElCopyableText` 收窄异常捕获、避免 UI 线程睡眠。
- TL-02（WPF 部分）：`ElPlus.Demo` 的 `ClientPage` 补 `ElToolBar`/`ElStatusBar`/`ElSidePanel` 可交互示例与 XAML 片段，重跑 ApiGen 使 `ElApiDemoPage[]` 非空；为缺 XAML 片段的页面补卡片（优先客户端/表格/树等核心页）。

**Design**
- `ElCommandPalette`：`OpenCore()` 检测 `Parent`；若已挂父级，记录原父级（`Panel`/`ContentPresenter` 等）与索引，先从原父级移除，再交给 `OverlayManager.ShowForWindow`；关闭/异常时按原位置恢复（使用 `ItemsControl`/`Panel` 兼容逻辑）；`try/catch (InvalidOperationException)` 明确记录/回滚，不裸 catch。替代方案若更小：把 Demo 改为工厂，但控件本身仍需支持内联场景（SDD 要求行为正确）。
- 令牌命名遵循 `El{Component}{Property}{档位?}`；新增键同步 `ElComponentTokens.cs`、`tools/elqt_export.py`（token 导出含 components）；确认 `StandardsGuardTests` 令牌成组校验通过。
- `ElToolBar.Spacing`：新增内部间距 Panel 或 `ItemsControl.ItemContainerStyle` Margin + `Spacing` 变更刷新；`ElListBox` 的 `Size` 若保留则补 `ElListBoxItemPaddingSmall/Default/Large` 三档别名；`ElWizard` 使用 `CanGoNext` 双向可设（`private set` 改为 public? 保持 API 兼容可用 `internal` 更新），`UpdateState` 仅计算 Next/Finish 文案与 Prev 可用性。
- 图表缓存：在 `ElChart`/`ElPieChart`/`ElRadarChart` 保存冻结的 Brush/Pen/Typeface 缓存，主题/尺寸/数据变化时失效重算；`OnRender` 仅使用缓存；`FormattedText` 缓存按文本/字号/DPI 键。
- 测试：`ElCommandPaletteTests` 增加真实 Window 显示 + Open/Close 断言；新增 `ElSidePanelTests`/`ElToolBarTests`/`ElWizardTests`/`ElSearchBoxTests` 模板与行为用例。

**Verification**
- `dotnet build` 0/0；`ElPlus.Tests` 全绿；WPF 截图若新增控件示例需重拍 `123/124` 等基线并用 `tools/visual_diff.py` 对比；ApiGen 后无 diff。

---

### S3 QtCpp

**Spec**
- QTC-01：`localeText` 使用的键全部存在于 `locales.json`；缺失键补入 `ElLocaleData`（8 语言）并重新导出；`tools/elqt_cpp_guard.py` 增加 locale 键静态校验（允许 `locale.text` 等其它入口？按实际 API 统一）。
- QTC-02：所有 `new` 弹层由宿主拥有/关闭即 `deleteLater`，重复打开先释放旧弹层；宿主析构关闭/释放；回调捕获改 `QPointer`；`ElOverlayManager` 注销后对象生命周期明确；补所有权/生命周期测试。
- QTC-03：修正 `elqt_cpp_coverage.py`/`elqt_coverage.py` 过滤逻辑，真实控件不再被误排除（128 个 public `El*` 中 118 个控件类 + 10 个模型/服务）；文档与 README/AGENTS/CHANGELOG 统一口径；`test_core.cpp:174` 占位测试替换为真实定位断言；测试计数按实际函数数同步（QtTest 报告值说明口径）。
- QTC-04：修 `ElSwitch` 绘制；`ElOverlay` 边缘定位生效；`ElInput` 文本最大长度、主题切换刷新、`ElSearchBox` 图标点击搜索、`ElAutoComplete::setText` 信号、`ElCascader::setValue` 显示与 `ElTreeSelect::valueChanged`；其余空壳 API 在头文件明确标注限制或实现最小闭环（`ElSelectV2.filterable`、`ElProgress.indeterminate`、`ElSlider.showInput`、`ElUpload` drop/accept/multiple、`ElMarkdown` 工具栏、`ElAffix/ElBacktop`）；`ElTable/ElTree` 至少支持垂直滚动（滚轮 + 偏移裁剪），下拉列表可视区滚动。
- QTC-05：把 `ElPainting` 白色高光、焦点环、基础 `sizeHint`、常用弹层/卡片/行高尺寸抽到 `tokens.json` 或 `ElTokens` 访问；守卫增加 `ElColor(r,g,b)` 与尺寸常量检查。
- QTC-06：见 QTC-04 的 viewport/滚动；补 placement 单测。
- CMake：删除/修正 `QT_NO_CAST_FROM_ASCII_DISABLED`，加 `-Wall -Wextra`、`CMAKE_CXX_EXTENSIONS OFF`，子项目默认 `ELPLUS_QT_BUILD_DEMO/TESTS` 关闭（顶层保持 ON），测试设置 `QT_QPA_FONTDIR`；README 图标路径与文档同步。

**Design**
- 覆盖过滤：按「公开类继承 `FrameworkElement`/`Control`/`Window`（或文件内基类判定）」筛选真实控件；模型/静态服务单列「额外类型」；`ElInput/ElHeader/ElSidePanel` 纳入；重新生成 `docs/COVERAGE-QTCPP.md`、`docs/COVERAGE.md`；同步 `StandardsGuardTests` 中 README 计数断言与根 README/AGENTS/CHANGELOG 文案。
- 弹层所有权：`ElOverlay` 设 `setAttribute(Qt::WA_DeleteOnClose)`? 注意 Qt::Popup hide 不等于 close；统一在 `ElOverlay`/宿主 close 时 `deleteLater()` 并清空宿主指针；若 `ElOverlayManager` 需要复用对象，则改为宿主持有 `std::unique_ptr` 或 parent；补 `ElOverlayManager` 测试。
- Locale：先列出 46 个使用键与现有 102 键映射表（见实现日志），映射可直接复用；缺键写入 `ElLocaleData` 8 语言；QtCpp C++ helper 建议使用 `locale()` 的统一入口（已有 `localeText`）；`ElPalette` 8 语言之外的默认值保持中文不影响。
- 回归测试：`tests/test_behavior.cpp` 增加 locale 键一致性/交互；`test_core.cpp` 替换 placeholder 为 `overlayPlacementCompute` 断言；ctest 3 套件保持通过。

**Verification**
- `cmake --build src/ElPlus.QtCpp/build` 0 警告（开启 `-Wall -Wextra` 后逐项清理）；`ctest` 全绿；`python -X utf8 tools/elqt_cpp_guard.py` 与 `elqt_cpp_coverage.py` 通过；`--screenshot` 更新（如视觉变化）；文档计数同步。

---

### S4 PySide6 ElQT

**Spec**
- QTP-01：`ElOverlay` 正确使用 parent 或由 `ElOverlayManager` 持强引用，`gc` 后仍存活；Dialog/Drawer/MessageBox/Message/Notification/Loading 统一登记 `ElOverlayManager`（或若架构上不适合，改为继承 `ElOverlay`/显式注册并在 README 登记例外，不得宣称未实现的能力）；`close_all` 行为一致；补生命周期测试。
- QTP-02：`progress.py:237`、`feedback.py:1667` 颜色改令牌；Python 守卫扩展 `ElColor(` 数字字面量与 `with_alpha(数字)` 检查。
- QTP-04：V2 控件别名标注为占位或实现虚拟化/过滤；`tools/elqt_coverage.py` 过滤修正并重新生成 `docs/COVERAGE.md`；README 修正（Dark.xaml、1363→实际、overlay 描述、ElWidget 列表）。
- P2 高价值：为 `enums.py` 与 29 个缺 docstring 的 public `El*` 类补中文 docstring；`feedback.py` `_stacks` 清理（`WeakKeyDictionary`/parent）、`ElMessage.close_all` 覆盖非顶层 host；`widgets/progress.py` 条纹动画 setter/timer 同步；`demo/app.py` 去掉 `except Exception: pass`（改至少记录 stderr）。

**Design**
- 浮层登记：阅读 `overlay.py` 的 `ElOverlayManager`/`ElOverlay` 与 `_PanelOverlay` 设计；最小侵入方案是让 `_PanelOverlay` 子类在 show/close 时调用 `ElOverlayManager` 注册/注销，并让 `ElOverlay` 接受 parent；`ElOverlay.__init__` 目前无 parent 参数，确认调用方并加可选 `parent=None`（若公共 API 变更记录在 README/docstring，无 PublicAPI 机制）。
- 颜色守卫：正则识别 `ElColor(\s*\d+\s*,\s*\d+\s*,\s*\d+` 与 `with_alpha(\d+)`（白名单仅调色板文件）。
- V2：优先在 docstring 明确“别名占位，暂不支持虚拟化”，并把覆盖表的口径调整为「同名导出」而非行为覆盖；若工作量允许实现 `ElTableV2`/`ElTreeV2` 的真虚拟化（评估后决定）。

**Verification**
- `python -X utf8 -m unittest discover -s tests/ElPlus.Qt.Tests -t tests/ElPlus.Qt.Tests` 全绿；`tools/elqt_guard`（若有）与覆盖脚本无漂移；README 与实际一致。

---

### S5 工具 / Demo / WeChatDemo

**Spec**
- TL-01：WeChatDemo 修 `ElIcon` 内联 Style（改外层容器/触发器）；`WcSessionListStyle` 保留 `PART_Empty`/虚拟化或改用 `ElListBox` 默认模板 + `ItemContainerStyle`；`AlertAsync` await；`ItemsSource` 绑定驱动；颜色至少将硬编码 `SolidColorBrush` 改为令牌引用（保留必要的微信专色时集中为资源并 `DynamicResource` 或说明）；登记到 AGENTS 文件地图/README，或补 README + 基础测试/截图步骤。
- TL-02：WPF Demo 补 3 控件与 12 页 XAML 片段；WinForms `ScreenshotRunner` 加 `client` 页并重拍 `wf-35/36`；重新生成 ApiGen 目录。
- TL-03：`contact_sheet.py` 动态统计截图数量，修复硬编码 49；更新文案 `49 张`。
- TL-04：MCP `McpServer`/`McpTools` 兜底 I/O 异常转为 JSON-RPC 错误/`isError`；`DemoPageService` 支持 `overview`；`docs/MCP.md` 错误表对齐；补越权/异常测试。
- TL-05：Scaffold `Enum.IsDefined` 校验；`parity-audit.ps1` `-Encoding UTF8`；MCP 截图测试动态化；DiaryDemo 临时文件清理与异常收窄；`docs/STANDARDS.md` 依赖表/版本注释等。

**Design**
- WeChatDemo 作为示例项目，不引入新依赖；优先改 ElIcon 与 ListBox 为默认模板 + 样式资源；颜色资源统一到 `WeChat.xaml` 的令牌别名（能用 ElPlus 令牌的用 `DynamicResource ElBrush*`）。
- WinForms 截图新增步骤会改变基线（+2 张）；同步 README/AGENTS/STANDARDS/CHANGELOG 计数；运行 `ElPlus.WinForms.Demo --screenshot artifacts/winforms-shots` 重拍并人工/像素检查。
- MCP 兜底：保持 JSON-RPC 协议语义（-32603 internal error vs isError），在 `HandleLine` 外层捕 `Exception` 返回错误消息且写 stderr；不吞协议异常。
- Demo XAML 片段：以 `<Border>`/`TextBlock` 卡片形式增加各页片段（按现有页面风格）；避免改变页面结构过多以减小截图 diff（若截图变化需重拍对应基线）。

**Verification**
- `dotnet build` 0 警告；全部测试；`python -X utf8 tools/contact_sheet.py` 可运行；MCP 测试新增异常/越权用例；WinForms/Demo 截图与 `visual_diff.py` 对比。

---

### S6 最终验证

- `dotnet build ElPlus.sln -warnaserror`：0/0；
- 全部 dotnet 测试 + Qt Python unittest + QtCpp ctest 全绿；
- `python -X utf8 tools/elqt_cpp_guard.py`、`elqt_cpp_coverage.py`、`elqt_export.py`、`elqt_coverage.py`、`tools/ElPlus.ApiGen` 后 `git status` 无生成物漂移；
- 视觉基线（若截图变更）通过 `tools/visual_diff.py`；
- 更新 `docs/AUDIT-2026-12-30.md` 状态与验收记录、`CHANGELOG.md`、`docs/STANDARDS.md`、`README.md`/`AGENTS.md` 计数。

## 4. 批次执行日志

| 日期 | 批次 | 完成内容 | 验证 |
|---|---|---|---|
| 2026-12-30 | S0 | 生成 `docs/AUDIT-2026-12-30.md` 与本文；CI / Release 接入 `ElPlus.DiaryDemo.Tests`；`CHANGELOG` 版本标题按 tag 归属；`STANDARDS` §2/§3 技术基线、§5.4/§5.6 文件对话框豁免、§8 `PART_` 规则、§10 计数、§12 依赖表、§13 版本规则、§15 变更记录同步；`AGENTS` 铁律 6 / 景深摘要 / 文件地图 / 命令与计数同步；README 与辅助文档计数修正（`Directory.Build.props` 版本注释修正） | `dotnet build` 0/0；YAML 语法与 `grep` 校验通过；DiaryDemo 测试步骤已纳入 CI 配置 |
| 2026-12-30 | S1 | WinForms/Core：图表 tooltip 改用 `BgOverlay` 并清死滚动分支；`ElWinThemeManager` 原子应用；`ElThemeSpec.WithToken/WithPadding` 未知键抛 `ArgumentException`；AI/客户端控件接入 `ElWinLocale`（`ElLocaleData` 8×193 键）；AI 控件 `Dispose` 退订与 `ElWinTheme` 字体缓存释放；`ElListBox` 空态可见化、`ElModelPicker.Title` 同步 `AccessibleName`、`ElToolBar`/`ElStatusBar` 主题联动；`ElWizard`/`ElSidePanel`/`ElPathPicker` 尺寸 `ScaleDip`/令牌化与子 Panel 主题化；`ElDateEngine` 月份标签可本地化 | 新增/更新原子性、生命周期、空态、主题、locale 测试；`ElPlus.WinForms.Tests` 381/381 × 2 TFM；相关 WPF/Core 测试通过 |
| 2026-12-30 | S2 | WPF：`ElCommandPalette.Open()` 支持已挂可视树实例、失败回滚、`Unloaded` 关闭；`ElContextMenu` 迁入 `Overlay/` 并加 Base 禁引 Overlay 守卫；补新控件令牌与动态资源、9 个 XAML 顶部注释、`ElSidePanel` 关闭图标改 `ElIcons.Close`；`ElToolBar`/`ElStatusBar` 令牌引用修正、`ElToolBar.Spacing` 生效；`ElListBox` 三档尺寸令牌与 Size 触发器；`ElWizard.CanGoNext` 与按钮文案/可用态联动；补模板与行为测试；`ElSearchBox` 卸载停 timer；工具栏测试去反射；轮询替代固定 `Thread.Sleep`；图表资源/文本缓存；`ElCopyableText` 异常收窄并避免 UI 线程阻塞；修复 `ElTour` 多窗口/二次打开宿主窗口解析 | `ElPlus.Tests` 1074/1074；WPF 截图重拍 130 张并人工核对 `123/124-client-*` |
| 2026-12-30 | S3 | QtCpp：`localeText` 使用键全部命中 `locales.json` 并加静态守卫；弹层设 parent / 关闭 `deleteLater` / 重复打开释放旧弹层 / 回调改 `QPointer`；修 `ElSwitch` 绘制、视口边缘定位宽高应用、输入控件最大长度/清除/信号、`ElSelectV2.filterable`、`ElDatePicker`、`ElProgress.indeterminate`、`ElSlider.showInput`、`ElUpload`、`ElMarkdown` 工具栏、`ElTable/ElTree` 与下拉滚动；高光色/焦点环/尺寸抽令牌并扩展守卫；`elqt_cpp_coverage.py` 过滤修正为 118/118 真实控件并拆分行为覆盖 88/118；CMake `-Wall -Wextra` / 子项目默认开关关闭 / 字体目录 | `cmake --build` 成功；`ctest` 3/3（实际 35 个测试函数）；`elqt_cpp_guard.py` 与 `elqt_cpp_coverage.py` 通过；QtCpp 31 张截图重拍 |
| 2026-12-30 | S4 | ElQT：`ElOverlay` 接受 parent 并由 `ElOverlayManager` 强引用；Dialog/Drawer/MessageBox/Message/Notification/Loading 统一登记与 `close_all`；`progress.py` / `feedback.py` 颜色改令牌；Python 守卫扩展 `ElColor(数字)` / `with_alpha(数字)`；`ElTableV2` / `ElTreeV2` / `ElSelectV2` 标注别名占位；`elqt_coverage.py` 过滤修正为 118/118 并重生成 `docs/COVERAGE.md`；补枚举/类 docstring、`_stacks` 清理、Progress 动画同步、Demo 错误输出与 README 数据口径 | `unittest` 119/119 通过；`elqt_coverage.py` 118/118；`elqt_export.py` 无漂移 |
| 2026-12-30 | S5 | WeChatDemo：去除 `ElIcon` 内联样式；会话/联系人改默认 `ElListBox` 模板（保留 `PART_Empty` 与虚拟化），删除 `WcSessionListStyle`；颜色资源集中 `Styles/WeChat.xaml` 并动态引用；`AlertAsync` await；`SessionsView` 过滤绑定；新增 README、`--screenshot` 与 `wechat-light.png`、`WeChatDemoTests` 4 条；WPF Demo `ClientPage` 补 `ElToolBar`/`ElStatusBar`/`ElSidePanel` 与事件、12 页补 XAML 片段卡片，ApiGen 重生成（WPF 112 / WinForms 103）；WinForms `ScreenshotRunner` 增 `wf-35/36-client-*` 并重拍 36 张；`DemoDeliveryTests` 4 条；`contact_sheet.py` 动态统计 130 张并生成总览；MCP 内部异常兜底 `-32603`/`isError`、支持 `overview`、文档错误表与测试同步（13 条）；Scaffold `Enum.IsDefined` 校验与 CLI 负向测试 3 条；`parity-audit.ps1` UTF-8；DiaryDemo 临时文件清理与异常收窄 | 全量构建/测试通过；WeChatDemo 截图 1 张、WinForms 36 张、WPF 130 张重拍并人工核对 |
| 2026-12-30 | S6 | 全量回归与文档回填：Debug/Release `-warnaserror` 0/0；WPF 1074、WinForms 381×2、DiaryDemo 38、MCP 13、ElQT 119、QtCpp ctest 3/3；`elqt_cpp_guard.py` / `elqt_cpp_coverage.py`（118/118、行为 88/118）/ `elqt_coverage.py`（118/118）/ `elqt_export.py` 无漂移；ApiGen 无漂移；截图 WPF 130 / WinForms 36 / WeChatDemo 1 / QtCpp 31；回填 `AUDIT-2026-12-30.md`、`AUDIT-FIX-SDD.md`、`CHANGELOG.md`、`STANDARDS.md §15`、`README.md`、`AGENTS.md`、`BACKLOG/COMPARISON/NET48/THEMING/MCP-INTEGRATION` 与 QtCpp README 计数 | 全部验收项 ✅；`docs/AUDIT-2026-12-30.md §5` 已回填 |
