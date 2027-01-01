# 更新日志（CHANGELOG）

> 格式参照 Keep a Changelog。0.x 阶段版本号与 `docs/ROADMAP.md` 的里程碑对应（M0 → v0.1，M1 → v0.2 …）；
> 1.0 起按 SemVer 与 git tag 对齐（新增 = minor、修复 = patch、破坏性 = major），同一版本可按批次有多节，统一用 `## [vX.Y.Z]` 标注；
> `## [未发布]` 仅用于最新 tag 之后的改动。每节按需包含：新增 / 变更（含破坏性变更）/ 修复 / 已知取舍。

## [未发布] · ElDiary 实体迁出到 D:\code\ElDiary（2027-01-01）

> 应用户「我要的真实的」：ElDiary 不再使用目录联接，已整体移动到同级独立目录 `D:\code\ElDiary`（相对 ElPlus 仓库 `../ElDiary`），成为真实独立项目；ElPlus 仓库移除 `src/ElDiary/` 与 `artifacts/ediary-shots/`，本仓库 CI 不再构建 ElDiary。

### 变更（含破坏性变更）

- **实体迁移**：源文件、`tests/`、`README.md` 与 13 张 `artifacts/ediary-shots/` 基线迁移到 `D:\code\ElDiary`；ElDiary 仍是独立 CMake 项目，仅依赖 `ElPlusQt` 静态库，`ELPLUS_QTCPP_DIR` 默认自动探测 `../ElPlus/src/ElPlus.QtCpp`；在外部目录完成配置、构建与测试（`test_diary` 24 + `test_functional` 6，2 套件 30 函数 / 30 项）。
- **仓库清理**：`.github/workflows/ci.yml` 移除 ElDiary 独立构建、测试与截图步骤；`tools/elqt_cpp_guard.py` 移除 `src/ElDiary` 扫描；`.gitignore` 移除 `src/ElDiary/build*` 项；文档同步 `AGENTS.md` / `README.md` / `src/ElPlus.QtCpp/README.md`。**破坏性变更**：本仓库不再包含 ElDiary 源码与截图基线；ElDiary 后续迭代在 `D:\code\ElDiary` 单独构建与测试。

## [未发布] · ElDiary 拆为独立 CMake 项目 + 编辑器能力内化到 ElPlusQt（2027-01-01）

> 回应「把这个日志工具单立一个项目吧不要每次都全量构建。但是你开发时候遇到的这些问题包括编辑器的问题有没有优化我的组件工具」。ElDiary 迁出为 `src/ElDiary` 独立 CMake 项目，单独构建只编译 `ElPlusQt` 静态库与 ElDiary 自身目标；开发 ElDiary 时沉淀的编辑器通用能力（富文本代码块语法高亮、相对路径图片资源解析）上移到 `ElRichText` / `ElMarkdown` 公共 API。

### 变更（含破坏性变更）

- **ElDiary 独立工程**：`src/ElPlus.QtCpp/diary/` → `src/ElDiary/`，新增 `src/ElDiary/CMakeLists.txt` 与 `tests/CMakeLists.txt`，独立配置 `cmake -S src/ElDiary -B src/ElDiary/build`；顶层的 `ELDIARY_BUILD_TESTS` 默认 ON，子工程引入时默认 OFF；`ELPLUS_QTCPP_DIR` 默认自动探测 `../ElPlus.QtCpp`（仓库内）或 `../ElPlus/src/ElPlus.QtCpp`（`D:\code\ElDiary` 等仓库外位置）并可手动覆盖。未提供 `ElPlusQt` 目标时以 `EXCLUDE_FROM_ALL` 自动纳入库并强制关闭 `ELPLUS_QT_BUILD_DEMO` / `ELPLUS_QT_BUILD_TESTS`，只构建依赖的静态库，不构建 Demo / 库测试。**破坏性变更**：移除 `ELPLUS_QT_BUILD_DIARY` 选项与 `src/ElPlus.QtCpp/diary/` 目录，旧脚本请改用 `cmake -S src/ElDiary -B ...`；`ElDiary.exe` 输出路径由 `src/ElPlus.QtCpp/build/diary/ElDiary.exe` 变为 `src/ElDiary/build/ElDiary.exe`。
- **ElPlusQt 库测试套件调整**：`test_diary` / `test_functional` 迁到 `src/ElDiary/tests/`；`src/ElPlus.QtCpp/tests` 保留 `test_core` / `test_widgets` / `test_behavior`（3 套件 37 个测试函数 / QtTest 汇总 43 项）。CI 与 `tools/elqt_cpp_guard.py` 同步覆盖独立目录并跳过构建输出。

### 新增

- **ElRichText 代码块语法高亮**：`ElRichText` 内置 `QSyntaxHighlighter`，自动识别等宽字体代码块并通过 `ElSyntax` 按语言着色（关键字 / 注释 / 字符串等，颜色取主题语义令牌，主题切换自动刷新）；新增 `codeHighlightEnabled()` / `setCodeHighlightEnabled(bool)` / `refreshCodeHighlight()`。原 ElDiary 私有 `DiaryRichCodeHighlighter` 删除，统一走库实现。
- **相对路径图片资源解析**：新增公共函数 `elResolveDocumentImages(QTextDocument&, const QString& baseDirectory)`（`ElDocument.h`）；`ElRichText` 新增 `baseDirectory()` / `setBaseDirectory(const QString&)` / `syncImageResources()`，`ElMarkdown` 重建文档与 ElDiary 导出 / 预览共用同一解析逻辑。
- **测试**：`tests/test_behavior.cpp` 新增 `richTextCodeHighlightAndImages`（验证默认开启、开关、布局格式、相对路径图片加载与切换目录）；ElDiary 两套测试（24 + 6）在独立项目下通过；文档同步 `AGENTS.md` / `README.md` / `src/ElPlus.QtCpp/README.md` / `src/ElDiary/README.md` / `docs/STANDARDS.md` 变更记录与 `docs/COVERAGE-QTCPP.md`。

## [未发布] · ElDiary：真实交互功能测试与 100 MB 内存守卫（2027-01-01）

> 回应用户两个问题：「Qt 没有好的自动化测试吗（主要是功能测试）」与「能限制内存不大于 100M 吗」。Qt 侧继续使用官方 Qt Test（QTestLib，无商业依赖、可离屏运行）并补上独立的真实鼠标 / 键盘功能测试套件；ElDiary 增加进程内存统计、像素缓存预算与可选 Windows Job Object 硬上限。

### 新增

- **真实交互功能测试 `tests/test_functional.cpp`**：独立 CTest 套件 `test_functional`（6 个 QtTest 函数：4 个真实操作流用例 + init/initTestCase），使用 `QTest::mouseClick` / `QTest::keyClicks` / `QTest::keyClick` 走真实控件事件：
  - `navigationWritingAndToolbarFlow`：鼠标点击左侧导航栏（首页 / 日历 / 日记）、点击侧栏「写今天的日记」、富文本真实键入、`Ctrl+A` 全选后点击格式工具栏加粗与 A+、`Ctrl+=` / `Ctrl+0` 缩放；
  - `searchSaveAndReopenFlow`：`Ctrl+N` 新建条目、键入内容、`Ctrl+S` 保存、侧栏搜索框键盘输入命中新条目并鼠标点击打开、清空恢复目录，关闭后重新打开 SQLite 日记本校验持久化；
  - `markdownPreviewAndPageViewFlow`：菜单命令切 Markdown、源码真实键入标题 / 粗体、预览 HTML 断言、点击工具栏斜体包裹、`Ctrl+Shift+P` 分页视图往返、切回富文本、导出 Markdown 与 PNG；
  - `memoryStaysUnder100Mb`：连续新建 / 输入 / 切换主题 / 导出后断言工作集、私有内存与峰值工作集均 ≤ 100 MB，并验证环境变量与像素缓存约定。
- **内存预算与可选硬限制 `DiaryMemory.h/.cpp`**：`currentProcessMemory`（Windows `GetProcessMemoryInfo` 读取工作集 / 私有内存 / 峰值）、`configureMemoryBudget`（`QPixmapCache` 上限 16 MB）、`limitProcessMemoryMb`（Windows Job Object `ProcessMemoryLimit` + `JobMemoryLimit` 硬限制，`initTestCase` 实测对测试进程生效）、`processMemoryLimitMb`、`memoryLimitFromEnvironment`、`formatMemoryStats`。
- **CLI / 环境变量**：`ElDiary.exe --memory-limit-mb 100`（或 `--memory-limit-mb=100`、环境变量 `ELDIARY_MEMORY_LIMIT_MB=100`）在启动时应用硬上限；默认仍执行像素缓存预算但不强制 Job 硬限制，避免插入超大图片 / 导出大文件时内存分配失败导致进程退出。
- **快捷键补齐**：`DiaryWindow::eventFilter` 补齐编辑器焦点下的 `Ctrl+Shift+P` 分页视图切换（此前仅窗口级按键处理）。
- **文档与计数**：`tests/CMakeLists.txt` 注册 `test_functional`；`ElDiaryUi` 在 Windows 链接 `psapi`；QtCpp 测试函数 60 → 66（5 套件，QtTest 汇总 66 → 72 项）；同步 `AGENTS.md`、`src/ElPlus.QtCpp/README.md`、`src/ElPlus.QtCpp/diary/README.md`、`docs/STANDARDS.md` 变更记录。

## [未发布] · ElDiary：代码块语法高亮（Markdown 源码 / 预览 / 富文本动态高亮）（2027-01-01）

> 补上「代码块语法高亮」缺口：库新增零依赖代码语法 Token 化模块 `ElSyntax`，ElMarkdown 预览与导出 HTML、ElDiary Markdown 源码编辑器与富文本代码块均支持多语言语法高亮；无破坏性变更。

### 新增

- **ElSyntax（公共工具）**：新增 `include/ElPlus/ElSyntax.h` + `src/core/ElSyntax.cpp`（仅依赖 Qt Core）：`elSyntaxNormalizeLanguage` / `elSyntaxLanguages` / `elSyntaxDetectLanguage` / `elSyntaxTokenizeLine` / `elSyntaxToHtml`，支持 14 种语言（通用、C/C++、C#、Java、JavaScript、TypeScript、Python、Rust、Go、SQL、Bash、HTML/XML、CSS、JSON），识别关键字、内置类型、字符串、单行 / 块注释、数字与预处理指令；跨行块注释、Python 三引号字符串与逐行状态可保持；根据首行特征自动探测语言；`ElPlus.h` 总入口同步包含该头文件。
- **ElMarkdown 预览 / 导出**：`ElMarkdown::toHtmlFragment` 的围栏代码块改用 `elSyntaxToHtml` 输出内联着色与 Consolas 等宽字体，保留语言标签，空语言时自动探测；主题颜色全部取自语义令牌（Primary / Info / Success / Warning / Danger / TextPlaceholder）。
- **ElDiary Markdown 源码编辑器**：`DiaryMarkdownHighlighter` 对围栏代码块按语言 Token 着色（深 / 浅色自适应配色、关键字加粗、注释斜体、跨行块注释 / 三引号字符串状态重建），无语言标记时按整块内容自动探测；普通 Markdown 语法高亮保持不变。
- **ElDiary 富文本代码块**：`DiaryRichText` 挂载 `DiaryRichCodeHighlighter`，对代码块按内容自动探测语言并动态叠加语法着色（不写入文档内容，保存 HTML 不污染）；切换代码块 / 正文 / 引用 / 清除格式、应用段落样式、切换纸张或皮肤时自动刷新。
- **代码块往返**：`DiaryNotebook::markdownToHtml` 的围栏代码块输出 Consolas 字体族（供富文本识别为代码块）；`htmlToMarkdown` 将富文本代码块还原为带探测语言标记的 ``` 围栏代码块，富文本 ↔ Markdown 双向保留代码块。
- **测试**：`tests/test_behavior.cpp` 在既有 `markdownAndRichText` 用例中增加语言归一化 / 自动探测 / Token 化 / ElMarkdown 代码块 HTML 断言；`tests/test_diary.cpp` 在既有 `editorCommercialFeatures` 用例中增加 Markdown 源码显式语言 / 无语言探测 / 跨行块注释 / 预览 HTML / 往返转换与富文本动态高亮 / 关闭还原断言；测试函数总数不变（ElDiary 24 / QtCpp 4 套件 60 函数 / 汇总 66 项）。同步 `src/ElPlus.QtCpp/README.md`、`src/ElPlus.QtCpp/diary/README.md`、`docs/STANDARDS.md` 变更记录。

## [未发布] · ElDiary：非云功能补齐（农历 / 人生月历 / 纸纹模板宏 / 自定义工具栏 / 样式 / 格式刷 / 简繁转换 / 图片编辑 / 分页视图）（2027-01-01）

> 按「除云账号与远程同步外全部实现」要求补齐 eDiary 4.4.4 剩余本地功能；`ElPlusQt` 公共库与依赖不变，ElDiary 文件仍为 SQLite `.db`（`entries` 表新增可选 `paper` 列，旧库加载时自动识别并按空值兼容）。

### 新增

- **农历**：新增 `DiaryLunar`（1900-01-31 至 2100-12-31，1900–2100 农历月大小 / 闰月表）提供公历农历互转、日名 / 月名、节日（除夕 / 春节 / 元宵 / 龙抬头 / 端午 / 七夕 / 中元 / 中秋 / 重阳 / 寒衣 / 下元 / 腊八 / 小年与元旦等公历节日）、干支纪年、生肖、完整日期文本与整月年龄计算；侧栏迷你日历与日历页单元格显示农历日 / 节日（节日高亮），日历标题与悬停提示显示完整农历，插入菜单新增「农历日期」。
- **人生月历**：`DiaryLifeCalendarWidget` / `DiaryLifeCalendarPanel`（100 年 × 12 个月，滚轮滚动，悬停查看已过 / 剩余月份，出生日期输入与持久化）；日历页新增「人生月历」按钮，工具菜单新增「人生月历」。
- **纸纹管理器**：6 种内置纸张（白色 / 护眼暖纸 / 横线纸 / 方格纸 / 点阵纸 / 信纸）+ 自定义纸张（名称 / 类型 / 行距 / 底色 / 线色）新建 / 编辑 / 删除 / 预览 / 应用 / 设为默认；`DiaryRichText` 改用平铺纸纹（底色、横线、方格、点阵、信纸装订线）；纸张按条目保存在 SQLite `entries.paper`，旧库自动补列，未设置时跟随默认纸张。
- **模板宏与模板管理**：10 个内置模板统一改用 `{{date}}` / `{{weekday}}` / `{{lunar}}` / `{{weather}}` / `{{quote}}` 等宏；`expandTemplateMacros` 支持 16 个英文宏 + 9 个中文别名（未知宏保留原样）；新增 `DiaryTemplateManager`（列表 / 名称 / 说明 / 内容 / 新建 / 保存 / 删除 / 插入 / 设为默认，内置模板受保护），模板选择器支持自定义模板与滚轮滚动。
- **编辑器格式工具栏（默认显示）**：格式工具栏改为默认可见（设置页「显示编辑器工具栏」默认开启），左侧固定样式 / 字体 / 字号三个下拉，新增 `DiaryFormatBar` 字体下拉（微软雅黑 / 宋体 / 黑体 / 楷体 / 仿宋 / 等线 / Arial / Times New Roman / Consolas / Courier New，随光标同步）、字号下拉（Word 中文号数初号至八号 16 档，默认小四 12pt），以及 A+ / A- 按 Word 中文号数档位逐档调节（八号 5pt → 初号 42pt）、插入图片 / 表情 / 待办、剪切 / 复制 / 粘贴、撤销 / 重做等带图标按钮；新增 `DiaryWindow::setEditorFontFamily / setEditorFontSizePreset / adjustEditorFontSize` 公共接口；自定义工具栏可选命令扩充至 38 个，默认 27 个按钮；配置写入 `configVersion: 2`，读取 v1 旧配置时自动迁移为默认显示工具栏并重置为新默认命令列表。
- **样式下拉**：格式工具栏左侧段落样式下拉（`ElSelect`，默认高度 32），新增 `DiaryFormatBar::setCommands / setStyleNames / setCurrentStyle / setPainterActive` 与横向滚轮滚动；`DiaryToolbarCustomize` 可勾选全部 38 个命令并恢复默认。
- **样式管理**：7 个内置样式（正文 / 标题 1–4 / 引用 / 代码块）+ `DiaryStyleManager` 自定义样式；`applyParagraphStyle` 富文本整段重置应用（标题级别、字号比例、粗斜下划线删除线、颜色、行距、对齐、引用缩进、代码字体与背景），Markdown 映射标题 / 引用 / 代码块。
- **格式刷**：`startFormatPainter(continuous)` / `applyFormatPainterToSelection` / `cancelFormatPainter` 捕获字符与段落格式并应用到选区或光标词组；格式菜单 / 右键菜单 / 工具栏均提供单次与连续格式刷，格式刷激活时按钮高亮，`Esc` 取消。
- **简繁转换**：新增 `DiaryChinese`（OpenCC 单字一对一首选映射生成并过滤非 BMP 目标，简→繁 2601 对、繁→简 2929 对）；`convertEditorText(bool)` 支持富文本与 Markdown 选区 / 整篇转换并保留字符格式；格式菜单与右键菜单新增「转为繁体 / 转为简体」。
- **图片编辑器**：新增 `DiaryImageEditor`（裁剪选区、涂鸦画笔 4 色 / 6 档粗细、20 步撤销、旋转 90°、缩放、保存）；双击正文图片或右键「编辑图片...」打开，保存后回写原图并刷新文档图片资源。
- **Word 分页视图**：新增 `DiaryPageView`（A4 794×1123、正文区 666×995、自动分页、纸纹背景、页码、滚动条、`Ctrl+滚轮` 缩放、`renderPage(page, scale)` 离屏渲染）与 `view.pageView` / `Ctrl+Shift+P` 切换、双击页面或 `Esc` 返回编辑；缩放与纸张变化同步刷新。
- **测试与文档**：`tests/test_diary.cpp` 新增 `lunarChineseAndWidgets`（农历 / 简繁 / 模板宏 / 人生月历 / 管理器 / 图片编辑器）与 `windowExtrasPersistenceAndTools`（模板、纸张、样式、工具栏、格式刷、简繁转换、农历插入、分页视图、Markdown 映射、配置与条目纸张重开恢复），共 24 个 QtTest 函数（22 个用例 + init/initTestCase），QtCpp 4 套件 60 个测试函数（QtTest 汇总 66 项）；重拍 13 张 `artifacts/ediary-shots/`；同步 `AGENTS.md`、`src/ElPlus.QtCpp/README.md`、`src/ElPlus.QtCpp/diary/README.md`、`docs/STANDARDS.md` 变更记录；补充 Release 构建说明（`build-release` + `-s` 剥离符号，`.exe` 本体从 Debug 约 60 MB 降至数 MB，Qt 运行时由 `windeployqt` 动态部署）。

### 修复

- 修复 `mergeFormatOnTextFragments` / `clearTextFragments` / `imageFragmentAt` 将 `QTextFragment::position()`（已是文档绝对位置）再次加上 `block.position()` 的问题，非首段落的整段格式、图片定位与样式应用不再错位。
- 修复 `DiaryStyleManager::currentDef()` 编辑 / 保存时丢失未在表单展示的样式字段（`color` / `strikeOut` / `quote` / `code`）的问题。
- 修复格式工具栏增高到 32px 后编辑区顶部布局偏移（期望值由 80 更新为 84，格式栏与标尺不再重叠）。
- 修复暗色皮肤（Dark 等）下白色纸张上的正文仍使用浅色文字导致几乎不可读的问题：浅色纸张统一使用深色正文 / 选区配色（`DiaryRichText::applyPageStyle`）。

### 已知取舍

- 远程账号 / WebDAV / FTP / S3 云同步、会员与在线皮肤商店仍明确不做；分页视图为只读分页预览，点击 / 双击回到富文本或 Markdown 编辑；简繁转换为单字映射，不含词组级多候选；图片编辑器不含滤镜 / 文字标注。

## [未发布] · ElDiary：商用级编辑区与可靠性增强（2026-12-31）

> 针对「真实可用、编辑区对标商用工具」要求，补齐富文本 / Markdown 编辑体验并修复可用性缺陷；`ElPlusQt` 公共 API 仅 `ElMarkdown` 新增 `setBaseDirectory` / `baseDirectory`（非破坏性），ElDiary 数据库格式仍为 SQLite `.db`。

### 新增与增强

- **富文本编辑**：标题 / 正文 / 引用 / 代码块 / 对齐 / 无序与有序列表 / 清除格式支持整段选区并再次执行切换；行距与首行缩进在切换条目后保留（不再被打开逻辑覆盖）；表格内 `Tab` / `Shift+Tab` 切换单元格，末格 `Tab` 自动追加一行；图片可双击或右键调整显示宽度（恢复原始尺寸）；插入链接改用独立表单（显示文字 + 地址，自动补 `https://`，支持 Markdown 语法）；`Ctrl+点击` / 双击链接打开；新增 `Ctrl+F` 查找替换、`F3` / `Shift+F3` 下一个 / 上一个、`Ctrl+H`、`Ctrl+K`、`Ctrl+E/L/R` 对齐、`Ctrl+=/+/−/0` 缩放、`Ctrl+Shift+V` 纯文本粘贴、`Alt+1..4` 标题、`Ctrl+V` 粘贴图片；扩展右键菜单（加粗 / 斜体 / 下划线 / 清除格式 / 插入链接与图片 / 打开或复制链接 / 图片大小）。
- **查找替换**：支持区分大小写、向前 / 向后、回绕提示、全部替换可撤销（`undo()` 恢复），Markdown 与富文本共用；`DiaryFindContent` 新增「查找上一个」。
- **Markdown 模式**：源码新增行号区、当前行高亮、Markdown 语法高亮（标题 / 引用 / 列表 / 链接 / 图片 / 粗斜删除线 / 行内代码 / 代码围栏）；空选区加粗 / 斜体 / 删除线 / 下划线自动把光标放在标记中间，再次执行可去包裹；多行标题 / 引用 / 列表 / 代码围栏可整段切换；`ElMarkdown` 新增 `baseDirectory` 并加载相对路径图片资源，预览与导出图片可用。
- **图片与附件**：编辑器内图片改用相对路径（`<日记本>.attachments/<条目 id>/...`），附件只登记一次；粘贴图片使用唯一文件名；新增 `insertImageFile` / `imageCountInEditor` / `resizeImageAtCursor` 公共接口；HTML 导出把相对图片内嵌为 `data:` URI；`exportEntryHtml` / PDF 导出前加载图片资源，迁移数据库与附件目录到新位置后仍可正常显示与导出。
- **可靠性与性能**：保存改为同目录临时 SQLite + `QSaveFile` 原子替换；打开数据库改为先加载到临时对象，失败不破坏当前状态；自动保存 1 秒防抖 + 15 秒强制落盘，编辑同步做 160ms 合并（打字时不再每次重写 HTML / 大纲 / 附件栏）；备份轮换改为首次 / 手动保存 / 至少 300 秒节流；切换条目记住光标位置与滚动位置；另存为复制附件目录并改写相对路径，失败回滚；合并 / 分卷 / 文件夹同步同步附件目录并使用原子写入；关闭窗口保存失败时不再直接退出。
- **测试与文档**：`tests/test_diary.cpp` 新增 `editorCommercialFeatures`（行距保留、整段格式切换、查找替换回绕与可撤销、表格 Tab 加行、图片相对路径 / 尺寸 / HTML 内嵌 / 迁移后 PDF 与 PNG 导出、Markdown 行号与高亮 / 图片预览、光标记忆与自动保存），共 22 个 QtTest 函数（20 用例 + init/cleanup）；QtCpp 4 套件 58 个测试函数（QtTest 汇总 64 项）；重拍 13 张 `artifacts/ediary-shots/`。
- **已知取舍**：农历 / 人生月历、纸纹与模板宏、自定义工具栏、格式刷、样式下拉、简繁转换、图片编辑器（裁剪 / 涂鸦）、云同步仍不在本期实现清单内。

## [未发布] · ElDiary：用 ElPlus.QtCpp + C++17 1:1 复刻 eDiary 4.4.4（2026-12-31）

> 新增独立实战应用 `src/ElPlus.QtCpp/diary/`（可执行程序 `ElDiary.exe`）：使用 `ElPlusQt` 组件库与 Qt 6 / C++17 复刻本机 eDiary 4.4.4 主界面并补齐全部本地功能（加密 / 附件 / 备忘 / Markdown / 统计 / 备份合并 / 文件夹同步 / 导入导出 / PDF / 本地 AI）；不修改库公共 API，无破坏性变更。

### 新增

- **ElDiary 应用（`ElDiaryCore` / `ElDiaryUi` 静态库 + `ElDiary.exe`）**：CMake 选项 `ELPLUS_QT_BUILD_DIARY`（顶层默认 ON）。
  - **1:1 主界面**：28px 自绘标题栏（橙色 e 图标、窗口标题、脏标记、最小化 / 最大化 / 关闭）、22px 菜单栏（文件 13 / 编辑 9 / 视图 12 / 日记 7 / 插入 6 / 附件 4 / 格式 17 / 表格 7 / 收藏 2 / 工具 6 / 帮助 2 项 + 会员服务）、48px 蓝色导航栏（账号 / 首页 / 日记 / 文档 / 日历 + 同步 / 设置 / 更多）、190px 侧栏（`ElSearchBox` 搜索、迷你日历、标签列表、快捷条、年 → 月 → 日目录树、底部横向滚动条）、编辑区（标签栏、1–21cm 标尺、富文本 / Markdown 双模式编辑页、大纲面板、可选格式工具栏、附件栏真实计数与纸张 / 模板入口）、28px 状态栏（`普通 | 100% | 已保存 | 字数 | 行 / 列` + 加密提示）。
  - **6 套皮肤**：`Default` / `Dark` / `Warm` / `NeoStyle` / `Win10` / `Win98`，映射到 ElPlus 主题（Light / Dark / Material / Fluent / HighContrast）并叠加 eDiary 风格调色板。
  - **日记与浏览**：32 篇示例日记与欢迎页；目录树 / 日历 / 标签 / 搜索（空格 AND、`|` OR）/ 收藏 / 回收站 / 克隆 / 重命名 / 文档与日记互转；侧栏搜索与带上下文片段的全局搜索；日记时光轴、往年今日、我的收藏、待办汇总（勾选回写原文）、字数统计与年度柱状图（`ElChart`）；10 个日记模板；文档列表 / 卡片双视图。
  - **编辑**：富文本加粗 / 斜体 / 下划线 / 删除线 / H1–H4 / 正文 / 引用 / 代码块 / 对齐 / 列表 / 清除格式、插入日期时间 / 链接 / 图片 / 待办 / 分隔线 / 表格（增删行列）、暖纸纸张、Ctrl+滚轮缩放、格式工具栏开关；**Markdown 模式**（源码 + `ElMarkdown` 实时预览 + 标题大纲 + 富文本 / Markdown 双向转换，支持标题、粗斜删除线、引用、列表、任务、表格、围栏代码、图片、链接、双链）；**查找与替换**（大小写敏感 / 查找下一个 / 替换 / 全部替换，富文本与 Markdown 均可用）；**附件**（链接 / 文件 / 图片 / 批注管理对话框，文件复制到 `<日记本>.attachments/<条目 id>/`，拖放图片、粘贴剪贴板图片、独立图片查看器缩放旋转）；**编辑器右键菜单**（剪切 / 复制 / 粘贴 / 全选 / 查找替换 / 插入待办与日期时间 / 朗读文章（Windows SAPI）/ 独立窗口阅读 / 导出 PDF / 浏览图片 / 清除格式）。
  - **数据与安全（SQLite）**：本地存储改为标准 SQLite 数据库 `.db`（`SQLite format 3` 文件头，Qt 官方 `Qt6::Sql` / `QSQLITE` 驱动，零第三方依赖；`meta` / `entries` / `attachments` / `memos` / `tags` 五表事务写入），默认 `data/我的日记本.db`，兼容读取旧版 `ELDIARY-EDF 1/2` 文本文件；设置 / 修改 / 清除访问密码，启用后以随机盐 + 4096 轮 SHA-256 派生密钥对标题 / 正文 / 标签 / 附件名与目标 / 备忘等字段加密写入 SQLite（明文文件中不出现正文），密码不落配置；1 秒防抖自动保存；每次保存前轮换 `.bak` / `.bak1` / `.bak2`，备份与恢复对话框（恢复前另存 `.before-restore`）；批量导入 txt / md / html、DayOne JSON 导入；整本导出 HTML / TXT / Markdown / PDF、单篇导出 HTML / PDF；按年份分卷与合并其他 `.edf`；**文件夹同步**（配置同步目录，手动「立即同步」+ 每 10 分钟自动同步，按条目 id 合并较新版本并回写远端）；配置持久化 `eldiary-config.json`（皮肤 / 7 项设置开关 / 显隐 / 缩放 / 同步文件夹 / 上次同步 / 窗口几何）；日历备忘（重复 / 每年 / 提前提醒 / 启用 / 删除，启动与每 30 秒检查提醒）；**本地离线写作助手**（摘要 / 关键词 / 写作建议 / 周月年总结，全程本地规则不联网）。
  - **6 个导航页面**：首页（统计卡 / 最近日记 / 往年今日）、文档（列表 / 卡片视图）、日历（6×7 月历 + 每日标题 + 备忘标记 + 「＋ 添加备忘」 + 双击新建 / 编辑备忘）、同步（同步文件夹 / 同步方式 / 冲突处理 / 自动同步 / 上次同步 / 状态 + 立即同步 / 选择文件夹）、设置（6 皮肤 + 7 开关 + 设置密码 + 同步文件夹 + 加密状态 + 快捷键提示）、账号（本地账号、日记 / 文档 / 字数 / 收藏 / 回收站统计、加密状态、文件大小与路径）。
  - **编辑器补强（Word 风格）**：上标 / 下标、字体（`QFontDialog`）、文字颜色 / 背景色（`QColorDialog`）、首行缩进 / 增减缩进、单倍 / 1.5 / 2 倍行距、粘贴为纯文本（Ctrl+Shift+V）、格式工具栏新增 字体 / 颜色 / 高亮 按钮；插入日期 / 时间 / 代码块 / 符号表情；打印与打印预览（Qt PrintSupport 官方模块）；导出单篇为一张长图（PNG / JPEG）；数学表达式计算；Markdown 编辑器回车自动续写列表 / 任务 / 引用与有序列表递增、空项回车退出、Tab / Shift+Tab 缩进选中行。
  - **ElDiaryMcp 服务端**：控制台 stdio JSON-RPC 2.0（读写 SQLite `.db`，`initialize` / `ping` / `tools/list` / `tools/call` / `resources/list` / `resources/read`），11 个工具（`list_entries` / `read_entry` / `create_entry` / `update_entry` / `delete_entry` / `search_entries` / `list_tags` / `list_todos` / `stats` / `list_memos` / `create_memo`），支持加密 `password`、写入前自动备份、`ELDIARY_MCP_FILE` 默认文件与 `edf://local` 资源。
  - **测试与截图**：`tests/test_diary.cpp` 22 个 QtTest 函数（新增加密与密码、附件与备忘重复规则、Markdown 互转与统计、备份 / 恢复 / 合并 / 分卷 / DayOne / 批量导入 / PDF、辅助对话框组件、窗口高级功能与配置持久化、编辑器能力、商用编辑区回归 `editorCommercialFeatures`、MCP 服务端读写删查与加密密码）；`ElDiary.exe --screenshot` 生成 13 张基线截图（6 皮肤 + 6 页面 + 格式工具栏）到 `artifacts/ediary-shots/`；`tools/elqt_cpp_guard.py` 将 `diary/` 纳入调试残留与语言键检查。
  - **已知取舍**：本地数据使用标准 SQLite `.db`（不再写入自有 `.edf` 文本格式，仅兼容读取旧版），不读取 / 修改 eDiary 加密二进制 `.edf`；**远程服务器功能不在需求范围**（用户明确不需要）：官方账号登录 / WebDAV / FTP / S3 云同步 / 会员 / 在线皮肤商店均不做，保留本地文件夹同步；AI 助手为本地离线规则实现；语音朗读仅 Windows；与 eDiary 仍非逐项等价的编辑器细节（农历 / 人生月历、纸纹管理器与模板宏、自定义工具栏、格式刷、样式下拉、简繁转换、图片编辑器等）见 `src/ElPlus.QtCpp/diary/README.md`。

## [未发布] · 深度优化：QtCpp 行为覆盖 100% / WinForms 大列表绘制 / PinBox 粘贴（2026-12-31）

> 在不改变控件数量与公共 API 的前提下，补齐 QtCpp 行为测试缺口、优化 WinForms 大列表绘制，并增强 `ElPinBox` 四端交互；无破坏性变更。

### 优化与修复

- **QtCpp 行为测试覆盖 91 / 121 → 121 / 121（100%）**：为剩余 30 个控件补齐真实行为断言（显示 / 布局 / 选择 / 导航 / 浮层 / V2），Demo 总览指标同步为 100%；测试函数仍为 36 个（QtTest 汇总 42 项）。
- **WinForms 大列表绘制优化**：`ElTree` 只遍历并绘制视口可见行区间（含上下缓冲），可见节点序列未变化时跳过 `VisibleNodes` 的 `ObservableCollection` 重建；`ElTransfer` 每帧只构建一次左右有序列表，只绘制可见行区间，命中测试改用可见起始偏移。新增内部 `ComputeVisibleRowRange` 与 2000 节点 / 500 项渲染回归测试。
- **ElPinBox 四端增强**：WPF / WinForms / ElQT / QtCpp 新增剪贴板粘贴（Ctrl+V / `PasteFromClipboard` / `paste`，仅保留数字），Backspace 改为删除当前活动格字符（活动格在中间时不再固定删末尾），并补充粘贴与中间退格测试。

## [未发布] · 新增组件扩充：ElKbd / ElNoticeBar / ElPinBox（2026-12-31）

> 在四端（WPF / WinForms / ElQT / QtCpp）同步新增三个真实组件，WPF 控件数 118 → 121；无破坏性变更。

### 新增

- **ElKbd（键盘按键 / 键帽）**：WPF `Control` + 渐变描边键帽模板（`ElKbdBorderThickness` 下边 2px 模拟厚度）；WinForms GDI+ 自绘；ElQT / QtCpp 自绘。支持三档尺寸（18 / 22 / 26）、禁用态与等宽字体令牌；`ElSizeScope` 继承。
- **ElNoticeBar（公告条）**：单行公告条，支持 `Text` / `Type`（复用 `ElAlertType` 四类语义色）/ `ShowIcon` / `Closable` 与三档高度（24 / 32 / 40）；点击关闭触发 `Close` / `closed` 并折叠（隐藏）自身；颜色与图标全部由令牌 / 模板触发器驱动。
- **ElPinBox（PIN / 验证码分格输入）**：仅接受数字，`Value` 自动去非数字并截断到 `Length`（1–12，默认 6）；支持 `Mask` 掩码、键盘数字输入、退格 / 删除、左右 / Home / End 移动活动格、`InputText` 多字符输入；`ValueChanged` / `Completed` 事件；WPF 用 `ElPinBoxCell` 只读模型 + `ItemsControl` 数据模板触发器呈现活动 / 已填充 / 禁用 / 三档尺寸，WinForms 与 Qt 端原生自绘。
- **组件级令牌**：`ElKbd*`（9 个）、`ElNoticeBar*`（15 个）、`ElPinBox*`（14 个）全部加入 `ElComponentTokens.cs` 并导出到 `tokens.json`。
- **Demo 与测试**：WPF 新增「新增 · Kbd / NoticeBar / PinBox」页（截图 `137-new-components-light.png` / `138-new-components-dark.png`）；WinForms 新增「新增 · Kbd / NoticeBar / PinBox」页（`wf-43-new-components-light.png` / `wf-44-new-components-dark.png`）；ElQT 杂项页与 QtCpp 更多组件页加入三项演示；QtCpp 新增 `newBasicWidgets` 行为测试。
- **测试**：WPF +13（`ElKbdTests` / `ElNoticeBarTests` / `ElPinBoxTests`）、WinForms +4、ElQT +4（`test_new_widgets.py`）、QtCpp +1 个测试函数，全量测试 WPF 1089 / WinForms 398 × 2 / DiaryDemo 38 / MCP 13 / ElQT 124 / QtCpp 36 个测试函数；覆盖对照 121/121（`docs/COVERAGE.md`、`docs/COVERAGE-QTCPP.md`）。

## [未发布] · 四套风格主题与主题页细节强化（2026-12-31）

> 参考其他主流组件库与设计系统的风格差异，补充第 10–13 套内置主题，并强化主题页的视觉预览与当前态反馈；无破坏性变更。

### 新增

- **四套内置风格主题**（Core `ElBuiltInThemes` 与 WPF `ElThemes` 同步定义，导出 `tokens.json` 后 WinForms / ElQT / QtCpp 自动复用）：
  - `Material`：参考 Material Design 3 / MaterialDesignInXamlToolkit，紫调主色 `#6750A4`、12px 圆角、控件高度 28 / 40 / 48、Roboto 字体族与 Material 分层表面色，语义色种子 `#146C2E / #A15C00 / #B3261E / #0061A4`。
  - `Carbon`：参考 IBM Carbon，白底 + 权威蓝 `#0F62FE`、2px 锐角、IBM Plex Sans 字体族、Gray 10 / Gray 100 中性灰层次，语义色种子 `#198038 / #8E6A00 / #DA1E28 / #0043CE`。
  - `Nord`：参考 Nord 极地冷色调，灰蓝夜色 `#2E3440`、深蓝主色 `#5E81AC`、6px 圆角、低饱和冰蓝语义色。
  - `Catppuccin`：参考 Catppuccin Mocha，粉彩暗色底 `#1E1E2E` / `#181825`、薰衣草蓝 `#7287FD` 主色、10px 圆角、分层表面色。
- **语义色导出**：`tools/elqt_export.py` 解析 `ElThemeSpec.WithSemanticColors`，将语义色种子同步到 `tokens.json`，ElQT / QtCpp 与 .NET 端语义色保持一致。

### 变更与修复

- **WPF 主题页**：主题包按钮容器改为 `WrapPanel` 支持 13 套主题自动换行；新增「当前主题色板」9 色实时预览条（主色 / 成功 / 警告 / 危险 / 信息 / 页面 / 表面 / 文字 / 边框，全部 DynamicResource 随主题刷新）；补齐 Material / Carbon / Nord / Catppuccin 切换项；Demo 品牌区改为 `13 主题`。
- **WinForms 概览页**：修复主题切换按钮固定高亮 `Light` 的问题，改为随 `ThemeChanged` 高亮当前主题；主题横幅与品牌区文案同步 13 套主题。
- **ElQT / QtCpp**：主题与令牌页自动展示全部 13 套主题卡并更新文案与总览统计（13 套）；QtCpp 额外主题总览截图由 4 张扩展为 8 张（新增 Material / Carbon / Nord / Catppuccin），截图总数 54 → 58。
- **截图基线**：WPF 新增 `133-theme-material.png` / `134-theme-carbon.png` / `135-theme-nord.png` / `136-theme-catppuccin.png`（共 136 张）；WinForms 新增 `wf-39-overview-material.png` / `wf-40-overview-carbon.png` / `wf-41-overview-nord.png` / `wf-42-overview-catppuccin.png`（共 42 张）；ElQT 重拍 15 页主题与令牌页（仍 32 张）。

### 测试与验证

- 扩展现有主题测试（不增加测试条数）：WPF `ModernFeaturesTests`（13 套与四套新主题应用）、WinForms `ThemeAndScopeTests`（13 套名称、主色 / 语义色 / 背景色 / 控件高度 / 圆角 / 字体族）、MCP `McpServerTests`（13 套与 Material / Catppuccin 字段）、ElQT `test_core.py`（四套新主题解析与应用）、QtCpp `test_core.cpp`（四套新主题颜色 / 尺寸 / 字体断言）。
- 测试：WPF 1076、WinForms 394 × 2（`net9.0-windows` / `net48`）、DiaryDemo 38、MCP 13、ElQT 120、QtCpp ctest 3/3（35 个测试函数）。
- 截图基线：WPF 136 / WinForms 42 / QtCpp 58 / ElQT 32 / WeChatDemo 1。

## [未发布] · Midnight 主题与 WinForms ElIcon 矢量图标（2026-12-31）

> 围绕广度 / 深度 / 视觉效果再打磨一轮：全端新增第 9 套深色主题 `Midnight`，WinForms 补齐原生矢量图标控件 `ElIcon` 与 SVG path 解析管线，并升级 WinForms Demo 的状态横幅、品牌与导航图标；无破坏性变更。

### 新增

- **Midnight 内置主题**（`Midnight` / 子夜）：Core `ElBuiltInThemes.Midnight` 与 WPF `ElThemes.Midnight` 同步定义，深蓝夜色背景 `#0A0F1F`、靛蓝主色 `#6C8CFF`、8px 圆角、控件高度 26 / 34 / 42，带完整中性色令牌覆盖；同步导出 `tokens.json`，WinForms / ElQT / QtCpp 直接复用；WPF 主题页补齐 `Fluent` / `Midnight` 切换按钮，ElQT 新增「主题与令牌」页（9 套主题色板卡 + 一键切换），QtCpp 主题页与额外主题截图纳入 Midnight。
- **WinForms `ElIcon`**：`ElIcon : ElControlBase` 提供 `Icon`（293 个官方 kebab-case 图标名，不区分大小写，未知名称抛 `ArgumentException`）、`Type`（复用 `ElTextType` 语义色）、`IconSize`（显式 DIP，`NaN` 自动按 `ControlSize` 取 `ElIconSize*` 令牌）、`Spin`（`ElIconSpinDuration` 驱动旋转，不可见 / 禁用 / 未创建句柄时自动停表）与静态 `DrawIcon` / `Exists` / `Names`。
- **SVG 图标管线扩展**：`tools/ElPlus.IconGen` 新增可选第 3 参数，生成 WinForms 原始 path 数据 `src/ElPlus.WinForms/Icons/ElWinIcons.g.cs`（WPF `ElIcons.g.cs` 输出保持不变）；`ElSvgPath` 完整支持 M/L/H/V/C/S/Q/T/A/Z 全部大小写命令、隐式重复坐标组与 W3C 椭圆弧转三次贝塞尔，nonzero 填充规则与 WPF `ElIcon` 对齐。
- **图标令牌**：Core 新增 `ElIconSizeSmall`（14）/ `ElIconSizeDefault`（16）/ `ElIconSizeLarge`（18）/ `ElIconSpinDuration`（1000ms）标量令牌，WPF 已有同名组件令牌保持同步。

### 变更与修复

- **WinForms Demo 视觉升级**：新增 `DemoStatusBanner` 圆角状态横幅（`PrimaryLight9` 底 + `PrimaryLight7` 描边 + `info-filled` 图标 + 主色文本），替换 Overview / Controls / Form / Overlay / Data / Navigation / Advanced / Phase7 / Phase8 / Phase9 / Client 页顶部的裸 Label；侧栏 18 项导航增加矢量图标、品牌 mark 改用 `element-plus` 图标；Overview 主题按钮改为遍历 `ElBuiltInThemes.BuiltIn`（自动包含 Midnight），主题横幅显示 `#RRGGBB` 主色与 9 套主题；ControlsPage 新增 `ElIcon` 图标展示卡（语义色 / 尺寸 / Spin 加载态）。
- **截图基线扩展**：WPF 新增 `131-theme-fluent.png` / `132-theme-midnight.png`（共 132 张）；WinForms 新增 `wf-37-overview-midnight.png` / `wf-38-form-midnight.png`（共 38 张）；QtCpp 新增 `extra-overview-midnight.png`（共 54 张）；ElQT 新增 `15-themes-light/dark.png`（共 32 张）。
- **文档与守卫**：同步 `AGENTS.md` / `README.md` / `STANDARDS.md` / `BACKLOG.md` / `COMPARISON.md` / `MIGRATION.md` / `THEMING.md` / `MCP*.md` / `NET48.md` / `PARITY-AUDIT.md` / Qt 两端 README 与 CI 截图门槛；MCP `list_themes` 与 `elplus://themes` 资源返回 9 套主题。

### 测试与验证

- 新增 `ElIconTests` 9 条（图标目录、参数校验、尺寸令牌继承、Midnight 令牌、位图绘制、窗体渲染、Spin 起停、全 293 图标 SVG path 解析、圆弧 / 二次 / 相对命令与畸形输入）；更新主题与 Demo 计数测试（WPF `ModernFeaturesTests`、WinForms `ThemeAndScopeTests`、MCP `McpServerTests`、ElQT `test_core.py` / `test_demo.py`、QtCpp `test_core.cpp`）。
- 测试：WPF 1076、WinForms 394 × 2（`net9.0-windows` / `net48`）、DiaryDemo 38、MCP 13、ElQT 120、QtCpp ctest 3/3（35 个测试函数）。
- 截图基线：WPF 132 / WinForms 38 / QtCpp 54 / ElQT 32 / WeChatDemo 1。

## [未发布] · 四端 Demo 一致性与 WinForms 外壳重构（2026-12-31）

> 统一 WPF / WinForms / ElQT / ElPlus.QtCpp 四端 Demo 的窗口尺寸、侧栏风格与导航粒度：窗口统一 1180×800，Qt 两端拆分分类页以对齐 WPF 菜单粒度，WinForms 外壳按 WPF 风格重做；不删除任何示例控件，无公共 API 变更。

### 变更与修复

- **WinForms Demo 外壳重构**：`MainForm` 改为 1180×800、224 侧栏 + 56 顶栏 + 88 底部品牌卡；侧栏按 7 组 18 个扁平 `NavItem` 分组（选中圆角底 / 悬停底 / 键盘 Enter / Space），顶栏显示页面标题与描述并提供浅色 / 深色 `ElSegmented` 切换，`PageBase` 将标题与说明移出正文由顶栏承载；所有 36 张 WinForms 截图重拍。
- **ElPlus.QtCpp Demo 13 → 24 页**：按领域拆分为总览、基础组件、展示组件、表单输入、选择校验、布局容器、布局辅助、数据展示、树与列表、导航组件、菜单与通知、反馈与浮层、浮层与引导、图表、工业组件、文档编辑、终端与媒体、AI · 对话、AI · 推理与工具、AI · 卡片、AI · 协作、主题与令牌、更多组件、更多数据组件；侧栏加滚动区适配 24 项，窗口统一 1180×800；`DemoPage` 内容区改为 `QScrollArea` 并修复总览统计卡被压缩导致数值不显示的问题；重拍 53 张截图。
- **ElQT Demo 7 → 14 页**：拆分为总览、基础组件、展示组件、表单控件、日期与选择、浮层反馈、数据展示、高级组件、图表文档、文档编辑、AI · 对话、AI · 卡片、布局导航、杂项辅助；侧栏宽 224，交互与截图窗口统一 1180×800；重拍 30 张截图（14 页 × 深浅 + 反馈页 Dialog 2 张）。
- **QtCpp 离屏插件部署**：`windeployqt` POST_BUILD 追加 `--include-plugins qoffscreen`，避免自动部署 `qwindows` 后 `--screenshot` 离屏运行找不到 `offscreen` 平台插件（本地与 CI 均可直接运行截图命令）。
- **一致性守卫**：WPF `DemoDeliveryTests` 新增四端 Demo 窗口 1180×800 校验；ElQT `test_demo.py` 增加 14 页 / 30 张 / 1180×800 尺寸断言。
- **ApiGen 兼容**：`ElPlus.ApiGen` 解析 WinForms `NavGroups` 元组表作为页面标签来源（保留旧 `CreateNavButton` 兜底），重新生成 `ElWinApiCatalog.g.cs` 以同步新版导航文案。
- **文档与 CI**：同步 README、AGENTS、STANDARDS、BACKLOG、COMPARISON、Qt 两端 README 与 `docs/COVERAGE-QTCPP.md` 的页数 / 截图计数；CI 截图数量门槛更新为 ElQT 30、QtCpp 53。

### 测试与验证

- `dotnet build ElPlus.sln --no-incremental -warnaserror`（Debug / Release）：0 警告 0 错误。
- 测试：WPF 1076、WinForms 385 × 2（`net9.0-windows` / `net48`）、DiaryDemo 38、MCP 13、ElQT 119、QtCpp ctest 3/3（35 个测试函数）。
- 截图基线：WPF 130 / WinForms 36 / QtCpp 53 / ElQT 30 / WeChatDemo 1；`elqt_cpp_guard.py` / `elqt_cpp_coverage.py` / `elqt_export.py` 一致性通过。

## [未发布] · 广度 / 深度 / 视觉与美观性打磨（2026-12-30）

> 以截图与控件面差距为切入点做一轮打磨：WinForms Demo 与 `ElCard` 同步景深体系，补齐 `ElTransfer` 滚动与 `ElCalendar` Enter / Space，QtCpp 总览页展示真实覆盖与质量指标并加过时计数守卫，WPF Demo 品牌与版本对齐 v1.4.0；无破坏性变更。

### 变更与修复

- **WinForms Demo 视觉**：`PageBase` 改为圆角满宽响应式卡片，新增多层柔和阴影、顶部高光与独立留白（`DemoCard`），侧栏绘制品牌 mark、分隔细线与 `WinForms · v1.4.0` 副标题，主题状态补充浅色 / 深色模式文案。
- **WinForms 控件景深**：`ElCard` 改为圆角表面 + 分层阴影 + 顶部高光（`Shadow=Always` 常显 / `Hover` 悬停抬升），背景透明化避免方形底边；Demo `ElCard` 示例开常显阴影。
- **WinForms 行为深度**：`ElTransfer` 新增自绘裁剪视图区、按侧像素滚动偏移、鼠标滚轮滚动与滚动条，并在上下边界 clamp；`ElCalendar` 新增 Enter / Space 确认当前选中日期并触发 `DateSelected`（`IsInputKey` 放行）；`PublicAPI.Unshipped.txt` 登记 `ElTransfer.OnMouseWheel` protected override。
- **QtCpp 总览与守卫**：总览页补 12 个组件分组标签、覆盖 / 行为 / 共享数据三条进度指标与 13 页 Demo 列表，替换过时的 `125 个控件` / `125/125` / `26 项行为测试` 文案为 `118` 与 `35 个测试函数`；`tools/elqt_cpp_guard.py` 新增 Demo 过时计数检查。
- **WinForms 字体族解析与主题切换崩溃修复**：`ElWinTheme` 将 `FontFamily` 令牌的逗号回退列表解析为实际已安装字体族（GDI+ 不识别列表，原先整串传入会回退成 `Microsoft Sans Serif`）；字体池与 `ElTrackedFont` 改用解析后的字体族作为键；修复切换到 `Fluent` 等不同字体族主题时，WinForms 因「等价字体赋值是空操作」保留已释放的旧字体、绘制 `TextBox` 占位符抛 `ArgumentException` 的崩溃。新增 3 条回归测试，WinForms 截图按真实主题字体重拍。
- **QtCpp `ElProgress` 文本裁切**：修复行内进度条右侧百分比文字向右溢出 6px 导致 `%` 被父容器裁切的问题（`ElProgressTextMargin` 统一计入文字区域宽度，左右边距对称）。
- **WPF Demo 品牌**：主窗口标题 / 副标题与侧栏页脚对齐 v1.4.0（`118 控件 · 8 主题 · 8 语言` / `293 图标`），`ElIcon` 前景改 `{DynamicResource ElBrushWhite}` 消除颜色字面量。

### 测试与验证

- 新增测试：WinForms `ElTransfer` 滚轮滚动与边界 clamp、`ElCalendar` Enter / Space 确认、`ElWinTheme` 字体族解析 / 共享池 / 切换 `Fluent` 后占位符字体存活；WPF Demo 交付守卫新增 `MainWindowBranding_ShouldReflectCurrentReleaseAndAvoidColorLiterals`。
- 测试：WPF 1075、WinForms 385 × 2（`net9.0-windows` / `net48`）、DiaryDemo 38、MCP 13、ElQT 119、QtCpp ctest 3/3（35 个测试函数）。
- 截图基线：WPF 130 / WinForms 36 / WeChatDemo 1 / QtCpp 31 全部重拍或复核；`tools/elqt_cpp_guard.py` / `elqt_cpp_coverage.py` 通过。

## [未发布] · 代码审核整改：规范 / 文档 / 正确性与稳态（2026-12-30）

> 按 `docs/AUDIT-2026-12-30.md` 与 `docs/AUDIT-FIX-SDD.md` 执行 S0–S6：修复 30 项 P1 与高价值 P2，补齐守卫与自动化测试，同步文档计数与生成物；无公共类型 / 成员删除或重命名。

### 修复与改进

- **S0 文档与 CI**：CI / Release 增加 `ElPlus.DiaryDemo.Tests`；`CHANGELOG` 版本标题按 tag 归属；`STANDARDS` 技术基线 / 依赖表 / 变更记录 / `PART_` 规则与 `AGENTS` 文件地图、关卡计数统一；`QFileDialog` / `OpenFileDialog` 文件选择系统对话框口径明确为豁免。
- **S1 Core + WinForms**：修正图表 tooltip 未定义令牌；`ElWinThemeManager` 原子应用；AI / 客户端控件接入 `ElWinLocale`（`ElLocaleData` 8×193 键）；AI 控件 `Dispose` 退订与 `ElWinTheme` 字体缓存释放；`ElListBox` 空态、`ElModelPicker` 无障碍名、`ElToolBar` / `ElStatusBar` 主题联动；`ElThemeSpec.WithToken/WithPadding` 未知键改为抛 `ArgumentException`；`ElDateEngine` 月份标签可本地化。
- **S2 WPF**：`ElCommandPalette.Open()` 支持已挂可视树实例并回滚 / `Unloaded` 关闭；`ElContextMenu` 迁入 `Overlay/` 并加 Base 禁引 Overlay 守卫；补齐新控件组件令牌 / 动态资源 / XAML 注释块与内联 Path / 阴影清洗；`ElToolBar.Spacing` 生效、`ElListBox` 三档尺寸令牌、`ElWizard.CanGoNext` 与按钮文案联动；补模板 / 行为测试、防抖定时器卸载停止、轮询等待与图表渲染缓存；`ElCopyableText` 收窄异常；修复 `ElTour` 多窗口 / 二次打开宿主窗口解析。
- **S3 QtCpp**：补全 locale 键并加守卫；弹层 parent / deleteLater 所有权与 QPointer 回调；`ElSwitch` / 边缘定位 / 输入 / 表格与树滚动等行为修复；补充令牌与尺寸守卫；覆盖过滤修正为 118/118 真实控件并按行为覆盖单列；CMake `-Wall -Wextra` / 子项目默认开关 / 字体目录。
- **S4 ElQT（PySide6）**：`ElOverlay` parent 与 `ElOverlayManager` 强引用；Dialog / Drawer / MessageBox / Message / Notification / Loading 统一登记与 `close_all`；`el_property` 颜色 / 透明度改令牌并扩展守卫；`ElTableV2` / `ElTreeV2` / `ElSelectV2` 标注别名占位；补枚举 / 句柄 docstring、`_stacks` 清理、Progress 动画同步、Demo 错误输出；README 数据口径同步。
- **S5 工具 / Demo / WeChatDemo**：WeChatDemo 修复 ElIcon 内联样式、列表改默认模板（保留 `PART_Empty` 与虚拟化）、颜色集中到 `WeChat.xaml` 并动态引用、`AlertAsync` await、`SessionsView` 过滤绑定；新增 README / 基础测试 / `--screenshot`；WPF Demo `ClientPage` 补 `ElToolBar` / `ElStatusBar` / `ElSidePanel` 示例，12 个页面补 XAML 用法卡片并重跑 `ElPlus.ApiGen`；WinForms `ScreenshotRunner` 新增 `wf-35/36-client-*`；MCP 内部异常转 `-32603` / `isError` 并支持 `overview`；Scaffold `Enum.IsDefined` 校验、`parity-audit.ps1` UTF-8、DiaryDemo 临时文件清理与异常收窄。

### 测试与验证

- `dotnet build ElPlus.sln --no-incremental -warnaserror`（Debug / Release）：0 警告 0 错误。
- 测试：WPF `1074/1074`；WinForms `381/381` × 2（`net9.0-windows` / `net48`）；DiaryDemo `38/38`；MCP `13/13`；ElQT `119/119`；QtCpp ctest `3/3`（35 个测试函数）。
- 截图：WPF 130 张 / WinForms 36 张 / WeChatDemo 1 张（`artifacts/wechat-shots/wechat-light.png`）/ QtCpp 31 张；`python -X utf8 tools/contact_sheet.py` 动态生成 130 张总览。
- 生成物：`tools/elqt_export.py`（1402 组件令牌 / 193 语言键 / 293 图标）、`tools/elqt_coverage.py`、`tools/elqt_cpp_guard.py`、`tools/elqt_cpp_coverage.py`、`tools/ElPlus.ApiGen` 均与源码一致。

## [未发布] · ElPlus.QtCpp：Qt 6 C++ 原生组件库（118 真实控件全覆盖）（2026-12-30）

> 面向「桌面端全覆盖」新增原生 C++ Qt 6 实现 `src/ElPlus.QtCpp`：只依赖 Qt 官方模块（Core / Gui / Widgets / Svg）+ C++17，与 WPF / WinForms / Python ElQT 共享令牌、主题、图标与语言包；无破坏性变更。

### 新增

- **静态库 `ElPlusQt`（alias `ElPlus::Qt`）**：`src/ElPlus.QtCpp/include/ElPlus/*.h` 与 `src/ElPlus.QtCpp/src/{core,widgets}`，`QPainter` 原生自绘，`ElWidget` 统一提供令牌 / 颜色 / 字体 / 尺寸档位 / 主题联动 / 焦点环。
- **118 / 118 真实控件覆盖**：按基类判定 WPF 真实控件（另 10 个模型 / 静态服务类型单列），详见 `docs/COVERAGE-QTCPP.md`，涵盖基础、表单、日期时间、布局、数据展示、导航、浮层、反馈、图表与工业、文档 / 编辑器、AI 对话与卡片；`ElHeader` / `ElInput` / `ElSidePanel` 同样实现并纳入渲染测试。
- **主题与令牌**：复用共享 `tokens.json`（1402 个组件令牌、31 个基元、5 个阴影与 29 个 token_keys）/ `locales.json`（8 语言 × 193 键）/ `icons.json`（293 图标），通过 `qt_add_resources` 嵌入；`ElThemeSpec` 数据化主题、8 套内置主题、原子应用与失败回滚。
- **浮层系统**：`ElOverlayManager` 统一登记与关闭；`ElOverlay` 基于 `Qt::Popup` 无边框顶层，12 方位 + 翻转 + 视口收敛定位；Tooltip / Popover / Dropdown / Popconfirm / Dialog / Drawer / Message / Notification / MessageBox / Loading / Tour / CommandPalette 全部经此体系。
- **Demo 与截图**：13 页可交互 Demo（总览、基础、表单、布局、数据、导航、反馈、图表、文档、AI 对话、AI 卡片、主题、更多组件），`--screenshot` 生成 31 张离屏截图（13 页 × 深浅 + 3 张额外主题总览 + 2 张浮层展示）；offscreen 下自动设置系统字体目录，中文正常渲染。
- **测试与守卫**：QtTest 三套件共 35 个测试函数（QtTest 汇总含每套 init/cleanup 为 41 项：`test_core` 8/10、`test_widgets` 3/5 含 128 工厂浅深主题渲染、`test_behavior` 24/26）；`tools/elqt_cpp_guard.py` 检查颜色字面量 / 系统对话框绕过 / 调试残留 / 令牌键 / 颜色名 / locale 键 / 尺寸字面量；`tools/elqt_cpp_coverage.py` 生成并校验 118 控件覆盖与行为引用覆盖。
- **文档与 CI**：新增 `src/ElPlus.QtCpp/README.md`、`docs/COVERAGE-QTCPP.md`；`.github/workflows/ci.yml` 新增 Qt 6.8.3 MinGW C++ job（构建 / ctest / 守卫与覆盖校验 / 截图 artifact）。

### 修复（Qt C++ 实现期间）

- `ElWidget::enterEvent/leaveEvent/changeEvent` 改为调用 `QWidget` 基类，消除递归；删除 `ElInputs` / `ElDateTime` 中 `setProperty("el_value", ...)` 与 `Q_PROPERTY` setter 的相互递归。
- 修正多处令牌类型解析（`ElPopupArrowStrokeThickness` / `ElDividerBorderWidth` / `ElTimelineNodeBorderWidth` 等按 number，`ElPopconfirmMessageGap` / `ElProgressTextMargin` 等按 thickness）。
- `ElFormItem` 清除错误时校验状态回到 `Idle`；`ElCollapse` 手风琴模式 `setActiveNames` 只展开首个匹配项；`ElModelPicker::sizeHint` 计入两行文本与间距，修复第二行被裁切。
- `ElBattery` / `ElSignal` 在构造时固定为 `sizeHint()` 尺寸，避免在布局中被纵向拉伸。

### 已知取舍

- C++ 侧直接复用 `tools/elqt_export.py` 从 .NET / XAML 导出的共享数据，不重复维护外观数据。
- 目前验证环境为 Windows + Qt 6.8.3 MinGW；代码仅使用 Qt 跨平台 API，macOS / Linux 尚未纳入 CI。

## [未发布] · 景深视觉体系：分级阴影、表面高光与立体交互（WPF）（2026-12-30）

> 针对「组件生硬、像平铺、缺少立体感」升级 WPF 外观体系：在不引入颜色字面量、不破坏令牌与主题切换机制的前提下，为核心控件补充分级阴影、内沿高光、内阴影与按压回弹；无破坏性变更。

### 新增

- **`Primitives.xaml` 景深令牌**：新增 `ElShadowPressed`（按压回落）与 `ElHighlightOpacity`（0.18）/ `ElHighlightSubtleOpacity`（0.08）/ `ElInsetShadowOpacity`（0.06）；四级阴影 `ElShadowLighter/Light/Base/Dark` 的模糊、深度与透明度整体提升（8/14/24/40 模糊，1/2/6/12 深度，0.10/0.14/0.16/0.22 透明度）。
- **组件景深令牌（`ElComponentTokens.cs`）**：按钮 `ElButtonShadow` / `ElButtonShadowHover` / `ElButtonShadowActive`；输入框 `ElInputShadow` / `ElInputShadowFocus` / `ElInputInsetThickness`；分段器 `ElSegmentedBorderWidth` / `ElSegmentedItemShadow` / `ElSegmentedItemShadowSelected`；`ElCardShadow` / `ElCardShadowHover` 提升为 Base / Dark，`ElPopupShadow` / `ElMessageShadow` / `ElNotificationShadow` / `ElTableFixedShadow` / `ElBacktopShadow` 提升为 Base，`ElDialogShadow` 提升为 Dark。

### 变更

- **`ElButton`**：模板新增独立阴影层 `PART_Shadow` 与内沿高光 `PART_Highlight`；悬停切换 `ElButtonShadowHover` 抬升、按下切换 `ElButtonShadowActive` 回落；`Text=True` 与禁用态收起景深层；Round / Circle 同步阴影与高光圆角。
- **`ElInput`**：新增独立阴影层与顶部内阴影 `PART_Inset`（轻微下凹）；聚焦时阴影切换 `ElInputShadowFocus`；禁用时收起两层。
- **`ElCard`**：新增 `PART_Highlight` 内沿高光；头部改用 `ElBrushFillLighter` 浅底与分隔线形成层次；卡片阴影提升到 Base、悬停到 Dark。
- **`ElSegmented` / `ElSegmentedItem`**：容器新增 1px 边框与内边距形成凹槽；选中项新增浮起阴影与内沿高光，选中禁用时收起；保留选中 / 禁用 / 按下颜色触发逻辑。
- **浮层表面**：`ElDialog` / `ElDrawer` / `ElMessageBox` / `ElMessage` / `ElNotification` / `ElPopover` / `ElTooltip` 将投影从内容表面移到独立 `PART_Shadow` 底层 Border（正文不再进入 `Effect` 栅格化管线，文字保持清晰），并补 `PART_Highlight` 内沿高光；`ElPopover` / `ElTooltip` 的 Dark 效果同步切换阴影层底色。
- **九个表单触发器**：`ElSelect` / `ElInputNumber` / `ElDatePicker` / `ElTimePicker` / `ElTimeSelect` / `ElCascader` / `ElAutoComplete` / `ElColorPicker` / `ElTreeSelect` 的根边框统一增加独立阴影层 `PART_Shadow`、顶部内阴影 `PART_Inset` 与禁用收起，观感与 `ElInput` 对齐。
- **Demo 与日记示例**：`src/ElPlus.Demo/Styles/Demo.xaml` 的 `CardStyle` 改为带独立阴影层 / 表面层 / 内沿高光的 `ContentControl` 模板（207 处页面卡片由 `Border` 同步替换为 `ContentControl`）；`DemoButtonStyle` / `PrimaryButtonStyle` / `DemoTextBoxStyle` 同步景深与按压反馈；`ElPlus.DiaryDemo` 编辑区卡片升级为景深卡片。
- **规范文档**：`docs/STANDARDS.md` §11 增补「景深与表面层次」实现要求（投影使用独立底层 Border、正文不挂 `Effect`、透明度与阴影只引用令牌）。

### 测试

- 新增 `tests/ElPlus.Tests/DepthVisualTests.cs` 7 条：分级阴影单调性与组件别名解析、Button / Card / Input / Segmented 景深部件与禁用 / 文本收起、九个表单触发器共享景深层与禁用收起、浮层表面独立投影层。
- `ElSegmentedTests.Vertical_ShouldStackItems_AndApplyVerticalPadding` 的 Block 宽度差值区间适配容器 1px 边框。
- 同步 `src/ElPlus.Qt/elqt/data/tokens.json`（新增景深令牌与阴影数据）；`docs/COVERAGE.md` 不变。

### 验证

- `dotnet build ElPlus.sln`：0 警告 0 错误。
- `dotnet test tests/ElPlus.Tests/ElPlus.Tests.csproj`：1045/1045 通过（含 7 条 `DepthVisualTests` 与 `StandardsGuardTests`）。
- `dotnet test tests/ElPlus.DiaryDemo.Tests/ElPlus.DiaryDemo.Tests.csproj`：38/38 通过。
- `dotnet test tests/ElPlus.WinForms.Tests/ElPlus.WinForms.Tests.csproj`：`net9.0-windows` 372/372、`net48` 372/372 通过；`ElPlus.Mcp.Tests` 12/12 通过。
- `ElPlus.Demo.exe --screenshot artifacts/shots`：130 张全部重拍；`ElPlus.DiaryDemo.exe --screenshot artifacts/diary-shots`：7 张全部重拍；深浅主题人工目检通过。

## [未发布] · 本地日记应用 Demo（ElPlus.DiaryDemo）、富文本工具栏补齐与实地组件缺陷修复（2026-12-30）

> 用 ElPlus.Wpf 搭建 eDiary 风格本地日记应用（不含账号 / 云同步），在真实交互与截图验证中暴露并修复多处组件缺陷，并补齐富文本工具栏与图片附件持久化；无破坏性 API 变更。

### 新增

- **`src/ElPlus.DiaryDemo`（WinExe，net9.0-windows）**：eDiary 风格本地日记工具，界面与交互参照 eDiary 4.3.8 但数据用本地 JSON 保存（`%LocalAppData%\ElPlusDiaryDemo\diary.json`，临时文件 + 原子替换）；`ElWindow` 标题栏 + `ElDropdown` 菜单（文件 / 编辑 / 视图 / 帮助）、侧栏 `ElSearchBox`（150ms 防抖）、紧凑配置的 `ElCalendar`（日记标记点 / 选中 / 今天 / 日期跳转）、标签 `ElListBox`、年 / 月 / 日记 `ElTree`（含回收站、节点模板图标与高亮）、主区标题 `ElInput`、`ElRichText` 富文本编辑（工具栏、全选联动字数与光标行列）、`ElMarkdown` 分屏编辑 / 预览、`ElEmpty` 空态、`ElInputTag` 标签增删、`ElStatusBar` 状态（本地模式 / 保存状态 / 最近保存 / 字数 / 行 / 列）；支持新建富文本 / Markdown、800ms 防抖自动保存、删除 / 还原 / 彻底删除、按日期 / 标签 / 关键字过滤、明暗主题切换；富文本插入图片时自动复制到数据文件同级的 `attachments/<noteId>` 目录并在彻底删除时清理；每篇日记记录并自动恢复光标偏移与纵向滚动位置（`DiaryNote.CaretOffset` / `ScrollOffset`，富文本与 Markdown 均支持）；内置 7 篇示例日记（6 篇活跃 + 1 篇回收站）；`--screenshot <dir>` 输出 7 张离屏截图（主界面 / Markdown / 回收站 / 搜索 / 标签过滤，含深色）。
- **`ElRichText` 工具栏补齐**：新增字号减小 / 增大（`SetFontSize` 按字号令牌阶梯切换）、文字颜色下拉（默认文字 / 主色 / 成功 / 警告 / 危险 / 次要文字，走 `ElDropdown` 浮层）、插入链接（`ElMessageBox.PromptAsync`，选中文本作为链接文字）、插入本地图片（`OpenFileDialog`）；所有工具栏按钮与切换按钮补齐中文 `ToolTip`；点击工具栏按钮或完成颜色 / 链接 / 图片命令后焦点回到编辑器；只读时工具栏整体禁用。
- **`ElRichText` 剪贴板与远程图片**：新增 `InsertImageFromBitmap(BitmapSource)`（PNG 保存到 `AttachmentDirectory`，未设置时写入系统临时目录 `ElPlusImages`）；编辑器挂载 `DataObject.Pasting` 处理器，剪贴板仅含位图时自动拦截粘贴并插入，同时含文本时仍按文本粘贴；新增 `InsertImageFromUrlAsync(string)`（仅 http / https，15 秒超时、10 MB 上限，下载后保存为 PNG 再插入，失败返回 false 且不改文档）。
- **`ElRichText` 图片附件与持久化**：新增 `AttachmentDirectory` 与 `InsertImageFromFile(string)`——设置附件目录时先按唯一文件名复制图片再引用副本；新增 `SetTextColor(string?)`、`GetXaml` / `SetXaml` 对完整 FlowDocument XAML 的兼容、`GetRtf` / `SetRtf` 的 `{\*\elplusxaml <base64>}` 扩展组以保留 `InlineUIContainer` 图片；新增组件令牌 `ElRichTextImageMaxHeight`（默认 120）；本地图片路径插入改为 `UriKind.Absolute` 解析，修复相对路径图片无法加载的问题。新增 `[TemplatePart]` 常量 `PartFontSizeDecrease` / `PartFontSizeIncrease` / `PartColorDropdown` / `PartLink` / `PartImage`。
- **`tests/ElPlus.DiaryDemo.Tests`**：38 条 xUnit 测试（存储往返与损坏容错、附件目录安全拆分与删除、ViewModel 树 / 过滤 / 日期 / 回收站 / 标签 / 字数 / 保存、真实 `MainWindow` 装载与编辑 / 主题 / 回收站 / 空日期新建 / 搜索 / 标签绑定 / Markdown 编辑 / 标签输入 Enter 提交与去重 / 图片附件复制与笔记切换后持久化 / 富文本与 Markdown 光标与滚动位置记忆 / 格式互转往返与 HTML 导出转义 / 本地服务端远程图片下载保存）。
- **`ElPlus.DiaryDemo` 格式互转、远程图片与 HTML 导出**：新增 `DiaryFormatConverter`（富文本 FlowDocument ⇄ Markdown 互转：标题、段落、粗体 / 斜体 / 删除线 / 行内代码、链接、嵌套 / 任务列表、引用、代码块、表格与本地图片往返）与 `DiaryHtmlExporter`（带内联样式的独立 HTML 文档，转义文本与标题）；编辑菜单新增「转换当前日记格式（富文本 ⇄ Markdown）」与「插入远程图片（URL）」，文件菜单新增「导出当前日记为 HTML」。
- **截图**：`artifacts/diary-shots/01-main-light.png` ～ `07-tag-filter-light.png`。

### 变更

- **`ElMarkdown` 渲染调度与滚动体验**：`Source` 连续变更合并到 Dispatcher 后台（`Background` 优先级）统一重绘，避免每个按键都同步重建 `FlowDocument`；重建文档后保留预览纵向 / 横向滚动位置；Split 模式下源码 `TextBox` 与预览 `FlowDocumentScrollViewer` 按比例双向同步纵向滚动。
- **`ElMarkdown` 块级解析增强**：连续普通行合并为同一段落（中文行直接拼接、英文行以空格连接）；有序列表支持多位数字并从首个序号开始编号（如 `8.` / `10.`）；无序 / 有序 / 任务列表支持按缩进嵌套构建子列表；`####`～`######` 标题分别映射到 Base / Small / ExtraSmall 字号并保持半粗，不再退化为同一字号。
- **`ElRichText` 图片与附件持久化**：`GetXaml` 在文档含 `InlineUIContainer` 图片时保存完整 `FlowDocument` XAML，`SetXaml` 自动识别并还原；`GetRtf` 在含图片时于 RTF 末尾写入 `{\*\elplusxaml <base64>}` 扩展组，`SetRtf` 优先识别并还原完整文档，普通 RTF 仍走原有路径。
- **测试**：新增 `ElMarkdownEnhancementTests` 4 条（多行段落、多位有序列表与嵌套列表、4~6 级标题字号递减、分屏滚动同步与重建后滚动位置保持）；新增 `ElRichTextToolbarTests` 9 条（新部件与 tooltip、字号设置与增减按钮、文字颜色设置与下拉命令、只读忽略、附件复制与 RTF / XAML 图片往返、无附件目录直接引用原件、工具栏点击后焦点回到编辑器、位图保存与剪贴板粘贴拦截、远程图片下载保存）；新增 `DiaryFormatAndExportTests` 3 条（Markdown / 富文本块级与行内往返、图片往返、HTML 格式化与转义）与 `WindowTests` 3 条（格式互转、HTML 导出、远程图片写入附件）。

### 修复

- **`ElCalendar` 默认日期崩溃**：`Value` 设为 `default(DateTime)` 时 `ElDateEngine.BuildDateCells` 执行 `DateTime.MinValue.AddDays(-offset)` 抛 `ArgumentOutOfRangeException`；现在 `default` 或年份小于 2 的日期统一回落到 `ElClock.Today`，`ViewDate` 同步规范化；新增 `DefaultDateTimeValue_ShouldFallbackToTodayWithoutThrowing`。
- **`ElRichText` / `ElInputTag` / `ElMention` 占位文案不隐藏**：模板里绑定 `TemplatedParent` 的 `DataTrigger` 在输入后不刷新，改为 `<Trigger Property="Text" Value="">` 控制 `PART_Placeholder`；新增 `ElRichTextRegressionTests` 与 `PlaceholderRegressionTests`。
- **`ElRichText` 深色主题文字仍为黑色**：RTF / XAML 载入时 WPF 会写入默认黑色前景本地值；新增 `Theme/ElTextColorNormalizer.ClearDefaultBlack`（登记进 `StandardsGuardTests` 颜色算法白名单）只清掉显式黑色，保留蓝色等显式颜色；新增 `LoadedRtf_DefaultBlackText_ShouldFollowTheme_ButKeepExplicitColor`。
- **`ElMarkdown` 切换主题后表格边框等内联画刷不刷新**：`ElMarkdown` 在 `Loaded` / `Unloaded` 订阅 / 退订 `ElTheme.Changed`，主题变化时重新渲染；新增 `ElMarkdownThemeTests.TableBorder_ShouldFollowThemeChange`。
- **`ElRichText` 本地图片路径解析与图片序列化丢失**：`InsertImage` 对本地路径改用绝对 URI 并设置 `MaxHeight` 令牌；此前 `TextRange.Save(RTF/Xaml)` 会丢弃 `InlineUIContainer` 图片，现按上文持久化方案保留图片。
- **`ElRichText` / `ElMarkdown` 只读态可被工具栏改写**：`ElRichText` 的 H1/H2/H3/P、删除线、清除格式与 `InsertLink` / `InsertImage`，以及 `ElMarkdown` 的语法插入按钮此前会绕过 `IsReadOnly` 直接改文档；现在只读时工具栏禁用且对应命令忽略，载入 API（`SetRtf` / `SetXaml`）仍可用于只读展示；新增 `RichText_ReadOnly_ShouldDisableToolbarAndIgnoreFormattingCommands` 与 `Markdown_ReadOnly_ShouldDisableFormatToolsAndIgnoreSyntaxInsertion`。

### 已知取舍

- 不实现 eDiary 的单文件加密格式与云同步 / 会员 / 在线 AI；数据为未加密本地 JSON。
- 富文本以 RTF 字符串保存在 JSON 中（含图片时附带 FlowDocument XAML 扩展组），Markdown 为纯文本源码；图片支持本地文件、剪贴板位图与 http / https 远程下载（15 秒超时、10 MB 上限，统一转存 PNG 到附件目录）。
- 格式互转是轻量实现：复杂排版（如合并单元格、任意自定义字号层级）会按常用 Markdown 语法简化；远程图片与 Markdown 图片链接仅支持本地文件往返，不内置图片压缩。
- 界面为中文单语言，侧栏日历与树以桌面常用尺寸定制了组件令牌覆盖（写在 Demo 的 `DiaryTheme`，不改库默认值）。

### 验证

- `dotnet build ElPlus.sln`：0 警告 0 错误。
- `dotnet test tests/ElPlus.Tests/ElPlus.Tests.csproj`：1038/1038 通过（含 `StandardsGuardTests`、`ElMarkdownEnhancementTests` 与新增 `ElRichTextToolbarTests`）。
- `dotnet test tests/ElPlus.DiaryDemo.Tests/ElPlus.DiaryDemo.Tests.csproj`：38/38 通过。
- `dotnet test tests/ElPlus.WinForms.Tests/ElPlus.WinForms.Tests.csproj`：`net9.0-windows` 372/372、`net48` 372/372 通过；`ElPlus.Mcp.Tests` 12/12 通过。
- `dotnet build ElPlus.sln -c Release` 与 `tools/ElPlus.ApiGen`：0 警告 0 错误，`ElApiCatalog.g.cs` 已同步（WPF 112 / WinForms 103 个控件目录项）。
- `ElPlus.Demo.exe --screenshot artifacts/shots`：130 张重拍检查，`113-modern-editors-light.png` / `114-modern-editors-dark.png` 基线更新为带新工具栏与 Markdown 解析效果；`ElPlus.DiaryDemo.exe --screenshot artifacts/diary-shots`：7 张截图重拍完成，深浅主题人工目检通过。

## [v1.4.0] · ElPlus MCP Server（给编码 Agent 调用）（2026-12-30）

> 新增独立工具工程 `tools/ElPlus.Mcp`（net9.0，stdio JSON-RPC 2.0 / Model Context Protocol）与 `tests/ElPlus.Mcp.Tests`；不修改三个运行时库，零第三方运行时依赖（仅 .NET 9 与 `System.Text.Json`，引用 `ElPlus.Core` 复用令牌 / 主题数据）。

### 新增

- **MCP Server（`tools/ElPlus.Mcp`）**：支持 `initialize` / `ping` / `notifications/initialized` / `tools/list` / `tools/call` / `resources/list` / `resources/read` / `prompts/list`；协议版本兼容 `2024-11-05` / `2025-03-26` / `2025-06-18`（未知回落 `2024-11-05`）；stdout 只输出单行 JSON-RPC，恰好换行分隔，诊断走 stderr；`--stdio`、`--root`、`--version`、`--list-tools`、`--help`。
- **9 个只读工具**：`search_components`（关键词 + framework + limit 搜索双端控件目录）、`get_component`（完整成员与 Demo 页，支持省略 `El` 前缀）、`get_demo_page`（按导航 key 解析 MainWindow / MainForm 并读取 Demo 源码）、`list_themes`（8 套内置主题语义色与标量覆盖）、`list_tokens`（core / color / component 令牌，含 Light / Dark 十六进制与 `ElBrush*` / `ElColor*` 键）、`search_docs`、`read_doc`（白名单文档与 `maxChars` 截断）、`list_screenshots`、`get_screenshot`（MCP `image` base64 PNG 内容）。
- **资源**：`elplus://catalog/wpf`、`elplus://catalog/winforms`、`elplus://themes`、`elplus://tokens`、`elplus://docs/<file>.md`、`elplus://repo/<README|AGENTS|CHANGELOG>.md`。
- **数据同源**：WPF / WinForms 控件目录直接链接编译 `ElApiCatalog.g.cs` / `ElWinApiCatalog.g.cs`（ApiGen 生成物），CI 的 API 目录新鲜度检查同时保护 MCP 数据；未检测到仓库根目录时目录 / 主题 / 核心令牌工具仍可用，源码 / 文档 / 截图工具返回明确 `isError`。
- **安全边界**：全部工具只读；`read_doc` 仅允许 README / AGENTS / CHANGELOG 与 `docs/*.md`，Demo 与截图限制在仓库 `src/` / `artifacts/` 白名单目录，拒绝绝对路径与 `.` / `..` 路径段。
- **文档 / CI**：新增 `docs/MCP.md`（完整操作手册：前置条件、启动参数与退出码、ZCode / Claude Desktop / Claude Code / Cursor / VS Code / Codex 客户端配置、publish 分发、9 个工具 / 资源参考、错误码、排障、安全约束）与 `docs/MCP-INTEGRATION.md`（集成方案：架构与数据流、客户端接入矩阵、分发形态、分阶段落地路线、Agent 使用闭环、验收清单与风险对策）；README 与 AGENTS 文档入口同步；`ci.yml` 与 `release.yml` 追加 MCP 测试步骤；`ElPlus.sln` 纳入 `ElPlus.Mcp` 与 `ElPlus.Mcp.Tests`。

### 已知取舍

- MCP 工具工程当前为仓库内工具（`IsPackable=false`），未打包为 `dotnet tool`；客户端配置直接指向构建产物 `ElPlus.Mcp.dll` 或 `dotnet run --project tools/ElPlus.Mcp`。
- 协议实现手写 JSON-RPC / Schema，未引入官方 MCP C# SDK，以保持零第三方依赖与离线可用；仅实现只读工具 / 资源场景所需的方法，`resources/subscribe` 与 `prompts/list` 返回空能力。
- 依赖仓库源码 / 文档 / 截图的工具需要 `--root` 或 `ELPLUS_REPO_ROOT`（或从仓库内启动自动查找 `ElPlus.sln`）；脱离仓库时仅嵌入的 API 目录、主题与核心 / 语义令牌可用。

### 验证

- `dotnet build ElPlus.sln --no-incremental -warnaserror`：0 警告 0 错误（Debug）；`dotnet build ElPlus.sln -c Release --no-incremental -warnaserror`：0 警告 0 错误。
- `dotnet test tests/ElPlus.Mcp.Tests/ElPlus.Mcp.Tests.csproj`：12/12 通过（含真实启动 `ElPlus.Mcp.dll --stdio` 集成测试）。
- 回归：`tests/ElPlus.Tests` 1017/1017 通过（含 `StandardsGuardTests` 25 条）；`tests/ElPlus.WinForms.Tests` `net9.0-windows` 372/372、`net48` 372/372 通过。
- ApiGen 新鲜度：`tools/ElPlus.ApiGen` 重跑后 `ElApiCatalog.g.cs` / `ElWinApiCatalog.g.cs` 无 diff（WPF 112 / WinForms 103 个控件目录项）。

## [v1.3.0] · AI 场景组件 M4：ElApprovalCard / ElTerminalView / ElAgentTree / ElMarkdown 流式增强（2026-12-30）

> 对应 `docs/AI-UI-PLAN.md` M4（Human-in-the-loop 执行闭环）；WPF 与 WinForms 两端同步交付，无第三方运行时依赖；公共 API 均为新增并登记 `PublicAPI.Unshipped.txt`，无破坏性变更。

### 新增

- **AI 模型**：`ElApprovalRiskLevel`（Low / Medium / High）、`ElApprovalDecision`（Pending / Approved / ApprovedAlways / Rejected）、`ElApprovalDecidedEventArgs`（构造校验定义值，未知值抛 `ArgumentOutOfRangeException`）、`ElTerminalLineKind`（Output / Command / Error / Info / Success）、`ElTerminalLine`（Text null 归空串、Kind、INPC）、`ElAgentNode`（Title / Detail / Status 复用 `ElAgentStepStatus` / DurationText / IsExpanded / Children / 只读 HasChildren，INPC，Children 变化通知 HasChildren）、`ElMarkdownCodeEventArgs(Code, Language)`（Code 为 null 抛 `ArgumentNullException`，Language trim 且空白转 null）。
- **`ElApprovalCard`（WPF + WinForms）**：人工审批卡片；Title（默认「操作确认」）、ToolName / Description / Arguments（可选字段仅空白转 null 并折叠）、RiskLevel（默认 Medium）、Decision（默认 Pending）、ApproveText（默认「允许本次」）/ AlwaysText（默认「始终允许」）/ RejectText（默认「拒绝」）、AllowAlways（默认 true，false 时隐藏始终允许）、只读 IsPending；`Approve()` / `ApproveAlways()` / `Reject()` 仅 Pending 时生效并触发 `Decided`，重复调用返回 false 不重复触发；风险三档徽标（低 SuccessLight9 / Success、中 WarningLight9 / Warning、高 DangerLight9 / Danger）与决策结果条（允许成功 / 拒绝危险）；WPF 新增 `ElApprovalCard.xaml`（模板部件 `PART_Border` / `PART_ApproveButton` / `PART_AlwaysButton` / `PART_RejectButton`）；WinForms 自绘并暴露 internal 视觉映射与按钮命中钩子供真实鼠标测试。
- **`ElTerminalView`（WPF + WinForms）**：终端输出视图；Title（默认「终端」）、IsRunning、ExitCode、AutoScroll（默认 true）；只读 StatusText（就绪 / 运行中 / 已完成 · 退出码 0 / 失败 · 退出码 N）、IsSuccess / IsError；Lines；`AppendLine` / `AppendChunk`（同类型末行合并、空忽略）/ `Clear`（保持运行与退出码状态）；行类型着色（Output 常规 / Command 主色 / Error 危险 / Info 次要 / Success 成功）；WPF 等宽输出区 + 空态「暂无输出」+ 自动滚动（模板部件 `PART_Border` / `PART_Scroll` / `PART_Items`）；WinForms 自绘 + 滚轮 / 键盘滚动（internal `ScrollOffsetLines` / `MaxScrollLines`）。
- **`ElAgentTree`（WPF + WinForms）**：多 Agent 协作树；Title（默认「Agent 协作树」）、Summary（空白折叠）、EmptyText（默认「暂无 Agent 节点」）、Items（`ElAgentNode`）；层级缩进 / 展开收起由 IsExpanded 双向驱动；五态状态点与文案（待执行 TextPlaceholder、执行中 Primary、已完成 Success、失败 Danger、已跳过 Info）；WPF 新增 `ElAgentTree.xaml`（TreeView + 局部 `ElAgentTreeItemStyle`，模板部件 `PART_Border` / `PART_Tree`）；WinForms 扁平化可见节点 + 真实鼠标点击与键盘 Up / Down / Left / Right / Space / Enter（internal `ActiveRowIndex` / `VisibleRowCount` / `GetRowBounds` / `GetVisibleNode`）。
- **`ElMarkdown` 流式增强（WPF + WinForms）**：新增 `IsStreaming`（默认 false，流式时预览末尾显示光标「▍」，WPF 隐藏格式插入工具）、`AppendChunk(chunk)`（空忽略，流式自动滚到底部）、`Clear()`、事件 `CodeCopied`；围栏代码块增加语言标签与复制入口（WPF 代码块顶部「语言 + 复制」Hyperlink；WinForms 点击预览代码块复制并触发事件，复制失败不触发）。
- **组件令牌 / 样式**：`ElComponentTokens.cs` 追加 ApprovalCard / TerminalView / AgentTree 三组组件令牌；WPF 新增 3 个样式字典并注册 `Foundation.xaml`；WinForms 新增 3 个原生自绘控件并登记 `PublicAPI.Unshipped.txt`。
- **Demo**：WPF 新增 `AiM4Page`（导航「AI · 审批 / 终端 / 协作树」）与截图基线 `129-ai-m4-light.png` / `130-ai-m4-dark.png`（共 130 张）；WinForms 新增 `AiM4Page`（导航「AI · 审批 / 终端 / 树」，侧栏导航改为 Small 按钮 + 6px 间距使 18 个导航按钮全部可见）与 `wf-33-ai-m4-light.png` / `wf-34-ai-m4-dark.png`（共 34 张，旧 32 张随侧栏紧凑布局整批重拍）；ApiGen 目录刷新为 WPF 112 / WinForms 103 个控件目录项。
- **文档与测试**：`docs/AI-UI-PLAN.md` 更新 M4 状态与交付记录；WPF `ElAiM4ControlsTests` 6 条、WinForms `ElAiM4ControlsTests` 5 条（net9.0-windows / net48 双目标）；README 控件计数更新为 WPF 128 个公开控件类 / 123 个源文件、WinForms 115 个控件源文件 / 119 个源文件；`AGENTS.md` contact_sheet 基线数更新为 130。

### 已知取舍

- 协议无关：`ElApprovalCard` / `ElTerminalView` / `ElAgentTree` / `ElMarkdown` 只维护模型与抛事件，不执行命令、不调用 LLM、不自动打开链接或保存文件。
- WPF `ElTerminalView` / `ElAgentTree` 空态绑定 `PART_Items.HasItems` / `PART_Tree.HasItems`，确保 `Clear()` 从有内容回到空时占位提示能恢复显示（绑定 `Lines.Count` / `Items.Count` 在清空后不会恢复）。
- `ElApprovalCard` 的 `ToolName` / `Description` / `Arguments` 仅做空白→null 折叠，不 trim 原文；按钮文案空白回落到默认文本。
- WinForms Demo 侧栏在新增第 18 个导航按钮后原 632px 导航区放不下最后两项（ai3 / ai4 不可见）；本轮改为 `ControlSize = ElSize.Small`（高 28）与 6px 间距使 18 个按钮全部可见，因此整批重拍 34 张 WinForms 截图基线。

### 验证

- `dotnet build ElPlus.sln --no-incremental -warnaserror`：0 警告 0 错误（Debug）；`dotnet build ElPlus.sln -c Release -warnaserror`：0 警告 0 错误。
- `dotnet test tests/ElPlus.Tests/ElPlus.Tests.csproj`：1017/1017 通过。
- `dotnet test tests/ElPlus.WinForms.Tests/ElPlus.WinForms.Tests.csproj`：`net9.0-windows` 372/372、`net48` 372/372 通过。
- 视觉基线：WPF 旧图 128/128 通过（阈值 2.00%，容差 24）+ 2 张新 M4 基线；WinForms 因侧栏紧凑布局整批重拍 34 张基线（wf-01–wf-34），重拍后 `tools/visual_diff.py` 34/34 通过（阈值 7.00%，容差 24）；两端 `--screenshot` 退出码 0，深浅主题新图人工目检通过。

## [v1.2.0] · 客户端提效组件、WPF 图表与工业小件（2026-12-29）

> 对应 `docs/CLIENT-COMPONENT-GAP-SDD.md`；除媒体播放器（明确排除，建议独立扩展包）外，客户端缺口全部补齐（WPF + WinForms 双端）；公共 API 均为新增并登记 `PublicAPI.Unshipped.txt`，无破坏性变更。

### 新增

- **客户端提效组件（WPF 11 项 / WinForms 对齐 10 项）**：`ElContextMenu`（WPF 附加属性 + `OverlayManager` 鼠标定位 + `ElContextMenuClickArgs`）、`ElListBox`、`ElPathPicker`（OpenFile / SaveFile / Folder）、`ElToolBar`、`ElStatusBar`、`ElSidePanel`、`ElSearchBox`、`ElCommandPalette`、`ElNotificationCenter`、`ElWizard`、`ElImageCropper`；同步 8 套语言包新增命令面板分组 / 最近 / 空态文案。
- **`ElCommandPalette` 增强（WPF + WinForms）**：`HotKey`（默认 `Ctrl+K`）/ `HotKeyEnabled` / `RecentLimit` / `RecentItems` / `ClearRecent()` 与 `ElCommandPaletteItem.Group`；分组头 + 最近使用置顶 + 空态 + 搜索框键盘导航；WinForms owner-draw 分组与 Form 级全局快捷键。
- **`ElImageCropper` 增强（WPF + WinForms）**：`AspectRatio` 比例锁定与归一、`Zoom`（1–8，Ctrl+滚轮）、选区移动、8 向手柄缩放、放大后平移、遮罩 / 手柄视觉。
- **WPF 图表**：`ElChart`（柱 / 折线 / 面积 / 散点混排、堆叠、图例、悬停提示）、`ElPieChart`（实心饼 / 环形 / 百分比 / 悬停偏移）、`ElRadarChart`（多系列多边形）；`ElChartPaint` 共用绘制辅助与 `ElChartPalette` 主题派生色板。
- **WPF 工业小件**：`ElBattery`（阈值 / 充电闪电）、`ElSignal`（五档信号条）、`ElLedLabel`（LED + 文本 + 光晕）、`ElGauge`（半圆仪表盘 / 告警色）。
- **Demo / 文档 / 截图**：WPF 新增 `ChartPage`、`ClientPage` 与 `src/ElPlus.WeChatDemo` 微信风格示例；截图基线新增 `123-client-light/dark`、`125-chart-light/dark`、`127-chart-industrial-light/dark`（共 128 张）；WinForms Demo 新增客户端展示页；新增 `docs/CLIENT-COMPONENT-GAP-SDD.md`。
- **测试**：WPF 新增 `ElChartTests` / `ElIndustrialTests` / `ElCommandPaletteTests` / `ElImageCropperTests` 等客户端组件测试；WinForms 新增 `ElClientEnhancementTests`（双 TFM）与 `ElCommandPalette` / `ElImageCropper` 增强用例。

### 已知取舍

- 媒体播放器未纳入核心库（依赖解码 / 播放内核，与“零第三方运行时依赖”冲突），建议单独扩展包 `ElPlus.Media`。
- 工业小件为 WPF 自绘补齐（WinForms 原本已有同名自绘实现），尺寸 / 圆角 / 颜色全部走组件令牌。

### 验证

- `dotnet build ElPlus.sln -c Debug`：0 警告 0 错误。
- `dotnet test tests/ElPlus.Tests/ElPlus.Tests.csproj`：1011/1011 通过。
- `dotnet test tests/ElPlus.WinForms.Tests/ElPlus.WinForms.Tests.csproj`：`net9.0-windows` 367/367、`net48` 367/367 通过。
- 视觉基线：WPF 128 张（含本轮新增 123–128）通过人工目检；WinForms 32 张未受本轮改动影响。

## [v1.1.0] · AI 场景组件 M3：ElArtifactCard / ElAgentPlan / ElContextMeter / ElModelPicker / ElSuggestionChips / ElInlineAiToolbar（2026-12-28）

> 对应 `docs/AI-UI-PLAN.md` M3；WPF 与 WinForms 两端同步交付，无第三方运行时依赖；公共 API 均为新增并登记 `PublicAPI.Unshipped.txt`，无破坏性变更。

### 新增

- **AI 模型**：`ElArtifactKind`（File / Chart / Code）、`ElAgentStepStatus`（Pending / Running / Success / Error / Skipped）、`ElAgentStep`（Title / Detail / Status / DurationText / DependsOn / 只读 IsRetryEnabled，实现 `INotifyPropertyChanged`，Status 变化同步通知 `IsRetryEnabled`）、`ElModelOption`（Name 非空白校验 / Provider / Detail，trim 且空白转 null）、`ElSuggestionItem`（Text 非空白校验 / Hint）、`ElInlineAction`（Id / Text 非空白校验）、`ElContextMeterState`（Normal / Warning / Danger），事件参数 `ElAgentStepEventArgs` / `ElSuggestionEventArgs` / `ElInlineActionEventArgs`（`null` 抛 `ArgumentNullException`）。
- **`ElArtifactCard`（WPF + WinForms）**：生成产物卡片（文件 / 图表 / 代码三类徽标与语义色），Title（默认「未命名产物」）/ Subtitle / Preview / SizeText / DownloadText（默认「下载」）；空 Subtitle / Preview / SizeText 自动折叠；点击导出按钮触发 `DownloadRequested`（只抛事件，不自行打开或保存文件）。WPF 新增 `ElArtifactCard.xaml`（局部样式 `ElArtifactDownloadButton`，模板部件 `PART_Border` / `PART_ActionButton`）；WinForms 自绘支持鼠标 / Enter / Space 与自动高度。
- **`ElAgentPlan`（WPF + WinForms）**：Agent 任务计划（Title / Summary / Items）；步骤状态五态文案与语义色映射（待执行 / 执行中 / 已完成 / 失败 / 已跳过）；Detail / DependsOn / DurationText / Summary 空值自动折叠；`Retry(step)` 仅在 Error / Skipped 时置为 Running 并触发 `StepRetryRequested`（外部步骤 / 不可重试返回 `false`，`null` 抛 `ArgumentNullException`）；模板 / 自绘重试按钮仅对可重试步骤启用。WPF 新增 `ElAgentPlan.xaml`（局部样式 `ElAgentPlanRetryButton`，模板部件 `PART_Border` / `PART_Items`）；WinForms 自绘支持点击 / 键盘重试并随内容调整高度。
- **`ElContextMeter`（WPF + WinForms）**：上下文用量计（Title / Used / Limit / WarningThreshold 默认 `0.75` / DangerThreshold 默认 `0.9`）；只读 `Ratio` / `State` / `DisplayText` / `PercentText`（百分比按 AwayFromZero 取整后加 `%`，`Limit = 0` 时显示 `--`）；状态到进度条与百分比语义色映射（主色 / Warning / Danger）；WPF 负值由 `ValidateValueCallback` 抛 `ArgumentException`，WinForms setter 将负值 clamp 为 0；WPF 模板 `PART_Progress.Value` 绑定只读 `Ratio` 显式声明 `Mode=OneWay`（`ProgressBar.Value` 元数据默认 TwoWay），新增 `ElContextMeter.xaml`（局部样式 `ElContextMeterBar`，模板部件 `PART_Border` / `PART_Progress`）。
- **`ElModelPicker`（WPF + WinForms）**：模型选择器；`Models` / `SelectedModel` / `Title` / `Placeholder`（默认「选择模型」）/ `IsOpen`（默认 `false`，双向绑定）/ 只读 `HasSelection` / `DisplayText` / `DisplayDetail`（`Provider · Detail` 组合）；`Open()` / `Close()` / `Toggle()` 与 `SelectionChanged`；`SelectedModel` 必须属于 `Models`（否则 `ArgumentException`），集合移除选中项或清空时同步清空选中并触发事件；空集合 / 卸载 / 禁用时忽略或关闭浮层。WPF 浮层经 `OverlayManager.Show(..., MatchTargetWidth = true)`，列表键盘 Down / Up / Enter / Space / Escape 选择与关闭，局部样式 `ElModelPickerItemTemplate` / `ElModelPickerListItem` / `ElModelPickerList` / `ElModelPickerPopupSurface` / `ElModelPickerToggleButton`（模板部件 `PART_Border` / `PART_Toggle`）；WinForms 浮层经 `ElWinOverlayManager.ShowDropdown` + 新增辅助面板 `ModelDropdownList`（悬停 / 键盘 Up / Down / Enter / Space / Escape / Home / End / 滚轮滚动，真实点击提交后关闭并还原焦点）。
- **`ElSuggestionChips`（WPF + WinForms）**：快捷建议指令（Header 默认「试试这样问」 / Items / `ItemClicked`）；Chip 显示文案，Hint 非空时作为 ToolTip / 说明；Header 空值折叠；WPF 模板 `PART_Items` 换行排布（局部样式 `ElSuggestionChipButton`，模板部件 `PART_Border` / `PART_Items`）；WinForms 按可用宽度自动换行并随增删项调整高度，支持鼠标点击与键盘 Left / Right / Enter / Space，禁用态不触发事件。
- **`ElInlineAiToolbar`（WPF + WinForms）**：文本选区上的内联 AI 操作条（Label 默认 `"AI"` / Actions / `ActionInvoked`）；Label 空值折叠徽标；WPF 模板 `PART_Actions`（局部样式 `ElInlineAiToolbarActionButton`，模板部件 `PART_Border` / `PART_Actions`）；WinForms 自绘操作按钮支持鼠标点击与键盘 Left / Right / Enter / Space，禁用态不触发事件。
- **组件令牌 / 样式**：`ElComponentTokens.cs` 追加 ArtifactCard / AgentPlan / ContextMeter / ModelPicker / SuggestionChips / InlineAiToolbar 六组组件令牌；WPF 新增 6 个样式字典并注册 `Foundation.xaml`；WinForms 新增 6 个原生自绘控件、`ModelDropdownList` 辅助面板并登记 `PublicAPI.Unshipped.txt`。
- **Demo**：WPF 新增 `AiM3Page`（导航「AI · 产物 / 计划 / 用量」）与截图基线 `121-ai-m3-light.png` / `122-ai-m3-dark.png`（共 122 张）；WinForms 新增 `AiM3Page`（同名导航，侧栏扩充为 16 个导航按钮并下移主题状态 / 切换按钮）与 `wf-31-ai-m3-light.png` / `wf-32-ai-m3-dark.png`（共 32 张，旧 30 张随侧栏布局整批重拍）；ApiGen 目录刷新为 WPF 92 / WinForms 90 个控件目录项。
- **文档与测试**：`docs/AI-UI-PLAN.md` 更新 M3 状态与交付记录；WPF `ElAiM3ControlsTests` 7 条、WinForms `ElAiM3ControlsTests` 7 条（net9.0-windows / net48 双目标）；README 控件计数更新为 WPF 102 个公开控件类 / 106 个源文件、WinForms 103 个控件源文件 / 107 个源文件。

### 已知取舍

- `ElContextMeter` 负值处理双端有意不同：WPF 依赖属性校验抛 `ArgumentException`（失败即显式报错），WinForms 设值 clamp 为 0（与 WinForms 既有数值属性习惯一致）；正常非负输入两端行为完全一致。
- WPF `ElModelPicker` 的列表模板 / 列表项 / 浮层表面 / 切换按钮样式均定义在 `ElModelPicker.xaml` 局部 `x:Key`，避免合并字典 `StaticResource` 引用父 `Foundation.xaml` 的样式键；WinForms `DropdownForm` 自带 1px 边框内边距，列表宽度为控件宽度减 2。
- `ElArtifactCard` / `ElSuggestionChips` / `ElInlineAiToolbar` 只抛出事件（`DownloadRequested` / `ItemClicked` / `ActionInvoked`），不自行打开文件、浏览器或执行 AI 操作（外部动作不落到库里）。
- WinForms `ElModelPicker` 浮层由 `ElWinOverlayManager.ShowDropdown` 托管，`ModelDropdownList` 作为内部辅助面板不进入公共控件 API；列表项高按当前字体测量并随 DPI / 主题字体变化。

### 验证

- `dotnet build ElPlus.sln -warnaserror`：0 警告 0 错误。
- `dotnet test tests/ElPlus.Tests/ElPlus.Tests.csproj`：979/979 通过。
- `dotnet test tests/ElPlus.WinForms.Tests/ElPlus.WinForms.Tests.csproj`：`net9.0-windows` 356/356、`net48` 356/356 通过。
- 视觉基线：WPF 旧图 120/120 通过（阈值 2.00%，容差 24）+ 2 张新 M3 基线；WinForms 旧 30 张中 28 张通过、2 张因侧栏新增第 16 个导航按钮略超 7% 阈值（最大 7.895%），已用新布局整批重拍 32 张基线；两端 `--screenshot` 退出码 0；重拍复验 `tools/visual_diff.py`：WPF 122/122 通过、WinForms 32/32 通过（退出码 0）。

## [v1.1.0] · AI 场景组件 M2：ElChatStream / ElToolCallCard / ElDiffView / ElCitationList（2026-12-28）

> 对应 `docs/AI-UI-PLAN.md` M2；WPF 与 WinForms 两端同步交付，无第三方运行时依赖；公共 API 均为新增并登记 `PublicAPI.Unshipped.txt`，无破坏性变更。

### 新增

- **AI 模型**：`ElChatStreamMessage`（Text / Author / IsUser / IsStreaming / IsError / ErrorText / DisplayText 流式光标，INPC）、`ElToolCallStatus` / `ElToolCall`（Name / Summary / Arguments / Result / Status / DurationText / IsExpanded，INPC）、`ElDiffLineKind` / `ElDiffDecision` / `ElDiffLine` / `ElDiffBlock`（Title / Lines / Decision / AddedCount / RemovedCount / Summary，INPC）、`ElCitationItem`（Index ≥ 1 / Title 非空白 / Domain / Snippet / Url，trim 与空白折叠）、事件参数 `ElChatRetryEventArgs` / `ElDiffDecisionEventArgs` / `ElCitationEventArgs`。
- **`ElChatStream`（WPF + WinForms）**：流式消息列表与气泡（用户靠右主色 / 助手靠左中性色）；`ElChatStreamMessage.DisplayText` 在 `IsStreaming` 时追加光标“▍”；失败消息展示错误说明与重试按钮，点击触发 `RetryRequested`；`AutoFollow`（默认 true）下新消息与属性变化自动滚动到底部，`ScrollToEnd()` 手动滚动；WinForms 支持滚轮 / PageUp / PageDown / Home / End / 方向键滚动。WPF 新增 `ElChatStream.xaml` 局部重试按钮样式并注册 `Foundation.xaml`。
- **`ElToolCallCard`（WPF + WinForms）**：工具调用卡片列表；WPF 头部 ToggleButton 双向绑定 `ElToolCall.IsExpanded`，WinForms 点击头部切换并自动调整高度；入参 / 结果按空值自动折叠；状态（待调用 / 调用中 / 成功 / 失败）到标签与语义色映射（WPF 模板触发器 / WinForms 自绘）；展示耗时。
- **`ElDiffView`（WPF + WinForms）**：差异块列表（标题、`+新增 -删除` 统计、待审核 / 已接受 / 已拒绝状态）；上下文 / 新增 / 删除行前缀与语义背景色（`SuccessLight9` / `DangerLight9`）；每块接受 / 拒绝按钮与 `Accept` / `Reject` 方法共用决定逻辑，变更触发 `DecisionChanged`；已接受块禁用接受按钮、已拒绝块禁用拒绝按钮。
- **`ElCitationList`（WPF + WinForms）**：引用来源条目（编号徽标、标题 / 域名、摘要、↗ 指示，空域名 / 摘要自动折叠）；点击条目触发 `ItemClicked`（不自行打开 URL）；WinForms 支持鼠标点击、键盘 Up / Down / Enter / Space 激活与自动高度。
- **组件令牌 / 样式**：`ElComponentTokens.cs` 追加 ChatStream / ToolCallCard / DiffView / CitationList 四组组件令牌；WPF 新增 `Themes/Controls/ElChatStream.xaml`、`ElToolCallCard.xaml`、`ElDiffView.xaml`、`ElCitationList.xaml` 并注册 `Foundation.xaml`；WinForms 新增 4 个原生自绘控件并登记 `PublicAPI.Unshipped.txt`。
- **Demo**：WPF 新增 `AiM2Page`（导航「AI · 对话 / 工具 / 差异」）与截图基线 `119-ai-m2-light.png` / `120-ai-m2-dark.png`（共 120 张）；WinForms 新增 `AiM2Page`（同名导航，侧栏调整为 15 个导航按钮）与 `wf-29-ai-m2-light.png` / `wf-30-ai-m2-dark.png`（共 30 张）；ApiGen 目录刷新为 WPF 86 / WinForms 84 个控件目录项。
- **文档与测试**：`docs/AI-UI-PLAN.md` 更新 M2 状态与交付记录；WPF `ElAiM2ControlsTests` 6 条、WinForms `ElAiM2ControlsTests` 5 条（net9.0-windows / net48 双目标）；README 控件计数更新为 WPF 96 个公开控件类 / 100 个源文件、WinForms 97 个控件源文件 / 100 个源文件。

### 已知取舍

- WinForms `ElChatStream` 与 `ElCitationList` 采用自绘 + 固定高度 / 自动高度策略：`ElCitationList` 默认高度随内容增长（纵向滚动仅在外部限制高度时生效）；`ElChatStream` 需宿主指定高度（默认 520×320），与现有自绘列表一致。
- WPF 四个新样式字典的局部按钮样式（`ElChatStreamRetryButton`、`ElDiffAcceptButton`、`ElDiffRejectButton`、`ElCitationItemButton`）均定义在各自字典内，避免合并字典 `StaticResource` 引用父 `Foundation.xaml` 的样式键。
- `ElCitationList` 只抛出 `ItemClicked`，不打开浏览器 / 文件（外部打开不落到库里）；由消费方按 `ElCitationItem.Url` 决定打开方式。

### 验证

- `dotnet build ElPlus.sln -warnaserror`：0 警告 0 错误。
- `dotnet test tests/ElPlus.Tests/ElPlus.Tests.csproj --no-build`：972/972 通过。
- `dotnet test tests/ElPlus.WinForms.Tests/ElPlus.WinForms.Tests.csproj --no-build`：`net9.0-windows` 349/349、`net48` 349/349 通过。
- 视觉基线：WPF 旧图 118/118 通过（阈值 2%，容差 24）+ 2 张新 AI 基线；WinForms 旧图 28/28 通过（阈值 7%，容差 24）+ 2 张新 AI 基线；两端 `--screenshot` 退出码 0。

## [v1.1.0] · AI 场景组件 M1：ElPromptComposer / ElReasoningTrace（2026-12-28）

> 对应 `docs/AI-UI-PLAN.md` M1；WPF 与 WinForms 两端同步交付，无第三方运行时依赖；公共 API 均为新增并登记 `PublicAPI.Unshipped.txt`，无破坏性变更。

### 新增

- **AI 模型**：`ElPromptAttachment`（附件名称 / 说明）、`ElReasoningStepStatus`（Pending / Running / Success / Error / Skipped）、`ElReasoningStep`（Title / Detail / Status / DurationText，实现 `INotifyPropertyChanged`）。
- **`ElPromptComposer`（WPF + WinForms）**：多行提示词输入（WPF 模板 `TextBox` / WinForms 内部原生多行 `TextBox`）、占位文案、附件 chip（可点击 `×` 移除）、`ModelName` / `StatusText` 状态区、Enter 提交 / Shift+Enter 换行并保护 IME 组合输入、`IsStreaming` 时动作按钮切换为停止并触发 `StopRequested`；只读 `CanSubmit` / `IsActionEnabled` / `ActionText`。WPF 新增组件令牌组与 `ElPromptComposer.xaml`（注册到 `Foundation.xaml`）；WinForms 使用 `ElTrackedFont` 管理编辑器字体并自绘圆角外框 / 附件 / 底部动作区。
- **`ElReasoningTrace`（WPF + WinForms）**：默认折叠的可展开头部（标题 / 摘要 / 运行中指示）+ 步骤列表；步骤状态到语义标签与颜色的映射（WPF XAML `DataTrigger` / WinForms 自绘）并支持模型属性变化实时刷新；`IsExpanded` 双向绑定 + `ExpandedChanged`；WinForms 随展开与内容丰富自动调整高度并支持鼠标 / Space / Enter 切换。
- **Demo**：WPF 新增 `AiPage`（导航「AI 场景」）与截图基线 `117-ai-light.png` / `118-ai-dark.png`（共 118 张）；WinForms 新增 `AiPage` 与 `wf-27-ai-light.png` / `wf-28-ai-dark.png`（共 28 张）；ApiGen 目录刷新。
- **文档与测试**：新增 `docs/AI-UI-PLAN.md`（M1 交付记录 + M2 / M3 路线图）；WPF `ElAiControlsTests` 6 条、WinForms `ElAiControlsTests` 6 条（net9.0-windows / net48 双目标）；README 控件计数更新为 WPF 92 个公开控件类 / 96 个源文件、WinForms 93 个控件源文件 / 96 个源文件。

### 已知取舍

- WinForms `ElPromptComposer` 的内部多行 `TextBox` 使用系统原生垂直滚动条（系统滚动条颜色不随主题变化），与现有 `ElInput` TextArea / `ElRichText` / `ElMarkdown` 保持一致。
- WPF 附件移除按钮使用 `ElPromptComposer.xaml` 内的局部样式：合并字典里的模板无法用 `StaticResource` 引用位于父 `Foundation.xaml` 的样式键。

### 验证

- `dotnet build ElPlus.sln -warnaserror`：0 警告 0 错误。
- `dotnet test tests/ElPlus.Tests/ElPlus.Tests.csproj --no-build`：966/966 通过。
- `dotnet test tests/ElPlus.WinForms.Tests/ElPlus.WinForms.Tests.csproj --no-build`：`net9.0-windows` 344/344、`net48` 344/344 通过。
- 视觉基线：WPF 旧图 116/116 通过（阈值 2%，容差 24）+ 2 张新 AI 基线；WinForms 旧图 26/26 通过（阈值 7%，容差 24）+ 2 张新 AI 基线；两端 `--screenshot` 退出码 0。

## [v1.1.0] · 生产化审计整改（P1-1～P2-6，2026-12-28）

> 对应 `docs/AUDIT-2026-12-27.md`；按审计清单完成全部 P1 / P2 整改并回填验证证据。
> 公共 API 仅新增受保护重写与配置属性（登记于各库 `PublicAPI.Unshipped.txt`），无删除或重命名破坏性变更。

### 安全与可靠性

- **P1-2 WinForms 浮层 owner 关闭生命周期**：`MessageForm` / `NotificationForm` 在 `OnFormClosed` 触发 `CloseRequested`；`ElWinOverlayManager` 为 Message / Notification / Dropdown / Popover / Tooltip / Preview 订阅 `owner.FormClosed` 兜底清理并在关闭时退订，修复 owner 关闭后静态列表、已释放 Form、owner 引用与 `onClose` 回调残留。新增 `OverlayLifecycleTests` 5 条。
- **P1-3 主题 JSON 信任边界与异常契约**：`ElThemeSerializer` 对非字符串字段、非对象 `colors` / `modeColors` / `tokens`、非数字令牌字段统一抛出带字段名的 `FormatException`；`styles` 仅接受相对 URI 或 `pack://` URI，拒绝 `http` / `https` / `file` 与协议相对地址；补齐 `Save` / `Load` / `Deserialize` 异常文档，`SECURITY.md` / `docs/THEMING.md` 明确“主题 JSON 为可信输入、`styles` 会加载 XAML”。新增 `ThemeSerializer_RejectsWrongTypesAndUnsafeStyleUris` 负向测试。
- **P2-5 安全细节与健壮性**：`ElSystemMessage.Show` 与 `ElSystemNotification.Dismiss` 统一 UI 线程检查（`EnsureUiThread`）并补 XML 异常文档；`ElSystemNotificationOptions` 新增 `ApplicationName`（默认 `"ElPlus"`，空白回落、超 63 字符截断）与 `TrayIcon`（默认 `null` → `SystemIcons.Application`，调用方保留所有权）；`GetCursorPos` / `SendMessageW` 补 `SetLastError`，`EM_SETCUEBANNER` 改为显式 UTF-16 `IntPtr` 编组；net48 多行占位颜色改走主题令牌；`SECURITY.md` 修正错字并补支持版本表。

### 许可、打包与供应链

- **P1-4 许可合规与 NuGet 包元数据**：新增 `THIRD-PARTY-NOTICES.txt`（Element Plus Icons MIT 全文）与 `assets/elplus-icon.png`，三库包统一附带 `README.md` / `LICENSE` / `THIRD-PARTY-NOTICES.txt` / 图标；`Directory.Build.props` 集中版本（`VersionPrefix=1.1.0`）、作者、版权、MIT 许可、项目链接、仓库与符号包配置；`tools` 工程 `IsPackable=false`；删除被 git 跟踪的旧 `artifacts/nuget/ElPlus.1.0.0.*` 并补 `.gitignore`。
- **P1-5 CI / 供应链 / 发布门禁**：CI 与 release 使用顶层最小权限 `contents: read`、`concurrency`、`timeout-minutes`，全部 actions 固定 commit SHA；新增 `.github/dependabot.yml`（nuget + github-actions）与 `.github/workflows/codeql.yml`；新增 `global.json` 固定 SDK 9.0.300 / `latestFeature`；`tools/ElPlus.ApiGen` 纳入 `ElPlus.sln`；release 补 tag 版本校验、API 目录新鲜度校验、WinForms 双 TFM 测试、本地源包安装冒烟，Job 级仅按需授予 `contents: write` / `id-token: write`（保留 Trusted Publishing Environment 为空的说明）。

### 规范、令牌与文档

- **P2-1 令牌与守卫补漏**：WPF `OverlayLayer` 遮罩 fallback 从默认 `ElPalette` 令牌数据派生（移除 `Color.FromArgb(0x80,0,0,0)`），`ElValidate` 回退改为共享语义透明常量并加入白名单；WPF 硬编码颜色守卫扩至 `src/ElPlus.Wpf` 全库（颜色算法文件显式白名单），新增注入负向测试。WinForms `ElWinTheme.GetFont` 按（字体族、像素字号、样式）缓存共享字体，`ElControlBase` 初始字体走主题令牌；颜色 / 字号守卫扩至 `Controls` / `Base` / `Overlay` / `Compat` / `Native`，交付守卫改为动态遍历 `Controls/El*.cs`（识别 partial 伴生文件，聚合文件逐项登记理由）并附注入自检。
- **P2-2 文档与仓库一致性**：修正 README / AGENTS 的 Phase 描述与计数（WPF 90 个公开控件类 / `Controls/` 94 个源文件；WinForms 91 个控件源文件 / `Controls/` 94 个源文件）；移除 `STANDARDS.md` / `AGENTS.md` 本机路径；新增 `Documentation_ShouldMatchRepositoryCountsAndAvoidLocalPaths` 守卫。
- 修正 `ElLocaleData` 注释中的键数量（97 → 99，与 8 套语言实际键数一致）。

### 可维护性与测试工程

- **P2-3 超大文件拆分与局部主题缓存**：WPF `ElDatePicker` 拆分为输入 / 面板 / 交互 4 个 partial 文件（补中文 XML 摘要，下拉守卫合并 partial 检查）；WinForms `ElSelect` / `ElTable` / `ElTree` 按数据 / 交互 / 渲染 / 可访问性拆分 partial，新增独立 `SelectDropdownList.cs`；`ElWinConfigScope.ResolveTheme` 改为按 `ElThemeSpec` 内容签名失效局部缓存（`With*` 原地修改后可刷新），新增 `LocalThemeScope_ShouldInvalidateCacheWhenSpecContentChanges` 测试。
- **P2-4 测试工程质量**：WPF / WinForms 守卫的注释剥离改为逐字符跳过字符串 / 字符字面量与注释，新增含 `https://` 的内联负向用例；新增交互测试经真实 `WM_KEYDOWN` 管线或 internal 测试钩子，不新增字符串反射与固定 sleep；补充主题负向、守卫注入、浮层生命周期、可访问性、DPI 等关键路径测试；`docs/STANDARDS.md` 记录守卫剥离、新测试交互与视觉基线覆盖口径。
- **P1-1 键盘导航收口**：见上方「评估整改 Round 7」（`KeyboardNavigationTests` 10 条、双 TFM 通过、P2-5 清单已勾选）。

### 功能、可访问性与 DPI

- **P2-6 WinForms 关键控件可访问性**：`ElSelect` / `ElTable` / `ElTree` / `ElDatePicker` 实现自定义 `AccessibleObject`（名称、角色、值、选中 / 勾选 / 半选 / 展开 / 禁用状态、子项与默认动作），并在选中、展开、勾选、过滤、启用等状态变化时触发 `AccessibilityNotifyClients`；新增 `AccessibilityTests` 4 条。
- **P2-6 高 DPI 失效处理**：`ElControlBase.OnDpiChangedAfterParent` 刷新基础字体、调用 `OnControlSizeChanged()` 并重绘；`ElRichText` / `ElMarkdown` 字体缓存键加入字体族与 DPI 并在 DPI 变化时 `ApplyTheme()`；`LoadingOverlay` 在 DPI 变化时释放缓存字体；新增 `WinFormsControls_DpiChange_ShouldRefreshMetricsAndKeepFontsAlive` 测试。
- **P2-6 文档口径**：新增 `src/ElPlus.WinForms.Demo/README.md` 与 `src/ElPlus.Demo/README.md`（高 DPI / 跨屏与可访问性手工验证步骤）；`docs/BACKLOG.md` 新增 A-05 并明确 RTL 为后续排期；`docs/PARITY-AUDIT.md` 更新 WinForms 可访问性与高 DPI 说明。

### 验证

- `dotnet build ElPlus.sln -warnaserror`：Debug / Release 均 0 警告 0 错误。
- `dotnet test tests/ElPlus.Tests/ElPlus.Tests.csproj --no-build`：960/960 通过。
- `dotnet test tests/ElPlus.WinForms.Tests/ElPlus.WinForms.Tests.csproj --no-build`：`net9.0-windows` 338/338、`net48` 338/338 通过。
- `dotnet run --project tools/ElPlus.ApiGen -c Debug --no-build` 后生成物无 diff。
- 视觉基线：WPF 116/116（阈值 2%）、WinForms 26/26（阈值 7%）通过。
- `dotnet pack` 三库 1.1.0 成功，包内容含 `lib/`、XML 文档、README、LICENSE、THIRD-PARTY-NOTICES、图标；仅本地源还原并编译 WPF + WinForms 临时冒烟工程 0 警告 0 错误。

## [v1.1.0] · 评估整改 Round 7：WinForms 键盘导航收口（P2-5，2026-12-28）

> 来源：四维评估结论中的 P2-5（功能完整性）与审计 P1-1。公共 API 仅新增受保护成员 `ElDatePicker.IsInputKey`（已登记 `PublicAPI.Unshipped.txt`）。

### 新增

- **WinForms 键盘导航补全**：
  - `ElSelect`：关闭时 `Home` / `End` 选中首个 / 末个可用项；展开时 `Home` / `End` / `PageUp` / `PageDown` 在下拉列表导航并跳过禁用项，列表可见窗口固定 8 行、自动滚动跟随；筛选框持有焦点时转发 `Down` / `Up` / `PageUp` / `PageDown` / `Enter` / `Escape`，`Home` / `End` 保留给文本编辑；`SelectDropdownList.HandleWheel` 由 `ElSelect` 与筛选框显式转发滚轮，不再依赖系统「悬停滚动非活动窗口」设置。
  - `ElDatePicker` / `DatePanel`：面板打开时方向键（日 / 月 / 年视图步进）、`PageUp` / `PageDown` 切月、`Home` 回今天、`Enter` / `Space` 确认活动格；手输缓冲非空时 `Enter` 仍优先提交文本；`ElDatePicker.IsInputKey` 仅在面板打开时声明导航键，避免影响父窗体对话框键导航。
  - `ElRate` 支持 `Home`（0）/ `End`（Max）；`ElSlider` 支持 `PageUp` / `PageDown`（±10 步长）；`ElTable` 支持 `Home` / `End` / `PageUp` / `PageDown` / `Space` 并把目标行滚动进可视区。
  - `ElAutoComplete` 保持与 WPF / Element Plus 一致，仅处理 `Down` / `Up` / `Enter` / `Escape`（未拦截编辑器 `Home` / `End` / 翻页键）。
- **`tests/ElPlus.WinForms.Tests/KeyboardNavigationTests.cs`**：10 条行为测试，经 `WinFormsTestHost.SendKey` 投递真实 `WM_KEYDOWN` / `WM_KEYUP` 消息，覆盖 Select（关闭 / 展开 / 筛选框 / 滚轮）、DatePanel（日月视图）、DatePicker、AutoComplete、Rate、Slider、Table。

### 验证

- `dotnet test tests/ElPlus.WinForms.Tests --filter KeyboardNavigationTests`：`net9.0-windows` 10/10、`net48` 10/10 通过。

## [v1.1.0] · 评估整改 Round 6：PARITY-AUDIT 行为级差异文档（2026-12-27）

> 来源：四维评估结论中的文档-3（文档完整性）。纯文档变更，无代码改动。

### 新增

- **`docs/PARITY-AUDIT.md` 新增「行为级差异（成员名对齐之外）」章节**：成员缺口清零只覆盖「同名同义成员两侧都存在」，本章节按源码审计补齐行为层对照，逐项标注「固有取舍」（框架机制使然，不追平）或「待补缺口」（列入整改）：
  - 浮层：载体 / 跟随 / 钳制 / 模态 / 动画七项对照（`AdornerLayer` ↔ owned `Form`、视口钳制 ↔ 屏幕工作区等）。
  - 键盘导航：逐控件键位对照表，WinForms 侧缺口（`ElSelect` Home/End/PageUp/PageDown、`ElDatePicker` 面板无 `OnKeyDown`、`ElTable` 缺 Home/End/PageUp/PageDown、`ElSlider` 缺 PageUp/PageDown 等）成为 P2-5 执行依据；同时记录 WinForms 领先项（`ElTree` 七键、`ElCascader` 字符定位、Alt+Down 展开）。
  - 虚拟化（`ElTableRowsPanel` 回收 ↔ 自绘可见行）、可访问性（11 个 AutomationPeer ↔ AccessibleRole/Name）、主题管线（WPF XAML 令牌与 Core 令牌数据同源不同步的架构债）、高 DPI / 文本渲染 / 拖放 / 右键、两侧控件面非重叠部分。
  - `ElTransfer` 无滚轮滚动记为待补缺口（另行挂账，不属于 P2-5 键盘范围）。

## [v1.1.0] · 评估整改 Round 5：XML 文档覆盖机械保证（2026-12-27）

> 来源：四维评估结论中的 P2-6（文档完整性）。公共 API 签名未变化。

### 新增

- **`tests/Shared/ElDocumentationGuard.cs`（共享守卫）**：反射枚举程序集的公共类型与公共成员（属性 / 字段 / 事件 / 方法 / 构造函数），逐个到 `GenerateDocumentationFile` 产出的 `*.xml` 里查 `<member>` 条目；忽略编译器生成成员（record 的 `Equals` / `GetHashCode` / `ToString`、位置属性 getter）、枚举 `value__`、委托生成方法。net48 影子复制场景下自动回退到测试输出目录定位 XML。
- **`DocumentationGuardTests`（两套测试工程）**：WPF 校验 `ElPlus.Wpf` + `ElPlus.Core`，WinForms 校验 `ElPlus.WinForms` + `ElPlus.Core`；新增公共 API 漏写中文文档即红。

### 变更

- 补齐 296 处文档缺口：`tools/ElPlus.IconGen` 为 293 个图标字段生成 `<summary>Element Plus 图标 <c>kebab-name</c> 的矢量几何。</summary>`（重新生成 `ElIcons.g.cs`）；`ElIcons` 类注释；`ElValidate.GetState / SetState` 的 XML 文档（含 `param` / `returns` / `exception`）。
- `CS1591` 继续豁免（保护成员与重写方法不逐个写文档），文档要求改由守卫测试机械保证。

### 验证

- `dotnet test tests/ElPlus.Tests --filter DocumentationGuardTests`：2/2 通过。
- `dotnet test tests/ElPlus.WinForms.Tests --filter DocumentationGuardTests`：net9.0-windows 2/2、net48 2/2 通过。

## [v1.1.0] · 评估整改 Round 4：net48 测试分支进 CI（2026-12-27）

> 来源：四维评估结论中的 P2-4（工程完整性）。**库公共 API 未变化**，仅测试工程、内部辅助与 CI。

### 变更

- **`tests/ElPlus.WinForms.Tests` 改为 `net9.0-windows;net48` 双目标**：同一套 310 条 STA 测试在 .NET 9 与 .NET Framework 4.8 两个分支各跑一遍；net48 缺少可空性 / 现代语法特性由 PolySharp（`PrivateAssets="all"`）在编译期补齐，与两个库工程一致。
- **`ElTextBoxHelper.GetPlaceholder`（internal）**：net9 读原生 `PlaceholderText`；net48 记录最近一次应用的占位文本供读取（多行读自绘宿主状态；单行 `EM_GETCUEBANNER` 在部分环境返回失败，故不依赖系统读回）。测试改为经该入口断言，不再直接访问 `TextBox.PlaceholderText`。
- **CI**：`Test WinForms` 拆成「net9.0-windows」「net48」两步（`--no-build -c Debug -f <TFM>`），net48 分支行为纳入回归门禁。

### 验证

- `dotnet build tests/ElPlus.WinForms.Tests -f net48`：0 警告 0 错误。
- `dotnet test tests/ElPlus.WinForms.Tests -f net48`：310/310 通过（net9.0-windows 同为 310/310）。

### 文档

- 新增 **`docs/NET48.md`（net48 差异清单）**：包结构、net48 与 net9 的行为差异与限制（单行 cue banner 需 ComCtl32 v6 manifest、多行自绘兜底、占位读取、ISOWeek / 字符串辅助 / PolySharp 桥接、NativeAOT、`FillPie` 取整）、验证命令；README 文档索引已加入。

## [v1.1.0] · 评估整改 Round 3：ApiGen 扩到 WinForms + 控件 → Demo 页索引（2026-12-27）

> 来源：四维评估结论中的 P1-3（文档完整性）。全部为 Demo / 工具改动，**三个库的公共 API 均未变化**。

### 新增

- **WinForms 控件 API 目录**：`tools/ElPlus.ApiGen` 扩展反射源到 `ElPlus.WinForms`，生成 `src/ElPlus.WinForms.Demo/Generated/ElWinApiCatalog.g.cs`（78 个控件，收录有中文 XML 文档的公共属性 / 事件 / 方法，按 属性 → 事件 → 方法 排序）。
- **「控件 → Demo 页」链接索引**：生成器扫描两套 Demo 的页面源码与导航表（WPF `MainWindow.xaml` 的 RadioButton 标签 + `Navigate` 分支；WinForms `MainForm` 的 `CreateNavButton` + `NavigateTo` 分支），为每个控件生成演示它的 Demo 页面列表：
  - WPF `ElApiCatalog` 80 控件共 138 条链接（`ElTableRow` / `TimelinePanel` 无示例页）；新增 `ElApiDemoPage(string Key, string Title)` 记录，`ElApiControl` 增加 `DemoPages`。
  - WinForms `ElWinApiCatalog` 78 控件共 95 条链接（`ElChatBubble` 无示例页）；新增 `ElWinApiDemoPage` / `ElWinApiControl` / `ElWinApiMember` 记录。
  - 文档页自身（`DocsPage`）不参与索引。
- **WPF `DocsPage` 展示「示例页面」**：选中控件后以 `WrapPanel` 列出可点击的 `ElLink`（点击调用 `MainWindow.Navigate(key)` 跳转到对应 Demo 页），示例页多（如 `ElButton` 17 个）时自动换行。
- **WinForms Demo 新增「文档 · API 目录」页**（`Pages/DocsPage.cs` + 侧栏导航项）：控件目录表（控件 / 何时使用）→ 选中后展示类级说明、成员表（成员 / 种类 / 说明）与示例页链接（点击 `MainForm.NavigateTo(key)` 跳转）。
- CI「Verify API catalog freshness」步骤改为同时校验两个生成物。

### 变更

- **截图基线**：WPF `109-docs-light.png` / `110-docs-dark.png` 随 `DocsPage` 新行更新；WinForms 新增 `wf-25-docs-light.png` / `wf-26-docs-dark.png`（截图步骤 24 → 26 张）。
- **截图脚本确定性修复**：导航 `ScrollViewer` 命名 `NavScroll`，每步截图前显式 `ScrollToTop()`——选中靠后导航项时 WPF 偶发自动 BringIntoView，曾导致同一步截图导航区整体上移约 1.99%（逼近 2% 阈值）。

## [v1.1.0] · 评估整改 Round 2：拆分超大控件 ElTable（2026-12-27）

> 来源：四维评估结论中的 P1-2（可维护性）。纯重构，**公共 API 不变**（PublicAPI 无任何改动）。

### 变更

- **WPF `ElTable` 由单个 3,920 行文件拆分为 7 个文件**（类声明改为 `public partial class ElTable : Control`）：
  - `Controls/ElTable.cs`（约 730 行）：`PART_` 部件常量、字段、依赖属性与 CLR 属性、事件、`OnApplyTemplate` 与令牌读取辅助；
  - `Controls/ElTable.Rows.cs`（约 800 行）：行容器与单元格构建、行样式复制、溢出提示、合并单元格、行 / 单元格事件；
  - `Controls/ElTable.Header.cs`（约 620 行）：多级表头构建、列宽、筛选弹层、排序指示与表头全选；
  - `Controls/ElTable.Interaction.cs`（约 280 行）：鼠标按下 / 移动 / 抬起、列宽拖动、滚动与布局刷新；
  - `Controls/ElTable.Data.cs`（约 760 行）：视图重建（排序 / 筛选 / 树形展开）、列订阅与选项变更回调、当前行；
  - `Controls/ElTable.Commands.cs`（约 350 行）：公共命令（选择、滚动、排序、筛选、展开、可见列）；
  - `Controls/ElTable.Summary.cs`（约 220 行）：合计行、空态与 append 内容；
  - `Controls/ElTableRowsPanel.cs`（约 290 行）：原同文件嵌套的 `internal sealed class ElTableRowsPanel : Panel, IScrollInfo` 独立成文件。
- 每个 partial 文件都带完整的 using 块、`namespace ElPlus;` 与类级中文 XML 文档（满足 `PublicControls_ShouldAllCarryChineseXmlSummary` 守卫）。
- 无行为变更、无令牌变更、无破坏性变更；WPF 953 条测试全部通过。

## [v1.1.0] · 评估整改 Round 1：WinForms 本地化（2026-12-27）

> 来源：四维评估（易用性 / 代码规范性 / 架构合理性 / 文档完整性）结论中的 P1-1。

### 新增

- **Core 统一文案数据源 `ElLocaleData`**：把 WPF `ElLocale` 的 8 套语言包（`zh-CN` / `en-US` / `zh-TW` / `ja-JP` / `ko-KR` / `fr-FR` / `de-DE` / `es-ES`）下沉到 `ElPlus.Core`（`ElPlus.ElLocaleData`），并补齐 29 个此前只存在于 WinForms 的硬编码文案键（共 99 键 × 8 语言）；`ElLocaleData.Names` / `Get(name)` 供门面与工具按标识解析。
- **WinForms 本地化门面 `ElWinLocale`**（`ElPlus.WinForms` 命名空间）：`ZhCN` / `EnUS` / `ZhTW` / `JaJP` / `KoKR` / `FrFR` / `DeDE` / `EsES` 静态语言包、`Current`、`Changed`、`Apply(ElWinLocale)` / `Apply(string)` / `Reset()` / `FromName(string)`、`With(overrides)`、`Get(key)` / `Format(key, args)`，以及约 80 个类型化文案属性 / 格式化方法（空态、占位、按钮、日历、分页、上传、表单校验消息等）。
- **`ElControlBase.OnLocaleChanged`**：控件构造时订阅 `ElWinLocale.Changed`、`Dispose` 时退订，语言切换自动重绘；缓存了子控件文本的控件可覆写刷新。
- **约 25 个控件的文案接入**：`ElEmpty` / `ElSelect` / `ElCascader` / `ElTreeSelect` / `ElTable` / `ElTree` / `ElImage` / `ElPopconfirm` / `ElTour` / `ElTransfer` / `ElMarkdown` / `ElUpload` / `ElDatePicker` / `ElDateTimePicker` / `ElTimePicker` / `ElTimeSelect` / `ElColorPicker` / `ElCalendar` / `DatePanel` / `ElPagination` / `ElCarousel` / `ElChart` / `ElRichText` / `ElTabs` / `ElFormItem` / `ElMenu` / `ElMessageBox` / `ElDialogOptions` / `ElLoading` / `ImagePreviewForm` 的默认值与绘制文案统一走 `ElWinLocale.Current.*`；显式赋值仍优先。
- 测试：新增 `ElWinLocaleTests`（8 条，含 8 语言键集合一致性守卫），WinForms 测试 302 → 310；WPF 953 条保持通过。

### 变更（破坏性）

- **`ElLoading.Show(target, text)`**：`text` 默认值由 `"加载中..."` 改为 `null`（`string?`），为 `null` 时取当前语言包（中文为“加载中…”）；空白字符串仍表示只显示旋转图标。源码级兼容（调用点不传参不受影响），但显式依赖默认值的反射 / 表达式树场景需注意签名变化。
- **`ElMessageBox.Alert / Confirm / Prompt`**：`title` / `confirmText` / `cancelText` 默认值由固定中文改为 `null`，为 `null` 时取当前语言包（中文行为不变）。与 WPF 侧 M6 对 `ElMessageBoxOptions` 的改动保持同一策略。
- **`ElDialogOptions.ConfirmText / CancelText`**：默认值由 `"确定"` / `"取消"` 改为 `string.Empty`，由 `ElDialog` 在空值时解析语言包。
- **控件默认文案语义变化**：所有带默认中文的文案属性（`ElEmpty.Description`、`ElSelect.Placeholder` 等）默认值改为“当前语言包对应文案”，空字符串表示“未显式设置、跟随语言包”；`ElUpload.PreviewText` 例外——显式设为空字符串仍表示隐藏预览按钮（内部用 `_previewTextSet` 标记）。
- **`ElImage.ErrorText` 默认中文**：由“图片加载失败”对齐为共享键 `el.image.error` 的“加载失败”（与 WPF 一致）。
- **表单校验默认消息**：`ElFormItem` 未指定 `Message` 时的兜底文案改为语言包统一文案（如“{label}不能为空”“{label}长度不能少于 {n} 个字符”），与 WPF 侧一致，替换原 WinForms 专属措辞。
- PublicAPI：`PublicAPI.Shipped.txt` 移除 `ElLoading.Show` / `ElMessageBox.Alert` / `Confirm` / `Prompt` 旧签名 4 条，`PublicAPI.Unshipped.txt` 追加新签名与 `ElWinLocale` / `ElLocaleData` 成员。

### 修复

- 无。

## [v1.1.0] · P3-4 视觉基线云端闭环 + P1-3 控件 API 目录 + P4 超集图表（2026-12-26）

### 新增

- **net48 多目标（P2-3 拍板实施）**：`ElPlus.Core` 与 `ElPlus.WinForms` 新增 `net48` 目标（`ElPlus.Wpf` 保持单目标）。兼容层：内部 `ElMath` / `ElMathF` / `ElGuard` / `ElSplit` 双目标统一调用点（187 处机械替换）、`ElTextBoxHelper` 用 Win32 `EM_SETCUEBANNER` 桥接占位文本、PolySharp（`PrivateAssets="all"`，0 运行时依赖）补 `Index` / `Range` / 可空性特性、少量 `#if NETFRAMEWORK` 处理 `KeyValuePair.Deconstruct` / `ISOWeek` / `ReferenceEqualityComparer` 与 `Graphics.FillPie(RectangleF)` 等平台差异；`IsAotCompatible` 仅对 net9 生效。公共 API 不变，nupkg 新增 `lib/net48/`。
- **WinForms 图表引擎与工业仪表小件（P4 超集扩围第一批，执行计划 `docs/P4-PLAN.md`）**：
  - `ElChart`：直角坐标系图表，柱状 / 折线多系列混排、堆叠（`Stacked`）、图例水平居中、网格开关、坐标轴 nice ticks 与自动 / 手动量程、折线平滑与数据点；系列色走主题主色 HSL 步进派生色板（`ChartPalette`），深浅主题切换即时重绘。
  - `ElPieChart`：饼图 / 环形图（`InnerRatio`）、扇区百分比标注、图例；同一派生色板。
  - 工业小件四件：`ElBattery`（电量条 + 阈值告警色 + 充电闪电标记）、`ElSignal`（五档信号条）、`ElLedLabel`（LED 光晕 + 文本）、`ElGauge`（半圆仪表盘 + 指针 + 告警色）。
  - 滚动扩展：`ElChart` 新增 `Area`（折线下半透明填充）/ `Scatter`（散点）系列类型；新增 `ElRadarChart` 雷达图（N 维指标 + 多系列填充多边形，数值按 Max 归一化钳制）。
  - 聊天组件：新增 `ElChatList`（气泡消息流，发送方靠右走主色、接收方靠左，头像首字 + 时间 + 自动滚动到底）与 `ElMsgList`（会话列表，头像 + 预览 + 时间 + 未读徽标 + 选中态与 `ItemClicked` 事件）；Demo 图表页追加聊天区块。
  - tooltip 交互拾取：`ElChart` 悬停显示类目参考线 + 全系列数值提示面板、类目文本高亮（`ShowTooltip` / 只读 `HoverIndex`）；`ElPieChart` 悬停扇区外偏高亮 + 名称/数值/百分比提示；画布内绘制不引入浮层，静态渲染与基线逐像素一致。测试增至 299 条。
  - Demo 新增「图表 · 曲线 / 仪表」页（`ChartPage`）；WinForms 截图基线扩至 24 张（补入漏登记的 wf-21/22，新增 wf-23/24）；新增 `ElChartIndustrialTests`（4 条）；测试 295 全绿。
- **控件 API 目录（P1-3 第一阶段）**：新增 `tools/ElPlus.ApiGen` 生成器——反射 `ElPlus.Wpf` 筛出控件类（Control / Panel 派生，80 个），收录依赖属性 / 路由事件 / 命令共 832 条成员，从中文 XML 文档注释提取说明（`<see cref>` 还原为成员名），生成 `src/ElPlus.Demo/Generated/ElApiCatalog.g.cs`；Demo 文档页改造为三段式（左侧控件列表 → 「何时使用」类级说明 + 成员 API 表），替换原手写 6 行示例表。CI 增加「生成物保鲜校验」：公共 API 或文档注释变化而未重新生成目录时直接红。
- **CI 视觉基线云端闭环（P3-4）**：截图步骤前 `Set-DisplayResolution 1920×1080` 提升云端虚拟屏（默认 1024×768 会钳制 1180×800 的 Demo 窗口）；Demo 退出码 / 产出数量检查与 `::error::` / `::warning::` annotation 诊断通道（公开 API 可读）；`visual_diff.py` 输出统一 UTF-8；WinForms 阈值放宽到 7%（云端 RDP 灰度抗锯齿与本地 ClearType 的文本渲染差异，实测 2.3%~6.0%，WPF 保持 2%）。

### 修复

- **net48 多行 `ElInput`（`TextArea`）占位提示静默失效**：Win32 `EM_SETCUEBANNER` 只支持单行，此前多行直接忽略。现改为 `NativeWindow` 子类化拦截 `WM_PAINT` / `WM_PRINTCLIENT`，在 TextBox 自身绘制完成后补画灰色占位（宿主按控件弱引用管理，控件销毁随 `WM_NCDESTROY` 释放）；`ElInput` 切换 `InputType` 时重新挂载占位，避免单行 → 多行切换后占位丢失。两条绘制路径均已实拍验证（屏幕 `WM_PAINT` 与 `DrawToBitmap` / `WM_PRINTCLIENT`）。
- **README / 包元数据补 net48 说明**：README 开篇与安装区标明三库目标框架（`ElPlus.Wpf` 单目标 `net9.0-windows`；`ElPlus.Core` / `ElPlus.WinForms` 双目标含 `net48`）、WinForms 补 `dotnet add package ElPlus.WinForms` 安装命令；`ElPlus.Core` / `ElPlus.WinForms` 的 `PackageTags` 增加 `net48` / `netframework` / `dotnet-framework`，提升 .NET Framework 项目的 NuGet 发现性。
- `tools/visual_diff.py`：英文 locale（cp1252）下中文输出抛 `UnicodeEncodeError`——脚本入口把标准流重配为 UTF-8（曾导致 CI 视觉基线作业连续 5 轮假失败：对比逻辑从未执行）。
- `src/ElPlus.Demo/ScreenshotRunner`：截图前等待窗口尺寸收敛到 XAML 声明值（虚拟屏未就绪时窗口被钳制，实拍尺寸与基线不符）。

## [v1.0.1] · WinForms Element Plus 语义对齐 Round 19（2026-12-25）

### 新增

- **ElSteps 语义补齐**：
  - `Direction`：新增 `ElStepsDirection` 枚举（`Horizontal` / `Vertical`），垂直布局单独自绘（圆圈在左、标题与描述在右）。
  - `FinishStatus` / `ProcessStatus`：覆盖默认状态推导；条目自身 `ElStep.Status` 仍然优先。
  - `Simple`：简化模式只画标题与箭头，高度收窄到 32 DIP。
  - `AlignCenter`：水平模式下标题与描述围绕圆圈居中。
  - `Space`：相邻步骤的额外间距（DIP），`NaN` 表示紧凑布局。
- **ElRichText 语义补齐**：
  - `IsReadOnly`：与既有 `ReadOnly` 等价，用于与 WPF 侧命名对齐。
  - `Placeholder`：内容为空时在编辑器左上角显示占位标签，点击后焦点落回编辑器。
  - `SelectionChanged`：转发 `RichTextBox.SelectionChanged`。
  - `SelectionStart` / `SelectionLength`：读写当前选区。
  - `InsertLink(text, url)`：写入主色下划线链接。
  - `InsertImage(url, alt)`：写入斜体占位标记（WinForms 无内嵌图片文档模型）。
  - `GetXaml` / `SetXaml`：复用 RTF 序列化，保持与 WPF 侧接口一致。
- **Demo**：新增「对齐 · 步骤 / 富文本」页面（`Phase9StepsRichTextPage`），WinForms 截图基线扩到 22 张（`wf-01..22-*.png`）。
- **测试**：新增 `ElStepsRichTextParityTests`（10 条）。
- **文档**：新增 `docs/PARITY-AUDIT.md`，把缺口统计口径固化为可执行脚本。
- **文档**：新增 `docs/IMPROVEMENT-CHECKLIST.md`，把开源对标（HandyControl / WPF-UI / MaterialDesign / AntdUI / SunnyUI）得出的改进项固化为带验收标准的可勾选清单（P0 分发生态 / P1 开发者体验 / P2 WinForms 广度 / P3 工程性能）。
- **工程基建（P0 批次）**：新增 GitHub Actions CI（`ci.yml`：构建 `-warnaserror` 0/0 门禁 + 双测试工程 + NuGet 缓存，首跑已绿）与 tag 触发的发布流水线（`release.yml`：采用 nuget.org Trusted Publishing / `NuGet/login@v1` OIDC 免长期密钥发布，需 GitHub Secret `NUGET_USER`，按 tag 号打包三库 → nuget.org → GitHub Release）；启用 SourceLink / snupkg（三库 pack 已验证 nuspec repository commit 元数据）；注册稳定 XML 命名空间 `https://elplus.dev/wpf`（`XmlnsDefinition` + `XmlnsPrefix(el)`，Demo 31 个 XAML 已切换，旧 `clr-namespace` 写法兼容不变，新增 `XamlNamespaceGuardTests` 两条守卫）；补齐 CONTRIBUTING / SECURITY / Issue 与 PR 模板；两个 Demo 工程标记 `IsPackable=false`。
- **README 产品化（P0-5）**：首屏加 CI / .NET / License 徽章与 WPF、WinForms 深浅主题 4 张实拍截图；安装命令补发布状态说明；WPF 接入示例改用稳定 XML 命名空间；新增 WinForms 快速开始小节；文档表补 PARITY-AUDIT 与 IMPROVEMENT-CHECKLIST。
- **公共 API 锁定与包元数据完善（P1-4）**：三个库工程（`ElPlus.Core` / `ElPlus.Wpf` / `ElPlus.WinForms`）启用 `Microsoft.CodeAnalysis.PublicApiAnalyzers`（`4.14.0`，`PrivateAssets="all"`，0 运行时依赖），生成 `PublicAPI.Shipped.txt` / `PublicAPI.Unshipped.txt` 基线共 8,842 条（Core 239 / Wpf 5,289 / WinForms 3,314），CI `-warnaserror` 自动拦截破坏性删改（`RS0017`）与未登记新增（`RS0016`）；同步为 `ElPlus.Core` / `ElPlus.WinForms` 补齐 `Authors` / `PackageTags` / `PackageReadmeFile`（打包 `README.md` 与 `LICENSE`）；刷新 `docs/PARITY-AUDIT.md` 基线为 `MISSING_TOTAL=0 CONTROLS=0`。
- **性能专题文档补全（P3-1）**：`docs/PERFORMANCE.md` 实跑 `PerformanceTests`（7/7 全绿）补齐全部 7 项实测基准数据（2k 行表格滚动 10.49 ms/帧、2k 控件内存增量 0.04 MB、窗口启动 243.0 ms），并补充动效开销说明、WinForms/NativeAOT 渲染要点与性能 FAQ。
- **格式化工具链（P3-3）**：根目录入库 `Settings.XamlStyler`（4 空格缩进、与 `.editorconfig` 对齐的属性排序分组），`.editorconfig` 补 `[*.{xaml,axaml}]` 专节；C# 保持 `.editorconfig` 单一来源（不叠 CSharpier 避免冲突）；`StandardsGuardTests` 纳入存在性与缩进一致性守卫。
- **截图像素基线进 CI（P3-4 / BACKLOG E-04）**：新增 `tools/visual_diff.py`（优先 Pillow、缺 Pillow 自动退化纯标准库 PNG 解析/输出），并在 `.github/workflows/ci.yml` 新增 `visual-regression` 作业（自动实拍 WPF + WinForms 全量截图并与基线对比，超阈值即红并上传 diff 产物）。
- **WinForms NativeAOT 兼容验证（P2-2）**：`ElPlus.Core` 与 `ElPlus.WinForms` 启用 `<IsAotCompatible>true</IsAotCompatible>` 并保持 0 警告；新增内部 `ElMemberPathResolver` 收口 `ElTable` / `ElFormItem` / `ElTransfer` / `ElAutoComplete` / `ElCascader` / `ElSegmented` 6 个控件的成员路径读取（内置 7 个模型 + `IDictionary` + `DataRowView` 走零反射快路径）；`DataPage.cs` 改为零反射 `TextSelector` / `SortSelector`；实测 `win-x64` NativeAOT 单文件发布（22 MB，免 .NET 运行时）跑通全部 22 张截图并视觉核验表格 6 列完整显示；新增 4 条 `ElAotCompatibilityTests` 与 `docs/AOT.md` 指南。
- **主题共存验证（P3-2）**：新增 `ThemeCoexistenceTests`（WPF 6 条）与 `ElWinThemeCoexistenceTests`（WinForms 2 条）——静态守卫 `Themes/**` 无针对原生 WPF 控件的顶级隐式样式且全部顶级资源键带 `El` 前缀；模拟第三方主题字典（MahApps 风格键 + 原生 `Button` 隐式样式）在 `ElTheme.Apply` / 切模式 / 换主色 / 切主题族后完整保留且同名键互不覆盖；同可视树中原生 / 第三方样式控件与 `ElButton` / `ElInput` 并存互不影响；`ElConfigScope` 局部主题不串扰兄弟节点与宿主自定义资源；WinForms 侧全局 / 局部主题切换不改写原生与第三方控件外观属性。
- **首个正式发布 `v1.0.1`（P0-2）**：`ElPlus.Core` / `ElPlus.Wpf` / `ElPlus.WinForms` 1.0.1 三包经 release 流水线（nuget.org Trusted Publishing / OIDC，无静态长期密钥）发布上架 nuget.org，GitHub Release 附全部 nupkg / snupkg；干净工程 `dotnet add package ElPlus.Core --version 1.0.1` 安装与 API 运行实测通过。

### 修复

- **ElTable 使用 SortSelector 时不触发排序**：`ElTable.SortBy` 在列设置了 `SortSelector` 时会将 `_sortPropertyName` 置 `null`，导致视图重建门禁与 `SortList` 列查找落空。现改为同时接受 `_sortColumnIndex >= 0 || !string.IsNullOrEmpty(_sortPropertyName)` 并按 `_sortColumnIndex` 优先定位列。
- **输入控件切主题后绘制占位符崩溃**：`ElInput` / `ElInputTag` / `ElInputNumber` 在切换主题（或字体族 / 字号 / DPI 变化）后，内部 `TextBox` 绘制占位符时抛 `ArgumentException: Parameter is not valid`（堆栈落在 `Font.get_SizeInPoints` → `TextRenderer` → `TextBox.DrawPlaceholderText`）。根因：WinForms 的 `Control.Font` setter 对「`Equals` 相等」的字体赋值是空操作（不替换引用、不触发 `FontChanged`），原「先赋新字体、再释放旧字体」的写法在参数未变时把仍挂在编辑器上的字体释放了。新增内部跟踪器 `ElTrackedFont`（按字体族 / DIP 字号 / 样式 / DPI 四元组复用字体实例，任一参数变化才重建并释放旧实例），三个控件统一接入，并补 3 条回归测试（`ThemeChanged_Should*KeepEditorFontValid`）。
- **给已渲染容器动态设置局部主题崩溃（P3-2 测试中发现）**：`ElConfigScope.ThemeProperty` 声明了 `FrameworkPropertyMetadataOptions.Inherits`，继承值向下传播到已展开模板内部的 `FrameworkContentElement`（如 `Run` / `AccessText`）时，`OnThemeChanged` 会对这些非 `FrameworkElement` 节点抛 `InvalidOperationException`（「局部主题只能设置在 FrameworkElement 及其子类上」），导致对任何已渲染容器调用 `SetTheme` 即崩溃。现改为仅在节点**本层直接设置**（`ReadLocalValue(ThemeProperty) != UnsetValue`）时拒绝非法目标，继承传播安全跳过；把局部主题直接设置在非 `FrameworkElement` 上仍按原契约抛异常（有回归测试锁定）。
- **缺口统计脚本口径**：`tools/parity-audit.ps1` 原先把嵌套私有辅助类（`MessageHost`、`AttachedLoading`、`ElTableRowsPanel` 等）的公共成员也计为缺口，并漏排 `System.Windows.Forms.Control` 继承来的事件（`TextChanged` 等），导致数字虚高。改为只统计文件主类型的成员并补充继承事件排除项，基线由 535 / 65 修正为 460 / 58。

### 已知取舍

- `GetXaml` / `SetXaml` 在 WinForms 侧实际读写 RTF：WinForms 没有 XAML 文档模型，`RichTextBox` 只提供 RTF 序列化。语义等价于「文档往返」，不是真正的 XAML。
- `InsertImage` 不插入真实图片，只写入带样式的占位文本：`RichTextBox` 无法表达内嵌图片与图文混排的布局。

## [v1.0.1] · WinForms 原生重写 Phase 8（2026-12-24）

### 新增

- **浮层与辅助**：
  - `ElDrawer` + `ElDrawerOptions` + `ElDrawerDirection`：经 `ElWinOverlayManager.ShowDrawer` 展示左 / 右 / 上 / 下四向模态抽屉，支持标题、关闭按钮、Esc 关闭与内容工厂。
  - `ElMessageBox`：`Alert` / `Confirm` / `Prompt` 三种消息框，复用 `ElDialog` 浮层宿主；`ElDialogOptions` 新增 `ShowCancelButton` 支持仅确认按钮。
  - `ElLoading` + `ElLoadingHandle`：在 Form / UserControl / Panel 上覆盖自绘旋转加载遮罩，支持 `Show` / `Hide` / `IsLoading` 与句柄关闭。
  - `ElTour` + `ElTourStep`：自绘分步引导卡片，支持上一步 / 下一步 / 完成 / 关闭、键盘左右与 Esc、目标控件贴近定位及 `StepChanged` / `Finished` / `Closed`。
  - `ElAffix` + `ElAffixPlacement`：监听滚动容器，支持顶部 / 底部固钉、`Offset`、`IsPinned`、`PinnedChanged` 与 `UpdatePosition`。
- **Demo**：新增「浮层 · 抽屉 / 引导」页面（`Phase8Page`），WinForms 截图基线扩到 20 张（`wf-01..20-*.png`）。
- **测试**：新增 `Phase8ControlTests`（6 条），WinForms 测试 79 条；守卫补充 Phase 8 交付文件清单。

### 验证

- `dotnet build ElPlus.sln`：0 错误 0 警告。
- `dotnet test`：WPF 943 条 + WinForms 79 条全部通过。
- 截图：`artifacts/winforms-shots/wf-01..20-*.png`。

## [v1.0.1] · WinForms 原生重写 Phase 7（2026-12-24）

### 新增

- **交互与容器**：
  - `ElButtonGroup`：横向 / 纵向紧密排列子控件，支持 `Vertical`、`Spacing` 与自动排布。
  - `ElAnchor` / `ElAnchorItem`：纵向锚点导航，支持选中同步、点击通知、键盘上下 / 回车。
  - `ElBacktop`：圆形回到顶部按钮，点击滚动 `Target` 并触发 `Click`，支持键盘空格 / 回车。
  - `ElCarousel`：条目轮播、指示器点击、左右按钮、键盘左右键、自动播放与 `IndexChanged`。
  - `ElSplitter`：左右 / 上下分栏，拖拽分隔条实时更新 `Ratio` 并支持最小尺寸与 `RatioChanged`。
- **编辑器与输入**：
  - `ElMention`：继承 `ElInput`，输入 `@` 后经 `ElWinOverlayManager` 展示候选，支持键盘上下 / 回车 / Esc 与选中回填。
  - `ElTreeSelect`：自绘选择框 + 树形下拉浮层，支持叶子选中、`SelectedNode` / `SelectedValue` / `SelectedNodeChanged`。
  - `ElRichText`：自绘工具栏 + 原生 `RichTextBox`，支持 H1 / H2 / 正文、粗体 / 斜体 / 下划线 / 删除线、列表、对齐、撤销重做、清除格式与 RTF 往返。
  - `ElMarkdown`：预览 / 编辑 / 分屏三模式、编辑工具栏、实时渲染（标题、粗体、斜体、删除线、行内代码、链接、任务列表、引用、代码块、表格、分隔线）。
- **Demo**：新增「补充 · 编辑器 / 交互」页面（`Phase7Page`），截图基线扩到 18 张（`wf-01..18-*.png`）。
- **测试**：新增 `Phase7ControlTests`（13 条），WinForms 测试 73 条；守卫补充 Phase 7 交付文件清单。
- **修复**：`ElRichText` / `ElMarkdown` 绘制字体改用缓存字体并在 `Dispose` 释放，修复 `using` 提前释放缓存字体导致 `TextRenderer` 抛出 `ArgumentException` 的问题。

### 验证

- `dotnet build ElPlus.sln`：0 错误 0 警告。
- `dotnet test`：WPF 943 条 + WinForms 73 条全部通过。
- 截图：`artifacts/winforms-shots/wf-01..18-*.png`。

## [v1.0.1] · WinForms 原生重写 Phase 6（2026-12-24）

### 新增

- **导航与菜单**：
  - `ElMenu` / `ElMenuItem` / `ElMenuMode`：垂直模式内联展开子菜单、水平模式以经 `ElWinOverlayManager` 创建的浮层展示子项（`MenuPopupPanel`）；支持 `SelectedName` / `SelectedItem` / `SelectItem`、`ToggleSubMenu`、`DefaultOpeneds`、`UniqueOpened`、禁用项、选中高亮与底部指示条、键盘上下 / 左右 / 回车 / Esc 导航、`SelectionChanged`。
  - `ElBreadcrumb` / `ElBreadcrumbItem`：条目与分隔符绘制、末项加粗、悬停与禁用样式、`ItemClick` 事件、可配置 `Separator`。
- **补充展示**：
  - `ElStatistic`：标题、前后缀、小数位、千分位、日期格式与自定义 `Formatter`，提供静态 `FormatValue` 格式化实现。
  - `ElCalendar`：整月日历（复用 Core `ElDateEngine` / `ElClock`）、翻月、回到今天、禁用日期、悬停 / 当天 / 选中样式、点击选择、键盘方向键与 PageUp / PageDown 切换、`ValueChanged` / `DateSelected`。
  - `ElTimeSelect`：按 `Start` / `End` / `Step` 生成候选时间（`BuildOptions`），浮层 `TimeSelectPanel` 支持滚轮滚动与点击选择、清空、`TrySetText` / `ValueChanged`。
  - `ElAutoComplete`：继承 `ElInput` 复用原生编辑与清除；按 `Suggestions` 做包含过滤（可关闭 `FilterSuggestions`、支持 `TriggerOnFocus`），同宽下拉 `AutoCompleteList` 经 `ElWinOverlayManager` 展示，支持鼠标点击、方向键上下循环、回车确认、Esc 关闭与 `SelectedItem` / `SuggestionSelected` / `ValueChanged`。
- **Demo**：新增「导航 · 菜单 / 日历」页面（垂直 / 水平菜单、面包屑、三项统计数值、日历、固定步长时间、自动补全），截图基线扩到 16 张（`wf-01..16-*.png`）。
- **测试**：新增 `Phase6ControlTests`（6 条：菜单选中 / 展开 / 禁用 / 键盘 / 水平浮层、面包屑点击命中、统计数值格式化与渲染、日历翻月 / 点击 / 禁用日 / 键盘、时间步长选项与浮层选择、自动补全过滤 / 选择 / 键盘 / 清空 / 展示全部候选），WinForms 测试 60 条；守卫补充 Phase 6 交付文件清单。

### 验证

- `dotnet build ElPlus.sln`：0 错误 0 警告。
- `dotnet test ElPlus.sln`：WPF 943 条 + WinForms 60 条全部通过。
- 截图：`artifacts/winforms-shots/wf-01..16-*.png`。

## [v1.0.1] · WinForms 原生重写 Phase 5（2026-12-24）

### 新增

- **日期时间控件（3 组）**：
  - `ElDatePicker`：日 / 月 / 年三种 `PickerType`，复用 Core `ElDateEngine` 与 `ElClock`；日历浮层经 `ElWinOverlayManager.ShowPopover` 创建，支持月 / 年翻页、视图下钻、今天 / 清空、禁用日期（`DisabledDate`）、自定义格式、`TrySetText` 与 `ValueChanged`。
  - `ElDateTimePicker`：左侧日历 + 右侧时 / 分 / 秒滚动列 +「此刻 / 确定」，`Value` / `Format` / `TrySetText` / `ValueChanged`。
  - `ElTimePicker`：时 / 分 / 秒滚动列（`ShowSeconds` 随格式自动判断）、滚轮滚动、`此刻 / 确定`、`Value` 钳制到 00:00:00–23:59:59、`TrySetText` / `ValueChanged`。
- **颜色与级联**：
  - `ElColorPicker`：预置 50 色色板浮层（10×5 网格 + 清空）、当前色块与十六进制显示、`TrySetHex` / `Clear` / `ValueChanged`。
  - `ElCascader` / `ElCascaderOption`：多级列浮层，悬停展开下一列、点击叶子提交路径、禁用节点、`SelectPath` / `Clear` / `SelectedPath` / `SelectedValues` / `ValueChanged`，浮层随列数动态调整大小。
- **上传与穿梭**：
  - `ElUpload` / `ElUploadFile` / `ElUploadStatus`：系统文件选择框（`OpenFileDialog`）、多选与过滤器、`MaxSizeMb` 大小限制、文件列表（名称 / 大小 / 状态 / 移除）、自动高度与 `FilesChanged`；提供 `AddFile(string)` 与 `AddFile(fileName, size)` 便于程序化添加与测试。
  - `ElTransfer`：左右双栏、行勾选、箭头按钮双向移动、禁用项、`TargetKeys`（`ObservableCollection`）、`MoveToRight` / `MoveToLeft` / `ClearSelection`、`TargetKeysChanged` / `SelectionChanged`。
- **Demo**：新增「高级 · 日期 / 上传」页面（7 个日期时间示例、色板、级联、上传、穿梭框），截图基线扩到 14 张（`wf-01..14-*.png`）。
- **测试**：新增 `Phase5ControlTests`（7 条：日期选择翻页 / 下钻 / 禁用 / 清空、日期时间组合、时间格式 / 钳制 / 确认、颜色解析 / 选色 / 清空、级联路径校验 / 展开提交、上传增删 / 限流 / 自适应高度、穿梭框勾选与双向移动），WinForms 测试 54 条；守卫补充 Phase 5 交付文件清单。

### 验证

- `dotnet build ElPlus.sln`：0 错误 0 警告。
- `dotnet test ElPlus.sln`：WPF 943 条 + WinForms 54 条全部通过。
- 截图：`artifacts/winforms-shots/wf-01..14-*.png`。

## [v1.0.1] · WinForms 原生重写 Phase 4（2026-12-24）

### 新增

- **数据展示控件（6 组）**：
  - `ElPagination`：总数 / 每页条数 / 当前页、页码与省略号（首尾 + 精确翻页算法）、上一页 / 下一页、`CurrentChanged` / `PageSizeChanged`、`GoTo` / `Next` / `Previous` 与键盘导航。
  - `ElTimeline` / `ElTimelineItem`：节点类型（Primary / Success / Warning / Danger / Info）、空心圆点、内容自动换行与时间戳、自动高度测量。
  - `ElSteps` / `ElStep`：激活索引、状态自动推导（Wait / Process / Finish）与显式覆盖（Error / Success）、标题与描述、`SetActive` / `GetStatus` / `ActiveChanged`。
  - `ElDescriptions` / `ElDescriptionsItem`：列数、跨列（Span）、带边框表格风格（标签底色 + 网格线）、`LabelWidth` 与自动高度。
  - `ElTable` / `ElTableColumn`：`Items` + `Columns`、自适应列宽与固定宽度、`TextSelector` / `Formatter` / `SortSelector`、斑马纹、边框、空态、行悬停与单选、`SelectedIndex` / `SelectedItem`、`RowClick` / `CellClick` / `SelectedIndexChanged`、点击表头排序（升序 ↔ 降序）/ `SortBy` / `ClearSort` / `SortChanged`、滚轮滚动与滚动条绘制、键盘行导航（上下 / Home / End / PageUp / PageDown）。
  - `ElTree` / `ElTreeNode`：节点展开 / 收起、点击选中、禁用节点、`ShowLine` 层级连接线、`Indent`、滚轮滚动与滚动条、键盘导航（上下 / 左右 / Home / End）、`ExpandNode` / `CollapseNode` / `ToggleNode` / `ExpandAll` / `CollapseAll` / `RefreshView`、`NodeSelected` / `NodeExpanded` / `NodeCollapsed`、空态提示。
- **Demo**：新增「数据 · 表格 / 树 / 步骤」页面（可交互表格 + 分页、树展开收起、步骤条切换、时间线、描述列表），截图基线扩到 12 张（`wf-01..12-*.png`）。
- **测试**：新增 `Phase4ControlTests`（分页钳制与翻页命中、时间线高度自测、步骤状态推导、描述列表跨列换行、表格选中 / 排序 / 滚动 / 事件、树展开 / 键盘导航 / 禁用 / 空态），WinForms 测试 47 条（新增 6 条）；守卫补充 Phase 4 交付文件清单。

### 验证

- `dotnet build ElPlus.sln`：0 错误 0 警告。
- `dotnet test ElPlus.sln`：WPF 943 条 + WinForms 47 条全部通过。
- 截图：`artifacts/winforms-shots/wf-01..12-*.png`。

## [v1.0.1] · WinForms 原生重写 Phase 3（2026-12-24）

### 新增

- **浮层反馈与弹出组件（5 组）**：
  - `ElMessage`（静态服务）：宿主窗口顶部居中堆叠、语义类型、自动关闭 / 手动关闭、`ElMessageHandle`、`onClose` 回调与 `CloseAll(owner)`。
  - `ElNotification`（静态服务）：宿主窗口右上角堆叠、标题 + 正文、自动关闭 / 手动关闭、`ElNotificationHandle` 与 `CloseAll(owner)`。
  - `ElPopover` 组件：`Target` / `Title` / `Content` / `Trigger`（Click / Hover / ContextMenu / Focus）/ `Placement` / `Disabled` / `Visible`，内容控件复用时开关后自动归还，支持点击外部与 Esc 关闭。
  - `ElPopconfirm` 组件：`Title` / `ConfirmText` / `CancelText` / `Placement` / `Confirm` / `Cancel` 事件。
  - `ElDropdown` 组件：菜单项（禁用、分割线）、`Command` 事件、点击 / 悬停 / 右键触发、键盘上下 / Enter / Esc 导航，菜单内容为 `DropdownMenuControl`。
- **浮层宿主与统一管理**：新增 `Overlay/MessageForm.cs`、`Overlay/NotificationForm.cs`、`Overlay/PopoverForm.cs`；`ElWinOverlayManager` 新增 `ShowMessage` / `CloseMessages`、`ShowNotification` / `CloseNotifications`、`ShowPopover` / `HidePopover`、可见数量统计与统一外部点击消息过滤（下拉 / Popover 共用），`CloseAll()` 一并清理全部消息 / 通知 / Popover；宿主窗口移动或失去激活时自动关闭。
- **折叠与标签页容器（2 组）**：`ElCollapse` / `ElCollapseItem`（多开 / 手风琴、`Expand` / `Collapse` / `Toggle` / `CollapseAll`、`ExpandedChanged`、内容放入 `item.Content.Controls`、`ContentHeight` 可选固定高度、矢量箭头绘制）；`ElTabs` / `ElTabPane`（`ObservableCollection<ElTabPane> Items`、`SelectedPane` / `SelectedName`、`Select`、`AddPane`、`ClosePane`、默认 / 卡片风格、禁用项、`Closable` + `TabRemove`（可取消）、`TabChange`、键盘左右切换）。
- **Demo**：新增「反馈 · 浮层 / 容器」页面（Message / Notification 按钮、Popover / Popconfirm / Dropdown、Collapse 手风琴切换、默认 / 卡片 Tabs），截图基线扩到 10 张（`wf-01..10-*.png`）。
- **测试**：新增 `Phase3ControlTests`（消息堆叠与关闭、通知、Popover 开关与内容归还、Popconfirm 确认 / 取消、Dropdown 键盘命令、Collapse 测量与手风琴、Tabs 切换 / 关闭 / 禁用 / 两种风格绘制），WinForms 测试 41 条（新增 7 条）；守卫补充 Phase 3 交付文件清单。

### 验证

- `dotnet build ElPlus.sln`：0 错误 0 警告。
- `dotnet test ElPlus.sln`：WPF 943 条 + WinForms 41 条全部通过。
- 截图：`artifacts/winforms-shots/wf-01..10-*.png`。

## [v1.0.1] · WinForms 原生重写 Phase 2（2026-12-24）

### 新增

- **基础展示控件（17 个）**：`ElLink`、`ElText`、`ElTitle`、`ElParagraph`、`ElDivider`、`ElSpace`、`ElBadge`、`ElAvatar`、`ElCard`、`ElAlert`、`ElEmpty`、`ElResult`、`ElProgress`（线形 / 环形 / 仪表盘）、`ElSkeleton`、`ElSegmented`、`ElWatermark`、`ElImage`（本地文件与填充模式）。
- **表单输入控件与校验（11 组）**：`ElSwitch`、`ElCheckbox` / `ElCheckboxButton`、`ElCheckboxGroup`、`ElRadio` / `ElRadioButton`、`ElRadioGroup`、`ElSlider`、`ElRate`、`ElInputNumber`、`ElInputTag`、`ElSelect`、`ElForm` / `ElFormItem`。
  - 表单校验：`ElFormRule`（必填 / 长度 / 正则 / 数值范围 / 自定义）、`ElFormValidateResult`、`ElFormSubmitEventArgs`、`IElWinFormControl`；支持 `Validate` / `ValidateField` / `Submit` / `ResetFields` / `ClearValidate`、模型路径取值与 `Disabled` 联动。
  - 下拉浮层：新增 `Overlay/DropdownForm.cs` 与 `ElWinOverlayManager.ShowDropdown / HideDropdown`（同宽对齐、空间不足自动上翻、点击外部 / 滚动所在窗口 / Esc 关闭、不抢激活），`ElSelect` 等控件不得自行 `new Form()`。
- **Demo**：新增「展示 · 文本 / 容器」与「表单 · 输入控件」两页，截图基线扩到 8 张（`wf-01..08-*.png`，浅色 / 深色各 4 张）。
- **测试**：新增 `Phase2ControlTests`（展示 / 表单 / 下拉浮层 / 校验闭环），WinForms 测试 34 条（新增 14 条）；测试程序集改为串行执行，避免共享 STA 与全局主题 / 浮层互相干扰；守卫补充 Phase 2 交付文件清单。

### 验证

- `dotnet build ElPlus.sln`：0 错误 0 警告。
- `dotnet test ElPlus.sln`：WPF 943 条 + WinForms 34 条全部通过。
- 截图：`artifacts/winforms-shots/wf-01..08-*.png`。

## [v1.0.1] · WinForms 原生重写 Phase 0 / 1（2026-12-24）

### 新增

- **三个可独立引用的工程**：`ElPlus.Core`（公共核心）、`ElPlus.Wpf`（原 WPF 工程，`AssemblyName` / `PackageId` 已从 `ElPlus` 更名为 `ElPlus.Wpf`，所有 pack URI 与 Demo XAML 的 `assembly=` 同步）、`ElPlus.WinForms`（WinForms 原生实现）。WPF 用户只引用 `ElPlus.Wpf`，WinForms 用户只引用 `ElPlus.WinForms`，Core 作为传递依赖自动带入。
- **`ElPlus.Core`**：与 UI 无关的公共核心项目（`net9.0`，不引用 WPF / WinForms）。
  - 迁移纯逻辑：`ElClock`、`ElDateEngine`、`ElDateCell`、`ElTimeEngine`、`ElSize`、`ElThemeMode`、`OverlayPlacement`（命名空间保持 `ElPlus`，WPF 公共 API 不变）。
  - 新增跨 UI 令牌基础：`ElColor`、`ElThickness`、`ElTokenPalette`、`ElThemeSpec`、`ElBuiltInThemes`（8 套内置主题）、`ElTokenKeys`、`ElTokenSnapshot`。
- **`ElPlus.WinForms`**：WinForms 原生重写骨架（`net9.0-windows`，不引用 WPF）。
  - 基础：`ElControlBase`（双缓冲、状态、主题订阅、DPI 缩放）、`ElPainter`（圆角 / 描边 / 文本 / 焦点环）、`ElWinTheme` / `ElWinThemeManager`、`ElWinConfigScope` / `ElWinSizeScope`。
  - 首批控件：`ElButton`、`ElTag`、`ElInput`（自绘外框 + 原生 `TextBox`）、`ElTooltip`、`ElDialog`。
  - 浮层：`ElWinOverlayManager` 统一出口 + 无边框不抢激活的 `TooltipForm` 与模态 `DialogForm`。
- **`ElPlus.WinForms.Demo`**：概览页与控件页，支持 `--screenshot artifacts\winforms-shots`，输出 4 张浅色 / 深色基线截图。
- **`ElPlus.WinForms.Tests`**：20 条测试（主题与作用域、控件绘制与交互、Tooltip / Dialog 浮层、Core / WinForms 依赖与硬编码守卫）。

### 验证

- `dotnet build ElPlus.sln`：0 错误 0 警告。
- `dotnet test ElPlus.sln`：WPF 943 条 + WinForms 20 条全部通过。
- 截图：`artifacts/winforms-shots/wf-01..04-*.png`。

## [v1.0.1] · WPF 原生能力：独立窗口 / 系统消息 / 系统通知（2026-12-24）

### 新增

- **`ElWindow` / `ElWindowService`**：独立的 WPF 顶层窗口模块（与 `OverlayManager` 浮层分开）；`ElWindowOptions` 支持标题、宽高 / 最小尺寸、Owner、任务栏显示、缩放模式、启动位置、置顶与局部主题 / 语言 / 尺寸档位；`Create` / `Show` / `ShowDialog` 分别用于创建、非模态显示与模态显示。默认外观由 `Themes/Controls/ElWindow.xaml` 隐式样式提供（背景、前景、字体、字号全部走令牌），不覆盖 Window 系统模板。
- **`ElSystemMessage`**：Windows 原生系统消息框（Win32 `MessageBoxW`），支持信息 / 警告 / 错误 / 问号图标、Ok / OkCancel / YesNo / YesNoCancel / RetryCancel 按钮组合、默认按钮、置顶与 Owner；与应用内 `ElMessageBox` 分开，不参与 ElPlus 主题。
- **`ElSystemNotification`**：Windows 系统通知（任务栏托盘气泡，Windows 10 / 11 由系统显示为通知），支持标题 / 正文 / 图标 / 显示时长、`Clicked` / `Closed` 事件与 `Dismiss`；通过 `FrameworkReference` 使用运行时自带的 WinForms `NotifyIcon`，不新增 NuGet 依赖，不监听系统事件。
- **Demo**：新增「原生 · 窗口 / 系统消息」页面（Nav 新增「WPF 原生」分组）与 `115-native-light.png` / `116-native-dark.png` 截图基线。
- **测试**：新增 `ElWindowTests`、`NativeCapabilityTests` 与 `NativeCapabilities_ShouldBeSeparateFromOverlay` 守卫。

### 规范与文档

- `AGENTS.md` / `docs/STANDARDS.md` 明确：Element Plus 对齐层浮层仍统一走 `OverlayManager`；WPF / Windows 原生能力单独放 `src/ElPlus.Wpf/Native/`，不经过 `OverlayManager`、不监听系统事件，对齐层控件不得反向依赖 `Native/`。
- 依赖登记表新增 `Microsoft.WindowsDesktop.App.WindowsForms`（`FrameworkReference`，非 NuGet）；同步 README、COMPARISON、BACKLOG、ROADMAP。

### 验证

- `dotnet build ElPlus.sln`：0 错误 0 警告；`dotnet test`：943 条全部通过；Demo 截图基线 116 张生成成功。

## [v1.0.1] · 富文本与 Markdown 补齐（2026-12-24）

### 新增

- **ElRichText**：基于原生 `RichTextBox` / `FlowDocument` 的富文本编辑器；`Text`（纯文本双向）/ `IsReadOnly` / `ShowToolbar` / `Placeholder`；工具栏提供粗体 / 斜体 / 下划线 / 删除线 / 项目符号 / 编号 / 对齐 / 撤销 / 重做 / 清除格式；`ClearFormatting()`、`ToggleStrikethrough()`、`GetRtf()` / `SetRtf()`、`TextChanged`；占位文案接入语言包 `el.richText.placeholder`。
- **ElMarkdown**：基于 `FlowDocument` 的只读 Markdown 渲染组件；`Source` 支持标题（# ~ ######）、段落、粗体、斜体、行内代码、链接、无序 / 有序列表、引用与围栏代码块。
- **语言包**：8 套内置语言包新增 `el.richText.placeholder` 文案。
- **Demo**：ModernPage 新增富文本与 Markdown 区块，新增 `113-modern-editors-light.png` / `114-modern-editors-dark.png` 截图。

### 增强（同日补充）

- **ElRichText**：工具栏新增 H1 / H2 / H3 / 正文标题级别；粗体 / 斜体 / 下划线 / 删除线按钮改为选中态同步的切换按钮；新增 `SetHeading(int)`、`InsertLink(text, url)`、`InsertImage(url, alt)`、`GetXaml()` / `SetXaml(string)` 与 `SelectionChanged` 事件。
- **ElMarkdown**：新增 `Mode`（`Preview` / `Edit` / `Split`）与 `IsReadOnly`，分屏模式左侧源码编辑、右侧实时预览；编辑工具栏支持插入标题 / 粗体 / 斜体 / 行内代码 / 引用 / 列表 / 链接；模式按钮文案接入 8 套语言包；渲染新增删除线、图片链接、任务列表、分隔线与表格；`Source` 默认双向绑定。
- **Demo**：ModernPage 的 Markdown 示例切换为分屏模式并展示表格、任务列表与删除线。

### 修复

- `ElMention` / `ElRichText` 占位文案默认值改为空字符串，修复未显式设置 `Placeholder` 时无法回落到语言包文案的问题。

### 验证

- `dotnet build ElPlus.sln`：0 错误 0 警告；`dotnet test`：929 条全部通过；Demo 截图基线 114 张生成成功。

## [v1.0.1] · 原「明确不做」项全量补齐（2026-12-24）

### 新增组件

- **ElScrollbar**：封装原生 `ScrollViewer`，支持 `Content` / 水平垂直滚动策略 / `CanContentScroll`、只读偏移与可滚动范围、`ScrollToTop / Bottom / Left / Right`、`LineUp / Down`、`PageUp / Down` 与 `ScrollChanged`。
- **ElTableV2 / ElTreeV2 / ElSelectV2**：复用 V1 虚拟化引擎与令牌化模板，提供 `Data` 属性别名与 V2 入口；`ElTreeV2` 通过 `AddRange` 批量设置节点。
- **布局容器 7 件套**：`ElRow`（`Gutter` / 24 栅格自动换行）、`ElCol`（`Span` / `Offset`）、`ElContainer`（`Direction`，含头部 / 尾部自动纵向）、`ElHeader / ElAside / ElMain / ElFooter`（尺寸与内边距走布局令牌）。
- **Fluent 主题与主题商店**：内置 `ElThemes.Fluent`（#0067C0、Segoe UI Variable 字体族、4px 圆角）与 `ElThemeStore`（`Themes / Find / TryFind / Apply / Register`）。

### 能力补齐

- **ElAffix**：新增 `Placement="Top / Bottom"`（`ElAffixPlacement`），底部固钉按视口底部钳制平移。
- **ElRate**：新增 `Colors`（`IList<Brush>`）/ `VoidColor` / `DisabledVoidColor`，未设置时继续走令牌。
- **ElSegmented**：`ElSegmentedItem` 新增只读 `IsPressed` 与按下触发器（`ElSegmentedPressedOpacity` 令牌）。
- **内置语言包**：新增 `zh-TW / ja-JP / ko-KR / fr-FR / de-DE / es-ES`，共 8 套；`ElLocale.FromName` 支持前缀匹配（zh-TW / zh-HK / zh-Hant → 繁体）。
- **Demo**：新增 `ModernPage`（「现代 · 布局 / 滚动条 / V2」）与 `111 / 112` 深浅截图。

### 验证

- `dotnet build ElPlus.sln`：0 错误 0 警告；`dotnet test`：923 条全部通过；Demo 截图基线 112 张生成成功。

## [v1.0.1] · BACKLOG 全量收尾（2026-12-24）

### 新增

- **ElMention**：提及输入框，`Options` / `Prefix` / `Separator` / `Text` / `Placeholder` / `MaxSuggestions` / `Size`、只读 `IsDropDownOpen`、`Select / Opened / Closed` 事件；候选列表经 `OverlayManager` 展示，支持上下键 / 回车 / 点击插入与 Esc / 外部点击关闭；占位文案接入语言包 `el.mention.placeholder`。
- **ElSplitter**：可拖拽分栏面板，`First / Second`、`Orientation`（Horizontal / Vertical）、`Ratio`（双向绑定）、`MinFirst / MinSecond`，中间分隔条拖拽实时调整两栏占比。
- **Typography 复制**：`ElText / ElTitle / ElParagraph` 新增 `Copyable`、`Copy()` 与 `Copied` 事件。
- **浮层进入动画**：`OverlayOptions.OpeningDuration` + `ElOverlayEnterDuration` 令牌，Dialog / Drawer 打开淡入；`ElCarousel` 切换淡入过渡（`ElCarouselTransitionDuration` 令牌）。
- **Demo 文档站**：新增 `DocsPage`（「文档 · API 与 Vue 对照」），包含 API 表、可复制代码块与 Vue → ElPlus 映射表；新增 `109-docs-light.png` / `110-docs-dark.png`。
- **自动化与审计**：`ElTableAutomationPeer` 实现 `IGridProvider` / `ISelectionProvider`；`ElMenu` 菜单项 / 子菜单与 `ElTree` 节点细化子对等体（`IExpandCollapseProvider` / `ISelectionItemProvider`）；新增公共控件中文 XML 文档审计测试。
- **性能基准**：新增窗口启动、表格连续滚动帧、控件创建托管内存基准，并更新 `docs/PERFORMANCE.md`。

### 修复 / 改进

- **ElDialog 拖拽边界钳制**：标题栏拖拽限制在宿主窗口内容范围内；`ElDrawer.WithHeader` 已支持隐藏头部。
- **ElTree.AddRange**：批量追加根节点，期间抑制逐条刷新、结束后只重建一次可见列表，避免 O(n²) 刷新。
- **ElTransfer.ItemTemplate**：已支持自定义条目模板（对应 `render-content`）。
- **组件令牌**：新增 `ElMention*`、`ElSplitter*`、`ElOverlayEnterDuration`、`ElCarouselTransitionDuration`。

### 验证

- `dotnet build ElPlus.sln`：0 错误 0 警告；`dotnet test`：915 条全部通过；Demo 截图基线 110 张生成成功。

## [v1.0.1] · BACKLOG 第一批补齐（2026-12-24）

### 新增

- **ElPopconfirm**：继承 `ElPopover` 的气泡确认框，`ConfirmButtonText / CancelButtonText / ConfirmButtonType / CancelButtonType / ShowCancelButton`、`ConfirmCommand / CancelCommand` 与 `Confirm / Cancel` 事件；确认 / 取消后自动关闭。
- **ElButtonGroup**：`Panel` 派生按钮组，`Direction`（Horizontal / Vertical）紧密排布，支持继承尺寸。
- **ElInfiniteScroll**：触底加载附加行为，`IsEnabled / Distance / Command / CommandParameter / IsLoading`，距底部阈值内执行一次命令，滚离后可再次触发。
- **ElInputTag**：标签输入框，`Tags`、`Text`、`Placeholder`、`Closable`、`MaxCount`、`Delimiter`、`TagAdded / TagRemoved` 与 `AddTag / RemoveTag / RemoveAt`。
- **ElAnchor**：锚点导航，`Items`（`ElAnchorItem`）、`SelectedKey` 双向同步、`Offset`、`NavigateTo(key)`，点击滚动到窗口内同名目标元素。
- **ElWatermark**：水印容器，`Text` 叠加重复文字层（`Content` 承载业务内容），`Text` 为空时自动隐藏。
- **ElTour**：漫游式引导，`Steps`（`ElTourStep`）、`IsOpen / CurrentIndex / CurrentStep`、`Open / Close / Next / Prev / Skip`、`Finished / Changed / Closed` 事件与命令；卡片经 `OverlayManager` 显示。
- **Demo 与截图**：新增 `ExtrasPage`（补齐组件示例页）并注册导航；截图基线新增 `107-extras-light.png`、`108-extras-dark.png`（共 108 张）。

### 修复 / 改进

- **i18n 收口**：`ElFormItem` 默认校验文案、`ElImage` 错误与预览按钮、`ElTransfer` 默认标题与搜索占位、`ElUpload` 大小超限 / 类型不符 / 上传失败 / BeforeUpload 取消提示全部接入 `ElLocale`；`ElDialog / ElDrawer / ElMessageBox / ElAlert / ElTag` 的关闭 / 移除按钮无障碍名称按控件作用域语言包本地化，`ElMessage / ElNotification` 取全局 `ElLocale.Current`。
- **组件令牌**：新增 `ElPopconfirm*`、`ElInputTag*`、`ElAnchor*`、`ElWatermark*`、`ElTour*` 组件令牌。

### 验证

- `dotnet build ElPlus.sln`：0 错误 0 警告；`dotnet test`：904 条全部通过；Demo 截图基线 108 张生成成功。

## [v1.0] · M6 交付与稳定化（2026-12-24）

### 新增

- **i18n**：`ElLocale`（内置 `ZhCN` / `EnUS`，支持 `With(...)` 自定义文案与 `FromName`）；`ElConfig.DefaultLocale`；
  覆盖选择器 / 树 / 级联 / 表格空态与加载、分页总数与跳转、日期面板（星期 / 今天 / 确定 / 时间 / 周）、
  时间面板（此刻 / 确定）、日历标题与今天、上传拖拽 / 点击 / 预览 / 错误、消息框按钮与校验提示、
  表格筛选按钮、标签页新增标题、取色器按钮、输入框最小长度提示等内置文案；显式设置属性始终优先。
- **配置作用域**：`ElConfigScope` 继承式附加属性 `Locale`（局部语言）与 `Theme`（局部主题令牌，写入元素资源字典，清除即恢复）；
  尺寸继续使用 `ElSizeScope.Size`。
- **主题交付**：`ElThemeSerializer`（`Serialize / Deserialize / Save / Load`，JSON 支持颜色 / 分模式颜色 / 标量与组件令牌 /
  `Thickness` / `CornerRadius` / `FontFamily` / `Color` / `DropShadowEffect` / 样式字典，非法输入抛 `FormatException`）；
  新增内置示例主题 `Ocean`、`Violet`（内置共 7 套）；新增 `docs/THEMING.md`。
- **NuGet 交付**：`ElPlus.Wpf.csproj` 增加 `Version=1.0.0`、包元数据、README / LICENSE 打包、符号包 `.snupkg`；
  根目录新增 `README.md`、`LICENSE`（MIT）。
- **可访问性**：新增 `ElSelectAutomationPeer`、`ElDatePickerAutomationPeer`、`ElTreeSelectAutomationPeer`、
  `ElCascaderAutomationPeer`、`ElMenuAutomationPeer`、`ElDialogAutomationPeer`（`IWindowProvider`）、
  `ElTableAutomationPeer`、`ElTabsAutomationPeer`、`ElTreeAutomationPeer`、`ElPaginationAutomationPeer`；
  选择 / 日期类暴露 `IExpandCollapseProvider` + `IValueProvider`。
- **性能与基准**：`PerformanceTests` 固化主题切换（≤100ms 预算、模板不重建）、主题解析、10k×10 表格与 5k 节点树虚拟化基准；
  新增 `docs/PERFORMANCE.md`。
- **文档与样例**：新增 `docs/BACKLOG.md`（未交付清单唯一入口：未实现组件、能力缺口、i18n / 可访问性 / 工程待办、已实现防误判清单）；新增 `docs/MIGRATION.md`（0.x→1.0）、`docs/THEMING.md`、`docs/PERFORMANCE.md`；
  Demo 新增后台管理样例页 `AdminPage`（登录表单、员工表格、筛选分页、弹窗新增、删除确认、主题与语言切换），
  截图基线新增 103–106（admin 明暗、Ocean、Violet）。

### 变更（破坏性）

- `ElMessageBoxOptions.ConfirmButtonText` / `CancelButtonText` / `InputErrorMessage` 默认值改为 `null`（使用当前语言包文案）；
  中文语言下行为不变，显式赋值仍优先。已登记到 `docs/STANDARDS.md` 与 `docs/MIGRATION.md`。

### 验证

- `dotnet build ElPlus.sln`：0 错误 0 警告；`dotnet test`：896 条全部通过；`dotnet pack` 生成 `ElPlus.1.0.0.nupkg` + `.snupkg`；
  Demo 截图基线 106 张生成成功。

## [v1.0] · 对齐修复（2026-12-24）

### 新增

- **ElTree 拖拽**：`Draggable` / `AllowDrag` / `AllowNodeDrop` / `MoveNode`，以及 `NodeDragStart / NodeDragEnter / NodeDragOver / NodeDragLeave / NodeDrop / NodeDragEnd` 事件；支持 Before / Inner / After 三种放置位置。
- **ElProgress 条纹流动**：`StripedFlow` / `Duration`，新增令牌 `ElProgressStripeDuration` / `ElProgressStripeSize`。
- **ElInput 自动化**：新增 `ElInputAutomationPeer`，向辅助技术暴露编辑框类型与 `IValueProvider`。
- **其余对齐项**：H-01～H-10、M-01～M-50、L-01～L-07 涉及的浮层、表单、日期、表格、树、导航等行为修复与测试。

### 已知取舍

- `ElAffix` 非顶部固定仍按原取舍保留；`ElCarousel` 过渡动画已在 BACKLOG 全量收尾中补齐为令牌化淡入。
- 上述对齐修复已并入 v1.0 交付；M6 的 i18n、主题序列化、NuGet、文档与可访问性见 v1.0 一节。

## [v0.7] · M5 导航与其它（2026-12-23）

### 新增

- **导航控件**：
  - `ElTabs`：`Items`（`ElTabPane`：`Name / Header / Content / IsDisabled`）、`SelectedName`（双向）、`Type`（Default / Card）、`TabPosition`（Top / Right / Bottom / Left）、`Size`；只读 `ItemHeight` / `ItemPadding` / `SelectedPane`；`SelectPane`。
  - `ElBreadcrumb` + `ElBreadcrumbItem`：`Separator`（默认 `/`）、`To`、`ItemClick`（通过 `MouseUp` 冒泡处理点击）。
  - `ElSteps` + `ElStep`：`Active` / `Direction` / `FinishStatus` / `ProcessStatus`，自动同步条目的 `Index / Number / IsFirst / IsLast / Status`；水平 / 垂直双模板。
  - `ElMenu`（`ElMenuItem` / `ElSubMenu`）：`Mode`（Vertical / Horizontal）、`Collapse`、`SelectedName`（双向）、`UniqueOpened`、`Size`；只读 `ItemHeight` / `ItemPadding`；`SelectItem` / `FindItem` / `ToggleSubMenu`；子菜单经 `OverlayManager` 弹出。
  - `ElTree`：`Nodes` / `VisibleNodes`、`Checkable` / `CheckStrictly`（级联与半选）、`DefaultExpandAll`、`Filterable` / `FilterText`、`SelectedValue`（双向）、`NodeTemplate`、`Size`、`LoadChildren`；只读 `SelectedNode` / `CheckedValues` / `NodeHeight`；`SelectNode` / `ExpandNodeAsync` / `ToggleCheck`；列表使用 `VirtualizingStackPanel`（回收）虚拟化。
  - `ElBacktop`（`VisibilityHeight` / `Target` / `ScrollToTop`）、`ElAffix`（`Offset` / `Target`）、`ElCarousel` + `ElCarouselItem`（`ActiveIndex` 双向、`Interval` / `Autoplay` / `Loop` / `IndicatorPosition` / `Arrow`；`Next` / `Prev` / `GoTo`）。
- **模型**：`Models/ElNavigationModels.cs`（`ElTabsType` / `ElTabsPosition` / `ElTabPane` / `ElBreadcrumbItem` / `ElStepStatus` / `ElStepsDirection` / `ElStep` / `ElMenuMode` / `ElMenuItem` / `ElSubMenu` / `ElCarouselItem`）。
- **令牌**：`ElComponentTokens` 新增 Tabs / Breadcrumb / Steps / Menu / Tree / Backtop / Affix / Carousel 组件令牌，尺寸类三档成组。
- **Demo**：新增「导航」`NavigationPage`（面包屑、标签页、步骤条、菜单、轮播、固钉与回到顶部）与「树」`TreePage`（勾选半选 / 过滤 / 懒加载 / 严格模式 / 三档尺寸）；`ScreenshotRunner` 新增 5 步（98–102）。
- **测试**：`ElTreeTests`、`ElNavigationTests`、`M5BehaviorTests` 等覆盖树勾选半选 / 懒加载 / 过滤、标签页禁用、步骤状态、菜单手风琴、轮播循环边界、分页夹取等。

### 变更（破坏性）

- 无破坏性公共 API 变更；全部为新增控件、模型与令牌。

### 已知取舍

- `ElTree` 节点过滤为本地 Label 包含匹配并保留祖先链；拖拽排序已在未发布版本补齐。
- `ElCarousel` 以固定间隔自动播放，不做过渡动画；`ElAffix` 仅支持相对目标滚动容器顶部偏移。
- `ElMenu` 折叠态弹出子菜单经 `OverlayManager`，不使用 `ContextMenu`。

## [v0.6] · M5 数据展示（2026-12-23）

### 新增

- **表格引擎与控件**：
  - `Models/ElTableColumn`（`Header` / `BindingPath` / `Width` / `MinWidth` / `MaxWidth` / `Alignment` / `Sortable` / `Fixed`（`ElTableColumnFixed`：None / Left / Right）/ `SortOrder`（`ElTableSortOrder`）/ `CellTemplate` / `HeaderTemplate` / `Changed` 事件 / `EffectiveHeader`）与 `Models/ElTableRowEventArgs`（含 `ElTableSortEventArgs`）。
  - `Base/ElTableLayout` 纯函数：列宽计算（显式宽度只受 `MaxWidth` 夹取、自适应列均分并受 `MinWidth` / `MaxWidth`）、固定列偏移、`GetCellValue`、`CompareRows`。
  - `ElTable`：`ItemsSource` / `ShowSelection` / `AutoSort` / `IsLoading` / `EmptyText` / `Stripe` / `SelectedItems`（双向）/ `Size` / 只读 `SortColumn` / `SortOrder`；`SortChanged` / `SelectionChanged` / `RowClick`；`SelectAll` / `ClearSelection` / `SetRowSelected`；内置虚拟化面板 `ElTableRowsPanel`（`IScrollInfo`、行容器池回收、像素级横纵滚动）与三层行容器 `ElTableRow`（主层 + 左右固定层，横向滚动固定列不错位）。
- **数据展示控件**：`ElPagination`（`Total` / `PageSize` / `CurrentPage` 双向 / `PagerCount` / `Layout` 组合 total / sizes / prev / pager / next / jumper / `HideOnSinglePage` / `Disabled` / `PageSizes` / `Size`；只读 `PageCount` / `PagerItems`；`CurrentChanged` / `PageSizeChanged`；`GoTo` / `Next` / `Prev`；静态 `BuildPagerItems`）、`ElDescriptions` + `ElDescriptionsItem`（`Column` / `Direction` / `Border` / `Size` / `Span`，内部 `ElDescriptionsPanel` 自动分行与跨列）、`ElTimeline` + `ElTimelineItem`（`Type` / `Hollow` / `Timestamp` / `Content`，自动维护 `IsLast`）、`ElStatistic`（`Title` / `Value` / `Precision` / `Prefix` / `Suffix` / `Format` 与静态 `FormatValue`）、`ElCollapse` + `ElCollapseItem`（`Accordion` / `ExpandedNames` / `ExpandedChanged` / `ToggleItem` / `Expand` / `Collapse`）、`ElImage`（`Source` / `PreviewSource` / `Previewable` / `Fit` / `Alt` / `ErrorText` / `HasError`，点击经 `OverlayManager` 居中预览）。
- **模型**：`Models/ElPagerItem.cs`、`Models/ElCollapseItem.cs`、`Models/ElDescriptionsItem.cs`、`Models/ElTimelineItem.cs`、`Models/ElTableColumn.cs`、`Models/ElTableRowEventArgs.cs`。
- **令牌**：`ElComponentTokens` 新增 Table / TableRow / Pagination / Descriptions / Timeline / Statistic / Collapse / Image 组件令牌，尺寸类三档成组。
- **Demo**：新增「表格」`TablePage`（500 行 × 10 列虚拟化表格、固定列、选择与排序、分页、描述列表、统计数值、时间线、折叠面板、图片预览）；`ScreenshotRunner` 新增 3 步（95–97）。
- **测试**：`ElTableLayoutTests`（列宽 / 固定列偏移 / 比较）、`ElTableTests`（1 万行虚拟化回收、固定列平移、选择、本地 / 受控排序、表头点击、空态 / 加载、模板、Size、主题切换）、`ElPaginationTests`、`ElDataDisplayTests`、`M5BehaviorTests`；新增守卫：控件 C# 不得拼颜色、Table / Tree 默认样式不得关闭虚拟化。

### 变更（破坏性）

- 无破坏性公共 API 变更；全部为新增控件、模型与令牌。

### 已知取舍

- `ElTable` 列定义通过 `Columns` 集合声明，不提供嵌套 `<el-table-column>` 插槽式子项；单元格模板用 `CellTemplate`。
- 固定列采用「每行独立固定层 + 主层仅渲染非固定列并平移」方案，避免重复渲染与遮挡；固定列阴影由令牌控制。
- `ElImage` 预览仅支持单图居中查看，不含缩放 / 旋转 / 多图切换工具栏。

## [v0.5] · M4 复杂录入（2026-12-23）

### 新增

- **前置基础设施**：
  - `ElClock`（`Now` / `Today` / `SetProvider`）：可注入时钟，日期 / 时间控件统一读取；守卫测试禁止其它源码直接访问 `DateTime.Now / Today / UtcNow`。
  - `ElDateEngine` / `ElDatePanel`：自研日期面板状态机（月 / 年 / 十年视图、范围选择、禁用日期、快捷选项、反向范围自动规范化），基于 `DateTime`，不依赖 WPF 原生 `Calendar`；`ElTimeEngine` 负责时间格式化与解析。
  - `ElTreeData`：`ElTreeNode` 扁平化 / 过滤（保留祖先链）/ 查找路径 / 懒加载 `ExpandAsync`，供 `ElTreeSelect` 与 M5 `ElTree` 共享；`ElCascaderOption` 提供同风格级联选项模型。
  - `ElDropDown`（`Overlay/` 内部助手）：统一封装 `OverlayManager` 下拉表面、虚拟化 `ListBox`（`VirtualizingStackPanel` + 回收）与翻转 / 匹配宽度选项，被时间 / 日期 / 级联 / 树选 / 自动补全 / 颜色控件复用。
- **10 个控件类**：
  - 日期与时间：`ElDatePicker`（`Date / DateTime / DateRange / DateTimeRange / Month / Year`、`Value` + `EndValue`、`DisabledDate`、`Shortcuts`、`FirstDayOfWeek`、`Editable` 手工输入、键盘方向键 / PageUp / PageDown / Enter、范围反向规范化）、`ElTimePicker`（可编辑手工输入 + 三列虚拟化面板 + 此刻 / 确定）、`ElTimeSelect`（`Start / End / Step / Format` 生成虚拟化选项）、`ElCalendar`（月视图、禁用日期、键盘导航、`DateSelected`）。
  - 复杂选择：`ElCascader`（单选 / 多选、多级列、懒加载 `LazyLoad`、`Filterable` 全路径搜索）、`ElTreeSelect`（`ElTreeNode` 树、`DefaultExpandAll`、过滤、多选、懒加载 `LoadChildren`、展开 / 折叠键盘操作）、`ElAutoComplete`（静态 `Suggestions` / 异步 `FetchSuggestions`、`DisplayMemberPath`、防乱序版本号、键盘选择）。
  - 数据录入：`ElUpload`（抽象 `IUploadTransport`、`ElUploadFile` 状态 / 进度 / 错误、点击与拖拽、自动 / 手动 `SubmitAsync`、`Abort` 取消、`MaxSize` / `Limit` / `Accept` 校验、`FilesChanged / UploadSuccess / UploadError / ProgressChanged / Exceed / FileRejected` 事件）、`ElTransfer`（`ItemsSource` + `DisplayMemberPath` / `ValueMemberPath`、受控 `TargetValues`、左右移动 / 全选移动、过滤、禁用项不移动、`Change` 事件）、`ElColorPicker`（预设色板 `Predefine`、HEX 输入、`ShowAlpha` 透明度、`Clearable`、`ElColorUtil` 规范化 `#RGB / #RRGGBB / #AARRGGBB`）。
  - 表单集成：`ElDatePicker` / `ElTimePicker` / `ElTimeSelect` / `ElCalendar` / `ElCascader` / `ElTreeSelect` / `ElAutoComplete` / `ElColorPicker` 实现 `IElFormControl`，模板绑定 `ElValidate.State` 校验态。
- **令牌**：`ElComponentTokens` 新增 M4 全部组件令牌（DatePicker / TimePicker / TimeSelect / Calendar / Cascader / TreeSelect / AutoComplete / Upload / Transfer / ColorPicker），尺寸类三档成组。
- **Demo**：新增「日期与时间」`DateTimePage` 与「级联 / 树选 / 上传」`AdvancedPage`（Upload 使用内存传输器 `MemoryUploadTransport`），导航与页脚切到 M4，`ScreenshotRunner` 新增 15 步（80–94）。
- **文档**：`docs/COMPARISON.md` 补充 §3.8 M4 对照与差异（#31–#40）；`docs/STANDARDS.md` 登记 M4 变更；`docs/ROADMAP.md` 关闭 M4。
- **测试**：604 条全绿（M3 基线 459 → 净增 145），新增 `ElDateEngineTests` / `ElDatePanelTests` / `ElTreeDataTests` / `ElCalendarTests` / `ElTimeSelectTests` / `ElTimePickerTests` / `ElDatePickerTests` / `ElCascaderTests` / `ElTreeSelectTests` / `ElAutoCompleteTests` / `ElUploadTests` / `ElTransferTests` / `ElColorPickerTests`（`[Collection("M4")]` 串行隔离 `ElClock` 注入），覆盖闰年 / 跨月跨年 / 范围反向 / 禁用日期 / 键盘与手工输入兜底 / 懒加载 / 取消上传 / 过滤等；新增守卫：日期控件不得直接读取系统时钟、下拉控件必须走 `OverlayManager`（或 `ElDropDown.Show`）。
- **截图基线**：94 张（步骤 01–94，新增 15 张：日期页浅色 / 深色 / 紧凑、5 张下拉打开态、高级录入页浅色 / 深色 / 紧凑、4 张下拉打开态）。

### 变更（破坏性）

- 无破坏性公共 API 变更；全部为新增控件、模型与令牌。
- 守卫测试调整：`ElColorPicker*` 组件令牌 / 样式键以 `ElColor` 开头，不属于语义色令牌前缀，守卫改用 `IsSemanticColorTokenKey` 判定；`DropdownControls_ShouldUseOverlayManager` 允许通过内部助手 `ElDropDown.Show` 间接使用 `OverlayManager`；表单输入控件模板绑定 `ElValidate.State` 的名单扩展到 M4 的 6 个输入类。

### 修复

- 无（本里程碑为纯新增）。

### 已知取舍

- 日期时间统一按本地时间处理，不做时区转换；「今天 / 此刻」由 `ElClock` 提供，测试与截图可注入固定时间。
- `ElDatePicker` 不提供多日期选择（`dates`）与周选择（`week`）；`ElCalendar` 仅月视图。
- `ElTimePicker` / `ElTimeSelect` 的 `Value` 使用 `TimeSpan?` 而非 `DateTime`，避免无关日期部分干扰。
- `ElCascader` / `ElTreeSelect` 的搜索为本地过滤（`ElCascader` 按全路径匹配），未提供远程搜索；`ElTreeSelect` 不含复选框级联勾选。
- `ElUpload` 仅定义 `IUploadTransport` 抽象，库内不包含 HTTP 实现；`Accept` 用于文件对话框过滤，拖拽不做扩展名硬校验；无 `before-upload` 钩子。
- `ElTransfer` 以 `ElTransferItem` 驱动左右列表，禁用项不可勾选与移动；自定义条目模板已在 BACKLOG 全量收尾中通过 `ItemTemplate` 补齐。
- `ElColorPicker` 提供预设色板 + HEX 输入 + 可选透明度，不包含 HSV 拾色面板、渐变与吸管。

## [v0.4] · M3 浮层与全局反馈（2026-12-23）

### 新增

- **`OverlayManager` 专项升级**：
  - 视口定位：`OverlayPlacement` 追加 `ViewportCenter / ViewportTop / ViewportTopStart / ViewportTopEnd / ViewportBottom / ViewportBottomStart / ViewportBottomEnd / ViewportLeftEdge / ViewportRightEdge / ViewportTopEdge / ViewportBottomEdge`，`OverlayPlacementCalculator` 新增纯函数 `ResolvePlacement` 与 `ComputeArrowOffset`。
  - 箭头定位：`OverlayOptions.ShowArrow` 触发写入 `OverlayManager.ResolvedPlacementProperty` / `ArrowOffsetProperty` 附加属性与 `OverlayHandle.ResolvedPlacement` / `ArrowOffset` / `PlacementChanged`；箭头随翻转与交叉轴偏移更新。
  - 焦点陷阱与回还：`OverlayOptions.FocusTrap` / `RestoreFocus`（模态默认启用），Tab / Shift+Tab 在浮层内循环，关闭后焦点回还打开前元素。
  - 关闭守卫与动画：`OverlayOptions.BeforeClose` 异步拦截外部点击 / Esc；`OverlayOptions.ClosingDuration` 关闭淡出并在完成后触发 `Closed`。
  - 元素级覆盖：`OverlayOptions.CoverTarget` 让浮层与遮罩只覆盖目标矩形（供 `ElLoading.IsLoading` 使用）；`OverlayOptions.Padding` 按浮层独立留白（全屏 / 贴边为 0）。
- **9 个控件 / 服务类**：
  - 触发型浮层：`ElTooltip`（`Tip` / 12 方位 / `ShowAfter` / `HideAfter` / 受控 `IsOpen` / `Disabled` / `ShowArrow` / 四种触发方式）、`ElPopover`（`Title` / `Body` / 触发方式 / 受控）、`ElDropdown`（`ItemsSource` + `ElDropdownItem`、`ItemTemplate`、分割线 / 禁用项、`Command` 事件）。
  - 模态浮层：`ElDialog`（`IsOpen` 双向、`Title`、`DialogWidth`、`Fullscreen`、`CloseOnClickModal`、`CloseOnPressEscape`、`ShowClose`、`Draggable` 标题栏拖拽、`BeforeClose`、`CloseAsync()`、`Opened` / `Closed`）、`ElDrawer`（`Direction` 四向、`Size`、嵌套、`BeforeClose`、`CloseAsync()`）。
  - 命令式服务：`ElMessageBox`（`AlertAsync` / `ConfirmAsync` / `PromptAsync` + `ElMessageBoxOptions`）、`ElMessage`（`Show` / `Success` / `Warning` / `Info` / `Error` / `CloseAll` + `ElMessageOptions` / `ElMessageHandle`）、`ElNotification`（四角定位 + `ElNotificationOptions` / `ElNotificationHandle`）、`ElLoading`（`Show` / `Hide` + 附加属性 `ElLoading.IsLoading` / `ElLoading.Text` + `ElLoadingHandle`）。
- **令牌**：`ElComponentTokens` 新增 M3 组件令牌（Popup 箭头与关闭时长、Tooltip / Popover / Dropdown / Dialog / Drawer / MessageBox / Message / Notification / Loading）。
- **Demo**：新增 FeedbackPage（浅色 / 深色 / 紧凑 + Tooltip / Popover / Dropdown / Dialog / Drawer / MessageBox / Message / Notification / Loading 状态截图），导航与页脚切到 M3。
- **文档**：`docs/COMPARISON.md` 补充 §3.7 M3 对照与差异说明；`docs/STANDARDS.md` 登记 M3 新增公共 API；`docs/ROADMAP.md` 关闭 M3。
- **测试**：459 条全绿（M2 基线 294 → 净增 165），新增 `OverlayM3Tests` / `ElTooltipTests` / `ElPopoverTests` / `ElDropdownTests` / `ElDialogTests` / `ElDrawerTests` / `ElMessageBoxTests` / `ElMessageTests` / `ElNotificationTests` / `ElLoadingTests`，覆盖多浮层关闭顺序与 z-order、滚动容器跟随、点击上层不关下层、多窗口宿主隔离、Dropdown 鼠标点击与禁用项、Tooltip 焦点触发、Message 默认窗口回退等；新增守卫：浮层组件与命令式服务必须通过 `OverlayManager` 显示且不得 `new Window` / `new Popup` / `new ToolTip` / `MessageBox.Show`。
- **截图基线**：80 张（新增 15 张，覆盖反馈页浅色 / 深色 / 紧凑与 12 张浮层打开态）。

### 变更（破坏性）

- 无破坏性公共 API 变更；`OverlayPlacement` 仅在末尾追加视口定位成员，`OverlayOptions` 仅新增属性，`OverlayHandle` 仅新增只读属性与事件。
- 内部行为调整：`OverlayLayer` 的面板留白改为按每个浮层的 `OverlayOptions.Padding` 计算（默认仍为 4，与原行为一致）。

### 修复

- `OverlayLayer` 在非匹配宽度模式下对测量宽度 `NaN` 做 `!=` 比较，导致全屏 / 贴边浮层每次布局都重新 `SetValue` 测量约束而陷入布局死循环 → 改为 `SameMeasure` 判定并仅在约束变化时写入。

### 已知取舍

- `ElTooltip` 的提示内容属性命名为 `Tip`、`ElPopover` 的正文属性命名为 `Body`（对应 Element Plus `content`），因为 WPF `ContentControl.Content` 已表示触发元素（默认插槽）；`ElDialog` 宽度命名为 `DialogWidth`（避免隐藏 `FrameworkElement.Width`）。
- `ElTooltip` 仅提供默认深色气泡（通过主题令牌随明暗主题自适应），未提供 `effect="light"` 与虚拟触发 / 手动 `trigger` 之外的定位策略；`ElDropdown` 采用 `ItemsSource` 数据驱动而非子项控件集合，未提供 `split-button`。
- `ElDialog` 拖拽通过标题栏 `RenderTransform` 实现（不改写浮层定位槽），已在 BACKLOG 全量收尾中补齐窗口边界钳制；仍不提供双击最大化；`ElMessageBox` 未提供自定义按钮列表 / 关闭前拦截回调，`AlertAsync` / `ConfirmAsync` / `PromptAsync` 返回 `Task` 而非 Promise。
- `ElLoading` 同一窗口同时只保留一个服务式遮罩（重复 `Show` 返回现有句柄）；附加属性模式仅支持单个元素的布尔加载态。
- 浮层开关动画仅实现关闭淡出（`ClosingDuration` 默认 0，控件默认不启用）；进入动画留待后续统一动效规范。

## [v0.3] · M2 表单控件与校验体系（2026-12-23）

### 新增

- **校验引擎**：`ElForm` / `ElFormItem` + `ElFormRule`（Required / MinLength / MaxLength / Pattern / Min / Max / Message / Trigger / Validator / AsyncValidator），支持 `Blur` / `Change` / `Submit` 触发过滤、`ElForm.Model` + `Prop` 点路径取值、嵌套表单、`Validate()` / `ValidateField()` / `ClearValidate()` / `ResetFields()` / `Submit()` 与 `Submitted` 事件。
- **校验状态联动**：`ElValidate.State` 改为可继承附加属性，新增冒泡路由事件 `ElValidate.ValidateRequestedEvent` / `RaiseValidateRequested`；输入控件模板通过触发器消费校验态（错误 / 成功 / 警告 / 校验中）切换边框色，C# 不解析颜色。
- **14 个控件类**：
  - 表单：`ElForm`、`ElFormItem`
  - 输入：`ElInput`（Text / Password / TextArea、Clearable、ShowPassword、MaxLength + 字数统计、PrefixIcon / SuffixIcon、Readonly、Size、IME 组合延迟 Change）、`ElInputNumber`（Min / Max / Step / StepStrictly / Precision / ControlsPosition / Increase / Decrease / 键盘与提交还原）
  - 选择：`ElRadio` / `ElRadioButton` / `ElRadioGroup`、`ElCheckbox` / `ElCheckboxButton` / `ElCheckboxGroup`、`ElSwitch`（含 `IsIndeterminate` 半选、组布局面板与选中值同步）
  - 下拉：`ElSelect`（单选 / 多选标签 / Filterable / Remote + RemoteMethod / 分组 / 自定义 OptionTemplate / Clearable / ItemsSource + DisplayMemberPath + ValueMemberPath / 500 项虚拟化），下拉统一走 `OverlayManager` 并支持 `MatchTargetWidth` 与翻转
  - 数值：`ElSlider`、`ElRate`（AllowHalf / ShowScore / ScoreText / 键盘与鼠标操作）
- **令牌**：`ElComponentTokens` 新增 M2 组件令牌（Form / FormItem / Input / InputNumber / Radio / Checkbox / Switch / Select / Slider / Rate），尺寸类全部三档成组。
- **Demo**：新增 Form / Input / Choice / Select / SliderRate 五页，含完整登录与注册示例、XAML 用法片段、ElSelect 下拉展开截图步骤。
- **文档**：`docs/COMPARISON.md` 补充 M2 控件对照与差异；`docs/STANDARDS.md` 增补 M2 约定与守卫说明。
- **测试**：294 条全绿（M1 基线 211 → 净增 83），新增 3 个守卫：控件 C# 不得解析校验颜色、`ElSelect` 必须走 `OverlayManager`、表单输入控件模板必须绑定 `ElValidate.State`。
- **截图基线**：65 张（新增 16 张，覆盖五页浅色 / 深色 / 紧凑与 ElSelect 下拉展开）。

### 变更（破坏性）

- 无破坏性公共 API 变更；`ElValidate.State` 改为继承附加属性、`OverlayOptions.MatchTargetWidth` 与 `IElFormControl` 等均为新增能力。

### 修复

- `OverlayLayer` 在 `MatchTargetWidth` 下于 `LayoutUpdated` 内反复以不同约束 `Measure` 内容，导致含列表类内容的浮层陷入布局死循环 → 新增 `OverlayLayerPanel.MeasureWidth` 附加属性统一测量约束，并缓存测量约束 / 仅在测量失效时重测。
- `ElInput` / `ElSelect` 占位符未渲染 → 模板增加独立 `PART_Placeholder`，按 `HasText` / `HasSelection` / `HasFilterText` 切换可见性。
- 模板内给 `el:ElIcon` 写内联 `Style` 会覆盖隐式样式导致图标模板与尺寸丢失（复选框勾选、密码切换、选择器箭头、评分星星不可见）→ 改为 `Path` + 内联样式，保留模板触发器能力。
- `ElInputNumber` 的键盘步进在 `TextBox` 上被类处理吞掉 → 改为监听 `PreviewKeyDown`。
- `ElInputNumber` / `ElSlider` 值归一化时 `ValueChanged` 触发两次 → 归一化后提前返回，确保单次事件。

### 已知取舍

- 文本域复用 `ElInput Type="TextArea"`，未单独提供 `rows` / `autosize` 属性，最小高度由三档令牌控制。
- `ElSelect` 本地搜索按 Label 包含匹配，未暴露自定义 `filter-method` 委托；远程搜索通过 `RemoteMethod` 提供。
- `ElSlider` 仅支持单值，不含范围滑块 / 竖向 / 刻度点；`ElRate` 颜色与星形尺寸仅通过令牌控制，未暴露逐项颜色属性。
- `ElCheckbox` 半选属性命名为 `IsIndeterminate`（避免隐藏 `ToggleButton.Indeterminate` 引发编译警告）。

## [v0.2] · M1 基础控件与流水线（2026-12-23）

### 新增

- **Size 三档统一机制**：控件 `Size`（`ElSize?`）与 `ElSizeScope.Size` 是同一条可继承依赖属性；`ElSizeScope.AddOwner(Type)` / `AddOwner(Type, bool affectsMeasure)` / `AddOwner(Type, PropertyChangedCallback)` 三种登记方式；`ElConfig.DefaultSize` 全局兜底。
- **控件脚手架** `tools/ElPlus.Scaffold`：一条命令生成控件三件套（`.cs` / `.xaml` / 测试）并完成 `Foundation.xaml` 注册。
- **20 个控件类**（19 个新增 + `ElIcon` 增强）：
  - 按钮与导航：`ElButton`、`ElLink`
  - 排版：`ElText`、`ElTitle`、`ElParagraph`（隐式样式，无模板）
  - 布局：`ElSpace`（纯 `Panel`，登记在守卫白名单）、`ElDivider`
  - 标记：`ElTag`、`ElBadge`、`ElAvatar`
  - 容器与反馈：`ElCard`、`ElAlert`、`ElEmpty`、`ElResult`
  - 状态：`ElProgress`（Line / Circle / Dashboard）、`ElSkeleton` + `ElSkeletonItem`（10 种 Variant）、`ElSegmented` + `ElSegmentedItem`（`Size` / `Block` / `Direction`）
- **`ElIcon` 增强**：`Size` 纳入三档（`ElIconSizeSmall/Default/Large`）、`IconSize` 显式像素（默认 `NaN` = 自动）、只读 `EffectiveSize`、`Spin` 代码起停且不可见停表（时长读 `ElIconSpinDuration`）。
- **Demo**：新增 Typography / Layout / BadgeAvatar / CardAlert / EmptyResult / Progress / Skeleton / Segmented 页，以及「组合样例 · 表单卡片 + 按钮组」(`CompositePage`)；导航加滚动容器。
- **文档**：`docs/COMPARISON.md` 骨架（Element Plus ↔ ElPlus 对照、差异与取舍、未交付清单）；`docs/STANDARDS.md` 增补 Size 三档、Selector 复用、隐式样式、`Opacity=0` 分层等约定。
- **测试**：211 条全绿（M0 基线 91 → 净增 120），含 `StandardsGuardTests` 守卫（令牌、三档成组、Size 触发器后缀、样式注册、无模板控件白名单）。
- **截图基线**：49 张（每页 × 浅色 / 深色 / 紧凑）。

### 变更（破坏性）

- `ElIcon.Size` 由 `double` 改为 `ElSize?`（走三档 / 作用域继承）；原像素用法改为 `IconSize="20"`（见 `docs/STANDARDS.md` §15）。

### 修复

- `ElAlert` 可关闭时的关闭图标被底色层 `Opacity="0"` 连带隐藏（`Opacity` 作用于整棵子树）→ 底色与图标分层；补测试断言「图标往上不存在 `Opacity <= 0` 的祖先」。
- `ElBadge.Value` 传入字符串数值（XAML 中 `Value="105"`）未按数字解析，导致 `Max`（`99+`）与 `ShowZero` 语义失效。
- `ElSpace` 在父面板尺寸不变时换行条件不成立（测试用例问题，非控件逻辑）。

### 已知取舍

- `ElProgress` 的 `indeterminate` / `striped` 动画、`ElSegmented` 的按下态、`ElButton` 的 `text` 布尔属性未复刻（见 `docs/COMPARISON.md` §4）。
- `ElSkeleton.Loading` 默认 `false`（有内容即显示内容），与 Element Plus 基础示例「不写 loading 也显示骨架」不同。

## [v0.1] · M0 地基（2026-12-22）

- 三级令牌（Primitives / 语义 / 组件）+ 调色板推导 + 主题引擎（差异写入、别名、原子应用）+ 5 套内置主题。
- `ElTheme`、`ElSizeScope`、`ElValidate`、`ElConfig`、`OverlayManager`（12 向定位 + 翻转 + 关闭策略 + 模态）。
- `ElIcon` + 293 个官方图标（构建期 SVG → Geometry）、Demo 四页、`--screenshot` 离屏截图、91 条测试、开发规范与守卫。
