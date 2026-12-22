# M1 变更说明（v0.2）· 基础控件与控件开发流水线

> 发布：2026-12-23 ｜ 区间：M0（v0.1）→ M1（v0.2） ｜ 代码位置：`D:\code\ElPlus`
> 配套文档：[ROADMAP](ROADMAP.md) · [STANDARDS](STANDARDS.md) · [COMPARISON](COMPARISON.md) · [CHANGELOG](../CHANGELOG.md)
> 本文面向「M1 到底改了什么、怎么看图、怎么迁移、还差什么」；逐条明细仍以 CHANGELOG 与 COMPARISON 为准。

![M1 截图基线总览](../artifacts/m1-contact-sheet.png)

---

## 1. 一页速览

| 指标 | M0 基线 | M1 结束 | 变化 |
|---|---|---|---|
| 控件类（`Controls/*.cs`） | 1（`ElIcon`） | **20** | +19 个新控件 + `ElIcon` 增强 |
| 测试（`dotnet test`） | 91 | **211** | +120（出口要求 ≥60，2 倍达成） |
| 截图基线（`artifacts/shots`） | 13 张 | **49 张** | +36 张（12 个 Demo 页 × 浅色/深色/紧凑） |
| 构建 | 0 错 0 警 | **0 错 0 警** | 守卫测试持续生效 |
| 破坏性变更 | — | **1 处** | `ElIcon.Size` 拆分为 `Size`（三档）+ `IconSize`（像素） |
| Demo 页面 | 4 页 | **16 页** | 新增 11 个控件页 + 1 个组合样例 |

一句话：M1 把 M0 的「地基」变成了**可批量产控件的流水线**——统一尺寸机制、一条命令出控件三件套、规范变成可执行守卫、每个控件都有测试与双主题实拍。

---

## 2. 机制层新增（比控件更值钱的部分）

### 2.1 Size 三档统一

- 控件 `Size`（`ElSize?`）与 `ElSizeScope.Size` 是**同一条可继承依赖属性**，取值顺序：控件自身 → 祖先作用域 → `ElConfig.DefaultSize`。
- `ElSizeScope.AddOwner` 现有三种登记方式：

| 重载 | 用途 |
|---|---|
| `AddOwner(Type)` | 普通控件（模板触发器消费尺寸令牌） |
| `AddOwner(Type, bool affectsMeasure)` | 自绘 `Panel`（如 `ElSpace`），尺寸变化触发重排 |
| `AddOwner(Type, PropertyChangedCallback)` | 需要在代码里按档位重算几何的控件（如 `ElIcon` 的 `EffectiveSize`） |

### 2.2 控件脚手架 `tools/ElPlus.Scaffold`

一条命令生成控件三件套（`Controls/ElXxx.cs`、`Themes/Controls/ElXxx.xaml`、`tests/ElPlus.Tests/ElXxxTests.cs`）并自动登记到 `Foundation.xaml`。`ElTag` 是首个用脚手架生成、验证流程的控件。

### 2.3 规范落到守卫里（`StandardsGuardTests`）

禁止颜色字面量、禁止 `StaticResource` 引令牌、硬编码字号/圆角/内边距/边距/边框粗细一律拦截（全 0 值放行）、尺寸触发器只允许引用同后缀组件令牌、三档令牌必须成组（`Small/Default/Large`）、`Foundation.xaml` 双向合并、无模板控件必须进白名单（当前仅 `ElSpace`，写明理由）。

---

## 3. 交付控件（20 个类）

| 批次 | 控件 | 基类 | 关键 API / 能力 |
|---|---|---|---|
| 1 | `ElButton` | `Button` | `Type`（Default/Primary/Success/Warning/Danger/Info）、`Plain`、`Round`、`Circle`、`Loading`、`Icon`、`Size` |
| 1 | `ElLink` | `Button` | `Type`、`Underline`、`Href`、`Icon`、`RequestNavigate`（库内不发导航） |
| 3（试点） | `ElTag` | `ContentControl` | `Type`、`Effect`（Light/Dark/Plain）、`Closable`、`Round`、`Hit`、`Close` 事件 |
| 2 | `ElText` | `TextBlock` | 隐式样式：`Type`（6 种语义色）、`Size`、`Bold`、`Italic`、`Underline`、`Truncated` |
| 2 | `ElTitle` | `TextBlock` | 隐式样式：`Level`（H1–H6 → 20/18/16/14/13/12） |
| 2 | `ElParagraph` | `TextBlock` | 隐式样式：`Size`、`Truncated`，默认 `TextWrapping=Wrap` |
| 3 | `ElSpace` | `Panel` | 自绘布局：`Direction`、`Alignment`、`Wrap`、`Size`（间距走 `ElSpacingSm/Md/Lg`）；无模板，登记守卫白名单 |
| 3 | `ElDivider` | `ContentControl` | `Direction`（Horizontal/Vertical）、`ContentPosition`、`Content` |
| 3 | `ElBadge` | `ContentControl` | `Value`、`Max`（默认 99）、`ShowZero`、`Hidden`、`IsDot`、`Type`；只读 `DisplayValue` / `IsBadgeVisible` |
| 3 | `ElAvatar` | `ContentControl` | `Size`（24/40/56）、`Shape`（Circle/Square）、`Icon`、`Source` |
| 4 | `ElCard` | `ContentControl` | `Header` / `HeaderTemplate`、`Shadow`（Always/Hover/Never）；`Header` 为 null 时头部整段收起 |
| 4 | `ElAlert` | `ContentControl` | `Type`（Success/Warning/Info/Error）、`Effect`（Light/Dark）、`Description`、`ShowIcon`、`Closable`、`Center`、`Close` 事件 |
| 4 | `ElEmpty` | `ContentControl` | `Description`（默认「暂无数据」）、`Image`、`Content`（操作区） |
| 4 | `ElResult` | `ContentControl` | `Icon`（Success/Warning/Info/Error）、`Title`、`SubTitle`、`Content` |
| 5 | `ElProgress` | `ContentControl` | `Percentage`（自动钳制 0~100）、`Type`（Line/Circle/Dashboard）、`StrokeWidth`、`TextInside`、`Status`（None/Success/Warning/Exception）、`ShowText`、`Content`；只读 `DisplayText` |
| 5 | `ElSkeleton` | `ContentControl` | `Loading`（默认 false）、`Animated`、`Rows`、`Count`、`SkeletonContent`；脉动时长读 `ElSkeletonPulseDuration` |
| 5 | `ElSkeletonItem` | `Control` | `Variant` 10 种：P / Text / Caption / H1 / H3 / H5 / Button / Circle / Image / Rect |
| 5 | `ElSegmented` | `ListBox` | 复用 Selector：`Items` / `ItemsSource` / `SelectedIndex` / `SelectedItem`、`Block`、`Direction`（Horizontal/Vertical）、`Size`；ItemsPanel 自动切 StackPanel / UniformGrid |
| 5 | `ElSegmentedItem` | `ListBoxItem` | 自定义容器：`Size` / `Direction` 由父级同步，四态（选中/悬停/禁用/选中且禁用） |
| 6 | `ElIcon`（增强） | `Control` | `Data`、`Size`（三档，可继承组织作用域）、`IconSize`（显式像素，默认 `NaN`）、只读 `EffectiveSize`、`Spin`（不可见自动停表） |

配套：`ElComponentTokens.cs` 新增 Card / Divider / Space / Typography / Badge / Avatar / Alert / Empty / Result / Progress / Skeleton / Segmented / Icon 等组件的令牌（尺寸全部三档成组）；`Foundation.xaml` 注册全部新样式字典；`Primitives.xaml` 新增动效时长令牌（`ElDurationFast` / `ElDurationBase` / `ElDurationSlow` 与别名 `ElIconSpinDuration`、`ElSkeletonPulseDuration`）。

> 注：`Controls/` 下另有 `ElForm` / `ElFormItem` 已起 M2 骨架（尚未注册进 `Foundation.xaml`、未接 Demo 与测试），属 M2 进行中，不计入 M1 的 20 个控件类。

---

## 4. 破坏性变更与迁移

**唯一破坏性变更**：`ElIcon.Size` 由 `double`（像素）改为 `ElSize?`（三档，走 `ElSizeScope` 继承）；原像素语义改名 `IconSize`。

| 场景 | 迁移前 | 迁移后 |
|---|---|---|
| 指定像素尺寸 | `<el:ElIcon Data="..." Size="20" />` | `<el:ElIcon Data="..." IconSize="20" />` |
| C# 指定像素 | `new ElIcon { Size = 20 }` | `new ElIcon { IconSize = 20 }` |
| 跟随全局 / 祖先三档 | 不支持 | `Size="Small"` 或祖先 `ElSizeScope.Size`，查 `ElIconSizeSmall/Default/Large` = 14/16/18 |
| 读实际生效边长 | `icon.Size` | `icon.EffectiveSize`（只读，`IconSize` > 档位令牌 > 16） |

仓库内已全量迁移：9 个控件样式共 11 处（Alert / Avatar / Button / Empty / Link / Progress / Result / SkeletonItem / Tag）、Demo 3 处、测试 4 个文件。`docs/STANDARDS.md` §15 已登记本条破坏性变更与替代方案。

---

## 5. 修复

| 缺陷 | 现象 | 修法 |
|---|---|---|
| `ElAlert` 关闭按钮图标不可见 | 底色 `Border` 写了 `Opacity="0"`，而 `Opacity` 作用于整棵子树，包在里面的 × 图标被一起隐藏（布局断言抓不到） | 改为底色层与图标层分离，hover 只改底色层；补断言「图标往上不存在 `Opacity <= 0` 的祖先」 |
| `ElBadge` 字符串数值丢失语义 | XAML 里 `Value="105"` 传到 `object` 属性是字符串，未按数字解析 → `Max`（`99+`）与 `ShowZero` 失效 | `TryGetNumber` 用 `InvariantCulture` 解析数字字符串；补 `"105"` → `"99+"`、`"0"`+`ShowZero=False` 隐藏两条测试 |
| `ElSpace` 换行 / 对齐测试用例不严谨 | 断言 Stretch 结果却给子元素定了显式宽高；容器同宽导致换行条件不成立 | 仅改测试（规格化子元素尺寸 / 容器收窄），控件逻辑未改 |

---

## 6. 已知取舍（未复刻项）

完整清单见 `docs/COMPARISON.md` §4，与 M1 相关的 6 条：

1. **`ElProgress` 无 `indeterminate` / `striped`** —— 只做确定性进度 + 状态色，条纹/不确定动画留后续版本（桌面端收益低，动效令牌与性能约束需单独定）。
2. **`ElSegmented` 无按下态** —— `ListBoxItem` 没有 `IsPressed` 依赖属性，不为其引入额外状态源；保留选中 / 悬停 / 禁用 / 选中且禁用四态。
3. **`ElSkeleton.Loading` 默认 `false`** —— 与 Element Plus「不写 loading 也显示骨架」的基础示例不同：这里选择「不写就不挡内容」。
4. **`ElButton` 无 `text` 布尔属性** —— 纯文字按钮暂用 `ElLink`，避免与 `ElLink` 语义重叠。
5. **关闭类事件不自动改状态** —— `ElTag` / `ElAlert` 的关闭只抛事件或折叠自身，不自动移除元素，由宿主决定（MVVM 友好）。
6. **布局容器不复刻** —— `Container` / `Row` / `Col` 等用 WPF 原生 `Grid` / `DockPanel` + `ElSpace` 表达，不做 CSS 栅格与响应式断点。

---

## 7. 截图基线（49 张）

- 拍摄方式：`src/ElPlus.Demo/bin/Debug/net9.0-windows/ElPlus.Demo.exe --screenshot artifacts/shots`（离屏渲染，逐页 × 主题实拍，每张 1164 × 761）。
- 总览拼图：`artifacts/m1-contact-sheet.png`，可用 `python tools/contact_sheet.py` 重新生成。
- 命名规则：`<编号>-<页面>-<状态>.png`，状态为 `light` / `dark` / `compact`（特殊页另有 `purple` / `rounded` / `high-contrast` 等）。
- 下表文件名均可点击查看原图（相对路径 `../artifacts/shots/`）。

### 7.1 M0 基线（01–13，13 张，保持不变）

| 编号 | 文件 | 页面 / 状态 |
|---|---|---|
| 01 | [01-overview-light.png](../artifacts/shots/01-overview-light.png) | 总览 · 浅色 |
| 02 | [02-overview-dark.png](../artifacts/shots/02-overview-dark.png) | 总览 · 深色 |
| 03 | [03-theme-light.png](../artifacts/shots/03-theme-light.png) | 主题 · 浅色 |
| 04 | [04-theme-purple.png](../artifacts/shots/04-theme-purple.png) | 主题 · 紫色主题 |
| 05 | [05-overlay-top-start.png](../artifacts/shots/05-overlay-top-start.png) | 浮层 · 顶左定位 |
| 06 | [06-overlay-left-flip.png](../artifacts/shots/06-overlay-left-flip.png) | 浮层 · 左翻转移位 |
| 07 | [07-overlay-modal.png](../artifacts/shots/07-overlay-modal.png) | 浮层 · 模态遮罩 |
| 08 | [08-icons-light.png](../artifacts/shots/08-icons-light.png) | 图标 · 浅色 |
| 09 | [09-icons-dark.png](../artifacts/shots/09-icons-dark.png) | 图标 · 深色 |
| 10 | [10-theme-compact.png](../artifacts/shots/10-theme-compact.png) | 主题 · 紧凑 |
| 11 | [11-theme-rounded.png](../artifacts/shots/11-theme-rounded.png) | 主题 · 圆角 |
| 12 | [12-theme-high-contrast.png](../artifacts/shots/12-theme-high-contrast.png) | 主题 · 高对比 |
| 13 | [13-theme-high-contrast-dark.png](../artifacts/shots/13-theme-high-contrast-dark.png) | 主题 · 高对比深色 |

### 7.2 M1 新增（14–49，36 张）

| 页面 / 控件 | 浅色 | 深色 | 紧凑 | 编号 |
|---|---|---|---|---|
| Button | [14-components-light.png](../artifacts/shots/14-components-light.png) | [15-components-dark.png](../artifacts/shots/15-components-dark.png) | [16-components-compact.png](../artifacts/shots/16-components-compact.png) | 14–16 |
| Tag | [17-tag-light.png](../artifacts/shots/17-tag-light.png) | [18-tag-dark.png](../artifacts/shots/18-tag-dark.png) | [19-tag-compact.png](../artifacts/shots/19-tag-compact.png) | 17–19 |
| Link | [20-link-light.png](../artifacts/shots/20-link-light.png) | [21-link-dark.png](../artifacts/shots/21-link-dark.png) | [22-link-compact.png](../artifacts/shots/22-link-compact.png) | 20–22 |
| Typography（Text / Title / Paragraph） | [23-typography-light.png](../artifacts/shots/23-typography-light.png) | [24-typography-dark.png](../artifacts/shots/24-typography-dark.png) | [25-typography-compact.png](../artifacts/shots/25-typography-compact.png) | 23–25 |
| Space / Divider | [26-layout-light.png](../artifacts/shots/26-layout-light.png) | [27-layout-dark.png](../artifacts/shots/27-layout-dark.png) | [28-layout-compact.png](../artifacts/shots/28-layout-compact.png) | 26–28 |
| Badge / Avatar | [29-badge-avatar-light.png](../artifacts/shots/29-badge-avatar-light.png) | [30-badge-avatar-dark.png](../artifacts/shots/30-badge-avatar-dark.png) | [31-badge-avatar-compact.png](../artifacts/shots/31-badge-avatar-compact.png) | 29–31 |
| Card / Alert | [32-card-alert-light.png](../artifacts/shots/32-card-alert-light.png) | [33-card-alert-dark.png](../artifacts/shots/33-card-alert-dark.png) | [34-card-alert-compact.png](../artifacts/shots/34-card-alert-compact.png) | 32–34 |
| Empty / Result | [35-empty-result-light.png](../artifacts/shots/35-empty-result-light.png) | [36-empty-result-dark.png](../artifacts/shots/36-empty-result-dark.png) | [37-empty-result-compact.png](../artifacts/shots/37-empty-result-compact.png) | 35–37 |
| Progress | [38-progress-light.png](../artifacts/shots/38-progress-light.png) | [39-progress-dark.png](../artifacts/shots/39-progress-dark.png) | [40-progress-compact.png](../artifacts/shots/40-progress-compact.png) | 38–40 |
| Skeleton | [41-skeleton-light.png](../artifacts/shots/41-skeleton-light.png) | [42-skeleton-dark.png](../artifacts/shots/42-skeleton-dark.png) | [43-skeleton-compact.png](../artifacts/shots/43-skeleton-compact.png) | 41–43 |
| Segmented | [44-segmented-light.png](../artifacts/shots/44-segmented-light.png) | [45-segmented-dark.png](../artifacts/shots/45-segmented-dark.png) | [46-segmented-compact.png](../artifacts/shots/46-segmented-compact.png) | 44–46 |
| 组合样例 · 表单卡片 + 按钮组 | [47-composite-light.png](../artifacts/shots/47-composite-light.png) | [48-composite-dark.png](../artifacts/shots/48-composite-dark.png) | [49-composite-compact.png](../artifacts/shots/49-composite-compact.png) | 47–49 |

> 组合样例（M1 出口条件）：左侧 `ElCard(Shadow=Always)` 表单（`ElText` 标签 + 输入框 + `ElSegmented` 范围 + 可关闭 `ElAlert` + `ElDivider` + `ElSpace` 右对齐按钮组），右侧 `ElCard` 进度摘要（`ElAvatar` + `ElProgress` + 状态文字 + 三枚 `ElTag`）；按钮与进度条真实联动。

![组合样例 · 浅色](../artifacts/shots/47-composite-light.png)

### 7.3 截图目录的额外残留（未删，待确认）

`artifacts/shots` 目录下目前除 49 张有效基线外，还躺着：

- 2 张已废弃的旧命名截图：`42-skeleton-segmented-dark.png`、`43-skeleton-segmented-compact.png`（Skeleton 与 Segmented 拆页前的合并页版本，内容与 41–43 重复）；
- 5 个 `.miora` 副产物：`14-components-light.miora`、`15-components-dark.miora`、`17-tag-light.miora`、`18-tag-dark.miora`、`20-link-light.miora`。

它们不在 `ScreenshotRunner` 步骤表里，重新截图也不会刷新。按「删前确认」原则没有动手；确认后可一并清理，清理后目录正好 49 个 png。

---

## 8. 验证与复现

```powershell
cd D:\code\ElPlus
dotnet build ElPlus.sln -v q                                   # 0 个警告 0 个错误
dotnet test tests/ElPlus.Tests/ElPlus.Tests.csproj -v q        # 211 / 211 通过（M0 91 + M1 120）
src\ElPlus.Demo\bin\Debug\net9.0-windows\ElPlus.Demo.exe --screenshot artifacts\shots   # 退出码 0，49 张，1164×761
python tools\contact_sheet.py                                  # 重生成 artifacts/m1-contact-sheet.png
```

M1 出口条件核对：

- [x] 控件数 ≥ 12–15 → 实际 20 个类（19 新增 + `ElIcon` 增强）
- [x] 每个控件 `Size` 三档生效（含祖先作用域继承）
- [x] 守卫测试就位并随规范同步
- [x] 测试净增 ≥ 60 → 实际 +120
- [x] 组合样例可跑（表单卡片 + 按钮组）
- [x] 0 错 0 警

---

## 9. 文档与配套变更

| 文件 | 变更 |
|---|---|
| `docs/COMPARISON.md` | 新建：通用映射、M1 16 个控件逐项对照、11 条差异与取舍、布局对照、未交付里程碑 |
| `CHANGELOG.md` | 新建：v0.1（M0）+ v0.2（M1）两节 |
| `docs/STANDARDS.md` | §5.1 Selector 复用与容器同步；§5.2 三档 vs 显式像素；§5.3 隐式样式 / 白名单 / `AddOwner(affectsMeasure)` / `MultiTrigger` / 单一 `ContentPresenter` / `Opacity=0` 分层；§5.4 动画时长令牌；§15 登记 `ElIcon.Size` 破坏性变更 |
| `docs/ROADMAP.md` | M1 标记 ✅ 完成，批次 6 打勾，追加逐批变更记录 |
| `AGENTS.md` | 文件地图与延伸阅读补 `COMPARISON` / `CHANGELOG` / 本文 |
| `tools/contact_sheet.py` | 新建：把 49 张截图拼成带标签的总览图（本文件顶图） |

---

## 10. 下一步（M2 · v0.3 表单控件与校验体系）

按 `docs/ROADMAP.md`：先落校验引擎 + 选择类浮层基座，再按批次推进 `ElForm` / `ElFormItem` → `ElInput` / `ElInputNumber` → `ElRadio*` / `ElCheckbox*` / `ElSwitch` → `ElSelect` → `ElSlider` / `ElRate`。

---

## 变更记录

| 日期 | 变更 |
|---|---|
| 2026-12-23 | 初版：M1 收尾后整理，含 20 个控件类清单、1 处破坏性变更与迁移表、3 项修复、6 条已知取舍、49 张截图完整索引与总览拼图、验证命令与出口条件核对 |
