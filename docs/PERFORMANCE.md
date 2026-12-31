# 性能与基准（PERFORMANCE）

> 基准由 `tests/ElPlus.Tests/PerformanceTests.cs` 自动执行，随 `dotnet test` 运行并断言预算，后续里程碑不得退化。
> 记录环境：Windows / .NET 9 / WPF，Debug 测试进程（`dotnet test`），数据为 **2026-12-26** 完整实测。

## 预算与结果

| 项目 | 预算 | 实测（2026-12-26） | 测试 |
|---|---|---|---|
| 主题切换（无模板重建，20 轮平均） | ≤ 100 ms / 次 | **3.55 ms / 次** | `ThemeSwitch_DoesNotRebuildTemplates_AndStaysUnder100ms` |
| 主题解析（令牌展开 + 校验，50 次平均） | < 50 ms / 次 | **0.80 ms / 次** | `ThemeResolve_ColdPath_RecordsTiming` |
| 10,000 行 × 10 列 `ElTable` 创建 + 首次布局 | < 5000 ms | **248.3 ms**，实际实例化 **10 行** | `Table_10kRows10Columns_VirtualizesAndScrolls` |
| 5,000 节点 `ElTree` 创建 + 首次布局 | < 8000 ms | `AddRange` 追加 **20.3 ms**，首次布局 **952.3 ms**，实际实例化 **23 个容器** | `Tree_5kNodes_Virtualizes` |
| 常用控件窗口启动 + 首次布局（20 按钮 + 输入框 + Mention + Splitter） | < 5000 ms | **243.0 ms** | `WindowStartup_WithCommonControls_RecordsTiming` |
| 2,000 行 `ElTable` 连续滚动 30 帧平均 | < 100 ms / 帧 | **10.49 ms / 帧**（约 95 FPS） | `Table_ScrollFrames_RecordsTiming` |
| 创建 2,000 个控件后的托管内存增量 | < 50 MB | **0.04 MB** | `Memory_CreateAndReleaseControls_RecordsWorkingSet` |

## 主题切换为什么快

1. **模板不重建**：控件模板只通过 `{DynamicResource ...}` 引用令牌，切换主题只改写令牌字典（差异写入），
   样式与模板对象保持不变；测试断言按钮模板根 `Border` 引用在切换前后相同。
2. **差异写入**：`ElThemeEngine.Apply` 与已写入表逐键比较，只写入真正变化的键；不再需要的键先移除回落到 `Primitives.xaml` 默认值。
3. **一次解析、原子提交**：先完成别名展开 / 类型校验 / 别名环检测，再写入资源字典；非法主题不会留下半应用状态。

## 大数据量虚拟化

- `ElTable`：行容器由 `ElTableRowsPanel`（`IScrollInfo`）回收复用，10k 行仅实例化可视区约 10 行；
  单元格不在 C# 中拼颜色，跨主题刷新只走动态资源。
- `ElTree`：列表使用 `VirtualizingStackPanel`（`VirtualizationMode=Recycling`），5k 节点仅实例化约 23 个容器。
- 守卫测试（`StandardsGuardTests`）禁止默认样式关闭 Table / Tree 的虚拟化。

## 动效开销说明

库内只保留低成本、合成层驱动的动效，不引入重量级帧循环或模糊着色器，全部支持随时关闭：

| 动效 | 实现机制 | 性能特征与关闭方式 |
|---|---|---|
| `ElIcon.Spin` | `RotateTransform.Angle` `DoubleAnimation`（`ElIconSpinDuration`，默认 1000 ms） | 仅变换矩阵合成、不触发 Layout；**监听 `IsVisible`，控件不可见时自动停表**，不会出现隐藏图标后台空转 |
| `ElSkeleton` 脉冲 | `Opacity` `DoubleAnimation`（`ElSkeletonPulseDuration`） | 纯透明度合成；`Loading=false` 或 `Animated=false` 立即 `BeginAnimation(null)` 停表 |
| `Overlay` 淡入 / 淡出 | `Opacity` `DoubleAnimation`（`OpeningDuration` / `ClosingDuration`） | **默认 0 ms（零开销立即显示）**；仅显式传入时长时启用；需要低配机无动效或压测时传 `0` 即可关闭 |

## WinForms（GDI+）与 NativeAOT 渲染要点

- **双缓冲自绘**：全部控件继承 `ElControlBase`（开启 `OptimizedDoubleBuffer | AllPaintingInWmPaint | UserPaint | ResizeRedraw`），单次 `OnPaint` 完成绘制，无闪烁。
- **主题切换零字体重建**：`ElInput` / `ElInputTag` / `ElInputNumber` 的内部编辑器字体由 `ElTrackedFont` 按（字体族 / DIP 字号 / 样式 / DPI）四元组复用，切主题不产生 GDI 字体句柄抖动。
- **零反射数据绑定与 NativeAOT**：`ElMemberPathResolver` 对内置 7 个数据模型、`IDictionary`、`DataRowView` 走零反射快路径；`ElPlus.WinForms.Demo` 实测 `win-x64` NativeAOT 单文件发布体积约 **22 MB**（免 .NET 运行时、无 JIT 冷启动），详见 [docs/AOT.md](AOT.md)。
- **大列表绘制**：WinForms `ElTree` / `ElTransfer` 只绘制视口内行区间（上下各 1 行缓冲）；`ElTree` 在可见节点序列未变化时跳过 `ObservableCollection` 重建，`ElTransfer` 每帧只构建一次左右有序列表，绘制成本与可视行数相关。

## 性能 FAQ

**Q：运行时频繁切换深浅主题会卡顿或内存泄漏吗？**  
A：不会。模板不重建且采用差异写入，实测平均 **3.55 ms/次**；WPF 测试 `ThemeSwitch_DoesNotRebuildTemplates_AndStaysUnder100ms` 断言模板根 `Border` 引用保持同一对象，WinForms 输入控件由 `ElTrackedFont` 复用字体实例。

**Q：10,000 行表格或 5,000 节点树为什么会卡 / 不会卡？**  
A：`ElTable`（`IScrollInfo` 行回收）与 `ElTree`（`VirtualizingStackPanel` Recycling）默认开启虚拟化，且由 `StandardsGuardTests` 锁定不得关闭；10k 行表格仅实例化可视区约 **10 行**，2k 行连续滚动平均 **10.49 ms/帧**。注意 `ElTree` 批量灌入数千节点时请使用 `AddRange`（实测 5k 节点仅 20.3 ms），避免逐条 `Add` 触发 O(n²) 重建。

**Q：常用控件窗口启动慢不慢？**  
A：包含 20 个按钮及输入框 / Mention / Splitter 的窗口冷创建 + 首次布局实测 **243.0 ms**；创建并释放 2,000 个控件后的托管内存增量仅 **0.04 MB**。

## 已知取舍

- `ElTree` 每次 `Nodes` 集合变化都会同步重建 `VisibleNodes`（保证测试与绑定立即可见）。
  逐条 `Nodes.Add` 添加数千节点仍呈 O(n²) 成本；已提供 `AddRange` 批量追加（期间抑制逐条刷新，结束后只重建一次），
  大批量构建请优先使用 `AddRange`。
- 测试环境为 Debug 构建，Release 下解析与切换耗时会进一步降低；启动 / 滚动 / 内存基准用于趋势对比，预算留有余量避免环境抖动误报。

## 复现

```powershell
dotnet test tests\ElPlus.Tests\ElPlus.Tests.csproj --filter "FullyQualifiedName~PerformanceTests" --logger "console;verbosity=detailed"
```
