# ElPlus.WinForms.Demo

在仓库根目录运行：

```powershell
dotnet run --project src\ElPlus.WinForms.Demo
```

离屏截图验证：

```powershell
dotnet run --project src\ElPlus.WinForms.Demo -- --screenshot artifacts\winforms-shots
```

## 高 DPI / 跨屏手工验证说明

Demo 在 `Program.cs` 中已启用 `Application.SetHighDpiMode(HighDpiMode.PerMonitorV2)`。库内控件按 `DeviceDpi / 96` 缩放；`ElControlBase.OnDpiChangedAfterParent` 会刷新基础字体、重算令牌尺寸并重绘；`ElRichText` / `ElMarkdown` 的字体缓存键包含字体族与 DPI，`LoadingOverlay` 在 DPI 变化时释放缓存字体。

手工验证步骤：

1. 准备 100% 与 150%（或 200%）缩放的两台显示器；没有多显示器时，可在 Windows「显示设置 → 缩放」切换后重新启动 Demo。
2. 在低 DPI 显示器启动 Demo，把窗口拖到高 DPI 显示器，确认 Button / Input / Select / Table / Tree / DatePicker 等控件的字体与高度随 DPI 重新缩放，无模糊、裁切、重叠或边框错位。
3. 打开 Select / DatePicker / Dropdown / Dialog / Message / Notification 等浮层，确认浮层按当前显示器 DPI 定位且尺寸正确；跨屏时先关闭再重新打开，确认浮层按目标显示器 DPI 重建。
4. 在 200% 缩放下打开「概览」「数据」「高级」页面，检查卡片、滚动条、长文本与图标是否清晰。
5. 拖回低 DPI 显示器，确认布局恢复；再切换浅色 / 深色主题与 Small / Default / Large 尺寸档位，确认无残留缩放或缓存脏数据。
6. 发现异常时记录：显示器 DPI、缩放比例、控件名称、复现步骤与截图。

## 可访问性手工验证说明

- 使用 Windows 讲述人（Narrator）或 Inspect.exe / Accessibility Insights 检查 `ElSelect`（选项）、`ElTable`（行 / 单元格）、`ElTree`（层级节点）与 `ElDatePicker`（名称 / 值 / 展开状态）的名称、角色及选中 / 勾选 / 展开状态；对应自动化测试见 `tests/ElPlus.WinForms.Tests/AccessibilityTests.cs`。
- RTL（从右到左布局）当前版本非目标、后续排期，口径见 `docs/BACKLOG.md`。
