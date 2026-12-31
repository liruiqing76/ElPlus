# ElPlus ↔ Element Plus 对照表（COMPARISON）

> 状态：**M1 骨架 + M2 表单控件 + M3 浮层与反馈 + M4 复杂录入 + M5 数据展示与导航已补充**（随每个控件批次增补，M6 收口成完整 API 对照）。
> 用途：回答「Element Plus 里这么写，在 ElPlus 怎么写」「为什么某处不一样」。
> 维护规则：新交付控件必须补一行；凡是行为或 API 不能一一对应的，必须写进 §4「差异与取舍」并说明理由。

---

## 1. 怎么读这张表

- **Element Plus 列**：Vue 模板写法（标签 / 关键 props / 插槽 / 事件）。
- **ElPlus 列**：等价的 WPF XAML 或 C# 写法（公共 API 以 XML 文档为准）。
- 状态标记：✅ 行为等价 ｜ 🟡 等价但有差异（见 §4） ｜ ⬜ 未交付（见 §5）。

## 2. 通用映射

| 维度 | Element Plus | ElPlus |
|---|---|---|
| 控件声明 | `<el-button>` | `<el:ElButton>`（`xmlns:el="clr-namespace:ElPlus"`） |
| 默认插槽 | 标签子内容 | 直接写子内容（`ContentControl.Content`），或 `Content="..."` |
| 具名插槽 | `#header` / `#icon` / `#default` | 对应属性 + `XxxTemplate`（如 `ElCard.Header` / `ElCard.HeaderTemplate`、`ElButton.Icon`） |
| 图标 | `<el-icon><Edit /></el-icon>` | `<el:ElIcon Data="{x:Static icons:ElIcons.Edit}" />`，或控件上的 `Icon="{x:Static icons:ElIcons.Edit}"` |
| 双向绑定 | `v-model` | 依赖属性（`BindsTwoWayByDefault` 的那些）+ `{Binding ...}` |
| 事件 | `@click` / `@change` | 路由事件 / CLR 事件（`Click`、`Close`、`CloseEvent`、`SelectionChanged`、`RequestNavigate`） |
| 尺寸 | `size="small \| default \| large"` | `Size="Small \| Default \| Large"`（`ElSize?`，可继承祖先 `el:ElSizeScope.Size` 或全局 `ElConfig.DefaultSize`） |
| 禁用 | `disabled` | `IsEnabled="False"`（WPF 原生，不另设 `Disabled`） |
| 主题色 | CSS 变量 `--el-color-primary` | 语义令牌 `ElBrushPrimary` / `ElColorPrimary`；运行时 `ElTheme.SetPrimaryColor(...)` |
| 暗色模式 | `html.dark` | `ElTheme.SetMode(ElThemeMode.Dark)` |
| 尺寸 / 圆角 / 间距 | `--el-*` 全局 CSS 变量 | 三级令牌：`Primitives.xaml` → 语义令牌 → `ElComponentTokens`（模板只用 `{DynamicResource ...}`） |
| 全局配置 | `ElConfigProvider` | 全局用 `ElConfig`（`DefaultSize` / `DefaultLocale`）；局部用继承式附加属性 `ElConfigScope.Locale` / `ElConfigScope.Theme` 与 `ElSizeScope.Size` |
| 国际化 | `ElConfigProvider :locale` | `ElLocale`（`ZhCN` / `EnUS` / `With(...)`）+ `ElConfig.DefaultLocale` / `ElConfigScope.Locale` |
| 主题 JSON | 手写 CSS 变量 | `ElThemeSerializer.Serialize / Deserialize / Save / Load` |
| 浮层 | `Teleport` + `popper` | `OverlayManager`（基于窗口 `AdornerLayer`，库内唯一浮层出口） |

## 3. M1 控件对照

### 3.1 Button / Link

| Element Plus | ElPlus | 状态 |
|---|---|---|
| `<el-button type="primary \| success \| warning \| danger \| info">` | `Type="Default \| Primary \| Success \| Warning \| Danger \| Info"` | ✅ |
| `<el-button text>`（文字按钮） | `ElButton.Text`（去掉底色与边框的文字按钮样式） | ✅ |
| `plain` / `round` / `circle` / `loading` | `Plain` / `Round` / `Circle` / `Loading`（加载中显示旋转图标并禁用点击） | ✅ |
| `:icon="Search"` | `Icon="{x:Static icons:ElIcons.Search}"` | ✅ |
| `size` | `Size`（三档；图标边长跟随 `FontSize`） | ✅ |
| `disabled` | `IsEnabled` | ✅ |
| `native-type` | WPF 无表单提交概念，不需要 | 🟡 |
| `<el-link type underline :href :target>` | `ElLink`：`Type` / `Underline` / `Href` / `Target` / `Icon` / `RequestNavigate` | 🟡 打开地址由宿主处理，库内不 `Process.Start` |

### 3.2 Typography / 布局

| Element Plus | ElPlus | 状态 |
|---|---|---|
| `<el-text type size bold italic underline truncated copyable>` | `ElText`：`Type` / `Size` / `Bold` / `Italic` / `Underline` / `Truncated` / `Copyable`；`Copy()`、`Copied` 事件 | ✅ |
| `<el-text tag="del">` | 继承 `TextBlock`，改用 `Inlines` / `TextDecorations` 表达 | 🟡 |
| `<el-title level="1..6" copyable>` | `ElTitle`：`Level="H1..H6"`（字号 20/18/16/14/13/12）/ `Copyable`；`Copy()`、`Copied` 事件 | ✅ |
| `<el-paragraph size truncated copyable>` | `ElParagraph`：`Size` / `Truncated` / `Copyable`，默认 `TextWrapping="Wrap"`；`Copy()`、`Copied` 事件 | ✅ |
| `<el-space direction alignment wrap :size>` | `ElSpace`：`Direction` / `Alignment` / `Wrap` / `Size`（间距走 `ElSpacingSm/Md/Lg`） | ✅ |
| `<el-divider direction content-position border-style>` | `ElDivider`：`Direction` / `ContentPosition` / `BorderStyle`（Solid / Dashed / Dotted）/ `Content` | ✅ |
| `Container` / `Header` / `Aside` / `Main` / `Row` / `Col` | `ElContainer` / `ElHeader` / `ElAside` / `ElMain` / `ElFooter` 与 `ElRow` / `ElCol`（`Span` / `Offset` / `Gutter` / 自动换行），底层仍是轻量 WPF 布局包装 | ✅ |

Element Plus 布局 → WPF 布局（也可直接使用上述布局控件）：

| Element Plus | 推荐 WPF 写法 |
|---|---|
| `el-container`（横向 / 纵向） | `Grid`（带行列定义）或 `DockPanel` / `StackPanel` |
| `el-header` / `el-aside` / `el-main` / `el-footer` | `DockPanel.Dock="Top/Left"` + 剩余区域 `Grid`；或 `Grid` 的固定行高列宽 |
| `el-row :gutter` | `Grid.ColumnDefinitions` + 子元素 `Margin`，或 `ElSpace` 的 `Size` 三档间距 |
| `el-col :span="12" :offset="2"` | `Grid.ColumnDefinitions`（`Width="*"` 按比例分配）+ `Grid.Column`；响应式断点不做 |

### 3.3 Tag / Badge / Avatar

| Element Plus | ElPlus | 状态 |
|---|---|---|
| `<el-tag type effect closable round hit>` | `ElTag`：`Type` / `Effect`（Light / Dark / Plain）/ `Closable` / `Round` / `Hit` / `Size` | ✅ |
| `@close` | `Close` 事件 + `Click` 事件；关闭只抛事件，不自动移除（由宿主移除） | 🟡 |
| `<el-badge :value :max :is-dot :hidden :show-zero type :offset>` | `ElBadge`：`Value` / `Max` / `IsDot` / `Hidden` / `ShowZero` / `Type` / `Offset`；只读 `DisplayValue` / `IsBadgeVisible` | ✅ |
| `<el-badge>` 直接包裹子元素 | 同；`Content` 为空时徽标居中（`Margin=0`），有内容时右上角叠加 | ✅ |
| `<el-avatar :size :shape :icon :src :fit :alt>` | `ElAvatar`：`Size`（三档）/ `Shape`（Circle / Square）/ `Icon` / `Source` / `Fit` / `Alt` | ✅ |

### 3.4 Card / Alert / Empty / Result

| Element Plus | ElPlus | 状态 |
|---|---|---|
| `<el-card shadow="always \| hover \| never">` + `#header` | `ElCard`：`Shadow` / `Header` / `HeaderTemplate`（`Header` 为 null 时头部整段收起） | ✅ |
| `<el-alert type effect title description show-icon closable close-text center>` | `ElAlert`：`Type` / `Effect`（Light / Dark）/ `Description` / `ShowIcon` / `Closable` / `CloseText` / `Icon` / `Center`；`Close` 事件 | 🟡 关闭是 `Visibility=Collapsed`，不是销毁 |
| `<el-empty description :image :image-size>` + 默认插槽 | `ElEmpty`：`Description` / `Image` / `ImageSize` / `ImageStretch` / `Content`（操作区） | ✅ |
| `<el-result icon title sub-title>` + `#extra` | `ElResult`：`Icon`（Success / Warning / Info / Error）/ `CustomIcon` / `Title` / `SubTitle` / `Content` | ✅ |

### 3.5 Progress / Skeleton / Segmented / Icon

| Element Plus | ElPlus | 状态 |
|---|---|---|
| `<el-progress :percentage type stroke-width text-inside status show-text :indeterminate :striped :striped-flow :duration :format>` | `ElProgress`：`Percentage`（0~100 自动钳制）/ `Type`（Line / Circle / Dashboard）/ `StrokeWidth` / `TextInside` / `Status`（None / Success / Warning / Exception）/ `ShowText` / `Indeterminate` / `Striped` / `StripedFlow` / `Duration` / `Format`；只读 `DisplayText` | ✅ 条纹流动由模板内层位移循环实现，周期走 `Duration` / 令牌 |
| `<el-progress>` 默认插槽自定义文字 | `Content`（`ContentControl` 内容） | ✅ |
| `<el-skeleton :loading animated :rows :count>` + `#template` | `ElSkeleton`：`Loading`（默认 `false`）/ `Animated` / `Rows` / `Count` / `SkeletonContent` | 🟡 `loading` 默认值与 Element Plus 基础示例不同，见 §4 |
| `<el-skeleton-item variant="p \| text \| h1 \| h3 \| text \| caption \| button \| image \| circle \| rect">` | `ElSkeletonItem`：`Variant`（另含 `H5`，共 10 种） | ✅ |
| `<el-segmented :options v-model :block :size>` | `ElSegmented`：`Options` / `Items` / `ItemsSource` / `SelectedIndex` / `SelectedItem` / `Block` / `Direction` / `Size` / `DisabledMemberPath`，配 `ElSegmentedItem`（含只读 `IsPressed` 按下态） | ✅ |
| `<el-icon :size :color>` | `ElIcon`：`Data` / `Size`（三档）/ `IconSize`（显式像素，默认 `NaN` = 自动）/ `Spin` / `Foreground` | 🟡 像素尺寸改叫 `IconSize` |

### 3.6 M2 表单控件

**Form / FormItem**

| Element Plus | ElPlus | 状态 |
|---|---|---|
| `<el-form :model :rules label-width label-position show-message size>` | `ElForm`：`Model` / `Rules` / `LabelWidth` / `LabelPosition` / `ShowMessage` / `Size`；`LabelPosition` 为 `Left / Right / Top` 枚举，`LabelWidth` 为 DIP 数值 | 🟡 见 §4 #12 / #13 |
| `<el-form-item prop label required show-message :rules>` | `ElFormItem`：`Prop` / `Label` / `Required` / `ShowMessage` / `Value` / `Rules`（`ObservableCollection<ElFormRule>`） | ✅ |
| `rules` 字符串数组（`{ required: true, message: '...' }`） | `ElFormRule`：`Required` / `MinLength` / `MaxLength` / `Pattern` / `Min` / `Max` / `Message` / `Trigger` / `Validator` / `AsyncValidator` | 🟡 用对象 / XAML 集合声明，不是 JS 字符串 |
| `form.validate()` / `validateField()` / `resetFields()` / `clearValidate()` | 同名异步方法，返回 `ElFormValidateResult`（`IsValid` / `Errors` / `GetError(prop)`）；`ResetFields()` / `ClearValidate()` 为同步 | 🟡 不抛校验异常，返回结果对象 |
| `@submit` / 提交 | `await form.Submit()` + `Submitted` 事件（`ElFormSubmitEventArgs`） | ✅ |
| 错误提示 / 校验态边框 | `ElValidate.State`（Error / Success / Warning / Validating，可继承）+ 模板触发器切令牌；`ElFormItem.ShowError` 控制文案显隐 | ✅ |
| 嵌套表单 | 外层 `Validate()` 收集子树内所有 `ElFormItem`，内层表单同样支持独立校验 | ✅ |

**Input / InputNumber**

| Element Plus | ElPlus | 状态 |
|---|---|---|
| `<el-input type="text \| password \| textarea" v-model placeholder clearable show-password maxlength show-word-limit readonly disabled size>` | `ElInput`：`Text` / `Placeholder` / `Type`（`Text / Password / TextArea`）/ `Clearable` / `ShowPassword` / `MaxLength` / `ShowWordLimit` / `Readonly` / `Size` | 🟡 文本域用 `Type="TextArea"`，无 `rows` / `autosize`，见 §4 #18 |
| `prefix-icon` / `suffix-icon` 插槽 | `PrefixIcon` / `SuffixIcon`（`Geometry`，传 `{x:Static icons:ElIcons.Xxx}`） | ✅ |
| `@input` / `@change` / `@blur` | `ValueChanged` 事件 + `ElValidate.ValidateRequestedEvent`（Blur / Change 触发）；IME 组合期间延迟 Change | ✅ |
| `autofocus` | `Autofocus` 属性（加载时聚焦内部输入框） | ✅ |
| `<el-input-number v-model :min :max :step :step-strictly :precision controls-position>` | `ElInputNumber`：`Value`（`double?`）/ `Min` / `Max` / `Step` / `StepStrictly` / `Precision` / `ControlsPosition`（Default / Right）/ `Placeholder` / `Readonly` / `Size`；`Increase()` / `Decrease()`、`ValueChanged` | ✅ |
| 数字框输入非法文本 / 失焦提交 | Enter / 失焦提交并归一化；非法输入还原上次合法值；越界自动钳制 | ✅ |

**Radio / Checkbox / Switch**

| Element Plus | ElPlus | 状态 |
|---|---|---|
| `<el-radio-group v-model>` + `<el-radio :value :label>` | `ElRadioGroup.SelectedValue`（双向）+ `ElRadio`（`Value` / `Content` / `Size`）；组为纯布局 `Panel`，直接放子项 | ✅ |
| `<el-radio-button>` | `ElRadioButton`（继承 `ElRadio`，按钮样式） | ✅ |
| `<el-checkbox v-model :indeterminate>` | `ElCheckbox`（`IsChecked` / `Value` / `IsIndeterminate` / `Size`）；`ElCheckboxGroup.SelectedValues`（`IList?`）+ `SelectionChanged` | 🟡 半选属性名为 `IsIndeterminate`，见 §4 #15 |
| `<el-checkbox-group>` / `<el-checkbox-button>` | `ElCheckboxGroup`（纯布局 `Panel`）+ `ElCheckboxButton` | ✅ |
| `<el-switch v-model active-text inactive-text size>` | `ElSwitch`（`IsChecked` 双向 / `ActiveText` / `InactiveText` / `Size`）；`Checked` / `Unchecked` 继承自 `ToggleButton` | ✅ |

**Select**

| Element Plus | ElPlus | 状态 |
|---|---|---|
| `<el-select v-model :options :multiple :filterable :remote :clearable :placeholder :disabled>` | `ElSelect`：`Options` / `ItemsSource` / `DisplayMemberPath` / `ValueMemberPath` / `SelectedValue` / `SelectedValues` / `Multiple` / `Filterable` / `Remote` / `Clearable` / `Placeholder` / `Size` / `IsEnabled` | ✅ |
| `remote-method` | `RemoteMethod`（`Func<string, Task<IEnumerable?>>`，返回字符串或 `ElSelectOption` 均可） | ✅ |
| `#option` 自定义选项插槽 | `OptionTemplate`（`DataTemplate`，绑定 `ElSelectOption` 的 `Label` / `Value` / `Disabled`） | ✅ |
| 分组选项 | `ElSelectOption.Group`（同组选项自动插入分组标题，标题不可选中） | ✅ |
| 空状态文案 | `EmptyText`（默认 `"无数据"`），无匹配时显示占位项 | ✅ |
| 下拉面板（Teleport + popper） | 统一 `OverlayManager.Show`（AdornerLayer）：`MatchTargetWidth` 同宽、上下翻转、点击外部 / Esc 关闭、焦点回还；`ListBox` + `VirtualizingStackPanel` 虚拟化（500 项不卡顿） | ✅ |
| 本地搜索自定义过滤 | 内置按 `Label` 包含匹配，并提供 `FilterMethod` 委托（参数：关键字、选项） | 🟡 见 §4 #17 |
| 多选标签展示 | `SelectedLabels` + `PART_Tags` 展示，`ClearSelection()` 清空 | ✅ |

**Slider / Rate**

| Element Plus | ElPlus | 状态 |
|---|---|---|
| `<el-slider v-model :min :max :step :disabled size>` | `ElSlider`：`Value` / `Min` / `Max` / `Step` / `Size`；支持拖动、点击定位、方向键 / PageUp / PageDown / Home / End | 🟡 仅单值，见 §4 #20 |
| `<el-rate v-model :max allow-half show-score :colors :void-color :disabled-void-color>` | `ElRate`：`Value` / `Max` / `AllowHalf` / `ShowScore` / `ScoreText` / `Colors` / `VoidColor` / `DisabledVoidColor` / `Size`；悬停预览、点击、键盘、半星裁切；未设置自定义色时走令牌 | ✅ |
| 表单集成 | `ElInput` / `ElInputNumber` / `ElRadioGroup` / `ElCheckboxGroup` / `ElSwitch` / `ElSelect` / `ElSlider` / `ElRate` 均实现 `IElFormControl`，可直接作为 `ElFormItem` 内容参与校验与重置 | ✅ |

### 3.7 M3 浮层与全局反馈

**Tooltip / Popover / Dropdown**

| Element Plus | ElPlus | 状态 |
|---|---|---|
| `<el-tooltip :content placement trigger disabled :show-after :hide-after>` | `ElTooltip`：`Tip`（对应 `content`）/ `Placement`（`OverlayPlacement` 12 方位）/ `Trigger`（`ElOverlayTrigger`）/ `ShowAfter` / `HideAfter` / `Disabled` / `ShowArrow` / `IsOpen`（双向） | 🟡 见 §4 #22 |
| `<el-popover :title :content placement trigger :width>` | `ElPopover`：`Title` / `Body`（对应 `content`）/ `Placement` / `Trigger` / `ShowArrow` / `Disabled` / `IsOpen`（双向） | 🟡 见 §4 #22 |
| `<el-dropdown @command>` + `<el-dropdown-menu>` + `<el-dropdown-item :command :disabled :divided>` | `ElDropdown`：`ItemsSource`（`ElDropdownItem`：`Text` / `Command` / `Disabled` / `Divided` / `Icon` / `Tag`）/ `ItemTemplate` / `Placement` / `Trigger` / `Disabled` / `IsOpen` / `Command` 事件 | 🟡 见 §4 #23 |

**Dialog / Drawer**

| Element Plus | ElPlus | 状态 |
|---|---|---|
| `<el-dialog v-model :title width :fullscreen :close-on-click-modal :close-on-press-escape :show-close :draggable :before-close>` | `ElDialog`：`IsOpen` / `Title` / `DialogWidth`（对应 `width`，DIP）/ `Fullscreen` / `CloseOnClickModal` / `CloseOnPressEscape` / `ShowClose` / `Draggable`（拖拽带窗口边界钳制）/ `Modal` / `BeforeClose`（`Func<Task<bool>>`）；`CloseAsync()`、`Opened` / `Closed` 事件；打开淡入动画走 `ElOverlayEnterDuration` 令牌 | ✅ 见 §4 #22 / #24 / #29 |
| `<el-drawer v-model :title direction size :with-header :close-on-click-modal>` | `ElDrawer`：`IsOpen` / `Title` / `Direction`（`ElDrawerDirection` 四向）/ `Size`（DIP）/ `WithHeader` / `CloseOnClickModal` / `CloseOnPressEscape` / `ShowClose` / `Modal` / `BeforeClose`；`CloseAsync()`、`Opened` / `Closed` 事件；打开淡入动画走 `ElOverlayEnterDuration` 令牌 | ✅ |

**MessageBox / Message / Notification / Loading**

| Element Plus | ElPlus | 状态 |
|---|---|---|
| `ElMessageBox.alert / confirm / prompt`（Promise） | `ElMessageBox.AlertAsync`（`Task<bool>`）/ `ConfirmAsync`（`Task<bool>`）/ `PromptAsync`（`Task<string?>`）+ `ElMessageBoxOptions`（按钮文案 / 类型 / 遮罩与 Esc 关闭 / 输入框初始值与占位 / Owner） | 🟡 见 §4 #25 |
| `ElMessage({ message, type, duration, showClose })` / `ElMessage.success ...` | `ElMessage.Show(ElMessageOptions)` + `Show(string, type, duration)` / `Success` / `Warning` / `Info` / `Error` / `CloseAll(window?)`，返回 `ElMessageHandle`（`Close` / `IsOpen` / `Closed`） | ✅（无 `grouping` / `onClose` 回调） |
| `ElNotification({ title, message, type, position, duration, showClose })` | `ElNotification.Show(ElNotificationOptions)` + `Show` / `Success` / `Warning` / `Info` / `Error` / `CloseAll(window?)`，返回 `ElNotificationHandle`；`Position`：`TopRight / TopLeft / BottomRight / BottomLeft` | ✅（无 `offset` / `dangerouslyUseHTMLString`） |
| `ElLoading.service({ text, fullscreen, target })` / `v-loading` 指令 | `ElLoading.Show(window?, text?)` / `Hide(window?)` 返回 `ElLoadingHandle`；附加属性 `el:ElLoading.IsLoading` + `el:ElLoading.Text` 实现元素级遮罩（等价 `v-loading`） | 🟡 见 §4 #27 |

**浮层基础设施（`OverlayManager`）**

| 能力 | ElPlus 实现 |
|---|---|
| 12 方位 + 自动翻转 + 视口收敛 | `OverlayPlacementCalculator.Place`（纯函数，可单测） |
| 视口定位（Message / Notification / Dialog / Drawer） | `OverlayPlacement.Viewport*` 共 11 个成员 + `OverlayPlacementCalculator.ResolvePlacement` / `ComputeArrowOffset` |
| 箭头随翻转更新 | `OverlayOptions.ShowArrow` + 附加属性 `OverlayManager.ResolvedPlacement` / `ArrowOffset` + `OverlayHandle.ResolvedPlacement` / `PlacementChanged` |
| 焦点陷阱与焦点回还 | `OverlayOptions.FocusTrap` / `RestoreFocus`（模态默认启用），Tab / Shift+Tab 循环、关闭后回还 |
| 关闭前拦截 / 进入与关闭动画 | `OverlayOptions.BeforeClose`（`Func<Task<bool>>`）/ `OpeningDuration`（打开淡入）/ `ClosingDuration`（淡出后触发 `Closed`）；Dialog / Drawer 默认使用 `ElOverlayEnterDuration` 令牌 |
| 元素级覆盖与遮罩 | `OverlayOptions.CoverTarget`（浮层与遮罩只覆盖目标矩形，供 `ElLoading.IsLoading` 使用）；`OverlayOptions.Padding` 按浮层独立留白 |
| 统一出口 | 全部浮层 / 服务只通过 `OverlayManager.Show` / `ShowForWindow` 挂在窗口 `AdornerLayer`，不创建新窗口（守卫测试锁定） |

### 3.8 M4 复杂录入

**日期与时间**

| Element Plus | ElPlus | 状态 |
|---|---|---|
| `<el-date-picker type="date / datetime / daterange / datetimerange / month / year / week / monthrange" :disabled-date :shortcuts :editable :clearable>` | `ElDatePicker`：`Type`（`ElDatePickerType`）/ `Mode`（`ElDatePickerMode`，支持 `Week` / `MonthRange`）/ `Value` + `EndValue`（`DateTime?`）/ `Format` / `DisabledDate` / `Shortcuts`（`ElDateShortcut.Create / CreateRange`）/ `FirstDayOfWeek` / `Editable` / `Clearable` / `IsDropDownOpen` / `Size`；`ValueText` / `HasSelection` / `IsRange`；`ValueChanged` | 🟡 见 §4 #31（`Quarter` 非官方类型，不新增） |
| `<el-time-picker v-model :editable :clearable format>` | `ElTimePicker`：`Value`（`TimeSpan?`）/ `Format`（默认 `HH:mm:ss`）/ `Placeholder` / `Editable` / `Clearable` / `IsDropDownOpen` / `Size`；`DisplayText` / `HasSelection`；`ValueChanged`；面板三列（时 / 分 / 秒）+「此刻 / 确定」 | 🟡 见 §4 #32 |
| `<el-time-select v-model :start :end :step :format>` | `ElTimeSelect`：`Value`（`TimeSpan?`）/ `Start`（09:00）/ `End`（18:00）/ `Step`（00:30）/ `Format`（`HH:mm`）/ `ValueFormat` / `Editable` / `PopperClass` / `Placeholder` / `Clearable` / `IsDropDownOpen` / `Size`；`FormattedValue` / `BuildOptions()` | ✅ |
| `<el-calendar v-model>` | `ElCalendar`：`Value`（`DateTime`，默认 `ElClock.Today`）/ `EndValue` / `DisabledDate` / `FirstDayOfWeek` / `CellClassName` / `DateCellTemplate`；`Cells` / `HeaderText` / `WeekDays` / `ViewDate`；`PreviousMonth` / `NextMonth` / `GoToToday`；`DateSelected` | ✅ |

**复杂选择**

| Element Plus | ElPlus | 状态 |
|---|---|---|
| `<el-cascader :options :props multiple filterable :show-all-levels>` | `ElCascader`：`Options`（`ElCascaderOption`：`Label / Value / Children / IsLeaf / Disabled / Data`）/ `LazyLoad` / `Multiple` / `SelectedValue` / `SelectedValues` / `Separator` / `Filterable` / `FilterText` / `Clearable` / `EmptyText` / `Size`；`DisplayText` / `SelectedLabels` / `SelectedPath` / `HasSelection`；`SelectionChanged` | 🟡 见 §4 #34 |
| `<el-tree-select :data :props multiple filterable :default-expand-all>` | `ElTreeSelect`：`Nodes`（`ElTreeNode`）/ `LoadChildren` / `SelectedValue` / `SelectedValues` / `Multiple` / `Filterable` / `FilterText` / `DefaultExpandAll` / `Clearable` / `EmptyText` / `Size`；`DisplayText` / `SelectedLabels` / `HasSelection`；`SelectionChanged` | 🟡 见 §4 #35 |
| `<el-autocomplete :fetch-suggestions :trigger-on-focus clearable>` | `ElAutoComplete`：`Text` / `Suggestions` / `FetchSuggestions`（`Func<string, Task<IEnumerable?>>`）/ `DisplayMemberPath` / `SelectedItem` / `TriggerOnFocus` / `Clearable` / `IsDropDownOpen` / `Size`；`HasText`；`ValueChanged` / `SuggestionSelected`；异步版本防竞态、防抖与属性实时刷新 | ✅ |

**录入类**

| Element Plus | ElPlus | 状态 |
|---|---|---|
| `<el-upload action drag multiple :auto-upload :limit :before-upload :on-progress :on-success :on-error>` | `ElUpload`：`Transport`（`IUploadTransport`）/ `AutoUpload` / `Multiple` / `Accept` / `MaxSize` / `Limit` / `Drag` / `ShowFileList`；`Files`（`ElUploadFile`：`Name / Size / Status / Progress / Error / Response / Url / IsUploading / IsSuccess / IsFail`）；`AddFile(s)` / `SelectFiles()` / `Submit()` / `SubmitAsync()` / `Abort(file)` / `RemoveFile` / `ClearFiles`；`FilesChanged / UploadSuccess / UploadError / ProgressChanged / Exceed / FileRejected` | 🟡 见 §4 #37 |
| `<el-transfer v-model :data :props filterable>` + `#default` 自定义条目 | `ElTransfer`：`ItemsSource` / `DisplayMemberPath` / `ValueMemberPath` / `DisabledMemberPath` / `ItemTemplate`（自定义条目，对应 `render-content`）/ `TargetValues`（受控 `IList`）/ `LeftTitle` / `RightTitle` / `Filterable`；`LeftItems` / `RightItems`（`ElTransferItem`：`Key / Label / Disabled / IsChecked`）/ `LeftCountText` / `RightCountText`；`Change`；筛选保留勾选并订阅集合变化 | ✅ |
| `<el-color-picker v-model :predefine show-alpha :clearable>` | `ElColorPicker`：`Predefine` / `Value` / `ColorFormat` / `ShowAlpha` / `Clearable` / `Placeholder` / `IsDropDownOpen` / `Size`；`DisplayText` / `HasSelection` / `SwatchBrush` / `PresetOptions`；`ValueChanged`；`ElColorUtil`；按 `ColorFormat` 输出/解析并受 `ShowAlpha` 约束 | ✅ |
| 表单集成 | `ElDatePicker` / `ElTimePicker` / `ElTimeSelect` / `ElCalendar` / `ElCascader` / `ElTreeSelect` / `ElAutoComplete` / `ElColorPicker` 实现 `IElFormControl`，模板绑定 `ElValidate.State` | ✅ |

**基础设施**

| 能力 | ElPlus 实现 |
|---|---|
| 日期面板引擎 | `ElDateEngine`（网格生成 / 范围规范化 / 解析格式化）+ `ElDatePanel`（视图与选中状态机），不依赖 WPF `Calendar` |
| 可注入时钟 | `ElClock.Now / Today / SetProvider`，日期时间控件统一读取，守卫禁止直接使用 `DateTime.Now` |
| 虚拟化下拉 | `ElDropDown` 封装 `OverlayManager` 表面 + `VirtualizingStackPanel` 列表，被时间 / 日期 / 级联 / 树选 / 自动补全 / 颜色控件复用 |
| 树数据 | `ElTreeNode` + `ElTreeData.Flatten / FindByValue / FindPath / ExpandAsync`，与 M5 `ElTree` 共享 |

### 3.9 M5 数据展示与导航

**数据展示**

| Element Plus | ElPlus | 状态 |
|---|---|---|
| `<el-table :data stripe>` + `<el-table-column prop label width min-width align sortable fixed>` + `tree-props` / `lazy` / `load` | `ElTable`：`ItemsSource` / `ShowSelection` / `AutoSort` / `IsLoading` / `EmptyText` / `Stripe` / `SelectedItems` / `TreeProps`（`ChildrenPath / HasChildrenPath / Lazy`）/ `Load` / `Size`；列用 `ElTableColumn`（`Header` / `BindingPath` / `Width` / `MinWidth` / `MaxWidth` / `Alignment` / `Sortable` / `Fixed` / `CellTemplate` / `HeaderTemplate`）；`SortChanged` / `SelectionChanged` / `RowClick`；`SelectAll` / `ClearSelection` / `SetRowSelected`；自动化对等体支持 `IGridProvider` / `ISelectionProvider` | 🟡 见 §4 #41 |
| `<el-pagination v-model:current-page :total :page-size layout :pager-count :hide-on-single-page>` | `ElPagination`：`Total` / `PageSize` / `CurrentPage` / `PagerCount` / `Layout`（`total, sizes, prev, pager, next, jumper`）/ `HideOnSinglePage` / `Disabled` / `PageSizes` / `Size`；`PageCount` / `PagerItems`；`GoTo` / `Next` / `Prev`；`BuildPagerItems` | ✅ |
| `<el-descriptions :column :direction :border>` + `<el-descriptions-item label :span>` | `ElDescriptions`：`Column` / `Direction` / `Border` / `Size`；`ElDescriptionsItem`：`Label` / `Content` / `Span` | ✅ |
| `<el-timeline>` + `<el-timeline-item timestamp type hollow>` | `ElTimeline` + `ElTimelineItem`：`Timestamp` / `Type` / `Hollow` / `Content`；只读 `IsLast` | ✅ |
| `<el-statistic :value :precision prefix suffix>` | `ElStatistic`：`Title` / `Value` / `Precision` / `Prefix` / `Suffix` / `Format`；`FormattedValue`；静态 `FormatValue` | ✅ |
| `<el-collapse v-model accordion>` + `<el-collapse-item name :disabled>` | `ElCollapse`：`Accordion` / `ExpandedNames` / `ExpandedChanged` / `ToggleItem` / `Expand` / `Collapse`；`ElCollapseItem`：`Header` / `Content` / `Name` / `IsDisabled` / `IsExpanded` | ✅ |
| `<el-image :src :preview-src-list fit :preview lazy>` | `ElImage`：`Source` / `PreviewSource` / `Previewable` / `Fit` / `Alt` / `ErrorText` / `Lazy`；只读 `HasError`；预览经 `OverlayManager` 居中模态 | 🟡 见 §4 #42 |

**导航**

| Element Plus | ElPlus | 状态 |
|---|---|---|
| `<el-tabs v-model type tab-position>` + `<el-tab-pane label name disabled>` | `ElTabs`：`Items`（`ElTabPane`）/ `SelectedName` / `Type` / `TabPosition` / `Size`；`ItemHeight` / `ItemPadding` / `SelectedPane`；`SelectPane` | ✅ |
| `<el-breadcrumb separator>` + `<el-breadcrumb-item :to>` | `ElBreadcrumb`：`Separator` / `ItemClick`；`ElBreadcrumbItem`：`Content` / `To` | 🟡 见 §4 #43 |
| `<el-steps :active direction finish-status process-status>` + `<el-step title description>` | `ElSteps`：`Active` / `Direction` / `FinishStatus` / `ProcessStatus`；`ElStep`：`Title` / `Description` / `Status` / `Index` / `Number` / `IsFirst` / `IsLast` | ✅ |
| `<el-menu mode collapse unique-opened default-active>` + `<el-menu-item>` / `<el-sub-menu>` | `ElMenu`：`Mode` / `Collapse` / `SelectedName` / `UniqueOpened` / `Size`；`ItemHeight` / `ItemPadding`；`SelectItem` / `FindItem` / `ToggleSubMenu`；`ElMenuItem`：`Name` / `Title` / `Icon` / `IsDisabled`；`ElSubMenu`：`Name` / `Title` / `Icon` / `IsExpanded` / `Children` | 🟡 见 §4 #44 |
| `<el-tree :data :props show-checkbox check-strictly default-expand-all filter-node-method draggable allow-drop allow-drag>` | `ElTree`：`Nodes`（`ElTreeNode`）/ `VisibleNodes` / `Checkable` / `CheckStrictly` / `DefaultExpandAll` / `Filterable` / `FilterText` / `SelectedValue` / `NodeTemplate` / `LoadChildren` / `Draggable` / `AllowDrag` / `AllowNodeDrop` / `Size`；`SelectedNode` / `CheckedValues` / `NodeHeight`；`SelectNode` / `ExpandNodeAsync` / `ToggleCheck` / `MoveNode` / `AddRange`（批量追加，避免逐条 O(n²) 刷新） | 🟡 见 §4 #45 |
| `<el-backtop :visibility-height :target>` / `<el-affix :offset :target>` | `ElBacktop`：`VisibilityHeight` / `Target` / `ScrollToTop` / `Click`；`ElAffix`：`Offset` / `Target` / `Placement`（`Top` / `Bottom`） | ✅ |
| `<el-carousel :interval :autoplay :loop indicator-position arrow>` | `ElCarousel`：`Items`（`ElCarouselItem`）/ `ActiveIndex` / `Interval` / `Autoplay` / `Loop` / `IndicatorPosition` / `Arrow`；`Next` / `Prev` / `GoTo`；切换淡入时长走 `ElCarouselTransitionDuration` 令牌 | ✅ |
| `<el-mention :options :prefix :split>` | `ElMention`：`Options` / `Prefix` / `Separator` / `Text` / `Placeholder` / `MaxSuggestions` / `Size`；`IsDropDownOpen`；`Select` / `Opened` / `Closed`；候选下拉经 `OverlayManager` | ✅ |
| `<el-splitter layout>` + `<el-splitter-panel>` | `ElSplitter`：`First` / `Second` / `Orientation`（Horizontal / Vertical）/ `Ratio`（双向）/ `MinFirst` / `MinSecond` | ✅ |
| `<el-scrollbar>` | `ElScrollbar`：`Content` / `HorizontalScrollBarVisibility` / `VerticalScrollBarVisibility` / `CanContentScroll`；只读 `HorizontalOffset / VerticalOffset / ScrollableWidth / ScrollableHeight`；`ScrollToTop / Bottom / Left / Right`、`LineUp / Down`、`PageUp / Down`、`ScrollChanged` | ✅ |
| `<el-table-v2>` / `<el-tree-v2>` / `<el-select-v2>` | `ElTableV2` / `ElTreeV2` / `ElSelectV2`：复用各自 V1 虚拟化引擎与令牌化模板，提供 `Data` 属性别名与 V2 控件入口 | ✅ |
| `<el-row>` / `<el-col>` / `<el-container>` / `<el-header>` / `<el-aside>` / `<el-main>` / `<el-footer>` | `ElRow`（`Gutter`）/ `ElCol`（`Span` / `Offset`）/ `ElContainer`（`Direction`）/ `ElHeader` / `ElAside` / `ElMain` / `ElFooter`（尺寸与内边距走布局令牌） | ✅ |
| 主题商店 / Fluent 字体 | `ElThemeStore`（`Themes / Find / TryFind / Apply / Register`）+ 内置 `Fluent` 主题（#0067C0、Segoe UI Variable 字体族、4px 圆角） | ✅ |
| 语言包 | 内置 `zh-CN / zh-TW / en-US / ja-JP / ko-KR / fr-FR / de-DE / es-ES`，`ElLocale.FromName` 支持前缀匹配，仍可用 `ElLocale.With` 扩展 | ✅ |
| 富文本编辑器（扩展） | `ElRichText`：`Text`（纯文本双向）/ `IsReadOnly` / `ShowToolbar` / `Placeholder`；工具栏 H1 / H2 / H3 / 正文、粗体 / 斜体 / 下划线 / 删除线（选中态同步）、列表 / 对齐 / 撤销重做 / 清除格式；`SetHeading()`、`InsertLink()`、`InsertImage()`、`ClearFormatting()`、`ToggleStrikethrough()`、`GetRtf()` / `SetRtf()`、`GetXaml()` / `SetXaml()`、`TextChanged` / `SelectionChanged` | ✅ |
| Markdown 组件（扩展） | `ElMarkdown`：`Source`（双向）/ `Mode`（`Preview` / `Edit` / `Split`）/ `IsReadOnly` / 本地化模式按钮文案；编辑工具栏（H1 / H2 / 粗体 / 斜体 / 行内代码 / 引用 / 列表 / 链接）；渲染标题、段落、粗体、斜体、删除线、行内代码、链接、图片链接、无序 / 有序 / 任务列表、引用、围栏代码块、分隔线与表格 | ✅ |

**基础设施**

| 能力 | ElPlus 实现 |
|---|---|
| 表格引擎 | `ElTableColumn` + `ElTableLayout` 纯函数（列宽 / 固定偏移 / 单元格取值 / 比较）+ `ElTableRowsPanel`（`IScrollInfo` 虚拟化行容器回收）+ `ElTableRow`（主层与左右固定层） |
| 树数据 | `ElTreeNode`（含 `IsChecked` / `IsIndeterminate`）+ `ElTreeData.SetChecked / RecomputeCheckStates / GetCheckedNodes / GetCheckedValues`，`ElTree` 与 `ElTreeSelect` 共享 |

## 4. 差异与取舍

| # | 差异 | ElPlus 的做法 | 为什么 |
|---|---|---|---|
| 1 | 布局容器采用轻量包装而非 CSS 栅格语义 | 已提供 `ElRow / ElCol / ElContainer / ElHeader / ElAside / ElMain / ElFooter`，底层仍映射 WPF 布局，不实现响应式断点 | Element Plus 的 24 栅格主要服务于 Web 断点；WPF 没有浏览器视口模型，提供可绑定 `Span / Offset / Gutter` 的轻量 `Panel / Border` 包装即可，响应式断点仍属不做项 |
| 2 | 事件不自动改状态 | `ElTag` 关闭、`ElAlert` 关闭、`ElLink.Href` 只抛事件 / 地址，由宿主决定移除、导航 | WPF 里控件移除自身是宿主（Panel / 数据模型）的职责，库内越权改树会让 MVVM 失效 |
| 3 | `disabled` 不另设属性 | 一律用 `IsEnabled` | 复用 WPF 原生禁用语义（命中测试、焦点、继承、样式触发器全都现成） |
| 4 | `ElSkeleton.Loading` 默认 `false` | 有 `Content` 就直接显示内容，要骨架请显式 `Loading="True"` | Element Plus 的 `<el-skeleton :rows="3" />` 不写 `loading` 也会显示骨架，但同一棵树里放真实内容时语义会打架；这里选择「不写就不挡内容」 |
| 5 | `ElAlert` 关闭是折叠自身 | `Visibility = Collapsed`，不销毁、不自动移除 | 与 WPF 元素生命周期一致；需要恢复由宿主控制（Demo 的「重置」按钮即此用法） |
| 6 | `ElProgress` 条纹流动 | 提供 `Indeterminate` / `Striped` / `StripedFlow` / `Duration` / `Format`；条纹用令牌化 `DrawingBrush` 覆盖层，`StripedFlow=true` 时由内层位移循环产生流动效果，周期默认取 `ElProgressStripeDuration` 令牌 | 保持视觉全部令牌化，动画只操作模板内层位移变换 |
| 7 | `ElSegmented` 按下态 | `ElSegmentedItem` 新增只读 `IsPressed`（鼠标按下 / 抬起 / 离开 / 失捕获维护），模板增加未选中 / 选中两种按下触发器与 `ElSegmentedPressedOpacity` 令牌 | 在控件自身维护按下状态，避免引入额外 `ToggleButton` 状态源，同时保持令牌化视觉 |
| 8 | `ElIcon` 像素尺寸改名 `IconSize` | `Size` 统一三档（`ElSize?`，可继承作用域），显式像素用 `IconSize`（默认 `NaN` = 自动按档位取令牌） | 与全库「一个控件只有一个 `Size` 且走 `ElSizeScope`」一致，避免同一属性兼作枚举与像素 |
| 9 | 文本控件（`ElText` / `ElTitle` / `ElParagraph`）继承 `TextBlock` | 用隐式 `Style`（无模板），保留 `Text` / `Inlines` / `TextWrapping` 等原生能力 | 纯文本没必要套模板，隐式样式即可做到语义色、三档字号、六档标题与截断 |
| 10 | `ElBadge` 允许字符串数值 | `Value` 是 `object`，字符串按数字解析（`"105"` → `99+`），非数字原样显示 | XAML 里 `Value="105"` 传进来是字符串，不解析就丢了 `Max` / `ShowZero` 语义 |
| 11 | `ElButton` 已补 `Text` / `AutoInsertSpace` | 提供 `Text` 文字按钮与两汉字自动空格；`Color` 自定义任意色、`Tag` 切换 HTML 元素在 WPF 不适用（颜色走令牌、控件类型固定） | 保持令牌唯一外观与 WPF 控件模型；纯文字链接仍可用 `ElLink` |
| 12 | 表单规则不是 JS 字符串数组 | 用 `ElFormRule` 对象 / XAML 集合声明；`Validate()` 返回 `ElFormValidateResult` 而不是 reject / 抛异常 | 强类型可被 XAML / 编译器检查；异步校验用 `AsyncValidator` 返回错误文案或 null |
| 13 | `label-position` / `label-width` 类型不同 | `LabelPosition` 用 `ElFormLabelPosition`（Left / Right / Top）枚举，`LabelWidth` 用 `double`（DIP，`NaN` 自适应） | 去掉字符串解析与 `"120px"` 这类 CSS 单位；对齐 WPF 布局单位 |
| 14 | 校验颜色映射不在 C# 中 | 校验结果写入可继承的 `ElValidate.State`，输入控件模板用触发器切换边框令牌；C# 禁止调用 `ElValidate.GetBorderBrush` 等颜色解析方法（守卫锁定） | 保持「状态×类型颜色映射只在 XAML」与主题运行时切换能力 |
| 15 | `ElCheckbox` 半选属性改名 | 使用 `IsIndeterminate`（而非 `Indeterminate`） | `ToggleButton` 已有 `Indeterminate`，同名不同语义会触发 `new` 隐藏警告；改名后在文档与模板统一 |
| 16 | 单选 / 复选组不是带模板的控件 | `ElRadioGroup` / `ElCheckboxGroup` 继承 `Panel` 作为纯布局容器（白名单登记），直接承载 `ElRadio*` / `ElCheckbox*` 子项并同步选中值 | WPF 里组本身不负责绘制，复用布局面板更轻；选中同步与校验请求由组统一转发 |
| 17 | `ElSelect` 本地过滤与远程 | 内置按 `Label` 包含匹配，并提供 `FilterMethod`（参数：过滤关键字、选项）与 `AllowCreate` 组合；远程通过 `RemoteMethod` 委托返回字符串或 `ElSelectOption` 集合；`DisplayText` 只含已选文本，占位符由独立 `PART_Placeholder` 渲染 | 降低 API 面；远程返回对象可直接保留 `Value`；占位符与已选文本分离避免清空后文本残留 |
| 18 | 文本域复用 `ElInput` | `Type="TextArea"`，高度由三档 `TextAreaMinHeight` 令牌控制，未提供 `rows` / `autosize` | 避免再造一个 `ElTextarea`；WPF `TextBox` 原生多行 + 滚动即可满足核心场景 |
| 19 | IME 组合输入延迟校验 | `ElInput` 用 `TextCompositionManager` 识别组合开始 / 结束，组合期间不触发 Change 校验，结束后再触发 | 中文输入法拼写过程不应触发必填 / 长度误报（行为对齐浏览器 `compositionstart/end`） |
| 20 | `ElSlider` / `ElRate` 能力范围 | `ElSlider` 支持单值 / `Range`、`Vertical`、`Marks`、`ShowStops`、`ShowInput` 与 `StepStrictly`；`ElRate` 支持 `Colors`（`IList<Brush>`）/ `VoidColor` / `DisabledVoidColor`，未设置时走令牌 | 自定义色数组按实例覆盖，默认仍由令牌驱动，兼顾 Element Plus 用法与主题体系 |
| 21 | 表单重置语义 | `ResetFields()` 恢复各 `IElFormControl` 在首次加载时捕获的初始值并清除校验态，不改写 `Model` 以外的宿主状态 | 与 Element Plus `resetFields` 对齐；Model 双向绑定下控件值恢复会同步回模型属性 |
| 22 | 浮层内容属性改名 | `ElTooltip.Tip`（对应 `content`）、`ElPopover.Body`（对应 `content`）、`ElDialog.DialogWidth`（对应 `width`） | WPF `ContentControl.Content` 已表示触发元素（默认插槽）；`FrameworkElement.Width` 已被基类占用，改名避免隐藏基类成员引发绑定歧义 |
| 23 | `ElDropdown` 数据驱动 | 菜单项用 `ItemsSource`（`ElDropdownItem` 集合）+ 可选 `ItemTemplate`，不使用子项控件集合；支持 `SplitButton`（分裂按钮禁用状态同步） | WPF 下拉面板是浮层内容，控件子项会受单一父级约束无法复用；数据驱动便于命令与禁用项绑定，分割线用 `Divided` 表达 |
| 24 | `before-close` 是异步回调 | `BeforeClose` 为 `Func<Task<bool>>`，返回 `true` 才关闭；外部点击 / Esc 走同一守卫，直接 `handle.Close()` 不询问；`CloseAsync()` 返回 `Task<bool>` | 桌面端关闭前常见「未保存确认」；用 `Task<bool>` 替代 Element Plus 的 `done()` 回调，异步流程更直观 |
| 25 | MessageBox 用 Task 而非 Promise | `AlertAsync` / `ConfirmAsync` 返回 `Task<bool>`，`PromptAsync` 返回 `Task<string?>`；点遮罩 / Esc / 关闭按钮统一按取消结果返回（`false` / `null`） | C# 没有 Promise，`Task` 与 `await` 是等价且类型安全的选择；取消语义统一避免 `catch` 分支 |
| 26 | `ElNotification` 位置用枚举 | `Position` 为 `ElNotificationPosition`（`TopRight / TopLeft / BottomRight / BottomLeft`），默认 `TopRight` | 去掉字符串解析，编译期可校验；四角宿主按「窗口 × 位置」分别维护 |
| 27 | `ElLoading` 指令改为附加属性 | 服务式 `ElLoading.Show(window?, text?)`；元素级用 `el:ElLoading.IsLoading` + `el:ElLoading.Text`，遮罩只覆盖目标矩形并阻断其点击 | WPF 无指令机制，附加属性 + `OverlayManager.CoverTarget` 等价于 `v-loading`；同一窗口服务式遮罩只保留一个（重复 `Show` 返回现有句柄） |
| 28 | 浮层定位不依赖第三方库 | 自研 `OverlayPlacementCalculator` + 窗口 `AdornerLayer` 宿主；`OverlayPlacement` 在 12 方位之后追加 `Viewport*` 视口定位成员，`*Edge` 贴边并拉伸交叉轴 | 零第三方依赖约束；`Message / Notification / Dialog / Drawer` 需要不依赖锚点的视口定位，用纯函数覆盖并可直接单测 |
| 29 | 焦点与进入 / 关闭动画 | 模态 / `FocusTrap` 默认启用焦点陷阱并回还焦点；`OpeningDuration` 打开淡入（Dialog / Drawer 默认取 `ElOverlayEnterDuration` 令牌），`ClosingDuration` 控制关闭淡出（默认 0）；`ElDialog` 拖拽用标题栏 `RenderTransform` 并钳制在宿主窗口内容范围内 | 先保证键盘可达性与可测性（Tab 循环、Esc 只关最上层、焦点回还）；淡入淡出与拖拽边界使用令牌化时长，不引入独立窗口或 CSS 过渡语义 |
| 30 | 浮层视觉全部令牌化 | 表面样式放 `Themes/Controls/ElTooltip.xaml` 等 9 个字典；类型配色（Message / Notification / MessageBox 图标与底色）全部由 XAML 触发器按 `ElMessageType` 切换，C# 只负责状态与生命周期 | 满足「状态 × 类型颜色映射不写死在 C#」铁律，主题切换时浮层颜色实时刷新 |
| 31 | `ElDatePicker` 类型与值模型 | `Type` 用 `ElDatePickerType` 枚举（`Date / DateTime / DateRange / DateTimeRange / Month / Year`）；`Mode`（`ElDatePickerMode`）支持 `Week` / `MonthRange`；`Quarter` 非 Element Plus 官方类型，不新增；范围用 `Value` + `EndValue`（`DateTime?`）而非字符串数组；`Format` 可选（缺省按类型取默认格式）；范围反向选择自动规范化；非法手工输入回退到当前值 | 强类型、可绑定、可在 XAML 中编译期校验；`DateTime?` 直接兼容 WPF 绑定与 `ElForm` 模型；反向范围规范化与 Element Plus 行为一致 |
| 32 | 时间控件值类型 | `ElTimePicker` / `ElTimeSelect` 的 `Value` 为 `TimeSpan?`；`ElTimePicker` 面板三列为虚拟化列表并提供「此刻 / 确定」；`ElTimeSelect` 按 `Start / End / Step` 生成选项 | 时间与日期解耦，避免无关日期部分干扰；`TimeSpan` 是 .NET 原生时间类型；面板列数固定，虚拟化保证 60 项流畅滚动 |
| 33 | `ElCalendar` 视图 | `Value` 为 `DateTime`（默认 `ElClock.Today`），只读 `Cells / HeaderText / WeekDays / ViewDate`，支持月 / 年 / 十年视图（`ElCalendarView`）与 `PreviousMonth / NextMonth / GoToToday`、键盘方向键 / PageUp / PageDown | 复用 `ElDatePanel` 的视图状态机，保持与 `ElDatePicker` 一致的键盘与选中语义 |
| 34 | `ElCascader` 选项与搜索 | 选项为 `ElCascaderOption` 对象树；懒加载通过 `LazyLoad` 委托返回子项；`Filterable` 按全路径 Label 包含匹配并平铺叶子；多选以 `SelectedValues` 受控列表 + `Separator` 拼接显示 | 对象树便于携带业务数据；`Task` 委托符合 C# 异步习惯；全路径匹配让用户能按父级名称定位子项；多选受控列表与 `ElForm` 兼容 |
| 35 | `ElTreeSelect` 复用树数据 | 节点为 `ElTreeNode`（与 M5 `ElTree` 共享模型）；`LoadChildren` 懒加载；过滤保留匹配项及其祖先链；支持 `ShowCheckbox` 与 `CheckStrictly` 复选级联 | 共享模型与扁平化算法避免 M5 重复造轮子；复选状态由 `ElTreeData` 统一计算 |
| 36 | `ElAutoComplete` 建议来源 | 静态 `Suggestions` 按 Label 忽略大小写过滤；异步 `FetchSuggestions` 返回 `Task<IEnumerable?>` 并以版本号丢弃过期结果；`DisplayMemberPath` 映射对象；打开中属性变化实时刷新；无自定义插槽 | WPF 无插槽概念，数据驱动 + 模板即可；版本号防乱序是异步联想常见竞态，必须内建 |
| 37 | `ElUpload` 传输抽象 | 库内定义 `IUploadTransport` 接口，不耦合 HTTP 客户端；`Files` 为 `ElUploadFile` 集合（含 `Status / Progress / Error / Url / Response`）；校验 `MaxSize / Limit / Accept / IsEnabled` 并触发 `FileRejected / Exceed`；支持 `BeforeUpload / BeforeRemove` 钩子；Picture / PictureCard 列表提供预览、删除、重试操作 | 零第三方依赖铁律；注入式传输便于测试与 Demo 内存实现；状态直接挂在文件模型上便于模板绑定 |
| 38 | `ElTransfer` 受控值模型 | `ItemsSource` + `DisplayMemberPath / ValueMemberPath / DisabledMemberPath` 映射业务对象并订阅集合变化；`ItemTemplate` 支持自定义条目（对应 `render-content`，数据上下文为 `ElTransferItem`）；`TargetValues` 为受控 `IList`（双向）；条目模型 `ElTransferItem`；禁用项不可勾选与移动；筛选保留勾选；列表已开启虚拟化 | 与 WPF 数据绑定习惯一致；受控 `IList` 可同步回宿主模型；禁用语义复用条目模型，避免在模板里写条件；自定义条目走 WPF `DataTemplate` |
| 39 | `ElColorPicker` 能力范围 | 预设色板（`Predefine`，默认 20 色）+ HSV 拾色面板（饱和度 / 明度 / 色相）+ HEX 输入 + `ColorFormat` 输出/解析 + `ShowAlpha` 控制透明度 + `ShowEyedropper` 吸管 + 清空 | 颜色编辑与取色交互按 Element Plus 对齐，颜色值仍以字符串格式输出 |
| 40 | 日期时间可注入时钟与键盘路径 | 所有日期时间控件通过 `ElClock` 取「今天 / 此刻」；面板键盘事件用 `PreviewKeyDown` 在 `OverlayManager` 浮层内处理；纯键盘可完成日期 / 时间 / 范围选择与提交 | 测试与截图可固定时间、不依赖本机时区与当前日期；浮层在 AdornerLayer 不经过控件隧道，必须在面板侧监听预览键盘事件 |
| 41 | `ElTable` 列定义方式 | 列用 `ElTable.Columns` 集合中的 `ElTableColumn` 模型声明（`BindingPath` / `Width` / `MinWidth` / `MaxWidth` / `Alignment` / `Sortable` / `Fixed` / `CellTemplate` / `HeaderTemplate`）；不使用嵌套 `<el-table-column>` 子项 | WPF 表格列是布局与数据模型，不是可视子项；模型集合可被 `ElTableLayout` 纯函数直接计算并单测，模板列仍可自定义 |
| 42 | `ElImage` 预览范围 | 点击经 `OverlayManager` 居中模态预览，支持 `PreviewSourceList` 多图、`InitialIndex`、`Infinite` 循环、缩放（`ZoomRate` / `MinScale` / `MaxScale`）、`HideOnClickModal`、`Lazy` 延迟加载，Esc / 点击外部 / 关闭按钮退出 | 预览核心能力与 Element Plus 对齐，统一复用浮层系统 |
| 43 | `ElBreadcrumb` 点击事件 | 条目只抛 `ItemClick`（携带 `ElBreadcrumbItem` 与 `To`），库内不做路由或 `Process.Start` | 与 `ElLink` 一致：导航由宿主决定，库保持与具体路由框架解耦 |
| 44 | `ElMenu` 子菜单与折叠 | 垂直 / 水平 / 折叠三态；子菜单展开态由 `ElSubMenu.IsExpanded` 管理，弹出经 `OverlayManager`，不使用 WPF `ContextMenu`；`SelectedName` 受控 | 遵循浮层唯一出口铁律；`ContextMenu` 是独立窗口且样式不可令牌化；受控选中便于与路由同步 |
| 45 | `ElTree` 能力与过滤 | 勾选级联 + 半选由 `ElTreeData` 状态机完成，`CheckStrictly` 关闭级联；`FilterText` 为本地 Label 包含匹配并保留祖先链；`LoadChildren` 异步懒加载；支持节点拖拽（`Draggable` / `AllowDrag` / `AllowNodeDrop` / `MoveNode`）与 `NodeDrag*` / `NodeDrop` 事件；`AddRange` 批量追加根节点并只重建一次可见列表 | 与 `ElTreeSelect` 共享数据算法；拖拽按目标行上中下判定 Before / Inner / After，并禁止拖入自身与后代；批量接口避免逐条 `Nodes.Add` 的 O(n²) 刷新 |
| 46 | `ElCarousel` 动效与 `ElAffix` 方位 | 轮播切换使用淡入过渡（时长走 `ElCarouselTransitionDuration` 令牌，默认 300ms，可置 0 关闭），卡片模式保留相邻卡片层叠缩放；`ElAffix` 支持 `Placement="Top / Bottom"`（`ElAffixPlacement`），底部固钉按视口底部钳制平移 | 淡入过渡在模板内用 WPF 动画实现且时长令牌化，不引入 CSS 滑动语义；底部固钉用视口高度与元素底边差值钳制，不改写布局 |

## 5. 未交付 / 后续里程碑

> 完整清单（含编号、优先级、已知取舍与防误判清单）见 [`docs/BACKLOG.md`](BACKLOG.md)。

| 类别 | 范围摘要 |
|---|---|
| 已补齐组件（2026-12-24） | 第一批：`ElPopconfirm`、`ElButtonGroup`、`ElInfiniteScroll`、`ElInputTag`、`ElAnchor`、`ElWatermark`、`ElTour`；收尾批：`ElMention`、`ElSplitter`、`ElScrollbar`、`ElTableV2 / ElTreeV2 / ElSelectV2`、`ElRow / ElCol / ElContainer / ElHeader / ElAside / ElMain / ElFooter`（Demo 页「补齐 · Popconfirm / Anchor 等」与「现代 · 布局 / 滚动条 / V2」） |
| 持续 / 外部依赖项 | NuGet 已发布至 1.4.0；SourceLink 已启用并随包发布符号包；全状态截图矩阵持续补充（当前 WPF 136 张 / WinForms 42 张 / QtCpp 58 张 / ElQT 32 张基线，另有微信示例 1 张；2026-12-31 四套风格主题与主题页细节批次后实测） |
| 已收尾能力 | 浮层进入淡入、Dialog 拖拽边界钳制、Drawer `WithHeader`、Carousel 淡入过渡、Table 树形懒加载、Tree `AddRange`、Transfer `ItemTemplate`、Typography `Copyable`、Table 网格 / 选择自动化模式、Menu / Tree 子对等体、Demo 文档站、启动 / 滚动 / 内存基准、API 文档审计测试、`ElAffix` 底部固钉、`ElRate` 自定义色、`ElSegmented` 按下态、`Fluent` / `Material` / `Carbon` / `Nord` / `Catppuccin` 等 13 套内置主题与 `ElThemeStore`、8 套内置语言包、`ElRichText` 富文本编辑器、`ElMarkdown` Markdown 渲染 |
| 不属于 WPF / 本库范围 | HTML/CSS 层复刻、响应式栅格断点、SSR、Vue 模板语法兼容、浏览器专属动画 / 过渡语义、移动端手势体系（详见 `docs/BACKLOG.md` §8）；`ElDatePicker` 的 `Quarter` 非 Element Plus 官方类型 |
| WPF / Windows 原生扩展（独立模块，非 Element Plus 对齐项） | `ElWindow` / `ElWindowService`（独立顶层窗口）、`ElSystemMessage`（Win32 系统消息框）、`ElSystemNotification`（Windows 系统通知）；不经过 `OverlayManager`，不监听系统事件，详见 `docs/STANDARDS.md` §3 / §5.6 |

## 6. 变更记录

| 日期 | 变更 |
|---|---|
| 2026-12-23 | 初版骨架：通用映射、M1 已交付控件（Button / Link / Typography / Space / Divider / Tag / Badge / Avatar / Card / Alert / Empty / Result / Progress / Skeleton / Segmented / Icon）逐项对照、10 条差异说明、未交付清单（占位） |
| 2026-12-23 | M2 表单控件对照：新增 §3.6（Form / FormItem、Input / InputNumber、Radio / Checkbox / Switch、Select、Slider / Rate），差异说明扩至 21 条，未交付清单移除 M2 |
| 2026-12-23 | M3 浮层与反馈对照：新增 §3.7（Tooltip / Popover / Dropdown、Dialog / Drawer、MessageBox / Message / Notification / Loading、OverlayManager 基础设施），差异说明扩至 30 条，未交付清单移除 M3 |
| 2026-12-23 | M4 复杂录入对照：新增 §3.8（DatePicker / TimePicker / TimeSelect / Calendar、Cascader / TreeSelect / AutoComplete、Upload / Transfer / ColorPicker、日期引擎 / 可注入时钟 / 虚拟化下拉 / 树数据基础设施），差异说明扩至 40 条，未交付清单移除 M4 |
| 2026-12-23 | M5 数据展示与导航对照：新增 §3.9（Table / Pagination / Descriptions / Timeline / Statistic / Collapse / Image、Tabs / Breadcrumb / Steps / Menu / Tree / Backtop / Affix / Carousel、表格引擎 / 树数据基础设施），差异说明扩至 46 条，未交付清单移除 M5 |
| 2026-12-24 | 同步已实现能力：Progress 条纹流动、Select `FilterMethod`、Slider Range / Vertical / Marks / ShowStops / ShowInput、Dropdown SplitButton、TreeSelect 复选、ColorPicker HSV / 吸管、Image 多图预览与缩放、Tree 拖拽排序；新增收尾项 M-51～M-53 |
| 2026-12-24 | M6 完成：重写 §5 未交付清单并指向 `docs/BACKLOG.md`；同步 Calendar 多视图、Upload `BeforeUpload / BeforeRemove`、Transfer 虚拟化、Image `Lazy` 等已实现项；登记 M6 交付（ElConfigScope / ElLocale / ElThemeSerializer / NuGet / AutomationPeer / 性能基准 / AdminPage） |
| 2026-12-24 | BACKLOG 第一批补齐：新增 ElPopconfirm / ElButtonGroup / ElInfiniteScroll / ElInputTag / ElAnchor / ElWatermark / ElTour；i18n 收口（表单校验、图片、穿梭框、上传、无障碍名称） |
| 2026-12-24 | BACKLOG 全量收尾：新增 ElMention / ElSplitter 对照；同步 Typography Copyable、Transfer ItemTemplate、Dialog 拖拽钳制与进入淡入、Drawer WithHeader、Carousel 淡入过渡、DatePicker Week / MonthRange、Table 树懒加载与自动化模式、Tree AddRange 与子对等体；§5 重写为明确不做 / 持续项 / 已收尾能力 |
| 2026-12-24 | 二次收尾：原「明确不做」中 WPF 可实现项全部补齐——ElScrollbar、ElTableV2 / ElTreeV2 / ElSelectV2、布局容器 7 件套、Fluent 主题与 ElThemeStore、ElAffix 底部固钉、ElRate 自定义色、ElSegmented 按下态、8 套内置语言包；§5 移除「明确不做」组件项，仅保留非 WPF 范围与持续 / 外部依赖项 |
| 2026-12-24 | 三次收尾：新增 ElRichText（RichTextBox 工具栏 + RTF 往返）与 ElMarkdown（FlowDocument 渲染）对照；§5 将富文本 / Markdown 移出「不属于 WPF 范围」并列入已收尾能力 |
| 2026-12-24 | 四次收尾：ElRichText 增强标题 / 链接 / 图片 / Xaml 序列化 / 工具栏选中态同步；ElMarkdown 增强预览 / 编辑 / 分屏、编辑工具栏、任务列表、删除线、表格、分隔线与图片链接 |
| 2026-12-24 | WPF 原生能力：新增 `Native/` 模块（`ElWindow / ElWindowService`、`ElSystemMessage`、`ElSystemNotification`），在 §5 注明非 Element Plus 对齐项 |
