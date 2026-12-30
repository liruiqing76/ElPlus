# ElPlus 长期规划（ROADMAP）

> 本文是 ElPlus 的长期路线图，配合 `AGENTS.md`（铁律）与 `docs/STANDARDS.md`（规范）使用。
> 里程碑按**版本**验收，不按日历验收：日历周期只是参考排期，验收标准（出口条件）不因延期而降低。
> 每完成一个里程碑：回写下表状态、更新 `CHANGELOG`、全量刷新截图基线，并在文末「变更记录」追加一行。

---

## 1. 总览

| 里程碑 | 版本 | 目标一句话 | 参考周期 | 参考日历（2027 春节 2/6 已缓冲） | 状态 |
|---|---|---|---|---|---|
| M0 | v0.1 | P0 地基 + 主题加固 + 规范落地 | 已完成 | 2026-12-22 | ✅ 完成 |
| M1 | v0.2 | 基础控件 + 控件开发流水线 | 4 周 | 2026-12-22 ~ 2027-01-18 | ✅ 完成（20 个控件类 + Size 三档 + 脚手架 + 组合样例 + COMPARISON 骨架，测试 211，截图 49） |
| M2 | v0.3 | 表单控件与校验体系 | 5 周 | 2027-01-19 ~ 2027-02-22 | ✅ 完成（14 个控件类 + 校验引擎 + 选择浮层 + Demo 5 页 + 测试 294，截图 65） |
| M3 | v0.4 | 浮层与全局反馈 | 3 周 | 2027-02-23 ~ 2027-03-15 | ✅ 完成（9 个控件 / 服务类 + OverlayManager 专项升级 + Demo 反馈页 + 测试 459，截图 80） |
| M4 | v0.5 | 复杂录入（日期 / 级联 / 上传…） | 5 周 | 2027-03-16 ~ 2027-04-19 | ✅ 完成（10 个控件类 + 日期面板 / 时间 / 树数据基础设施 + 可注入时钟 + 虚拟化下拉 + Demo 2 页 + 测试 604，截图 94） |
| M5 | v0.6 / v0.7 | 数据展示与导航 | 6 周 | 2027-04-20 ~ 2027-05-31 | ✅ 完成（表格引擎 + 16 个控件类 + 树 / 导航 + Demo 3 页 + 测试 706，截图 102） |
| M6 | v1.0 | 交付：文档站、i18n、NuGet、稳定化 | 4 周 | 2027-06-01 ~ 2027-06-28 | ✅ 完成（配置作用域 / i18n / 主题序列化 / NuGet / AutomationPeer / 性能基准 / AdminPage；测试 943，截图 116；未完成项见 `docs/BACKLOG.md`） |
| **合计** | | | **27 周 ≈ 6.5 个月** | 至 2027-06 底 v1.0 | |

- 排期按**每周约 30 小时有效开发 + AI 辅助**估算，未含返工大改；业余时间按比例拉长，里程碑顺序与出口标准不变。
- 节奏：每个里程碑内按「控件批次」推进，每批必须过一次 DoD（`AGENTS.md` 合并门槛）；每两个里程碑做一次规范与架构回顾。

---

## 1.1 1.0 之后（v1.1–v1.4+，2026-12-28 起）

> 1.0 之后不再按 M 编号里程碑推进，改为按版本批次发布；历史 M0–M6 详述保留在下文，最新状态以 `CHANGELOG.md` 与 `docs/BACKLOG.md` 为准。

| 版本 | 日期 | 主要内容 | 状态 |
|---|---|---|---|
| v1.0.1 | 2026-12-26 | WinForms 原生重写 Phase 0–8、WPF 原生能力（`Native/`）、富文本 / Markdown、BACKLOG 全量收尾、视觉基线云端闭环 | ✅ 已发布 |
| v1.1.0 | 2026-12-28 | AI 场景组件 M1/M2/M3、生产化审计整改 P1-1～P2-6、WinForms 键盘导航 / XML 文档守卫 / net48 CI / ApiGen / 本地化 | ✅ 已发布 |
| v1.2.0 | 2026-12-29 | 客户端提效组件（WPF + WinForms 10 个）、WPF 图表（ElChart / ElPieChart / ElRadarChart）、工业小件（ElBattery / ElSignal / ElLedLabel / ElGauge）、WeChatDemo 示例 | ✅ 已发布 |
| v1.3.0 | 2026-12-30 | AI 场景组件 M4（`ElApprovalCard` / `ElTerminalView` / `ElAgentTree` / `ElMarkdown` 流式增强） | ✅ 已发布 |
| v1.4.0 | 2026-12-30 | ElPlus MCP Server（只读 stdio，9 工具 + 资源）、MCP 测试与操作手册 | ✅ 已发布 |
| 未发布 | 2026-12-30 | DiaryDemo 与富文本工具栏、WPF 景深视觉体系、ElQT（PySide6）、ElPlus.QtCpp（Qt 6 C++17）、代码审核整改（见 `docs/AUDIT-FIX-SDD.md`） | 🚧 进行中 |

---

## 2. 里程碑详述

### M0 · v0.1 地基（已完成）

已交付：三级令牌 + 调色板、主题引擎（差异写入 / 别名 / 原子应用）、内置 5 套主题、`ElTheme`、`ElSizeScope`、`ElValidate`、`ElConfig`、`OverlayManager`（12 向定位 + 翻转 + 关闭策略 + 模态）、`ElIcon` + 293 图标管线、Demo 四页、`--screenshot`、91 测试、开发规范与 9 条守卫、收敛到单一仓库根目录。

### M1 · v0.2 基础控件与流水线（约 4 周）

> 进度（2026-12-23，已完成）：Size 三档机制、`ElPlus.Scaffold` 脚手架、`ElButton`、`ElTag`、`ElLink`、`ElSpace`、`ElDivider`、`ElText`、`ElTitle`、`ElParagraph`、`ElBadge`、`ElAvatar`、`ElCard`、`ElAlert`、`ElEmpty`、`ElResult`、`ElProgress`、`ElSkeleton`、`ElSkeletonItem`、`ElSegmented`、`ElSegmentedItem` 全部交付，`ElIcon` 完成 Size 三档 + 显式像素 `IconSize` + 颜色令牌化增强；Demo 新增「组合样例 · 表单卡片 + 按钮组」（`CompositePage`），`docs/COMPARISON.md` 骨架落地。测试 211 条全绿（M0 基线 91 → 净增 120），截图基线 49 张。

**目标**：打通「一个控件从设计令牌到 Demo 截图」的标准流水线，并交付能拼出真实界面的基础控件。

**前置基础设施（第 1 周先做）**
- **Size 三档统一机制**：控件 `Size`（`ElSize?`，未设时继承 `ElSizeScope`）→ 把选择结果映射到组件令牌（如 `ElButtonHeightSmall/Default/Large`），在合规前提下实现「按尺寸选令牌」并经主题切换验证。
- **控件脚手架**：`tools/ElPlus.Scaffold`（或 dotnet new 模板）一条命令生成 `Controls/ElX.cs` + `Themes/Controls/ElX.xaml` + `tests/ElXTests.cs` 骨架并自动完成 Foundation 注册。
- **统一禁用 / 加载 / 图标插槽 / 焦点态** 的模板片段模式，沉淀到 `Foundation.xaml` 的通用样式。
- **视觉状态基线**：`ScreenshotRunner` 支持「控件画廊」自动截图（每控件默认/禁用/尺寸三态）。

**交付控件（按批次）**
1. Button（type / plain / round / circle / disabled / loading / icon / size）、Link ✅
2. Typography（Text / Title / Paragraph，省略与可复制）✅（`Copyable` 点击复制已在 BACKLOG 全量收尾中补齐）
3. Space、Divider、Tag、Badge、Avatar ✅
4. Card、Alert、Result、Empty ✅
5. Progress、Skeleton、Segmented ✅（Progress 已补齐 Indeterminate / Striped / StripedFlow；Segmented 按下态未复刻，登记于 `docs/BACKLOG.md` F-09）
6. Icon 增强（`Size` 三档继承 + `IconSize` 显式像素 + 颜色令牌化 + `Spin` 不可见停表）✅

**明确取舍**：`Container / Header / Aside / Row / Col` 这类布局容器**不逐个复刻**——WPF 的 `Grid` / `StackPanel` / `DockPanel` 已是更好的答案；在 Demo 文档给出「Element Plus 布局 → WPF 布局」对照表即可（布局响应式断点属于不做项）。*（后续二次收尾已补齐 7 件套布局容器，见下方变更记录。）*

**出口条件**
- 12–15 个控件全部通过 DoD：三件套 + 模板装载测试 + 行为测试 + Demo 示例 + 明/暗截图
- `ElSizeScope` 在每个控件上生效（三档高度/字号正确）
- 守卫测试新增：Size 映射不得绕开令牌、脚手架生成物合法
- 测试净增 ≥ 60；0 错 0 警告；可用 M1 控件在 Demo 里拼出一个「表单卡片 + 按钮组」样例

---

### M2 · v0.3 表单控件与校验（约 5 周，含春节缓冲 1 周）

> 进度（2026-12-23，已完成）：校验引擎（规则 / 触发时机 / 同步异步 / 嵌套 / Model 路径 / 提交重置）+ `ElValidate.State` 继承与校验请求冒泡 + 14 个控件类（`ElForm`、`ElFormItem`、`ElInput`、`ElInputNumber`、`ElRadio`、`ElRadioButton`、`ElRadioGroup`、`ElCheckbox`、`ElCheckboxButton`、`ElCheckboxGroup`、`ElSwitch`、`ElSelect`、`ElSlider`、`ElRate`）全部交付；`ElSelect` 下拉统一走 `OverlayManager`（匹配宽度 / 翻转 / 键盘上下回车 Esc / 点击外部关闭 / 500 项虚拟化）；Demo 新增 Form / Input / Choice / Select / SliderRate 五页（含完整登录与注册示例），测试 294 条全绿（M1 基线 211 → 净增 83），截图基线 65 张。

**目标**：WPF 表单开发中最常用的输入、选择、校验闭环可用——这是「拿来就能用」的最低门槛。

**前置基础设施（第 1–2 周）**
- **校验引擎**：规则模型（必填 / 长度 / 正则 / 范围 / 自定义同步异步）、触发时机（blur / change / submit）、`FormItem` 错误态联动 `ElValidate.State`、`Validate()` / `ValidateField()` / `ResetFields()` / `ClearValidate()`、`Form.Submit`。
- **选择类浮层基座**：`Select` 面板与 `OverlayManager` 的配合（匹配宽度、上下翻转、键盘上下/回车/Esc、当前项定位、点击外部关闭、焦点回还）。
- **ElInputTag / 多选 Tag 片段**（若多选需要）先做成模板片段，不单独发布。

**交付控件**
1. `ElForm` + `ElFormItem`
2. `ElInput`（text / password / textarea、clearable、show-password、word limit、prefix/suffix、readonly、disabled、size、autofocus）与 `ElInputNumber`
3. `ElRadio` / `ElRadioGroup` / `ElRadioButton`；`ElCheckbox` / `ElCheckboxGroup` / `ElCheckboxButton`；`ElSwitch`
4. `ElSelect`（单选、多选、可搜索、远程搜索、分组、可清空、禁用、自定义选项模板）
5. `ElSlider`、`ElRate`

**出口条件**
- Form 校验全链路测试：同步 / 异步 / 失败提示 / 重置 / 只读 / 嵌套；`ElValidate.State` 与模板颜色联动在明暗主题下都正确
- Input / Select 键盘与 IME 输入测试（中文输入不误触发 change）
- Select 大列表（一次性 500 项）不卡顿；超过阈值给出虚拟化（或明确记入 M4 虚拟化下拉清单）
- 测试净增 ≥ 80；Demo 新增「表单页」，含完整登录/注册示例
- 守卫测试新增：控件不得在 C# 中解析校验颜色；Select 选项必须走 OverlayManager

---

### M3 · v0.4 浮层与全局反馈（约 3 周）

> 进度（2026-12-23，已完成）：`OverlayManager` 专项升级（视口定位与贴边拉伸、箭头解析随翻转更新、焦点陷阱与焦点回还、`BeforeClose` 异步拦截、关闭淡出完成回调、`CoverTarget` 元素级覆盖、遮罩按目标收敛）+ 9 个控件 / 服务类（`ElTooltip`、`ElPopover`、`ElDropdown`、`ElDialog`、`ElDrawer`、`ElMessageBox`、`ElMessage`、`ElNotification`、`ElLoading`）全部交付；命令式服务按窗口独立宿主，Message 连续 20 条不丢不乱序；Demo 新增 FeedbackPage（浅色 / 深色 / 紧凑 + 11 张浮层状态截图）；测试 459 条全绿（M2 基线 294 → 净增 165），截图基线 80 张；守卫测试新增命令式服务不得绕过 `OverlayManager`。

**目标**：所有"浮起来的东西"统一、可堆叠、可键盘操作、可服务化调用。

**前置基础设施（第 1 周，专项）**
- `OverlayManager` 升级：**焦点陷阱**（模态与 Dialog 焦点循环）、**箭头定位**（Tooltip/Popover 的 arrow 随翻转方向移动）、**层级栈**（嵌套浮层 Esc 只关最上层、z-order 管理）、**滚动容器感知**、**箭头/偏移/动画令牌**、`OverlayHandle` 生命周期完善（目标卸载自动关、关闭动画完成回调）。
- **命令式服务宿主**：`ElMessage` / `ElNotification` / `ElMessageBox` 队列与多宿主（多窗口时挂到当前活动窗口的 Overlay 层）。

**交付控件**
1. `ElTooltip`（12 方位、延迟、受控/非受控、禁用）
2. `ElPopover`（title / content / 触发方式 / 受控）
3. `ElDropdown`（菜单项、分割线、禁用项、触发方式、Command）
4. `ElDialog`（拖拽移动、全屏、close-on-click-modal、before-close、异步关闭）
5. `ElDrawer`（左右上下、尺寸、嵌套）
6. `ElMessageBox`（Alert / Confirm / Prompt、Promise 风格 API + awaited Task<bool?>）
7. `ElMessage`、`ElNotification`（队列、位置、时长、手动关闭）
8. `ElLoading`（遮罩服务 + 附加属性/指令式用法）

**出口条件**
- 浮层交互集成测试：嵌套 Esc、焦点回还、点击外部层级判定、目标移除自动关闭、模态遮罩、箭头方向随翻转更新
- 并发/队列：连续 20 条 Message 不丢不乱序；同一窗口多浮层关闭顺序正确
- 每个服务 API 有不依赖真实鼠标键盘的可测路径（内部走可注入的时钟/调度可选）
- 测试净增 ≥ 60；Demo 新增「反馈页」与所有浮层示例的截图
- 守卫测试新增：命令式服务（Message / Notification / MessageBox / Dialog）不得自行 `new Window` 或绕过 `OverlayManager`

---

### M4 · v0.5 复杂录入（约 5 周）

> 进度（2026-12-23，已完成）：基础设施（`ElClock` 可注入时钟、`ElDateEngine` / `ElDatePanel` 自研日期面板状态机、`ElTimeEngine`、`ElTreeData` 扁平化 / 过滤 / 懒加载、`ElDropDown` 虚拟化下拉助手）+ 10 个控件类（`ElDatePicker`、`ElTimePicker`、`ElTimeSelect`、`ElCalendar`、`ElCascader`、`ElTreeSelect`、`ElAutoComplete`、`ElUpload`、`ElTransfer`、`ElColorPicker`）全部交付；Demo 新增「日期与时间」「级联 / 树选 / 上传」两页与 15 张截图（基线 94 张）；测试 604 条全绿（M3 基线 459 → 净增 145）；守卫测试新增日期控件不得直接读取系统时钟、下拉控件必须走 `OverlayManager`。

**目标**：补齐业务表单里最耗时、也最难自研的一类控件。

**前置基础设施**
- **日期面板引擎**：可复用的 `DatePanel`（月/年/十年视图、范围选择、禁用日期、快捷选项），基于 `DateTime`/`DateOnly`，不依赖 WPF 原生 `Calendar` 控件。
- **虚拟化下拉列表**：基于 `VirtualizingStackPanel` 的下拉，被 Cascader / TreeSelect / AutoComplete 复用。
- **树数据基础**：`ElTreeNode` 模型 + 扁平化 / 懒加载算法（与 M5 `ElTree` 共享）。

**交付控件**
1. `ElDatePicker`（date / daterange / datetime / datetimerange / month / year、禁用日期、快捷选项）
2. `ElTimePicker`、`ElTimeSelect`、`ElCalendar`
3. `ElCascader`（单选/多选、懒加载、可搜索）
4. `ElTreeSelect`（复用 Tree 与 Select 面板）
5. `ElAutoComplete`
6. `ElUpload`（点击/拖拽、文件列表、自动/手动上传、进度、校验、取消）
7. `ElTransfer`、`ElColorPicker`

**出口条件**
- 日期边界测试：跨月/跨年/闰年/禁用日期/范围反向选择/时区固定（测试不依赖本机时区）
- 日期与时间输入可纯键盘完成；手工输入非法文本的兜底行为有测试
- Upload 使用抽象 `IUploadTransport`，Demo 提供内存实现，库不耦合 HTTP 客户端
- 测试净增 ≥ 90；Demo 新增「日期与时间」「级联 / 树选 / 上传」示例页
- 守卫测试新增：日期控件不得直接 `DateTime.Now`（统一走可注入时钟）

---

### M5 · v0.6 数据展示 + v0.7 导航（约 6 周，两个版本）

> 进度（2026-12-23，已完成）：数据展示（`ElTable` + 虚拟化 `ElTableRowsPanel` + 固定列 `ElTableRow`、`ElPagination`、`ElDescriptions`、`ElTimeline`、`ElStatistic`、`ElCollapse`、`ElImage`）与导航（`ElTabs`、`ElBreadcrumb`、`ElSteps`、`ElMenu`、`ElTree`、`ElBacktop`、`ElAffix`、`ElCarousel`）全部交付；Demo 新增「表格」「树」「导航」三页与 8 张截图（基线 102 张）；测试 706 条全绿（M4 基线 604 → 净增 102）；守卫测试新增控件代码不得拼颜色、Table / Tree 默认样式不得关闭虚拟化。

**目标**：后台应用的两大骨架——表格与导航——达到可用并可扩展。

**M5 第一阶段 · v0.6 数据展示（约 3.5 周）**
- 前置：**表格引擎**——列定义模型（`ElTableColumn`：数据绑定路径 / 自定义 `CellTemplate` / 表头模板 / 宽度 / 最小宽度 / 对齐 / 排序 / 固定）、列布局计算、行选择、虚拟化行容器。
- `ElTable`：数据源、排序（本地/受控）、固定列（左右 + 阴影）、选择列、空态/加载态、行/单元格自定义模板、行点击事件、虚拟化滚动。
- `ElPagination`、`ElDescriptions`、`ElTimeline`、`ElStatistic`、`ElCollapse`、`ElImage`（预览）
- 验收：**1 万行 × 10 列**虚拟化滚动可用；固定列 + 横向滚动不错位；排序与选择受控模式有测试

**M5 第二阶段 · v0.7 导航与其它（约 2.5 周）**
- `ElTabs`、`ElBreadcrumb`、`ElSteps`
- `ElMenu`（垂直/水平/折叠、子菜单、选中/展开受控）
- `ElTree`（展开/折叠、勾选 + 半选、懒加载、过滤、自定义节点模板；节点拖拽已在 M-51 补齐）
- `ElBacktop`、`ElAffix`
- `ElCarousel`（自动播放、指示器、受控；若时间紧可移 v1.1 并登记）

**出口条件**
- Table 测试覆盖：列宽计算纯函数、排序、选择、固定列布局、虚拟化回收、跨主题刷新
- Tree：半选状态机、懒加载、勾选级联、过滤；节点回收不泄漏
- 测试净增 ≥ 100；Demo 新增「表格」「树」「导航」页
- 守卫测试新增：表格单元格不得在代码里拼颜色；虚拟化开关不被默认样式意外关闭

---

### M6 · v1.0 交付与稳定化（约 4 周）

**状态：已完成（2026-12-24）** —— 配置作用域 / i18n（8 套内置语言包）/ 主题序列化与示例主题 / NuGet 包 / 文档（THEMING、MIGRATION、PERFORMANCE）/ 可访问性对等体 / 性能基准 / 截图基线 116 张 / 后台管理样例 `AdminPage` 已交付；构建 0 错 0 警告，943 条测试全绿。BACKLOG 已全量收尾（含 Mention / Splitter、Scrollbar、TableV2 / TreeV2 / SelectV2、布局容器 7 件套、Fluent 主题与主题商店、RichText / Markdown、文档站、自动化与审计、性能补充），并新增独立的 WPF 原生能力模块（`ElWindow` / `ElSystemMessage` / `ElSystemNotification`），详见 [`docs/BACKLOG.md`](BACKLOG.md)。

**目标**：让外部使用者「不看源码也能用起来，并且敢长期用」。

**交付内容**
1. **配置作用域**：`ElConfigScope`（类似 ConfigProvider）——局部覆盖主题、尺寸、i18n 语言、浮层默认配置（继承式附加属性，覆盖 `ElConfig` 全局）。
2. **i18n**：`ElLocale`（先 `zh-CN`、`en-US`）；覆盖日期面板、分页、上传、MessageBox、空态等所有内置文案；控件文本可被 `Content`/`Text`/`Placeholder` 覆盖。
3. **主题交付**：主题 JSON 导入导出（`ElThemeSerializer`）；主题库示例（4–6 套）；文档「如何做一套自己的主题」。
4. **NuGet 包**：`ElPlus`（lib + XML 文档）、README、CHANGELOG、LICENSE、图标许可说明；如启用 git，配置 SourceLink 与符号包。
5. **文档站**：以 Demo 为载体——左侧组件导航、示例 + XAML 源码可复制、API 表（属性/事件/插槽对应）+ 「Vue 写法 → ElPlus 写法」对照表。
6. **可访问性审计**：主要控件补齐 `AutomationPeer`（按钮/输入/选择/勾选/菜单/对话框/表格），键盘全流程可达，FocusVisual 令牌化，HighContrast 主题下可用。
7. **性能与基准**：主题切换（无模板重建 ≤ 100ms）、大列表/树/表滚动、启动耗时；记录到 `docs/PERFORMANCE.md`，后续里程碑不退化。
8. **截图基线**：把 `artifacts/shots` 固化为每控件多状态基线（明/暗 + 关键状态），随版本保存。
9. **API 冻结**：清理实验 API、统一命名；写 `docs/MIGRATION.md`（0.x → 1.0）。
10. **样例应用**：用 ElPlus 搭一个后台管理示例（登录表单、数据表格、筛选、弹窗、主题切换），作为「拿来就能用」的最终证明。

**v1.0 出口条件（量化目标）**
- 控件 ≥ 65 个（含已交付），公共 API XML 文档覆盖 100%
- 测试 ≥ 400 个，每个控件至少 5 个（含模板装载）；守卫测试 ≥ 15 条
- `dotnet build` 0 错 0 警告；运行时第三方依赖 0
- 每控件至少 2 张基线截图，已知问题清单清零或登记为已知限制（文档可见）
- `dotnet add package ElPlus.Wpf` → `ElTheme.Apply()` → 放一个 `ElButton` 能跑：三步验证通过

---

## 3. 范围分级（砍单策略）

| 级别 | 含义 | 内容 |
|---|---|---|
| **A · 1.0 必须** | 不做就不算「能用」 | M1–M6 已列的核心控件；按钮/输入/选择/表单/日期/弹窗/提示/消息/表格/树/分页/标签页/菜单/面包屑/步骤；主题与 i18n；NuGet；文档站 |
| **B · 1.0 后（v1.1+）** | 价值明确但可等 | 已于 2026-12-24 全量处置：Mention / Splitter / Scrollbar / TableV2 / TreeV2 / SelectV2 / 布局容器 / Fluent 主题与主题商店等交付；DatePicker Week / MonthRange、Table 树懒加载、Carousel 过渡、Dialog/Drawer 进入动画、Typography copyable、Affix 底部固钉、Rate 自定义色、Segmented 按下态、8 套语言包等补齐（完整清单见 `docs/BACKLOG.md`；NuGet 实际发布与全状态截图矩阵为持续 / 外部依赖项） |
| **C · 不属于 WPF / 本库范围** | Web 运行时语义 | HTML/CSS 层复刻、响应式栅格断点、SSR、Vue 模板语法兼容、浏览器专属动画/过渡语义、移动端手势体系 |

---

## 4. 长期工程治理（每个里程碑例行）

| 节奏 | 事项 |
|---|---|
| 每个控件批次 | DoD 全过；`ScreenshotRunner` 截图 + 人工过目；CHANGELOG 记一条 |
| 每个里程碑 | 版本 tag（`v0.x.0`）；全量刷新截图基线；性能基准记录一次；更新本表状态 |
| 每两个里程碑 | 规范回顾：`AGENTS.md` / `docs/STANDARDS.md` / `StandardsGuardTests` 三处同步；已知限制清单梳理 |
| 持续 | 新风险 → 新增守卫测试；依赖保持 0 运行时；每次公共 API 变更检查破坏性并登记 |
| 文档 | 维护 `docs/COMPARISON.md`（Element Plus 组件/props ↔ ElPlus 对照、差异说明），M1 建骨架、M6 收口 |

---

## 5. 风险登记表

| 风险 | 高发阶段 | 对策 |
|---|---|---|
| Table / DatePicker 体量失控，拖垮整体进度 | M4 / M5 | 严格分级：核心先横切；进阶能力明确排到 v1.1；每阶段末尾留 20% 缓冲 |
| OverlayManager 能力不足，各控件私下打补丁 | M3 前 | 在 M3 第 1 周做专项升级（焦点陷阱/箭头/层级栈/滚动容器）并补集成测试；守卫测试禁止绕过 |
| 主题 / 令牌体系被新控件反复冲击 | 全程 | 新令牌最小集 + 先定义后使用；`ThemeEngineTests` 锁行为；控件私有颜色=守卫失败 |
| Size / 禁用 / 校验态各控件各写一套 | M1 | 第 1 周定统一机制（`ElSizeScope` + 令牌映射 + 通用样式片段），写进规范并用测试锁死 |
| 规范降低开发速度 | 全程 | 脚手架 + 模板化测试基类降低重复劳动；守卫测试自动挡错，而不是靠人肉 review |
| 可访问性欠账 | M6 爆发 | 从 M1 起键盘可达写进控件 DoD；AutomationPeer 记欠账清单，M6 集中还 |
| WPF 与浏览器交互差异（IME、焦点、键盘）引发投诉 | M2 起 | 以行为等价为准；Demo 与 `docs/COMPARISON.md` 明示差异；差异点配测试 |
| 时间碎片化 / 中断 | 全程 | 里程碑按「可在任意批次后停下」的粒度切分；每周都有可运行、可截图的增量 |
| 仓库无版本控制，误删难恢复 | 立即 | 建议在 M1 开始前 `git init` + 首次提交（需小主确认）；之后每批一提交 |

---

## 6. 版本与发布策略

- `v0.2 ~ v0.7`：预发布，minor 对应里程碑；公共 API 允许演进但破坏性变更必须登记在 `docs/STANDARDS.md`「变更记录」。
- `v1.0.0` 起：语义化版本。新增控件/属性 = minor；修复 = patch；破坏性变更 = major + `docs/MIGRATION.md`。
- 每个发布版本附带：`CHANGELOG.md`、NuGet 包、Demo 截图基线、文档站更新。
- 图标资产版本（`@element-plus/icons-svg`）与库版本解耦，升级图标源时单独提交并刷新 `assets/icons/LICENSE`。

---

## 7. 决策记录

| 日期 | 决策 | 理由 |
|---|---|---|
| 2026-12-22 | 路线 C：令牌 / 核心控件自研，参考现有库思路不复制代码 | 视觉与 API 可控；避免被第三方设计语言绑架 |
| 2026-12-22 | 布局容器（Container / Row / Col）不复刻，用 WPF 布局 + 对照表（2026-12-24 二次收尾已改为实现 7 件套轻量布局容器，此处保留历史决策记录） | WPF 布局能力已足够，复刻会变成「四不像」 |
| 2026-12-22 | 日期面板基于 `DateTime` 自研，不用 WPF `Calendar` | 原生控件能力弱、样式与交互难以对齐 Element Plus |
| 2026-12-22 | 表格先自研只读列引擎（固定列 + 虚拟化），进阶功能后置 | 复用 `DataGrid` 无法满足固定列/模板/虚拟化组合需求 |
| 2026-12-22 | 验收按里程碑而非日期 | 单人 + 业余时间不确定性；保证质量不缩水 |

## 8. 变更记录

| 日期 | 变更 |
|---|---|
| 2026-12-22 | 初版：M0 完成状态、M1–M6 里程碑与出口条件、范围分级、风险表、量化目标 |
| 2026-12-22 | M1 第 2~3 批：`ElTag`、`ElLink` 交付；截图基线扩展到 22 张 |
| 2026-12-22 | M1 第 4 批：布局 / 排版 / 反馈类 10 个控件类交付（`ElSpace`、`ElDivider`、`ElText`、`ElTitle`、`ElParagraph`、`ElBadge`、`ElAvatar`、`ElCard`、`ElAlert`、`ElEmpty`、`ElResult`），测试 183 条，截图基线 37 张 |
| 2026-12-22 | M1 第 5 批：`ElProgress`、`ElSkeleton`、`ElSkeletonItem`、`ElSegmented`、`ElSegmentedItem` 交付；测试 204 条（全量），截图基线 46 张（新增 progress / skeleton / segmented 三页 × 浅色 / 深色 / 紧凑） |
| 2026-12-23 | M1 收尾并关闭：`ElIcon` 增强（`Size` 改 `ElSize?`、`IconSize` 显式像素、`EffectiveSize` 只读、`Spin` 代码起停并不可见停表；破坏性变更见 STANDARDS §15）；修掉 `ElAlert` 关闭按钮图标被 `Opacity=0` 底色层一起隐藏的缺陷；Demo 新增「组合样例 · 表单卡片 + 按钮组」`CompositePage`（47~49 截图）；新增 `docs/COMPARISON.md` 骨架；测试 211 条，截图 49 张 |
| 2026-12-23 | M2 收尾并关闭：校验引擎 + 14 个表单控件类交付；`ElSelect` 下拉走 `OverlayManager` 并支持 500 项虚拟化；新增 Form / Input / Choice / Select / SliderRate 五个 Demo 页与完整登录/注册示例；修复 `MatchTargetWidth` 测量约束导致的布局死循环、`ElInput` / `ElSelect` 占位符与内联 `ElIcon.Style` 丢失模板等缺陷；测试 294 条（M1 基线 211 → 净增 83），截图 65 张 |
| 2026-12-23 | M3 收尾并关闭：`OverlayManager` 升级（视口定位 / 贴边拉伸 / 箭头随翻转更新 / 焦点陷阱与回还 / BeforeClose / 关闭动画回调 / CoverTarget）+ `ElTooltip`、`ElPopover`、`ElDropdown`、`ElDialog`、`ElDrawer`、`ElMessageBox`、`ElMessage`、`ElNotification`、`ElLoading` 全部交付；Demo 新增 FeedbackPage（80 张截图基线）；修复全屏浮层测量约束 NaN 比较导致的布局死循环；测试 459 条（M2 基线 294 → 净增 165） |
| 2026-12-23 | M4 收尾并关闭：`ElClock` 可注入时钟 + 日期面板 / 时间 / 树数据基础设施 + `ElDatePicker`、`ElTimePicker`、`ElTimeSelect`、`ElCalendar`、`ElCascader`、`ElTreeSelect`、`ElAutoComplete`、`ElUpload`（`IUploadTransport`）、`ElTransfer`、`ElColorPicker` 全部交付；Demo 新增 DateTimePage / AdvancedPage（94 张截图基线）；测试 604 条（M3 基线 459 → 净增 145）；新增日期时钟与下拉浮层守卫 |
| 2026-12-24 | BACKLOG 全量收尾：新增 Mention / Splitter、Demo 文档站、性能基准补充、Table 网格 / 选择自动化与 Menu / Tree 子对等体、Typography 复制、Carousel 淡入、Dialog 拖拽钳制与浮层进入淡入、Tree AddRange；控件类 77、测试 915、截图 110 |
| 2026-12-24 | 二次收尾：原「明确不做」中 WPF 可实现项全部实现——Scrollbar、TableV2 / TreeV2 / SelectV2、布局容器 7 件套、Fluent 主题与主题商店、Affix 底部固钉、Rate 自定义色、Segmented 按下态、8 套语言包；新增 ModernPage 与 111 / 112 截图；控件类 88、测试 923、截图 112 |
| 2026-12-24 | 三次收尾：新增 ElRichText 富文本编辑器与 ElMarkdown 渲染组件，新增 113 / 114 截图；控件类 90、测试 926、截图 114 |
| 2026-12-24 | 四次收尾：ElRichText 增强标题 / 链接 / 图片 / Xaml / 选中态同步；ElMarkdown 增强预览 / 编辑 / 分屏、工具栏与表格 / 任务列表 / 删除线等渲染；测试 929 |
| 2026-12-24 | WPF 原生能力：新增 `Native/` 独立模块（`ElWindow / ElWindowService`、`ElSystemMessage`、`ElSystemNotification`）；不经过 `OverlayManager`、不监听系统事件；Demo 新增「原生 · 窗口 / 系统消息」页与 115 / 116 截图；测试 943、截图 116 |
| 2026-12-24 | WinForms 原生重写启动：Phase 0 完成 `ElPlus.Core` 首批公共抽取与跨 UI 令牌基础；Phase 1 完成 `ElPlus.WinForms` 骨架、主题/作用域、`ElWinOverlayManager`、Button / Tag / Input / Tooltip / Dialog、WinForms Demo 4 张截图与 20 条测试；后续按控件分批推进（表 / 树 / 日期 / 编辑器 / V2 等） |
| 2026-12-24 | WinForms Phase 2：17 个基础展示控件 + 11 组表单输入控件与 `ElForm` 校验闭环；新增 `DropdownForm` 下拉浮层与 `ElWinOverlayManager.ShowDropdown`；Demo 新增展示页 / 表单页，截图扩到 8 张（浅色 / 深色），WinForms 测试 34 条（WPF 943 条保持全绿） |
| 2026-12-24 | WinForms Phase 3：浮层与容器批次——`ElMessage` / `ElNotification` / `ElPopover` / `ElPopconfirm` / `ElDropdown` / `ElCollapse`（含 Item）/ `ElTabs`（含 Pane）；新增 `MessageForm` / `NotificationForm` / `PopoverForm` 与统一外部点击过滤；Demo 新增浮层容器页，截图扩到 10 张，WinForms 测试 41 条 |
| 2026-12-24 | WinForms Phase 4：数据展示批次——`ElTable` / `ElPagination` / `ElTree` / `ElSteps` / `ElTimeline` / `ElDescriptions`；Demo 新增数据页，截图扩到 12 张，WinForms 测试 47 条 |
| 2026-12-24 | WinForms Phase 5：高级输入批次——`ElDatePicker` / `ElDateTimePicker` / `ElTimePicker` / `ElColorPicker` / `ElCascader` / `ElUpload` / `ElTransfer`；Demo 新增高级页，截图扩到 14 张，WinForms 测试 54 条 |
| 2026-12-24 | WinForms Phase 6：导航与补充批次——`ElMenu` / `ElBreadcrumb` / `ElStatistic` / `ElCalendar` / `ElTimeSelect` / `ElAutoComplete`；Demo 新增导航页，截图扩到 16 张，WinForms 测试 60 条 |
