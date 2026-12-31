# 未交付清单（BACKLOG）

> 基线：v1.4.0（2026-12-30）完成；AI 场景组件 M1–M4、客户端提效组件 v1.2.0（含 WPF 图表与工业小件）、ElPlus MCP Server、DiaryDemo、ElQT（PySide6）与 ElPlus.QtCpp、WPF 景深视觉体系已交付，代码审核整改 S0–S6 与广度 / 深度 / 视觉打磨批次已验收。当前 WPF `Controls/` 有 132 个公开 `El*` 类型（121 个控件类 + 11 个模型/静态服务类型，详见 `README.md`），WinForms 119 个控件源文件；测试 WPF 1089 条 / WinForms 398 条（双 TFM）/ DiaryDemo 38 条 / MCP 13 条 / WeChatDemo 4 条（含在 ElPlus.Tests）/ QtCpp 3 套件（36 个测试函数）/ ElQT 124 条；截图基线 WPF 138 张 / WinForms 44 张 / WeChatDemo 1 张（`artifacts/wechat-shots`）/ QtCpp 58 张 / ElQT 32 张（2026-12-31 新组件扩充批次后复测）。AI 组件路线 M1–M4 已全部交付（见 `docs/AI-UI-PLAN.md`）。
> 本清单是「还没做 / 没做全」的唯一汇总入口；与 `docs/COMPARISON.md`（已交付对照与取舍）、`docs/ROADMAP.md`（里程碑）保持同步。
> 状态：⬜ 待排期 ｜ 🟡 部分实现 / 有取舍 ｜ ➖ 明确不做（需保留登记理由） ｜ ✅ 已完成 / 已同步。

## 0. 概览（2026-12-24）

| 类别 | ⬜ 待排期 | 🟡 部分 / 取舍 | ➖ 明确不做 | ✅ 已完成 | 合计 |
|---|---|---|---|---|---|
| 1. 未实现组件（C） | 0 | 0 | 0 | 15 | 15 |
| 2. 已有控件能力缺口（F） | 0 | 0 | 0 | 11 | 11 |
| 3. i18n 未收口（I） | 0 | 0 | 0 | 6 | 6 |
| 4. 可访问性缺口（A） | 0 | 0 | 0 | 5 | 5 |
| 5. 工程与交付缺口（E） | 0 | 2 | 0 | 3 | 5 |
| 6. 文档同步项（D） | 0 | 0 | 0 | 3 | 3 |
| **合计** | **0** | **2** | **0** | **43** | **45** |

**结论**：45 项中 43 项已完成；仅剩 2 项为外部环境依赖的 🟡（NuGet 实际发布需外部源与 Git 远端、全状态截图矩阵为持续补充项），无待排期 / 明确不做项；RTL 列为后续排期（见 §8）。

> 2026-12-24 二次收尾：此前登记为「明确不做」的 WPF 可实现项已全部实现——`ElScrollbar`、`ElTableV2 / ElTreeV2 / ElSelectV2`、布局容器 `ElRow / ElCol / ElContainer / ElHeader / ElAside / ElMain / ElFooter`、Fluent 主题与 `ElThemeStore`、`ElAffix` 底部固钉、`ElRate` 自定义色数组、`ElSegmented` 按下态、6 个新增内置语言包（zh-TW / ja-JP / ko-KR / fr-FR / de-DE / es-ES）。
> 2026-12-24 三次收尾：补齐 `ElRichText`（基于原生 RichTextBox 的富文本编辑器，含工具栏与 RTF 往返）与 `ElMarkdown`（基于 FlowDocument 的 Markdown 渲染组件）。
> 2026-12-24 四次收尾：`ElRichText` 增强标题级别 / 超链接 / 图片 / Xaml 序列化 / 工具栏选中态同步；`ElMarkdown` 增强预览 / 编辑 / 分屏三模式、编辑工具栏、任务列表、删除线、表格、分隔线与图片链接。

> 2026-12-24 第一批补齐：C-01～C-07（7 个 P1 组件）与 I-01～I-05（i18n 收口）。
> 2026-12-24 全量收尾：C-08 / C-09（Mention / Splitter）、F-01～F-11 逐项核对补齐、A-01～A-04、E-01 / E-03 / E-05、D-03，其余项登记为明确不做，详见各表与 `CHANGELOG.md`。

## 1. 未实现组件（对照 Element Plus 官方组件）

| 编号 | 组件 | 说明 | 优先级 | 状态 |
|---|---|---|---|---|
| C-01 | `ElPopconfirm` | 气泡确认框（继承 `ElPopover`，`Confirm / Cancel` 事件与命令，确认后自动关闭） | P1 | ✅ |
| C-02 | `ElButtonGroup` | 按钮组（`Panel` 派生，横向 / 纵向紧密排布，无模板） | P1 | ✅ |
| C-03 | `ElInfiniteScroll` | 触底加载（附加属性 `IsEnabled / Distance / Command / IsLoading`，不引入 JS 式指令） | P1 | ✅ |
| C-04 | `ElInputTag` | 标签输入框（回车 / 分隔符生成、退格删除、`MaxCount`、可关闭标签） | P1 | ✅ |
| C-05 | `ElAnchor` | 锚点导航（`Items` + `SelectedKey` 双向同步 + 点击滚动到目标元素） | P1 | ✅ |
| C-06 | `ElWatermark` | 水印（`Content` 上叠加重复文字层，`Text` 为空自动隐藏） | P1 | ✅ |
| C-07 | `ElTour` | 漫游式引导（`Steps` + `Open / Next / Prev / Skip` + `Finished / Closed`，卡片走 OverlayManager） | P1 | ✅ |
| C-08 | `ElMention` | 提及输入（@ 触发下拉 + 光标插入；`Options` 过滤、上下键 / 回车 / 点击、经 `OverlayManager` 展示、`Select / Opened / Closed`） | P2 | ✅ |
| C-09 | `ElSplitter` | 可拖拽分栏面板（`First / Second`、`Orientation`、`Ratio` 双向、`MinFirst / MinSecond`、分隔条拖拽） | P2 | ✅ |
| C-10 | `ElScrollbar` | 滚动条容器：封装原生 `ScrollViewer`，`Content` / 水平垂直滚动策略 / 偏移只读属性 / `ScrollToTop / Bottom / Left / Right` 与 `ScrollChanged` | P2 | ✅ |
| C-11 | `ElTableV2` | 虚拟化表格 V2：复用 `ElTable` 行虚拟化与固定列，提供 `Data` 属性别名与 V2 入口 | P2 | ✅ |
| C-12 | `ElTreeV2` | 虚拟化树 V2：复用 `ElTree` 虚拟化回收与勾选 / 过滤 / 拖拽，提供 `Data` 批量入口 | P2 | ✅ |
| C-13 | `ElSelectV2` | 虚拟化下拉 V2：复用 `ElSelect` 虚拟化下拉与搜索 / 分组能力，提供 `Data` 属性别名 | P2 | ✅ |
| C-14 | 布局容器 `Row / Col / Container / Header / Aside / Main / Footer` | 24 栅格 `ElRow / ElCol`（Span / Offset / Gutter / 自动换行）与布局容器 `ElContainer / ElHeader / ElAside / ElMain / ElFooter` 全部交付 | — | ✅ |
| C-15 | 主题商店、Fluent / Segoe 字体适配 | 新增内置 `Fluent` 主题（#0067C0 + Segoe UI Variable 字体族 + 4px 圆角）与 `ElThemeStore` 主题商店入口（列出 / 查找 / 注册 / 应用） | P2 | ✅ |

## 2. 已交付控件的能力缺口与已知取舍

| 编号 | 控件 / 能力 | 缺口 | 现状与说明 | 状态 |
|---|---|---|---|---|
| F-01 | `ElDatePicker` | 缺 `Week` / `Quarter` / `MonthRange` 类型 | `Week` / `MonthRange` 已通过 `Mode`（`ElDatePickerMode`）支持；`Quarter` 非 Element Plus 官方类型，不新增 | ✅ |
| F-02 | `ElCarousel` | 无滑动过渡动画 | 已实现切换淡入过渡，时长走 `ElCarouselTransitionDuration` 令牌（默认 300ms，可置 0 关闭） | ✅ |
| F-03 | `ElAffix` | 仅支持相对目标容器顶部 `Offset` 固钉 | 新增 `Placement="Top / Bottom"` 与 `ElAffixPlacement`，底部固钉按视口底部钳制平移 | ✅ |
| F-04 | `ElDialog` / `ElDrawer` | 无进入动画；Dialog 拖拽无边界钳制；Drawer 无 `with-header` 开关 | 已实现进入淡入、Dialog 拖拽边界钳制；`ElDrawer.WithHeader` 已存在并支持隐藏头部 | ✅ |
| F-05 | `ElTable` 树形 | 树形表格仅支持静态子节点，无懒加载 | 已支持 `ElTableTreeProps.Lazy` + `ElTable.Load` 懒加载 | ✅ |
| F-06 | `ElTree` 批量添加 | 逐条 `Nodes.Add` 为 O(n²)（同步重建 `VisibleNodes`） | 新增 `ElTree.AddRange` 批量追加，期间抑制逐条刷新、结束后只重建一次 | ✅ |
| F-07 | `ElTransfer` 条目模板 | 无自定义条目模板（对应 `render-content`） | 已提供 `ElTransfer.ItemTemplate`（数据上下文 `ElTransferItem`），并同步左右列表 | ✅ |
| F-08 | `ElRate` | 不支持 `colors` / `void-color` 数组 | 新增 `Colors`（`IList<Brush>`）、`VoidColor`、`DisabledVoidColor`，未设置时继续走令牌 | ✅ |
| F-09 | `ElSegmented` | 无按下态 | `ElSegmentedItem` 新增只读 `IsPressed`（鼠标按下 / 抬起 / 离开 / 失捕获维护），模板增加按下触发器与 `ElSegmentedPressedOpacity` 令牌 | ✅ |
| F-10 | Typography | `copyable`（点击复制）未实现 | `ElText / ElTitle / ElParagraph` 已提供 `Copyable`、`Copy()` 与 `Copied` 事件 | ✅ |
| F-11 | `ElDialog` / 浮层 | 仅关闭淡出，无统一进入动画 | `OverlayOptions.OpeningDuration` + `ElOverlayEnterDuration` 令牌，Dialog / Drawer 打开淡入 | ✅ |

## 3. i18n 未收口项（仍硬编码中文）

| 编号 | 位置 | 具体文案 / 表现 | 状态 |
|---|---|---|---|
| I-01 | `ElFormItem` 默认校验文案 | 已接入 `ElLocale`（必填 / 长度 / 格式 / 数字 / 最小 / 最大），显式 `Message` 仍优先 | ✅ |
| I-02 | `ElImage` | `ErrorText` 与预览按钮文案已接入 `ElLocale` | ✅ |
| I-03 | `ElTransfer` | 默认标题、搜索占位已接入 `ElLocale` | ✅ |
| I-04 | `ElUpload` | 大小超限 / 类型不符 / 上传失败 / BeforeUpload 取消提示已接入 `ElLocale` | ✅ |
| I-05 | 模板无障碍名称 | 已接入语言包：`ElDialog / ElDrawer / ElMessageBox / ElAlert / ElTag` 按控件作用域语言包，`ElMessage / ElNotification` 取全局 `ElLocale.Current` | ✅ |
| I-06 | 语言包范围 | 新增内置 `zh-TW` / `ja-JP` / `ko-KR` / `fr-FR` / `de-DE` / `es-ES`（共 8 套），`FromName` 支持前缀匹配；仍可用 `ElLocale.With(...)` 扩展 | ✅ |

## 4. 可访问性缺口

| 编号 | 缺口 | 状态 |
|---|---|---|
| A-01 | 复杂交互控件均已有专用 `AutomationPeer`（10 个主要控件 + Table / Menu / Tree 细化），其余标准控件由 WPF 基类默认实现覆盖 | ✅ |
| A-02 | `ElTableAutomationPeer` 已实现 `IGridProvider` / `ISelectionProvider`（行列计数、单元格名称、选中行提供程序） | ✅ |
| A-03 | `ElMenu` 子项 / 子菜单、`ElTree` 节点已细化子对等体，并提供 `IExpandCollapseProvider` / `ISelectionItemProvider` | ✅ |
| A-04 | 已新增公共控件中文 XML 文档与自动化对等体审计测试；键盘路径随各控件行为测试覆盖 | ✅ |
| A-05 | WinForms 关键控件可访问性：`ElSelect` / `ElTable` / `ElTree` / `ElDatePicker` 已实现自定义 `AccessibleObject`（选项 / 行 / 单元格 / 层级节点名称与选中、勾选、展开状态），并在状态变化时触发 `AccessibilityNotifyClients`；单元测试见 `tests/ElPlus.WinForms.Tests/AccessibilityTests.cs` | ✅ |

## 5. 工程与交付缺口

| 编号 | 缺口 | 说明 | 状态 |
|---|---|---|---|
| E-01 | Demo 文档站能力 | 新增「文档 · API 与 Vue 对照」页（API 表、可复制代码块、Vue → ElPlus 映射表），并纳入 109 / 110 深色浅色截图 | ✅ |
| E-02 | NuGet 发布 | `v1.0.1` 经 release 流水线（nuget.org Trusted Publishing / OIDC）发布成功：三库上架 nuget.org，GitHub Release 附 nupkg / snupkg，SourceLink / 符号包已生效 | ✅ |
| E-03 | 性能基准覆盖 | 新增窗口启动、表格连续滚动帧、控件创建托管内存基准，并更新 `docs/PERFORMANCE.md`（Release 对比仍可后续补充） | ✅ |
| E-04 | 截图基线覆盖 | 已增至 WPF 138 张 / WinForms 44 张 / QtCpp 58 张 / ElQT 32 张 / WeChatDemo 1 张（含 Mention / Splitter、文档页、客户端页、WPF 原生页、AI 场景 M1–M4、Fluent / Midnight / Material / Carbon / Nord / Catppuccin 主题、新增组件 Kbd / NoticeBar / PinBox 页与 ElQT 主题页）；全状态矩阵为持续补充项 | 🟡 |
| E-05 | API 冻结审计 | 已新增公共控件中文 XML 文档守卫测试并完成全量公共 API 命名 / 文档核对；`docs/MIGRATION.md` 同步 | ✅ |

## 6. 文档同步项

### 已完成（2026-12-24）

| 编号 | 文档 | 处理结果 | 状态 |
|---|---|---|---|
| D-01 | `docs/ROADMAP.md` | M6 状态改为 ✅；B 级范围按实际实现重写（移除 Table 进阶 / Tree 拖拽等已完成项）；M1 Progress 说明与 M5 Tree 拖拽说明同步 | ✅ |
| D-02 | `docs/COMPARISON.md` | §5 重写并指向本清单；同步 #33 Calendar 多视图、#37 Upload `BeforeUpload / BeforeRemove`、#38 Transfer 虚拟化、#42 Image `Lazy` | ✅ |

### 已完成（2026-12-24 收尾）

| 编号 | 文档 | 处理结果 | 状态 |
|---|---|---|---|
| D-03 | `docs/COMPARISON.md` 其余 🟡 条目 | 逐条复核并同步：Mention / Splitter 补入对照，DatePicker 周 / 月范围、Carousel 过渡、Dialog 拖拽钳制与进入动画、Drawer `WithHeader`、Table 树懒加载、Tree `AddRange`、Transfer `ItemTemplate`、Typography `Copyable`、浮层进入动画等已实现项全部更新 | ✅ |

## 7. 已实现、不要再排期的条目（防止误判）

- `ElTable`：合并单元格（`SpanMethod`）、多级表头（`ElTableColumn.Children`）、树形表格（`TreeProps`）、展开行（`ExpandRowKeys`）、列拖拽（`ColumnDragEnabled`）、行拖拽（`RowDragEnabled`）、表头筛选、列显隐、当前行高亮。
- `ElTree`：节点拖拽（`Draggable / AllowDrag / AllowNodeDrop / MoveNode`）、勾选级联 / 半选、过滤、懒加载。
- `ElTransfer`：虚拟化已开启（`VirtualizingPanel.IsVirtualizing=True` + `Recycling`）。
- `ElUpload`：`BeforeUpload`、`BeforeRemove` 已实现。
- `ElImage`：`Lazy` 延迟加载、多图预览、缩放、循环均已实现。
- `ElTabs`：`Closable / Addable / Editable / Stretch / BeforeLeave` 已实现。
- `ElCalendar`：月 / 年 / 十年视图（`ElCalendarView`）已实现。
- `ElProgress`：`Indeterminate / Striped / StripedFlow / Duration / Format` 已实现。
- `ElSelect`：`FilterMethod / AllowCreate / RemoteMethod` 已实现。
- `ElSlider`：`Range / Vertical / Marks / ShowStops / ShowInput / StepStrictly` 已实现。
- `ElColorPicker`：HSV 面板、`ShowAlpha`、吸管、预设色板已实现。
- `ElDropdown`：`SplitButton` 已实现。
- 日期时间控件：可注入时钟（`ElClock`）与键盘路径已实现。
- `ElPopconfirm` 之外的浮层：`ElTooltip / ElPopover / ElDropdown / ElDialog / ElDrawer / ElMessageBox / ElMessage / ElNotification / ElLoading` 均已交付。
- WPF 原生能力（独立模块，不经过 `OverlayManager`）：`ElWindow / ElWindowService`（独立窗口）、`ElSystemMessage`（Win32 系统消息框）、`ElSystemNotification`（Windows 系统通知）已交付；不包含系统事件监听。

## 8. 不在 WPF / 本库范围（非技术限制）

- HTML / CSS 层复刻、响应式栅格断点、SSR、Vue 模板语法兼容：属于 Web 运行时语义，WPF 没有对应运行模型。
- 浏览器专属动画 / 过渡语义、移动端手势体系：不属于 WPF 桌面控件库职责。
- `ElDatePicker` 的 `Quarter` 类型：Element Plus 官方 DatePicker 并无该类型，`Week` / `MonthRange` 已通过 `Mode` 支持。
- **RTL（从右到左布局）**：WPF / WinForms 两侧当前均未实现完整镜像布局（文本方向、图标、浮层对齐、滚动条、自绘控件均未镜像）；**当前版本非目标，列为后续排期**。若业务需要，需逐控件补齐并补对应自动化测试，不在本次整改范围。

## 9. 更新记录

| 日期 | 变更 |
|---|---|
| 2026-12-24 | 初版：汇总未实现组件、已交付控件能力缺口、i18n / 可访问性 / 工程交付待办、文档同步项、已实现防误判清单与明确不做项 |
| 2026-12-24 | 增补概览统计与建议优先顺序；拆分文档同步项为「已完成 / 待办」；修正控件类数量为 69（含辅助 / 分组控件） |
| 2026-12-24 | 第一批补齐：C-01～C-07 新组件（Popconfirm / ButtonGroup / InfiniteScroll / InputTag / Anchor / Watermark / Tour）与 I-01～I-05 i18n 收口完成；控件类 75、测试 904、截图 108 |
| 2026-12-24 | 全量收尾：新增 ElMention / ElSplitter；补齐 Carousel 淡入过渡、Dialog 拖拽边界钳制与浮层进入淡入、Tree `AddRange`、Typography `Copyable`、Table 自动化网格 / 选择模式、Menu / Tree 子对等体、Demo 文档站、启动 / 滚动 / 内存基准与 API 文档审计测试；控件类 77、测试 915、截图 110 |
| 2026-12-24 | 二次收尾：原「明确不做」中 WPF 可实现项全部实现——`ElScrollbar`、`ElTableV2 / ElTreeV2 / ElSelectV2`、布局容器 7 件套、`Fluent` 主题与 `ElThemeStore`、`ElAffix` 底部固钉、`ElRate` 自定义色、`ElSegmented` 按下态、6 个新增语言包；新增 ModernPage 与 111 / 112 截图；控件类 88、测试 923、截图 112 |
| 2026-12-24 | 三次收尾：新增 `ElRichText` 富文本编辑器与 `ElMarkdown` Markdown 渲染组件（含语言包占位文案），新增 113 / 114 编辑区截图；控件类 90、测试 926、截图 114 |
| 2026-12-24 | 四次收尾：`ElRichText` 增加标题级别、超链接 / 图片插入、Xaml 序列化与工具栏选中态同步；`ElMarkdown` 增加预览 / 编辑 / 分屏三模式、编辑工具栏、任务列表、删除线、表格、分隔线与图片链接；测试 929 |
| 2026-12-24 | WPF 原生能力：新增 `Native/` 模块（`ElWindow` / `ElWindowService`、`ElSystemMessage`、`ElSystemNotification`）与 `ElWindow.xaml` 样式；Demo 新增「原生 · 窗口 / 系统消息」页与 115 / 116 截图；文档与守卫同步；测试 943 |
| 2026-12-24 | WinForms 原生重写 Phase 0 / 1：`ElPlus.Core` + `ElPlus.WinForms`（基础绘制 / 主题 / 作用域 / 浮层 / Button / Tag / Input / Tooltip / Dialog）+ WinForms Demo 4 张截图 + 20 条 STA 测试与守卫；后续按控件批次继续推进 |
| 2026-12-24 | WinForms Phase 2：基础展示 17 个控件（Link / Text / Title / Paragraph / Divider / Space / Badge / Avatar / Card / Alert / Empty / Result / Progress / Skeleton / Segmented / Watermark / Image）+ 表单 11 组控件（Switch / Checkbox / CheckboxButton / CheckboxGroup / Radio / RadioButton / RadioGroup / Slider / Rate / InputNumber / InputTag / Select / Form / FormItem）与 `DropdownForm` 浮层；Demo 展示页 / 表单页与 8 张截图；WinForms 测试 34 条 |
| 2026-12-24 | WinForms Phase 3：浮层反馈与容器批次——`ElMessage` / `ElNotification` / `ElPopover` / `ElPopconfirm` / `ElDropdown` / `ElCollapse` + `ElCollapseItem` / `ElTabs` + `ElTabPane`；新增 `MessageForm` / `NotificationForm` / `PopoverForm` 宿主与统一外部点击关闭；Demo 浮层容器页与 10 张截图；WinForms 测试 41 条 |
| 2026-12-24 | WinForms Phase 4：数据展示批次——`ElTable` + `ElTableColumn`、`ElPagination`、`ElTree` + `ElTreeNode`、`ElSteps` + `ElStep`、`ElTimeline` + `ElTimelineItem`、`ElDescriptions` + `ElDescriptionsItem`；Demo 数据页与 12 张截图；WinForms 测试 47 条 |
| 2026-12-24 | WinForms Phase 5：高级输入批次——`ElDatePicker`、`ElDateTimePicker`、`ElTimePicker`、`ElColorPicker`、`ElCascader` + `ElCascaderOption`、`ElUpload` + `ElUploadFile`、`ElTransfer`；Demo 高级页与 14 张截图；WinForms 测试 54 条 |
| 2026-12-24 | WinForms Phase 6：导航与补充批次——`ElMenu` + `ElMenuItem`、`ElBreadcrumb` + `ElBreadcrumbItem`、`ElStatistic`、`ElCalendar`、`ElTimeSelect`、`ElAutoComplete`；Demo 导航页与 16 张截图；WinForms 测试 60 条 |
| 2026-12-24 | WinForms Phase 7：交互与编辑器批次——`ElButtonGroup`、`ElAnchor` + `ElAnchorItem`、`ElBacktop`、`ElCarousel`、`ElSplitter`、`ElMention`、`ElTreeSelect`、`ElRichText`、`ElMarkdown`；Demo 补充页与 18 张截图；WinForms 测试 73 条 |
| 2026-12-24 | WinForms Phase 8：浮层与辅助批次——`ElDrawer` + `ElDrawerOptions` + `ElDrawerDirection`、`ElMessageBox`（Alert / Confirm / Prompt）、`ElLoading` + `ElLoadingHandle`、`ElTour` + `ElTourStep`、`ElAffix` + `ElAffixPlacement`；Demo 浮层页与 20 张截图；WinForms 测试 79 条 |
| 2026-12-28 | 评估整改 P2-6：WinForms 四个关键控件补 `AccessibleObject` 与 `AccessibilityNotifyClients`、新增可访问性测试；补高 DPI 变更刷新与字体缓存 DPI 键；Demo 新增高 DPI / 可访问性手工验证说明；明确 RTL 为后续排期 |
| 2026-12-28 | AI 场景组件 M1（`docs/AI-UI-PLAN.md`）：新增 `ElPromptComposer`（多行提示词 / 附件 chip / IME 安全 Enter 提交 / 流式停止）与 `ElReasoningTrace`（可折叠步骤轨迹 / 状态语义色）及模型 `ElPromptAttachment` / `ElReasoningStepStatus` / `ElReasoningStep`（WPF + WinForms）；Demo 新增「AI 场景」页与 117 / 118、wf-27 / wf-28 截图；WPF 测试 966 条、WinForms 344 条（双 TFM）；M2 / M3 组件保留在 AI-UI-PLAN 路线图中 |
| 2026-12-28 | AI 场景组件 M2（`docs/AI-UI-PLAN.md`）：新增 `ElChatStream`（流式消息 / 光标 / 失败重试 / 滚动跟随）、`ElToolCallCard`（工具调用入参结果折叠 / 状态耗时）、`ElDiffView`（差异行高亮 / 逐块接受拒绝）、`ElCitationList`（编号 / 域名 / 摘要 / 点击事件）及模型 `ElChatStreamMessage` / `ElToolCallStatus` / `ElToolCall` / `ElDiffLineKind` / `ElDiffDecision` / `ElDiffLine` / `ElDiffBlock` / `ElCitationItem` 与事件参数（WPF + WinForms）；Demo 新增「AI · 对话 / 工具 / 差异」页与 119 / 120、wf-29 / wf-30 截图；WPF 测试 972 条、WinForms 349 条（双 TFM）；M3 组件保留在 AI-UI-PLAN 路线图中 |
| 2026-12-28 | AI 场景组件 M3（`docs/AI-UI-PLAN.md`）：新增 `ElArtifactCard`（产物卡片 / 类型徽标 / 导出事件）、`ElAgentPlan`（步骤计划 / 依赖 / 重试）、`ElContextMeter`（上下文用量计 / 阈值状态色）、`ElModelPicker`（模型选择浮层 / 键盘与真实点击选择）、`ElSuggestionChips`（快捷建议 / 自动换行）、`ElInlineAiToolbar`（内联 AI 操作条）及模型 `ElArtifactKind` / `ElAgentStepStatus` / `ElAgentStep` / `ElModelOption` / `ElSuggestionItem` / `ElInlineAction` / `ElContextMeterState` 与事件参数（WPF + WinForms）；Demo 新增「AI · 产物 / 计划 / 用量」页与 121 / 122、wf-31 / wf-32 截图，WinForms 侧栏扩充为 16 个导航按钮并整批重拍 32 张基线；WPF 测试 979 条、WinForms 356 条（双 TFM） |
