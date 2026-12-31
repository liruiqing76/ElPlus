# ElPlus.Qt（ElQT）

ElPlus 的 Qt 实现：**PySide6 + 仅官方 Qt 模块 + Python 标准库，零第三方运行时依赖**。
控件全部用 `QPainter` 自绘（需要文本编辑的控件内嵌透明 `QLineEdit` / `QPlainTextEdit` / `QTextEdit`），
与 ElPlus（WPF / WinForms）共享同一套**设计令牌、主题、图标与语言包**。

> 命名空间与 ElPlus 对齐：`ElButton` / `ElInput` / `ElSelect` / `ElDialog` / `ElTable` / `ElDatePicker` …
> 交互与外观对齐 Element Plus，底层用 Qt 原生机制（`ElOverlay`、`ElSignal`、自定义绘制）重新实现。

## 快速开始

要求：Python ≥ 3.10、PySide6 ≥ 6.6（本机验证环境：Python 3.14 + PySide6 6.10.2）。

```bash
cd src/ElPlus.Qt

# 运行演示程序（控件画廊 + 主题 / 尺寸 / 语言切换）
python -m elqt.demo
# Windows 也可直接双击本目录的 run-demo.bat

# 离屏截图（15 个页面浅色 / 深色各一张 + 反馈页 Dialog 2 张 = 32 张）
python -m elqt.demo --screenshot artifacts/qt-shots
python -m elqt.demo --screenshot artifacts/qt-shots-all --all-themes   # 13 套主题全量

# 自动化测试（unittest，自动使用 offscreen 平台）
cd ../..
python -X utf8 -m unittest discover -s tests/ElPlus.Qt.Tests -t tests/ElPlus.Qt.Tests
```

最小示例：

```python
import sys
from PySide6.QtWidgets import QApplication, QWidget, QVBoxLayout

from elqt import ElTheme
from elqt.widgets import ElButton, ElInput, ElSelect, ElTag

app = QApplication(sys.argv)
ElTheme.apply()            # 默认浅色主题；ElTheme.apply_theme("Dark") 切深色
win = QWidget()
layout = QVBoxLayout(win)
layout.addWidget(ElInput("你好", clearable=True, prefix_icon="search"))
select = ElSelect(clearable=True)
select.set_options([{"label": "北京", "value": "bj"}, {"label": "上海", "value": "sh"}])
layout.addWidget(select)
layout.addWidget(ElButton("主要按钮", button_type="Primary", icon="check"))
layout.addWidget(ElTag("标签", tag_type="Success"))
win.show()
sys.exit(app.exec())
```

## Demo 页面

Demo 窗口统一为 1180×800（与 WPF / WinForms / QtCpp 一致），左侧 15 页导航：

| 序号 | 页面 | 内容 |
|---|---|---|
| 01 | 总览 | 统计卡、Alert、15 页列表、覆盖与验证指标 |
| 02 | 基础组件 | Button、Tag、Badge、Avatar |
| 03 | 展示组件 | Alert、Progress、Segmented、Skeleton、Statistic、Divider、Link、Empty、Icon |
| 04 | 表单控件 | Form 校验、Input / Password、InputNumber、Select、Checkbox / Radio、Switch |
| 05 | 日期与选择 | Slider、Rate、AutoComplete、DatePicker / TimePicker / TimeSelect / Calendar |
| 06 | 浮层反馈 | Dialog / Drawer / Message / Notification / MessageBox / Loading、Tooltip / Popover / Dropdown / Popconfirm、Alert 预览 |
| 07 | 数据展示 | Table、Descriptions、Timeline、Tabs、Pagination、Steps、Breadcrumb |
| 08 | 高级组件 | Cascader、TreeSelect、ColorPicker、InputTag、Transfer、Upload、Battery / Signal / LedLabel / Gauge |
| 09 | 图表文档 | Chart、PieChart、RadarChart |
| 10 | 文档编辑 | Markdown、RichText |
| 11 | AI · 对话 | ChatStream、PromptComposer |
| 12 | AI · 卡片 | ReasoningTrace、ToolCallCard、DiffView、CitationList、AgentPlan、ArtifactCard、ApprovalCard、AgentTree、ContextMeter、ModelPicker、SuggestionChips、InlineAiToolbar、TerminalView |
| 13 | 布局导航 | ToolBar、StatusBar、Wizard、Splitter、SearchBox、PathPicker、SidePanel |
| 14 | 杂项辅助 | ListBox、NotificationCenter、Watermark、ImageCropper、Scrollbar |
| 15 | 主题与令牌 | 13 套内置主题色板卡（一键切换）+ 调色板 / 控件 / Alert 预览 |

## 与 ElPlus 共享数据（禁止手工漂移）

`tools/elqt_export.py` 从 .NET / XAML 源数据导出，**唯一数据源**：

| 导出物 | 来源 |
|---|---|
| `elqt/data/tokens.json` | `src/ElPlus.Wpf/Themes/Primitives.xaml`、`src/ElPlus.Core/.../ElTokenKeys.cs`、`ElComponentTokens.cs`、`ElBuiltInThemes.cs` 等 |
| `elqt/data/locales.json` | `src/ElPlus.Core/.../ElLocaleData.cs`（8 语言 × 193 键） |
| `elqt/data/icons.json` + `elqt/assets/icons/*.svg` | `assets/icons/`（Element Plus 官方图标，MIT） |

重新生成（改动了 .NET 字典 / 令牌 / 图标后执行）：

```bash
python tools/elqt_export.py
```

### 令牌体系（与 WPF 铁律一致）

1. **令牌是唯一外观来源**：控件里没有颜色字面量，也没有写死的字号 / 圆角 / 内边距 / 控件高度；
   颜色一律 `self.color("Primary")` / `ElTheme.color(...)`，尺寸一律 `self.token("ElButtonHeightDefault")`。
2. **三级令牌**：`Primitives`（`ElFontSize*` / `ElSpacing*` / `ElControlHeight*` / `ElCornerRadius*` / `ElFontFamily*` / 动效）
   → 语义调色板（`Primary/Success/Warning/Danger/Info` + `Light3/5/7/8/9`、`Dark2`、`BgBase`、`TextRegular`、`Border*`、`Fill*`…）
   → 组件令牌（`ElButtonHeightDefault`、`ElInputPaddingSmall`、`ElDialogHeaderPadding`… 1402 个组件令牌键，支持 `TokenRef` 别名）。
3. **尺寸三档**：`widget.el_size = "Small"`（或 `ElSizeScope.set_size(container, ElSize.LARGE)`、全局 `ElConfig.default_size`），
   解析顺序为 自身 → 祖先作用域 → 全局；令牌按 `{Small,Default,Large}` 成组取。
4. **主题是数据**：13 套内置主题（Light / Dark / Compact / Rounded / HighContrast / Ocean / Violet / Fluent / Midnight / Material / Carbon / Nord / Catppuccin），
   用不可变 `ThemeSpec.with_*` 派生并 `ElBuiltInThemes.register`；应用是原子的——先解析校验全部覆盖
   （未知令牌 / 类型不符 / 别名环），失败抛 `ElThemeError`，不留下半应用状态。
5. **图标**来自 `assets/icons`：`ElIcons.paint(painter, rect, "search", color)`；`ElIcons.Search == "search"`。
6. **浮层唯一出口**：Popup 类弹层（Tooltip / Popover / Dropdown / Popconfirm 及各选择面板）继承
   `ElOverlay`（`Qt.Popup` 无边框窗口）；Dialog / Drawer / MessageBox（`_PanelOverlay`）与
   Message / Notification / Loading 作为宿主窗口子控件，打开时登记到 `ElOverlayManager`、关闭时注销。
   `ElOverlayManager` 在浮层打开期间持有强引用，`ElOverlayManager.close_all()` 关闭全部活动浮层；
   控件中不使用 `QMessageBox` / `QDialog` 替代应用内浮层，文件/目录选择对话框 `QFileDialog` 仅允许由
   提供选择入口的控件（`ElUpload` / `ElPathPicker`）直接调用。
7. **内嵌编辑器**（`QLineEdit` 等）只做输入载体：边框、背景、前缀 / 后缀图标、清除、字数统计均由外层自绘；
   样式表颜色全部取自 `decoded` 语义色（`self.color(...).to_hex()`），主题切换时重建。

## 目录结构

```
src/ElPlus.Qt/
  pyproject.toml
  elqt/
    color.py              # ElColor（ARGB，Hex 解析与 Sass mix）
    palette.py            # 语义调色板推导（与 .NET / Sass 规则一致）
    tokens.py             # 令牌加载 / 校验 / 别名解析
    theme.py              # ThemeSpec、13 套内置主题、ElTheme 静态入口
    config.py             # ElConfig / ElSize / ElSizeScope / ElConfigScope
    locale.py             # ElLocale（8 语言）
    icons.py              # ElIcons（293 个 SVG 按 currentColor 着色）
    painting.py           # 自绘工具（paint_box / draw_text / 字体）
    widget_base.py        # ElWidget 基类（主题联动、令牌、字体、尺寸）
    _signal.py            # ElSignal（弱引用监听，自动清理已销毁 Qt 对象）
    overlay_position.py   # 12 方位 + 翻转 + 视口收敛 + 视口定位纯函数
    overlay.py            # ElOverlay / ElOverlayManager / Tooltip / Popover / Dropdown / Popconfirm
    feedback.py           # ElDialog / ElDrawer / ElMessage / ElNotification / ElMessageBox / ElLoading
    widgets/              # 控件（按领域分文件，向 widgets/__init__.py 导出）
                          #   base/button/card/tag/typography/layout/icon/progress/input/
                          #   selection/slider/select/form/data_display/date_time/inputs_extra/
                          #   navigation/misc/charts/document/ai_widgets/image_cropper/industrial
    data/                 # tokens.json / locales.json / icons.json（由导出脚本生成）
    assets/icons/         # 293 个官方 SVG
    demo/                 # 演示程序 + 截图工具
tests/ElPlus.Qt.Tests/    # unittest + 公开行为 / 规范守卫
```

## 规范守卫（`tests/ElPlus.Qt.Tests/test_widgets.py::GuardTests`）

- **禁止颜色 / 透明度字面量**：`elqt/widgets/**`、`overlay.py`、`feedback.py` 中不允许出现 `"#RRGGBB"` 字符串、
  `ElColor(数字, 数字, ...)` 构造字面量或 `.with_alpha(数字)` 字面量（透明度走令牌）；
- **禁止绕过浮层体系**：不允许 `QMessageBox` / `QDialog` 替代应用内浮层；文件/目录选择 `QFileDialog` 仅允许在
  `inputs_extra.py`（`ElUpload` 选文件）与 `misc.py`（`ElPathPicker` 选路径）中使用。

## 测试

```bash
python -X utf8 -m unittest discover -s tests/ElPlus.Qt.Tests -t tests/ElPlus.Qt.Tests
```

- `test_core.py`：令牌解析 / 类型校验 / 别名环 / 原子主题切换 / 序列化 / 调色板 / 语言 / 图标渲染 / 定位算法；
- `test_widgets.py`：M1 展示控件、M2 表单控件（输入、数字、选择、滑块、评分、下拉、自动补全、表单校验）与静态守卫；
- `test_overlay_feedback.py`：浮层定位、Tooltip/Popover/Dropdown/Popconfirm、Dialog/Drawer/Message/Notification/MessageBox/Loading；
- `test_demo.py`：Demo 页面构建、主题切换、截图流程（浅色 / 深色 PNG 数量与尺寸）；
- `test_m4.py`：日期时间（DatePicker / TimePicker / TimeSelect / Calendar）、高级录入（Cascader / TreeSelect / Upload / Transfer / ColorPicker / InputTag）与工业小件；
- `test_m5_data.py`：Table / Descriptions / Timeline / Image / Carousel / Tree；
- `test_m5_nav.py`：Tabs / Breadcrumb / Steps / Menu / Collapse / Pagination / Backtop / Anchor / Affix；
- `test_extra.py`：Splitter / ToolBar / StatusBar / Tour / Wizard / CommandPalette / Mention / PathPicker / SidePanel / Scrollbar / Watermark / ListBox / SearchBox / NotificationCenter / ImageCropper；
- `test_docs_ai.py`：Chart / PieChart / RadarChart、Markdown / RichText 与 15 个 AI 场景组件。

## 组件覆盖

完整逐项对照见仓库根目录 `docs/COVERAGE.md`（由 `python tools/elqt_coverage.py` 生成）。
当前快照：WPF 真实控件类 121 个同名覆盖 121 个（100%，另 11 个模型 / 静态服务类型单列），另有 Qt 侧导出类（如 `ElWidget`、`ElSelectOption`、`ElOverlay` 等）。
