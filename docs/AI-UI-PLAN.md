# AI 场景界面元素方案计划

> 状态：M1 / M2 / M3 已交付（2026-12-28），M4 已交付（2026-12-29）；目标：在不破坏 ElPlus 现有令牌 / 主题 / 浮层约束的前提下，补齐 AI 交互所需的原生组件族。
> 约束：无第三方运行时依赖；不执行 AI 生成的任意 HTML / 脚本；外观全部走令牌；WPF 与 WinForms 均以各自原生机制实现。

## 1. 目标

把当下 AI 产品里反复出现的交互原语沉淀为可复用的 ElPlus 控件，统一处理「输入 → 执行 → 过程透明 → 结果核验」：

- **输入**：支持多行、附件、快捷提交、流式停止的提示词编辑器（`ElPromptComposer`）。
- **过程**：可折叠、可逐项更新状态的推理 / 工具执行轨迹（`ElReasoningTrace`）。
- **对话与核验（M2）**：流式对话、工具调用卡片、Diff 审核、引用来源。
- **产物与编排（M3）**：产物卡片、Agent 计划、上下文计量、模型选择器、快捷建议指令、内联 AI 工具条。
- **审批与执行闭环（M4）**：人工审批卡片、终端输出视图、多 Agent 协作树，以及 Markdown 流式输出与代码块复制。

## 2. 组件路线图

| 批次 | 组件 | 说明 | 状态 |
| --- | --- | --- | --- |
| M1 | `ElPromptComposer` | 多行提示词输入、占位文案、附件 chip、模型 / 状态信息、Enter 发送 / Shift+Enter 换行、流式时切换为停止按钮 | 已交付（2026-12-28） |
| M1 | `ElReasoningTrace` | 可折叠思考 / 执行轨迹，步骤状态（待处理 / 进行中 / 成功 / 失败 / 跳过）与耗时 | 已交付（2026-12-28） |
| M2 | `ElChatStream` | 流式消息列表：光标输出、失败重试、滚动跟随 | 已交付（2026-12-28） |
| M2 | `ElToolCallCard` | 工具调用卡片：入参 / 结果折叠、运行状态、耗时 | 已交付（2026-12-28） |
| M2 | `ElDiffView` | 代码 / 文本变更审核：新增 / 删除行高亮、逐块接受或拒绝 | 已交付（2026-12-28） |
| M2 | `ElCitationList` | 引用来源列表：编号、域名、摘要、点击跳转 | 已交付（2026-12-28） |
| M3 | `ElArtifactCard` | 生成产物卡片：文件 / 图表 / 代码预览与下载动作 | 已交付（2026-12-28） |
| M3 | `ElAgentPlan` | Agent 任务计划：步骤、依赖、状态与重新执行 | 已交付（2026-12-28） |
| M3 | `ElContextMeter` / `ElModelPicker` | 上下文用量计、模型选择器（浮层） | 已交付（2026-12-28） |
| M3 | `ElSuggestionChips` / `ElInlineAiToolbar` | 快捷建议指令、文本选区上的内联 AI 操作条 | 已交付（2026-12-28） |
| M4 | `ElApprovalCard` | 人工审批卡片：风险徽标 / 工具参数 / 允许本次 · 始终允许 · 拒绝 / 决策结果条 | 已交付（2026-12-29） |
| M4 | `ElTerminalView` | 终端输出视图：按行类型着色 / 运行状态与退出码 / AppendChunk 合并 / 自动滚动 | 已交付（2026-12-29） |
| M4 | `ElAgentTree` | 多 Agent 协作树：层级缩进 / 展开收起 / 五态状态点 / 键盘操作 | 已交付（2026-12-29） |
| M4 | `ElMarkdown` 增强 | 流式光标 / `AppendChunk` / `Clear` / 围栏代码块语言标签与复制事件 | 已交付（2026-12-29） |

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

## 6. M3 设计与验收

### 6.1 公共模型与控件

- **`ElArtifactCard`**：属性 `Title`（默认「未命名产物」）/ `Kind`（`ElArtifactKind`：`File / Chart / Code`）/ `Subtitle` / `Preview` / `SizeText` / `DownloadText`（默认「下载」）；事件 `DownloadRequested`（只抛事件，不自行打开或保存文件）；`Kind` 到徽标文案与语义色映射（文件：`FillLight` / `TextSecondary`，图表：`PrimaryLight9` / `Primary`，代码：`SuccessLight9` / `Success`）；空 Subtitle / Preview / SizeText 自动折叠。WPF 模板部件 `PART_Border` / `PART_ActionButton`。
- **`ElAgentPlan`**：属性 `Title` / `Summary` / `Items`（`ElAgentStep` 集合）；方法 `Retry(ElAgentStep step)`（`null` 抛 `ArgumentNullException`，外部步骤或不可重试返回 `false`，Error / Skipped 置为 Running 并触发事件后返回 `true`）；事件 `StepRetryRequested`（`ElAgentStepEventArgs`）。模型 `ElAgentStep`：`Title` / `Detail` / `Status`（`ElAgentStepStatus`：`Pending / Running / Success / Error / Skipped`）/ `DurationText` / `DependsOn` / 只读 `IsRetryEnabled`（`Status is Error or Skipped`），实现 `INotifyPropertyChanged`。状态五态文案与语义色（待执行：`TextPlaceholder` 描边圆点；执行中：`Primary`；已完成：`Success`；失败：`Danger`；已跳过：`Info`）在 WPF 由模板触发器 / WinForms 自绘映射；重试按钮仅对可重试步骤启用；Detail / DependsOn / DurationText / Summary 空值自动折叠。WPF 模板部件 `PART_Border` / `PART_Items`。
- **`ElContextMeter`**：属性 `Title` / `Used` / `Limit` / `WarningThreshold`（默认 `0.75`）/ `DangerThreshold`（默认 `0.9`）；只读 `Ratio`（`Limit > 0` 时 `Clamp(Used / Limit, 0, 1)`，否则 0）/ `State`（`ElContextMeterState`：`Normal / Warning / Danger`）/ `DisplayText`（`"{Used:N0} / {Limit:N0}"`，`Limit <= 0` 时仅 `Used`）/ `PercentText`（`Ratio` 四舍五入（AwayFromZero）百分比，`Limit <= 0` 时为 `--`）。WPF 负值由 `ValidateValueCallback` 抛 `ArgumentException`；WinForms setter 将负值 clamp 为 0。`State` 到进度条与百分比颜色（`Primary` / `Warning` / `Danger`）由 WPF 模板触发器 / WinForms 自绘完成；`PART_Progress.Value` 绑定只读 `Ratio` 显式声明 `Mode=OneWay`（`ProgressBar.Value` 元数据默认 TwoWay）。WPF 模板部件 `PART_Border` / `PART_Progress`。
- **`ElModelPicker`**：属性 `Models`（`ElModelOption` 集合）/ `SelectedModel` / `Title` / `Placeholder`（默认「选择模型」）/ `IsOpen`（默认 `false`，双向绑定）/ 只读 `HasSelection` / `DisplayText`（无选中显示 `Placeholder`）/ `DisplayDetail`（Provider 与 Detail 均有则 `"{Provider} · {Detail}"`，仅一项取该项，均无返回空串）；方法 `Open()` / `Close()` / `Toggle()`；事件 `SelectionChanged`。`SelectedModel` 不属于 `Models` 抛 `ArgumentException`；`Models` 移除选中项或清空时同步清空选中并触发 `SelectionChanged`；空集合或控件卸载时忽略 / 关闭浮层。模型 `ElModelOption`：`Name`（非空白，否则 `ArgumentException`）/ `Provider` / `Detail`（trim，空白转 `null`）。WPF 浮层经 `OverlayManager.Show(..., MatchTargetWidth = true, Placement = BottomStart, Flip = true, DismissOnClickOutside / DismissOnEscape = true)`，列表键盘 Down / Up / Enter / Space / Escape 选择与关闭；模板部件 `PART_Border` / `PART_Toggle`，局部样式 `ElModelPickerItemTemplate` / `ElModelPickerListItem` / `ElModelPickerList` / `ElModelPickerPopupSurface` / `ElModelPickerToggleButton`。WinForms 浮层经 `ElWinOverlayManager.ShowDropdown` + 辅助面板 `ModelDropdownList`（扣除浮层 1px 边框内边距后宽度不小于控件宽度减 2、悬停 / 键盘 / 滚轮滚动、真实点击提交后关闭并还原焦点）。
- **`ElSuggestionChips`**：属性 `Header`（默认「试试这样问」，空值折叠）/ `Items`（`ElSuggestionItem` 集合）；事件 `ItemClicked`（`ElSuggestionEventArgs`）。模型 `ElSuggestionItem`：`Text`（非空白，否则 `ArgumentException`）/ `Hint`（trim，空白转 `null`）；Chip 显示 `Text`，`Hint` 非空时作为 ToolTip / 说明。WPF 模板部件 `PART_Border` / `PART_Items`，局部样式 `ElSuggestionChipButton`；WinForms 按可用宽度自动换行、随增删项调整高度，支持鼠标点击与键盘 Left / Right / Enter / Space。
- **`ElInlineAiToolbar`**：属性 `Label`（默认 `"AI"`，空值折叠徽标）/ `Actions`（`ElInlineAction` 集合）；事件 `ActionInvoked`（`ElInlineActionEventArgs`）。模型 `ElInlineAction`：`Id`（非空白，否则 `ArgumentException`）/ `Text`（非空白，否则 `ArgumentException`）。WPF 模板部件 `PART_Border` / `PART_Actions`，局部样式 `ElInlineAiToolbarActionButton`；WinForms 自绘操作按钮支持鼠标点击与键盘 Left / Right / Enter / Space，禁用态不触发事件。
- **事件参数**：`ElAgentStepEventArgs(ElAgentStep)`、`ElSuggestionEventArgs(ElSuggestionItem)`、`ElInlineActionEventArgs(ElInlineAction)`，构造函数对 `null` 抛 `ArgumentNullException`。

### 6.2 验收标准

- 与 M1 / M2 一致：WPF / WinForms 均提供控件、样式 / 自绘、中文 XML 文档与 `PublicAPI.Unshipped.txt` 条目；WPF 模板装载 + 行为 + 主题切换测试，WinForms 行为 + 渲染 / 布局 + 真实鼠标 / 键盘交互测试；双端 Demo 页面与浅 / 深截图入库基线；ApiGen 目录刷新；README 计数守卫通过。
- 验收关注点：模型构造校验与 `INotifyPropertyChanged` 通知；空字段 / 空标题折叠；状态到语义色映射（深浅主题均校验）；`ElModelPicker` 浮层开关 / 键盘 / 真实点击提交 / 集合移除同步 / 卸载与禁用关闭；WinForms 侧栏扩充为 16 个导航按钮后整批重拍 32 张截图基线。

### 6.3 M3 交付记录（2026-12-28）

- **模型**：`src/ElPlus.Wpf/Models/ElAiModels.cs`、`src/ElPlus.WinForms/Models/ElAiModels.cs`（`ElArtifactKind`、`ElAgentStepStatus`、`ElAgentStep`、`ElModelOption`、`ElSuggestionItem`、`ElInlineAction`、`ElContextMeterState`、`ElAgentStepEventArgs`、`ElSuggestionEventArgs`、`ElInlineActionEventArgs`）。
- **WPF**：`src/ElPlus.Wpf/Controls/ElArtifactCard.cs`、`ElAgentPlan.cs`、`ElContextMeter.cs`、`ElModelPicker.cs`、`ElSuggestionChips.cs`、`ElInlineAiToolbar.cs` + `src/ElPlus.Wpf/Themes/Controls/` 下 6 个同名 `.xaml`；组件令牌追加到 `src/ElPlus.Wpf/Theme/ElComponentTokens.cs`（6 组），6 个样式字典注册到 `Foundation.xaml`；局部样式键 `ElArtifactDownloadButton` / `ElAgentPlanRetryButton` / `ElContextMeterBar` / `ElModelPickerItemTemplate` / `ElModelPickerListItem` / `ElModelPickerList` / `ElModelPickerPopupSurface` / `ElModelPickerToggleButton` / `ElSuggestionChipButton` / `ElInlineAiToolbarActionButton`；公共 API 登记到 `PublicAPI.Unshipped.txt`。
- **WinForms**：`src/ElPlus.WinForms/Controls/ElArtifactCard.cs`、`ElAgentPlan.cs`、`ElContextMeter.cs`、`ElModelPicker.cs`、`ElSuggestionChips.cs`、`ElInlineAiToolbar.cs` 与浮层辅助面板 `ModelDropdownList.cs`（GDI+ 自绘，颜色 / 字体全部走 `ElWinTheme` 令牌与缓存字体，浮层经 `ElWinOverlayManager.ShowDropdown`）；公共 API 登记到 `PublicAPI.Unshipped.txt`。
- **Demo**：`src/ElPlus.Demo/Pages/AiM3Page.xaml(.cs)`（导航「AI · 产物 / 计划 / 用量」）与 `src/ElPlus.WinForms.Demo/Pages/AiM3Page.cs`（同名导航；侧栏扩充为 16 个导航按钮，导航区与主题按钮位置随之下移）；截图基线新增 WPF `121-ai-m3-light.png` / `122-ai-m3-dark.png`（共 122 张）与 WinForms `wf-31-ai-m3-light.png` / `wf-32-ai-m3-dark.png`（共 32 张，旧 30 张因侧栏新增导航按钮整批重拍）；ApiGen 目录刷新为 WPF 92 / WinForms 90 个控件目录项。
- **测试**：`tests/ElPlus.Tests/ElAiM3ControlsTests.cs`（7 条：模型校验与通知、ArtifactCard 类型映射 / 折叠 / 下载与主题、AgentPlan 重试状态 / 折叠 / 主题、ContextMeter 派生状态边界 / 阈值 / 模板与主题、ModelPicker 浮层开关 / 键盘选择 / 集合同步 / 主题、SuggestionChips 点击 / 折叠 / 换行 / 主题、InlineAiToolbar 点击 / 标签折叠 / 主题）与 `tests/ElPlus.WinForms.Tests/ElAiM3ControlsTests.cs`（7 条：模型、ArtifactCard 布局 / 真实点击 / 键盘 / 主题、AgentPlan 状态视觉 / 重试按钮命中 / 真实点击 / 主题、ContextMeter 边界 / 阈值 / 小比例渲染 / 主题、ModelPicker 选择 / 浮层 / 键盘 / 真实点击提交 / 滚轮 / 主题、SuggestionChips 换行 / 点击 / 键盘 / 禁用 / 主题、InlineAiToolbar 点击 / 键盘 / 禁用 / 标签折叠 / 主题；net9.0-windows 与 net48 双目标）。
- **验证**：`dotnet build ElPlus.sln -warnaserror` 0 警告 0 错误；WPF 测试 979/979；WinForms 测试 net9.0-windows 356/356、net48 356/356；视觉基线 WPF 旧图 120/120 通过（阈值 2.00%，容差 24）+ 2 张新基线；WinForms 旧 30 张中 28 张通过、2 张因侧栏第 16 个导航按钮超过 7% 阈值（最大 7.895%），已用新布局整批重拍 32 张基线；两端 `--screenshot` 退出码 0；重拍复验 `tools/visual_diff.py`：WPF 122/122 通过、WinForms 32/32 通过（退出码 0）。

## 7. M4 设计与验收（Human-in-the-loop 执行闭环）

> 背景：M1–M3 覆盖输入、过程、对话、产物与计划；M4 补齐 Agent 落地的关键后半段——**人工审批、终端执行输出、多 Agent / 子任务层级，以及 Markdown 流式渲染**。
> 约束延续：零第三方运行时依赖；协议无关（只收模型数据、抛事件，不调用 LLM / 终端进程）；WPF / WinForms 双端同规格实现。

### 7.1 公共模型与控件

- **`ElApprovalCard`**（人工审批 / 工具权限确认）
  - 模型：`ElApprovalRiskLevel`（`Low / Medium / High`）、`ElApprovalDecision`（`Pending / Approved / ApprovedAlways / Rejected`）、`ElApprovalDecidedEventArgs(ElApprovalDecision)`（构造函数校验定义值，未知值抛 `ArgumentOutOfRangeException`）。
  - 属性：`Title`（默认「操作确认」）、`ToolName`（工具标识，空白自动折叠）、`Description`（操作说明，空白自动折叠）、`Arguments`（参数 / 命令预览，空白自动折叠）、`RiskLevel`（默认 `Medium`）、`Decision`（默认 `Pending`）、`ApproveText`（默认「允许本次」）、`AlwaysText`（默认「始终允许」）、`RejectText`（默认「拒绝」）、`AllowAlways`（默认 `true`，为 false 时隐藏「始终允许」按钮）；只读 CLR 属性 `IsPending`。
  - 方法：`Approve()` / `ApproveAlways()` / `Reject()`；仅当 `Decision == Pending` 时把 `Decision` 置为目标值、触发 `Decided` 并返回 `true`；已决策或重复调用返回 `false`（不改变状态、不重复触发事件）。
  - 事件：`Decided`（`ElApprovalDecidedEventArgs`，携带新的决定）。
  - 外观映射：风险等级到徽标文案 / 语义色（低：`SuccessLight9` / `Success`；中：`WarningLight9` / `Warning`；高：`DangerLight9` / `Danger`）；待决策显示三枚操作按钮；已决策隐藏按钮并显示结果条与语义色（允许本次 / 始终允许：成功；拒绝：危险）。WPF 由 `ControlTemplate.Triggers` 完成，模板部件 `PART_Border` / `PART_ApproveButton` / `PART_AlwaysButton` / `PART_RejectButton`；WinForms 自绘并由 `GetRiskVisual` / `GetDecisionVisual` 提供相同映射，支持真实鼠标点击按钮；禁用态不触发决定。

- **`ElTerminalView`**（Agent 命令 / 沙箱终端输出）
  - 模型：`ElTerminalLineKind`（`Output / Command / Error / Info / Success`）、`ElTerminalLine`（`Text`（null 归空串）、`Kind`，实现 `INotifyPropertyChanged`，无参构造 + 可选参数构造）。
  - 属性：`Title`（默认「终端」）、`IsRunning`（默认 `false`）、`ExitCode`（`int?`，默认 `null`）、`AutoScroll`（默认 `true`）；只读派生属性 `StatusText`（就绪 / 运行中 / 已完成 · 退出码 0 / 失败 · 退出码 N）、`IsSuccess`（非运行且退出码为 0）、`IsError`（非运行且退出码非 0）；集合 `Lines`（`ElTerminalLine`）。
  - 方法：`AppendLine(text, kind = Output)`（新增一行）、`AppendChunk(text, kind = Output)`（与末行同类型则追加到末行 `Text`，否则新增一行；空 / null 文本忽略）、`Clear()`（清空输出行，不改变运行 / 退出码状态）。
  - 行为：输出区域等宽字体、按行类型映射前景色（默认常规 / 命令主色 / 错误危险 / 信息次要 / 成功成功）；运行状态与退出码映射状态文案与语义色；`AutoScroll=true` 时追加内容自动滚动到底部；空输出显示「暂无输出」。WPF 模板部件 `PART_Border` / `PART_Scroll` / `PART_Items`，样式设置最小 / 最大高度令牌（宿主可覆盖）；WinForms 自绘 + 滚轮 / 键盘（Up / Down / PageUp / PageDown / Home / End）滚动，暴露 internal `ScrollOffsetLines` / `MaxScrollLines` 供测试。

- **`ElAgentTree`**（多 Agent / 子任务层级）
  - 模型：`ElAgentNode`：`Title`、`Detail`（null 表示不展示）、`Status`（复用 `ElAgentStepStatus`：`Pending / Running / Success / Error / Skipped`）、`DurationText`（null 表示不展示）、`IsExpanded`（默认 `true`）、`Children`（`ObservableCollection<ElAgentNode>`，嵌套子节点）、只读 `HasChildren`（`Children` 变化时同步通知）；实现 `INotifyPropertyChanged`，无参构造 + 可选参数构造（title / detail / status / durationText / isExpanded）。
  - 属性：`Title`（默认「Agent 协作树」）、`Summary`（空白自动折叠）、`EmptyText`（默认「暂无 Agent 节点」）；集合 `Items`（顶层 `ElAgentNode` 集合）。
  - 行为：树形缩进展示每个节点的状态点 / 状态标签 / 标题 / 耗时 / 说明；展开 / 收起由 `IsExpanded` 双向驱动（WPF `TreeViewItem.IsExpanded` 绑定模型，折叠时隐藏子树；WinForms 扁平化可见节点并支持点击行切换与键盘 Up / Down / Left / Right / Space / Enter）；状态色与文案复用五态映射（待执行 / 执行中 / 已完成 / 失败 / 已跳过）。WPF 模板部件 `PART_Border` / `PART_Tree`，局部样式 `ElAgentTreeItemStyle`；WinForms 暴露 internal `GetRowBounds(index)` 供真实鼠标交互测试。

- **`ElMarkdown` 流式增强**（两端）
  - 新增：`IsStreaming`（默认 `false`，流式时预览末尾追加光标「▍」；WPF 隐藏编辑工具栏的格式插入按钮）、`AppendChunk(string chunk)`（空 / null 忽略；追加到 `Source` 并刷新预览，流式时自动滚动到底部）、`Clear()`（清空 `Source`）、事件 `CodeCopied`（`ElMarkdownCodeEventArgs(Code, Language)`，`Language` 可为 `null`；构造函数对 `Code` 为 null 抛 `ArgumentNullException`）。
  - 代码块增强：围栏代码块支持语言标签（` ```csharp ` 的 `csharp`）与复制入口；WPF 代码块段落顶部显示语言与「复制」链接（点击经剪贴板服务复制代码并触发 `CodeCopied`，复制失败不触发）；WinForms 代码块按等宽字体 + 填充背景渲染并显示语言标签，点击预览中代码块区域复制该块并触发 `CodeCopied`。

### 7.2 验收标准

- 与 M1–M3 一致：WPF / WinForms 均提供控件、样式 / 自绘、中文 XML 文档与 `PublicAPI.Unshipped.txt` 条目；WPF 模板装载 + 行为 + 主题切换测试；WinForms 行为 + 渲染 / 布局 + 真实鼠标 / 键盘交互测试（net9.0-windows 与 net48 双目标）。
- Agent 工作台示例：双端 Demo 各新增 `AiM4Page`（WPF 导航「AI · 审批 / 终端 / 协作树」、WinForms 导航「AI · 审批 / 终端 / 树」）串联 `ElApprovalCard` → `ElTerminalView` → `ElAgentTree` → `ElMarkdown` 流式输出，并新增浅 / 深截图基线入库。
- 模型校验与 `INotifyPropertyChanged` 通知；审批重复调用不重复触发；终端追加 / 截断 / 状态派生；协作树嵌套增删 / 折叠隐藏 / 展开恢复 / 键盘操作；Markdown 流式光标、分块追加、代码块复制事件。
- `dotnet build ElPlus.sln -warnaserror` 0 警告 0 错误；两套测试串行全绿；ApiGen 目录刷新；README 计数守卫通过。

### 7.3 M4 交付记录（2026-12-29）

- **模型**：`src/ElPlus.Wpf/Models/ElAiModels.cs`、`src/ElPlus.WinForms/Models/ElAiModels.cs`（`ElApprovalRiskLevel`、`ElApprovalDecision`、`ElApprovalDecidedEventArgs`、`ElTerminalLineKind`、`ElTerminalLine`、`ElAgentNode`、`ElMarkdownCodeEventArgs`）。
- **WPF**：`src/ElPlus.Wpf/Controls/ElApprovalCard.cs`、`ElTerminalView.cs`、`ElAgentTree.cs` 与 `ElMarkdown.cs` 流式 / 代码块增强 + `src/ElPlus.Wpf/Themes/Controls/ElApprovalCard.xaml`、`ElTerminalView.xaml`、`ElAgentTree.xaml`、`ElMarkdown.xaml`；组件令牌追加 ApprovalCard / TerminalView / AgentTree 三组到 `src/ElPlus.Wpf/Theme/ElComponentTokens.cs`，3 个样式字典注册到 `Foundation.xaml`；公共 API 登记到 `PublicAPI.Unshipped.txt`。`ElTerminalView` / `ElAgentTree` 空态绑定 `PART_Items.HasItems` / `PART_Tree.HasItems`，保证 `Clear()` 后占位提示恢复。
- **WinForms**：`src/ElPlus.WinForms/Controls/ElApprovalCard.cs`、`ElTerminalView.cs`、`ElAgentTree.cs` 与 `ElMarkdown.cs` 增强（GDI+ 自绘、等宽终端滚动与键盘 / 滚轮、协作树扁平化可见行与键盘、Markdown 代码块复制与流式光标）；公共 API 登记到 `PublicAPI.Unshipped.txt`。
- **Demo**：`src/ElPlus.Demo/Pages/AiM4Page.xaml(.cs)`（导航「AI · 审批 / 终端 / 协作树」）与 `src/ElPlus.WinForms.Demo/Pages/AiM4Page.cs`（导航「AI · 审批 / 终端 / 树」）；WinForms 侧栏导航改用 `ElSize.Small`（高 28）+ 6px 间距，使 18 个导航按钮全部可见；截图基线新增 WPF `129-ai-m4-light.png` / `130-ai-m4-dark.png`（共 130 张）与 WinForms `wf-33-ai-m4-light.png` / `wf-34-ai-m4-dark.png`（共 34 张，旧 32 张随侧栏紧凑布局整批重拍）；ApiGen 目录刷新为 WPF 112 / WinForms 103 个控件目录项。
- **测试**：`tests/ElPlus.Tests/ElAiM4ControlsTests.cs`（6 条：模型校验与通知、ApprovalCard 模板 / 风险与决策映射 / 真实按钮点击 / 重复调用 / 可选字段折叠 / 主题、TerminalView 行类型颜色 / AppendChunk / 状态派生 / 空态恢复 / 自动滚动、AgentTree 展开折叠双向绑定 / 五态映射 / 空态 / 主题、Markdown 流式光标 / AppendChunk / 代码块复制 / Clear / 主题）与 `tests/ElPlus.WinForms.Tests/ElAiM4ControlsTests.cs`（5 条：模型、ApprovalCard 布局 / 真实鼠标点击 / 禁用 / 主题、TerminalView 状态与键盘 / 滚轮滚动 / 主题、AgentTree 可见行 / 点击与键盘 / 折叠 / 禁用 / 五态 / 主题、Markdown 流式 / 代码块真实点击复制 / Clear / 主题；net9.0-windows 与 net48 双目标）。
- **验证**：`dotnet build ElPlus.sln --no-incremental -warnaserror`（Debug）与 `-c Release -warnaserror` 均 0 警告 0 错误；WPF 测试 1017/1017；WinForms 测试 net9.0-windows 372/372、net48 372/372；视觉基线 WPF 旧图 128/128 通过（阈值 2.00%，容差 24）+ 2 张新基线；WinForms 因侧栏紧凑布局整批重拍 34 张（wf-01–wf-34），重拍后 `tools/visual_diff.py` 34/34 通过（阈值 7.00%，容差 24）；两端 `--screenshot` 退出码 0，深浅主题新图人工目检通过。
