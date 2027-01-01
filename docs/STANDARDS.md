# ElPlus 开发规范（STANDARDS）

> 本文是 `AGENTS.md` 的展开版，规定 ElPlus 的架构边界、令牌体系、控件开发流程与代码风格。
> **冲突时以更严格的条款为准**；需要例外就在文末「变更记录」登记，不要悄悄绕过。

---

## 1. 目标与边界

- **做什么**：Element Plus 风格的 WPF 控件库。API 与交互行为对齐 Element Plus，让 Vue 使用者能直接找到对应物（`ElButton` ↔ `el-button`，`Disabled/Loading/Type/Round/Circle` 等）。
- **不做什么**：
  - 不做 DOM / CSS / Vue 响应式的机械翻译；WPF 没有 CSS 级联，没有浏览器布局引擎，行为等价即可。
  - 不做响应式断点、SSR、Infinite Scroll 这类浏览器专属能力。需要"触底加载"时用命令 / 事件形式。
  - 不承担业务逻辑；组件不认识任何业务模型。
- **拿来就能用**：`App.xaml` 合并一次 + `ElTheme.Apply()`，零额外配置即可用；Demo 应用是正式交付物的一部分，不是随手写的试验场。
- **参照物优先级**：官方 Element Plus 行为/文档 > 本规范 > 个人偏好。对某处行为拿不准时，以 Web 版 Element Plus 当前行为为准，并在 Demo 注释里注明依据。

---

## 2. 技术基线

| 项 | 规定 |
|---|---|
| 目标框架 | .NET 侧：`ElPlus.Wpf` / `ElPlus.Demo` / `ElPlus.DiaryDemo` / `ElPlus.WeChatDemo` / `ElPlus.WinForms.Demo` 为 `net9.0-windows`；`ElPlus.Core` / `ElPlus.WinForms` 双目标 `net9.0`（WinForms 为 `net9.0-windows`）+ `net48`（2026-12-26 P2-3 拍板，兼容层见 `Compat/ElCompat.cs`，0 运行时依赖）；`tests/ElPlus.WinForms.Tests` 同为 `net9.0-windows;net48` 双目标（2026-12-27 P2-4，CI 两个 TFM 都跑全量测试）。Qt 侧：`ElPlus.Qt` 为 Python 3 + PySide6；`ElPlus.QtCpp` 为 Qt 6 + C++17（MinGW / Ninja 验证） |
| 语言 | C# `LangVersion=latest`，`Nullable=enable`，`ImplicitUsings=enable`（见 `Directory.Build.props`）；C++17（`ElPlus.QtCpp`）；Python 3.10+ 类型注解 + `from __future__ import annotations` |
| UI 框架 | WPF（`UseWPF=true`）、WinForms（`UseWindowsForms=true` GDI+ 自绘）、Qt 6 / PySide6 原生自绘；不做 WinUI / Avalonia 交叉编译 |
| 程序集 / 工程 | .NET：`ElPlus.Core`、`ElPlus.Wpf`（程序集 `ElPlus`）、`ElPlus.WinForms`、4 个 Demo（`ElPlus.Demo` / `ElPlus.WinForms.Demo` / `ElPlus.DiaryDemo` / `ElPlus.WeChatDemo`）；测试：`ElPlus.Tests`、`ElPlus.WinForms.Tests`、`ElPlus.DiaryDemo.Tests`、`ElPlus.Mcp.Tests`（xUnit）。Qt：`src/ElPlus.Qt`（`elqt` Python 包，`tests/ElPlus.Qt.Tests` unittest）、`src/ElPlus.QtCpp`（静态库 `ElPlusQt` / alias `ElPlus::Qt`，3 套 QtTest）。ElDiary 已迁出为仓库外同级独立 CMake 项目（本机 `D:\code\ElDiary`，相对本仓库 `../ElDiary`，仅依赖 `ElPlusQt`，不在本仓库 CI 中构建）。工具：`ElPlus.IconGen` / `ElPlus.Scaffold` / `ElPlus.ApiGen` / `ElPlus.Mcp` |
| 依赖 | 库本身 **0 运行时依赖**；编译期分析器/源生成仅 `Microsoft.CodeAnalysis.PublicApiAnalyzers` 4.14.0 与 `PolySharp` 1.15.0（均 `PrivateAssets="all"`，不随包传递）；测试 xUnit 家族（+ Qt 侧 unittest / QtTest）；不引入 UI 控件库/DI 容器/序列化库；`ElPlus.Qt` 仅 Python 标准库 + PySide6；`ElPlus.QtCpp` 库仅 Qt 6 官方模块（Core / Gui / Widgets / Svg）+ C++ 标准库（ElDiary 应用另用官方 `Qt6::Sql` / `Qt6::PrintSupport`） |
| 许可 | 库 MIT；图标来自 `@element-plus/icons-svg 2.3.2`（MIT），`assets/icons/LICENSE` 必须保留 |
| 文档生成 | `GenerateDocumentationFile=true`；`CS1591` 已豁免（保护成员 / 重写方法不逐个写文档），但**所有 public 成员必须有中文 XML 文档**——由 `tests/Shared/ElDocumentationGuard.cs` 与两套测试工程的 `DocumentationGuardTests` 机械校验（反射枚举公共成员 → 查 `*.xml` 的 `<member>` 条目，漏写即测试失败） |

---

## 3. 架构分层与依赖方向

```
Controls/ ──▶ Base/ , Overlay/ , Theme/ , Icons/          （控件可依赖全部下层）
Overlay/  ──▶ Base/ , Theme/                              （浮层可用令牌/尺寸；不依赖具体控件）
Native/   ──▶ Base/ , Theme/                              （WPF / Windows 原生能力；不依赖 Controls/Overlay）
Base/     ──▶ Theme/（只读令牌与配置）                     （不依赖 Controls/Overlay/Native）
Theme/    ──▶ Icons/ 以外的任何层                          （主题体系不认识任何具体控件类型）
Icons/    ──▶ （零依赖，纯生成数据）

ElPlus.Core（net9.0;net48，纯 .NET，无 WPF / WinForms 依赖）
   ├── ElPlus（WPF 渲染层，引用 Core）
   └── ElPlus.WinForms（WinForms GDI+ 渲染层，引用 Core，不引用 WPF）

Qt 侧（独立实现，不引用 .NET 程序集；共享数据由 tools/elqt_export.py 从 .NET / XAML 源导出）：
   ├── ElPlus.Qt（PySide6 / Python；浮层唯一出口 ElOverlayManager）
   └── ElPlus.QtCpp（Qt 6 / C++17 静态库 ElPlusQt；浮层唯一出口 ElOverlayManager）
```

- **反向依赖禁止**：`Theme/` 里出现 `ElButton` 之类具体控件名 = 违规；`Base/` 引用 `Overlay/` = 违规；`Controls/` 引用 `Native/` = 违规。
- **Demo / Tests 只消费 public API**；`InternalsVisibleTo` 只给 `ElPlus.Tests`，Demo 不能使用 internal。
- 跨控件复用的能力放 `Base/` 或 `Overlay/`，不靠继承某个具体控件来复用。
- **WPF / Windows 原生能力单独放 `Native/`**：`ElWindow` / `ElWindowService`（独立顶层窗口，支持 Owner / 模态 / 局部主题语言尺寸）、`ElSystemMessage`（Win32 `MessageBoxW`）、`ElSystemNotification`（任务栏托盘气泡系统通知）；它们不经过 `OverlayManager`，也不监听系统事件。

| 目录 | 放什么 | 不放什么 |
|---|---|---|
| `Controls/` | 控件类：依赖属性、状态、命令、事件 | 颜色、尺寸字面量、模板构建代码 |
| `Theme/` | `ElPalette`、`ElThemeDefinition`、`ElThemeEngine`、`ElThemes`、`ElTheme`、`ElTokenRef`、`ElComponentTokens` | 具体控件的样式逻辑 |
| `Themes/` | 所有 XAML：令牌、样式、模板 | C# 行为 |
| `Base/` | `ElSize` / `ElSizeScope` / `ElValidate` / `ElConfig` | 单个控件专用属性 |
| `Overlay/` | 定位计算、Adorner 宿主、层级/关闭策略 | 具体弹层的业务内容 |
| `Native/` | WPF / Windows 原生能力：`ElWindow`、`ElSystemMessage`、`ElSystemNotification` | Element Plus 对齐层的控件与浮层 |
| `Icons/` | `ElIcons.g.cs`（生成物）、`ElIcons.cs`（门面） | 手写 Geometry 数据 |

---

## 4. 令牌体系规范（最高优先级）

### 4.1 三级令牌

| 级别 | 定义位置 | 键名示例 | 谁可以引用 |
|---|---|---|---|
| ① Primitive（与主题无关的尺子） | `Themes/Primitives.xaml` | `ElFontSizeBase`、`ElCornerRadiusBase`、`ElControlHeightDefault`、`ElSpacingMd`、`ElDurationBase`、`ElShadowLight`、`ElFontFamily` | 主题覆盖、组件令牌别名、通用样式 |
| ② Semantic（语义色） | `ElPalette` 推导，引擎写入 `ElColor*` / `ElBrush*` | `ElBrushPrimary`、`ElBrushPrimaryLight9`、`ElBrushTextRegular`、`ElBrushBorderLight`、`ElBrushBgOverlay`、`ElBrushDanger` | **控件模板与控件代码只用这一级颜色** |
| ③ Component（组件级） | `ElComponentTokens.cs` | `ElButtonHeightDefault`、`ElButtonRadius`、`ElInputPadding`、`ElPopupShadow` | 对应组件的模板 / 样式 |

### 4.2 键名命名

- **颜色语义令牌**（不含 `ElBrush` / `ElColor` 前缀部分）：
  - 语义色：`Primary`、`Success`、`Warning`、`Danger`、`Info`，每个推导 `Light3/5/7/8/9`、`Dark2`（如 `PrimaryLight9`、`DangerDark2`）；
  - 中性色：`TextPrimary`、`TextRegular`、`TextSecondary`、`TextPlaceholder`、`TextDisabled`、`Border`、`BorderLight`、`BorderLighter`、`BorderExtraLight`、`Fill`、`FillLight`、`FillLighter`、`FillExtraLight`、`BgPage`、`BgBase`、`BgOverlay`、`DisabledBg`、`DisabledText`、`DisabledBorder`、`Mask`、`Overlay`、`White`、`Black`。
  - 完整集合以 `ElPalette` 实际输出为准（`ElThemeTests` 有完整性断言）。**新增语义色必须同时改 AddType/AddNeutrals、文档与测试。**
- **Primitive 标量**：`El{类别}{档位}`，档位用 `ExtraSmall/Small/Base/Medium/Large/ExtraLarge` 或 `Xs/Sm/Md/Lg/Xl/Xxl` 或 `Small/Default/Large`。新令牌必须落在已有档位体系里，不新造同义档位。
- **组件令牌**：`El{组件}{属性}`，可选后缀 `Small/Default/Large` 或状态名。如 `ElButtonHeightSmall`、`ElButtonFontWeight`、`ElPopupRadius`。组件名用单数。
- 所有令牌键以 `El` 开头、大驼峰、无下划线、无中文。

### 4.3 定义与引用规则

1. **新令牌只能定义在两处**：`Primitives.xaml`（全局尺子）或 `ElComponentTokens.cs`（组件令牌）。写进主题的 `TokenOverrides` 却未定义 = 引擎抛「未知令牌」。
2. **组件令牌优先写别名**：
   ```csharp
   ["ElButtonRadius"] = Ref("ElCornerRadiusBase"),
   ["ElButtonHeightDefault"] = Ref("ElControlHeightDefault"),
   ```
   只有当某尺寸与全局体系无关（如纯图标尺寸、装饰常量）才写字面量，并在注释说明理由。
3. **引用一律 `DynamicResource`**：
   ```xml
   <!-- 对 -->
   <Border Background="{DynamicResource ElBrushBgBase}"
           CornerRadius="{DynamicResource ElButtonRadius}"
           Padding="{DynamicResource ElButtonPaddingDefault}"/>
   <!-- 错（换主题不刷新） -->
   <Border Background="{StaticResource ElBrushBgBase}" CornerRadius="4"/>
   ```
   例外：`{StaticResource}` 用于**非令牌资源**（样式键 `ElPopupSurface`、控件模板自身、`x:Static` 图标字段、`CacheMode` 等）；`{TemplateBinding ...}` 用于绑定控件自身的依赖属性。
4. **控件代码（C#）不允许 `Color.FromRgb` / `Brushes.*` / 十六进制颜色**。需要颜色时只能：
   - 在模板里用 `DynamicResource`；
   - 或者通过 `FindResource` / 附加属性状态由模板触发器消费（见 5.4）。
5. **禁止把令牌值快照进静态字段**（如 `static readonly Brush Primary = ...`）：换主题后快照就过期了。要读当前值就实时读 `ElTheme.Palette` 或 `try FindResource`，且不得缓存。
6. **状态色不得在 C# 里分支取 Brush 写回控件属性**。正确做法：控件暴露状态（枚举 / `ElValidate.State` / `IsXxx`），模板用 Trigger / VisualState 切换 `DynamicResource`。`ElValidate.GetBorderBrush` 这类辅助只作为独立调色需求（如自绘控件）使用，模板不要依赖它。

### 4.4 主题定义规范

- 新主题 = `ElThemeDefinition.Create(name, mode, primary?).WithColor(...).WithToken(...).WithStyles(...)`，通过 `ElThemes.Register(theme)` 注册，再 `ElTheme.ApplyTheme("Name")`。
- 按模式不同的覆盖用 `WithColor(token, color, onlyForMode: ElThemeMode.Dark)`；`WithToken` 不区分模式，若要"仅深色改圆角"就用 `WithStyle` 挂一份深色样式字典，不要引入新的条件 API。
- 主题名字符串稳定（用于 `ApplyTheme`），注册表大小写不敏感、同名注册视为替换。
- 主题的样式字典只能放**额外皮肤**（如高对比的 FocusVisual、密度微调），不能放控件模板的完整副本——模板只有 `Themes/Controls/` 一份。
- 任何应用路径（`Apply*` / `SetMode` / `SetPrimaryColor` / `SetToken` / `ClearToken`）必须：
  1. 先完成全部校验与解析（`ElThemeEngine.Resolve`），失败直接抛，不改任何状态；
  2. 只写入真正变化的键（差异写入）；
  3. 在 UI 线程触发一次 `Changed`。
  以上均有测试覆盖，新逻辑要保持同样的原子性。

### 4.5 新增一个令牌的清单

- [ ] 在 `Primitives.xaml` 或 `ElComponentTokens.cs` 定义键与默认值（建议默认值为别名）
- [ ] 若是组件令牌：在类注释分区块里归入对应组件
- [ ] 在 `Themes/Controls/ElXxx.xaml` 用 `DynamicResource` 引用
- [ ] 在 `ThemeEngineTests` / `ElPaletteTests` 补相应断言（若引入新类别）
- [ ] Demo 主题页的令牌预览（如适用）更新
- [ ] 破坏性改名走「变更记录」

### 4.6 Size 三档机制（Small / Default / Large）

Element Plus 的 `size` 是「组件级 prop + 表单/全局继承」两层，本库用 WPF 附加属性继承等价实现，**所有可调尺寸的控件统一走这套机制，不得各写各的枚举或属性**。

**运行时语义**

| 层级 | 定义 | 说明 |
|---|---|---|
| 控件自身 `Size` | `public static readonly DependencyProperty SizeProperty = ElSizeScope.AddOwner(typeof(ElXxx));` | 类型为可空 `ElSize?`；未设置（`null`）表示「继承」 |
| 作用域默认 | `ElSizeScope.SizeProperty`（附加属性，`Inherits`） | 放在窗口 / 容器 / 表单上，后代替承；同一 `DependencyProperty` 经 `AddOwner` 共享，不是两套值 |
| 全局默认 | `ElConfig.DefaultSize` | 兜底值（默认 `ElSize.Default`）；变更时向已打开窗口根作用域传播，窗口加载时自动写入未显式设置的根 |

- CLR 包装只转发：`get => ElSizeScope.GetSize(this); set => ElSizeScope.SetSize(this, value);`。
- 控件内部需要「当前生效档位」时统一调用 `ElSizeScope.GetEffectiveSize(this)`，不要自己读 `Size ?? ElSize.Default`（会漏掉作用域继承）。
- 读取优先级：控件 `Size`（非空）→ 最近的 `ElSizeScope.Size` → `ElConfig.DefaultSize`。
- 测试必须覆盖：默认值（`null`）、作用域继承、控件自身覆盖作用域、改 `ElConfig.DefaultSize` 后已打开窗口内的未设值控件跟随变化。

**样式映射（令牌侧）**

- 模板根默认值一律写 `*Default` 组件令牌（如 `ElButtonHeightDefault`）；`Size=Default` 不需要额外 Trigger。
- `Size=Small` / `Size=Large` 只能在样式 `Triggers` 里用 `Trigger Property="Size" Value="Small"`（或 `MultiTrigger` 的 `Condition`）切换同后缀组件令牌。
- **守卫测试会检查**：Trigger 内引用的必须是 `ElComponentTokens` 中的组件令牌，且键名后缀与 Value 一致（`Small → *Small`，`Large → *Large`）。禁止用 Primitive 令牌或全局令牌直接顶替组件三档。
- 组件三档令牌必须成组定义（`Small / Default / Large` 同时存在），只定义其中一档 = 守卫测试失败。
- 结构差异（如 Circle 是正方形）在对应 Size Trigger 里同时给出宽高，不新增一套尺寸令牌。

---

## 5. 控件开发规范

### 5.1 文件与基础结构

每个控件固定 3 个库内文件 + 2 个外部交付物：

```
src/ElPlus.Wpf/Controls/ElXxx.cs
src/ElPlus.Wpf/Themes/Controls/ElXxx.xaml     ← 在 Themes/Foundation.xaml 中合并
src/ElPlus.Wpf/Themes/Foundation.xaml         ← 注册样式字典
src/ElPlus.Demo/Pages/... 或区块           ← Demo 示例
tests/ElPlus.Tests/ElXxxTests.cs          ← 测试
```

**优先用脚手架生成三件套**（不要手抄文件，防止漏 `AddOwner`、漏 Foundation 注册、生成物不合规）：

```powershell
dotnet run --project tools\ElPlus.Scaffold -- ElTag --base ContentControl
# 可选基类：Control | ContentControl | Button | ToggleButton | ItemsControl
# 目标文件已存在时默认拒绝覆盖；确需覆盖加 --force（-f），会覆盖三件套与 Foundation 中对应注册
```

脚手架产物：`Controls/ElXxx.cs`（`ElSizeScope.AddOwner` 的 `Size` 属性 + `TemplatePart` 骨架 + 中文 XML 文档）、`Themes/Controls/ElXxx.xaml`（无 `x:Key` 默认样式 + 最小 Structure）、`tests/ElPlus.Tests/ElXxxTests.cs`（默认值 / 模板装载 / Size 继承骨架），并自动向 `Foundation.xaml` 的 `MergedDictionaries` 追加该样式字典（重复不追加）。生成后仍需按 Element Plus 补齐真实状态、令牌与 Demo；脚手架只保证「骨架与规范一致」，不替你写逻辑。

控件类骨架（以 Button 为例）：

```csharp
[TemplatePart(Name = PartRoot, Type = typeof(Border))]
public class ElButton : Button   // 或 Control / ContentControl / ItemsControl，按 Element Plus 语义选基类
{
    public const string PartRoot = "PART_Root";

    static ElButton()
    {
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(ElButton), new FrameworkPropertyMetadata(typeof(ElButton)));
    }

    public static readonly DependencyProperty TypeProperty = DependencyProperty.Register(
        nameof(Type), typeof(ElButtonType), typeof(ElButton),
        new FrameworkPropertyMetadata(ElButtonType.Default));

    /// <summary>按钮类型；默认 <see cref="ElButtonType.Default"/>。</summary>
    public ElButtonType Type
    {
        get => (ElButtonType)GetValue(TypeProperty);
        set => SetValue(TypeProperty, value);
    }

    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        // 先退订旧部件，再取新部件（GetTemplateChild），再绑定
    }
}
```

- 基类选择：需要 `Command` / `IsDefault` 语义 → `ButtonBase` / `Button`；有内容 + 模板 → `ContentControl`；列表类 → 自定 `ItemsControl`（默认 `ItemsPanel` 为 `VirtualizingStackPanel` 或 `StackPanel` 视语义）；纯状态控件（Switch / CheckBox 风格）→ 继承 `ToggleButton` 或 `Control` + 自管状态。能复用 WPF 基类就复用，别重新造 `IsEnabled` / 键盘焦点。
- 选择类控件优先复用 `Selector` 家族：`ElSegmented` 直接继承 `ListBox`（免费获得 `SelectedItem` / `SelectedIndex` / `SelectedValue`、方向键切换与 `SelectionChanged`），重写 `GetContainerForItemOverride` / `IsItemItsOwnContainerOverride` 生成自定义容器 `ElSegmentedItem`（继承 `ListBoxItem`）。需要传给子项的状态（如 `Direction`）用 `PrepareContainerForItemOverride` 同步，并在父属性变更回调里刷新已生成容器；不要依赖依赖属性继承跨容器传递。
- 非继承设计的内部类标 `sealed`；public 控件类保持非 sealed（允许样式继承与派生子类）。
- 枚举（如 `ElButtonType`）放在 `Controls/` 下与控件同名文件或 `ElXxxEnums.cs`，命名 `El{组件}{维度}`，成员 PascalCase（`Default`、`Primary`）。

### 5.2 依赖属性

- 字段：`public static readonly DependencyProperty XxxProperty = DependencyProperty.Register(nameof(Xxx), ...)`；只读属性用 `RegisterReadOnly` + 私有 `DependencyPropertyKey`。
- CLR 包装：getter/setter 仅 `GetValue` / `SetValue`，不写业务逻辑。
- 元数据按需：影响布局 `AffectsMeasure`、影响外观 `AffectsRender`；双向默认值用于 `IsChecked` / `Value` 这类 `v-model` 对等物（`FrameworkPropertyMetadataOptions.BindsTwoWayByDefault`）。
- 变更逻辑写在静态 `OnXxxChanged(DependencyObject, DependencyPropertyChangedEventArgs)` 回调里，不在 setter 里。
- 每个 public 依赖属性必须有中文 XML 文档，写明默认值与单位（DIP / px）。
- 属性命名对齐 Element Plus props 的 PascalCase：`Disabled`、`Loading`、`Round`、`Circle`、`Plain`、`Size`、`Type`、`Placeholder`、`Clearable`、`Readonly`、`MaxLength`、`Multiple`、`Filterable`、`Remote`。不要自创 `IsDisabled` 之类别名；若与 WPF 基类属性冲突（如 `Button.IsDefault`），优先用基类属性并在文档说明对应关系。
- 与基类成员**同名但类型不同、基类无法表达 Element Plus 语义**时（如 `ElTag.Effect` 对应 Element Plus `effect`，而 `UIElement.Effect` 是位图效果）：用 `new` 隐藏基类成员，并在 XML 文档中写明「有意隐藏哪个基类成员及原因」（需要位图效果请套外层容器）；不要为避让而默默改名，免得 Element Plus 用户找不到对应属性。
- `Size` 统一走 `ElSizeScope` 继承体系（`ElSize?`），不要每个控件重新定义互不相关的 `Size` 枚举；控件内用 `ElSizeScope.GetEffectiveSize(this)` 计算自己的局部值。尺寸相关模板值用 `{DynamicResource ElControlHeight*}` 或组件令牌三档。
- 尺寸不由样式触发器消费、需要在代码里按档位换算的控件（如 `ElIcon` 的 `Width/Height` 绑定到只读 `EffectiveSize`）：用 `ElSizeScope.AddOwner(typeof(ElXxx), onChanged)` 带回调的重载拿变更通知（仍是同一条可继承依赖属性）。
- Element Plus 里同时存在「三档 size」与「显式像素 size」语义的属性（如 `el-icon` 的 `size` 同时接受 `small/default/large` 与 `20`）：`Size` 留给三档，显式像素另起名并写明默认 `NaN` = 自动（如 `ElIcon.IconSize`），不要让同一个属性既当枚举又当像素；像素值优先于档位。
- 校验状态用 `ElValidate.State` 附加属性，不新增 `IsError` 之类重复属性。

### 5.3 模板与样式

- `Themes/Controls/ElXxx.xaml` 里默认样式 **不带 `x:Key`**，`TargetType="{x:Type el:ElXxx}"`。
- 样式里只放：令牌 Setter、`Template`、`Triggers`、`Resources`（模板内部局部资源）。
- 每个模板部件以 `PART_` 开头，控件类用 `[TemplatePart]` 全部声明，常量 `public const string PartXxx = "PART_Xxx";`。
- 模板状态优先 `VisualStateManager`（`CommonStates` / `CheckStates`…），简单属性切换可用 `Trigger`；颜色变化只改 `DynamicResource` 或 `TemplateBinding`，不写字面量。
- 模板内不要嵌 `Style` 里再引用主题专属资源；不要依赖某个主题包才有的键。
- 模板根元素显式设 `SnapsToDevicePixels="True"`、`UseLayoutRounding="True"`（控件默认样式里统一设即可）。
- 继承 `TextBlock` 的纯文本控件（`ElText` / `ElTitle` / `ElParagraph`）用**隐式 `Style`**（`TargetType="{x:Type el:ElXxx}"`，无 `ControlTemplate`、无模板部件），语义色 / 字重 / 省略 / 六档标题字号全部用 Style 触发器切令牌；保留 `Text` / `Inlines` 等原生能力。
- 控件样式里不写事件处理器（`Click="..."`），交互走 `Command` / 控件重写 `On*` / 模板部件事件。
- 若控件无模板（纯布局面板 `Panel` 派生，如 `ElSpace`），必须在 `StandardsGuardTests` 的 `noTemplateControls` 白名单登记并写理由，不能默默缺文件；无模板控件要自行在 `Size` 变化时重新布局，用 `ElSizeScope.AddOwner(ownerType, affectsMeasure: true)` 让尺寸档位变化触发重新测量。
- 模板触发器（`ControlTemplate.Triggers`）的条件不能写 `Binding`，需要多条件时用 `<MultiTrigger>` + `<Condition>`；同时注意 `Control` 基类上没有 `IsPressed` 之类属性（`ListBoxItem` / `ToggleButton` 各有各的状态属性，写触发器前先确认目标控件类型上确实有该依赖属性）。
- 模板里同一内容源（如 `ContentControl.Content`）只放一个 `ContentPresenter`；需要两种布局（如 `ElProgress` 的直线文字区与圆环圆心文字区）时，让同一文字层覆盖定位并用触发器切换对齐，不要复制两个 `ContentPresenter` 绑定同一个 `Content`（`Content` 为 `UIElement` 时会因二次挂父级报错）。
- 透明命中层与可见内容要分层：`Opacity="0"` 作用于整棵子树，不能写在包着图标的容器上（图标会一起隐形，而且 `ActualWidth > 0` 的布局测试发现不了）；把底色单独做一层 `Border` 再叠内容（见 `ElAlert` 关闭按钮），测试要断言「从图标往上没有 `Opacity <= 0` 的祖先」。
- 静态资源/几何/图标：`Geometry` 从 `ElIcons` 取（`{x:Static icons:ElIcons.Xxx}`），不要内联 path 字符串。
- **模板字面量会阻塞触发器**：凡会被 `ControlTemplate.Triggers` 覆盖的属性（`Visibility`、对齐、`Grid.Row/Column`、`IconSize`、`Foreground/Fill` 等）默认值必须写在元素内联 `<Style>` 的 `Setter` 里（或引用完整本地样式），不能写成属性字面量——局部值优先级高于模板触发器（M2 的 `ElFormItem` 必填星号 / 错误文案踩过）。
- **不要给 `el:ElIcon` 写内联 `<el:ElIcon.Style>`**：显式样式会替换隐式样式，丢失 `ElIcon` 的模板与 `Width/Height` 绑定，图标变成 0×0；需要可被触发器切换的图标（复选框勾选、密码切换、选择器箭头、评分星星）改用 `Path` + 内联样式（`Data` 来自 `ElIcons`，`Fill` 用令牌），或完整复制基础样式。
- **占位符是独立 `TextBlock`**：`ElInput` / `ElSelect` 的 `Placeholder` 由 `PART_Placeholder` 渲染，按 `HasText` / `HasSelection` / `HasFilterText` 等只读属性用触发器切换可见性；`DisplayText` 只表达已选值文本，不混入占位符。
- 无模板纯布局面板（`ElSpace`、`ElRadioGroup`、`ElCheckboxGroup`）必须登记在 `StandardsGuardTests` 的 `noTemplateControls` 白名单并写理由。

### 5.4 交互、键盘、焦点、可访问性

- 必须支持键盘完成核心操作（Tab 可达、Enter/Space 触发、方向键在组内移动、Esc 关闭浮层）；`Focusable` / `IsTabStop` 显式设定，不要依赖基类默认碰运气。
- 焦点可见：`:focus-visible` 等价物用 `IsKeyboardFocused` 触发器，FocusVisual 用令牌（不硬编码颜色）。
- 鼠标捕获/释放、`CaptureMouse` / `ReleaseMouseCapture` 成对；`OnMouseUp` 丢失捕获时复位状态。
- 禁用态：`IsEnabled=false` 时同时处理文字、背景、边框、光标（`Cursor` 复位）、不响应 hover；不要只降个 Opacity 了事（Element Plus 有独立 disabled 令牌）。
- 可访问性：控件应提供 `AutomationPeer`（给出正确的 `AutomationControlType`、`Name`、`IsEnabled`、Toggle/Value 模式）；一期可先覆盖 Button / Input / CheckBox / Radio / Switch，其它控件在交付清单里标记待补。
- 动画：时长引用 `ElDurationFast` / `ElDurationBase` 令牌或组件的时长令牌（如 `ElSkeletonPulseDuration`，单位毫秒），不用魔法数；状态切换动画可中断，不能阻塞操作；`Spin` 这类循环动画在控件卸载/不可见时停止（`ElIcon.Spin` 用代码起停 `RotateTransform` 动画并订阅 `IsVisibleChanged`，不再用模板 Storyboard；`IsVisibleChanged` 不是可重写方法，只能在构造函数里订阅事件）。
- 循环动画在条件关闭时要显式停掉：`BeginAnimation(OpacityProperty, null)` + 复位基础值，不能只靠隐藏元素。
- 外部打开不落到库里：涉及打开浏览器、文件、邮件、目录的控件（如 `ElLink.Href`）只暴露地址属性并抛路由事件（如 `RequestNavigate`），由宿主决定如何打开；库内禁止 `Process.Start` / `ShellExecute` 之类调用。**例外**：用于选择文件/目录/保存路径的系统文件对话框（WPF/WinForms `OpenFileDialog` / `SaveFileDialog` / `OpenFolderDialog`、Qt `QFileDialog`）允许由明确提供选择入口的控件（如 `ElUpload`、`ElPathPicker`、`ElRichText` 图片插入）直接调用；禁止用 `MessageBox.Show` / `QMessageBox` / `QDialog` 替代应用内浮层（`OverlayManager` / `ElWinOverlayManager` / `ElOverlayManager`）。
- IME 组合输入：文本类控件（`ElInput`）用 `TextCompositionManager` 识别组合开始 / 结束，组合期间不触发 `Change` 校验与事件，组合结束后再触发，避免中文输入法拼写过程误报。

### 5.5 事件与内存

- `OnApplyTemplate` 先退订旧部件的事件（`-=` 再 `+=`），避免模板重载重复订阅。
- 不在控件上订阅全局静态事件而不退订（`ElTheme.Changed`、`ElConfig.Changed` 等）：若必须订阅，在 `Unloaded` 解除、`Loaded` 再挂，并保证不引起控件被静态事件长期持有。
- 控件不得持有父级/其他控件的强引用（父级引用通过 `VisualTreeHelper`/`ItemsControl.ItemsControlFromItemContainer` 临时取）。
- 生命周期：`Unloaded` 释放计时器、动画、浮层句柄（`OverlayHandle.Dispose` 或 `Close`）；控件卸载时自动关闭自己打开的浮层。
- 事件签名遵循 WPF 惯例：`public event EventHandler<TEventArgs>? XxxChanged`；可取消操作用 `CancelEventArgs` / 自定义 `ElXxxEventArgs : EventArgs`（含 `Cancel` 作为属性，不用 `ref bool`）。

### 5.6 浮层类控件

- 只要涉及"浮在其它内容之上"，统一 `OverlayManager.Show(...)` / 模板/选项：定位（12 方位 + 翻转 + 边界收敛）、点击外部、Esc、焦点保持全由 `OverlayManager` 负责；控件只提供 `OverlayOptions`（`Placement`、`ShowArrow`、`Offset`、`CloseOnOutsideClick`、`CloseOnEscape`、`Modal`、`MatchTargetWidth` 等）与内容。
- `MatchTargetWidth` 的实现约定：`OverlayLayerPanel.MeasureWidth` 附加属性让面板与 `OverlayLayer.Reposition` 使用同一测量宽度约束；`Reposition` 只在约束变化或 `IsMeasureValid == false` 时调用 `Measure`，禁止在 `LayoutUpdated` 里无条件重测，否则列表类内容会陷入布局死循环（M2 的 `ElSelect` 500 项列表踩过）。
- 下拉类控件（如 `ElSelect`）的选项列表使用 `ListBox` + `VirtualizingStackPanel` 虚拟化，禁止 `new Window` / `Popup` / `ToolTip` 自建浮层；选项模型（`ElSelectOption`）放在 `Models/`，避免被「public `El*` 控件必须有样式」守卫误判。
- 禁止 `new Window()`、`Popup`、`MessageBox.Show`（均由 Element Plus 对齐层改为 `OverlayManager` 浮层实现）；需要真正独立 HWND 的窗口或 Windows 系统消息时，改用 `Native/` 的 `ElWindowService` / `ElSystemMessage` / `ElSystemNotification`，不要在对齐层控件中自建窗口。
- 弹层内容不是控件时，用 `DataTemplate` / `Func<FrameworkElement>` 工厂；每次打开生成新实例或确保内容不重复挂父级（OverlayManager 已对已挂父级抛错）。
- 目标元素卸载/隐藏时自动关闭；目标滚动或布局变化时跟随（`OverlayManager` 已处理，不要另写 `LayoutUpdated` 定位）。
- 打开/关闭的顺序：先定位再显示，关闭时先触发关闭中事件再释放。
- **WPF / Windows 原生能力（`Native/`）**：独立窗口、系统消息框、系统通知与应用内浮层分开实现；`ElWindow` 默认样式放 `Themes/Controls/ElWindow.xaml` 且不覆盖 Window 系统模板；系统通知只使用框架自带的 WinForms `NotifyIcon`，不新增 NuGet 依赖，不监听系统事件。

### 5.7 一个控件的交付清单（DoD）

- [ ] `Controls/ElXxx.cs`（依赖属性 + XML 文档 + `TemplatePart`）
- [ ] `Themes/Controls/ElXxx.xaml`（无 x:Key 默认样式，全部令牌 DynamicResource）
- [ ] `Themes/Foundation.xaml` 已合并该样式字典
- [ ] `tests/ElPlus.Tests/ElXxxTests.cs`：默认值、模板装载（`ApplyTemplate` 后部件存在）、至少一个交互/状态测试、尺寸/禁用/校验态（含三档 Size 与作用域继承）
- [ ] 控件通过 `ElSizeScope.AddOwner` 暴露 `Size`（`ElSize?`），模板用 `*Default` 组件令牌 + `Size=Small/Large` 同后缀令牌 Trigger
- [ ] Demo 有示例（可交互 + 说明），Demo 只使用公开 API
- [ ] 截图确认（浅色 + 深色；主题相关再截一套紧凑/圆角）
- [ ] `dotnet build` 0 警告，`dotnet test` 全绿

---

## 6. 命名规范

| 对象 | 规则 | 示例 |
|---|---|---|
| 控件类 | `El` + Element Plus 组件名 PascalCase | `ElButton`、`ElInputNumber`、`ElDatePicker` |
| 枚举 | `El` + 组件 + 维度 | `ElButtonType`、`ElSize`、`ElThemeMode`、`ElValidationState` |
| 依赖属性字段 | 与属性同名 + `Property` | `TypeProperty` |
| 附着属性包装 | `GetXxx` / `SetXxx`（可空类型另给 `ClearXxx`） | `ElSizeScope.SetSize` |
| 模板部件常量 | `Part` + 名称 | `PartInput`→`"PART_Input"` |
| 样式资源键 | `El` + 场景（+ `Style` 可选） | `ElPopupSurface` |
| 令牌键 | `ElBrush*` / `ElColor*` / Primitive / Component | 见第 4 节 |
| 事件 | `XxxChanged` / `XxxClick` / `XxxClosing` | `ValueChanged` |
| 测试类 / 方法 | `ElXxxTests`；`方法_场景_期望` | `Click_WhenDisabled_ShouldNotRaise` |
| 测试辅助 | 放 `tests/ElPlus.Tests/Wpf.cs` 等共享文件 | `Wpf.Sta(...)` |
| 图标字段 | Element Plus 图标名 kebab-case → PascalCase | `arrow-down` → `ElIcons.ArrowDown` |
| 主题名 | PascalCase，全局唯一 | `Light`、`Dark`、`Compact`、`Rounded`、`HighContrast` |
| 私有字段 | `_camelCase`；静态私有 `_camelCase` / `PascalCase` 只读可 `PascalCase` | `_host`、`Gate` |

英文标识符、中文注释与文档。缩写作为单词处理：`Id`、`Url`、`Px` 不用全大写（`MaxLength` 的 `Length` 保持全拼）。

---

## 7. C# 编码风格

- 文件级命名空间：`namespace ElPlus;`（Demo 为 `namespace ElPlus.Demo;`）。`using` 放文件顶部，`System.*` 在前，空一行后其它。
- 类型成员顺序：常量 → 静态只读字段 / 依赖属性字段 → 静态构造函数 → 实例构造函数 → CLR 属性 → 公共方法 → 事件 → `protected override` → 私有方法。
- 花括号一律换行（Allman）；单行 `if` 也写花括号；空行分隔逻辑块。
- 空值：`is null` / `is not null` / `ArgumentNullException.ThrowIfNull(x)`；可空引用类型按真实可空性标注，不滥用 `!`（仅对已由逻辑保证的非空点用，集中在一处）。
- 字符串：插值 `$"..."`；比较键用 `StringComparer.Ordinal`；需要大小写不敏感用 `StringComparison.OrdinalIgnoreCase`。
- 集合：`IReadOnlyList<T>` / `IReadOnlyDictionary<K,V>` 对外暴露；内部 `List<T>` / `Dictionary<K,V>`；不返回可变集合字段。
- 类型推断：`var` 仅在右侧类型一目了然时用（`new Dictionary<...>(...)`、`(int)` 强制转换等）；简单字面量写显式类型。
- 模式匹配优先：`switch` 表达式 / `is` 模式；不用 `as` + null 检查。
- 异常：参数/状态非法立即抛；消息用中文、指出错在哪、怎么改；不要吞异常；公共 API 不抛 `NullReferenceException`。
- 异步：库内部避免 `async void`（仅 UI 事件处理器允许）；需要等待的逻辑返回 `Task` 并接受 `CancellationToken`。
- 不使用 `dynamic`、`reflection` 做常规路由、不使用 `ServiceLocator`/静态可变全局（除 `ElTheme` / `ElConfig` / `ElThemes` / `OverlayManager` 这类设计上的单例入口）。
- 调试代码：禁止 `Console.WriteLine` / `Debug.WriteLine` / `MessageBox` 留在库代码里（`Conditional` 调试特性也先别加）；系统消息框只能通过 `Native/ElSystemMessage` 提供。
- 代码注释：解释"为什么"而不是"是什么"；公共成员写 XML `<summary>`，含 `<param>` / `<returns>` / `<exception>`（抛出时）。注释与实现同步，过期注释视为 bug。

---

## 8. XAML 编码风格

- 4 空格缩进；属性多时每行一个，`>` 留在最后一个属性行尾。
- XAML 注释用 `<!-- ... -->`，禁止在注释里写 `--`（如 `DynamicResource -- 颜色`）——会导致 XAML 编译失败（已踩）。
- `Themes/Controls/ElXxx.xaml` 顶部加注释块说明该文件的控件与约束。
- 颜色 / 尺寸：只写 `{DynamicResource 令牌}`、`{TemplateBinding 属性}`、`{Binding ...}`；不写字面量。
- 动画/模板资源用 `x:Name` 前先确认不冲突；`PART_` 前缀保留给模板部件：凡被 C# 访问（`GetTemplateChild` / `[TemplatePart]` / 模板换载重绑）的部件必须声明 `public const string PartXxx = "PART_Xxx"` 并列入 `[TemplatePart]`；**仅用于样式/触发器、无代码访问的纯视觉层**（如景深体系的 `PART_Shadow` / `PART_Highlight` / `PART_Inset`）可保留 `PART_` 命名，但须在对应 XAML 顶部注释说明其为模板内部视觉层，不视为公共模板契约。
- `Style` 的 `BasedOn` 仅继承同组样式（如 `ElButton` 派生样式），跨控件不继承。
- `ResourceDictionary` 合并顺序：基础（Primitives）→ 控件样式 → 皮肤槽位（运行时主题替换）→ 自定义。`Foundation.xaml` 合并所有控件样式，保持字母/模块顺序并注释。
- 键大小写敏感且必须与 C# 字符串完全一致；XAML 与 C# 共享的键（如 `"ElButtonRadius"`）集中用常量还是写字符串？——当前约定：`ElComponentTokens.cs` 是键的权威定义，XAML 用同一字面量，改名需全局搜索。

---

## 9. Demo 应用规范

- Demo 是**正式文档**：每个控件至少有独立页面的一个区块，含标题、简介、可交互示例、对应 XAML 片段。
- Demo 只消费公开 API，不调用 internal，不绕过主题系统。
- Demo 自身样式也消费 ElPlus 令牌（颜色 `DynamicResource`），从 Demo 里就能看出换主题的效果。
- 新增控件/主题/浮层状态必须更新 `ScreenshotRunner` 的截图步骤，并实际查看截图：
  - 浅色 + 深色各一张；
  - 主题相关：至少紧凑 / 圆角 / 高对比其中一套；
  - 浮层：至少一张翻转与一张模态；
  - 截图文件名 `NN-页面-状态.png`，两位序号保持有序。
- 截图模式（`--screenshot <dir>`）必须不依赖交互，固定窗口尺寸（当前 1164×761），完成后自动退出，退出码 0 才算成功。
- Demo 不得包含业务机密、真实个人数据、外部网络请求。

---

## 10. 测试规范

- 框架：xUnit。WPF 相关测试必须跑在 STA 线程（用 `tests/ElPlus.Tests/Wpf.cs` 的辅助，不在测试里裸起线程）。
- **文件对应**：`tests/ElPlus.Tests/ElXxxTests.cs` 对应 `Controls/ElXxx.cs`；跨模块的放 `ThemeEngineTests` / `ElPaletteTests` / `OverlayPlacementCalculatorTests` / `OverlayManagerTests` / `BaseCapabilityTests`。
- **每个控件至少覆盖**：
  1. 依赖属性默认值；
  2. 模板装载：在带主题的窗口中放入控件、`ApplyTemplate()`、`GetTemplateChild("PART_...")` 非空（无模板控件由守卫测试白名单豁免）；
  3. 行为：至少一个交互 / 状态切换 / 禁用 / 尺寸继承场景；
  4. 若使用令牌：在浅色与深色下解析出的值不同（或符合预期），并随 `ElTheme.SetMode` 变化。
- **主题 / 引擎改动**：每个新能力都要有测试证明「失败不留半应用状态」和「切回默认不残留覆盖」。
- **定位测试**：`OverlayPlacementCalculator` 是纯函数，任何定位规则变化先改纯函数测试，再改集成测试。
- **好测试的判据**：失败消息能直接告诉人哪里错了（`Assert.True(cond, "...")` 写清期望）；不依赖机器语言/DPI/字体（不得断言具体像素字体宽度）；不依赖网络；等待条件用轮询 + 超时（不要长 `Task.Delay` 赌运气）。
- 测试之间不共享可变静态状态：凡是改 `ElTheme` / `ElConfig` / `ElThemes.Register` 的测试必须在结束时恢复（或使用 `try/finally`）。
- 不删除、不 `Skip` 失败的测试来"让它绿"；修实现或修测试的期望值并说明原因。
- **守卫测试的源码剥离**：扫描 C# 源码的守卫必须先逐字符跳过字符串 / 字符字面量与注释（禁止用 `//.*$` 正则剥注释，字符串中的 `https://` 会截断同一行后续代码导致漏检）；每条守卫规则配套一个内联负向自检用例（`*Guard_ShouldCatchInjectedViolations`）。
- **新测试的交互方式**：键盘 / 焦点 / 滚轮等交互测试优先通过真实消息路径（`WinFormsTestHost.SendKey` / WPF `RaiseKey`）或 internal 测试钩子，不新增基于字符串反射私有方法的测试；轮询等待统一用 `WaitFor`/`PumpUntil` + 超时，不写固定 `Thread.Sleep` 赌时序。
- **视觉基线口径**：WPF 为页面级基线（浅色 / 深色 / 紧凑 / Fluent / Midnight / Material / Carbon / Nord / Catppuccin + 新组件页，当前 138 张），WinForms 为页面级基线（浅色 / 深色 / Midnight / Material / Carbon / Nord / Catppuccin + 新组件页，当前 44 张），QtCpp 为 24 页 Demo 基线（当前 58 张，`artifacts/qtcpp-shots`），ElQT 为 15 页 Demo 基线（当前 32 张，`artifacts/qt-shots-demo`；微信示例另提供 1 张 `artifacts/wechat-shots` 人工核对图，不纳入视觉回归），ElDiary 应用（仓库外 `../ElDiary`）另提供 13 张 `../ElDiary/artifacts/ediary-shots` 人工核对图（6 皮肤 + 6 页面 + 格式工具栏，不纳入视觉回归），由 `tools/visual_diff.py` 做像素差对比（阈值 WPF 2% / WinForms 7%，后者为云端 RDP 灰度抗锯齿文本差异留余量）；截图张数若有增删须同步本口径、`README.md` 与 `docs/BACKLOG.md`（可运行脚本核对目录实际 PNG 数量）；全状态矩阵（每控件 × 每状态）为持续补充项，清单见 `docs/BACKLOG.md` E-04。

---

## 11. 性能与体验约束

- Freezable（Brush、Geometry、Effect、Pen）创建后立即 `Freeze()`；图标 Geometry 来自冻结的生成数据。
- 大列表必须虚拟化（`VirtualizingPanel.IsVirtualizing="True"`、`VirtualizationMode="Recycling"`），并在 Demo 中给出 1000+ 项示例验证。
- 禁止在 `MeasureOverride` / `ArrangeOverride` / `OnRender` 中分配对象、查资源字典或触发全局主题变更。
- 不使用 `BitmapEffect`（已废弃）；阴影用 `DropShadowEffect` 且尽量冻结/复用。
- 不在每个视觉元素上单独挂 `Effect`（性能炸弹），需要时用共享资源。
- **景深与表面层次**：投影画在独立底层 Border（如 `PART_Shadow`）上，正文表面不挂 `Effect`（避免文字被栅格化发虚）；立体层次由分级阴影令牌（`ElShadowLighter/Light/Base/Dark/Pressed`）+ 内沿高光（`ElHighlightOpacity` / `ElHighlightSubtleOpacity`）+ 内阴影（`ElInsetShadowOpacity`）组合，模板不得写死透明度或颜色；悬停 / 按下的抬升与回落通过切换组件阴影令牌完成（如 `ElButtonShadowHover` / `ElButtonShadowActive`）。
- 动效时长 ≤ `ElDurationBase`（250ms），尊重系统设置（可选：未来接 `SystemParameters.ClientAreaAnimation`）。
- 库代码启动不阻塞 UI 线程；主题应用只做一次（`ElTheme.Apply` 幂等）。
- 用户可见文本全部资源化前不硬编码？——P0 阶段中文写死作为默认文案，控件须暴露 `Content` / `Text` / `Placeholder` 等可覆写入口；i18n 在 P5 统一处理，不提前造轮子。

---

## 12. 依赖与第三方资源

- `ElPlus.Wpf.csproj` 不新增 `PackageReference`；确需时：
  1. 先确认 WPF 原生没有等价能力；
  2. 只选 MIT / Apache-2.0 / BSD 等宽松许可，且支持 `net9.0-windows`；
  3. 在下方「依赖登记表」登记用途、版本、许可证；
  4. 不得引入第二个控件库作为运行时依赖。
- 图标：只使用 `assets/icons/*.svg`，新增图标来源必须是官方 `@element-plus/icons-svg` 同版本，保留 `LICENSE`；`tools/ElPlus.IconGen` 是唯一生成入口，WPF 生成物 `ElIcons.g.cs` 与 WinForms 原始路径数据 `ElWinIcons.g.cs` 顶部均保留「自动生成，勿手改」（后者由 `ElIcon` 解析为 `GraphicsPath` 并缓存）。
- 参考其它开源库（HandyControl、WPF UI 等）只可阅读思路，不复制代码、不复制其模板样式；确需借鉴的算法必须重写并注明灵感来源。

### 依赖登记表

| 项目 | 版本 | 用途 | 许可证 |
|---|---|---|---|
| `@element-plus/icons-svg`（SVG 资产） | 2.3.2 | 图标几何数据（经 IconGen 编译） | MIT |
| `xunit` / `Microsoft.NET.Test.Sdk`（仅测试） | 2.9.2 / 17.12.0 | 单元测试 | Apache-2.0 / MIT |
| `Microsoft.CodeAnalysis.PublicApiAnalyzers`（`PrivateAssets="all"`） | 4.14.0 | 公共 API 基线门禁（`PublicAPI.Shipped/Unshipped.txt`），编译期分析器，不随包传递 | MIT |
| `PolySharp`（`PrivateAssets="all"`） | 1.15.0 | 为 `net48` 目标编译期补齐 `Index`/`Range`/`IsExternalInit` 等现代语法特性，不随包传递、0 运行时依赖 | MIT |
| `Microsoft.WindowsDesktop.App.WindowsForms`（`FrameworkReference`，非 NuGet） | .NET 9 | `ElSystemNotification` 使用框架自带的 `NotifyIcon` 发送任务栏系统通知 | .NET 运行时自带（MIT） |
| `UseWindowsForms`（WinForms 框架，非 NuGet） | .NET 9 | `ElPlus.WinForms` 原生自绘控件与 `ElWinOverlayManager` 浮层宿主 | .NET 运行时自带（MIT）；`ElPlus.Core` 禁止引用 |
| PySide6（仅 `ElPlus.Qt`） | 6.x | Python 侧 Qt 6 绑定（唯一运行时依赖；核心库本身仍 0 依赖） | LGPL-3.0（Qt for Python 另有商业许可） |
| Qt 6 官方模块 Core / Gui / Widgets / Svg（仅 `ElPlus.QtCpp`） | 6.8.x | C++ 侧 Qt 6 运行时（唯一外部依赖） | LGPL-3.0 / GPL-3.0（Qt 官方许可） |

---

## 13. 流程、版本与变更记录

- **工作目录唯一**：以当前仓库根目录作为唯一开发目录，不要在工作区外另存副本再回拷。
- **分支 / 提交**（仓库启用 git 后生效）：
  - 分支：`main`（稳定）+ `feat/xxx` / `fix/xxx` / `docs/xxx`；
  - 提交信息：`type(scope): 简述`，type ∈ `feat|fix|docs|style|refactor|perf|test|build|chore`，如 `feat(button): 新增 ElButton 的 loading 态`；
  - 一个提交只做一件事；不同控件的实现与文档尽量同提交，便于回滚。
  - 不要提交 `bin/` `obj/` `.vs/` `*.user`；`artifacts/shots/` 作为验收证据可随功能提交换图。
- **版本**：
  - `0.x` 阶段（历史）：`0.x.y-preview`；破坏性变更 = 升 minor 并在「变更记录」写明迁移方式。
  - `1.0` 起按 SemVer：新增控件/令牌（向后兼容）= minor；修复 = patch；破坏性变更 = major，并在「变更记录」与 `docs/MIGRATION.md` 写明迁移方式。
- **破坏性变更的判定**：改公共类型/成员名、改默认值导致视觉变化、删令牌、改事件签名、改某控件依赖属性语义。任何一项都算。
- **文档同步**：`AGENTS.md`（铁律）/ `docs/STANDARDS.md`（细则）/ `StandardsGuardTests.cs`（可执行部分）三者必须一致；规则变了三处一起改。

## 14. 提交前自检清单

- [ ] 改动只涉及任务范围内的文件，没有顺手重排无关代码
- [ ] `dotnet build ElPlus.sln`：0 error、0 warning
- [ ] `dotnet test`：全部通过（含 `StandardsGuardTests`）
- [ ] 新增 / 修改控件：三件套齐全 + Demo + 测试 + 截图（浅/深）
- [ ] 无硬编码颜色 / 尺寸；令牌全部 `DynamicResource`；新令牌已定义并（如需）文档化
- [ ] 公共 API XML 文档完整、中文、写明默认值与异常
- [ ] 无 `TODO`、`Console.WriteLine`、注释掉的代码、临时文件
- [ ] 破坏性变更已写进「变更记录」；`AGENTS.md` / `STANDARDS.md` / 守卫测试已同步

---

## 15. 变更记录

| 日期 | 变更 | 原因 / 迁移方式 |
|---|---|---|
| 2026-12-22 | 初版发布；确立三级令牌、令牌全 `DynamicResource`、控件三件套、浮层唯一出口、主题即数据、守卫测试等约束 | 对应主题引擎加固完成后的全局约定；代码统一收敛到仓库根目录 |
| 2026-12-22 | M1：新增 §4.6 Size 三档机制（`ElSizeScope.AddOwner` 控件级 `Size` + 作用域继承 + `ElConfig.DefaultSize` 兜底）、`ElPlus.Scaffold` 脚手架、组件 Size 令牌成组与 Trigger 后缀守卫 | 细化三档尺寸的统一实现，避免各控件重复定义尺寸枚举；破坏性变更：无（新增能力） |
| 2026-12-22 | M1：§5.4 新增「外部打开不落到库里」——涉及打开浏览器 / 文件 / 邮件的控件只抛路由事件（如 `ElLink.RequestNavigate`），库内禁止 `Process.Start` / `ShellExecute` | `ElLink` 交付引入导航语义；破坏性变更：无 |
| 2026-12-22 | M1：§5.3 补充 Typography 隐式样式约定、`noTemplateControls` 白名单（`ElSpace`）、`ElSizeScope.AddOwner(Type, bool affectsMeasure)`（自绘 Panel 尺寸变化重排）、模板 `MultiTrigger` 与单一 `ContentPresenter` 约定、`new` 隐藏基类 `Effect` 的原因写法；§5.1 补充 `ElSegmented : ListBox` 复用 Selector 与容器同步方式 | 第 3、4、5 批控件（Space/Divider/Typography/Badge/Avatar/Card/Alert/Empty/Result/Progress/Skeleton/Segmented）交付中踩到的坑与沉淀写法；破坏性变更：无（新增能力） |
| 2026-12-23 | M1 收尾：`ElIcon` 纳入 Size 三档（`Size` 改为 `ElSize?`，像素移至 `IconSize`），§5.2 新增「三档 vs 显式像素」命名约定与 `ElSizeScope.AddOwner(Type, onChanged)`；§5.3 新增「`Opacity=0` 不能包住图标」分层约定；§5.4 补 `ElIcon.Spin` 代码起停动画写法；新增 `docs/COMPARISON.md` 骨架 | ElIcon 增强（Size 继承 + 颜色令牌化）交付。**破坏性变更**：`ElIcon.Size` 由 `double` 改为 `ElSize?`（三档）；原像素用法迁移为 `IconSize="20"`（模板内 `Size="{TemplateBinding FontSize}"` → `IconSize=...`），旧写法会编译报错并直接指向新属性 |
| 2026-12-23 | M2：新增 §5.3 模板字面量阻塞触发器、不要给 `el:ElIcon` 写内联 Style、占位符独立 `TextBlock`、`noTemplateControls` 白名单增补 `ElRadioGroup` / `ElCheckboxGroup`；§5.4 新增 IME 组合输入约定；§5.6 新增 `MatchTargetWidth` 测量约束与下拉虚拟化约定；新增守卫测试（控件 C# 禁止解析校验颜色、`ElSelect` 必须走 `OverlayManager`、表单输入控件模板必须绑定 `ElValidate.State`）；`ElValidate.State` 改为继承附加属性并新增校验请求冒泡事件，新增 `ElFormRule` / `IElFormControl` / `ElFormValidateResult` / `ElSelectOption`（置于 `Models/`）与 `OverlayOptions.MatchTargetWidth`；测试 294 条，截图 65 张 | M2 表单控件与校验体系交付中沉淀的模板/浮层坑位与守卫；**破坏性变更**：无（均为新增能力，`ElValidate.State` 语义保持兼容并支持继承） |
| 2026-12-23 | M3：`OverlayPlacement` 末尾追加 11 个 `Viewport*` 视口定位成员；`OverlayOptions` 新增 `Padding` / `ShowArrow` / `FocusTrap` / `RestoreFocus` / `CoverTarget` / `BeforeClose` / `ClosingDuration`；`OverlayManager` 新增附加属性 `ResolvedPlacement` / `ArrowOffset` 与 `ShowForWindow`；`OverlayHandle` 新增 `ResolvedPlacement` / `ArrowOffset` / `PlacementChanged`；`OverlayPlacementCalculator` 新增纯函数 `ResolvePlacement` / `ComputeArrowOffset`；新增 9 个浮层控件 / 服务与 `Models/` 下的选项 / 句柄模型（`ElMessageHandle` / `ElNotificationHandle` / `ElLoadingHandle` 等置于 `Models/`，避免触发控件默认样式守卫）；新增守卫：浮层组件与命令式服务必须使用 `OverlayManager` 且不得出现 `new Window` / `new Popup` / `new ToolTip` / `MessageBox.Show`；浮层内容属性命名为 `Tip` / `Body` / `DialogWidth`（登记于 COMPARISON §4 #22）；测试 459 条，截图 80 张 | M3 浮层与全局反馈交付；**破坏性变更**：无（`OverlayPlacement` 仅在末尾追加，`OverlayOptions` / `OverlayHandle` 仅新增成员；`OverlayLayer` 面板留白改为按浮层 `Padding` 计算，默认值仍为 4） |
| 2026-12-23 | M4：新增可注入时钟 `ElClock`（`Now / Today / SetProvider`，仅 `Base/ElClock.cs` 允许访问系统时钟）；新增 `Base/ElDateEngine`、`Base/ElDatePanel`、`Base/ElTimeEngine`、`Base/ElTreeData` 与 `Overlay/ElDropDown` 内部助手；新增 `Models/` 模型 `ElDateCell`、`ElDateShortcut`、`ElTreeNode`、`ElCascaderOption`、`ElUploadFile`、`ElUploadTransport`（`IUploadTransport` / `ElUploadResult` / 事件参数）、`ElTransferItem`、`ElColorUtil`；新增 10 个控件类（`ElDatePicker`、`ElTimePicker`、`ElTimeSelect`、`ElCalendar`、`ElCascader`、`ElTreeSelect`、`ElAutoComplete`、`ElUpload`、`ElTransfer`、`ElColorPicker`）及对应样式字典、令牌与 Demo 两页；新增守卫：日期时间控件不得直接读取 `DateTime.Now / Today / UtcNow`、下拉控件必须走 `OverlayManager`（或内部助手 `ElDropDown.Show`）；`IsSemanticColorTokenKey` 豁免 `ElColorPicker*` 组件令牌 / 样式键的 `ElColor` 前缀误判；表单输入控件模板绑定 `ElValidate.State` 名单扩展 6 个 M4 输入类；测试 604 条，截图 94 张 | M4 复杂录入交付；**破坏性变更**：无（全部为新增控件、模型与令牌；守卫仅放宽 `ElColorPicker` 前缀误判与 `ElDropDown.Show` 间接调用） |
| 2026-12-23 | M5：新增 `Base/ElTableLayout` 纯函数（列宽 / 固定列偏移 / 取值 / 比较）；新增 `Models/` 模型 `ElTableColumn`、`ElTableRowEventArgs`、`ElPagerItem`、`ElCollapseItem`、`ElDescriptionsItem`、`ElTimelineItem`、`ElNavigationModels`（`ElTabsType` / `ElTabsPosition` / `ElTabPane` / `ElBreadcrumbItem` / `ElStepStatus` / `ElStepsDirection` / `ElStep` / `ElMenuMode` / `ElMenuItem` / `ElSubMenu` / `ElCarouselItem`）；新增 16 个控件类（`ElTable`、`ElTableRow`、`ElPagination`、`ElDescriptions`、`ElTimeline`、`ElStatistic`、`ElCollapse`、`ElImage`、`ElTabs`、`ElBreadcrumb`、`ElSteps`、`ElMenu`、`ElTree`、`ElBacktop`、`ElAffix`、`ElCarousel`）及对应样式字典、令牌与 Demo 三页；`ElTreeData` 增加勾选 / 半选状态机；新增守卫：控件 C# 不得出现颜色构造（`SolidColorBrush` / `Brushes.` / `Color.From` 等），`ElTable.xaml` 与 `ElTree.xaml` 必须保持虚拟化开启（`CanContentScroll=True`、`IsVirtualizing=True`、`VirtualizationMode=Recycling`）；`ElTabs` / `ElCarousel` 增加 `[ContentProperty]` 以支持 XAML 直接子项；测试 706 条，截图 102 张 | M5 数据展示与导航交付；**破坏性变更**：无（全部为新增控件、模型与令牌；守卫仅新增约束） |
| 2026-12-24 | M6：新增 `Base/ElLocale`（`ZhCN` / `EnUS` / `With`）、`Base/ElConfigScope`（继承式 `Locale` / `Theme` 附加属性）、`Theme/ElThemeSerializer`（JSON 导入导出）、`Automation/` 下 10 个主要控件 `AutomationPeer`、内置示例主题 `Ocean` / `Violet`、`ElConfig.DefaultLocale`、`ElUpload.PreviewText`；控件内置文案改为从语言包读取；新增 `docs/THEMING.md`、`docs/MIGRATION.md`、`docs/PERFORMANCE.md`、`README.md`、`LICENSE`；NuGet 包元数据与符号包；Demo 新增 `AdminPage` 与截图 103–106；测试 896 条 | M6 v1.0 交付；**破坏性变更**：`ElMessageBoxOptions.ConfirmButtonText` / `CancelButtonText` / `InputErrorMessage` 默认值由固定中文改为 `null`（使用当前语言包文案；中文下行为不变，显式赋值仍优先）。迁移：无需改动代码，需固定文案时显式赋值 |
| 2026-12-24 | WPF 原生能力：新增 `Native/` 模块（`ElWindow` / `ElWindowService`、`ElSystemMessage`、`ElSystemNotification`）与 `Themes/Controls/ElWindow.xaml`；`ElWindowOptions` / `ElSystemMessageOptions` / `ElSystemNotificationOptions` 置于 `Models/`；`ElPlus.Wpf.csproj` 增加 `Microsoft.WindowsDesktop.App.WindowsForms` 框架引用；Demo 新增 `NativePage` 与截图 115 / 116；测试 943 条 | 独立窗口 / 系统消息 / 系统通知属于 WPF / Windows 原生能力，与 Element Plus 对齐层分开：不经过 `OverlayManager`、不监听系统事件；**破坏性变更**：无（新增模块，对齐层浮层约束不变） |
| 2026-12-24 | WinForms 原生重写 Phase 0 / 1：新增 `ElPlus.Core`（迁移 `ElClock` / `ElDateEngine` / `ElDateCell` / `ElTimeEngine` / `ElSize` / `ElThemeMode` / `OverlayPlacement`，新增 `ElColor` / `ElTokenPalette` / `ElThemeSpec` / `ElBuiltInThemes` / `ElTokenSnapshot`）；新增 `ElPlus.WinForms`（GDI+ 自绘基础、主题服务与作用域、`ElWinOverlayManager`、`ElButton` / `ElTag` / `ElInput` / `ElTooltip` / `ElDialog`）；新增 WinForms Demo（4 张截图 `artifacts/winforms-shots`）与 STA 测试 / 守卫 20 条；WPF 943 条测试保持通过 | **破坏性变更**：`src/ElPlus.Wpf` 内 `ElClock` / `ElDateEngine` / `ElDateCell` / `ElTimeEngine` / `ElSize` / `ElThemeMode` / `OverlayPlacement` 的物理文件迁至 `ElPlus.Core`，命名空间不变（`ElPlus`），WPF 通过 `ProjectReference` 继续暴露且公共 API 不变；WinForms 为独立程序集，不引用 WPF |
| 2026-12-25 | WinForms 语义对齐 Round 19：`ElTreeNode.IsLeaf` 由 `bool` 改为三态 `bool?`（`null` = 未知、`false` = 有子节点但未加载、`true` = 叶子），对齐 Element Plus 懒加载语义；原「`IsLeaf => Children.Count == 0`」推导语义移入新属性 `HasChildren`；`ElTree` / `ElTreeSelect` 内部判断全部改用 `HasChildren` | 懒加载需要区分「确认无子节点」与「尚未加载」；**破坏性变更**：写 `if (!node.IsLeaf)` 的代码需改为 `if (!node.HasChildren)`。`IsLeaf = true/false` 字面量赋值仍可编译（`bool` 隐式转 `bool?`），仅 `IsLeaf == false` 以外的空值判断语义有变。已检查 `src/ElPlus.WinForms` 与 Demo 全部使用点，无遗留编译问题 |
| 2026-12-26 | 工程基建（P1-4）：三个库工程接入 `Microsoft.CodeAnalysis.PublicApiAnalyzers`（`4.14.0`，`PrivateAssets="all"`），固化 `PublicAPI.Shipped.txt` / `PublicAPI.Unshipped.txt` 基线（Core 239 / Wpf 5,289 / WinForms 3,314，共 8,842 条）；`ElPlus.Wpf.csproj` 对 WPF `PresentationCore` `Geometry` 可空盲区引起的 `RS0041` 豁免；`ElTheme.Apply` / `OverlayManager.Show` 两处 v1.0 既有双入口重载局部 `#pragma` 豁免 `RS0026`；`ElPlus.Core` / `ElPlus.WinForms` 补齐 `Authors` / `PackageTags` / `PackageReadmeFile`（打包 `README.md` 与 `LICENSE`） | 把破坏性公共 API 变更从人工登记升级为 CI `-warnaserror` 自动拦截（删改公共成员触发 `RS0017`，新增未登记成员触发 `RS0016`）；**破坏性变更**：无（纯编译期门禁，0 运行时依赖） |
| 2026-12-26 | P2-3 多目标：`ElPlus.Core` 与 `ElPlus.WinForms` 增加 `net48` 目标（§2 表格同步）。兼容方式：双目标统一调用点走内部 `ElMath.Clamp` / `ElMathF` / `ElGuard.ThrowIfNull` / `ElSplit.SplitTrim`（`Compat/ElCompat.cs`，net9 下纯转发），`TextBox.PlaceholderText` 走 `ElTextBoxHelper`（net48 用 Win32 `EM_SETCUEBANNER`），attribute / Index / Range / ISOWeek 等由 PolySharp（`PrivateAssets="all"`，0 运行时依赖）与少量 `#if NETFRAMEWORK` 桥接；`IsAotCompatible` 仅对 net9 生效 | 存量 .NET Framework 企业用户需要 net48 包（AntdUI / SunnyUI 同策略）；**破坏性变更**：无（公共 API 不变，nuget 包新增 `lib/net48` 目录） |
| 2026-12-27 | 本地化统一（评估整改 P1-1）：新增 Core `ElLocaleData`（8 语言 × 99 键，作为 WPF / WinForms 唯一文案数据源）；新增 WinForms `ElWinLocale` 门面与 `ElControlBase.OnLocaleChanged`；控件默认文案统一改为“空字符串 = 跟随当前语言包”；`ElLoading.Show` 与 `ElMessageBox.Alert / Confirm / Prompt` 的可选参数默认值改为 `null`（取语言包），`ElDialogOptions.ConfirmText / CancelText` 默认空字符串；`ElImage.ErrorText` 默认中文改为“加载失败”；`ElFormItem` 默认校验消息改为语言包统一文案 | 评估结论 P1-1：WinForms 侧中文硬编码收口，与 WPF 共用同一套 8 语言数据；**破坏性变更**：默认参数签名与默认文案语义变化（中文下行为基本不变），需固定文案时显式赋值；迁移方式见 `CHANGELOG.md` 评估整改 Round 1 |
| 2026-12-27 | net48 分支进 CI（评估整改 P2-4）：`tests/ElPlus.WinForms.Tests` 改为 `net9.0-windows;net48` 双目标（加 PolySharp 编译期补可空性 / 现代语法）；内部 `ElTextBoxHelper.GetPlaceholder` 在 net48 下记录最近一次应用的占位文本（系统 `EM_GETCUEBANNER` 读回不可靠）；CI 拆成「net9.0-windows」「net48」两步分别跑全量测试 | 评估结论 P2-4：此前 CI 只构建 net48、不跑测试，.NET Framework 分支行为无回归保护；**破坏性变更**：无（仅测试工程与 CI，库公共 API 不变） |
| 2026-12-27 | XML 文档覆盖机械保证（评估整改 P2-6）：新增 `tests/Shared/ElDocumentationGuard.cs`（反射枚举公共类型 / 成员 → 查 `*.xml` 的 `<member>` 条目；忽略编译器生成成员、枚举 `value__`、record 位置属性、委托方法）与两套测试工程的 `DocumentationGuardTests`；补齐 296 处缺口（`IconGen` 为 293 个图标字段生成 `<summary>`，`ElIcons` 类注释、`ElValidate.GetState / SetState` 注释）；`CS1591` 继续豁免（保护成员与重写方法不要求文档） | 评估结论 P2-6：文档覆盖从人工约定升级为 CI 门禁，新公共 API 漏写中文文档即红；**破坏性变更**：无（仅生成物注释与测试，公共 API 签名不变） |
| 2026-12-28 | AI 场景组件 M1（`docs/AI-UI-PLAN.md`）：新增 `ElPromptComposer` / `ElReasoningTrace` 及模型 `ElPromptAttachment` / `ElReasoningStepStatus` / `ElReasoningStep`（WPF + WinForms 两端）；WPF 新增 PromptComposer / ReasoningTrace 组件令牌组与 `Themes/Controls/*.xaml` 并注册 `Foundation.xaml`，WinForms 自绘实现（内部编辑器字体走 `ElTrackedFont`）；Demo 新增「AI 场景」页与截图基线 WPF 117 / 118、WinForms wf-27 / wf-28；测试 WPF 966 条、WinForms 344 条（net9.0-windows / net48 双目标）；README 计数同步为 92 / 96 / 93 / 96 | AI 原生界面元素批次 M1 交付（见 `docs/AI-UI-PLAN.md`）；**破坏性变更**：无（全部为新增控件、模型、令牌与样式；`ElPromptComposer.xaml` 新增局部样式键 `ElPromptComposerRemoveButton`，未改动既有令牌或控件语义） |
| 2026-12-28 | AI 场景组件 M2（`docs/AI-UI-PLAN.md`）：新增 `ElChatStream` / `ElToolCallCard` / `ElDiffView` / `ElCitationList` 与模型 `ElChatStreamMessage` / `ElToolCallStatus` / `ElToolCall` / `ElDiffLineKind` / `ElDiffDecision` / `ElDiffLine` / `ElDiffBlock` / `ElCitationItem` 及事件参数（WPF + WinForms）；WPF 新增 4 组组件令牌与 `Themes/Controls/*.xaml` 并注册 `Foundation.xaml`（局部按钮样式键 `ElChatStreamRetryButton` / `ElDiffAcceptButton` / `ElDiffRejectButton` / `ElCitationItemButton`），WinForms 新增 4 个原生自绘控件；Demo 新增「AI · 对话 / 工具 / 差异」页与截图基线 WPF 119 / 120、WinForms wf-29 / wf-30，WinForms 侧栏扩充为 15 个导航按钮；测试 WPF 972 条、WinForms 349 条（net9.0-windows / net48 双目标）；README 计数同步为 96 / 100 / 97 / 100 | AI 原生界面元素批次 M2 交付（见 `docs/AI-UI-PLAN.md`）；**破坏性变更**：无（全部为新增控件、模型、令牌与样式；WinForms 侧栏布局与截图基线随新增导航项更新，未改动既有公共 API 或控件语义） |
| 2026-12-28 | AI 场景组件 M3（`docs/AI-UI-PLAN.md`）：新增 `ElArtifactCard` / `ElAgentPlan` / `ElContextMeter` / `ElModelPicker` / `ElSuggestionChips` / `ElInlineAiToolbar` 与模型 `ElArtifactKind` / `ElAgentStepStatus` / `ElAgentStep` / `ElModelOption` / `ElSuggestionItem` / `ElInlineAction` / `ElContextMeterState` 及事件参数（WPF + WinForms）；WPF 新增 6 组组件令牌与 `Themes/Controls/*.xaml` 并注册 `Foundation.xaml`（局部样式键 `ElArtifactDownloadButton` / `ElAgentPlanRetryButton` / `ElContextMeterBar` / `ElModelPickerItemTemplate` / `ElModelPickerListItem` / `ElModelPickerList` / `ElModelPickerPopupSurface` / `ElModelPickerToggleButton` / `ElSuggestionChipButton` / `ElInlineAiToolbarActionButton`），WinForms 新增 6 个原生自绘控件与辅助面板 `ModelDropdownList`（浮层经 `ElWinOverlayManager.ShowDropdown`）；Demo 新增「AI · 产物 / 计划 / 用量」页与截图基线 WPF 121 / 122、WinForms wf-31 / wf-32，WinForms 侧栏扩充为 16 个导航按钮并整批重拍 32 张基线；测试 WPF 979 条、WinForms 356 条（net9.0-windows / net48 双目标）；README 计数同步为 102 / 106 / 103 / 107 | AI 原生界面元素批次 M3 交付（见 `docs/AI-UI-PLAN.md`）；**破坏性变更**：无（全部为新增控件、模型、令牌与样式；`ElContextMeter` 在 WPF 对负值抛 `ArgumentException`、WinForms clamp 为 0 已登记为已知取舍；WinForms 侧栏布局与截图基线随新增导航项更新，未改动既有公共 API 或控件语义） |
| 2026-12-29 | v1.2.0 客户端提效组件、WPF 图表与工业小件：新增 WPF + WinForms 10 个客户端组件（`ElListBox` / `ElPathPicker` / `ElToolBar` / `ElStatusBar` / `ElSidePanel` / `ElSearchBox` / `ElCommandPalette` / `ElNotificationCenter` / `ElWizard` / `ElImageCropper`）、WPF 图表（`ElChart` / `ElPieChart` / `ElRadarChart`）与 4 个工业小件（`ElBattery` / `ElSignal` / `ElLedLabel` / `ElGauge`），并新增 3 个命令面板语言键；**破坏性变更**：WinForms `ElButton.Text` 改名为 `TextButton`、`ElInputNumber.Controls` 改名为 `ShowControls`（WinForms 基类 `Control` 已有同名成员，原布尔语义迁移到新属性，旧名不再可用）；WinForms `ElTreeNode.IsLeaf` 三态语义同前 | v1.2.0 交付；公共 API 变更见 `CHANGELOG.md` v1.2.0、`docs/CLIENT-COMPONENT-GAP-SDD.md`；迁移：`button.TextButton = true`、`inputNumber.ShowControls = true` |
| 2026-12-30 | v1.3.0 AI 场景组件 M4（`docs/AI-UI-PLAN.md`）：新增 `ElApprovalCard` / `ElTerminalView` / `ElAgentTree` / `ElMarkdown` 流式增强（WPF + WinForms）及对应模型 / 令牌 / 样式 / Demo / 测试 | M4 交付；**破坏性变更**：无（新增控件与增强能力；`ElMarkdown` 流式 API 为新增成员） |
| 2026-12-30 | v1.4.0 ElPlus MCP Server：新增 `tools/ElPlus.Mcp` 只读 stdio MCP 服务端（9 工具 + 资源，零第三方依赖）与 `tests/ElPlus.Mcp.Tests`、`docs/MCP.md` / `docs/MCP-INTEGRATION.md`；CI 增加 MCP 测试 | 面向编码 Agent 的仓库知识入口；**破坏性变更**：无（新增工具工程，不影响库公共 API） |
| 2026-12-30 | 本地日记应用与编辑器增强：新增 `src/ElPlus.DiaryDemo`（eDiary 风格本地日记应用，示例实战 + 缺陷回归）与 `tests/ElPlus.DiaryDemo.Tests`；WPF `ElRichText` / `ElMarkdown` 富文本工具栏、图片附件、格式互转与 HTML 导出增强 | DiaryDemo 示例与真实场景缺陷回归；**破坏性变更**：无（既有控件仅新增成员与行为修复） |
| 2026-12-30 | 景深视觉体系（WPF）：`Primitives.xaml` 新增 `ElShadowPressed` / `ElHighlightOpacity` / `ElHighlightSubtleOpacity` / `ElInsetShadowOpacity`，分级阴影 `ElShadowLighter/Light/Base/Dark` 模糊/深度/透明度整体提升；组件令牌 `ElButtonShadow*` / `ElInputShadow*` / `ElSegmented*` 与 `ElCardShadow` / `ElPopupShadow` / `ElMessageShadow` / `ElNotificationShadow` / `ElTableFixedShadow` / `ElBacktopShadow` / `ElDialogShadow` 默认值调整；模板新增独立 `PART_Shadow` / `PART_Highlight` / `PART_Inset` 层 | 景深视觉升级；**破坏性变更（视觉默认值变化）**：按 §13「改默认值导致视觉变化」登记——依赖旧阴影强度的主题可通过 `WithToken` 覆盖对应 `ElShadow*` 恢复；§11 增补「景深与表面层次」约束并同步 `AGENTS.md` 铁律摘要 |
| 2026-12-30 | Qt（PySide6）ElQT：新增 `src/ElPlus.Qt`（覆盖 128 个 WPF 公开 `El*` 类型对照、8 套主题、共享导出数据 `elqt/data`、`ElOverlayManager`、`tests/ElPlus.Qt.Tests`） | 新增 Python/Qt 实现，仅依赖标准库 + PySide6；**破坏性变更**：无（独立实现，不影响 .NET 公共 API） |
| 2026-12-30 | QtCpp（Qt 6 / C++17）：新增 `src/ElPlus.QtCpp`（静态库 `ElPlusQt` / alias `ElPlus::Qt`、13 页 Demo、31 张截图、3 套 QtTest、`tools/elqt_cpp_guard.py` / `elqt_cpp_coverage.py`、CI Qt job）；复用 `src/ElPlus.Qt/elqt/data` 导出数据 | 新增 Qt C++17 实现，仅依赖 Qt 官方模块 + C++ 标准库；**破坏性变更**：无（独立实现，不影响 .NET 公共 API） |
| 2026-12-30 | 代码审核整改（`docs/AUDIT-2026-12-30.md` / `docs/AUDIT-FIX-SDD.md` S0–S6）：修复 QtCpp / WPF / WinForms / ElQT / 工具链的 P1 项与高价值 P2；补齐三端守卫与负向自检；WPF 新增 `ElProgressStripeOpacity` / `ElLoadingMaskOpacity` 令牌并对齐 ElQT / QtCpp；同步文档计数、生成物与截图基线（WPF 130 / WinForms 36 / WeChatDemo 1 / QtCpp 31）；测试 WPF 1074 条、WinForms 381 条（双 TFM）、DiaryDemo 38 条、MCP 13 条、ElQT 119 条、QtCpp 35 个测试函数 | 行为变更：`ElThemeSpec.WithToken/WithPadding` 未知键改为抛 `ArgumentException`（原静默忽略）；WPF `ElCommandPalette.Open()` 支持已挂可视树实例；WinForms `ElToolBar/ElStatusBar` 主题感知与 `ElWizard/ElSidePanel/ElPathPicker` 尺寸令牌化；**破坏性变更**：无公共类型 / 成员删除或重命名（`ElContextMenu` 物理文件迁至 `Overlay/`，命名空间与公共 API 不变） |
| 2026-12-30 | 广度 / 深度 / 视觉与美观性打磨：WinForms Demo 卡片景深与响应式满宽布局、`ElCard` 景深同步；WinForms `ElTransfer` 滚轮滚动 / 滚动条、`ElCalendar` Enter / Space；QtCpp 总览页展示 118 覆盖与质量指标并加 Demo 过时计数守卫；WPF Demo 品牌与 v1.4.0 对齐；测试 WPF 1075、WinForms 385（双 TFM）、DiaryDemo 38、MCP 13、ElQT 119、QtCpp 35 个测试函数；截图基线重拍 WPF 130 / WinForms 36 / QtCpp 31 | 视觉与交互打磨（视觉默认值变化：WinForms `ElCard` 由直角填充改为圆角分层阴影 / 顶部高光，可使用 `Shadow` 切换常显或悬停）；行为新增：`ElTransfer.OnMouseWheel` 滚轮滚动、`ElCalendar` Enter / Space 确认；修复 `ElWinTheme` 逗号字体族未解析（回退成 `Microsoft Sans Serif`）与切换 `Fluent` 主题后占位符绘制崩溃；**破坏性变更**：无 |
| 2026-12-31 | 风格主题扩展：参考 Material Design 3、IBM Carbon、Nord、Catppuccin Mocha 新增 `Material` / `Carbon` / `Nord` / `Catppuccin` 四套内置风格主题（共 13 套，Core / WPF / WinForms / ElQT / QtCpp 全端数据与 Demo 同步，语义色种子色纳入导出链路）；WPF 主题页主题按钮改为可换行并新增当前主题 9 色色板预览；WinForms 概览页主题按钮高亮当前主题并动态显示 13 套；QtCpp 额外主题截图扩展为 8 套（共 58 张）；截图基线 WPF 136 / WinForms 42 / QtCpp 58 / ElQT 32；测试计数不变（WPF 1076、WinForms 394 × 2、DiaryDemo 38、MCP 13、ElQT 120、QtCpp 35 个测试函数） | 主题数据化新增 `ElThemes.Material/Carbon/Nord/Catppuccin` 与 `ElBuiltInThemes.Material/Carbon/Nord/Catppuccin`；`tools/elqt_export.py` 支持解析 `WithSemanticColors`；**破坏性变更**：无（均为新增主题与 Demo 细节，不修改既有 API） |
| 2026-12-31 | 广度 / 深度 / 视觉强化：新增第 9 套内置深色主题 `Midnight`（Core / WPF / WinForms / ElQT / QtCpp 全端数据与 Demo 同步，含 ElQT 主题与令牌页）；WinForms 新增原生矢量图标控件 `ElIcon`（IconGen 生成 293 图标原始路径 + 完整 SVG path 解析器含椭圆弧 / 三次与二次曲线 / 相对命令 + 主题与 DPI + Spin 旋转，`ElWinIcons.g.cs`）；WinForms Demo 统一状态横幅、品牌 / 侧栏矢量图标与 ElIcon 示例卡；WPF 主题页补齐 Fluent / Midnight，截图基线 WPF 132 / WinForms 38 / QtCpp 54 / ElQT 32；测试 WPF 1076、WinForms 394（双 TFM）、DiaryDemo 38、MCP 13、ElQT 120、QtCpp 35 个测试函数 | 主题数据化新增 `ElThemes.Midnight` / `ElBuiltInThemes.Midnight` 与图标尺寸标量令牌 `ElIconSizeSmall/Default/Large`、`ElIconSpinDuration`（Core 快照默认 14 / 16 / 18 / 1000ms）；WinForms 新增 `ElIcon` 公共控件与 `DrawIcon/Exists/Names`；**破坏性变更**：无（均为新增主题 / 令牌 / 控件，不修改既有 API） |
| 2026-12-31 | 四端 Demo 一致性：WinForms Demo 外壳重构（1180×800、224 侧栏、顶栏标题 + 主题切换、分组扁平导航、底部品牌卡）；QtCpp Demo 13→24 页、ElQT Demo 7→14 页（不删除任何示例控件）；四端窗口统一 1180×800；QtCpp / ElQT 内容区滚动与总览页修复；测试 WPF 1076、WinForms 385（双 TFM）、DiaryDemo 38、MCP 13、ElQT 119、QtCpp 35 个测试函数；截图基线 WPF 130 / WinForms 36 / QtCpp 53 / ElQT 30 | 视觉与信息架构统一（WPF / WinForms / QT 菜单粒度趋同，Qt 端按领域拆分页面）；**破坏性变更**：无（仅 Demo / 截图基线变更，不影响公共 API） |
| 2026-12-31 | 新增组件扩充（四端同步）：`ElKbd` 键帽 / `ElNoticeBar` 公告条 / `ElPinBox` 分格验证码（含 WPF 只读模型 `ElPinBoxCell`）；组件令牌 `ElKbd*` / `ElNoticeBar*` / `ElPinBox*` 加入 `ElComponentTokens.cs` 并导出 `tokens.json`；WPF 控件 118 → 121（公开 `El*` 类型 132，含 11 个模型 / 静态服务）；WPF / WinForms Demo 新增「新组件」页与截图（基线 WPF 138 / WinForms 44）；ElQT 杂项页、QtCpp 更多组件页纳入演示；QtCpp 工厂 131、测试函数 36（汇总 42）；测试 WPF 1089、WinForms 398 × 2、DiaryDemo 38、MCP 13、ElQT 124 | 新增公共类型 `ElKbd` / `ElNoticeBar` / `ElPinBox`（WPF / WinForms）与 `ElPinBoxCell`（WPF 只读单元格模型），Qt 端同名类；`ElNoticeBar` 复用 `ElAlertType`；**破坏性变更**：无（纯新增，不修改既有 API） |
| 2026-12-31 | 深度优化批次：QtCpp 行为测试覆盖 91/121 → 121/121（100%，为 30 个控件补齐行为断言，测试函数仍 36）；WinForms `ElTree` / `ElTransfer` 可见行区间绘制与 `ObservableCollection` 重建抑制；`ElPinBox` 四端新增剪贴板粘贴与活动格退格语义（WPF/WinForms `internal PasteFromClipboard`，Qt 端 `paste()`，QtCpp 公共头新增 `paste()`）；测试计数不变（WPF 1089、WinForms 398 × 2、DiaryDemo 38、MCP 13、ElQT 124、QtCpp 36 个测试函数） | 行为增强：`ElPinBox` 支持 Ctrl+V 粘贴，Backspace 删除当前活动格字符；WinForms 树 / 穿梭框绘制优化；QtCpp 行为覆盖与 Demo 总览指标同步；**破坏性变更**：无（`ElPinBox` 为 2026-12-31 新增控件，行为调整不涉及既有 API） |
| 2026-12-31 | ElDiary（eDiary 1:1 复刻应用）：新增 `src/ElPlus.QtCpp/diary/`（`ElDiaryCore` / `ElDiaryUi` 静态库 + `ElDiary.exe`，CMake 选项 `ELPLUS_QT_BUILD_DIARY` 顶层默认 ON）；1:1 主界面（标题栏 / 11 项菜单 / 48px 导航栏 / 190px 侧栏含搜索、日历、标签、年-月-日目录树 / 标尺与富文本编辑页 / 格式工具栏 / 附件栏 / 状态栏）、6 套皮肤（映射 ElPlus 主题）、6 个页面（首页 / 文档 / 日历 / 同步 / 设置 / 账号）、模板与皮肤选择器、自有 `.edf`（`ELDIARY-EDF 1` + JSON）存储与自动保存、导入导出、快捷键；新增 `tests/test_diary.cpp`（13 个 QtTest 函数，QtCpp 4 套件 49 个测试函数 / 汇总 55 项）；`tools/elqt_cpp_guard.py` 将 `diary/` 纳入调试残留与语言键检查；截图基线新增 `artifacts/ediary-shots/`（13 张：6 皮肤 + 6 页面 + 格式工具栏，不纳入视觉回归） | 新增应用工程与 4 个 CMake 目标（`ElDiaryCore` / `ElDiaryUi` / `ElDiary` / `test_diary`），不改动 `ElPlusQt` 公共 API；`.edf` 为自有文本格式，不读取 / 不修改 eDiary 加密二进制文件；云同步 / 会员 / AI / PDF / MCP 等在线或高级功能未实现（同步页为本地模式）；**破坏性变更**：无 |
| 2026-12-31 | ElDiary 第二轮功能补齐（仍为 `src/ElPlus.QtCpp/diary/`）：数据模型 v2（附件 / 日历备忘 / Markdown / 标签 / 文档标志 / 加密 `ELDIARY-EDF 2` 4096 轮 SHA-256 + 流加密 + MAC / 备份轮换与恢复 / 合并分卷 / 统计算法 / DayOne 与文本批量导入 / PDF 导出）；新增 `DiaryDialogs.h/.cpp`（行列表 / 密码输入 / 查找替换 / 附件管理 / 统计图表 / 本地 AI / 大纲 / Markdown 编辑器 / 备忘表单 / 独立阅读窗 / 图片查看器）；编辑区 Markdown 模式与大纲、拖放 / 粘贴图片、右键菜单（朗读 / 独立阅读 / 导出 PDF / 浏览图片）、查找替换、附件（链接 / 文件 / 图片 / 批注）、日历备忘（重复 / 提醒 / 编辑 / 删除）、备份恢复、拆分合并、DayOne 导入、文件夹同步（手动 + 每 10 分钟自动）、本地离线写作助手、模板扩充至 10 个、文档卡片视图、设置 7 开关与配置持久化 `eldiary-config.json`；`tests/test_diary.cpp` 13 → 19 个 QtTest 函数（QtCpp 4 套件 49 → 55 个测试函数 / 汇总 55 → 61 项）；重拍 13 张 `artifacts/ediary-shots/` 基线 | 不改动 `ElPlusQt` 公共 API；服务端能力（账号登录 / 远程云同步 / 会员 / 在线皮肤商店）明确不实现，同步以文件夹同步替代；`.edf` 仍为自有格式不读取 eDiary 加密文件；**破坏性变更**：无 |
| 2026-12-31 | ElDiary 编辑器补强与 MCP：富文本新增上标 / 下标 / 字体对话框 / 文字颜色 / 背景色 / 首行缩进 / 增减缩进 / 行距 / 粘贴纯文本 / 插入日期时间 / 代码块 / 符号表情 / 打印与打印预览（`Qt6::PrintSupport` 官方模块，仅 ElDiary 应用）/ 导出单篇为长图 PNG / 数学表达式计算；格式工具栏新增字体 / 颜色 / 高亮按钮；Markdown 编辑器回车自动续写列表与有序列表递增、空项退出、Tab / Shift+Tab 缩进；新增 `DiaryMcp.cpp` 可执行 `ElDiaryMcp`（stdio JSON-RPC 2.0，initialize / ping / tools/list / tools/call / resources/list / resources/read，11 个工具读写 `.edf`，支持加密密码与自动备份）；`tests/test_diary.cpp` 19 → 21 个 QtTest 函数（QtCpp 57 函数 / 63 项），重拍 13 张 `artifacts/ediary-shots/`；未实现清单：农历 / 人生月历、纸纹与模板宏、自定义工具栏、格式刷、样式下拉、简繁转换、图片编辑器、WebDAV / FTP / S3 云同步与账号 / 会员仍未实现并写入 README | 不改动 `ElPlusQt` 公共 API；`ElPlus.QtCpp` 库依赖仍仅 Core / Gui / Widgets / Svg，新增 PrintSupport 仅用于 ElDiary 应用；`ElDiaryMcp` 为独立控制台目标，零第三方依赖；**破坏性变更**：无 |
| 2026-12-31 | ElDiary 存储层切换为 SQLite：`DiaryModel` 以 Qt 官方 `Qt6::Sql`（`QSQLITE` 驱动，零第三方依赖）实现 `meta` / `entries` / `attachments` / `memos` / `tags` 五表事务读写，默认文件 `data/我的日记本.db`；访问密码改为字段级加密（随机盐 + 4096 轮 SHA-256 派生 + 流加密 Base64，`meta` 存 salt / verifier），明文库不出现正文、加密库不出现明文内容；保留旧版 `ELDIARY-EDF 1/2` 文本格式兼容读取与 `serialize/deserialize` 快照；分卷/同步/MCP 全部读写 `.db`；`ElDiaryCore` 链接 `Qt6::Sql`，Windows windeployqt 增加 `qsqlite` 插件；`tests/test_diary.cpp` 增加 SQLite 文件头 / 表结构 / 明文与密文静态检查 / 旧版兼容用例（仍为 21 函数，QtCpp 57 函数 / 63 项）；重拍 13 张 `artifacts/ediary-shots/` | 不改动 `ElPlusQt` 公共 API；ElPlusQt 库依赖仍为 Core / Gui / Widgets / Svg；旧 `.edf` 文件可打开并自动迁移；远程服务器功能确认不在需求范围；**破坏性变更**：ElDiary 新保存文件由 `.edf` 文本改为 SQLite `.db`（旧 `.edf` 仍可加载） |
| 2026-12-31 | ElDiary 商用级编辑区与可靠性增强：富文本整段选区格式与切换、行距 / 缩进保留、表格 Tab 切换与末格加行、图片尺寸调整、链接表单与打开、查找替换回绕 / 反向 / 可撤销全部替换、扩展快捷键；Markdown 行号 / 当前行高亮 / 语法高亮 / 空选区格式落点 / 整段列表与引用切换；图片改相对路径、HTML 导出内嵌 data URI、迁移后仍可显示与导出、附件去重；原子保存与原子加载、自动保存 1s 防抖 + 15s 强制落盘、编辑同步 160ms 合并、备份 300s 节流、光标与滚动记忆、关闭保存失败不退出；`ElMarkdown` 新增 `setBaseDirectory` / `baseDirectory`；`tests/test_diary.cpp` 新增 `editorCommercialFeatures`（22 函数：20 用例 + init/cleanup；QtCpp 58 函数 / 64 项）；重拍 13 张 `artifacts/ediary-shots/` | `ElMarkdown` 新增 `setBaseDirectory` / `baseDirectory`（非破坏性）；新增 `DiaryLinkContent`、`DiaryMarkdownSource`（行号 + 语法高亮 + 当前行高亮）；ElDiary 新增公开接口 `insertImageFile` / `imageCountInEditor` / `resizeImageAtCursor` / `findNextInEditor` / `replaceAllInEditor` / `setEditorZoom` / `editorZoom`；文件仍为 SQLite `.db`，无数据格式破坏性变更 |
| 2027-01-01 | ElDiary 非云本地功能补齐：新增 `DiaryLunar`（1900–2100 农历 / 节日 / 干支 / 生肖 / 年龄月数）、`DiaryChinese`（OpenCC 单字映射简繁转换）、`DiaryExtras`（10 模板与宏展开 / 6 纸张 / 7 样式 / 27 命令 / 每日一句 / 纸纹平铺）、`DiaryTools`（人生月历 / 图片编辑器 / Word 分页视图 / 模板 / 纸张 / 样式管理器 / 自定义工具栏）；日历与侧栏显示农历，日历页与工具菜单新增人生月历；格式栏新增样式下拉、自定义工具栏与格式刷高亮，纸张改平铺纸纹并按条目写入 SQLite `entries.paper`（旧库自动兼容，字段级加密）；富文本支持 `applyParagraphStyle` 整段重置、格式刷单次 / 连续、选区 / 整篇简繁转换、农历日期插入、图片编辑器（双击 / 右键「编辑图片」回写原图并刷新资源）、Word 分页视图（`view.pageView` / `Ctrl+Shift+P`，只读 A4 分页 + `renderPage`）；配置新增自定义模板 / 纸张 / 样式 / 默认项 / 工具栏命令 / 出生日期；修复 `QTextFragment::position()` 被二次加 `block.position()` 导致的非首段格式与图片定位错位及样式管理器保存丢字段；`tests/test_diary.cpp` 新增 2 个用例（共 24 函数，QtCpp 60 函数 / 汇总 66 项）；重拍 13 张 `artifacts/ediary-shots/`；同步 `AGENTS.md` 与 ElDiary README | ElDiary 非云功能对齐 eDiary 4.4.4；`ElPlusQt` 公共库 API 与依赖不变（仍 Core / Gui / Widgets / Svg，ElDiary 应用另用官方 Sql / PrintSupport）；新增 ElDiary 公开接口：`setBirthDate` / `templateNames` / `saveTemplate` / `removeTemplate` / `setDefaultTemplate` / `insertTemplate` / `paperNames` / `savePaper` / `removePaper` / `setDefaultPaper` / `applyPaper` / `currentPaperName` / `styleNames` / `saveStyle` / `removeStyle` / `applyParagraphStyle` / `setToolbarCommands` / `availableToolbarCommands` / `startFormatPainter` / `applyFormatPainterToSelection` / `cancelFormatPainter` / `convertEditorText` / `setPageViewEnabled` / `pageView` / `pageCount` 与 `DiaryEntry::paper`；**破坏性变更**：ElDiary 新建 SQLite `entries` 表增加可选 `paper` 列（旧库读取自动兼容，无需迁移）；`DiaryFormatBar` 高度 28 → 32（样式下拉需 32px），`DiaryEditorPane` 富文本区在显示工具栏时 y 80 → 84；云账号 / 远程同步 / 会员 / 在线皮肤商店仍不实现 |
| 2027-01-01 | ElDiary 编辑器格式工具栏默认显示与 eDiary 对齐：`DiaryFormatBar` 左侧固定样式 / 字体 / 字号三个 `ElSelect`（字体预设 10 种、字号预设初号至八号 16 档、默认小四 12pt），新增 `fontFamilySelected` / `fontSizeSelected` 信号与 `setCurrentFontFamily` / `currentFontFamily` / `setCurrentFontSize` / `currentFontSize` / `setFontControlsEnabled`；按钮区新增 A+ / A-（按 16 档字号预设逐档调节）、插入图片 / 表情 / 待办、剪切 / 复制 / 粘贴、撤销 / 重做并支持图标绘制；`DiaryWindow` 新增 `setEditorFontFamily` / `setEditorFontSizePreset` / `adjustEditorFontSize`，`handleCommand` 支持 `format.fontIncrease` / `format.fontDecrease`；默认工具栏改为显示（`editorToolbar` 默认 true、设置页开关默认开、`DiaryEditorPane::m_formatBarVisible` 默认 true），可选命令 27 → 38、默认命令 21 → 27；`eldiary-config.json` 写入 `configVersion: 2`，读取 v1 配置时强制显示工具栏并重置为新默认命令列表；修复浅色纸张在暗色皮肤下正文浅色不可读（`DiaryRichText::applyPageStyle` 按纸张亮度选择正文 / 选区 / 链接色）；新增 Release 构建说明（`build-release` + `-s`），`.gitignore` 忽略 `src/ElPlus.QtCpp/build-release/`；`tests/test_diary.cpp` 补充工具栏默认可见、字体字号 / A+ A- / Markdown 禁用与 v1→v2 配置迁移断言（函数数不变）；重拍 13 张 `artifacts/ediary-shots/`；同步 `CHANGELOG.md`、`AGENTS.md`、ElDiary README | 修复用户反馈「编辑器工具栏看不到、缺字体字号 / 常用编辑按钮」与 Debug 可执行文件 60+ MB 疑问；`ElPlusQt` 公共库 API 与依赖不变；**破坏性变更**：ElDiary `eldiary-config.json` 增加 `configVersion: 2`（v1 配置升级时忽略旧的 `editorToolbar: false` 与旧命令列表），默认编辑区顶部布局为 `y = 84`（工具栏默认显示），`DiaryFormatBar` 左侧控件区宽 292px；截图基线 13 张全部更新 |
| 2027-01-01 | ElDiary 代码块语法高亮：新增公共工具 `ElPlus/ElSyntax.h` / `src/core/ElSyntax.cpp`（`ElSyntaxKind` / `ElSyntaxToken` / `ElSyntaxState` / `ElSyntaxColors`、`elSyntaxNormalizeLanguage` / `elSyntaxLanguages` / `elSyntaxDetectLanguage` / `elSyntaxTokenizeLine` / `elSyntaxToHtml`，支持 14 种语言与跨行块注释 / 三引号字符串状态）；`ElMarkdown::toHtmlFragment` 围栏代码块改用语法着色 HTML 与 Consolas 等宽字体并保留语言标签；ElDiary `DiaryMarkdownHighlighter` 为 Markdown 源码围栏代码块增加 Token 高亮（深 / 浅色自适应、无语言自动探测），`DiaryRichText` 新增 `DiaryRichCodeHighlighter` 对富文本代码块动态叠加语法高亮（切换代码块 / 样式 / 纸张 / 皮肤自动刷新，不写入文档内容）；`DiaryModel::markdownToHtml` / `htmlToMarkdown` 保留围栏代码块与探测语言标记；`tests/test_behavior.cpp` 与 `tests/test_diary.cpp` 在既有用例内补充断言（函数总数不变：ElDiary 24、QtCpp 4 套件 60 函数 / 汇总 66 项）；`ElPlus.h` 纳入 `ElSyntax.h`；同步 CHANGELOG 与 README | 修复用户询问「代码块的语法高亮实现了吗」时确认的缺口；无破坏性变更：ElSyntax 为新增公共工具头，ElMarkdown / ElDiary 行为增强向后兼容；QtCpp 仍零第三方依赖（ElSyntax 仅用 Qt Core） |
| 2027-01-01 | ElDiary 真实交互功能测试与内存预算：新增 `src/ElPlus.QtCpp/diary/DiaryMemory.h/.cpp`（`DiaryMemoryStats` / `currentProcessMemory` / `configureMemoryBudget` / `limitProcessMemoryMb` / `processMemoryLimitMb` / `memoryLimitFromEnvironment` / `formatMemoryStats`；Windows 通过 `GetProcessMemoryInfo` 读取工作集 / 私有内存 / 峰值，通过 Job Object（`JOB_OBJECT_LIMIT_PROCESS_MEMORY | JOB_OBJECT_LIMIT_JOB_MEMORY`）提供进程提交内存硬上限，`QPixmapCache` 上限收紧为 16 MB）并接入 `main.cpp`（`--memory-limit-mb <MB>` / `--memory-limit-mb=<MB>` / 环境变量 `ELDIARY_MEMORY_LIMIT_MB`）；新增 `tests/test_functional.cpp`（QtTest 真实鼠标 / 键盘功能测试：导航栏点击、写今天的日记、富文本键入、Ctrl+A 全选后点击工具栏加粗与 A+、Ctrl+= / Ctrl+0 缩放；Ctrl+N 新建、键入、Ctrl+S 保存、侧栏搜索框输入命中并点击打开、关闭重开校验 SQLite 持久化；Markdown 模式真实键入、预览 HTML、工具栏斜体包裹、Ctrl+Shift+P 分页视图、切回富文本、导出 Markdown / PNG；内存用例断言工作集 / 私有内存 / 峰值工作集 ≤ 100 MB，且 Windows 下对测试进程实际应用并校验 100 MB Job Object 硬上限）；`DiaryWindow::eventFilter` 补齐编辑器焦点下的 `Ctrl+Shift+P` 分页视图快捷键；`tests/CMakeLists.txt` 新增 `test_functional` CTest 目标，`ElDiaryUi` 在 Windows 链接 `psapi`；测试函数 60 → 66（5 套件，QtTest 汇总 66 → 72 项）；同步 `AGENTS.md` / `README.md` / `CHANGELOG.md` | 回应用户「Qt 有没有好的自动化功能测试」与「能否限制内存不大于 100 MB」：已实测 Release 启动工作集约 37 MB / 私有约 17 MB，功能测试全程在 100 MB 内；默认不启用硬上限（避免插入超大图片 / 导出大文件时分配失败），提供 `--memory-limit-mb 100`（或环境变量）开启硬限制；**破坏性变更**：无（`ElPlusQt` 公共库 API 与依赖不变，ElDiary 仅新增可选 CLI 参数与内存保护） |
| 2027-01-01 | ElDiary 独立工程与组件库编辑器能力内化：ElDiary 从 `src/ElPlus.QtCpp/diary/` 迁出为独立 CMake 项目 `src/ElDiary/`（仅构建 `ElPlusQt` 依赖，CMake 选项 `ELDIARY_BUILD_TESTS` 顶层默认 ON、`ELPLUS_QTCPP_DIR` 可覆盖，移除 `ELPLUS_QT_BUILD_DIARY`）；`ElRichText` 内置代码块语法高亮（`ElSyntax` + 主题语义令牌，`setCodeHighlightEnabled` / `refreshCodeHighlight`）与 `setBaseDirectory` / `baseDirectory` / `syncImageResources`，新增公共函数 `elResolveDocumentImages` 供 `ElMarkdown` 与 ElDiary 导出共用；`test_behavior` 新增 `richTextCodeHighlightAndImages`；QtCpp 库 3 套 37 函数 / 43 项，ElDiary 2 套 30 函数 / 30 项；同步 `AGENTS.md` / README / guard / CI | 日常修改 ElDiary 不再全量构建 ElPlusQt Demo / 库测试；**破坏性变更**：ElDiary 目录由 `src/ElPlus.QtCpp/diary` 迁至 `src/ElDiary`，CMake 选项 `ELPLUS_QT_BUILD_DIARY` 移除，独立构建改用 `cmake -S src/ElDiary -B src/ElDiary/build`；ElDiary 专属的 `DiaryRichText::setBaseDirectory` 等成员上移为 `ElRichText` 公共 API（名称与行为不变，原有调用方源码兼容） |
| 2027-01-01 | ElDiary 实体迁出仓库：将 `src/ElDiary` 整体移至 `D:\code\ElDiary`（相对仓库 `../ElDiary`），同时移出 `artifacts/ediary-shots/`；外部独立项目保留 CMake 配置（`ELPLUS_QTCPP_DIR` 自动探测 `../ElPlus/src/ElPlus.QtCpp`），本地构建与 2 套测试（30/30）通过；本仓库 CI 移除 ElDiary 构建 / 测试 / 截图步骤，`tools/elqt_cpp_guard.py` 移除 `src/ElDiary` 扫描，`.gitignore` / 文档同步更新 | 用户要求 ElDiary 作为真实独立项目放在 `D:\code\ElDiary`；**破坏性变更**：本仓库不再包含 ElDiary 源码与截图基线，ElPlus CI 不再构建 / 测试 ElDiary |
