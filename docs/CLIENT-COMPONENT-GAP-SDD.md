# 客户端常用组件缺口审核与 SDD 实现计划

> 状态：非播放器项已全部交付（2026-12-29 更新）
> 目标：补齐“通用桌面客户端”高频缺口，让基于 ElPlus 开发微信类/工具类/后台类客户端时减少重复造轮子。
> 范围：本轮以 **WPF（ElPlus.Wpf）** 为先行实现端；WinForms 端按同规格后续补齐（需遵守 `ElWinOverlayManager` / `ElTrackedFont` / 自绘约束）。

## 1. 审核依据

- 已有控件清单：`src/ElPlus.Wpf/Controls`（106 文件，含拆分/辅助）、`src/ElPlus.WinForms/Controls`（107 文件）。
- 已交付边界：`docs/BACKLOG.md`（Element Plus 对齐范围已清零；不代表通用客户端场景无缺口）。
- 实际验证：已用 ElPlus 搭建微信风格示例 `src/ElPlus.WeChatDemo`，可运行但多处壳层能力需手写。

## 2. 缺口总表

| 优先级 | 编号 | 组件/能力 | 典型场景 | 当前状态 | 目标形态 | SDD 状态 |
|---|---|---|---|---|---|---|
| P0 | P0-1 | 主题化右键菜单 `ElContextMenu` | 会话列表、表格行、编辑器、文件树 | 有 `ElDropdown`/表格事件，但无通用附加属性菜单 | 附加属性 + 菜单模型 + OverlayManager | ✅ WPF 首版（含 Demo + 测试） |
| P0 | P0-2 | 主题化列表 `ElListBox` | 会话列表、搜索结果、设置项 | 直接用 WPF `ListBox` 手写样式 | ElPlus 默认样式/选中态/虚拟化/空态 | ✅ WPF 首版（含测试，WeChatDemo 已接入） |
| P0 | P0-3 | 路径选择 `ElPathPicker` | 导入导出、配置目录、附件选择 | 只有 `ElUpload`，无路径选取 | OpenFile/SaveFile/Folder + 文本框 + 命令 | ✅ WPF 首版（含测试） |
| P0 | P0-4 | 工具栏/状态栏 `ElToolBar` / `ElStatusBar` | 主窗口、编辑器、调试面板 | 手拼 `StackPanel` | 轻量容器 + 分隔/左右区域/密度令牌 | ✅ WPF 首版（含测试） |
| P0 | P0-5 | 侧栏面板 `ElSidePanel` | 聊天信息栏、筛选面板、属性面板 | `ElSplitter` 有但缺壳 | 标题栏/关闭/折叠/内容区 | ✅ WPF 首版（含测试） |
| P1 | P1-1 | 命令面板 `ElCommandPalette` | Ctrl+K 全局命令/搜索 | 需手拼 Dialog+Input+List | 搜索过滤/分组/快捷键/Enter 执行 | ✅ WPF + WinForms 增强版（全局快捷键 / 最近项 / 分组 / 键盘导航） |
| P1 | P1-2 | 通知中心 `ElNotificationCenter` | 持久告警/任务结果 | 只有瞬时 Message/Notification | 列表/已读/清空/时间 | ✅ WPF + WinForms 首版（含 Demo + 测试） |
| P1 | P1-3 | 搜索框 `ElSearchBox` | 列表/全局搜索 | `ElInput` 可拼 | 搜索图标/清空/快捷键/历史（可选） | ✅ WPF + WinForms 首版（含 Demo + 测试） |
| P1 | P1-4 | 图片裁剪 `ElImageCropper` | 头像/封面 | 无 | 裁剪框/缩放/输出 | ✅ WPF + WinForms 增强版（移动 / 8 向手柄 / 比例锁定 / 缩放与平移） |
| P1 | P1-5 | 向导 `ElWizard` | 分步流程 | `Steps+Form` 手拼 | Step 状态 + 上一步/下一步 | ✅ WPF + WinForms 首版（含 Demo + 测试） |
| P2 | P2-1 | 媒体播放器 `MediaPlayer` | 音视频播放 | 无（核心库零第三方依赖） | 独立扩展包（LibVLC/FFmpeg/MediaElement） | ⬜（明确排除，建议独立扩展包） |
| P2 | P2-2 | WPF 图表补齐 | 仪表盘 | WinForms 有 Chart，WPF 无 | 评估共享绘制模型或 WPF 原生图表 | ✅ WPF 首版（ElChart / ElPieChart / ElRadarChart，含 Demo + 截图 + 测试） |

## 3. SDD 总规则（每个组件必须走）

1. **Spec**：明确对应场景、API（属性/事件/命令/键盘/空态）、非目标。
2. **Design**：选基类/模板结构/令牌/Overlay 复用/状态机；确认不违反铁律（无硬编码颜色、DynamicResource、无新窗口）。
3. **Implementation**：`Controls/ElXxx.cs` + `Themes/Controls/ElXxx.xaml` + `Foundation.xaml` 注册 + Demo + 必要模型。
4. **Verification**：单测（默认值/模板装载/行为）+ `dotnet build` 0 警告 + 相关测试通过 + Demo 手工验证。

## 4. P0 详细规格

### P0-1 ElContextMenu（WPF 首版已完成）

**Spec**
- 场景：右键打开菜单；支持附加到任意 `FrameworkElement`。
- API（WPF 已实现）：
  - `ElContextMenu.ItemsSource` / `Command` / `CommandParameter` / `ItemTemplate` / `Placement` / `MaxHeight` 附加属性。
  - `ElContextMenu.Show(target, items, anchorPoint, command, itemTemplate)` 代码调用入口。
  - 命令参数：`ElContextMenuClickArgs`（`Item/MenuItem/Command/Parameter`），其中 `Parameter` 来自 `CommandParameter`（用于携带当前行数据）。
- 行为：右键/ContextMenuOpening 打开；点击项执行命令并关闭；点击外部/Esc 关闭；禁用项不可执行；菜单定位跟随鼠标（键盘触发定位到元素左下）。
- 非目标：首版不做多级子菜单、不做快捷键文本渲染（可后续）。

**Design**
- 复用 `ElDropdownItem` + `ElDropdownSurface/ElDropdownMenu/ElDropdownItemTemplate` 样式资源。
- 浮层：`OverlayManager.Show` + `OverlayOptions.AnchorRect`（新增）按鼠标点定位，`DismissOnClickOutside=true`，`DismissOnEscape=true`。
- 令牌：复用 Dropdown 令牌，无新增颜色字面量。

**Verification**
- 测试：`tests/ElPlus.Tests/ElContextMenuTests.cs`（附加属性 round-trip、显示+执行命令、禁用项不执行）通过。
- Demo：`src/ElPlus.WeChatDemo` 会话列表项已挂右键菜单（置顶会话/标为未读/删除会话）。

### P0-2 ElListBox

**Spec**
- 场景：替代手写 WPF ListBox 样式的常规列表。
- API：继承 `ListBox` 或封装；`EmptyText`、`ItemHeight`（可选）、保持虚拟化。
- 行为：默认主题化 item（hover/selected/disabled），键盘上下选择，空态显示。
- 非目标：首版不做拖拽排序。

**Design**
- `Controls/ElListBox.cs` + `Themes/Controls/ElListBox.xaml`；默认 ItemContainerStyle 走令牌。
- 必须保持 `VirtualizingPanel.IsVirtualizing=True`。

**Verification**
- 模板装载、选中项、空态、虚拟化属性守卫。

### P0-3 ElPathPicker

**Spec**
- 场景：选择文件/目录/保存路径。
- API：`Path`（双向）、`Mode`（OpenFile/SaveFile/Folder）、`Filter`、`Title`、`Placeholder`、`ButtonText`、`IsReadOnly`。
- 行为：点击按钮打开系统对话框；选中后写入 Path；取消不改变。
- 非目标：不做上传传输（已有 `ElUpload`）。

**Design**
- 组合控件：`ElInput` + `ElButton`；对话框调用放在控件内部但可通过事件/命令拦截（`PathPicking` 可取消）。
- 零第三方依赖（使用 Win32/WPF 原生对话框）。

**Verification**
- 属性默认值/模板装载/命令触发逻辑（对话框交互用可注入服务或仅测取消路径）。

### P0-4 ElToolBar / ElStatusBar

**Spec**
- 统一主窗口工具栏/状态栏容器与样式。
- API：`ElToolBar`（`Orientation`/`Spacing` 可选）、`ElStatusBar`（Left/Right 区域或简单 `ItemsControl`）。
- 非目标：不做 Ribbon。

**Design**
- 轻量 `ItemsControl`/`ContentControl` 样式，优先复用 `ElSpace`/Border 令牌。

### P0-5 ElSidePanel

**Spec**
- 标题、关闭按钮、内容、可折叠。
- API：`Title`、`IsOpen`、`Closable`、`HeaderExtra`。

**Design**
- `ContentControl` 模板；关闭仅隐藏/触发事件。

## 5. 本轮执行顺序

1. 产出本文档（Spec 总览）。✅ 本文档
2. 实现 P0-1 `ElContextMenu`（WPF）+ WeChatDemo 接入验证。
3. 实现 P0-2 `ElListBox`（WPF）+ WeChatDemo 会话列表替换验证。
4. 实现 P0-3 `ElPathPicker`（WPF）+ Demo 验证。
5. 实现 P0-4 `ElToolBar/ElStatusBar`（WPF）。
6. 实现 P0-5 `ElSidePanel`（WPF）。
7. 构建/测试/文档回写。

## 6. 验收

- `dotnet build ElPlus.sln` 0 警告 0 错误。
- 新增控件均有测试（默认值/模板装载/关键行为）。
- Demo 至少有一处真实使用（WeChatDemo 或 ElPlus.Demo）。
- 不违反 `docs/STANDARDS.md` 铁律。

## 7. 变更记录

| 日期 | 变更 |
|---|---|
| 2026-12-29 | 初版：审核通用客户端缺口并给出 P0-P2 SDD 实现计划；P0-1~P0-5 进入开发队列 |
| 2026-12-29 | 完成 P0-1 `ElContextMenu`（WPF）：附加属性 + `OverlayManager` + `AnchorRect` 鼠标定位 + `ElContextMenuClickArgs`；新增测试 `ElContextMenuTests`；WeChatDemo 会话列表接入右键菜单 |
| 2026-12-29 | 完成 P0-2 `ElListBox`（WPF）：主题化 ListBox（虚拟化/空态/令牌样式）；新增测试 `ElListBoxTests`；WeChatDemo 会话/联系人列表替换为 `ElListBox` |
| 2026-12-29 | 完成 P0-3 `ElPathPicker`（WPF）：OpenFile/SaveFile/Folder 三模式路径选择；新增测试 `ElPathPickerTests` |
| 2026-12-29 | 完成 P0-4 `ElToolBar`/`ElStatusBar`（WPF）：轻量窗口壳容器；新增测试 `ElToolBarTests`/`ElStatusBarTests` |
| 2026-12-29 | 完成 P0-5 `ElSidePanel`（WPF）：标题/关闭/扩展区/内容区容器；新增测试 `ElSidePanelTests`；`dotnet build ElPlus.sln` 0 警告 0 错误 |
| 2026-12-29 | 完成 P1-1~P1-5 与 WinForms 同步（10 个客户端提效组件双端交付，含 `ClientPage` Demo 与测试） |
| 2026-12-29 | 完成 P2-2 WPF 图表首版：`ElChart` / `ElPieChart` / `ElRadarChart`（自绘 + 令牌 + 主题派生色板）；新增 `ChartPage` Demo、`125/126` 深浅主题截图、`ElChartTests`；同步 PublicAPI / README 计数 / 守卫白名单 |
| 2026-12-29 | 完成 P1-1 `ElCommandPalette` 增强（WPF + WinForms）：全局快捷键（默认 Ctrl+K 可配置/可禁用）、最近使用（置顶 + 去重 + 上限）、调用方分组 + 最近分组 + 空态、搜索键盘导航（上下 / 翻页 / 首尾 / 回车 / Esc）、点击执行；`ElClientEnhancementTests` 与 `ElCommandPaletteTests` 补齐 |
| 2026-12-29 | 完成 P1-4 `ElImageCropper` 增强（WPF + WinForms）：选区移动、8 向手柄缩放、`AspectRatio` 比例锁定与归一、`Zoom` 1–8（Ctrl+滚轮）、放大后平移、遮罩与手柄视觉；`ElImageCropperTests` 与 `ElClientEnhancementTests` 补齐 |
| 2026-12-29 | 补齐 WPF 独有工业小件：`ElBattery` / `ElSignal` / `ElLedLabel` / `ElGauge`（`ElIndustrial.cs` + 4 个隐式样式 + `Foundation.xaml` 注册 + `ElIndustrialTests` + `ChartPage` 展示 + `127/128` 深浅主题截图）；同步 PublicAPI / README 计数（125 个公开控件类 / 120 个源文件） |

## 8. P1/P2 本轮补齐记录

| 编号 | 结果 | 说明 |
|---|---|---|
| P1-3 `ElSearchBox` | ✅ WPF 首版 | 基于 `ElInput` 封装搜索/清空/Enter/防抖；测试 `ElSearchBoxTests` |
| P1-1 `ElCommandPalette` | ✅ WPF 首版 | Overlay 命令面板（搜索过滤/列表执行/命令回调）；测试 `ElCommandPaletteTests` |
| P1-2 `ElNotificationCenter` | ✅ WPF 首版 | 持久通知列表（Add/MarkAllRead/Clear）；测试 `ElNotificationCenterTests` |
| P1-5 `ElWizard` | ✅ WPF 首版 | 基于 `Selector` 的步骤容器（上一步/下一步/完成）；测试 `ElWizardTests` |
| P1-4 `ElImageCropper` | ✅ WPF 基础版 | `CropRect + Crop()` 导出裁剪位图（先满足头像/封面基础链路）；测试 `ElImageCropperTests` |
| P2-1 媒体播放器 | ⏭ 不入核心库 | 音视频播放依赖解码/播放内核（MediaElement/LibVLC/FFmpeg），与核心库“零第三方运行时依赖”冲突；建议单独扩展包 `ElPlus.Media` |
| P2-2 WPF 图表 | ✅ WPF 首版（专项补齐） | 新增 `ElChart`（柱 / 折线 / 面积 / 散点混排、堆叠、图例、悬停提示）、`ElPieChart`（实心饼 / 环形、百分比、悬停偏移）、`ElRadarChart`（多系列多边形）；`Theme/ElChartPalette.cs` 从主题主色派生系列色；三件套 + `Foundation.xaml` 注册 + `ChartPage` Demo + `125/126` 截图 + `ElChartTests`（6 个测试） |
| WinForms 同步 | ✅ 已完成 | 10 个客户端提效组件（`ElListBox` / `ElPathPicker` / `ElToolBar` / `ElStatusBar` / `ElSidePanel` / `ElSearchBox` / `ElCommandPalette` / `ElNotificationCenter` / `ElWizard` / `ElImageCropper`）已补齐，含 `ClientPage` Demo 与 `ElClientEnhancementTests` |


## 9. 继续补齐（本次响应）

- ✅ ElPlus.Demo 新增 `ClientPage`（“客户端 · 搜索 / 菜单 / 面板”）展示：`ElSearchBox` / `ElPathPicker` / `ElListBox` / `ElContextMenu` / `ElCommandPalette` / `ElNotificationCenter` / `ElWizard` / `ElImageCropper`
- ✅ ScreenshotRunner 增加 `123-client-light.png` / `124-client-dark.png`
- ✅ WPF 构建与守卫通过；WPF 全量测试通过（996/996）
- ✅ P2-2 WPF 图表首版落地：`ElChart` / `ElPieChart` / `ElRadarChart` + `ElChartPaint` 共用绘制辅助 + `ElChartPalette` + 49 个图表组件令牌
- ✅ `ElPlus.Demo` 新增 `ChartPage`（“图表 · 柱 / 饼 / 雷达”）并在 `ScreenshotRunner` 增加 `125-chart-light.png` / `126-chart-dark.png`（已检查深浅两套主题截图）
- ✅ 新增 `tests/ElPlus.Tests/ElChartTests.cs`（默认值、命中测试、饼/环布局、雷达钳制、双主题渲染、色板派生）
- ✅ 公开 API 条目同步到 `src/ElPlus.Wpf/PublicAPI.Unshipped.txt`；README 控件计数更新为 121 个公开控件类 / 119 个源文件
- ✅ 守卫白名单登记：`ElChartPalette.cs` 加入 `ColorAlgorithmWhitelist`；`ElChartSeries` / `ElPieSlice` / `ElRadarSeries` 加入 `noTemplateControls`

## 9.1 本轮增强与工业小件记录（2026-12-29）

- ✅ `ElCommandPalette`（WPF + WinForms）：新增 `HotKey` / `HotKeyEnabled` / `RecentLimit` / `RecentItems` / `ClearRecent()` 与 `ElCommandPaletteItem.Group`；分组头 + 最近使用置顶 + 空态；搜索框键盘导航；WinForms owner-draw 分组头与 Form.KeyPreview 全局快捷键；本地化新增 `el.commandPalette.recent/other/empty`（8 套语言）
- ✅ `ElImageCropper`（WPF + WinForms）：`AspectRatio`、`Zoom` 两个新属性；移动 / 8 向缩放 / 比例锁定 / 缩放平移；WPF 四块遮罩 + 手柄（`ElBrushMask` + 令牌）；WinForms 同交互与自绘；`ClientPage` 提示更新
- ✅ WPF 工业小件：`ElBattery` / `ElSignal` / `ElLedLabel` / `ElGauge`（`Controls/ElIndustrial.cs`、4 个 `Themes/Controls/El*.xaml`、`Foundation.xaml` 注册、20+ 组件令牌、`ElIndustrialTests` 3 个测试）
- ✅ 截图：`125/126` 重拍（ChartPage 标题含工业小件）、`127-chart-industrial-light.png` / `128-chart-industrial-dark.png` 工业小件特写；`123/124` 重拍（ClientPage 裁剪器提示与比例锁定示例）

## 10. 仍未完成（客观剩余）

- ⏭ P2-1 媒体播放器（用户已明确排除，不入核心库；如需可做独立扩展包 `ElPlus.Media`）
- 其余客户端缺口（含 `ElCommandPalette` / `ElImageCropper` 增强与工业小件双端对齐）均已交付
