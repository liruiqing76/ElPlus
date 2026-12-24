# ElPlus

Element Plus 风格的 WPF 组件库：**行为 / API 对齐 Element Plus，底层用 WPF 原生机制重新实现**（不照搬 CSS/DOM）。
面向 .NET 9 / WPF，零第三方运行时依赖。

- 65+ 控件：按钮 / 表单 / 输入 / 选择 / 日期时间 / 浮层 / 反馈 / 表格 / 树 / 导航 / 数据展示
- 三级设计令牌 + 运行时主题切换（内置 Light / Dark / Compact / Rounded / HighContrast / Ocean / Violet，支持 JSON 导入导出）
- 浮层统一走 `OverlayManager`（基于窗口 `AdornerLayer`，不创建 `Popup` / `Window`）
- i18n（`ElLocale`：`zh-CN` / `en-US`，可自定义）与 `ElConfigScope` 局部配置作用域
- UI 自动化（AutomationPeer）覆盖输入、选择、日期、菜单、对话框、表格、标签页、树、分页等主要控件

## 三步接入

```powershell
dotnet add package ElPlus
```

```csharp
// App.xaml.cs
protected override void OnStartup(StartupEventArgs e)
{
    base.OnStartup(e);
    ElTheme.Apply();            // 1. 装载令牌与默认控件样式（Light）
    // ElConfig.DefaultLocale = ElLocale.EnUS;   // 可选：切换内置文案语言
}
```

```xml
<!-- 2. 任意 Window / UserControl 中直接使用 -->
<Window xmlns:el="clr-namespace:ElPlus;assembly=ElPlus">
    <StackPanel Margin="24">
        <el:ElButton Type="Primary" Content="保存" />
        <el:ElInput Text="{Binding Name}" Placeholder="请输入名称" />
    </StackPanel>
</Window>
```

## 主题与语言

```csharp
ElTheme.ApplyTheme("Dark");                  // 内置主题切换
ElTheme.SetPrimaryColor(ElPalette.FromHex("#722ED1"));

// 自定义主题：数据即主题
var brand = ElThemes.Light
    .WithPrimary(ElPalette.FromHex("#0E7C86"))
    .WithToken("ElCornerRadiusBase", 8d);
ElThemes.Register(brand);
ElTheme.ApplyTheme("brand");

// JSON 导入导出
var json = ElThemeSerializer.Serialize(brand);
ElThemes.Register(ElThemeSerializer.Deserialize(json));
```

```xml
<!-- 局部作用域：覆盖全局语言 / 主题，沿子树继承 -->
<StackPanel el:ElConfigScope.Locale="{x:Static el:ElLocale.EnUS}"
            el:ElConfigScope.Theme="{x:Static el:ElThemes.Compact}"
            el:ElSizeScope.Size="Small">
    <el:ElPagination Total="120" />
</StackPanel>
```

详见 [docs/THEMING.md](docs/THEMING.md)。

## 文档

| 文档 | 内容 |
|---|---|
| [docs/THEMING.md](docs/THEMING.md) | 如何做一套自己的主题（令牌体系、派生、JSON、局部作用域） |
| [docs/MIGRATION.md](docs/MIGRATION.md) | 0.x → 1.0 迁移与 API 冻结说明 |
| [docs/PERFORMANCE.md](docs/PERFORMANCE.md) | 性能基准与预算（主题切换、虚拟化表格 / 树） |
| [docs/BACKLOG.md](docs/BACKLOG.md) | 未交付清单（未实现组件、能力缺口、i18n / 可访问性 / 工程待办） |
| [docs/STANDARDS.md](docs/STANDARDS.md) | 开发规范（令牌、控件、测试、依赖、变更记录） |
| [docs/COMPARISON.md](docs/COMPARISON.md) | Element Plus ↔ ElPlus 对照表 |
| [docs/ROADMAP.md](docs/ROADMAP.md) | 路线图与里程碑 |
| [CHANGELOG.md](CHANGELOG.md) | 版本更新日志 |

## 本地构建与验证

```powershell
dotnet build ElPlus.sln                                   # 0 错误 0 警告
dotnet test tests\ElPlus.Tests\ElPlus.Tests.csproj        # 全部测试（含规范守卫与性能基准）
dotnet pack src\ElPlus\ElPlus.csproj -c Release           # 生成 NuGet 包（lib + XML 文档 + README + LICENSE）
dotnet run --project src\ElPlus.Demo                      # 运行文档站 / 示例应用
src\ElPlus.Demo\bin\Debug\net9.0-windows\ElPlus.Demo.exe --screenshot artifacts\shots
```

## 许可

- 代码：MIT，见 [LICENSE](LICENSE)。
- 图标：来自 [Element Plus Icons](https://github.com/element-plus/element-plus-icons)，MIT，见 [assets/icons/LICENSE](assets/icons/LICENSE)。
