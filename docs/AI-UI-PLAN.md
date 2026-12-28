# AI 场景界面元素方案计划

> 状态：M1 / M2 已交付（2026-12-28），M3 规划中；目标：在不破坏 ElPlus 现有令牌 / 主题 / 浮层约束的前提下，补齐 AI 交互所需的原生组件族。
> 约束：无第三方运行时依赖；不执行 AI 生成的任意 HTML / 脚本；外观全部走令牌；WPF 与 WinForms 均以各自原生机制实现。

## 1. 目标

把当下 AI 产品里反复出现的交互原语沉淀为可复用的 ElPlus 控件，统一处理「输入 → 执行 → 过程透明 → 结果核验」：

- **输入**：支持多行、附件、快捷提交、流式停止的提示词编辑器（`ElPromptComposer`）。
- **过程**：可折叠、可逐项更新状态的推理 / 工具执行轨迹（`ElReasoningTrace`）。
- **对话与核验（M2）**：流式对话、工具调用卡片、Diff 审核、引用来源。
- **后续（M3）**：产物卡片、Agent 计划、上下文计量、模型选择、建议指令、内联 AI 工具条。

## 2. 组件路线图

| 批次 | 组件 | 说明 | 状态 |
| --- | --- | --- | --- |
| M1 | `ElPromptComposer` | 多行提示词输入、占位文案、附件 chip、模型 / 状态信息、Enter 发送 / Shift+Enter 换行、流式时切换为停止按钮 | 已交付（2026-12-28） |
| M1 | `ElReasoningTrace` | 可折叠思考 / 执行轨迹，步骤状态（待处理 / 进行中 / 成功 / 失败 / 跳过）与耗时 | 已交付（2026-12-28） |
| M2 | `ElChatStream` | 流式消息列表：光标输出、失败重试、滚动跟随 | 已交付（2026-12-28） |
| M2 | `ElToolCallCard` | 工具调用卡片：入参 / 结果折叠、运行状态、耗时 | 已交付（2026-12-28） |
| M2 | `ElDiffView` | 代码 / 文本变更审核：新增 / 删除行高亮、逐块接受或拒绝 | 已交付（2026-12-28） |
| M2 | `ElCitationList` | 引用来源列表：编号、域名、摘要、点击跳转 | 已交付（2026-12-28） |
| M3 | `ElArtifactCard` | 生成产物卡片：文件 / 图表 / 代码预览与下载动作 | 规划 |
| M3 | `ElAgentPlan` | Agent 任务计划：步骤、依赖、状态与重新执行 | 规划 |
| M3 | `ElContextMeter` / `ElModelPicker` | 上下文用量计、模型选择器（浮层） | 规划 |
| M3 | `ElSuggestionChips` / `ElInlineAiToolbar` | 快捷建议指令、文本选区上的内联 AI 操作条 | 规划 |

## 3. 设计原则

1. **过程透明**：推理轨迹默认折叠，只展示标题与摘要；状态用语义色（主色 / 成功 / 失败 / 信息 / 占位），不靠单色文字暗示。
2. **可控与可中断**：生成中必须提供停止入口；提交 / 停止状态互斥，避免重复提交。
3. **输入法安全**：Enter 提交不能误伤 CJK IME 组合输入；WPF 检查 `Key.ImeProcessed`，WinForms 在内部编辑器拦截 `WM_IME_STARTCOMPOSITION` / `WM_IME_ENDCOMPOSITION`。
4. **内容即数据**：附件、步骤都是可绑定集合与模型对象；状态变化通过 `INotifyPropertyChanged` 驱动刷新，不解析富文本或脚本。
5. **主题是数据**：所有颜色 / 尺寸 / 圆角 / 字号来自令牌；WPF `DynamicResource`，WinForms 从 `ElWinTheme` 取色并缓存字体（编辑器字体经 `ElTrackedFont`）。
6. **无障碍**：输入框与发送按钮有可读名称 / 状态；轨迹支持键盘展开收起，暴露 `AccessibleRole`。

## 4. M1 设计与验收

### 4.1 `ElPromptComposer`

公共属性：`Text`（双向）、`Placeholder`、`ModelName`、`StatusText`、`IsStreaming`、`SubmitOnEnter`、`SendText`、`StopText`、只读 `CanSubmit` / `ActionText` / `IsActionEnabled`；集合 `Attachments`；事件 `SendRequested`、`StopRequested`、`TextChanged`；方法 `Submit()`、`AddAttachment(name, detail)`、`RemoveAttachment(item)`、`Clear()`。

交互：非空且非流式时可发送；Enter 在 `SubmitOnEnter=true` 时发送（Shift+Enter 换行）；流式中按钮显示 `StopText` 并触发 `StopRequested`；附件可逐个移除。

### 4.2 `ElReasoningTrace`

公共属性：`Title`、`Summary`、`IsExpanded`（双向，默认 false）、`IsRunning`；集合 `Items`；事件 `ExpandedChanged`。
模型 `ElReasoningStep`：`Title`、`Detail`、`Status`（`Pending / Running / Success / Error / Skipped`）、`DurationText`，实现 `INotifyPropertyChanged`。

交互：点击头部或键盘切换展开；展开后逐步展示状态点、标题、状态文本、耗时与说明；`IsRunning=true` 时头部有运行中提示。

### 4.3 验收标准

- WPF / WinForms 均提供控件、样式 / 自绘、XML 文档、PublicAPI 条目。
- WPF 模板装载 + 行为 + 主题切换测试；WinForms 行为 + 渲染 + 键盘测试。
- WPF Demo 与 WinForms Demo 各新增 AI 页面与导航入口；ScreenshotRunner 各新增浅 / 深两张截图并入库基线。
- `dotnet build ElPlus.sln -warnaserror` 0 警告 0 错误；两套测试串行全绿；ApiGen 目录刷新；README 计数守卫通过。

### 4.4 M1 交付记录（2026-12-28）

- **模型**：`src/ElPlus.Wpf/Models/ElAiModels.cs`、`src/ElPlus.WinForms/Models/ElAiModels.cs`（`ElPromptAttachment`、`ElReasoningStepStatus`、`ElReasoningStep`）。
- **WPF**：`src/ElPlus.Wpf/Controls/ElPromptComposer.cs`、`ElReasoningTrace.cs` + `src/ElPlus.Wpf/Themes/Controls/ElPromptComposer.xaml`、`ElReasoningTrace.xaml`；组件令牌追加到 `src/ElPlus.Wpf/Theme/ElComponentTokens.cs`，样式注册到 `Foundation.xaml`，公共 API 登记到 `PublicAPI.Unshipped.txt`。
- **WinForms**：`src/ElPlus.WinForms/Controls/ElPromptComposer.cs`、`ElReasoningTrace.cs`，原生自绘 + 内部多行 `TextBox`（`ElTrackedFont` 管理字体、`WM_IME_*` 保护组合输入）；公共 API 登记到 `PublicAPI.Unshipped.txt`。
- **Demo**：`src/ElPlus.Demo/Pages/AiPage.xaml(.cs)` 与 `src/ElPlus.WinForms.Demo/Pages/AiPage.cs`，导航入口「AI 场景」；截图基线新增 WPF `117-ai-light.png` / `118-ai-dark.png`（共 118 张）与 WinForms `wf-27-ai-light.png` / `wf-28-ai-dark.png`（共 28 张）。
- **测试**：`tests/ElPlus.Tests/ElAiControlsTests.cs`（6 条，模板装载 / 行为 / 状态映射 / 主题切换 / 附件模板生成）与 `tests/ElPlus.WinForms.Tests/ElAiControlsTests.cs`（6 条，net9.0-windows 与 net48 双目标）。
- **验证**：`dotnet build ElPlus.sln -warnaserror` 0 警告 0 错误；WPF 测试 966/966；WinForms 测试 net9.0-windows 344/344、net48 344/344；视觉基线 WPF 116/116 旧图零回归（阈值 2%）+ 2 张新基线、WinForms 26/26 旧图零回归（阈值 7%）+ 2 张新基线。

## 5. M2 设计与验收

### 5.1 公共模型与控件

- **`ElChatStream`**：属性 `Messages`（`ElChatStreamMessage` 集合）、`AutoFollow`（默认 `true`）；事件 `RetryRequested`（`ElChatRetryEventArgs`）；方法 `ScrollToEnd()`。模型 `ElChatStreamMessage`：`Text` / `Author` / `IsUser` / `IsStreaming` / `IsError` / `ErrorText` / 只读 `DisplayText`（流式时追加光标“▍”），实现 `INotifyPropertyChanged`，`Text` / `IsStreaming` 变化同时通知 `DisplayText`。流式插入与属性变化在 `AutoFollow=true` 时自动滚动到底部；失败消息展示错误文案与重试按钮，点击触发 `RetryRequested` 由宿主重新请求；用户气泡靠右主色、助手靠左中性色。WPF 模板部件 `PART_Border` / `PART_ScrollViewer` / `PART_Messages`；WinForms 自绘并支持滚轮 / PageUp / PageDown / Home / End / 方向键滚动。
- **`ElToolCallCard`**：属性 `Items`（`ElToolCall` 集合）。模型 `ElToolCall`：`Name` / `Summary` / `Arguments` / `Result` / `Status`（`ElToolCallStatus`：`Pending / Running / Success / Error`）/ `DurationText` / `IsExpanded`，实现 `INotifyPropertyChanged`。入参 / 结果按空值自动折叠；状态到标签与语义色映射（待调用 / 调用中 / 成功 / 失败）在 WPF 由模板触发器完成、WinForms 由 `GetStatusVisual` 完成。WPF 头部 ToggleButton 双向绑定 `IsExpanded`，WinForms 点击头部切换并自动调整高度。
- **`ElDiffView`**：属性 `Blocks`（`ElDiffBlock` 集合）；事件 `DecisionChanged`（`ElDiffDecisionEventArgs`）；方法 `Accept(block)` / `Reject(block)`（`null` 抛 `ArgumentNullException`，块不在集合中或决定未变化返回 `false`）。模型 `ElDiffLineKind`（`Context / Added / Removed`）、`ElDiffDecision`（`Pending / Accepted / Rejected`）、`ElDiffLine`（只读 `Kind` / `Text`）、`ElDiffBlock`（`Title` / `Lines` / `Decision` / 只读 `AddedCount` / `RemovedCount` / `Summary`，`Lines` 变化自动刷新计数与摘要并通知）。行前缀与语义背景色（`SuccessLight9` / `DangerLight9`）；已接受块禁用接受按钮、已拒绝块禁用拒绝按钮；模板按钮与公共方法共用决定逻辑。
- **`ElCitationList`**：属性 `Items`（`ElCitationItem` 集合）；事件 `ItemClicked`（`ElCitationEventArgs`）。模型 `ElCitationItem`：`Index`（≥ 1，否则 `ArgumentOutOfRangeException`）/ `Title`（非空白，否则 `ArgumentException`）/ `Domain` / `Snippet` / `Url`（自动 trim，可选字段空白转 `null`，只读）。空域名 / 摘要自动折叠；控件只抛出 `ItemClicked`，不自行打开链接；WinForms 支持鼠标点击整行、键盘 Up / Down 切换选中项与 Enter / Space 激活。
- **事件参数**：`ElChatRetryEventArgs(ElChatStreamMessage)`、`ElDiffDecisionEventArgs(ElDiffBlock, ElDiffDecision)`、`ElCitationEventArgs(ElCitationItem)`，构造函数对 `null` 抛 `ArgumentNullException`。

### 5.2 验收标准

- 与 M1 一致：WPF / WinForms 均提供控件、样式 / 自绘、XML 文档与 PublicAPI 条目；WPF 模板装载 + 行为 + 主题切换测试，WinForms 行为 + 渲染 + 真实鼠标 / 键盘交互测试；双端 Demo 页面与浅 / 深截图入库基线；ApiGen 目录刷新；README 计数守卫通过。
- 本次沉淀的陷阱：WPF 合并字典模板内的按钮样式必须定义在同文件局部 `x:Key`（不能 `StaticResource` 引用父 `Foundation.xaml`）；`DataTemplate` 内按模型属性触发用 `DataTemplate.Triggers`，控件自身 DP 用 `<Trigger Property>`；WinForms 交互测试经真实 `PostMessageW` 鼠标消息 / `SendKey` 与 internal 命中钩子（`GetRetryBounds` / `GetHeaderBounds` / `GetAcceptBounds` / `GetRejectBounds` / `GetItemBounds`），不反射私有方法。

### 5.3 M2 交付记录（2026-12-28）

- **模型**：`src/ElPlus.Wpf/Models/ElAiModels.cs`、`src/ElPlus.WinForms/Models/ElAiModels.cs`（`ElChatStreamMessage`、`ElToolCallStatus`、`ElToolCall`、`ElDiffLineKind`、`ElDiffDecision`、`ElDiffLine`、`ElDiffBlock`、`ElCitationItem`、`ElChatRetryEventArgs`、`ElDiffDecisionEventArgs`、`ElCitationEventArgs`）。
- **WPF**：`src/ElPlus.Wpf/Controls/ElChatStream.cs`、`ElToolCallCard.cs`、`ElDiffView.cs`、`ElCitationList.cs` + `src/ElPlus.Wpf/Themes/Controls/ElChatStream.xaml`、`ElToolCallCard.xaml`、`ElDiffView.xaml`、`ElCitationList.xaml`；组件令牌追加到 `src/ElPlus.Wpf/Theme/ElComponentTokens.cs`，4 个样式字典注册到 `Foundation.xaml`（局部按钮样式键 `ElChatStreamRetryButton` / `ElDiffAcceptButton` / `ElDiffRejectButton` / `ElCitationItemButton`）。
- **WinForms**：`src/ElPlus.WinForms/Controls/ElChatStream.cs`、`ElToolCallCard.cs`、`ElDiffView.cs`、`ElCitationList.cs`（GDI+ 自绘，主题色 / 字体全部走 `ElWinTheme` 令牌与缓存字体）；公共 API 登记到 `PublicAPI.Unshipped.txt`。
- **Demo**：`src/ElPlus.Demo/Pages/AiM2Page.xaml(.cs)`（导航「AI · 对话 / 工具 / 差异」）与 `src/ElPlus.WinForms.Demo/Pages/AiM2Page.cs`（同名导航，侧栏扩充为 15 个导航按钮并下移主题状态 / 切换按钮）；截图基线新增 WPF `119-ai-m2-light.png` / `120-ai-m2-dark.png`（共 120 张）与 WinForms `wf-29-ai-m2-light.png` / `wf-30-ai-m2-dark.png`（共 30 张）；ApiGen 目录刷新为 WPF 86 / WinForms 84 个控件目录项。
- **测试**：`tests/ElPlus.Tests/ElAiM2ControlsTests.cs`（6 条：模型校验与通知、ChatStream 模板与气泡 / 重试交互与主题、ToolCallCard 展开与状态映射、DiffView 接受拒绝与行渲染、CitationList 点击与字段折叠）与 `tests/ElPlus.WinForms.Tests/ElAiM2ControlsTests.cs`（5 条：模型、ChatStream 自动跟随 / 真实鼠标重试 / 主题、ToolCallCard 头部点击展开与状态视觉、DiffView 真实点击接受拒绝与行色、CitationList 鼠标 / 键盘激活与主题；net9.0-windows 与 net48 双目标）。
- **验证**：`dotnet build ElPlus.sln -warnaserror` 0 警告 0 错误；WPF 测试 972/972；WinForms 测试 net9.0-windows 349/349、net48 349/349；视觉基线 WPF 旧图 118/118 通过（最大变化 0.040%，阈值 2.00%，容差 24）+ 2 张新基线、WinForms 旧图 28/28 通过（最大变化 5.972%，阈值 7.00%，容差 24）+ 2 张新基线；两端 `--screenshot` 退出码 0。
