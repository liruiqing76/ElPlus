# 未交付清单（BACKLOG）

> 基线：v1.0 / M6 完成（2026-12-24），当前 69 个控件类、896 条测试、106 张截图基线。
> 本清单是「还没做 / 没做全」的唯一汇总入口；与 `docs/COMPARISON.md`（已交付对照与取舍）、`docs/ROADMAP.md`（里程碑）保持同步。
> 状态：⬜ 待排期 ｜ 🟡 部分实现 / 有取舍 ｜ ➖ 明确不做（需保留登记理由） ｜ ✅ 已完成 / 已同步。

## 0. 概览（2026-12-24）

| 类别 | ⬜ 待排期 | 🟡 部分 / 取舍 | ➖ 明确不做 | ✅ 已完成 | 合计 |
|---|---|---|---|---|---|
| 1. 未实现组件（C） | 14 | 0 | 1 | 0 | 15 |
| 2. 已有控件能力缺口（F） | 3 | 6 | 2 | 0 | 11 |
| 3. i18n 未收口（I） | 5 | 1 | 0 | 0 | 6 |
| 4. 可访问性缺口（A） | 3 | 1 | 0 | 0 | 4 |
| 5. 工程与交付缺口（E） | 3 | 2 | 0 | 0 | 5 |
| 6. 文档同步项（D） | 1 | 0 | 0 | 2 | 3 |
| **合计** | **29** | **10** | **3** | **2** | **44** |

**建议优先顺序**：
1. P1 未实现组件：`ElPopconfirm` → `ElButtonGroup` → `ElInfiniteScroll` → `ElInputTag` → `ElAnchor` → `ElWatermark` → `ElTour`；
2. i18n 剩余硬编码收口（I-01～I-05，改动小、用户可感知）；
3. 可访问性补齐（A-02 Table 网格 / 选择模式、A-03 菜单与树子项）；
4. 工程交付：Demo 文档站（E-01）、性能基准补充（E-03）、API 冻结审计（E-05）；
5. P2 组件与 V2 系列按业务需要再排期。

## 1. 未实现组件（对照 Element Plus 官方组件）

| 编号 | 组件 | 说明 | 优先级 | 状态 |
|---|---|---|---|---|
| C-01 | `ElPopconfirm` | 气泡确认框（可基于现有 `ElPopover` + `ElButton` + `OverlayManager` 组合实现） | P1 | ⬜ |
| C-02 | `ElButtonGroup` | 按钮组（目前只有 `ElButton`，Demo 中为手写排列） | P1 | ⬜ |
| C-03 | `ElInfiniteScroll` | 触底加载（计划以「触底命令」附加属性实现，不引入 JS 式指令） | P1 | ⬜ |
| C-04 | `ElInputTag` | 标签输入框（多值标签 + 回车 / 删除 / 校验） | P1 | ⬜ |
| C-05 | `ElAnchor` | 锚点导航（目录高亮 + 点击滚动 + 容器监听） | P1 | ⬜ |
| C-06 | `ElWatermark` | 水印（文本 / 多行 / 旋转 / 防移除） | P1 | ⬜ |
| C-07 | `ElTour` | 漫游式引导（步骤高亮 + 浮层卡片 + 上一步 / 下一步） | P1 | ⬜ |
| C-08 | `ElMention` | 提及输入（@ 触发下拉 + 光标插入） | P2 | ⬜ |
| C-09 | `ElSplitter` | 可拖拽分栏面板（Element Plus 2.10+ 新组件） | P2 | ⬜ |
| C-10 | `ElScrollbar` | 自定义滚动条（WPF 可用原生滚动条 + 样式覆盖替代） | P2 | ⬜ |
| C-11 | `ElTableV2` | 独立虚拟化表格 V2（`ElTable` 已有行虚拟化，但无 V2 API） | P2 | ⬜ |
| C-12 | `ElTreeV2` | 独立虚拟化树 V2（`ElTree` 已有容器回收，但无 V2 API） | P2 | ⬜ |
| C-13 | `ElSelectV2` | 独立虚拟化下拉 V2（`ElSelect` 下拉已虚拟化，但无 V2 API） | P2 | ⬜ |
| C-14 | 布局容器 `Row / Col / Container / Header / Aside / Main / Footer` | 不复刻 CSS 栅格与布局容器，用 WPF `Grid / DockPanel / StackPanel` 替代 | — | ➖ |
| C-15 | 主题商店、Fluent / Segoe 字体适配 | 路线图 B 级（v1.1+）规划项 | P2 | ⬜ |

## 2. 已交付控件的能力缺口与已知取舍

| 编号 | 控件 / 能力 | 缺口 | 现状与说明 | 状态 |
|---|---|---|---|---|
| F-01 | `ElDatePicker` | 缺 `Week` / `Quarter` / `MonthRange` 类型 | 目前仅 `Date / DateTime / DateRange / DateTimeRange / Month / Year` | ⬜ |
| F-02 | `ElCarousel` | 无滑动过渡动画 | 按 `Interval` 自动切换，未做过渡动效令牌化 | 🟡 |
| F-03 | `ElAffix` | 仅支持相对目标容器顶部 `Offset` 固钉 | 无底部 / 其他方位与复杂固钉场景 | 🟡 |
| F-04 | `ElDialog` / `ElDrawer` | 无进入动画；Dialog 拖拽无边界钳制；Drawer 无 `with-header` 开关 | 只有 `ClosingDuration` 关闭淡出 | 🟡 |
| F-05 | `ElTable` 树形 | 树形表格仅支持静态子节点，无懒加载 | `ElTableTreeProps` 只有 `ChildrenPath / HasChildrenPath` | ⬜ |
| F-06 | `ElTree` 批量添加 | 逐条 `Nodes.Add` 为 O(n²)（同步重建 `VisibleNodes`） | 已登记到 `docs/PERFORMANCE.md`，建议批量构建数据源 | 🟡 |
| F-07 | `ElTransfer` 条目模板 | 无自定义条目模板（对应 `render-content`） | 仅 `DisplayMemberPath` 数据驱动；虚拟化已开启 | 🟡 |
| F-08 | `ElRate` | 不支持 `colors` / `void-color` 数组 | 颜色统一走主题令牌（按设计取舍） | ➖ |
| F-09 | `ElSegmented` | 无按下态 | `ListBoxItem` 无 `IsPressed` 依赖属性（按设计取舍） | ➖ |
| F-10 | Typography | `copyable`（点击复制）未实现 | `ElText / ElTitle / ElParagraph` 保留原生 `TextBlock` 能力 | ⬜ |
| F-11 | `ElDialog` / 浮层 | 仅关闭淡出，无统一进入动画 | 进入动画留待统一动效规范 | 🟡 |

## 3. i18n 未收口项（仍硬编码中文）

| 编号 | 位置 | 具体文案 / 表现 | 状态 |
|---|---|---|---|
| I-01 | `ElFormItem` 默认校验文案 | 「{label}不能为空 / 长度不合法 / 长度不能少于 / 长度不能超过 / 格式不正确 / 必须是数字 / 不能小于 / 不能大于」 | ⬜ |
| I-02 | `ElImage` | `ErrorText` 默认「加载失败」；预览按钮「上一张 / 下一张 / 放大 / 缩小 / 关闭」 | ⬜ |
| I-03 | `ElTransfer` | 默认标题「列表 1 / 列表 2」、搜索占位「请输入搜索内容」 | ⬜ |
| I-04 | `ElUpload` | 大小超限 / 类型不符 / 上传失败 / BeforeUpload 取消提示 | ⬜ |
| I-05 | 模板无障碍名称 | `ElDialog / ElDrawer / ElMessageBox / ElAlert / ElNotification / ElMessage / ElTag` 的 `AutomationProperties.Name` 仍为中文 | ⬜ |
| I-06 | 语言包范围 | 仅内置 `zh-CN` / `en-US`，其他语言需自建 `ElLocale` | 🟡 |

## 4. 可访问性缺口

| 编号 | 缺口 | 状态 |
|---|---|---|
| A-01 | 仅 10 个主要控件补齐 `AutomationPeer`；其余控件依赖 WPF 基类默认实现 | 🟡 |
| A-02 | `ElTableAutomationPeer` 未实现 `IGridProvider` / `ISelectionProvider` | ⬜ |
| A-03 | `ElMenu` 子项、`ElTree` 节点未细化子对等体与选中 / 展开模式 | ⬜ |
| A-04 | 未做全控件键盘可达 / 读屏审计与自动化回归 | ⬜ |

## 5. 工程与交付缺口

| 编号 | 缺口 | 说明 | 状态 |
|---|---|---|---|
| E-01 | Demo 文档站能力 | 已有示例页与后台管理样例，但「API 表、可复制代码块、Vue → ElPlus 对照」尚未做成页面内文档站（对照仅在 `docs/COMPARISON.md`） | ⬜ |
| E-02 | NuGet 发布 | 包元数据、README、LICENSE、`.snupkg` 已就绪；未发布到源；`SourceLink` 未启用（需 Git 远端） | 🟡 |
| E-03 | 性能基准覆盖 | 已测主题切换 / 解析 / 10k 表格 / 5k 树虚拟化；缺启动耗时、滚动帧率、内存与 Release 对比 | ⬜ |
| E-04 | 截图基线覆盖 | 106 张基线，但未覆盖所有控件的所有状态（禁用 / 加载 / 空态 / 暗色矩阵） | 🟡 |
| E-05 | API 冻结审计 | `docs/MIGRATION.md` 已写；未做一次全量公共 API 清理 / 命名统一审计 | ⬜ |

## 6. 文档同步项

### 已完成（2026-12-24）

| 编号 | 文档 | 处理结果 | 状态 |
|---|---|---|---|
| D-01 | `docs/ROADMAP.md` | M6 状态改为 ✅；B 级范围按实际实现重写（移除 Table 进阶 / Tree 拖拽等已完成项）；M1 Progress 说明与 M5 Tree 拖拽说明同步 | ✅ |
| D-02 | `docs/COMPARISON.md` | §5 重写并指向本清单；同步 #33 Calendar 多视图、#37 Upload `BeforeUpload / BeforeRemove`、#38 Transfer 虚拟化、#42 Image `Lazy` | ✅ |

### 待办

| 编号 | 文档 | 问题 | 状态 |
|---|---|---|---|
| D-03 | `docs/COMPARISON.md` 其余 🟡 条目 | 需随实现变化逐条复核，避免再出现「已实现仍标缺口」 | ⬜ |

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

## 8. 明确不做（登记保留）

- HTML / CSS 层复刻、响应式栅格断点、SSR、Vue 模板语法兼容、浏览器专属动画 / 过渡语义、移动端手势体系、富文本编辑器与 Markdown 组件。
- 布局容器 `Container / Header / Aside / Main / Footer / Row / Col` 不复刻，使用 WPF 原生布局。
- `ElRate` 的 `colors` / `void-color` 数组、`ElSegmented` 按下态：为保持令牌体系与 WPF 控件模型而取舍。

## 9. 更新记录

| 日期 | 变更 |
|---|---|
| 2026-12-24 | 初版：汇总未实现组件、已交付控件能力缺口、i18n / 可访问性 / 工程交付待办、文档同步项、已实现防误判清单与明确不做项 |
| 2026-12-24 | 增补概览统计与建议优先顺序；拆分文档同步项为「已完成 / 待办」；修正控件类数量为 69（含辅助 / 分组控件） |
