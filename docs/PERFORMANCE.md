# 性能与基准（PERFORMANCE）

> 基准由 `tests/ElPlus.Tests/PerformanceTests.cs` 自动执行，随 `dotnet test` 运行并断言预算，后续里程碑不得退化。
> 记录环境：Windows / .NET 9 / WPF，Debug 测试进程（`dotnet test`），数据为 2026-12-24 一次典型运行。

## 预算与结果

| 项目 | 预算 | 实测 | 测试 |
|---|---|---|---|
| 主题切换（无模板重建，20 轮平均） | ≤ 100 ms / 次 | **3.43 ms / 次** | `ThemeSwitch_DoesNotRebuildTemplates_AndStaysUnder100ms` |
| 主题解析（令牌展开 + 校验，50 次平均） | < 50 ms / 次 | **0.42 ms / 次** | `ThemeResolve_ColdPath_RecordsTiming` |
| 10,000 行 × 10 列 `ElTable` 创建 + 首次布局 | < 5000 ms | **202 ms**，实际实例化 **10 行** | `Table_10kRows10Columns_VirtualizesAndScrolls` |
| 5,000 节点 `ElTree` 创建 + 首次布局 | < 8000 ms | 使用 `AddRange` 批量追加后单次重建，实际实例化 **23 个容器** | `Tree_5kNodes_Virtualizes` |
| 常用控件窗口启动 + 首次布局 | < 5000 ms | 见测试输出（20 按钮 + 输入框 + Mention + Splitter） | `WindowStartup_WithCommonControls_RecordsTiming` |
| 2,000 行 `ElTable` 连续滚动 30 帧平均 | < 100 ms / 帧 | 见测试输出 | `Table_ScrollFrames_RecordsTiming` |
| 创建 2,000 个控件后的托管内存增量 | < 50 MB | 见测试输出 | `Memory_CreateAndReleaseControls_RecordsWorkingSet` |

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

## 已知取舍

- `ElTree` 每次 `Nodes` 集合变化都会同步重建 `VisibleNodes`（保证测试与绑定立即可见）。
  逐条 `Nodes.Add` 添加数千节点仍呈 O(n²) 成本；已提供 `AddRange` 批量追加（期间抑制逐条刷新，结束后只重建一次），
  大批量构建请优先使用 `AddRange`。
- 测试环境为 Debug 构建，Release 下解析与切换耗时会进一步降低；启动 / 滚动 / 内存基准用于趋势对比，预算留有余量避免环境抖动误报。

## 复现

```powershell
dotnet test tests\ElPlus.Tests\ElPlus.Tests.csproj --filter "FullyQualifiedName~PerformanceTests" --logger "console;verbosity=detailed"
```
