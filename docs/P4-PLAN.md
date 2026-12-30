# P4 · WinForms 超集扩围执行计划（图表引擎 + 工业仪表小件）

> 状态：✅ 已交付（2026-12-29，随 v1.2.0 发布；验收项见下，聊天组件 `ElChatList` / `ElMsgList` 后续已在 WinForms 补齐）。范围 = 对照 AntdUI / SunnyUI 差距账目中「值得做」的两档：**图表引擎**（最高价值）+ **工业 / 仪表小件**（中价值）。
> 明确不做：Office 风格布局（Docking / Ribbon / OutlookBar / 窗体皮肤）——偏离 Element Plus 语义最远，与「组件库不做窗体框架」定位冲突。
> 所有交付遵守 AGENTS.md 铁律与成套纪律：颜色只走 `ElWinColor` 主题快照（禁止硬编码），控件 + Demo 页 + STA 测试 + 截图基线缺一不可，公共 API 中文 XML 文档。

## 1. 图表引擎（本期主体）

### 交付物与 API 设计

| 控件 | 职责 | 关键 API |
|---|---|---|
| `ElChart` | 直角坐标系图表容器（柱状 / 折线，多系列可混排） | `Series`（`ElChartSeries` 集合）、`Categories`（X 轴类目）、`Title`、`ShowLegend`、`ShowGrid`、`YAxisMin` / `YAxisMax`（null 自动）、`Stacked` |
| `ElChartSeries` | 一个数据系列 | `Name`、`Kind`（`Bar` / `Line`）、`Values`、`Color`（null 走主题色板） |
| `ElPieChart` | 极坐标饼图 / 环形图（单系列扇区） | `Slices`（`ElPieSlice`：`Name` / `Value` / `Color`）、`Title`、`ShowLegend`、`InnerRatio`（0 = 实心饼，>0 = 环形）、`ShowPercent` |

### 渲染与主题约束

- 坐标轴 / 网格线 / 文本颜色取 `ElWinThemeManager` 快照的中性色；系列色板 = 主色派生（HSL 均匀旋转 8 色），未显式指定 `Color` 时按系列序号取板；深浅主题切换即时重绘。
- 尺寸 / 间距用 DIP 常量字段（与现有 WinForms 控件同模式），字号走主题字体。
- 不做动画与交互拾取（tooltip / 点击系列）——列为后续滚动项，本期渲染静态图。

### 里程碑

1. **C1（图表骨架 + 柱状）**：`ElChart` 坐标轴 / 网格 / 图例渲染 + `Bar` 系列（含 Stacked）。
2. **C2（折线）**：`Line` 系列（数据点圆标记 + 折线平滑开关 `Smooth`）。
3. **C3（饼图）**：`ElPieChart` 扇区 / 环形 / 图例 / 百分比标签。
4. **C4（成套收口）**：Demo「图表」页（浅 / 深主题）+ STA 测试（数据 / 属性 / 渲染不抛 + 主题切换重绘）+ 截图基线入库。

## 2. 工业 / 仪表小件

| 控件 | 职责 | 关键 API |
|---|---|---|
| `ElBattery` | 电池电量指示 | `Level`(0-100)、`WarnThreshold`、`Charging` |
| `ElSignal` | 信号强度条（5 档） | `Level`(0-5) |
| `ElLedLabel` | LED 指示灯 + 文本 | `On`、`Text`、`LedColor`（null 走语义色） |
| `ElGauge` | 仪表盘（半圆指针 / 弧） | `Value`、`Max`、`WarnValue`、`Title`、`Unit` |

里程碑 **G1**：四件一次交付（各自独立小控件），Demo 追加到图表页相邻区块 + 测试 + 截图。

## 3. 验收标准（本期关闭条件）

- [x] 图表：`ElChart`（Bar + Line 混排、Stacked、图例开关）与 `ElPieChart`（饼 / 环）渲染正确，深浅主题切换即时生效；
- [x] 工业：四件小件状态渲染正确（Level 边界、告警色）；
- [x] WinForms Demo 新增展示页与截图基线（浅 / 深各一），`dotnet build` 0/0、双测试工程全绿、StandardsGuard（WinForms 侧）通过；
- [x] BACKLOG / IMPROVEMENT-CHECKLIST / CHANGELOG 同步登记。
