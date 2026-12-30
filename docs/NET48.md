# net48 差异清单（.NET Framework 4.8 分支）

> 适用范围：`ElPlus.Core`（`net9.0;net48`）与 `ElPlus.WinForms`（`net9.0-windows;net48`）。
> `ElPlus.Wpf` 仅 `net9.0-windows`，不提供 net48 程序集。
> 本文列出 net48 与 net9 的**行为差异、已知限制与内部桥接方式**；公共 API 签名两分支完全一致。

## 1. 包与目标框架

| 工程 | net9 | net48 | 说明 |
|---|---|---|---|
| `ElPlus.Core` | `net9.0` | `net48` | 与 UI 无关的核心；NuGet 按目标框架自动选取 `lib/net9.0` / `lib/net48` |
| `ElPlus.WinForms` | `net9.0-windows` | `net48` | GDI+ 自绘控件；0 运行时依赖，不引入任何第三方包 |
| `ElPlus.Wpf` | `net9.0-windows` | — | WPF 仅支持 .NET 9 |
| `tests/ElPlus.WinForms.Tests` | `net9.0-windows` | `net48` | 同一套 385 条 STA 测试在 CI 两个分支各跑一遍 |

## 2. 行为差异与限制

| 能力 | net9 行为 | net48 行为 | 影响与规避 |
|---|---|---|---|
| `TextBox` 占位提示（单行） | 原生 `TextBox.PlaceholderText` | Win32 `EM_SETCUEBANNER`（`ElTextBoxHelper`） | 系统 cue banner **需要应用 manifest 启用 ComCtl32 v6 视觉样式**（WinForms 默认模板自带）；无 manifest 的旧应用不显示单行占位。规避：补 `app.manifest`，或改用多行 `TextArea`（走自绘兜底），或自行绘制 |
| `TextBox` 占位提示（多行 / `TextArea`） | 原生 `PlaceholderText` | `NativeWindow` 子类化拦截 `WM_PAINT` / `WM_PRINTCLIENT`，空文本时叠加灰色提示文字 | 系统 cue banner 不支持多行；自绘路径在屏幕与 `DrawToBitmap` 两条路径均有效。颜色取当前主题 `TextPlaceholder` 令牌（`ElWinThemeManager.ResolveFor(box).Color("TextPlaceholder")`） |
| 占位文本读取（内部 `ElTextBoxHelper.GetPlaceholder`） | 读原生属性 | 记录最近一次应用的文本 | net48 的 `EM_GETCUEBANNER` 在无 manifest 的宿主（如测试进程）返回失败，故不依赖系统读回；仅用于测试 / 诊断，不参与绘制 |
| ISO 周数 / ISO 周年（`ElDateEngine`） | `System.Globalization.ISOWeek` | `Compat/ElCompat.cs` 内的桥接实现（同一算法：以包含周四的年份为准） | 行为一致；桥接实现仅 net48 编译，不影响 net9 |
| 字符串比较 / 拆分辅助 | 直接调用 BCL | 统一走内部 `ElSplit.SplitTrim`、`ElMath.Clamp` / `ElMathF`、`ElGuard.ThrowIfNull`（net9 下纯转发） | 语义一致；调用点不出现 `#if` |
| 可空性 / 现代语法特性 | BCL 自带 | PolySharp（`PrivateAssets="all"`）+ `Compat/ElCompat.cs` 桥接 `IsExternalInit` / `CallerArgumentExpression` / `UnconditionalSuppressMessage` | 编译期特性，0 运行时依赖；公共 API 的可空注解在 net48 下同样携带 |
| `ElMessageBox` 后台线程调用 | `owner.Invoke(factory)` 返回 `object?` | `owner.Invoke(factory)` 返回 `object`，需显式转换 | 纯内部实现细节，公共 API 无差异 |
| `ElPieChart` 扇区填充 | `FillPie(Pen/Brush, RectangleF, …)` 浮点矩形 | 无 `RectangleF` 重载，`Rectangle.Round(sliceRect)` 取整 | 像素级圆角舍入差异（≤1 px），不影响数据表达 |
| NativeAOT | `IsAotCompatible=true` 已验证（`docs/AOT.md`） | 不适用（.NET Framework 无 NativeAOT） | net48 侧仍保持 0 反射绑定风格，未做 AOT 验证 |
| 主题 / 令牌 / 浮层 / 本地化 | 同一套 `ElWinThemeManager`、`ElWinOverlayManager`、`ElWinLocale` | 同一套实现 | 无差异 |

## 3. 已知限制

1. **单行占位依赖视觉样式 manifest**（见上表）：这是 Win32 cue banner 的系统约束，不是 ElPlus 的实现取舍；多行 `TextArea` 自绘路径无此依赖。
2. **测试宿主读不回单行 cue banner**：net48 测试进程无 manifest，`EM_GETCUEBANNER` 返回失败；测试改断言 `ElTextBoxHelper.GetPlaceholder` 记录的文本，屏幕渲染由 WinForms Demo 实拍覆盖。
3. **WPF 控件无 net48 版本**：需要 WPF 的项目请使用 .NET 9。

## 4. 验证方式

```powershell
# 构建 net48 测试分支（0 警告 0 错误）
dotnet build tests\ElPlus.WinForms.Tests\ElPlus.WinForms.Tests.csproj -f net48

# 运行 net48 全量测试（385 条）
dotnet test tests\ElPlus.WinForms.Tests\ElPlus.WinForms.Tests.csproj -f net48

# 运行 net9 全量测试（385 条）
dotnet test tests\ElPlus.WinForms.Tests\ElPlus.WinForms.Tests.csproj -f net9.0-windows
```

CI（`.github/workflows/ci.yml`）的 `build-and-test` 作业对两个分支分别执行上述测试步骤，net48 行为纳入回归门禁。
