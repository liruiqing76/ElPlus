using System.Reflection;
using System.Windows.Markup;

namespace ElPlus.Tests;

/// <summary>
/// 规范守卫：ElPlus.Wpf 必须注册稳定 XML 命名空间 <c>https://elplus.dev/wpf</c>，
/// 库内新增公开命名空间时须同步在 Properties/AssemblyInfo.cs 登记 XmlnsDefinition，
/// 否则用户 XAML 将被迫退回 clr-namespace 全路径（升级即破坏）。
/// </summary>
public class XamlNamespaceGuardTests
{
    [Fact]
    public void WpfAssembly_ShouldRegisterStableXmlns()
    {
        var assembly = typeof(ElPlus.ElButton).Assembly;
        var stable = assembly.GetCustomAttributes<XmlnsDefinitionAttribute>()
            .Where(d => d.XmlNamespace == "https://elplus.dev/wpf")
            .Select(d => d.ClrNamespace)
            .ToHashSet(StringComparer.Ordinal);

        Assert.Contains("ElPlus", stable);
        Assert.Contains("ElPlus.Icons", stable);
    }

    [Fact]
    public void WpfAssembly_ShouldDeclareElPrefix()
    {
        var assembly = typeof(ElPlus.ElButton).Assembly;
        Assert.Contains(
            assembly.GetCustomAttributes<XmlnsPrefixAttribute>(),
            p => p.XmlNamespace == "https://elplus.dev/wpf" && p.Prefix == "el");
    }
}
