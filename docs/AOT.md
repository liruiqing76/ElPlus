# NativeAOT 兼容验证报告与使用指南（AOT）

> 对应改进清单 **P2-2**；验证日期：2026-12-26；环境：Windows 11 x64 + .NET 9.0.315 + VS 2022 MSVC 链接器 + Windows SDK 10.0.26100.0。

## 1. 结论总览

| 工程 | AOT 状态 | 说明 |
|---|---|---|
| **`ElPlus.Core`** | ✅ 完全兼容（`<IsAotCompatible>true</IsAotCompatible>`） | 0 条 `IL2xxx` / `IL3xxx` 警告，纳入 CI `-warnaserror` 门禁 |
| **`ElPlus.WinForms`** | ✅ 兼容（`<IsAotCompatible>true</IsAotCompatible>`） | 0 条 `IL2xxx` / `IL3xxx` 警告；所有控件与浮层均为 GDI+ 原生自绘，无动态代码生成（无 `Reflection.Emit` / `Expression.Compile`） |
| **`ElPlus.WinForms.Demo`** | ✅ 实测通过 | `win-x64` NativeAOT 单文件发布（约 22 MB，免 .NET 运行时），`--screenshot` 跑通全部 22 张深浅主题截图，表格/表单/高级输入页视觉核验完整 |
| **`ElPlus.Wpf`** | ➖ 不适用（框架限制） | WPF 依赖 XAML/BAML 运行时加载与反射机制，.NET 平台本身不支持 WPF NativeAOT |

## 2. 本次实测与修复记录

1. **初始扫描**：开启 `<IsAotCompatible>true</IsAotCompatible>` 后，`ElPlus.Core` 为 0 警告；`ElPlus.WinForms` 共发现 6 个控件（`ElTable` / `ElFormItem` / `ElTransfer` / `ElAutoComplete` / `ElCascader` / `ElSegmented`）中 13 处 `GetType().GetProperty / GetField`（`IL2075`）。
2. **首次真机 NativeAOT 运行发现真实裁剪缺陷**：`ElPlus.WinForms.Demo.exe --screenshot` 虽返回退出码 `0`，但肉眼抽检 `wf-11-data-light.png` 发现 `ElTable` 的 6 列（`姓名 / 部门 / 年龄 / 城市 / 状态 / 邮箱`）全部变空——因为 Demo 的 `DemoEmployee` 仅通过字符串 `PropertyName` 反射读取，ILC 将其全部 getter 裁剪。
3. **修复方案**：
   - 新增内部 `ElMemberPathResolver`（`src/ElPlus.WinForms/Base/ElMemberPathResolver.cs`），统一 6 个控件的成员路径读取：
     - **零反射快路径**：`IDictionary`、`DataRowView` 以及 7 个内置模型（`ElOption`、`ElCascaderOption`、`ElTreeNode`、`ElStep`、`ElTimelineItem`、`ElMenuItem`、`ElAnchorItem`）直接按类型分支读取，零反射、零裁剪风险；
     - **用户 POCO 兜底**：集中收口到单一方法，消除分散在 6 个控件中的 `IL2075` 告警，并顺手修复 `ElTable.ResolvePath` 在属性值为 `null` 时误回落到同名旧字段的边界问题。
   - `ElPlus.Core.csproj` 与 `ElPlus.WinForms.csproj` 启用 `<IsAotCompatible>true</IsAotCompatible>`，此后每次 `dotnet build` 与 CI 均自动运行裁剪/AOT 分析器。
   - `DataPage.cs` 的 `ElTableColumn` 改为零反射 `TextSelector` + `SortSelector` 强类型委托；复测 NativeAOT 原生 `.exe` 后 `wf-11-data-light.png` 全部 6 列恢复完整显示。

## 3. 发布 NativeAOT WinForms 应用的命令

在 .NET 9 中，`System.Windows.Forms` 剪裁/AOT 仍处于平台实验阶段（直接 `-p:PublishAot=true` 会触发 `NETSDK1175`），需显式附加 `-p:_SuppressWinFormsTrimError=true`：

```powershell
dotnet publish src\ElPlus.WinForms.Demo\ElPlus.WinForms.Demo.csproj `
  -c Release -r win-x64 `
  -p:PublishAot=true `
  -p:_SuppressWinFormsTrimError=true `
  -o artifacts\aot-publish
```

## 4. NativeAOT 消费者绑定指南（避坑必读）

使用 `ElPlus.WinForms` 开发 NativeAOT 应用时，凡是按字段名展示或排序数据的控件，优先采用以下**零反射绑定方式**（不要只传未保留元数据的 POCO + 字符串 `PropertyName`）：

1. **`ElTable`（推荐）**：为每列设置强类型 `TextSelector`（需要排序时同时设 `SortSelector`），或使用 `Dictionary<string, object?>` / `DataRowView` 作为行数据：
   ```csharp
   table.Columns.Add(new ElTableColumn("姓名", "Name", 120)
   {
       Sortable = true,
       TextSelector = x => ((Employee)x).Name,
       SortSelector = x => ((Employee)x).Name,
   });
   ```
2. **`ElSegmented` / `ElCascader` / `ElAutoComplete` / `ElTransfer` / `ElTree`**：直接使用内置模型（`ElOption` / `ElCascaderOption` / `ElTreeNode` / `ElStep` / `ElMenuItem` / `ElAnchorItem`）或 `IDictionary`，库内走零反射快路径，无需额外配置。
3. **`ElForm`**：优先用 `GetValue` / `SetValue` 强类型委托读写模型属性。
4. **若必须对自定义 POCO 使用字符串成员路径**：在构造/传递该 POCO 的入口标注 `[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicProperties | DynamicallyAccessedMemberTypes.PublicFields)]`，防止 ILC 裁剪对应 getter。

## 5. 已知 .NET 9 平台侧限制（非 ElPlus 缺陷）

在 `PublishAot=true` 下，.NET 9.0.17 运行时自身仍会输出以下框架级提示，均来自 `System.Windows.Forms` / `System.Formats.Nrbf` 程序集，不影响 `ElPlus.WinForms` 控件运行：

- `NETSDK1175`：WinForms 裁剪实验性提示（需 `-p:_SuppressWinFormsTrimError=true`）；
- `IL3053`：`System.Windows.Forms`、`System.Windows.Forms.Primitives`、`System.Formats.Nrbf` 存在框架内部 AOT 分析警告；
- `IL3000`：`ThreadExceptionDialog` 与 `ControlVersionInfo` 内部读取 `Assembly.Location`（单文件发布时返回空字符串）。
