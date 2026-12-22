# 更新日志（CHANGELOG）

> 格式参照 Keep a Changelog；版本号与 `docs/ROADMAP.md` 的里程碑对应（M0 → v0.1，M1 → v0.2 …）。
> 每个里程碑关闭时追加一节：新增 / 变更（含破坏性变更）/ 修复 / 已知取舍。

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
