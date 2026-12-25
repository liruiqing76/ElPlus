using System.Windows.Markup;

// 稳定 XML 命名空间：用户 XAML 用 xmlns:el="https://elplus.dev/wpf" 引入，
// 升级包 / 程序集不再要求改 clr-namespace 全路径（对照 HandyControl、WPF-UI 的做法）。
// 新增公开命名空间时必须在此同步登记（守卫测试：tests/ElPlus.Tests/XamlNamespaceGuardTests.cs）。
[assembly: XmlnsDefinition("https://elplus.dev/wpf", "ElPlus")]
[assembly: XmlnsDefinition("https://elplus.dev/wpf", "ElPlus.Icons")]
[assembly: XmlnsPrefix("https://elplus.dev/wpf", "el")]
