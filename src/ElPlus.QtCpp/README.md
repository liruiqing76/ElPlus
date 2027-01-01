# ElPlus.QtCpp（ElQT C++）

ElPlus 的 Qt 6 C++17 原生实现：**库本身只依赖 Qt 6 官方模块（Core / Gui / Widgets / Svg）+ C++ 标准库**（ElDiary 应用另用官方 `Qt6::Sql` / `Qt6::PrintSupport`），
控件全部基于 `QPainter` 自绘（需要文本编辑的控件内嵌透明 `QLineEdit` / `QPlainTextEdit` / `QTextEdit`）；
设计令牌、主题、图标与语言包直接复用 ElQT（Python）导出的同一套数据，由 CMake 编译进 Qt 资源，
运行期不依赖源码目录，也不引入任何第三方库。

- 与 WPF / WinForms / ElQT 对齐的 **121 / 121 真实控件覆盖**（另 11 个模型 / 静态服务类型单列；逐项对照见 `docs/COVERAGE-QTCPP.md`；行为测试覆盖 **121 / 121（100%）**）
- 13 套内置主题（Light / Dark / Compact / Rounded / HighContrast / Ocean / Violet / Fluent / Midnight / Material / Carbon / Nord / Catppuccin），主题是数据（`ElThemeSpec`），可原子切换
- 浮层统一出口：`ElOverlayManager`；所有弹层继承 `ElOverlay`（`Qt::Popup` 无边框窗口）
- 共享数据：`src/ElPlus.Qt/elqt/data/{tokens,locales,icons}.json` 与 `src/ElPlus.Qt/elqt/assets/icons/*.svg`（`tools/elqt_export.py` 导出）
- 24 页 Demo + 58 张离屏截图（深浅主题、额外主题与浮层展示）；窗口与 WPF / WinForms / ElQT 统一为 1180×800
- 附带实战应用 **ElDiary**（`diary/`）：用 `ElPlusQt` 组件与 C++17 1:1 复刻 eDiary 4.4.4（6 皮肤 / 6 页面 / 13 张截图；Word 风格富文本 + Markdown 双模式（含代码块语法高亮）/ 默认格式工具栏（字体 / 字号 / A+ A-）/ 样式下拉 / 自定义工具栏 / 格式刷 / 简繁转换 / 图片编辑器 / Word 分页视图 / 农历与人生月历 / 纸纹与模板宏管理 / 字体颜色行距缩进 / 打印预览 / 导出图片 PDF / 大纲 / 附件 / 日历备忘 / SQLite 本地存储（`.db`，字段级加密）/ 备份合并 / 文件夹同步 / 本地写作助手 / `ElDiaryMcp` MCP 服务端，详见 [diary/README.md](diary/README.md)）

## 目录结构

```
src/ElPlus.QtCpp/
  CMakeLists.txt                 # 静态库 ElPlusQt（alias ElPlus::Qt）+ 资源嵌入 + 测试 / Demo
  include/ElPlus/
    ElWidget.h                   # 控件基类：令牌 / 颜色 / 字体 / 主题联动 / 尺寸档位
    ElColor.h                    # ElColor（ARGB + Hex 解析）
    ElTokens.h / ElPalette.h     # 令牌加载、别名解析、语义调色板推导
    ElTheme.h                    # ElThemeSpec / 13 套内置主题 / ElTheme 静态入口
    ElConfig.h / ElLocale.h / ElIcons.h
    ElOverlay.h                  # ElOverlayManager / ElOverlay / Tooltip / Popover / Dropdown / Popconfirm
    ElBasic.h / ElSelection.h / ElInputs.h / ElDateTime.h
    ElLayout.h / ElData.h / ElNavigation.h / ElFeedback.h
    ElCharts.h / ElDocument.h / ElSyntax.h / ElAi.h
  src/core/                      # 颜色、令牌、调色板、主题、配置、语言、图标、绘制、代码语法高亮（ElSyntax）、浮层、基类
  src/widgets/                   # 按领域拆分的控件实现
  demo/
    DemoWindow.{h,cpp}           # 左侧导航 + 页面栈 + 浅色 / 深色切换
    DemoPages.{h,cpp}            # 24 个页面（见下）
    main.cpp                     # --screenshot <dir> 离屏截图；offscreen 下自动设置系统字体目录
  diary/                         # ElDiary：eDiary 1:1 复刻应用（ElDiaryCore / ElDiaryUi 静态库 + ElDiary.exe）
    DiaryModel.{h,cpp}           # 日记本模型 / 示例数据 / 搜索 / 导出 / 自有 .edf（ELDIARY-EDF 1 + JSON）
    DiarySkin.{h,cpp}            # 6 套皮肤配色 + ElTheme 主题映射
    DiaryWidgets.{h,cpp}         # 标题栏 / 菜单 / 导航 / 日历 / 标签 / 目录树 / 标尺 / 富文本 / 格式栏 / 附件栏 / 状态栏
    DiaryPages.{h,cpp}           # 首页 / 文档 / 日历 / 同步 / 设置 / 账号 + 模板与皮肤选择器
    DiaryWindow.{h,cpp}          # 主窗口布局、菜单命令、对话框、自动保存、快捷键
    DiaryMemory.{h,cpp}          # 进程内存统计 / 像素缓存预算 / Windows Job Object 内存硬上限
    main.cpp                     # --screenshot / --data / --skin / --memory-limit-mb
  tests/
    test_core.cpp                # 8 个测试函数（QtTest 汇总 10 项）
    test_widgets.cpp             # 131 个工厂（121 控件 + 10 额外类型占位），3 个测试函数（汇总 5 项）
    test_behavior.cpp            # 25 个测试函数（汇总 27 项）
    test_diary.cpp               # ElDiary 24 个测试函数（22 个用例 + init/initTestCase）
    test_functional.cpp          # ElDiary 6 个功能测试函数（4 个真实鼠标 / 键盘操作流 + init/initTestCase）
    diary/DiaryMcp.cpp           # ElDiaryMcp：stdio MCP 服务端（11 工具读写 SQLite .db）
```

## 构建与运行

环境（本机验证）：Qt 6.8.3 MinGW 64-bit、MinGW 13.1.0、CMake 4.3+、Ninja、C++17。

```bash
cd src/ElPlus.QtCpp

cmake -S . -B build -G Ninja -DCMAKE_BUILD_TYPE=Debug \
  -DCMAKE_PREFIX_PATH=C:/Qt/6.8.3/mingw_64 \
  -DCMAKE_CXX_COMPILER=C:/Qt/Tools/mingw1310_64/bin/g++.exe \
  -DELPLUS_QT_BUILD_DEMO=ON
cmake --build build

# 运行测试（offscreen 平台；Windows 下建议同时设置字体目录）
export PATH="/c/Qt/6.8.3/mingw_64/bin:/c/Qt/Tools/mingw1310_64/bin:$PATH"
export QT_QPA_PLATFORM=offscreen
export QT_QPA_FONTDIR=C:/Windows/Fonts
ctest --test-dir build --output-on-failure

# 交互式运行 Demo（Windows 构建后自动 windeployqt 部署运行时，可直接双击 exe 或本目录 run-demo.bat）
build/demo/ElPlusQtDemo.exe

# 离屏截图（58 张：24 页 × 深浅 + 8 张额外主题总览 + 2 张浮层展示）
build/demo/ElPlusQtDemo.exe --screenshot ../../artifacts/qtcpp-shots

# 运行 ElDiary（eDiary 1:1 复刻；Windows 自动 windeployqt）
build/diary/ElDiary.exe
# 离屏截图（13 张：6 皮肤 + 6 页面 + 格式工具栏）
build/diary/ElDiary.exe --screenshot ../../artifacts/ediary-shots
```

> 离屏（`offscreen`）平台没有默认字体目录，`demo/main.cpp` 在 Windows 上会自动把 `QT_QPA_FONTDIR`
> 指向 `C:/Windows/Fonts`，避免中文变成方框；CI 里也显式设置了该环境变量。

### 规范守卫与覆盖检查

```bash
# 仓库根目录执行
python -X utf8 tools/elqt_cpp_guard.py      # 颜色 / 系统对话框 / 调试残留 / 令牌 / 颜色 / locale 键 / 尺寸字面量
python -X utf8 tools/elqt_cpp_coverage.py   # 重新生成 docs/COVERAGE-QTCPP.md，并校验 121 控件覆盖
```

`elqt_cpp_guard.py` 检查内容：

1. 控件库（`src/`、`include/`）禁止十六进制颜色字面量与 Qt 命名颜色（仅调色板 / 主题默认色定义处白名单）；
2. 禁止 `QMessageBox` / `QFileDialog` / `QDialog` 等系统对话框绕过 `ElOverlayManager`；
3. 禁止 `TODO` / `FIXME` / `qDebug` / `qInfo` / `qWarning` / `printf` 等调试残留（库、Demo、ElDiary、测试均检查）；
4. `token*` / `scalar` 的静态令牌键必须存在于 `tokens.json`（含 `+ sizeVariant()` / `.arg(suffix)` 的 Default / Small / Large 三档展开）；
5. `color(...)` 引用的颜色名必须属于调色板允许集合；
6. `localeText(...)` 引用的语言键必须存在于共享 `locales.json`（8 套语言均有）；
7. 库源码禁止 `ElColor(数字, 数字, ...)` 构造字面量与 `setFixedWidth/Height/Size(数字)` 固定尺寸字面量。

## Demo 页面

| 序号 | 页面 | 内容 |
|---|---|---|
| 01 | 总览 | 统计卡、Alert、按钮 / 标签、进度 / 分段、卡片层级、组件分组、覆盖指标与 24 页列表 |
| 02 | 基础组件 | Button、Tag、Badge、Avatar |
| 03 | 展示组件 | Alert、Progress、Skeleton、Empty、Result、Segmented、Divider、Text |
| 04 | 表单输入 | Input / Password / TextArea、InputNumber、Select、AutoComplete、DatePicker、TimePicker、ColorPicker、InputTag、Upload、Transfer |
| 05 | 选择校验 | Checkbox / Radio、Switch、Slider、Rate、Form 校验、Mention、PathPicker、Cascader、TreeSelect、ModelPicker |
| 06 | 布局容器 | Container / Header / Aside / Main / Footer、Row / Col |
| 07 | 布局辅助 | Collapse、Splitter、ToolBar、StatusBar、Scrollbar、Affix、Backtop、SidePanel |
| 08 | 数据展示 | Table、Descriptions、Timeline |
| 09 | 树与列表 | Tree、ListBox、Carousel、Image |
| 10 | 导航组件 | Tabs、Breadcrumb、Pagination、Steps |
| 11 | 菜单与通知 | Menu、Anchor、NotificationCenter |
| 12 | 反馈与浮层 | Dialog、Drawer、Message、Notification、MessageBox、Loading |
| 13 | 浮层与引导 | Tooltip、Popover、Dropdown、Popconfirm、CommandPalette、Tour |
| 14 | 图表 | ElChart、ElPieChart、ElRadarChart |
| 15 | 工业组件 | ElGauge、ElBattery、ElSignal、ElLedLabel、ElProgress |
| 16 | 文档编辑 | Markdown、RichText |
| 17 | 终端与媒体 | TerminalView、ImageCropper、Watermark |
| 18 | AI · 对话 | ChatStream、PromptComposer |
| 19 | AI · 推理与工具 | ReasoningTrace、ToolCallCard、SuggestionChips、ContextMeter、InlineAiToolbar |
| 20 | AI · 卡片 | ApprovalCard、DiffView |
| 21 | AI · 协作 | ArtifactCard、CitationList、AgentPlan、AgentTree |
| 22 | 主题与令牌 | 13 套内置主题切换卡 + 调色板 / 输入框 / 开关 / Alert 预览 |
| 23 | 更多组件 | Icon、Link、Paragraph、Space、ButtonGroup、CheckboxButton、RadioButton、SearchBox、SelectV2、TimeSelect、FormItem、SegmentedItem、SkeletonItem |
| 24 | 更多数据组件 | Calendar、TableV2、TreeV2、Wizard |

此外 `--screenshot` 会生成 `overlay-showcase-light/dark.png`（Dialog / MessageBox / Drawer / Popover / Popconfirm /
Dropdown / Tooltip / Notification / Message 的静态展示）与 `extra-overview-{violet,highcontrast,fluent}.png`。

## 架构与约束

- **令牌是唯一外观来源**：控件只通过 `color("Primary")` / `tokenNumber("ElButtonHeightDefault")` 读取令牌；
  不写死字号、圆角、内边距、控件高度；三档尺寸通过 `ElWidget::sizeVariant()` 拼接 `*Small/*Default/*Large` 令牌。
- **主题是数据**：主题由 `ElThemeSpec`（`.withToken` / `.withColor` / `.withPrimary` / `.withStyles`）描述并注册；
  `ElTheme::apply` 先完成全部校验再原子写入，失败抛 `ElTokenError`，不留下半应用状态。
- **浮层统一出口**：`ElOverlayManager` 登记与关闭所有浮层；`ElOverlay` 为 `Qt::Popup` 无边框顶层，
  支持 12 方位 + 翻转 + 视口收敛定位；Demo / 测试均不直接使用 `QMessageBox` 等系统对话框。
- **共享数据**：`tokens.json`（1402 个组件令牌、31 个基元、5 个阴影与 29 个 token_keys）、`locales.json`（8 语言 × 193 键）、`icons.json`（293 枚图标）来自
  `tools/elqt_export.py`，C++ 侧通过 `qt_add_resources` 嵌进 `:/elplus/data` 与 `:/elplus/icons`。
- **控件基类**：`ElWidget` 统一处理令牌解析、主题变更通知（`onThemeChanged`）、悬浮 / 禁用变化、焦点环绘制与尺寸档位继承；
  内嵌编辑器（Input / AutoComplete / InputNumber / InputTag / Mention / PathPicker / RichText 等）的颜色与字体在主题切换时刷新。
- **测试**：`test_core`（8 函数 / 10 项）、`test_widgets`（3 函数 / 5 项，131 工厂含 121 控件 × 2 主题渲染与主题切换）、`test_behavior`（25 函数 / 27 项）、`test_diary`（24 函数：22 个 ElDiary 用例 + init/initTestCase）、`test_functional`（6 函数：4 个真实鼠标 / 键盘功能流用例 + init/initTestCase）共 66 个测试函数（QtTest 汇总 72 项）全部通过。
- **自动化测试策略**：控件 / 模型 / 渲染测试使用 Qt 官方 **Qt Test（QTestLib）**——进程内驱动控件、`QSignalSpy` 断言信号、`QTest::mouseClick` / `QTest::keyClicks` / `QTest::keyClick` 模拟真实鼠标键盘、`QT_QPA_PLATFORM=offscreen` 无桌面运行并接入 CTest；`test_functional` 专测用户级功能操作流（点击导航 / 写今天 / 工具栏加粗与 A+ / 搜索保存重开 / Markdown 与分页视图 / 导出），并在 Windows 上给测试进程挂 100 MB Job Object 硬上限、断言工作集与私有内存 ≤ 100 MB。需要跨进程黑盒录制回放时可另选 Squish（商业）或 WinAppDriver / Appium（Windows UI Automation）；Python 侧可用 pytest-qt（ElQT 已有 unittest）。
- **ElDiary 内存上限**：默认启动即把 Qt 像素缓存限制为 16 MB（实测 Release 启动工作集约 37 MB、私有约 17 MB，功能测试全程远低于 100 MB）；需要进程级硬上限时使用 `ElDiary.exe --memory-limit-mb 100`（或 `--memory-limit-mb=100` / 环境变量 `ELDIARY_MEMORY_LIMIT_MB=100`，Windows Job Object 限制提交内存，超出时分配失败），默认可选以避免插入超大图片 / 导出大文件时崩溃。

## 已知取舍

- C++ 侧直接复用 Python ElQT 导出的令牌 / 语言 / 图标数据，不重复维护外观数据；修改 .NET 令牌后需重新运行 `tools/elqt_export.py`。
- 目前验证环境为 Windows + Qt 6.8.3 MinGW；代码只使用 Qt 跨平台 API，未针对 macOS / Linux 做 CI 验证。
- 为保持 `QPainter` 自绘与令牌统一，内嵌编辑器仅作为输入载体（透明背景、无边框），边框 / 图标 / 清除按钮由外层控件绘制。
- 截图中的文本效果依赖系统字体：CI / 离屏环境需设置 `QT_QPA_FONTDIR`（见上）。
