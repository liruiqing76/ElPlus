# Element Plus 语义成员缺口（WPF ↔ WinForms）

统计命令（**唯一的缺口口径来源**，不要再手写临时脚本，历史手写脚本口径漂移过）：

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File tools\parity-audit.ps1 -Detail
powershell -NoProfile -ExecutionPolicy Bypass -File tools\parity-audit.ps1 -Json
```

本机只有 Windows PowerShell 5.1（没有 `pwsh`），脚本必须保持 **纯 ASCII**：5.1 按 ANSI 代码页读取脚本文件，中文注释会解析失败（`Unexpected token ')'`）。中文说明写在本文档里。

## 判定规则

对 `src/ElPlus.Wpf/Controls/El*.cs` 逐个扫描公共成员，与 `src/ElPlus.WinForms/Controls/<同名>.cs` 比对，缺失者计为缺口。

**计入缺口**：公共属性、字段、方法、事件（`public` 且非 `override` / `abstract` / `const` / `static readonly`）。

**只统计文件主类型（同名控件类）的成员**。一个 `.cs` 文件常同时声明门面类与私有辅助类（如 `ElMessage.cs` 里的 `MessageHost` / `MessageEntry` / `HandleBinding`、`ElLoading.cs` 里的 `AttachedLoading` / `ServiceLoadingState`、`ElTable.cs` 里的 `ElTableRowsPanel`）。这些辅助类的公共成员是 WPF 实现细节，不是 Element Plus API；统计它们会把缺口数字虚高（曾让 `ElMessage` 凭空多出 9 项）。脚本用括号深度跟踪定位「最内层所在类型」，只收集主类型内的成员。

**不计入**：

1. **类型声明**（`public enum` / `class` / `record` / `struct` / `interface` / `delegate`）——目标统计的是 Element Plus 的*属性与事件*，WPF 文件里顺带声明的枚举（如 `public enum ElButtonType`）不是属性缺口。
2. **WPF 专有基础设施**——WinForms 自绘不走模板与视觉树，以下成员天然不存在：
   - 生命周期钩子 `On*`
   - 命令 `*Command` / `*Commands` / `CanExecute*` / `Execute`
   - `PropertyChanged` / `Model` / `Item` / `Timer` / `Handle(s)` / `IsClosed` / `Closed` / `Add` / `Remove` / `Change` / `Changed`
   - 由 `System.Windows.Forms.Control` 继承而来的事件（`TextChanged`、`FontChanged`、`BackColorChanged`、`ForeColorChanged`）——WinForms 控件天然继承，无需重新声明
   - 与 `System.Windows.Forms.Control` 已有成员同名且语义冲突的两项：`ElButton.Text`（WPF 为 bool 文字按钮，WinForms `Control.Text` 是按钮标题，已改名 `TextButton`）、`ElInputNumber.Controls`（WPF 为 bool 加减按钮开关，WinForms `Control.Controls` 是子控件集合，已改名 `ShowControls`）。两项已在 `docs/STANDARDS.md` 变更记录登记为破坏性重命名。
   - `IScrollInfo` 全套：`ScrollOwner`、`*Offset`、`Extent*`、`Viewport*`、`Can*Scroll`、`MouseWheel*`、`Line*` / `Page*`、`Set*Offset`、`MakeVisible`、`DoLayout`
   - 模板 / 样式面：`*Template`、`*ClassName`、`ElPopupEffect`、`PopperClass`、`Teleported`、`AppendToBody`
   - 令牌样板：`Size`、`ItemHeight`、`ItemPadding`、`ButtonHeight`、`NodeHeight`、`StepSpacing`
3. **`src/ElPlus.WinForms` 下所有 `El*Options` / `Config` / `Props` / `Settings` / `Model(s)` 类的公共成员**——WinForms 用 Options 对象承载逐实例配置（既定架构，见 `AGENTS.md`），成员落在 Options 上即视为已对齐。

规则变更必须同步修改脚本与本文档；脚本注释里也重复了一遍，避免文档漂移。

## 当前基线

- **`MISSING_TOTAL=0 CONTROLS=0`**（2026-12-26 复测 `tools/parity-audit.ps1 -Detail`；在提交 `9e99d51` 交付 WinForms 原生组件库并清零全部剩余 Element Plus 语义缺口后达成）。
- 历史基线：Round 19 修正统计口径后为 `MISSING_TOTAL=460 CONTROLS=58`（修正前 535 / 65 含嵌套辅助类与继承事件造成的假缺口；当时缺口最集中为 `ElTable` 56、`ElTree` 44、`ElUpload` 33、`ElTreeSelect` 26、`ElCascader` 20、`ElDatePicker` 19 等）。

## 已清零（Round 19 → 9e99d51 全量清零）

`ElMessage`、`ElRichText`、`ElSteps`、`ElRadioGroup`。

`ElRichText` 补齐：`IsReadOnly`（`ReadOnly` 别名）、`Placeholder`（空内容时显示占位标签）、`SelectionChanged`（转发 `RichTextBox.SelectionChanged`）、`SelectionStart` / `SelectionLength`、`InsertLink(text,url)`（写入主色下划线链接）、`InsertImage(url,alt)`（写入斜体占位标记）、`GetXaml` / `SetXaml`（复用 RTF 序列化，WinForms 无 XAML 文档模型）。

`ElSteps` 补齐：`Direction`（新增 `ElStepsDirection` 枚举，垂直布局单独自绘）、`FinishStatus` / `ProcessStatus`（覆盖默认推导，条目自身 `Status` 优先）、`Simple`（只画标题与箭头，高度 32 DIP）、`AlignCenter`（标题围绕圆圈居中）、`Space`（相邻步骤额外间距，`NaN` 为紧凑）。

## 行为级差异（成员名对齐之外）

> 成员缺口清零只覆盖「同名同义成员两侧都存在」，不保证**行为**一致。两套实现因 UI 框架机制不同存在一批行为级差异，分两类：
> **固有取舍**——框架机制使然，两侧实现路径不同、不追平；**待补缺口**——WinForms 侧能力确实欠缺，挂整改条目（当前为 P2-5）。
> 以下均为源码事实（2026-12-27 审计），改动相关实现时同步更新本表。

### 浮层（`OverlayManager` ↔ `ElWinOverlayManager`）

| 差异点 | WPF | WinForms | 定性 |
|---|---|---|---|
| 载体 | 挂目标窗口 `AdornerLayer`，不创建窗口（`OverlayLayer.cs`） | owned 无边框 `Form`（`WS_EX_NOACTIVATE \| WS_EX_TOOLWINDOW`，`DropdownForm.cs` 等） | 固有 |
| 跟随 | 订阅 `LayoutUpdated` / 滚动事件，随窗口移动、滚动、缩放自动重排 | 宿主 `Deactivate / LocationChanged / Resize` 即关闭（Message / Notification 例外，订阅宿主重排） | 固有 |
| 定位钳制 | 窗口视口内 clamp，不感知显示器 | `Screen.FromControl(...).WorkingArea` 屏幕工作区钳制 | 固有 |
| 模态 | 窗口内遮罩 + `FocusTrap`（Tab 循环、焦点回还） | `ShowDialog(owner)` 系统模态（无焦点陷阱） | 固有 |
| Dialog / Drawer 形态 | `ContentControl` 非模态浮层，可与窗口内容共存 | 静态门面（`ElDialog` / `ElDrawer`），仅模态 | 固有 |
| Message / Notification | 每窗口独立 `OverlayLayer` | 全局单实例堆叠 | 固有 |
| 开合动画 | `OpeningDuration / ClosingDuration` 淡入淡出（Dialog / Drawer 默认 `ElOverlayEnterDuration` 160ms） | 无（WinForms 无 Opacity 动画路径） | 固有 |

### 键盘导航（P2-5 主体）

> WPF 模板内是原生控件（`ListBox` / `Button` 等），方向键 / Enter / Space / Tab 由基类与焦点系统天然提供；WinForms 全自绘，键盘路径必须手写。因此下表两侧均写「自定义键处理」层面的对照，原生提供的部分不视为缺口。

| 控件 | WPF 自定义键处理 | WinForms 键处理 | 定性 |
|---|---|---|---|
| `ElSelect` | 列表 Enter / Space / Esc / Up / Down / Home / End | Up / Down / Enter / Space / Esc / Home / End / PageUp / PageDown / **Alt+Down 展开** | 已补（P2-5，2026-12-28） |
| `ElDatePicker` | 面板方向键 / PageUp / PageDown / Enter / Space / Home | 面板方向键 / PageUp / PageDown / Home / Enter / Space（`DatePanel` / `ElDatePicker` 已补） | 已补（P2-5，2026-12-28） |
| `ElTable` | 无自定义键处理 | Down / Up / Space / Home / End / PageUp / PageDown | 已补（P2-5，2026-12-28） |
| `ElTree` | 无 | Up / Down / Left / Right / Home / End / Space（完整） | 无缺口（WinForms 领先） |
| `ElSlider` | PageUp / PageDown | Up / Down / Left / Right / Home / End / PageUp / PageDown | 已补（P2-5，2026-12-28） |
| `ElRate` | Home / End | Left / Right / Up / Down / Home / End | 已补（P2-5，2026-12-28） |
| `ElCalendar` | Enter / Space | Up / Down / Left / Right / PageUp / PageDown / Enter / Space | 已补（2026-12-30，Enter / Space 确认当前选中并触发 `DateSelected`） |
| `ElTabs` / `ElMenu` / `ElCascader` / `ElPagination` / `ElAnchor` / `ElTour` / `ElCarousel` / `ElBacktop` | 无 | 均已实现（`ElCascader` 含字符定位、`ElCalendar` 含翻页） | 无缺口（WinForms 领先） |

### 虚拟化与绘制

| 控件 | WPF | WinForms | 定性 |
|---|---|---|---|
| `ElTable` | `ElTableRowsPanel`（`IScrollInfo` 行回收） | 自绘，按滚动偏移只画可见行 | 机制不同，效果等价（固有） |
| `ElTree` | `VirtualizingStackPanel`（Recycling） | 绘制只遍历视口可见行区间（含上下缓冲），可见节点序列未变时跳过 `VisibleNodes` 集合重建 | 已补（2026-12-31；大列表绘制不再逐行空转） |
| `ElTransfer` | 虚拟化列表 | 自绘裁剪视图区 + 可见行区间绘制 + 像素滚动偏移 + 滚动条，支持鼠标滚轮滚动并按边界 clamp；每帧只构建一次左右有序列表 | 已补（2026-12-30 滚动 / 2026-12-31 可见区间绘制与分配优化） |

### 可访问性

- WPF：11 个控件提供 `AutomationPeer`（`ElInput` IValueProvider、`ElDialog` IWindowProvider、`ElTable` IGrid/ISelectionProvider 等）+ `AutomationProperties.Name` 标注。
- WinForms：约 45 个控件设置 `AccessibleRole` / `AccessibleName`（含浮层 Form）；`ElSelect` / `ElTable` / `ElTree` / `ElDatePicker` 已覆写 `CreateAccessibilityInstance`，暴露选项 / 行 / 单元格 / 层级节点名称与选中、勾选、展开状态，并随状态变化触发 `AccessibilityNotifyClients`；其余控件仍以名称 / 角色可读为主，UIA Provider 模式定制成本高，暂不追平。

### 主题 / 令牌 / 本地化管线

| 差异点 | WPF | WinForms |
|---|---|---|
| 令牌来源 | 自带 XAML 管线（`Primitives.xaml` + `ElComponentTokens` + `ElPalette` 三级合成）；**不消费 Core 令牌**（调色板值与 Core 重复定义） | 直接消费 Core `ElTokenSnapshot`（`ElWinThemeManager` 持 `ElBuiltInThemes.Light` 起步） |
| 刷新机制 | `DynamicResource`，令牌变更由 WPF 资源系统自动刷新 | `ThemeChanged` 事件，`ElControlBase` 订阅后重绘 |
| 控件级主题作用域 | 无 | `ElWinConfigScope` 支持 |
| 局部语言作用域 | `ElConfigScope.Locale` 有 | 无 |
| 运行时切换语言 | 文案 getter 读值 / 模板重建时生效 | `ElWinLocale.Changed` 事件自动重绘 |

两套主题管线**数据同源不同步**（WPF 未接 Core 令牌）是已登记的架构债，若统一须以破坏性变更登记。

### 高 DPI / 文本渲染 / 拖放 / 右键

- 高 DPI：WinForms 以 `DeviceDpi / 96` 显式缩放（库内约 892 处），`HighDpiMode` 由宿主决定（Demo 用 `PerMonitorV2`）；`ElControlBase.OnDpiChangedAfterParent` 会刷新基础字体、重算令牌尺寸并重绘，`ElRichText` / `ElMarkdown` 字体缓存键包含字体族与 DPI，`LoadingOverlay` 在 DPI 变化时释放缓存字体；跨屏/高 DPI 手工验证清单见 `src/ElPlus.WinForms.Demo/README.md` 与 `src/ElPlus.Demo/README.md`。WPF 由布局系统自动缩放，仅 `ElTable` 一处显式 `GetDpi`；两侧 RTL 均列为后续排期（`docs/BACKLOG.md` §8）。
- 文本渲染：WinForms 走 GDI `TextRenderer`（`ElPainter`），字体绘制时 `CreateFont`（编辑器 `TextBox` 走 `ElTrackedFont` 缓存）；WPF 用字体令牌。
- 拖放：两侧均不使用 `DoDragDrop`，上传 / 树节点 / 表格列行拖动全部鼠标捕获手写。
- 右键菜单：两侧均不创建系统菜单（WPF `ContextMenuOpening` 事件 / WinForms `MouseButtons.Right`），统一走各自浮层出口。

### 控件面差异（非重叠部分）

- WPF 独有：`ElTableV2 / ElTreeV2 / ElSelectV2`、`ElScrollbar`、`ElLayout`、`ElSegmentedItem`、`ElSkeletonItem`、`ElTableRow` / `ElTableRowsPanel`、`ElCheckboxButton` / `ElRadioButton`，以及 `Native/`（`ElWindow` / `ElWindowService` / `ElSystemMessage` / `ElSystemNotification`）。（`ElIcon` 已在 2026-12-31 补齐 WinForms 原生矢量图标实现）
- WinForms 独有：`ElChart` / `ElPieChart` / `ElRadarChart` / `ElIndustrial`（图表与工业小件）、`ElChat` / `ElMsgList`、`ElDateTimePicker`。

## 补齐原则

- 只补 **Element Plus 真实语义**（属性 / 事件 / 公开方法）；WPF 侧的 WPF 机制泄漏物不补。
- 补齐项必须有测试（`tests/ElPlus.WinForms.Tests/`）与 Demo（`src/ElPlus.WinForms.Demo/`）。
- 同名同义属性直接对齐；WinForms 已有等价成员时用别名（如 `DisplayText`）而非改语义。
- 行为级差异按上表定性处理：**固有取舍**登记不追平；**待补缺口**列入整改后逐项闭环，闭环后把表格状态从「待补」改为「已补」。P2-5 键盘导航与 `ElTransfer` 滚动已于 2026-12-30 全部闭环。
