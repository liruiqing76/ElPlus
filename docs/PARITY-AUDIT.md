# Element Plus 语义成员缺口（WPF ↔ WinForms）

统计命令（**唯一的缺口口径来源**，不要再手写临时脚本，历史手写脚本口径漂移过）：

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File tools\parity-audit.ps1 -Detail
powershell -NoProfile -ExecutionPolicy Bypass -File tools\parity-audit.ps1 -Json
```

本机只有 Windows PowerShell 5.1（没有 `pwsh`），脚本必须保持 **纯 ASCII**：5.1 按 ANSI 代码页读取脚本文件，中文注释会解析失败（`Unexpected token ')'`）。中文说明写在本文档里。

## 判定规则

对 `src/ElPlus.Wpf/Controls/El*.cs` 逐个扫描公共成员，与 `src/ElPlus.WinForms/Controls/<同名>.cs` 比对，缺失者计为缺口。

**计入缺口**：公共属性、字段、方法、事件（`public` 且非 `override` / `abstract` / `const` / `static readonly`）。

**只统计文件主类型（同名控件类）的成员**。一个 `.cs` 文件常同时声明门面类与私有辅助类（如 `ElMessage.cs` 里的 `MessageHost` / `MessageEntry` / `HandleBinding`、`ElLoading.cs` 里的 `AttachedLoading` / `ServiceLoadingState`、`ElTable.cs` 里的 `ElTableRowsPanel`）。这些辅助类的公共成员是 WPF 实现细节，不是 Element Plus API；统计它们会把缺口数字虚高（曾让 `ElMessage` 凭空多出 9 项）。脚本用括号深度跟踪定位「最内层所在类型」，只收集主类型内的成员。

**不计入**：

1. **类型声明**（`public enum` / `class` / `record` / `struct` / `interface` / `delegate`）——目标统计的是 Element Plus 的*属性与事件*，WPF 文件里顺带声明的枚举（如 `public enum ElButtonType`）不是属性缺口。
2. **WPF 专有基础设施**——WinForms 自绘不走模板与视觉树，以下成员天然不存在：
   - 生命周期钩子 `On*`
   - 命令 `*Command` / `*Commands` / `CanExecute*` / `Execute`
   - `PropertyChanged` / `Model` / `Item` / `Timer` / `Handle(s)` / `IsClosed` / `Closed` / `Add` / `Remove` / `Change` / `Changed`
   - 由 `System.Windows.Forms.Control` 继承而来的事件（`TextChanged`、`FontChanged`、`BackColorChanged`、`ForeColorChanged`）——WinForms 控件天然继承，无需重新声明
   - 与 `System.Windows.Forms.Control` 已有成员同名且语义冲突的两项：`ElButton.Text`（WPF 为 bool 文字按钮，WinForms `Control.Text` 是按钮标题，已改名 `TextButton`）、`ElInputNumber.Controls`（WPF 为 bool 加减按钮开关，WinForms `Control.Controls` 是子控件集合，已改名 `ShowControls`）。两项已在 `docs/STANDARDS.md` 变更记录登记为破坏性重命名。
   - `IScrollInfo` 全套：`ScrollOwner`、`*Offset`、`Extent*`、`Viewport*`、`Can*Scroll`、`MouseWheel*`、`Line*` / `Page*`、`Set*Offset`、`MakeVisible`、`DoLayout`
   - 模板 / 样式面：`*Template`、`*ClassName`、`ElPopupEffect`、`PopperClass`、`Teleported`、`AppendToBody`
   - 令牌样板：`Size`、`ItemHeight`、`ItemPadding`、`ButtonHeight`、`NodeHeight`、`StepSpacing`
3. **`src/ElPlus.WinForms` 下所有 `El*Options` / `Config` / `Props` / `Settings` / `Model(s)` 类的公共成员**——WinForms 用 Options 对象承载逐实例配置（既定架构，见 `AGENTS.md`），成员落在 Options 上即视为已对齐。

规则变更必须同步修改脚本与本文档；脚本注释里也重复了一遍，避免文档漂移。

## 当前基线

- **`MISSING_TOTAL=0 CONTROLS=0`**（2026-12-26 复测 `tools/parity-audit.ps1 -Detail`；在提交 `9e99d51` 交付 WinForms 原生组件库并清零全部剩余 Element Plus 语义缺口后达成）。
- 历史基线：Round 19 修正统计口径后为 `MISSING_TOTAL=460 CONTROLS=58`（修正前 535 / 65 含嵌套辅助类与继承事件造成的假缺口；当时缺口最集中为 `ElTable` 56、`ElTree` 44、`ElUpload` 33、`ElTreeSelect` 26、`ElCascader` 20、`ElDatePicker` 19 等）。

## 已清零（Round 19 → 9e99d51 全量清零）

`ElMessage`、`ElRichText`、`ElSteps`、`ElRadioGroup`。

`ElRichText` 补齐：`IsReadOnly`（`ReadOnly` 别名）、`Placeholder`（空内容时显示占位标签）、`SelectionChanged`（转发 `RichTextBox.SelectionChanged`）、`SelectionStart` / `SelectionLength`、`InsertLink(text,url)`（写入主色下划线链接）、`InsertImage(url,alt)`（写入斜体占位标记）、`GetXaml` / `SetXaml`（复用 RTF 序列化，WinForms 无 XAML 文档模型）。

`ElSteps` 补齐：`Direction`（新增 `ElStepsDirection` 枚举，垂直布局单独自绘）、`FinishStatus` / `ProcessStatus`（覆盖默认推导，条目自身 `Status` 优先）、`Simple`（只画标题与箭头，高度 32 DIP）、`AlignCenter`（标题围绕圆圈居中）、`Space`（相邻步骤额外间距，`NaN` 为紧凑）。

## 补齐原则

- 只补 **Element Plus 真实语义**（属性 / 事件 / 公开方法）；WPF 侧的 WPF 机制泄漏物不补。
- 补齐项必须有测试（`tests/ElPlus.WinForms.Tests/`）与 Demo（`src/ElPlus.WinForms.Demo/`）。
- 同名同义属性直接对齐；WinForms 已有等价成员时用别名（如 `DisplayText`）而非改语义。
