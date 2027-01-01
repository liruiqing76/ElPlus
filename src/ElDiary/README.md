# ElDiary（eDiary 1:1 复刻 · Qt 6 / C++17）

> 独立 CMake 项目（`src/ElDiary/`），用 `ElPlus.QtCpp` 组件库（仅依赖其 `ElPlusQt` 静态库）与 Qt 6 / C++17 实现的 eDiary 桌面日记本；日常迭代单独构建即可，不会全量构建 ElPlusQt Demo / 库测试。界面布局、配色、交互密度对齐本机 eDiary 4.4.4（2026-10-28）主窗口；数据使用**本地 SQLite 数据库**（`.db`，Qt 官方 `Qt6::Sql` / `QSQLITE` 驱动，零第三方依赖）存储，皮肤与菜单行为均使用自有实现，不读取或修改 eDiary 的加密 `.edf` 文件。

## 界面 1:1 对照

| eDiary 4.4.4 | ElDiary 实现 |
|---|---|
| 自绘标题栏（橙色 e 图标 + `eDiary - 我的日记本.db` + 最小化 / 最大化 / 关闭） | `DiaryTitleBar`（28px，拖动窗口 / 双击最大化 / 关闭前自动保存，脏状态显示 `*`） |
| 菜单栏 11 项：文件 / 编辑 / 视图 / 日记 / 插入 / 附件 / 格式 / 表格 / 收藏 / 工具 / 帮助 + 右侧「会员服务」 | `DiaryMenuBar`（22px，`ElDropdown` 浮层；文件 16 项、编辑 10 项、视图 14 项、日记 7 项、插入 11 项、附件 4 项、格式 32 项、表格 7 项、收藏 2 项、工具 11 项、帮助 2 项，全部命令均有真实实现） |
| 左侧 48px 导航栏（账号 / 首页 / 日记 / 文档 / 日历 + 底部 同步 / 设置 / 更多） | `DiaryNavRail`（`#006699` 蓝底，6 个页面 + 更多菜单） |
| 左侧 190px 面板：搜索框、迷你日历、标签列表、快捷条、目录树、底部滚动条 | `DiarySidebar`（`ElSearchBox` + `DiaryCalendarWidget`（农历日 / 节日 + 备忘圆点 + 悬停农历提示）+ `DiaryTagListWidget` + `DiaryTreeWidget`（年/月/日、文档图标、收藏 ★、双击重命名）） |
| 右侧：标签栏、标尺（1–21cm）、白色编辑页、右侧滚动条、底部附件栏（链接 / 批注 / 待办 / 标签 + 纸张 / 模板） | `DiaryEditorPane`（`DiaryTabBar` + `DiaryRuler` + `DiaryRichText` / `DiaryMarkdownEditor` / 只读分页视图 `DiaryPageView` + 大纲 `DiaryOutlineWidget` + `DiaryAttachBar` 真实计数，默认显示 `DiaryFormatBar`（样式 / 字体 / 字号下拉 + 可横向滚动的格式与编辑按钮）） |
| 状态栏：左侧提示 + 右侧「普通 \| 100% \| 已保存 \| 字数: N \| 行: L 列: C」 | `DiaryStatusBar`（28px，实时字数 / 行列 / 缩放 / 保存状态 / 加密提示） |
| 6 套皮肤：`Default` / `Dark` / `Warm` / `NeoStyle` / `Win10` / `Win98` | `DiarySkin` 调色板 + 映射到 ElPlus 主题（Light / Dark / Material / Fluent / HighContrast） |

## 功能（本地完整实现）

### 日记、文档与浏览
- 目录树按年 → 月 → 日组织，升序排列；支持新建、写今天的日记、克隆、重命名、删除（进回收站）、恢复 / 彻底删除、收藏、标签、移动为文档 / 移回日记。
- 搜索：侧栏即时搜索（空格分隔多关键词 AND、`|` 分隔 OR）+「编辑 -> 全局搜索」带上下文片段的结果列表。
- 工具：日记时光轴（全部日记倒序）、往年今日、我的收藏、待办汇总（可勾选回写原文的 Rich/Markdown 待办）、字数统计与年度柱状图（`ElChart`，年份切换）。
- 日历视图：6×7 月历显示每日前两条标题与备忘，单元格显示农历日 / 农历与公历节日（节日高亮），标题显示当前选中日期完整农历（干支年 + 月日），悬停显示农历提示；「添加备忘」新建备忘；「人生月历」打开出生日期 + 100 年 × 12 个月人生月历（可滚轮浏览、悬停查看已过 / 剩余月份、出生日期保存在配置中）；备忘支持标题、内容、日期时间、重复（不重复 / 每天 / 每周 / 每月 / 每年）、提前 N 分钟提醒、启用开关与删除。
- 文档视图：列表 / 卡片（3 列，摘要、标签、字数、MD 徽标）两种布局。

### 编辑
- **富文本（Word 风格能力）**：加粗 / 斜体 / 下划线 / 删除线 / 上标 / 下标 / 标题 H1–H4 / 正文 / 引用 / 代码块 / 左中右对齐 / 无序与有序列表 / 首行缩进 / 增加与减少缩进 / 单倍 / 1.5 倍 / 2 倍行距 / 字体（字体族 + 字号 + 粗斜下划线）/ 文字颜色 / 文字背景色 / 清除格式；插入日期、时间、日期时间、农历日期、超链接、图片、待办、代码块、符号 / 表情、分隔线、表格（增删行列）；粘贴为纯文本（Ctrl+Shift+V）；标题 / 正文 / 引用 / 代码块 / 对齐 / 列表 / 清除格式支持整段选区并再次执行切换；行距与首行缩进切换条目后保留；表格内 `Tab` / `Shift+Tab` 切换单元格（末格 `Tab` 自动追加一行）；图片支持双击打开图片编辑器（裁剪 / 涂鸦 / 撤销 / 旋转 / 缩放 / 保存回写）或右键调整显示宽度；插入链接使用「显示文字 + 链接地址」表单，`Ctrl+点击` / 双击链接打开；**代码块语法高亮**：富文本代码块自动探测语言并叠加关键字 / 类型 / 字符串 / 注释 / 数字 / 预处理指令配色（由 `ElRichText` 公共能力内置，动态附加格式，不写入文档内容，切换代码块 / 样式后自动刷新）；相对路径图片资源由 `elResolveDocumentImages` 统一解析。
- **Markdown 模式与代码高亮**：菜单或 `view.markdown` 一键切换，富文本与 Markdown 双向转换（标题、粗斜删除线、引用、列表、任务、表格、围栏代码、行内代码、图片、链接、双链 `[[标题]]`）；左侧 QPlainTextEdit 源码 + 右侧 `ElMarkdown` 实时预览（可关闭预览）；大纲面板实时提取标题并点击跳转；编辑增强：回车自动续写列表 / 任务 / 引用（空项回车退出列表）、有序列表自动递增、Tab 缩进与 Shift+Tab 反缩进选中行、插入代码块（```）、直接粘贴剪贴板图片；源码带行号、当前行高亮与 Markdown 语法高亮；**围栏代码块语法高亮**：源码编辑器与右侧预览 / 导出 HTML 均支持代码语法着色（14 种语言：通用、C/C++、C#、Java、JavaScript、TypeScript、Python、Rust、Go、SQL、Bash、HTML/XML、CSS、JSON；无语言标记时按代码内容自动探测，跨行块注释与 Python 三引号字符串状态跨行保持）；空选区点击格式按钮会自动把光标放入标记中间，再次执行可去包裹；多行标题 / 引用 / 列表 / 代码围栏可整段切换；富文本与 Markdown 往返保留围栏代码块与探测到的语言标记。
- **附件与图片编辑**：附件管理对话框统一管理链接 / 文件 / 图片 / 批注；插入文件会复制到 `<日记本>.attachments/<条目 id>/`；批注以列表存储；支持拖放图片、粘贴剪贴板图片、插入图片对话框；右键图片「浏览图片」打开独立图片查看器（缩放 / 旋转）；双击正文图片或右键「编辑图片...」打开图片编辑器（裁剪选区、涂鸦画笔与 4 色 / 6 档粗细、撤销 20 步、旋转 90°、滚轮缩放、保存回写原图并刷新文档资源）；编辑器内图片以相对路径保存并随日记本迁移，HTML 导出内嵌为 `data:` URI，迁移数据库与附件目录后 PDF / 图片导出仍正常。
- **阅读、打印与导出**：编辑器右键菜单提供剪切 / 复制 / 粘贴 / 粘贴为纯文本 / 全选、查找与替换、插入待办 / 日期时间、朗读文章（Windows SAPI，`System.Speech`）、在独立窗口中阅读、导出为 PDF / 图片、浏览图片、清除格式；文件菜单提供打印与打印预览（Qt PrintSupport，官方模块）、导出单篇为一张长图（PNG / JPEG）。
- **工具**：数学表达式计算（`+ - * / %` 与括号，支持全角括号与 `× ÷`）。
- **查找与替换**：`DiaryFindContent` 支持大小写敏感、查找上一个 / 下一个、替换、全部替换；搜索自动回绕并提示，全部替换可撤销，富文本与 Markdown 模式均可用；`F3` / `Shift+F3` 快速跳转。
- **格式工具栏（默认显示）**：左侧固定「样式 / 字体 / 字号」三个下拉——样式（正文 / 标题 1–4 / 引用 / 代码块 + 自定义样式）、字体（微软雅黑 / 宋体 / 黑体 / 楷体 / 仿宋 / 等线 / Arial / Times New Roman / Consolas / Courier New，随光标位置同步）、字号（初号 / 小初 / 一号 / 小一 / 二号 / 小二 / 三号 / 小三 / 四号 / 小四 / 五号 / 小五 / 六号 / 小六 / 七号 / 八号 共 16 档 Word 中文号数，默认小四 12pt）；按钮区含 A+ / A-（按 Word 中文号数档位逐档增大 / 减小：八号 5pt → 初号 42pt）、插入图片 / 表情 / 待办、剪切 / 复制 / 粘贴、撤销 / 重做、B/I/U/S、左中右对齐、无序 / 有序列表、引用 / 代码 / 颜色 / 高亮 / 格式刷 / 简繁转换 / 清除格式；Markdown 模式下自动禁用字体与字号下拉；工具栏支持横向滚轮滚动，可通过 `视图 -> 显示格式工具栏`（`view.toolbar`）或设置页开关隐藏 / 显示。
- **样式与格式刷**：格式工具栏左侧样式下拉（正文 / 标题 1–4 / 引用 / 代码块 + 自定义样式），富文本整段重置应用（标题级别 / 字号比例 / 粗细斜体下划线删除线 / 颜色 / 行距 / 对齐 / 引用缩进 / 代码字体与背景），Markdown 模式映射标题 / 引用 / 代码块；格式刷单次与连续模式（再次点击或 `Esc` 取消），捕获字符与段落格式并可应用到选区 / 光标所在词组；`工具 -> 样式管理` 可查看 / 新建 / 编辑 / 删除自定义样式（内置样式受保护）。
- **简繁转换**：`格式 -> 转为繁体 / 转为简体` 或右键菜单；富文本与 Markdown 均支持选区转换（无选区时转换整篇），保留字符格式，可连续撤销；词表来自 OpenCC 单字一对一首选映射（简→繁 2601 对、繁→简 2929 对，零第三方运行时依赖）。
- **Word 分页视图**：`视图 -> Word 分页视图` 或 `Ctrl+Shift+P` 切换只读 A4 分页视图（794×1123 逻辑像素、正文区 666×995、自动分页、纸张底色 / 横线 / 方格 / 点阵 / 信纸纹理、页码与阴影）；支持滚轮 / 翻页、`Ctrl+滚轮` 与状态栏缩放同步、双击页面或 `Esc` / 再次执行命令返回编辑。
- **纸纹与缩放**：6 种内置纸张（白色 / 护眼暖纸 / 横线纸 / 方格纸 / 点阵纸 / 信纸）+ `纸张管理` 自定义名称 / 类型 / 行距 / 底色 / 线色、实时预览、应用与设为默认（内置纸张受保护）；纸张按条目记录（SQLite `entries.paper` 列，旧库自动补列兼容），未设置时跟随默认纸张；护眼纸张快捷切换、`Ctrl+滚轮` 缩放 50%–200%、格式工具栏开关。
- **模板与宏**：10 个内置模板（空白日记 / 工作日志 / 旅行日记 / 感恩日记 / 学习笔记 / 周计划 / 读书笔记 / 会议纪要 / 运动健身 / 心情记录）+ `模板管理` 新建 / 编辑 / 删除 / 插入 / 设为默认；模板内容支持 `{{date}}` / `{{time}}` / `{{datetime}}` / `{{year}}` / `{{month}}` / `{{day}}` / `{{weekday}}` / `{{lunar}}` / `{{lunarDate}}` / `{{ganzhi}}` / `{{zodiac}}` / `{{notebook}}` / `{{title}}` / `{{tags}}` / `{{weather}}` / `{{quote}}` 及中文别名，插入时展开。
- **自定义工具栏**：`视图 -> 自定义工具栏...`（工具菜单同入口）可勾选全部 38 个可选命令并恢复默认；默认显示 27 个按钮（含字体字号调节、插入图片 / 表情 / 待办、剪切 / 复制 / 粘贴 / 撤销 / 重做与全部常用格式命令），配置保存在 `eldiary-config.json`（`configVersion: 2`）；v1 旧配置升级时自动忽略旧的隐藏状态与旧命令列表，避免升级后编辑器仍看不到工具栏。
- **自动标题**：开启后「无标题」条目用正文首行自动命名；`Alt+1..4` 设置标题级别。

### 数据与安全
- **SQLite 本地存储**：标准 SQLite 数据库文件（`.db`，`SQLite format 3` 文件头；Qt 官方 `Qt6::Sql` 的 `QSQLITE` 驱动），`meta` / `entries` / `attachments` / `memos` / `tags` 五张表，事务写入；默认路径 `<程序目录>/data/我的日记本.db`；同时兼容读取旧版 `ELDIARY-EDF 1/2`（JSON / 加密文本）文件，再次保存即迁移为 SQLite。
- **访问密码（字段级加密）**：设置页 / 账号页可设置、修改、清除密码；启用后以随机盐 + 4096 轮 SHA-256 派生密钥，对日记标题 / 正文 / 标签、附件名称与目标、备忘标题与正文等字段加密（`E1:` 前缀 + 流加密 Base64）后写入 SQLite，`meta` 仅存盐与校验值；无密码 / 错误密码时拒绝打开并给出明确提示（「日记本已加密，需要密码」/「密码错误或日记本已损坏」）；密码绝不写入配置文件。
- **自动保存与备份**：1 秒防抖 + 15 秒强制落盘自动保存，打字时的 HTML 同步 / 大纲 / 附件栏刷新合并为 160ms 一次；每次保存前轮换生成 `.bak` / `.bak1` / `.bak2`（首次保存 / 手动保存 / 至少间隔 300 秒才备份）；保存先写同目录临时数据库再 `QSaveFile` 原子替换，加载失败不破坏当前状态；切换条目记住光标与滚动位置；备份与恢复对话框列出备份并可一键恢复（恢复前另存 `.before-restore`）。
- **导入**：批量导入 `.txt` / `.md` / `.html`（文件名可带 `yyyy-MM-dd` 时间戳）、从 DayOne JSON 导入（数组或 `{entries:[...]}`）。
- **导出**：整本导出 HTML / TXT / Markdown / PDF（带目录、手动分页）；单篇导出 HTML / PDF，HTML 内嵌相对路径图片为 `data:` URI。
- **合并与分卷**：按年份导出分卷 `.db`（SQLite）；合并其他 `.db`（按条目 id 去重，较新的 `updated` 覆盖）。
- **文件夹同步**：配置同步文件夹（网盘映射目录 / 共享目录），手动「立即同步」或每 10 分钟自动同步；读取对方 `.db`（SQLite）按条目 id 合并双方较新版本后回写同步目录。纯本地文件同步，不依赖服务端（远程服务器功能不在需求范围内）。
- **配置持久化**：皮肤、自动保存、7 项设置开关、缩放、大纲 / 工具栏 / 侧栏显隐、同步文件夹、上次同步时间、窗口几何、自定义模板 / 纸张 / 样式、默认模板 / 默认纸张、自定义工具栏命令、人生月历出生日期、天气文案保存在数据目录 `eldiary-config.json`（写入 `configVersion: 2`；读取 v1 配置时迁移为默认显示工具栏并使用新默认命令列表）。
- **模板**：10 个内置模板（空白日记 / 工作日志 / 旅行日记 / 感恩日记 / 学习笔记 / 周计划 / 读书笔记 / 会议纪要 / 运动健身 / 心情记录），均支持模板宏，可在模板管理器中扩展自定义模板。
- **MCP 服务端（ElDiaryMcp）**：控制台 stdio JSON-RPC 2.0 服务端（读写 SQLite 日记本 `.db`，与 eDiary 4.4.4 的 MCP 能力对齐），无需 GUI；支持 `initialize` / `ping` / `tools/list` / `tools/call` / `resources/list` / `resources/read`，内置 11 个工具：`list_entries`、`read_entry`、`create_entry`、`update_entry`、`delete_entry`、`search_entries`、`list_tags`、`list_todos`、`stats`、`list_memos`、`create_memo`；支持加密日记本 `password` 参数、写入前自动备份、环境变量 `ELDIARY_MCP_FILE` 默认数据库文件与 `edf://local` 资源。
- **本地写作助手（离线）**：摘要、关键词、写作建议、本周 / 本月 / 今年总结；全部本地规则生成，不联网、不上传内容。

### 快捷键
`Ctrl+S` 保存、`Ctrl+Shift+S` 另存为、`Ctrl+N` 新建、`Ctrl+O` 打开、`Ctrl+F` 查找替换、`Ctrl+H` 查找替换、`Ctrl+Shift+F` 全局搜索、`F3` / `Shift+F3` 下一个 / 上一个、`Ctrl+B/I/U` 格式、`Ctrl+K` 插入链接、`Ctrl+E/L/R` 居中 / 左对齐 / 右对齐、`Ctrl+=/+/−/0` 放大 / 缩小 / 重置缩放、`Ctrl+Shift+P` 切换 Word 分页视图、`Ctrl+Shift+V` 纯文本粘贴、`Alt+1..4` 标题、`Ctrl+鼠标滚轮` 缩放、`F11` 全屏、`Esc` 取消格式刷 / 退出全屏 / 图片查看器。

### 示例数据
首次启动生成 32 篇示例日记（2023 × 19、2024 × 4、2025 × 7、2026 × 2）、1 条每年重复的日历备忘与收藏条目，首篇为与 eDiary 一致的「欢迎使用 eDiary!」富文本页。

## 页面

除主日记界面外，左侧导航提供 6 个页面：
- **首页**：统计卡（日记数 / 文档数 / 收藏数 / 总字数）、最近日记、往年今日。
- **文档**：全部有效日记列表 / 卡片视图，点击回到日记页打开。
- **日历**：6×7 月历 + 每日标题 + 备忘（`◆ 标题` 或圆点）+ 农历日 / 节日；标题显示选中日期完整农历；「＋ 添加备忘」与双击日期打开备忘表单；「人生月历」打开出生日期与 100 年 × 12 个月人生月历。
- **同步**：数据文件 / 同步文件夹 / 同步方式 / 冲突处理 / 自动同步 / 上次同步 / 状态；「立即同步」「选择同步文件夹」。
- **设置**：6 皮肤切换；7 个开关（自动保存 / 编辑器工具栏 / 自动填写标题 / 双击目录树重命名 / 记住列表样式 / Markdown 实时预览 / 暖纸背景）；设置 / 修改密码、选择同步文件夹、加密状态与快捷键提示。
- **账号**：本地账号信息、日记 / 文档 / 字数 / 收藏 / 回收站统计、加密状态、数据文件大小与路径、版本。

## 目录结构

```
src/ElDiary/
├── CMakeLists.txt        # 独立工程：找不到 ElPlusQt 时以 EXCLUDE_FROM_ALL 仅构建其静态库依赖；ElDiaryCore / ElDiaryUi 静态库 + ElDiary / ElDiaryMcp（Windows 自动 windeployqt）
├── tests/CMakeLists.txt  # test_diary / test_functional 两套 QtTest（ELDIARY_BUILD_TESTS 顶层默认 ON）
├── DiaryModel.h/.cpp     # 数据模型 v2：条目（含 paper 列）/ 标签 / 附件 / 备忘 / Markdown 转换 / SQLite 存储与字段级加密 / 备份 / 合并分卷 / 统计 / 导入导出 / PDF
├── DiarySkin.h/.cpp      # 6 套皮肤配色 + ElTheme 主题映射
├── DiaryLunar.h/.cpp     # 农历转换 / 节日 / 干支 / 生肖 / 模板农历宏 / 年龄月数（1900–2100）
├── DiaryChinese.h/.cpp   # 简繁单字映射（OpenCC 表生成，零第三方依赖）
├── DiaryExtras.h/.cpp    # 模板 / 纸张 / 样式 / 工具栏命令默认数据、每日一句、模板宏展开、纸纹平铺渲染
├── DiaryWidgets.h/.cpp   # 标题栏 / 菜单栏 / 导航栏 / 日历 / 标签 / 目录树 / 标签栏 / 标尺 / 富文本 / 格式栏 / 附件栏 / 状态栏 / 编辑区 / 侧栏
├── DiaryDialogs.h/.cpp   # 行列表 / 输入密码 / 查找替换 / 附件管理 / 统计图表 / 本地 AI / 大纲 / Markdown 编辑器 / 备忘表单 / 独立阅读窗 / 图片查看器
├── DiaryPages.h/.cpp     # 首页 / 文档 / 日历 / 同步 / 设置 / 账号 + 模板与皮肤选择器（日历含农历 / 人生月历入口）
├── DiaryTools.h/.cpp     # 人生月历 / 图片编辑器 / Word 分页视图 / 模板管理器 / 纸张管理器与预览 / 样式管理器 / 自定义工具栏
├── DiaryWindow.h/.cpp    # 主窗口：布局、全部菜单命令、对话框、自动保存与备份、文件夹同步、配置持久化、右键菜单、拖放、快捷键
├── DiaryMemory.h/.cpp    # 进程内存统计 / 像素缓存预算（16 MB）/ Windows Job Object 内存硬上限
├── DiaryMcp.cpp          # ElDiaryMcp：stdio MCP 服务端（11 个工具读写 SQLite .db）
├── main.cpp              # 入口与 --screenshot / --data / --skin / --memory-limit-mb 参数
└── tests/
    ├── test_diary.cpp      # 24 个 QtTest 函数（22 个用例 + init/initTestCase）
    └── test_functional.cpp # 6 个功能测试函数（4 个真实鼠标 / 键盘操作流 + init/initTestCase）
```

## 构建与运行

在仓库根目录（本机 Qt 6.8.3 + MinGW 13.1 + Ninja）：

```bash
export PATH="/c/Qt/6.8.3/mingw_64/bin:/c/Qt/Tools/mingw1310_64/bin:$PATH"
cmake -S src/ElDiary -B src/ElDiary/build -G Ninja -DCMAKE_BUILD_TYPE=Debug \
  -DCMAKE_PREFIX_PATH=C:/Qt/6.8.3/mingw_64 \
  -DCMAKE_CXX_COMPILER=C:/Qt/Tools/mingw1310_64/bin/g++.exe
cmake --build src/ElDiary/build --target ElDiary
src/ElDiary/build/ElDiary.exe
```

独立配置时 ElDiary 只以 `EXCLUDE_FROM_ALL` 构建所依赖的 `ElPlusQt` 静态库（自动关闭 `ELPLUS_QT_BUILD_DEMO` / `ELPLUS_QT_BUILD_TESTS`），不会构建 ElPlusQt Demo 与库测试；直接 `cmake --build src/ElDiary/build` 默认还会构建 `ElDiaryMcp` 与两套 ElDiary 测试（可用 `-DELDIARY_BUILD_TESTS=OFF` 关闭）。

发布用 Release（去掉调试符号，体积远小于 Debug）可执行程序：

```bash
cmake -S src/ElDiary -B src/ElDiary/build-release -G Ninja -DCMAKE_BUILD_TYPE=Release   -DCMAKE_PREFIX_PATH=C:/Qt/6.8.3/mingw_64   -DCMAKE_CXX_COMPILER=C:/Qt/Tools/mingw1310_64/bin/g++.exe   -DCMAKE_EXE_LINKER_FLAGS=-s -DELDIARY_BUILD_TESTS=OFF
cmake --build src/ElDiary/build-release --target ElDiary ElDiaryMcp
src/ElDiary/build-release/ElDiary.exe
```

Debug 构建的 `ElDiary.exe` 含完整调试信息（约 60 MB）属于正常现象；Release 剥离符号后 `.exe` 本体很小，目录中其余体积来自 `windeployqt` 自动部署的 Qt 运行时 DLL（`Qt6Core/Gui/Widgets/Svg/Sql/PrintSupport` 等），分发时整个 `src/ElDiary/build-release` 目录一起打包即可。

CMake 选项：`ELDIARY_BUILD_TESTS` 顶层独立构建默认 ON、作为子工程引入时默认 OFF；`ELPLUS_QTCPP_DIR` 默认自动探测 `../ElPlus.QtCpp`（位于 ElPlus 仓库 `src/ElDiary`）或 `../ElPlus/src/ElPlus.QtCpp`（位于 `D:\code\ElDiary` 等仓库外目录），也可用 `-DELPLUS_QTCPP_DIR=...` 覆盖。ElDiary 应用额外使用 Qt 官方模块 `Qt6::Sql`（SQLite 存储，`ElDiaryCore`）与 `Qt6::PrintSupport`（打印，`ElDiaryUi`），不影响 `ElPlusQt` 库的 Core / Gui / Widgets / Svg 依赖；Windows 构建自动部署 `sqldrivers/qsqlite.dll`。

常用参数：

```bash
ElDiary.exe --skin Dark                 # 以指定皮肤启动（Default/Dark/Warm/NeoStyle/Win10/Win98）
ElDiary.exe --data D:/diary/我的日记本.db
ElDiary.exe --memory-limit-mb 100                 # 可选：Windows Job Object 硬限制进程提交内存为 100 MB（也可用 --memory-limit-mb=100 或环境变量 ELDIARY_MEMORY_LIMIT_MB=100）
ElDiary.exe --screenshot artifacts/ediary-shots   # 离屏生成 13 张基线截图
```

离屏截图需要设置 `QT_QPA_PLATFORM=offscreen`（程序会在离屏模式下自动设置 `QT_QPA_FONTDIR=C:/Windows/Fonts`）。

**内存预算与上限**：启动时默认把 Qt 像素缓存限制为 16 MB（`configureMemoryBudget`），实测 Release 启动工作集约 37 MB / 私有约 17 MB，完整功能测试峰值约 42 MB，正常使用低于 100 MB；`--memory-limit-mb 100` 通过 Windows Job Object（`JOB_OBJECT_LIMIT_PROCESS_MEMORY | JOB_OBJECT_LIMIT_JOB_MEMORY`）设置进程提交内存硬上限，超限时内存分配会失败（因此默认不强制开启，避免插入超大图片 / 导出大文件时直接退出）；`test_functional` 用例会同时验证实际用量 ≤ 100 MB 与硬上限生效。

## 测试

```bash
cmake -S src/ElDiary -B src/ElDiary/build -G Ninja -DCMAKE_BUILD_TYPE=Debug \
  -DCMAKE_PREFIX_PATH=C:/Qt/6.8.3/mingw_64 \
  -DCMAKE_CXX_COMPILER=C:/Qt/Tools/mingw1310_64/bin/g++.exe
cmake --build src/ElDiary/build --target test_diary test_functional
export QT_QPA_PLATFORM=offscreen QT_QPA_FONTDIR=C:/Windows/Fonts
src/ElDiary/build/tests/test_diary.exe
src/ElDiary/build/tests/test_functional.exe     # 真实鼠标 / 键盘功能流 + 100 MB 内存守卫
# 或 ElDiary 全量（仅 2 套 ElDiary 测试，不含库测试）：
ctest --test-dir src/ElDiary/build --output-on-failure
```

> 库本身（`test_core` / `test_widgets` / `test_behavior`）仍在 `src/ElPlus.QtCpp/build` 用 `ctest --test-dir src/ElPlus.QtCpp/build --output-on-failure` 运行。

`tests/test_diary.cpp` 共 24 个 QtTest 函数（22 个用例 + init/initTestCase）：示例数据计数、SQLite 数据库往返（校验 `SQLite format 3` 文件头、表结构、条目与标签一致）与旧版 `ELDIARY-EDF` 兼容读取、条目增删改 / 回收站、搜索 / 标签 / 导出、皮肤配色与主题映射、日历与目录树交互、模板 / 皮肤选择器、窗口加载与布局、条目操作与保存、搜索 / 页面 / 皮肤切换、格式化 / 模板 / 菜单命令、加密与密码（明文 SQLite / 字段级加密 SQLite 文件不出现明文正文 / 错误密码 / 清除密码）、附件与备忘重复规则、Markdown 互转与字数统计、备份 / 恢复 / 合并 / 分卷 / DayOne / 批量导入 / PDF、辅助对话框组件（行列表 / 备忘表单 / 大纲 / Markdown 编辑器 / 统计 / AI / 附件管理 / 输入 / 查找）、窗口高级功能（Markdown 模式切换、大纲、链接 / 批注 / 文件附件、备忘、文档模式、备份、合并、分卷、导入、文件夹同步含远端合并、导出 MD / PDF、搜索、右键菜单、设置命令、加密保存与重载、配置持久化）、编辑器能力（字体 / 文字颜色 / 背景色 / 上标 / 缩进 / 行距 / 日期时间 / 代码块 / 粘贴纯文本 / 导出 PNG / 数学表达式 / Markdown 回车续行与 Tab 缩进）、商用编辑区回归（行距 / 缩进切换条目后保留、整段格式与切换、查找替换区分大小写 / 回绕 / 反向 / 可撤销全部替换、表格 Tab 切换与末格加行、图片相对路径 / 宽度调整 / HTML 内嵌 / 迁移后 PDF 与 PNG 导出、Markdown 行号与语法高亮 / 代码块语法高亮（显式语言、无语言自动探测、跨行块注释、预览与导出 HTML、往返转换、富文本动态高亮与关闭还原）/ 空选区格式落点 / 图片预览、光标位置记忆与自动保存）、农历 / 简繁 / 部件（`lunarChineseAndWidgets`：农历已知春节 / 除夕 / 闰月 / 干支生肖 / 年龄月数、OpenCC 简繁转换、模板宏与中文别名、内置模板 / 纸张 / 样式 / 工具栏数据、人生月历与面板输入、日历页人生月历按钮、模板 / 纸张 / 样式管理器、自定义工具栏、图片编辑器裁剪 / 涂鸦 / 撤销 / 旋转 / 保存）、工具栏默认显示 / 字体字号下拉 / A+ A- / 字号预设与 v1→v2 配置迁移、扩展功能与持久化（`windowExtrasPersistenceAndTools`：模板增删改默认与宏插入、纸张自定义 / 应用 / 默认 / 条目写入与内置保护、样式应用整段重置与自定义删除、工具栏命令白名单与回退、格式刷单次 / 连续与 `Esc` 取消、选区与整篇简繁转换、农历日期插入、Word 分页视图多页渲染 / 翻页 / 缩放 / 滚轮 / 返回编辑、Markdown 转换与样式映射、重开窗口后模板 / 纸张 / 样式 / 工具栏 / 出生日期 / 条目纸张恢复、v1 旧配置迁移）、MCP 服务端（initialize / tools/list / 11 工具中的读写改删查 / 统计 / 加密密码 / 未知方法错误）。

`tests/test_functional.cpp` 共 6 个 QtTest 函数（4 个真实交互功能用例 + init/initTestCase），全部通过 `QTest::mouseClick` / `QTest::keyClicks` / `QTest::keyClick` 驱动真实控件：

- `navigationWritingAndToolbarFlow`：鼠标点击导航栏（首页 / 日历 / 日记）、点击「写今天的日记」、富文本键入、`Ctrl+A` 后点击工具栏加粗与 A+、`Ctrl+=` / `Ctrl+0` 缩放；
- `searchSaveAndReopenFlow`：`Ctrl+N` 新建、键入、`Ctrl+S` 保存、侧栏搜索框输入命中并点击打开、清空恢复，关闭后重开 SQLite 校验持久化；
- `markdownPreviewAndPageViewFlow`：切 Markdown、真实键盘输入源码、预览 HTML、工具栏斜体包裹、`Ctrl+Shift+P` 分页视图往返、切回富文本、导出 Markdown 与 PNG；
- `memoryStaysUnder100Mb`：连续新建 / 输入 / 切换主题 / 导出后断言工作集 / 私有内存 / 峰值工作集 ≤ 100 MB；Windows 下本套件启动时即对测试进程应用 100 MB Job Object 硬上限并校验生效。

## 截图基线（13 张，`artifacts/ediary-shots/`）

- 主界面 6 皮肤：`main-default.png`、`main-dark.png`、`main-warm.png`、`main-neostyle.png`、`main-win10.png`、`main-win98.png`
- 格式工具栏：`main-toolbar.png`
- 6 个页面：`page-home.png`、`page-docs.png`、`page-calendar.png`、`page-sync.png`、`page-settings.png`、`page-account.png`

## 已知取舍（未实现部分，明确不冒充已实现）

- **数据库格式**：本地数据使用标准 SQLite `.db`（不再使用自有 `ELDIARY-EDF 1/2` 文本格式写入，仅保留兼容读取）；不读取 / 修改 eDiary 用户已有的加密 `.edf` 文件。
- **远程服务器功能不在范围内**：用户已明确不需要远程服务器，官方账号登录、远程云同步（WebDAV / FTP / S3）、会员 / 增值服务、在线皮肤商店均不做；「会员服务」菜单仅说明本地版能力。跨设备迁移可使用本地「文件夹同步」（网盘映射目录 / 共享目录合并），数据不经过任何服务器。
- **AI 助手**：为本地离线规则实现（摘要 / 关键词 / 建议 / 周月年统计式总结），不调用在线大模型。
- **语音朗读**：仅 Windows 使用系统 SAPI（`System.Speech`）；其他平台提示不支持。
- **与 eDiary 仍非逐像素 / 逐功能等价的点**：WebDAV / FTP / S3 云同步与云账号、在线皮肤商店、VIP 会员仍不做（本地端已补齐农历与人生月历、纸纹管理器与模板宏、自定义工具栏、格式刷、样式下拉、简繁转换、Word 级分页视图、图片编辑器）。分页视图为只读分页预览 + 双击返回编辑，不是直接所见即所得的分页排版编辑器；简繁转换采用单字一对一首选映射（不处理词组级多候选与异体字全量映射）；图片编辑器支持裁剪 / 涂鸦 / 撤销 / 旋转 / 缩放并回写原图，不含滤镜 / 文字标注。
- **字体渲染**：离屏渲染在缺少字体目录时会退回内置字体，截图前请确保 `QT_QPA_FONTDIR` 指向系统字体目录。
