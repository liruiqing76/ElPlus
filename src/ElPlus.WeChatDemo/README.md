# ElPlus.WeChatDemo · 微信风格示例应用

用 `ElPlus.Wpf` 搭建的 Windows 微信桌面端风格示例，定位为**示例项目**（不计入核心包、不纳入 NuGet 打包），用于实战验证客户端提效组件：

- 渠道导航栏（`ElTooltip` + `ElBadge` + 自定义 `RadioButton` 样式）
- 会话搜索（`ElInput`，`UpdateSourceTrigger=PropertyChanged`）与 `ICollectionView` 过滤
- 会话 / 联系人列表（`ElListBox` 默认模板，保留 `PART_Empty` 与虚拟化回收）
- 会话右键菜单（`ElContextMenu` 附加属性绑定 ViewModel 命令）
- 消息气泡列表（`ElScrollbar` + `ItemsControl` + `DataTemplateSelector`）
- 输入区（`TextBox` + `ElButton`，Enter 发送 / Ctrl+Enter 换行）
- 应用内提示与确认（`ElMessage` / `ElMessageBox.AlertAsync`，统一走 `OverlayManager`）

## 运行

```powershell
dotnet run --project src\ElPlus.WeChatDemo
```

启动时 `App.OnStartup` 依次调用 `ElTheme.Apply(this)` 与 `ElTheme.SetPrimaryColor(#07C160)`，加载 ElPlus 令牌 / 控件样式并切换为微信绿主色。

## 目录

| 路径 | 职责 |
|---|---|
| `App.xaml(.cs)` | 装载 ElPlus 主题、合并 `Styles/WeChat.xaml`、创建主窗口；支持 `--screenshot <目录>` |
| `MainWindow.xaml(.cs)` | 三栏聊天壳层；视图切换、消息滚动与交互事件 |
| `ViewModels/MainViewModel.cs` | 会话 / 联系人种子数据、搜索过滤视图 `SessionsView`、发送消息与会话置顶 |
| `Models/ChatModels.cs` | 示例数据模型（`ChatSession` / `ChatMessage` / `ContactItem`） |
| `Styles/WeChat.xaml` | 微信专有配色（深色导航栏、绿色气泡、头像色块）集中定义与两条示例按钮样式 |
| `MessageTemplateSelector.cs` | 时间分隔 / 他人 / 自己三类消息模板选择器 |

## 颜色与主题约定

- 通用背景、文字、边框、主色全部引用 ElPlus 语义令牌（`ElBrushBgPage`、`ElBrushTextPrimary`、`ElBrushBorderLighter`、`ElBrushPrimary` 等），并一律使用 `{DynamicResource ...}`。
- 仅微信专有配色（深色导航栏 `WcRail*`、气泡 `WcBubble*`、头像 `WcAvatar*`）集中定义在 `Styles/WeChat.xaml`，页面与 ViewModel 通过资源键引用，不在页面 / 代码里散落 `#hex`。
- `ElIcon` 不写内联 `Style`，由外层容器触发器控制可见性，确保走隐式默认样式。
- `ElListBox` 使用默认模板（`ElListBoxItemStyle` 作为 `ItemContainerStyle` 的 `BasedOn`），不覆盖模板，保留空态与虚拟化。

## 测试与截图

```powershell
# 基础测试（含 ViewModel 过滤 / 发送、XAML 令牌与默认模板守卫）
dotnet test tests\ElPlus.Tests\ElPlus.Tests.csproj --filter WeChatDemo

# 离屏截图（输出 wechat-light.png，用于人工核对视觉）
dotnet run --project src\ElPlus.WeChatDemo -- --screenshot artifacts\wechat-shots
```
