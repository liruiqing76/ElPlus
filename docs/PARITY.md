# ElPlus ↔ Element Plus 对齐缺口清单（PARITY）

> 用途：逐组件跟踪「核心能力已交付、但相对 Element Plus 仍缺失」的能力，作为补充开发的执行清单。
> 与 `docs/COMPARISON.md` 的区别：COMPARISON 说明「已交付的映射与取舍」，本文件只记录**尚未实现或尚未暴露的 API / 行为**。
> 状态：⬜ 未开始 ｜ 🟡 进行中 ｜ ✅ 已补齐 ｜ ➖ 明确不做（需在 COMPARISON §4 登记理由）。

## 0. 说明

- 本清单按里程碑顺序（M0 → M5）排列；M0 为地基（令牌 / 主题 / 浮层 / 图标 / 规范），无控件级缺口。
- 2026-12-23：M1–M5 可实现的 API / 行为缺口已全部补齐；平台不适用项与近似实现保留说明。
- 每个批次补齐后同步：控件 API + XAML 模板 + 测试 + `docs/COMPARISON.md` 差异条目。

## 1. M1 基础展示

| # | 组件 | 缺口 | 优先级 | 状态 |
|---|---|---|---|---|
| M1-01 | `ElButton` | `Text`、`Color`、`AutoInsertSpace`、`Tag` | P1 | ✅ `Text` / `AutoInsertSpace`；`Color` 与令牌体系冲突、`Tag` 在 WPF 控件类型固定，不适用 |
| M1-02 | `ElLink` | `Target` 导航目标 | P1 | ✅ |
| M1-03 | `ElTag` | `DisableTransitions`、自定义颜色 | P2 | ➖ WPF 无 CSS transition；自定义颜色与令牌唯一外观冲突 |
| M1-04 | `ElBadge` | `Offset` 偏移 | P1 | ✅ |
| M1-05 | `ElAvatar` | 图片 `Fit`、`Alt`、`SrcSet`、加载失败兜底 | P1 | ✅ `Fit` / `Alt`；`SrcSet` 由 `ImageSource` 承担 |
| M1-06 | `ElCard` | `BodyStyle` / `BodyClass` 等价能力 | P2 | ➖ WPF 无 CSS 类，主体内边距用继承的 `Padding` |
| M1-07 | `ElAlert` | `CloseText`、自定义图标 | P1 | ✅ |
| M1-08 | `ElEmpty` | `ImageSize` / `ImageStyle` | P2 | ✅ `ImageSize` / `ImageStretch` |
| M1-09 | `ElResult` | 自定义图标（非枚举） | P2 | ✅ `CustomIcon` |
| M1-10 | `ElProgress` | `Indeterminate`、`Striped`、`Format`、`Duration` | P1 | ✅ `Indeterminate` / `Striped` / `StripedFlow` / `Duration` / `Format` 均已实现 |
| M1-11 | `ElSkeleton` | `Throttle` | P2 | ➖ WPF 无 CSS 过渡节流 |
| M1-12 | `ElSegmented` | `Options` 对象映射、禁用选项映射 | P2 | ✅ `Options` + `DisabledMemberPath` |
| M1-13 | `ElDivider` | `BorderStyle`（Solid / Dashed / Dotted） | P2 | ✅ |
| M1-14 | `ElSpace` | `Fill`、自定义 `Spacer` | P2 | ➖ WPF 用 `Grid` / `Alignment` 表达 |

## 2. M2 表单与输入

| # | 组件 | 缺口 | 优先级 | 状态 |
|---|---|---|---|---|
| M2-01 | `ElForm` | `Inline`、`LabelSuffix`、`HideRequiredAsterisk`、`RequireAsteriskPosition`、`StatusIcon`、`ValidateOnRuleChange`、`ScrollToError`、`Disabled`、FormItem `InlineMessage` | P0 | ✅（`Disabled` 由 WPF `IsEnabled` 继承承担） |
| M2-02 | `ElInput` | `MinLength`、`Rows`、`Autosize`、`Resize`、`Formatter`、`Parser`、`InputStyle`/`InputClass` | P0 | ✅（`Resize` / `InputStyle` / `InputClass` 以 WPF 等价属性处理） |
| M2-03 | `ElInputNumber` | `Controls`、`ValueOnClear`、`Formatter`、`Parser` | P1 | ✅ |
| M2-04 | `ElSelect` | `MultipleLimit`、`CollapseTags`、`AllowCreate`、`DefaultFirstOption`、`ReserveKeyword`、`FilterMethod`、`ValueKey`、`Loading`/`LoadingText`、`NoMatchText`、`FitInputWidth`、`TagType`、`Teleported`/`Persistent`、`AutomaticDropdown` | P0 | ✅（`Teleported` 仅保留 API，WPF 统一走 OverlayManager） |
| M2-05 | `ElSwitch` | `ActiveValue`/`InactiveValue`、`InlinePrompt`、`Loading`、`BeforeChange`、`Width` | P1 | ✅ |
| M2-06 | `ElRadio` / `ElCheckbox` | `Border`、Checkbox `TrueValue`/`FalseValue`；Group `Min`/`Max`、`Direction` | P1 | ✅ |
| M2-07 | `ElSlider` | `Range`、`Vertical`、`Marks`、`ShowStops`、`Tooltip`/`FormatTooltip`、`StepStrictly`、`ShowInput` | P1 | ✅（Tooltip 为模板内联浮层） |
| M2-08 | `ElRate` | `Clearable`、`ShowText`、`Texts`、`ScoreTemplate`、自定义图标与颜色 | P2 | ✅（颜色仍走令牌） |

## 3. M3 浮层与反馈

| # | 组件 | 缺口 | 优先级 | 状态 |
|---|---|---|---|---|
| M3-01 | `ElTooltip` | `Effect`、`Offset`、`Enterable`、`RawContent`、`TriggerKeys` | P1 | ✅ |
| M3-02 | `ElPopover` | `Width`、`Effect`、`ShowAfter`/`HideAfter`、`Offset`、`Enterable` | P1 | ✅ |
| M3-03 | `ElDropdown` | `SplitButton`、`HideOnClick`、`MaxHeight`、`Size`/`Type`、`ShowTimeout`/`HideTimeout`、Popper 偏移与类名 | P1 | ✅ |
| M3-04 | `ElDialog` | `Top`、`AlignCenter`、`DestroyOnClose`、`OpenDelay`/`CloseDelay`、`LockScroll`、`ModalClass`、`Header/Body/FooterClass`、`Overflow` | P0 | ✅ |
| M3-05 | `ElDrawer` | `WithHeader`、`DestroyOnClose`、`AppendToBody`、`LockScroll`、`OpenDelay`/`CloseDelay`、`Resizable`、`Footer` 与类名 | P0 | ✅ |
| M3-06 | `ElMessageBox` | 输入类型（password/textarea）、`InputPattern`、`InputValidator`、`InputErrorMessage`、`DistinguishCancelAndClose`、`Draggable`、`Center`/`AlignCenter`、`BeforeClose`/`Callback`、自定义类名与样式 | P1 | ✅ |
| M3-07 | `ElMessage` | `Grouping`、`Offset`、`Plain`、自定义图标、`OnClose` | P1 | ✅ |
| M3-08 | `ElNotification` | `Offset`、`OnClose`、自定义图标 | P1 | ✅ |
| M3-09 | `ElLoading` | `Background`、`CustomClass`、自定义 spinner、滚动锁定 | P2 | ✅ |

## 4. M4 复杂录入

| # | 组件 | 缺口 | 优先级 | 状态 |
|---|---|---|---|---|
| M4-01 | `ElDatePicker` | `Dates`、`Week`、`MonthRange`、`Years`、`DefaultTime`、`UnlinkPanels`、范围分隔符、自定义单元格模板 | P0 | ✅ |
| M4-02 | `ElTimePicker` | 范围时间 `IsRange`、`ArrowControl`、禁用时段、`ValueFormat`、`Start/EndPlaceholder` | P0 | ✅ |
| M4-03 | `ElTimeSelect` | `MinTime`、`MaxTime` | P0 | ✅ |
| M4-04 | `ElCalendar` | 年 / 十年视图、自定义日期单元格模板、`Range` | P1 | ✅ |
| M4-05 | `ElCascader` | `Props` 映射、`CheckStrictly`、`ShowAllLevels=false`、`CollapseTags`、`BeforeFilter`、`FilterMethod`、`Debounce`、`ExpandTrigger`、`Teleported` | P0 | ✅ |
| M4-06 | `ElTreeSelect` | 复选勾选（`ShowCheckbox`）、`CheckStrictly`、`Accordion`、`ExpandOnClickNode`、`Props` 映射、`MultipleLimit`、`CollapseTags`、远程搜索、`AllowCreate`、`FilterNodeMethod` | P0 | ✅ |
| M4-07 | `ElAutoComplete` | `Debounce`、`Placement`、`ValueKey`、`HighlightFirstItem`、`SelectWhenUnmatched`、`FitInputWidth`、自定义建议模板 | P1 | ✅ |
| M4-08 | `ElUpload` | `BeforeUpload`、`BeforeRemove`、`Headers`、`Data`、`WithCredentials`、`Name`、`ListType`、受控 `FileList`、`OnPreview`/`OnRemove`/`OnChange` 事件 | P0 | ✅ |
| M4-09 | `ElTransfer` | `FilterPlaceholder`、`FilterMethod`、`ButtonTexts`、`Format`、`To` 排序、自定义条目模板、`Size` | P1 | ✅ |
| M4-10 | `ElColorPicker` | `ColorFormat`（hex/rgb/hsl）、HSV 拾色面板 / 渐变 / 吸管、`Teleported`、`PopperClass` | P1 | ✅ |

## 5. M5 数据展示与导航

| # | 组件 | 缺口 | 优先级 | 状态 |
|---|---|---|---|---|
| M5-01 | `ElTable` | 自定义排序 `SortMethod`/`SortBy`、筛选、`SpanMethod`、树形数据（`TreeProps`/`RowKey`）、展开行、`RowClassName`/`CellClassName`/`RowStyle`/`HeaderCellStyle`、汇总行 `ShowSummary`/`SummaryMethod`、`Resizable`、`ShowOverflowTooltip`、`HeaderAlign`、列显隐、`Selectable`/`ReserveSelection`、`Border`、`MaxHeight` | P0 | ✅（含表头筛选弹层、多级表头、列 / 行拖拽、空态 / 追加内容与当前行高亮） |
| M5-02 | `ElPagination` | `Background`、`PrevText`/`NextText`、`Teleported`/`PopperClass` | P1 | ✅ |
| M5-03 | `ElDescriptions` | `Title`、`Extra`、`Colon`、`LabelAlign`/`Align`、类名、自定义 label 模板 | P1 | ✅ |
| M5-04 | `ElTimeline` | `Reverse`、`Center`、`HideTimestamp`、自定义节点/图标模板 | P1 | ✅ |
| M5-05 | `ElStatistic` | `Formatter` 委托、`ValueStyle`、前缀/后缀模板化 | P1 | ✅ |
| M5-06 | `ElCollapse` | `ExpandIconPosition`、`BeforeCollapse`、自定义 header/icon 模板 | P1 | ✅ |
| M5-07 | `ElImage` | 多图 `PreviewSourceList`、`InitialIndex`、`Infinite`、缩放比例、`HideOnClickModal`、`Lazy`、placeholder/error 模板 | P1 | ✅ |
| M5-08 | `ElTabs` | `Closable`、`Editable`/`Addable`、`Stretch`、`BeforeLeave`、`Lazy`、`TabChange`/`TabClick`/`TabRemove`/`TabAdd` 事件、label/icon 模板 | P0 | ✅ |
| M5-09 | `ElBreadcrumb` | `SeparatorIcon`、自定义分隔符模板 | P2 | ✅ |
| M5-10 | `ElSteps` | `Simple`、`AlignCenter`、`Space`、自定义各状态图标与标题模板 | P1 | ✅ |
| M5-11 | `ElMenu` | 统一 `DefaultOpeneds` 入口、`Ellipsis`、`CloseOnClickOutside`、`PopperOffset`、`CollapseTransition`、路由集成、条目自定义模板 | P1 | ✅（`Ellipsis` 为近似测量隐藏，`CollapseTransition` 无动画） |
| M5-12 | `ElTree` | `DefaultCheckedKeys`、`DefaultExpandedKeys`、`CurrentNodeKey`、`Props`/`NodeKey` 映射、`ExpandOnClickNode`、`CheckOnClickNode`、`Accordion`、`HighlightCurrent`、`Indent`、`EmptyText`、`FilterNodeMethod`、节点拖拽排序 | P0 | ✅（含 `Draggable`、`AllowDrag`、`AllowNodeDrop`、`MoveNode` 与拖拽事件） |
| M5-13 | `ElBacktop` / `ElAffix` | `Right`/`Bottom` 定位、自定义图标模板；`ZIndex`、非顶部固钉位置 | P2 | ✅ |
| M5-14 | `ElCarousel` | `Trigger=click`、`Direction`、`Type=card`/`CardScale`、`PauseOnHover`、`InitialIndex`、`Height`、自定义指示器/箭头 | P1 | ✅（`Type=card` 为简化层叠） |

## 6. 批次执行记录

| 日期 | 批次 | 内容 | 结果 |
|---|---|---|---|
| 2026-12-23 | 文档 | 生成对齐缺口清单（M1–M5） | 完成 |
| 2026-12-23 | M1 第一批 | `ElLink.Target`、`ElBadge.Offset`、`ElAvatar.Fit/Alt`、`ElEmpty.ImageSize` | 完成 |
| 2026-12-23 | M1 第二批 | `ElProgress.Format`、`ElDivider.BorderStyle`、`ElAlert.CloseText` | 完成 |
| 2026-12-23 | M1 第三批 | `ElButton.Text/AutoInsertSpace`、`ElAlert.Icon`、`ElResult.CustomIcon`、`ElEmpty.ImageStretch`、`ElSegmented.Options/DisabledMemberPath`、`ElProgress.Indeterminate/Striped` | M1 关闭 |
| 2026-12-23 | M2 第一批 | `ElForm.LabelSuffix/HideRequiredAsterisk`、`ElInput` 多项、`ElInputNumber.Controls/ValueOnClear`、`ElRate.Clearable` | 完成 |
| 2026-12-23 | M2–M5 全量 | 四个里程碑剩余可实现的 API / 行为一次性补齐；新增 `M2ParityTests` / `M3ParityTests` / `M4ParityTests` / `M5ParityTests` | 构建 0 错 0 警告；全量 802 条测试通过 |
| 2026-12-24 | 对齐修复 | 完成 H-01～H-10、M-01～M-23、L-01～L-07、M-24～M-50 与收尾项 M-51～M-53（树拖拽、进度条条纹流动、输入框自动化）；补齐测试与文档 | 构建 0 错 0 警告；全量 883 条测试通过 |
| 2026-12-24 | M6 交付 | 完成 ElConfigScope、ElLocale（zh-CN / en-US）、ElThemeSerializer、示例主题 Ocean / Violet、NuGet 打包、主要控件 AutomationPeer、性能基准、THEMING / MIGRATION / PERFORMANCE 文档与 AdminPage 样例 | 构建 0 错 0 警告；全量 896 条测试通过；截图基线 106 张 |
