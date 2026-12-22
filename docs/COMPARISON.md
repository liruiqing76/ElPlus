# ElPlus ↔ Element Plus 对照表（COMPARISON）

> 状态：**M1 骨架 + M2 表单控件已补充**（随每个控件批次增补，M6 收口成完整 API 对照）。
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
| 全局配置 | `ElConfigProvider` | `ElConfig.DefaultSize` 等静态配置，写入已打开窗口根作用域 |
| 浮层 | `Teleport` + `popper` | `OverlayManager`（基于窗口 `AdornerLayer`，库内唯一浮层出口） |

## 3. M1 控件对照

### 3.1 Button / Link

| Element Plus | ElPlus | 状态 |
|---|---|---|
| `<el-button type="primary \| success \| warning \| danger \| info">` | `Type="Default \| Primary \| Success \| Warning \| Danger \| Info"` | ✅ |
| `<el-button text>`（文字按钮） | 未复刻（无 `Text` 布尔属性），需要无底色文字按钮时用 `ElLink` | 🟡 见 §4 #11 |
| `plain` / `round` / `circle` / `loading` | `Plain` / `Round` / `Circle` / `Loading`（加载中显示旋转图标并禁用点击） | ✅ |
| `:icon="Search"` | `Icon="{x:Static icons:ElIcons.Search}"` | ✅ |
| `size` | `Size`（三档；图标边长跟随 `FontSize`） | ✅ |
| `disabled` | `IsEnabled` | ✅ |
| `native-type` | WPF 无表单提交概念，不需要 | 🟡 |
| `<el-link type underline :href>` | `ElLink`：`Type` / `Underline` / `Href` / `Icon` / `RequestNavigate` | 🟡 打开地址由宿主处理，库内不 `Process.Start` |

### 3.2 Typography / 布局

| Element Plus | ElPlus | 状态 |
|---|---|---|
| `<el-text type size bold italic underline truncated>` | `ElText`：`Type` / `Size` / `Bold` / `Italic` / `Underline` / `Truncated` | ✅ |
| `<el-text tag="del">` | 继承 `TextBlock`，改用 `Inlines` / `TextDecorations` 表达 | 🟡 |
| `<el-title level="1..6">` | `ElTitle`：`Level="H1..H6"`（字号 20/18/16/14/13/12） | ✅ |
| `<el-paragraph size truncated>` | `ElParagraph`：`Size` / `Truncated`，默认 `TextWrapping="Wrap"` | ✅ |
| `<el-space direction alignment wrap :size>` | `ElSpace`：`Direction` / `Alignment` / `Wrap` / `Size`（间距走 `ElSpacingSm/Md/Lg`） | ✅ |
| `<el-divider direction content-position>` | `ElDivider`：`Direction` / `ContentPosition` / `Content` | ✅ |
| `Container` / `Header` / `Aside` / `Main` / `Row` / `Col` | 不复刻，直接用 WPF 布局（见下方对照） | 🟡 明确取舍 |

Element Plus 布局 → WPF 布局：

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
| `<el-badge :value :max :is-dot :hidden :show-zero type>` | `ElBadge`：`Value` / `Max` / `IsDot` / `Hidden` / `ShowZero` / `Type`；只读 `DisplayValue` / `IsBadgeVisible` | ✅ |
| `<el-badge>` 直接包裹子元素 | 同；`Content` 为空时徽标居中（`Margin=0`），有内容时右上角叠加 | ✅ |
| `<el-avatar :size :shape :icon :src>` | `ElAvatar`：`Size`（三档）/ `Shape`（Circle / Square）/ `Icon` / `Source` | ✅ |

### 3.4 Card / Alert / Empty / Result

| Element Plus | ElPlus | 状态 |
|---|---|---|
| `<el-card shadow="always \| hover \| never">` + `#header` | `ElCard`：`Shadow` / `Header` / `HeaderTemplate`（`Header` 为 null 时头部整段收起） | ✅ |
| `<el-alert type effect title description show-icon closable center>` | `ElAlert`：`Type` / `Effect`（Light / Dark）/ `Description` / `ShowIcon` / `Closable` / `Center`；`Close` 事件 | 🟡 关闭是 `Visibility=Collapsed`，不是销毁 |
| `<el-empty description :image>` + 默认插槽 | `ElEmpty`：`Description` / `Image` / `Content`（操作区） | ✅ |
| `<el-result icon title sub-title>` + `#extra` | `ElResult`：`Icon`（Success / Warning / Info / Error）/ `Title` / `SubTitle` / `Content` | ✅ |

### 3.5 Progress / Skeleton / Segmented / Icon

| Element Plus | ElPlus | 状态 |
|---|---|---|
| `<el-progress :percentage type stroke-width text-inside status show-text>` | `ElProgress`：`Percentage`（0~100 自动钳制）/ `Type`（Line / Circle / Dashboard）/ `StrokeWidth` / `TextInside` / `Status`（None / Success / Warning / Exception）/ `ShowText`；只读 `DisplayText` | 🟡 `indeterminate` / `striped` 动画未复刻 |
| `<el-progress>` 默认插槽自定义文字 | `Content`（`ContentControl` 内容） | ✅ |
| `<el-skeleton :loading animated :rows :count>` + `#template` | `ElSkeleton`：`Loading`（默认 `false`）/ `Animated` / `Rows` / `Count` / `SkeletonContent` | 🟡 `loading` 默认值与 Element Plus 基础示例不同，见 §4 |
| `<el-skeleton-item variant="p \| text \| h1 \| h3 \| text \| caption \| button \| image \| circle \| rect">` | `ElSkeletonItem`：`Variant`（另含 `H5`，共 10 种） | ✅ |
| `<el-segmented :options v-model :block :size>` | `ElSegmented`：`Items` / `ItemsSource` / `SelectedIndex` / `SelectedItem` / `Block` / `Direction` / `Size`，配 `ElSegmentedItem` | 🟡 按下态未复刻 |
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
| 本地搜索自定义过滤 | 内置按 `Label` 包含匹配，未暴露 `filter-method` 委托 | 🟡 见 §4 #17 |
| 多选标签展示 | `SelectedLabels` + `PART_Tags` 展示，`ClearSelection()` 清空 | ✅ |

**Slider / Rate**

| Element Plus | ElPlus | 状态 |
|---|---|---|
| `<el-slider v-model :min :max :step :disabled size>` | `ElSlider`：`Value` / `Min` / `Max` / `Step` / `Size`；支持拖动、点击定位、方向键 / PageUp / PageDown / Home / End | 🟡 仅单值，见 §4 #20 |
| `<el-rate v-model :max allow-half show-score>` | `ElRate`：`Value` / `Max` / `AllowHalf` / `ShowScore` / `ScoreText` / `Size`；悬停预览、点击、键盘、半星裁切 | 🟡 颜色 / 星形尺寸仅走令牌 |
| 表单集成 | `ElInput` / `ElInputNumber` / `ElRadioGroup` / `ElCheckboxGroup` / `ElSwitch` / `ElSelect` / `ElSlider` / `ElRate` 均实现 `IElFormControl`，可直接作为 `ElFormItem` 内容参与校验与重置 | ✅ |

## 4. 差异与取舍

| # | 差异 | ElPlus 的做法 | 为什么 |
|---|---|---|---|
| 1 | 布局容器（`Container` / `Row` / `Col`）不复刻 | 用 WPF 原生布局，见 §3.2 对照表 | WPF 的 `Grid` / `DockPanel` 表达力足够，复刻 CSS 栅格会变成「四不像」；响应式断点属于不做项 |
| 2 | 事件不自动改状态 | `ElTag` 关闭、`ElAlert` 关闭、`ElLink.Href` 只抛事件 / 地址，由宿主决定移除、导航 | WPF 里控件移除自身是宿主（Panel / 数据模型）的职责，库内越权改树会让 MVVM 失效 |
| 3 | `disabled` 不另设属性 | 一律用 `IsEnabled` | 复用 WPF 原生禁用语义（命中测试、焦点、继承、样式触发器全都现成） |
| 4 | `ElSkeleton.Loading` 默认 `false` | 有 `Content` 就直接显示内容，要骨架请显式 `Loading="True"` | Element Plus 的 `<el-skeleton :rows="3" />` 不写 `loading` 也会显示骨架，但同一棵树里放真实内容时语义会打架；这里选择「不写就不挡内容」 |
| 5 | `ElAlert` 关闭是折叠自身 | `Visibility = Collapsed`，不销毁、不自动移除 | 与 WPF 元素生命周期一致；需要恢复由宿主控制（Demo 的「重置」按钮即此用法） |
| 6 | `ElProgress` 无 `indeterminate` / `striped` | 只做确定性进度 + 状态色；条纹 / 不确定动画留在后续版本 | 这两个特性在桌面端收益低、动效令牌与性能约束要单独定；已在 ROADMAP 标注 |
| 7 | `ElSegmented` 无按下态 | 只有选中 / 悬停 / 禁用 / 选中且禁用四态 | `ListBoxItem` 上没有 `IsPressed` 依赖属性（`ToggleButton` 才有），不为其引入额外状态源 |
| 8 | `ElIcon` 像素尺寸改名 `IconSize` | `Size` 统一三档（`ElSize?`，可继承作用域），显式像素用 `IconSize`（默认 `NaN` = 自动按档位取令牌） | 与全库「一个控件只有一个 `Size` 且走 `ElSizeScope`」一致，避免同一属性兼作枚举与像素 |
| 9 | 文本控件（`ElText` / `ElTitle` / `ElParagraph`）继承 `TextBlock` | 用隐式 `Style`（无模板），保留 `Text` / `Inlines` / `TextWrapping` 等原生能力 | 纯文本没必要套模板，隐式样式即可做到语义色、三档字号、六档标题与截断 |
| 10 | `ElBadge` 允许字符串数值 | `Value` 是 `object`，字符串按数字解析（`"105"` → `99+`），非数字原样显示 | XAML 里 `Value="105"` 传进来是字符串，不解析就丢了 `Max` / `ShowZero` 语义 |
| 11 | `ElButton` 未复刻 `text` 布尔属性 | 只用 `Type` / `Plain` / `Round` / `Circle`；纯文字按钮可暂用 `ElLink` | M1 按钮批次按「type / plain / round / circle / loading / icon / size」验收，`text` 与 `link` 两种文字态留待后续统一设计（避免和 `ElLink` 语义重叠） |
| 12 | 表单规则不是 JS 字符串数组 | 用 `ElFormRule` 对象 / XAML 集合声明；`Validate()` 返回 `ElFormValidateResult` 而不是 reject / 抛异常 | 强类型可被 XAML / 编译器检查；异步校验用 `AsyncValidator` 返回错误文案或 null |
| 13 | `label-position` / `label-width` 类型不同 | `LabelPosition` 用 `ElFormLabelPosition`（Left / Right / Top）枚举，`LabelWidth` 用 `double`（DIP，`NaN` 自适应） | 去掉字符串解析与 `"120px"` 这类 CSS 单位；对齐 WPF 布局单位 |
| 14 | 校验颜色映射不在 C# 中 | 校验结果写入可继承的 `ElValidate.State`，输入控件模板用触发器切换边框令牌；C# 禁止调用 `ElValidate.GetBorderBrush` 等颜色解析方法（守卫锁定） | 保持「状态×类型颜色映射只在 XAML」与主题运行时切换能力 |
| 15 | `ElCheckbox` 半选属性改名 | 使用 `IsIndeterminate`（而非 `Indeterminate`） | `ToggleButton` 已有 `Indeterminate`，同名不同语义会触发 `new` 隐藏警告；改名后在文档与模板统一 |
| 16 | 单选 / 复选组不是带模板的控件 | `ElRadioGroup` / `ElCheckboxGroup` 继承 `Panel` 作为纯布局容器（白名单登记），直接承载 `ElRadio*` / `ElCheckbox*` 子项并同步选中值 | WPF 里组本身不负责绘制，复用布局面板更轻；选中同步与校验请求由组统一转发 |
| 17 | `ElSelect` 本地过滤与远程 | 内置按 `Label` 包含匹配，不提供 `filter-method`；远程通过 `RemoteMethod` 委托返回字符串或 `ElSelectOption` 集合；`DisplayText` 只含已选文本，占位符由独立 `PART_Placeholder` 渲染 | 降低 API 面；远程返回对象可直接保留 `Value`；占位符与已选文本分离避免清空后文本残留 |
| 18 | 文本域复用 `ElInput` | `Type="TextArea"`，高度由三档 `TextAreaMinHeight` 令牌控制，未提供 `rows` / `autosize` | 避免再造一个 `ElTextarea`；WPF `TextBox` 原生多行 + 滚动即可满足核心场景 |
| 19 | IME 组合输入延迟校验 | `ElInput` 用 `TextCompositionManager` 识别组合开始 / 结束，组合期间不触发 Change 校验，结束后再触发 | 中文输入法拼写过程不应触发必填 / 长度误报（行为对齐浏览器 `compositionstart/end`） |
| 20 | `ElSlider` / `ElRate` 精简能力 | `ElSlider` 仅单值（无 range / vertical / stops）；`ElRate` 仅通过令牌控制颜色与星形尺寸，不暴露 `colors` / `void-color` 数组 | 先满足核心交互与表单校验；颜色属性与令牌体系冲突，统一走主题令牌 |
| 21 | 表单重置语义 | `ResetFields()` 恢复各 `IElFormControl` 在首次加载时捕获的初始值并清除校验态，不改写 `Model` 以外的宿主状态 | 与 Element Plus `resetFields` 对齐；Model 双向绑定下控件值恢复会同步回模型属性 |

## 5. 未交付 / 后续里程碑

| 里程碑 | 范围（对应 Element Plus 组件） |
|---|---|
| M3 浮层与反馈 | `ElTooltip`、`ElPopover`、`ElDropdown`、`ElDialog`、`ElDrawer`、`ElMessageBox`、`ElMessage`、`ElNotification`、`ElLoading` |
| M4 复杂录入 | 日期时间类、级联、上传、颜色选择、穿梭框、树选择等（详见 `docs/ROADMAP.md`） |
| M5 数据展示与导航 | `ElTable`、`ElTree`、分页、Tabs、Steps、Menu、Breadcrumb 等（详见 `docs/ROADMAP.md`） |

## 6. 变更记录

| 日期 | 变更 |
|---|---|
| 2026-12-23 | 初版骨架：通用映射、M1 已交付控件（Button / Link / Typography / Space / Divider / Tag / Badge / Avatar / Card / Alert / Empty / Result / Progress / Skeleton / Segmented / Icon）逐项对照、10 条差异说明、未交付清单（占位） |
| 2026-12-23 | M2 表单控件对照：新增 §3.6（Form / FormItem、Input / InputNumber、Radio / Checkbox / Switch、Select、Slider / Rate），差异说明扩至 21 条，未交付清单移除 M2 |
