using ElPlus.Tests.Shared;

namespace ElPlus.WinForms.Tests;

/// <summary>
/// 公共 API 中文 XML 文档守卫（AGENTS.md 铁律 13）：反射枚举公共类型与公共成员，
/// 逐个校验编译产物 <c>*.xml</c> 中存在对应 <c>&lt;member&gt;</c> 条目。
/// 新增公共 API 漏写文档即红，无需依赖 CS1591（已豁免）。
/// </summary>
public class DocumentationGuardTests
{
    [Fact]
    public void WinForms_PublicApi_ShouldAllHaveXmlDocs()
    {
        var missing = ElDocumentationGuard.FindUndocumented(typeof(ElInput).Assembly);
        Assert.True(missing.Count == 0, "ElPlus.WinForms 缺少中文 XML 文档的公共成员：\n" + string.Join("\n", missing));
    }

    [Fact]
    public void Core_PublicApi_ShouldAllHaveXmlDocs()
    {
        var missing = ElDocumentationGuard.FindUndocumented(typeof(ElSize).Assembly);
        Assert.True(missing.Count == 0, "ElPlus.Core 缺少中文 XML 文档的公共成员：\n" + string.Join("\n", missing));
    }
}
