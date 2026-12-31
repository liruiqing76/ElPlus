# 如何做一套自己的主题

ElPlus 的主题是**数据**，不是代码：一套主题就是一个 `ElThemeDefinition` 对象（或一份 JSON），
控件模板里不出现任何颜色字面量，全部通过 `{DynamicResource ...}` 引用令牌。

## 1. 令牌体系（三级）

| 级别 | 位置 | 示例 | 作用 |
|---|---|---|---|
| 一级 · Primitive | `Themes/Primitives.xaml` | `ElFontSizeBase`、`ElCornerRadiusBase`、`ElControlHeightDefault`、`ElShadowBase` | 与主题无关的设计尺子 |
| 二级 · Semantic | `ElPalette` 由种子色推导 | `ElBrushPrimary`、`ElColorPrimaryLight3`、`ElBrushTextPrimary`、`ElBrushBorder` | 颜色语义 |
| 三级 · Component | `ElComponentTokens.cs` | `ElButtonHeightDefault`、`ElInputPadding`、`ElCardRadius` | 组件默认指向一 / 二级（`ElTokenRef.To`） |

- 组件令牌默认是别名（`ElTokenRef.To("ElControlHeightDefault")`），所以改一级令牌会自动带动组件；
- 只有需要脱离全局尺度的组件才直接写值；
- 覆盖时键名必须存在于上述两级，未知键会在应用主题时抛出异常（原子失败，不留半应用状态）。

## 2. 用代码派生主题

```csharp
// 以 Light 为底：换主色 + 覆盖圆角 / 控件高度 / 按钮内边距
var brand = ElThemes.Light
    .WithPrimary(ElPalette.FromHex("#0E7C86"))
    .WithSemanticColors(
        ElPalette.FromHex("#67C23A"),
        ElPalette.FromHex("#E6A23C"),
        ElPalette.FromHex("#F56C6C"),
        ElPalette.FromHex("#909399"))
    .WithToken("ElCornerRadiusBase", 8d)          // double
    .WithToken("ElButtonPaddingDefault", new Thickness(18, 0, 18, 0))
    .WithColor("Border", ElPalette.FromHex("#D0D7DE"))
    .WithColor("BgBase", ElPalette.FromHex("#101418"), ElThemeMode.Dark) // 仅深色模式生效
    .WithDescription("品牌主题：青蓝主色 + 8px 圆角");

ElThemes.Register(brand);
ElTheme.ApplyTheme("brand");
```

`With*` 全部返回新实例，原实例不变，可安全地缓存 / 复用基础主题。

### 覆盖令牌时数值类型的自动转换

`ElThemeEngine` 会按该令牌的默认值类型做校验与转换：

- 默认是 `CornerRadius` / `Thickness` 的令牌可以直接传 `double`（四边相同）；
- 默认是 `FontFamily` 的令牌可以传字体名 `string`；
- 其它类型必须匹配（如 `DropShadowEffect`、`Thickness`），否则抛 `InvalidOperationException`。

## 3. 内置主题与示例主题

| 名称 | 说明 |
|---|---|
| `Light` / `Dark` | Element Plus 默认浅色 / 深色 |
| `Compact` | 紧凑：控件 22 / 28 / 32，圆角 2px，字阶下调 |
| `Rounded` | 圆润：8px 圆角、控件 28 / 36 / 44、柔和投影 |
| `HighContrast` | 高对比：浅 / 深色各一套中性色覆盖 |
| `Ocean` | 海蓝：青蓝主色 `#0E7C86`、6px 圆角、控件 26 / 34 / 42 |
| `Violet` | 紫罗兰：品牌紫 `#722ED1`、10px 圆角、更宽按钮内边距 |
| `Fluent` | Windows 11 风格：主色 `#0067C0`、Segoe UI Variable 字体族、4px 圆角、控件 26 / 32 / 40 |
| `Midnight` | 子夜：深蓝夜色 `#0A0F1F`、靛蓝主色 `#6C8CFF`、8px 圆角、控件 26 / 34 / 42 |
| `Material` | Material 3：紫调主色 `#6750A4`、12px 圆角、控件 28 / 40 / 48、Roboto 字体族 |
| `Carbon` | IBM Carbon：权威蓝 `#0F62FE`、2px 锐角、IBM Plex Sans 字体族 |
| `Nord` | 北欧极地：灰蓝夜色 `#2E3440`、深蓝主色 `#5E81AC`、6px 圆角 |
| `Catppuccin` | 卡布奇诺：粉彩暗色 `#1E1E2E`、薰衣草蓝 `#7287FD`、10px 圆角 |

`ElThemes.BuiltIn` 为内置列表（当前 13 套）；`ElThemes.All` 包含运行时注册的自定义主题。

## 4. JSON 导入导出（`ElThemeSerializer`）

```csharp
var json = ElThemeSerializer.Serialize(brand);
File.WriteAllText("brand.json", json);

var loaded = ElThemeSerializer.Load("brand.json");
ElThemes.Register(loaded);
ElTheme.ApplyTheme(loaded.Name);
```

JSON 结构（省略未设置字段）：

```json
{
  "name": "Brand",
  "description": "品牌主题",
  "mode": "Light",
  "primary": "#0E7C86",
  "success": "#67C23A",
  "warning": "#E6A23C",
  "danger": "#F56C6C",
  "info": "#909399",
  "colors": { "Border": "#D0D7DE" },
  "modeColors": { "Dark": { "BgBase": "#101418" } },
  "tokens": {
    "ElCornerRadiusBase": 8,
    "ElButtonPaddingDefault": { "$type": "Thickness", "value": [18, 0, 18, 0] },
    "ElCardRadius": { "$type": "CornerRadius", "value": [8, 8, 8, 8] },
    "ElShadowBase": {
      "$type": "Shadow",
      "blur": 16, "depth": 4, "direction": 270, "opacity": 0.12, "color": "#000000"
    }
  },
  "styles": [ "pack://application:,,,/MyApp;component/Themes/Brand.xaml" ]
}
```

### 信任边界与异常契约

- 主题 JSON 视为**可信输入**：`styles` 中的样式字典会在 `ElTheme.Apply` 时交给 WPF 作为 XAML `ResourceDictionary` 加载（XAML 可实例化类型），不要反序列化来自不可信来源的主题 JSON。
- `Deserialize` 对 `styles` 仅接受相对 URI 或 `pack://` URI，拒绝 `http://` / `https://` / `file://` / 协议相对地址等；字段类型错误（如 `"name": 123`、`colors` 不是对象、令牌值不是数字 / 字符串 / 布尔或带 `$type` 的对象）统一抛 `FormatException`。
- `Save` / `Load` 的文件 IO 异常（文件不存在、无权限、磁盘错误等）按 .NET 原样抛出，XML 文档已逐项声明。

- 支持的令牌值类型：`double`、`bool`、`string`、`Thickness`、`CornerRadius`、`FontFamily`、`Color`、`DropShadowEffect`；
- `success / warning / danger / info` 必须四个一起提供；
- 非法 JSON、未知模式、非法颜色 / 数组长度会抛 `FormatException`。

## 5. 局部主题作用域（`ElConfigScope`）

```xml
<StackPanel el:ElConfigScope.Theme="{x:Static el:ElThemes.Compact}">
    <el:ElButton Content="紧凑按钮" />
</StackPanel>
```

实现方式：把解析后的主题令牌写入该元素的 `Resources`（子树内 `DynamicResource` 优先命中最近的资源字典），
清除后移除字典，子树回到应用级主题。注意这是**令牌级**局部覆盖：需要换模板变体的主题仍应使用 `StyleDictionaries`。

## 6. 换肤与语言

```csharp
// 语言：全局 / 局部
ElConfig.DefaultLocale = ElLocale.EnUS;
var custom = ElLocale.EnUS.With(("el.common.empty", "Nothing here"));

// 尺寸：全局 / 局部（继承式附加属性）
ElSizeScope.Default = ElSize.Small;

// 深色模式
ElTheme.Toggle();
```

```xml
<StackPanel el:ElConfigScope.Locale="{x:Static el:ElLocale.EnUS}" el:ElSizeScope.Size="Large">
    <el:ElPagination Total="120" Layout="total, prev, pager, next, jumper" />
</StackPanel>
```

### WinForms 本地化（`ElWinLocale`）

WinForms 与 WPF 共用 `ElPlus.Core` 的 `ElLocaleData`（8 套语言 × 193 个键），门面为 `ElWinLocale`：

```csharp
// 全局切换（未知标识回落到简体中文）
ElWinLocale.Apply("en-US");
ElWinLocale.Apply(ElWinLocale.JaJP);
ElWinLocale.Reset();                                  // 恢复 zh-CN

// 单键覆盖（返回新语言包，不影响内置语言包）
var custom = ElWinLocale.ZhCN.With(("el.common.empty", "空空如也"));

// 读取类型化文案
var empty = ElWinLocale.Current.EmptyText;            // “暂无数据” / “No Data”
var title = ElWinLocale.Current.CalendarYearMonth(2026, 12);
```

- 控件属性默认跟随 `ElWinLocale.Current`（空字符串 = 未显式设置），显式赋值后优先且不随语言切换变化。
- 语言切换触发 `ElWinLocale.Changed`，所有 `ElControlBase` 派生控件自动重绘；缓存了子控件文本的控件可覆写 `OnLocaleChanged` 刷新。
- `ElMessageBox` 的标题 / 按钮、`ElDialog` 的确认 / 取消按钮、`ElLoading.Show` 的默认文案、`ElFormItem` 的默认校验消息均取当前语言包；显式传入则优先。

## 7. 自定义模板变体（`StyleDictionaries`）

如果主题不仅要换令牌，还要换模板（例如卡片风格标签页），可追加一个样式字典 URI：

```csharp
var theme = ElThemes.Light.WithStyle(
    new Uri("pack://application:,,,/MyApp;component/Themes/MyVariant.xaml"));
```

字典会排在 `Foundation` 之后、令牌字典之前加载，因此同 `TargetType` 的隐式样式会覆盖默认样式。
