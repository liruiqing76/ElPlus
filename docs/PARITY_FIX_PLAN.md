# 对齐审计修复清单（PARITY FIX PLAN）

> 依据：对 M1–M5 全量源码、XAML、模型、测试的只读审计。
> 用法：按编号逐个修复，修复后把状态改为 ✅，并补充对应行为测试；完成后同步 `docs/PARITY.md` 与 `docs/COMPARISON.md`。
> 状态：⬜ 待修 ｜ 🟡 修复中 ｜ ✅ 已修
>
> 进度：P0（H-01～H-10）、P1（M-01～M-23）、P2（L-01～L-07）、补充审计项（M-24～M-50）与收尾项（M-51～M-53）已全部修复并通过测试。
> M6 交付项（ElConfigScope / ElLocale / ElThemeSerializer / NuGet / AutomationPeer / 性能基准 / 文档 / AdminPage）已于 2026-12-24 完成，见 `CHANGELOG.md` v1.0 一节。

## P0 高优先级（功能不工作 / 运行时报错 / 语义错误）

| # | 控件 | 问题 | 修复方向 | 状态 |
|---|---|---|---|---|
| H-01 | Tooltip / Popover / Dropdown | 点击触发依赖冒泡 `MouseLeftButtonUp`，被 `ElButton` 吞掉；键盘触发也被按钮拦截 | 改用 `PreviewMouseLeftButtonUp` / 预检事件或 `AddHandler(..., handledEventsToo:true)`；键盘监听 PreviewKeyDown；补按钮作为触发器的测试 | ✅ |
| H-02 | ElCollapse | 点击标题文字区域无法展开/折叠：`FindItemFromHeader` 遇到 `ContentPresenter` 且 DataContext 为 `ElCollapseItem` 时返回 null | 修正向上查找逻辑，跳过/识别 ContentPresenter 后继续找父容器或直接返回 DataContext 对应项；补标题点击测试 | ✅ |
| H-03 | ElTimeline | `Reverse` 直接改写 `Items`，使用 `ItemsSource` 时抛异常；自定义 `NodeTemplate` 隐藏连接线 | Reverse 改为渲染层倒序（不修改 Items/ItemsSource）；自定义节点只替换节点内容，保留连接线；补 ItemsSource+Reverse 测试 | ✅ |
| H-04 | ElTable | 右固定列 `Canvas.Left` 直接使用 `layout.FixedOffset`，右对齐固定层下多列/横向滚动错位；测试锁定了错误值 | 按固定层宽度换算右固定层内偏移（`FixedOffset - (total - FixedRightWidth)`）；更新旧测试；补多右固定列测试 | ✅ |
| H-05 | ElTable | 树形表格先拍平再排序/过滤，打散父子层级、过滤留下孤立子行 | 排序/过滤在树结构上递归处理并保留祖先链；补树形排序/过滤测试 | ✅ |
| H-06 | ElDatePicker | 年/月标题进入 Year/Month 视图后点年/月格直接提交并关闭，无法下钻；范围模式 DefaultTime 首次点击不生效 | 拆分视图导航与取值逻辑；Year/Month 视图点击只切换视图；范围首次点击应用 DefaultTime；补交互测试 | ✅ |
| H-07 | ElTreeSelect | `ShowCheckbox=true` 且 `Multiple=false` 时复选框永不勾选；键盘 Enter/Space 绕过复选级联；AllowCreate+ShowCheckbox 选择丢失；RemoteMethod 清空原树且结果被本地二次过滤 | 修正 IsChecked 条件；键盘走 ToggleCheck；临时创建节点纳入结果；远程搜索保留原树并跳过本地过滤；补测试 | ✅ |
| H-08 | ElSlider | `StepStrictly` 是空 DP，始终按 Step 取整，语义与 Element Plus 相反 | 拖动按 step，手工输入/外部值仅在 StepStrictly=true 时取整；补测试 | ✅ |
| H-09 | ElDivider | Dashed/Dotted 只设 `StrokeDashArray`，Rectangle 没有 Stroke，线型不可见 | 虚线时改走 Stroke（或使用可虚线 Border 等价方案），保持令牌引用；补视觉属性测试 | ✅ |
| H-10 | ElAlert | `CloseIcon` 与 `CloseTextBlock` 默认都可见，设置 CloseText 后图标与文字叠加 | 默认只显示文字块或按 Content 为 null 切换；补模板可见性测试 | ✅ |

## P1 中优先级（空壳属性 / 未接入模板 / 语义偏离）

| # | 控件 | 问题 | 修复方向 | 状态 |
|---|---|---|---|---|
| M-01 | ElInputNumber | `Placeholder` 已声明但模板未引用 | 模板增加占位 TextBlock 绑定 Placeholder 并在有文本时隐藏 | ✅ |
| M-02 | ElInput | `MinLength` 只存值不校验；清空触发两次 ValueChanged；缺 `clear` 事件/`clear-icon` | 增加最小长度校验/或接入 Form 规则；清空只触发一次；新增 Clear 事件与 ClearIcon | ✅ |
| M-03 | ElSelect | `DefaultFirstOption=false` 仍高亮首项；缺 clear/remove-tag/visible-change 事件与 max-collapse-tags；AllowCreate 与 FilterMethod 冲突 | 修正初始高亮；补事件与 MaxCollapseTags；AllowCreate 优先于 FilterMethod 或明确组合行为 | ✅ |
| M-04 | ElForm | `Inline` 只清 Margin 未横向排布；`form.Rules` 变更不重校验；Disabled=false 覆盖表单项原禁用状态 | Inline 真正横向布局；Rules 变更通知；仅覆盖由表单接管的禁用状态 | ✅ |
| M-05 | Tooltip/Popover/Dropdown | 打开状态下 Placement/ShowArrow/Offset 等变更不重新定位 | 属性变更回调刷新 OverlayOptions/重新定位；补打开后改属性测试 | ✅ |
| M-06 | ElDrawer/Dialog | DestroyOnClose 只丢引用未销毁内容；Drawer AppendToBody 非模态点外关闭失效；Dialog 打开后部分属性不更新 | 关闭时清理内容/重建；修正点击外部判断；打开时刷新选项 | ✅ |
| M-07 | ElMessageBox | AlignCenter 只做水平居中；AlertAsync 文档与返回值不符；InputPattern 非法正则抛异常 | AlignCenter 垂直居中；修正文档/返回值；正则异常转为校验失败 | ✅ |
| M-08 | ElLoading | 局部 Loading 设置 LockScroll 会锁整个窗口滚动；服务式重复 Show 忽略新参数 | 只锁目标滚动容器；重复 Show 更新现有实例 | ✅ |
| M-09 | ElTimePicker | 范围模式 End 可被填成 00:00；DisabledHours/Minutes/Seconds 手工输入可绕过 | 范围补全缺失侧；校验统一走禁用时段 | ✅ |
| M-10 | ElCascader | Options 运行期增删不刷新；Teleported 空 DP；SelectedPath 多选恒空 | 订阅集合变化；Teleported 明确说明/接入；多选路径计算 | ✅ |
| M-11 | ElAutoComplete | 防抖/异步回调竞态，关闭后结果回来重新打开；Suggestions 打开中变更不刷新 | 关闭/清空时递增版本并停计时器；属性变化刷新 | ✅ |
| M-12 | ElUpload | Picture/PictureCard 无预览/删除/重试按钮；拖放不校验 IsEnabled/Accept | 图片列表模板补操作按钮；拖放校验 | ✅ |
| M-13 | ElTransfer | 筛选清空所有勾选；ItemsSource 未订阅集合变化；POCO 无 DisabledMemberPath | 筛选保留勾选；订阅集合变化；支持 DisabledMemberPath | ✅ |
| M-14 | ElColorPicker | ColorFormat 只改显示，Value 始终 hex；ShowAlpha=false 仍保留透明度 | 按 ColorFormat 输出/解析 Value；ShowAlpha 控制 alpha | ✅ |
| M-15 | ElTabs | Lazy 未读取；Content 快照不刷新；SelectedName 可选中禁用面板 | 读取 Lazy/HasLoaded；实时刷新 Content；禁用面板不可选 | ✅ |
| M-16 | ElSteps | 显式 ElStep.Status 被 Active 覆盖 | 仅未显式设置 Status 时由 Active 推导 | ✅ |
| M-17 | ElTree | DefaultCheckedKeys 新增节点时重复应用；DefaultExpandAll 不作用于后续节点；Props 未贯穿 | 默认值只应用一次；新增节点按默认规则处理；统一 NodeKey/Props 取值 | ✅ |
| M-18 | ElBacktop / ElAffix | Backtop 默认未贴右下角；Affix 只支持顶部固定 | 默认对齐右下角；Affix 明确非顶部支持或补实现 | ✅ |
| M-19 | ElCarousel | 无 change 事件；Type=Card 只是平铺缩放 | 新增 Change 事件；Card 改为相邻卡片层叠 | ✅ |
| M-20 | ElPagination | Background 遮蔽基类 Control.Background；Teleported/PopperClass 未接入；Disabled 未禁用 sizes/jumper | 避免遮蔽基类（或明确文档与模板隔离）；接入禁用；Teleported/PopperClass 说明或接入 | ✅ |
| M-21 | ElTable | 表头全选未排除 Selectable=false；展开/树图标点击仍触发 RowClick；ShowOverflowTooltip 未判断溢出；RowStyle 覆盖默认触发器；SummaryMethod 空时不显示合计 | 修正全选统计；拦截展开点击；判断溢出；RowStyle 合并默认样式；汇总行兜底 | ✅ |
| M-22 | ElMenu | 初始 SelectedName 在节点添加前设置失效；再次点击已打开子菜单不关闭；嵌套子菜单关闭父弹层；节点模板相对绑定失效 | 节点添加后应用选中；切换关闭；嵌套弹层管理；模板传 ItemPadding | ✅ |
| M-23 | ElDescriptions / ElBreadcrumb / ElStatistic | ClassName 等元数据未使用；Breadcrumb 项属性后续变更不同步；Statistic 空前后缀/Formatter 异常 | 补齐模板/同步/防御 | ✅ |

## P2 缺失 API / 测试与文档

| # | 控件 | 遗漏 | 状态 |
|---|---|---|---|
| L-01 | ElSelect | `suffix-icon` / `prefix-icon` / `clear-icon` / `max-collapse-tags` | ✅ 新增三个图标 DP 并接入模板；`MaxCollapseTags` 已在 M-03 实现 |
| L-02 | ElSwitch / ElInputNumber | `active-icon` / `inactive-icon`；`decrease-icon` / `increase-icon` | ✅ 四个图标 DP 接入模板并按开关状态切换可见性 |
| L-03 | ElDatePicker / ElTimePicker / ElTimeSelect / ElCalendar | `start/end-placeholder`、`value-format`、`cell-class-name`、`popper-class`、`editable`；Calendar 范围语义 | ✅ 补齐占位/格式/类名/popper-class/editable 属性与 Calendar 单元格类名、范围语义 |
| L-04 | Tooltip/Popover/Dropdown/Dialog/Drawer/MessageBox/Message/Notification/Loading | 缺失的 `persistent/teleported/popper-class/close-icon/onClick/customClass` 等与事件 | ✅ 补齐浮层类名/teleported/persistent/Opened/Closed、Dialog/Drawer CloseIcon、Message/Notification CustomClass/OnClick |
| L-05 | ElTable / ElTree / ElCarousel / ElCollapse | 命令式 API、change 事件、ExpandedNames 双向绑定 | ✅ Table/Tree/Carousel 命令式 API、NodeExpanded/NodeCollapsed、Collapse ExpandedNames 双向绑定 |
| L-06 | 测试 | 大量新增项只断言 DP，补模板触发、点击路径、交互行为测试 | ✅ 新增 P2FixTests 覆盖模板绑定、事件、点击回调与命令式 API |
| L-07 | 文档 | COMPARISON 中 Upload/ColorPicker/Calendar 等过期描述；PARITY 状态按真实结果降级/更新 | ✅ 已同步 COMPARISON 与 PARITY_FIX_PLAN |

## 补充审计项（M-24 ～ M-50）

| # | 控件 | 问题 | 修复方向 | 状态 |
|---|---|---|---|---|
| M-24 | ElInput | 只读模式下密码框仍可输入 | 密码框订阅 `PreviewTextInput` / `PreviewKeyDown`，只读时拦截编辑并保留导航键 | ✅ |
| M-25 | ElInput / ElInputNumber | 内部控件失焦与控件级失焦重复触发 Blur 校验 | 移除内部 TextBox/PasswordBox 的重复校验触发，只提交文本 | ✅ |
| M-26 | ElSelect | `ItemsSource` 为可观察集合时增删不刷新选项 | 订阅 / 退订 `INotifyCollectionChanged`，变更时重建条目并刷新选中显示 | ✅ |
| M-27 | ElSwitch | `Loading=true` 时滑块与状态图标仍显示 | 模板 Loading 触发器隐藏滑块与激活/未激活图标 | ✅ |
| M-28 | ElSlider | `StepStrictly=false` 时键盘与根点击仍强制按步长取整 | 仅 `StepStrictly=true` 且非 Home/End 时取整 | ✅ |
| M-29 | ElSlider | Range 模式先设 Value 再设 EndValue 时值被下压 | 归一化时在 Value 超过 EndValue 时上推 EndValue 并加保护避免重入 | ✅ |
| M-30 | ElRate | 带间距时鼠标命中星级的计算偏移错误 | 用星级容器 `TranslatePoint` 与间距令牌计算单星命中位置 | ✅ |
| M-31 | ElFormItem | Top + InlineMessage 时错误信息与状态图标位置错乱 | 模板 Top 触发器补状态图标定位，并新增组合触发器把错误信息放内容行右侧 | ✅ |
| M-32 | ElRadioGroup / ElCheckboxGroup | 嵌套在容器内的单选/复选项不同步选中状态 | 递归逻辑树收集子项；子项视觉添加时触发同步 | ✅ |
| M-33 | ElCascader | `CheckStrictly=true` 时悬停父节点即选中并关闭 | 严格模式下悬停只展开/懒加载，不选中、不关闭 | ✅ |
| M-34 | ElTreeSelect | 远程搜索关闭后未恢复原树 | 关闭时递增远程版本并把远程基树恢复到 `Nodes` | ✅ |
| M-35 | ElAutoComplete | Enter 无高亮项时错误回退首项 | 仅高亮项为真实选项时选中，否则按 `SelectWhenUnmatched` 处理输入文本 | ✅ |
| M-36 | ElMessage | 点击消息体与关闭按钮事件冲突 | 用 `PreviewMouseLeftButtonUp` 处理消息体点击，区分关闭按钮来源，避免重复触发 `OnClick` | ✅ |
| M-37 | ElNotification | 点击通知体与关闭按钮事件冲突 | 同 M-36 处理通知体与关闭按钮 | ✅ |
| M-38 | ElDialog / ElDrawer | 打开状态下修改遮罩 / Esc / 点击外部 / BeforeClose 不生效 | 属性变更回调刷新 `OverlayOptions` | ✅ |
| M-39 | ElDatePicker | 显示格式优先使用 `ValueFormat` 而非 `Format` | 显示与解析优先使用 `Format`，未设置时回退 `ValueFormat` | ✅ |
| M-40 | ElUploadFile | `LocalPath` / `Response` / `Url` 变更不通知绑定 | 属性变更触发 `PropertyChanged`，路径/URL 变化同步通知 `PreviewUrl` | ✅ |
| M-41 | ElMessageBox | 缺少隐藏图标的选项 | 新增 `ShowIcon`（默认 true）并接入模板图标可见性 | ✅ |
| M-42 | ElDialog / ElDrawer | 不支持自定义标题区域 | 新增 `Header` / `HeaderTemplate` 依赖属性并接入模板 | ✅ |
| M-43 | ElDropdown | 禁用状态未同步到分裂按钮 | `OnApplyTemplate` 与 `Disabled` 变更时同步分裂按钮 `IsEnabled` | ✅ |
| M-44 | ElTabs | `TabPosition=Bottom` 时标签头与内容行高未交换 | 模板 Bottom 触发器交换两行高度（`HeaderRow=*`、`ContentRow=Auto`） | ✅ |
| M-45 | ElCarousel | `Arrow=Hover` 未按悬停显示；清空 `IndicatorTemplate` 未恢复默认模板 | 模板加载时缓存默认模板、监听鼠标进出更新箭头；模板为空时回退默认模板 | ✅ |
| M-46 | ElPagination | 当前页变化时重设每页条数下拉的 `ItemsSource` 导致闪动 | 仅在 `PageSizes` 序列变化时重设 `ItemsSource` | ✅ |
| M-47 | ElBacktop | `Right` / `Bottom` 重置为 NaN 时残留 Margin | 两者均为 NaN 时清除 `Margin` 本地值 | ✅ |
| M-48 | ElCollapse / ElCollapseItem | 手风琴模式与外部直接改 `IsExpanded` / `ExpandedNames` 不同步 | 监听条目展开变化并收敛多余项、回写规范后的 `ExpandedNames`；`Accordion` 切换时收敛 | ✅ |
| M-49 | ElSegmented | 清空 `DisabledMemberPath` 后禁用容器仍保持禁用 | 路径为空时恢复容器 `IsEnabled=true` | ✅ |
| M-50 | ElDescriptions / ElTree / ElTimeline / ElAffix | 条目元数据变更不刷新布局；树手风琴外部展开不收敛；时间线节点模板变更不刷新；Affix 尺寸/布局变化不重算 | 条目属性变更通知并刷新；监听节点展开与手风琴收敛；监听节点模板事件；监听 `SizeChanged` / `LayoutUpdated` 重算位置 | ✅ |
| M-51 | ElTree | 缺少节点拖拽排序 / 跨层级移动 | 新增 `Draggable`、`AllowDrag`、`AllowNodeDrop`、`MoveNode` 与 `NodeDragStart/Enter/Over/Leave/Drop/End` 事件；按目标行上中下判定 Before/Inner/After，禁止拖入自身与后代 | ✅ |
| M-52 | ElProgress | 条纹为静态覆盖层，无流动动画与周期控制 | 新增 `StripedFlow`、`Duration` 与令牌 `ElProgressStripeDuration` / `ElProgressStripeSize`；模板内层条纹层按周期平移循环 | ✅ |
| M-53 | ElInput / 基础控件可访问性 | 自定义输入框无 AutomationPeer，辅助技术无法读写文本 | 新增 `ElInputAutomationPeer`（Edit 控件类型 + `IValueProvider`）；Button / Checkbox / Radio / Switch 复用内置对等体并补测试 | ✅ |

## 执行顺序

1. H-01 ～ H-10 全部修复并补测试。
2. M-01 ～ M-23 按依赖顺序修复。
3. L-01 ～ L-07 补 API、测试与文档。
4. M-24 ～ M-50 补充审计项修复并补 `M24To50FixTests`。
5. M-51 ～ M-53 收尾项修复并补 `RemainingFixTests`，最后 `dotnet build` 0 错 0 警告、`dotnet test` 全绿、Demo 截图验证。
