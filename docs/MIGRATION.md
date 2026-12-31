# 0.x → 1.0 迁移指南

ElPlus 1.0 冻结公共 API：类型、属性、事件、令牌键不再做未登记的破坏性变更。
本文记录从 0.x（M1–M5 预览版）升级到 1.0 需要注意的差异与迁移方式。

## 1. 三步接入

```csharp
// App.xaml.cs
protected override void OnStartup(StartupEventArgs e)
{
    base.OnStartup(e);
    ElTheme.Apply();   // 必须在使用任何 ElPlus 控件之前调用
}
```

```xml
<Window xmlns:el="clr-namespace:ElPlus;assembly=ElPlus.Wpf">
    <el:ElButton Type="Primary" Content="确定" />
</Window>
```

- 命名空间统一为 `clr-namespace:ElPlus;assembly=ElPlus.Wpf`（模型 / 控件 / 主题均在同一命名空间下）；
- 控件默认样式通过 `Themes/Foundation.xaml` 隐式注册（`TargetType` 不带 `x:Key`），不需要手动合并控件样式字典；
- 运行时零第三方依赖（仅 .NET 9 + WPF）。

## 2. 主题与令牌

| 0.x 写法 | 1.0 写法 | 说明 |
|---|---|---|
| 在控件模板里写颜色 / 字号 | 引用 `ElBrush*` / `ElColor*` / 标量令牌 | 守卫测试会拦截硬编码 |
| `{StaticResource ElBrushPrimary}` | `{DynamicResource ElBrushPrimary}` | 运行时换主题必须动态引用 |
| 修改全局资源字典换肤 | `ElTheme.ApplyTheme` / `ElTheme.Apply(theme)` | 主题是 `ElThemeDefinition` 数据 |
| 手写完整令牌表 | `ElThemes.Light.WithPrimary(...).WithToken(...)` | 派生式主题 |
| — | `ElThemeSerializer.Serialize / Deserialize / Save / Load` | 1.0 新增 JSON 导入导出 |
| — | `ElConfigScope.Theme` | 1.0 新增局部主题作用域 |

新增内置主题：`Ocean`、`Violet`（后续收尾又补齐 `Fluent`、`Midnight`、`Material`、`Carbon`、`Nord`、`Catppuccin`，`ElThemes.BuiltIn` 现为 13 套）。

## 3. 配置、语言与尺寸

| 项 | 1.0 用法 |
|---|---|
| 全局默认尺寸 | `ElConfig.DefaultSize = ElSize.Small;`（等价 `ElSizeScope.Default`） |
| 局部尺寸 | `el:ElSizeScope.Size="Small"` 或控件 `Size="Small"` |
| 全局语言 | `ElConfig.DefaultLocale = ElLocale.EnUS;` |
| 局部语言 | `el:ElConfigScope.Locale="{x:Static el:ElLocale.EnUS}"` |
| 自定义文案 | `ElLocale.EnUS.With(("el.common.empty", "Nothing here"))` |

### 破坏性变更：消息框文案默认值

`ElMessageBoxOptions.ConfirmButtonText` / `CancelButtonText` / `InputErrorMessage` 的默认值从固定中文字符串
改为 `null`（表示使用当前语言包的内置文案）。**行为在中文语言下完全一致**；显式赋值仍然优先。

```csharp
// 0.x / 1.0 均可（显式覆盖）
new ElMessageBoxOptions { ConfirmButtonText = "好的" };

// 1.0 语言包
ElConfig.DefaultLocale = ElLocale.EnUS;
await ElMessageBox.ConfirmAsync("Delete?", "Confirm"); // 按钮自动显示 OK / Cancel
```

### 新增公共成员（非破坏性）

- `ElLocale`、`ElConfigScope`、`ElThemeSerializer`、`ElConfig.DefaultLocale`
- `ElUpload.PreviewText`
- 自动化对等体：`ElInputAutomationPeer`、`ElSelectAutomationPeer`、`ElDatePickerAutomationPeer`、
  `ElTreeSelectAutomationPeer`、`ElCascaderAutomationPeer`、`ElMenuAutomationPeer`、
  `ElDialogAutomationPeer`、`ElTableAutomationPeer`、`ElTabsAutomationPeer`、
  `ElTreeAutomationPeer`、`ElPaginationAutomationPeer`
- 对齐修复（H-01～H-10、M-01～M-53、L-01～L-07）新增的属性 / 事件见 `CHANGELOG.md` 与 `docs/PARITY_FIX_PLAN.md`

## 4. 浮层与交互

- 所有浮层（Tooltip / Popover / Dropdown / Select / DatePicker / Dialog / Drawer / MessageBox / Message / Notification）
  统一经 `OverlayManager` 显示，**不要**再自己创建 `Popup` / `Window` / `MessageBox.Show`；
- 对话框 / 抽屉通过 `IsOpen` 控制，异步关闭用 `CloseAsync()` 配合 `BeforeClose`；
- 表格 / 树的命令式 API 见 `docs/COMPARISON.md`。

## 5. 可访问性

- 主要控件在 `OnCreateAutomationPeer` 返回对应 `*AutomationPeer`；
- 选择 / 日期类控件实现 `IExpandCollapseProvider` + `IValueProvider`；
- `ElDialogAutomationPeer` 实现 `IWindowProvider`；
- `FocusVisual` 使用 `ElFocusRingThickness` / `ElFocusRingMargin` 等令牌；`HighContrast` 主题提供浅 / 深两套高对比中性色。

## 6. 1.0 时点已知限制（历史登记；后续已补齐项以 `docs/BACKLOG.md` 为准）

- `ElCarousel` 1.0 时点为固定间隔切换、无过渡动画（后续已补令牌化淡入过渡）；
- `ElAffix` 1.0 时点仅支持相对目标滚动容器顶部偏移（后续已支持 Top / Bottom）；
- `ElTree` 单条 `Nodes.Add` 会同步重建可见列表，大批量（数千条）逐条添加建议改用绑定数据源或一次性构建；
- 局部主题作用域覆盖的是令牌（颜色 / 尺寸），不重新加载控件模板；
- `ElTable` 的合并单元格、多级表头已支持，但树形懒加载 / 虚拟化组合仍按已登记取舍实现；
- `SourceLink` 1.0 时点待仓库接入 Git 远端（当前已启用并随包发布 `.snupkg` 与 XML 文档）。
