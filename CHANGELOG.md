# 更新日志（CHANGELOG）

> 格式参照 Keep a Changelog；版本号与 `docs/ROADMAP.md` 的里程碑对应（M0 → v0.1，M1 → v0.2 …）。
> 每个里程碑关闭时追加一节：新增 / 变更（含破坏性变更）/ 修复 / 已知取舍。

## [v1.0] · M6 交付与稳定化（2026-12-24）

### 新增

- **i18n**：`ElLocale`（内置 `ZhCN` / `EnUS`，支持 `With(...)` 自定义文案与 `FromName`）；`ElConfig.DefaultLocale`；
  覆盖选择器 / 树 / 级联 / 表格空态与加载、分页总数与跳转、日期面板（星期 / 今天 / 确定 / 时间 / 周）、
  时间面板（此刻 / 确定）、日历标题与今天、上传拖拽 / 点击 / 预览 / 错误、消息框按钮与校验提示、
  表格筛选按钮、标签页新增标题、取色器按钮、输入框最小长度提示等内置文案；显式设置属性始终优先。
- **配置作用域**：`ElConfigScope` 继承式附加属性 `Locale`（局部语言）与 `Theme`（局部主题令牌，写入元素资源字典，清除即恢复）；
  尺寸继续使用 `ElSizeScope.Size`。
- **主题交付**：`ElThemeSerializer`（`Serialize / Deserialize / Save / Load`，JSON 支持颜色 / 分模式颜色 / 标量与组件令牌 /
  `Thickness` / `CornerRadius` / `FontFamily` / `Color` / `DropShadowEffect` / 样式字典，非法输入抛 `FormatException`）；
  新增内置示例主题 `Ocean`、`Violet`（内置共 7 套）；新增 `docs/THEMING.md`。
- **NuGet 交付**：`ElPlus.csproj` 增加 `Version=1.0.0`、包元数据、README / LICENSE 打包、符号包 `.snupkg`；
  根目录新增 `README.md`、`LICENSE`（MIT）。
- **可访问性**：新增 `ElSelectAutomationPeer`、`ElDatePickerAutomationPeer`、`ElTreeSelectAutomationPeer`、
  `ElCascaderAutomationPeer`、`ElMenuAutomationPeer`、`ElDialogAutomationPeer`（`IWindowProvider`）、
  `ElTableAutomationPeer`、`ElTabsAutomationPeer`、`ElTreeAutomationPeer`、`ElPaginationAutomationPeer`；
  选择 / 日期类暴露 `IExpandCollapseProvider` + `IValueProvider`。
- **性能与基准**：`PerformanceTests` 固化主题切换（≤100ms 预算、模板不重建）、主题解析、10k×10 表格与 5k 节点树虚拟化基准；
  新增 `docs/PERFORMANCE.md`。
- **文档与样例**：新增 `docs/BACKLOG.md`（未交付清单唯一入口：未实现组件、能力缺口、i18n / 可访问性 / 工程待办、已实现防误判清单）；新增 `docs/MIGRATION.md`（0.x→1.0）、`docs/THEMING.md`、`docs/PERFORMANCE.md`；
  Demo 新增后台管理样例页 `AdminPage`（登录表单、员工表格、筛选分页、弹窗新增、删除确认、主题与语言切换），
  截图基线新增 103–106（admin 明暗、Ocean、Violet）。

### 变更（破坏性）

- `ElMessageBoxOptions.ConfirmButtonText` / `CancelButtonText` / `InputErrorMessage` 默认值改为 `null`（使用当前语言包文案）；
  中文语言下行为不变，显式赋值仍优先。已登记到 `docs/STANDARDS.md` 与 `docs/MIGRATION.md`。

### 验证

- `dotnet build ElPlus.sln`：0 错误 0 警告；`dotnet test`：896 条全部通过；`dotnet pack` 生成 `ElPlus.1.0.0.nupkg` + `.snupkg`；
  Demo 截图基线 106 张生成成功。

## [未发布] · 对齐修复（2026-12-24）

### 新增

- **ElTree 拖拽**：`Draggable` / `AllowDrag` / `AllowNodeDrop` / `MoveNode`，以及 `NodeDragStart / NodeDragEnter / NodeDragOver / NodeDragLeave / NodeDrop / NodeDragEnd` 事件；支持 Before / Inner / After 三种放置位置。
- **ElProgress 条纹流动**：`StripedFlow` / `Duration`，新增令牌 `ElProgressStripeDuration` / `ElProgressStripeSize`。
- **ElInput 自动化**：新增 `ElInputAutomationPeer`，向辅助技术暴露编辑框类型与 `IValueProvider`。
- **其余对齐项**：H-01～H-10、M-01～M-50、L-01～L-07 涉及的浮层、表单、日期、表格、树、导航等行为修复与测试。

### 已知取舍

- `ElCarousel` 过渡动画与 `ElAffix` 非顶部固定仍按原取舍保留。
- 上述对齐修复已并入 v1.0 交付；M6 的 i18n、主题序列化、NuGet、文档与可访问性见 v1.0 一节。

## [v0.7] · M5 导航与其它（2026-12-23）

### 新增

- **导航控件**：
  - `ElTabs`：`Items`（`ElTabPane`：`Name / Header / Content / IsDisabled`）、`SelectedName`（双向）、`Type`（Default / Card）、`TabPosition`（Top / Right / Bottom / Left）、`Size`；只读 `ItemHeight` / `ItemPadding` / `SelectedPane`；`SelectPane`。
  - `ElBreadcrumb` + `ElBreadcrumbItem`：`Separator`（默认 `/`）、`To`、`ItemClick`（通过 `MouseUp` 冒泡处理点击）。
  - `ElSteps` + `ElStep`：`Active` / `Direction` / `FinishStatus` / `ProcessStatus`，自动同步条目的 `Index / Number / IsFirst / IsLast / Status`；水平 / 垂直双模板。
  - `ElMenu`（`ElMenuItem` / `ElSubMenu`）：`Mode`（Vertical / Horizontal）、`Collapse`、`SelectedName`（双向）、`UniqueOpened`、`Size`；只读 `ItemHeight` / `ItemPadding`；`SelectItem` / `FindItem` / `ToggleSubMenu`；子菜单经 `OverlayManager` 弹出。
  - `ElTree`：`Nodes` / `VisibleNodes`、`Checkable` / `CheckStrictly`（级联与半选）、`DefaultExpandAll`、`Filterable` / `FilterText`、`SelectedValue`（双向）、`NodeTemplate`、`Size`、`LoadChildren`；只读 `SelectedNode` / `CheckedValues` / `NodeHeight`；`SelectNode` / `ExpandNodeAsync` / `ToggleCheck`；列表使用 `VirtualizingStackPanel`（回收）虚拟化。
  - `ElBacktop`（`VisibilityHeight` / `Target` / `ScrollToTop`）、`ElAffix`（`Offset` / `Target`）、`ElCarousel` + `ElCarouselItem`（`ActiveIndex` 双向、`Interval` / `Autoplay` / `Loop` / `IndicatorPosition` / `Arrow`；`Next` / `Prev` / `GoTo`）。
- **模型**：`Models/ElNavigationModels.cs`（`ElTabsType` / `ElTabsPosition` / `ElTabPane` / `ElBreadcrumbItem` / `ElStepStatus` / `ElStepsDirection` / `ElStep` / `ElMenuMode` / `ElMenuItem` / `ElSubMenu` / `ElCarouselItem`）。
- **令牌**：`ElComponentTokens` 新增 Tabs / Breadcrumb / Steps / Menu / Tree / Backtop / Affix / Carousel 组件令牌，尺寸类三档成组。
- **Demo**：新增「导航」`NavigationPage`（面包屑、标签页、步骤条、菜单、轮播、固钉与回到顶部）与「树」`TreePage`（勾选半选 / 过滤 / 懒加载 / 严格模式 / 三档尺寸）；`ScreenshotRunner` 新增 5 步（98–102）。
- **测试**：`ElTreeTests`、`ElNavigationTests`、`M5BehaviorTests` 等覆盖树勾选半选 / 懒加载 / 过滤、标签页禁用、步骤状态、菜单手风琴、轮播循环边界、分页夹取等。

### 变更（破坏性）

- 无破坏性公共 API 变更；全部为新增控件、模型与令牌。

### 已知取舍

- `ElTree` 节点过滤为本地 Label 包含匹配并保留祖先链；拖拽排序已在未发布版本补齐。
- `ElCarousel` 以固定间隔自动播放，不做过渡动画；`ElAffix` 仅支持相对目标滚动容器顶部偏移。
- `ElMenu` 折叠态弹出子菜单经 `OverlayManager`，不使用 `ContextMenu`。

## [v0.6] · M5 数据展示（2026-12-23）

### 新增

- **表格引擎与控件**：
  - `Models/ElTableColumn`（`Header` / `BindingPath` / `Width` / `MinWidth` / `MaxWidth` / `Alignment` / `Sortable` / `Fixed`（`ElTableColumnFixed`：None / Left / Right）/ `SortOrder`（`ElTableSortOrder`）/ `CellTemplate` / `HeaderTemplate` / `Changed` 事件 / `EffectiveHeader`）与 `Models/ElTableRowEventArgs`（含 `ElTableSortEventArgs`）。
  - `Base/ElTableLayout` 纯函数：列宽计算（显式宽度只受 `MaxWidth` 夹取、自适应列均分并受 `MinWidth` / `MaxWidth`）、固定列偏移、`GetCellValue`、`CompareRows`。
  - `ElTable`：`ItemsSource` / `ShowSelection` / `AutoSort` / `IsLoading` / `EmptyText` / `Stripe` / `SelectedItems`（双向）/ `Size` / 只读 `SortColumn` / `SortOrder`；`SortChanged` / `SelectionChanged` / `RowClick`；`SelectAll` / `ClearSelection` / `SetRowSelected`；内置虚拟化面板 `ElTableRowsPanel`（`IScrollInfo`、行容器池回收、像素级横纵滚动）与三层行容器 `ElTableRow`（主层 + 左右固定层，横向滚动固定列不错位）。
- **数据展示控件**：`ElPagination`（`Total` / `PageSize` / `CurrentPage` 双向 / `PagerCount` / `Layout` 组合 total / sizes / prev / pager / next / jumper / `HideOnSinglePage` / `Disabled` / `PageSizes` / `Size`；只读 `PageCount` / `PagerItems`；`CurrentChanged` / `PageSizeChanged`；`GoTo` / `Next` / `Prev`；静态 `BuildPagerItems`）、`ElDescriptions` + `ElDescriptionsItem`（`Column` / `Direction` / `Border` / `Size` / `Span`，内部 `ElDescriptionsPanel` 自动分行与跨列）、`ElTimeline` + `ElTimelineItem`（`Type` / `Hollow` / `Timestamp` / `Content`，自动维护 `IsLast`）、`ElStatistic`（`Title` / `Value` / `Precision` / `Prefix` / `Suffix` / `Format` 与静态 `FormatValue`）、`ElCollapse` + `ElCollapseItem`（`Accordion` / `ExpandedNames` / `ExpandedChanged` / `ToggleItem` / `Expand` / `Collapse`）、`ElImage`（`Source` / `PreviewSource` / `Previewable` / `Fit` / `Alt` / `ErrorText` / `HasError`，点击经 `OverlayManager` 居中预览）。
- **模型**：`Models/ElPagerItem.cs`、`Models/ElCollapseItem.cs`、`Models/ElDescriptionsItem.cs`、`Models/ElTimelineItem.cs`、`Models/ElTableColumn.cs`、`Models/ElTableRowEventArgs.cs`。
- **令牌**：`ElComponentTokens` 新增 Table / TableRow / Pagination / Descriptions / Timeline / Statistic / Collapse / Image 组件令牌，尺寸类三档成组。
- **Demo**：新增「表格」`TablePage`（500 行 × 10 列虚拟化表格、固定列、选择与排序、分页、描述列表、统计数值、时间线、折叠面板、图片预览）；`ScreenshotRunner` 新增 3 步（95–97）。
- **测试**：`ElTableLayoutTests`（列宽 / 固定列偏移 / 比较）、`ElTableTests`（1 万行虚拟化回收、固定列平移、选择、本地 / 受控排序、表头点击、空态 / 加载、模板、Size、主题切换）、`ElPaginationTests`、`ElDataDisplayTests`、`M5BehaviorTests`；新增守卫：控件 C# 不得拼颜色、Table / Tree 默认样式不得关闭虚拟化。

### 变更（破坏性）

- 无破坏性公共 API 变更；全部为新增控件、模型与令牌。

### 已知取舍

- `ElTable` 列定义通过 `Columns` 集合声明，不提供嵌套 `<el-table-column>` 插槽式子项；单元格模板用 `CellTemplate`。
- 固定列采用「每行独立固定层 + 主层仅渲染非固定列并平移」方案，避免重复渲染与遮挡；固定列阴影由令牌控制。
- `ElImage` 预览仅支持单图居中查看，不含缩放 / 旋转 / 多图切换工具栏。

## [v0.5] · M4 复杂录入（2026-12-23）

### 新增

- **前置基础设施**：
  - `ElClock`（`Now` / `Today` / `SetProvider`）：可注入时钟，日期 / 时间控件统一读取；守卫测试禁止其它源码直接访问 `DateTime.Now / Today / UtcNow`。
  - `ElDateEngine` / `ElDatePanel`：自研日期面板状态机（月 / 年 / 十年视图、范围选择、禁用日期、快捷选项、反向范围自动规范化），基于 `DateTime`，不依赖 WPF 原生 `Calendar`；`ElTimeEngine` 负责时间格式化与解析。
  - `ElTreeData`：`ElTreeNode` 扁平化 / 过滤（保留祖先链）/ 查找路径 / 懒加载 `ExpandAsync`，供 `ElTreeSelect` 与 M5 `ElTree` 共享；`ElCascaderOption` 提供同风格级联选项模型。
  - `ElDropDown`（`Overlay/` 内部助手）：统一封装 `OverlayManager` 下拉表面、虚拟化 `ListBox`（`VirtualizingStackPanel` + 回收）与翻转 / 匹配宽度选项，被时间 / 日期 / 级联 / 树选 / 自动补全 / 颜色控件复用。
- **10 个控件类**：
  - 日期与时间：`ElDatePicker`（`Date / DateTime / DateRange / DateTimeRange / Month / Year`、`Value` + `EndValue`、`DisabledDate`、`Shortcuts`、`FirstDayOfWeek`、`Editable` 手工输入、键盘方向键 / PageUp / PageDown / Enter、范围反向规范化）、`ElTimePicker`（可编辑手工输入 + 三列虚拟化面板 + 此刻 / 确定）、`ElTimeSelect`（`Start / End / Step / Format` 生成虚拟化选项）、`ElCalendar`（月视图、禁用日期、键盘导航、`DateSelected`）。
  - 复杂选择：`ElCascader`（单选 / 多选、多级列、懒加载 `LazyLoad`、`Filterable` 全路径搜索）、`ElTreeSelect`（`ElTreeNode` 树、`DefaultExpandAll`、过滤、多选、懒加载 `LoadChildren`、展开 / 折叠键盘操作）、`ElAutoComplete`（静态 `Suggestions` / 异步 `FetchSuggestions`、`DisplayMemberPath`、防乱序版本号、键盘选择）。
  - 数据录入：`ElUpload`（抽象 `IUploadTransport`、`ElUploadFile` 状态 / 进度 / 错误、点击与拖拽、自动 / 手动 `SubmitAsync`、`Abort` 取消、`MaxSize` / `Limit` / `Accept` 校验、`FilesChanged / UploadSuccess / UploadError / ProgressChanged / Exceed / FileRejected` 事件）、`ElTransfer`（`ItemsSource` + `DisplayMemberPath` / `ValueMemberPath`、受控 `TargetValues`、左右移动 / 全选移动、过滤、禁用项不移动、`Change` 事件）、`ElColorPicker`（预设色板 `Predefine`、HEX 输入、`ShowAlpha` 透明度、`Clearable`、`ElColorUtil` 规范化 `#RGB / #RRGGBB / #AARRGGBB`）。
  - 表单集成：`ElDatePicker` / `ElTimePicker` / `ElTimeSelect` / `ElCalendar` / `ElCascader` / `ElTreeSelect` / `ElAutoComplete` / `ElColorPicker` 实现 `IElFormControl`，模板绑定 `ElValidate.State` 校验态。
- **令牌**：`ElComponentTokens` 新增 M4 全部组件令牌（DatePicker / TimePicker / TimeSelect / Calendar / Cascader / TreeSelect / AutoComplete / Upload / Transfer / ColorPicker），尺寸类三档成组。
- **Demo**：新增「日期与时间」`DateTimePage` 与「级联 / 树选 / 上传」`AdvancedPage`（Upload 使用内存传输器 `MemoryUploadTransport`），导航与页脚切到 M4，`ScreenshotRunner` 新增 15 步（80–94）。
- **文档**：`docs/COMPARISON.md` 补充 §3.8 M4 对照与差异（#31–#40）；`docs/STANDARDS.md` 登记 M4 变更；`docs/ROADMAP.md` 关闭 M4。
- **测试**：604 条全绿（M3 基线 459 → 净增 145），新增 `ElDateEngineTests` / `ElDatePanelTests` / `ElTreeDataTests` / `ElCalendarTests` / `ElTimeSelectTests` / `ElTimePickerTests` / `ElDatePickerTests` / `ElCascaderTests` / `ElTreeSelectTests` / `ElAutoCompleteTests` / `ElUploadTests` / `ElTransferTests` / `ElColorPickerTests`（`[Collection("M4")]` 串行隔离 `ElClock` 注入），覆盖闰年 / 跨月跨年 / 范围反向 / 禁用日期 / 键盘与手工输入兜底 / 懒加载 / 取消上传 / 过滤等；新增守卫：日期控件不得直接读取系统时钟、下拉控件必须走 `OverlayManager`（或 `ElDropDown.Show`）。
- **截图基线**：94 张（步骤 01–94，新增 15 张：日期页浅色 / 深色 / 紧凑、5 张下拉打开态、高级录入页浅色 / 深色 / 紧凑、4 张下拉打开态）。

### 变更（破坏性）

- 无破坏性公共 API 变更；全部为新增控件、模型与令牌。
- 守卫测试调整：`ElColorPicker*` 组件令牌 / 样式键以 `ElColor` 开头，不属于语义色令牌前缀，守卫改用 `IsSemanticColorTokenKey` 判定；`DropdownControls_ShouldUseOverlayManager` 允许通过内部助手 `ElDropDown.Show` 间接使用 `OverlayManager`；表单输入控件模板绑定 `ElValidate.State` 的名单扩展到 M4 的 6 个输入类。

### 修复

- 无（本里程碑为纯新增）。

### 已知取舍

- 日期时间统一按本地时间处理，不做时区转换；「今天 / 此刻」由 `ElClock` 提供，测试与截图可注入固定时间。
- `ElDatePicker` 不提供多日期选择（`dates`）与周选择（`week`）；`ElCalendar` 仅月视图。
- `ElTimePicker` / `ElTimeSelect` 的 `Value` 使用 `TimeSpan?` 而非 `DateTime`，避免无关日期部分干扰。
- `ElCascader` / `ElTreeSelect` 的搜索为本地过滤（`ElCascader` 按全路径匹配），未提供远程搜索；`ElTreeSelect` 不含复选框级联勾选。
- `ElUpload` 仅定义 `IUploadTransport` 抽象，库内不包含 HTTP 实现；`Accept` 用于文件对话框过滤，拖拽不做扩展名硬校验；无 `before-upload` 钩子。
- `ElTransfer` 以 `ElTransferItem` 驱动左右列表，禁用项不可勾选与移动，未提供自定义渲染模板。
- `ElColorPicker` 提供预设色板 + HEX 输入 + 可选透明度，不包含 HSV 拾色面板、渐变与吸管。

## [v0.4] · M3 浮层与全局反馈（2026-12-23）

### 新增

- **`OverlayManager` 专项升级**：
  - 视口定位：`OverlayPlacement` 追加 `ViewportCenter / ViewportTop / ViewportTopStart / ViewportTopEnd / ViewportBottom / ViewportBottomStart / ViewportBottomEnd / ViewportLeftEdge / ViewportRightEdge / ViewportTopEdge / ViewportBottomEdge`，`OverlayPlacementCalculator` 新增纯函数 `ResolvePlacement` 与 `ComputeArrowOffset`。
  - 箭头定位：`OverlayOptions.ShowArrow` 触发写入 `OverlayManager.ResolvedPlacementProperty` / `ArrowOffsetProperty` 附加属性与 `OverlayHandle.ResolvedPlacement` / `ArrowOffset` / `PlacementChanged`；箭头随翻转与交叉轴偏移更新。
  - 焦点陷阱与回还：`OverlayOptions.FocusTrap` / `RestoreFocus`（模态默认启用），Tab / Shift+Tab 在浮层内循环，关闭后焦点回还打开前元素。
  - 关闭守卫与动画：`OverlayOptions.BeforeClose` 异步拦截外部点击 / Esc；`OverlayOptions.ClosingDuration` 关闭淡出并在完成后触发 `Closed`。
  - 元素级覆盖：`OverlayOptions.CoverTarget` 让浮层与遮罩只覆盖目标矩形（供 `ElLoading.IsLoading` 使用）；`OverlayOptions.Padding` 按浮层独立留白（全屏 / 贴边为 0）。
- **9 个控件 / 服务类**：
  - 触发型浮层：`ElTooltip`（`Tip` / 12 方位 / `ShowAfter` / `HideAfter` / 受控 `IsOpen` / `Disabled` / `ShowArrow` / 四种触发方式）、`ElPopover`（`Title` / `Body` / 触发方式 / 受控）、`ElDropdown`（`ItemsSource` + `ElDropdownItem`、`ItemTemplate`、分割线 / 禁用项、`Command` 事件）。
  - 模态浮层：`ElDialog`（`IsOpen` 双向、`Title`、`DialogWidth`、`Fullscreen`、`CloseOnClickModal`、`CloseOnPressEscape`、`ShowClose`、`Draggable` 标题栏拖拽、`BeforeClose`、`CloseAsync()`、`Opened` / `Closed`）、`ElDrawer`（`Direction` 四向、`Size`、嵌套、`BeforeClose`、`CloseAsync()`）。
  - 命令式服务：`ElMessageBox`（`AlertAsync` / `ConfirmAsync` / `PromptAsync` + `ElMessageBoxOptions`）、`ElMessage`（`Show` / `Success` / `Warning` / `Info` / `Error` / `CloseAll` + `ElMessageOptions` / `ElMessageHandle`）、`ElNotification`（四角定位 + `ElNotificationOptions` / `ElNotificationHandle`）、`ElLoading`（`Show` / `Hide` + 附加属性 `ElLoading.IsLoading` / `ElLoading.Text` + `ElLoadingHandle`）。
- **令牌**：`ElComponentTokens` 新增 M3 组件令牌（Popup 箭头与关闭时长、Tooltip / Popover / Dropdown / Dialog / Drawer / MessageBox / Message / Notification / Loading）。
- **Demo**：新增 FeedbackPage（浅色 / 深色 / 紧凑 + Tooltip / Popover / Dropdown / Dialog / Drawer / MessageBox / Message / Notification / Loading 状态截图），导航与页脚切到 M3。
- **文档**：`docs/COMPARISON.md` 补充 §3.7 M3 对照与差异说明；`docs/STANDARDS.md` 登记 M3 新增公共 API；`docs/ROADMAP.md` 关闭 M3。
- **测试**：459 条全绿（M2 基线 294 → 净增 165），新增 `OverlayM3Tests` / `ElTooltipTests` / `ElPopoverTests` / `ElDropdownTests` / `ElDialogTests` / `ElDrawerTests` / `ElMessageBoxTests` / `ElMessageTests` / `ElNotificationTests` / `ElLoadingTests`，覆盖多浮层关闭顺序与 z-order、滚动容器跟随、点击上层不关下层、多窗口宿主隔离、Dropdown 鼠标点击与禁用项、Tooltip 焦点触发、Message 默认窗口回退等；新增守卫：浮层组件与命令式服务必须通过 `OverlayManager` 显示且不得 `new Window` / `new Popup` / `new ToolTip` / `MessageBox.Show`。
- **截图基线**：80 张（新增 15 张，覆盖反馈页浅色 / 深色 / 紧凑与 12 张浮层打开态）。

### 变更（破坏性）

- 无破坏性公共 API 变更；`OverlayPlacement` 仅在末尾追加视口定位成员，`OverlayOptions` 仅新增属性，`OverlayHandle` 仅新增只读属性与事件。
- 内部行为调整：`OverlayLayer` 的面板留白改为按每个浮层的 `OverlayOptions.Padding` 计算（默认仍为 4，与原行为一致）。

### 修复

- `OverlayLayer` 在非匹配宽度模式下对测量宽度 `NaN` 做 `!=` 比较，导致全屏 / 贴边浮层每次布局都重新 `SetValue` 测量约束而陷入布局死循环 → 改为 `SameMeasure` 判定并仅在约束变化时写入。

### 已知取舍

- `ElTooltip` 的提示内容属性命名为 `Tip`、`ElPopover` 的正文属性命名为 `Body`（对应 Element Plus `content`），因为 WPF `ContentControl.Content` 已表示触发元素（默认插槽）；`ElDialog` 宽度命名为 `DialogWidth`（避免隐藏 `FrameworkElement.Width`）。
- `ElTooltip` 仅提供默认深色气泡（通过主题令牌随明暗主题自适应），未提供 `effect="light"` 与虚拟触发 / 手动 `trigger` 之外的定位策略；`ElDropdown` 采用 `ItemsSource` 数据驱动而非子项控件集合，未提供 `split-button`。
- `ElDialog` 拖拽通过标题栏 `RenderTransform` 实现（不改写浮层定位槽），未提供边界钳制与双击最大化；`ElMessageBox` 未提供自定义按钮列表 / 关闭前拦截回调，`AlertAsync` / `ConfirmAsync` / `PromptAsync` 返回 `Task` 而非 Promise。
- `ElLoading` 同一窗口同时只保留一个服务式遮罩（重复 `Show` 返回现有句柄）；附加属性模式仅支持单个元素的布尔加载态。
- 浮层开关动画仅实现关闭淡出（`ClosingDuration` 默认 0，控件默认不启用）；进入动画留待后续统一动效规范。

## [v0.3] · M2 表单控件与校验体系（2026-12-23）

### 新增

- **校验引擎**：`ElForm` / `ElFormItem` + `ElFormRule`（Required / MinLength / MaxLength / Pattern / Min / Max / Message / Trigger / Validator / AsyncValidator），支持 `Blur` / `Change` / `Submit` 触发过滤、`ElForm.Model` + `Prop` 点路径取值、嵌套表单、`Validate()` / `ValidateField()` / `ClearValidate()` / `ResetFields()` / `Submit()` 与 `Submitted` 事件。
- **校验状态联动**：`ElValidate.State` 改为可继承附加属性，新增冒泡路由事件 `ElValidate.ValidateRequestedEvent` / `RaiseValidateRequested`；输入控件模板通过触发器消费校验态（错误 / 成功 / 警告 / 校验中）切换边框色，C# 不解析颜色。
- **14 个控件类**：
  - 表单：`ElForm`、`ElFormItem`
  - 输入：`ElInput`（Text / Password / TextArea、Clearable、ShowPassword、MaxLength + 字数统计、PrefixIcon / SuffixIcon、Readonly、Size、IME 组合延迟 Change）、`ElInputNumber`（Min / Max / Step / StepStrictly / Precision / ControlsPosition / Increase / Decrease / 键盘与提交还原）
  - 选择：`ElRadio` / `ElRadioButton` / `ElRadioGroup`、`ElCheckbox` / `ElCheckboxButton` / `ElCheckboxGroup`、`ElSwitch`（含 `IsIndeterminate` 半选、组布局面板与选中值同步）
  - 下拉：`ElSelect`（单选 / 多选标签 / Filterable / Remote + RemoteMethod / 分组 / 自定义 OptionTemplate / Clearable / ItemsSource + DisplayMemberPath + ValueMemberPath / 500 项虚拟化），下拉统一走 `OverlayManager` 并支持 `MatchTargetWidth` 与翻转
  - 数值：`ElSlider`、`ElRate`（AllowHalf / ShowScore / ScoreText / 键盘与鼠标操作）
- **令牌**：`ElComponentTokens` 新增 M2 组件令牌（Form / FormItem / Input / InputNumber / Radio / Checkbox / Switch / Select / Slider / Rate），尺寸类全部三档成组。
- **Demo**：新增 Form / Input / Choice / Select / SliderRate 五页，含完整登录与注册示例、XAML 用法片段、ElSelect 下拉展开截图步骤。
- **文档**：`docs/COMPARISON.md` 补充 M2 控件对照与差异；`docs/STANDARDS.md` 增补 M2 约定与守卫说明。
- **测试**：294 条全绿（M1 基线 211 → 净增 83），新增 3 个守卫：控件 C# 不得解析校验颜色、`ElSelect` 必须走 `OverlayManager`、表单输入控件模板必须绑定 `ElValidate.State`。
- **截图基线**：65 张（新增 16 张，覆盖五页浅色 / 深色 / 紧凑与 ElSelect 下拉展开）。

### 变更（破坏性）

- 无破坏性公共 API 变更；`ElValidate.State` 改为继承附加属性、`OverlayOptions.MatchTargetWidth` 与 `IElFormControl` 等均为新增能力。

### 修复

- `OverlayLayer` 在 `MatchTargetWidth` 下于 `LayoutUpdated` 内反复以不同约束 `Measure` 内容，导致含列表类内容的浮层陷入布局死循环 → 新增 `OverlayLayerPanel.MeasureWidth` 附加属性统一测量约束，并缓存测量约束 / 仅在测量失效时重测。
- `ElInput` / `ElSelect` 占位符未渲染 → 模板增加独立 `PART_Placeholder`，按 `HasText` / `HasSelection` / `HasFilterText` 切换可见性。
- 模板内给 `el:ElIcon` 写内联 `Style` 会覆盖隐式样式导致图标模板与尺寸丢失（复选框勾选、密码切换、选择器箭头、评分星星不可见）→ 改为 `Path` + 内联样式，保留模板触发器能力。
- `ElInputNumber` 的键盘步进在 `TextBox` 上被类处理吞掉 → 改为监听 `PreviewKeyDown`。
- `ElInputNumber` / `ElSlider` 值归一化时 `ValueChanged` 触发两次 → 归一化后提前返回，确保单次事件。

### 已知取舍

- 文本域复用 `ElInput Type="TextArea"`，未单独提供 `rows` / `autosize` 属性，最小高度由三档令牌控制。
- `ElSelect` 本地搜索按 Label 包含匹配，未暴露自定义 `filter-method` 委托；远程搜索通过 `RemoteMethod` 提供。
- `ElSlider` 仅支持单值，不含范围滑块 / 竖向 / 刻度点；`ElRate` 颜色与星形尺寸仅通过令牌控制，未暴露逐项颜色属性。
- `ElCheckbox` 半选属性命名为 `IsIndeterminate`（避免隐藏 `ToggleButton.Indeterminate` 引发编译警告）。

## [v0.2] · M1 基础控件与流水线（2026-12-23）

### 新增

- **Size 三档统一机制**：控件 `Size`（`ElSize?`）与 `ElSizeScope.Size` 是同一条可继承依赖属性；`ElSizeScope.AddOwner(Type)` / `AddOwner(Type, bool affectsMeasure)` / `AddOwner(Type, PropertyChangedCallback)` 三种登记方式；`ElConfig.DefaultSize` 全局兜底。
- **控件脚手架** `tools/ElPlus.Scaffold`：一条命令生成控件三件套（`.cs` / `.xaml` / 测试）并完成 `Foundation.xaml` 注册。
- **20 个控件类**（19 个新增 + `ElIcon` 增强）：
  - 按钮与导航：`ElButton`、`ElLink`
  - 排版：`ElText`、`ElTitle`、`ElParagraph`（隐式样式，无模板）
  - 布局：`ElSpace`（纯 `Panel`，登记在守卫白名单）、`ElDivider`
  - 标记：`ElTag`、`ElBadge`、`ElAvatar`
  - 容器与反馈：`ElCard`、`ElAlert`、`ElEmpty`、`ElResult`
  - 状态：`ElProgress`（Line / Circle / Dashboard）、`ElSkeleton` + `ElSkeletonItem`（10 种 Variant）、`ElSegmented` + `ElSegmentedItem`（`Size` / `Block` / `Direction`）
- **`ElIcon` 增强**：`Size` 纳入三档（`ElIconSizeSmall/Default/Large`）、`IconSize` 显式像素（默认 `NaN` = 自动）、只读 `EffectiveSize`、`Spin` 代码起停且不可见停表（时长读 `ElIconSpinDuration`）。
- **Demo**：新增 Typography / Layout / BadgeAvatar / CardAlert / EmptyResult / Progress / Skeleton / Segmented 页，以及「组合样例 · 表单卡片 + 按钮组」(`CompositePage`)；导航加滚动容器。
- **文档**：`docs/COMPARISON.md` 骨架（Element Plus ↔ ElPlus 对照、差异与取舍、未交付清单）；`docs/STANDARDS.md` 增补 Size 三档、Selector 复用、隐式样式、`Opacity=0` 分层等约定。
- **测试**：211 条全绿（M0 基线 91 → 净增 120），含 `StandardsGuardTests` 守卫（令牌、三档成组、Size 触发器后缀、样式注册、无模板控件白名单）。
- **截图基线**：49 张（每页 × 浅色 / 深色 / 紧凑）。

### 变更（破坏性）

- `ElIcon.Size` 由 `double` 改为 `ElSize?`（走三档 / 作用域继承）；原像素用法改为 `IconSize="20"`（见 `docs/STANDARDS.md` §15）。

### 修复

- `ElAlert` 可关闭时的关闭图标被底色层 `Opacity="0"` 连带隐藏（`Opacity` 作用于整棵子树）→ 底色与图标分层；补测试断言「图标往上不存在 `Opacity <= 0` 的祖先」。
- `ElBadge.Value` 传入字符串数值（XAML 中 `Value="105"`）未按数字解析，导致 `Max`（`99+`）与 `ShowZero` 语义失效。
- `ElSpace` 在父面板尺寸不变时换行条件不成立（测试用例问题，非控件逻辑）。

### 已知取舍

- `ElProgress` 的 `indeterminate` / `striped` 动画、`ElSegmented` 的按下态、`ElButton` 的 `text` 布尔属性未复刻（见 `docs/COMPARISON.md` §4）。
- `ElSkeleton.Loading` 默认 `false`（有内容即显示内容），与 Element Plus 基础示例「不写 loading 也显示骨架」不同。

## [v0.1] · M0 地基（2026-12-22）

- 三级令牌（Primitives / 语义 / 组件）+ 调色板推导 + 主题引擎（差异写入、别名、原子应用）+ 5 套内置主题。
- `ElTheme`、`ElSizeScope`、`ElValidate`、`ElConfig`、`OverlayManager`（12 向定位 + 翻转 + 关闭策略 + 模态）。
- `ElIcon` + 293 个官方图标（构建期 SVG → Geometry）、Demo 四页、`--screenshot` 离屏截图、91 条测试、开发规范与守卫。
