# ElPlus.Demo

在仓库根目录运行：

```powershell
dotnet run --project src\ElPlus.Demo
```

离屏截图验证：

```powershell
src\ElPlus.Demo\bin\Debug\net9.0-windows\ElPlus.Demo.exe --screenshot artifacts\shots
```

## 高 DPI / 跨屏手工验证说明

WPF 布局系统按显示器 DPI 自动缩放；以下步骤用于覆盖跨屏与高缩放场景：

1. 在 100% 与 150%（或 200%）缩放显示器之间拖动主窗口，确认文字、边框、图标与布局清晰、无模糊或裁切。
2. 打开 Tooltip / Popover / Dropdown / Select / Dialog / Drawer / Message 等浮层，确认浮层按目标显示器 DPI 定位且大小正确；跨屏后关闭再打开。
3. 切换浅色 / 深色 / 紧凑主题，确认字体与控件尺寸随主题令牌刷新。
4. 使用 Windows 讲述人（Narrator）检查主要控件的 `AutomationPeer` 名称、角色与展开 / 选中状态。
5. RTL（从右到左布局）当前版本非目标、后续排期，口径见 `docs/BACKLOG.md`。
