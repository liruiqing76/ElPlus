# ElDiary（eDiary 1:1 复刻 · Qt 6 / C++17）

> 用 `ElPlus.QtCpp` 组件库与 Qt 6 / C++17 实现的 eDiary 桌面日记本。界面布局、配色、交互密度对齐本机 eDiary 4.4.4（2026-10-28）主窗口；数据、皮肤与菜单行为均使用自有实现，不读取或修改 eDiary 的加密 `.edf` 文件。

## 界面 1:1 对照

| eDiary 4.4.4 | ElDiary 实现 |
|---|---|
| 自绘标题栏（橙色 e 图标 + `eDiary - 我的日记本.edf` + 最小化 / 最大化 / 关闭） | `DiaryTitleBar`（28px，拖动窗口 / 双击最大化 / 关闭前自动保存） |
| 菜单栏 11 项：文件 / 编辑 / 视图 / 日记 / 插入 / 附件 / 格式 / 表格 / 收藏 / 工具 / 帮助 + 右侧「会员服务」 | `DiaryMenuBar`（22px，`ElDropdown` 浮层，全部菜单项可执行） |
| 左侧 48px 导航栏（账号 / 首页 / 日记 / 文档 / 日历 + 底部 同步 / 设置 / 更多） | `DiaryNavRail`（`#006699` 蓝底，6 个页面 + 更多菜单） |
| 左侧 190px 面板：搜索框、迷你日历、标签列表、快捷条、目录树、底部滚动条 | `DiarySidebar`（`ElSearchBox` + `DiaryCalendarWidget` + `DiaryTagListWidget` + `DiaryTreeWidget`） |
| 右侧：标签栏、标尺（1–21cm）、白色编辑页、右侧滚动条、底部附件栏（链接 / 批注 / 待办 / 标签 + 纸张 / 模板） | `DiaryEditorPane`（`DiaryTabBar` + `DiaryRuler` + `DiaryRichText` + `DiaryAttachBar`，可选 `DiaryFormatBar`） |
| 状态栏：左侧提示 + 右侧「普通 \| 100% \| 已保存 \| 字数: N \| 行: L 列: C」 | `DiaryStatusBar`（28px，实时字数 / 行列 / 缩放 / 保存状态） |
| 6 套皮肤：`Default` / `Dark` / `Warm` / `NeoStyle` / `Win10` / `Win98` | `DiarySkin` 调色板 + 映射到 ElPlus 主题（Light / Dark / Material / Fluent / HighContrast） |

## 功能

- **日记本与条目**：目录树按年 → 月 → 日组织，升序排列；支持新建、写今天的日记、克隆、重命名、删除（进回收站）、恢复 / 彻底删除、收藏、标签、搜索（空格 AND、`|` OR）、文档视图、日历视图、往年今日。
- **富文本编辑**：加粗 / 斜体 / 下划线 / 删除线 / 标题 H1–H3 / 正文 / 对齐 / 无序与有序列表 / 清除格式；插入日期时间、链接、图片、待办、分隔线、表格（增删行列）；纸张风格（暖纸）；Ctrl+滚轮缩放 50%–200%；格式工具栏可切换显示。
- **导入导出**：导入 / 导出 HTML 与 TXT，单篇导出 HTML。
- **模板**：空白日记 / 工作日志 / 旅行日记 / 感恩日记 / 学习笔记。
- **存储**：自有 `.edf` 文本格式（首行 `ELDIARY-EDF 1`，其后为 UTF-8 JSON），默认路径 `<程序目录>/data/我的日记本.edf`；1 秒防抖自动保存，关闭窗口前保存。
- **快捷键**：`Ctrl+S` 保存、`Ctrl+N` 新建、`Ctrl+F` 查找、`Ctrl+B/I/U` 格式化、`F11` 全屏、`Esc` 退出全屏。
- **示例数据**：首次启动生成 32 篇示例日记（2023 × 19、2024 × 4、2025 × 7、2026 × 2），首篇为与 eDiary 一致的「欢迎使用 eDiary!」富文本页。

## 页面

除主日记界面外，左侧导航提供 6 个页面：**首页**（统计卡 / 最近日记 / 往年今日）、**文档**（全部有效日记列表）、**日历**（6×7 月历 + 每日前两条标题）、**同步**（本地模式说明 + 立即同步）、**设置**（6 皮肤切换 + 自动保存 / 格式工具栏开关）、**账号**（本地用户与数据路径）。

## 目录结构

```
src/ElPlus.QtCpp/diary/
├── CMakeLists.txt        # ElDiaryCore / ElDiaryUi 静态库 + ElDiary 可执行程序（Windows 自动 windeployqt）
├── DiaryModel.h/.cpp     # 数据模型、示例数据、搜索、统计、.edf 序列化、导入导出
├── DiarySkin.h/.cpp      # 6 套皮肤配色 + ElTheme 主题映射
├── DiaryWidgets.h/.cpp   # 标题栏 / 菜单栏 / 导航栏 / 日历 / 标签 / 目录树 / 标签栏 / 标尺 / 富文本 / 格式栏 / 附件栏 / 状态栏 / 编辑区 / 侧栏
├── DiaryPages.h/.cpp     # 首页 / 文档 / 日历 / 同步 / 设置 / 账号 + 模板与皮肤选择器
├── DiaryWindow.h/.cpp    # 主窗口：布局、菜单命令、对话框、自动保存、快捷键
└── main.cpp              # 入口与 --screenshot / --data / --skin 参数
```

## 构建与运行

在仓库根目录（本机 Qt 6.8.3 + MinGW 13.1 + Ninja）：

```bash
export PATH="/c/Qt/6.8.3/mingw_64/bin:/c/Qt/Tools/mingw1310_64/bin:$PATH"
cmake -S src/ElPlus.QtCpp -B src/ElPlus.QtCpp/build -G Ninja -DCMAKE_BUILD_TYPE=Debug \
  -DCMAKE_PREFIX_PATH=C:/Qt/6.8.3/mingw_64 \
  -DCMAKE_CXX_COMPILER=C:/Qt/Tools/mingw1310_64/bin/g++.exe \
  -DELPLUS_QT_BUILD_DEMO=ON
cmake --build src/ElPlus.QtCpp/build --target ElDiary
src/ElPlus.QtCpp/build/diary/ElDiary.exe
```

CMake 选项 `ELPLUS_QT_BUILD_DIARY` 默认在顶层构建开启；作为子工程引入时默认关闭。

常用参数：

```bash
ElDiary.exe --skin Dark                 # 以指定皮肤启动（Default/Dark/Warm/NeoStyle/Win10/Win98）
ElDiary.exe --data D:/diary/我的日记本.edf
ElDiary.exe --screenshot artifacts/ediary-shots   # 离屏生成 13 张基线截图
```

离屏截图需要设置 `QT_QPA_PLATFORM=offscreen`（程序会在离屏模式下自动设置 `QT_QPA_FONTDIR=C:/Windows/Fonts`）。

## 测试

```bash
cmake --build src/ElPlus.QtCpp/build --target test_diary
export QT_QPA_PLATFORM=offscreen QT_QPA_FONTDIR=C:/Windows/Fonts
src/ElPlus.QtCpp/build/tests/test_diary.exe
# 或全量：
ctest --test-dir src/ElPlus.QtCpp/build --output-on-failure
```

`tests/test_diary.cpp` 共 13 个 QtTest 函数（11 个用例 + init/cleanup）：示例数据计数、`.edf` 序列化往返、条目增删改 / 回收站、搜索 / 标签 / 导出、皮肤配色与主题映射、日历与目录树交互、模板 / 皮肤选择器、窗口加载与布局、条目操作与保存、搜索 / 页面 / 皮肤切换、格式化 / 模板 / 菜单命令。

## 截图基线（13 张，`artifacts/ediary-shots/`）

- 主界面 6 皮肤：`main-default.png`、`main-dark.png`、`main-warm.png`、`main-neostyle.png`、`main-win10.png`、`main-win98.png`
- 格式工具栏：`main-toolbar.png`
- 6 个页面：`page-home.png`、`page-docs.png`、`page-calendar.png`、`page-sync.png`、`page-settings.png`、`page-account.png`

## 已知取舍

- **`.edf` 格式**：自有 `ELDIARY-EDF 1` + JSON，不兼容 eDiary 的加密二进制 `.edf`，也不读取 / 修改用户已有日记数据。
- **云同步 / 会员**：无服务端，同步页为「本地模式」，状态栏显示「本地模式。(离线存储)」；「会员服务」菜单仅作提示。
- **高级功能**：AI 助手、PDF 导出、MCP、附件批注存储等未实现；图片以 HTML `<img>` 内嵌引用本地路径。
- **字体渲染**：离屏渲染在缺少字体目录时会退回内置字体，截图前请确保 `QT_QPA_FONTDIR` 指向系统字体目录。
