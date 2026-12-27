using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Xml.Linq;

namespace ElPlus.Tests.Shared;

/// <summary>
/// 公共 API XML 文档守卫：反射枚举程序集的公共类型与公共成员，逐个到编译产物
/// <c>*.xml</c>（<c>GenerateDocumentationFile=true</c> 的产物）里找对应 <c>&lt;member&gt;</c> 条目。
/// <para>
/// 成员标识按 XML 文档 ID 的约定拼装：类型 <c>T:</c>、属性 <c>P:</c>、字段 <c>F:</c>、事件 <c>E:</c>、
/// 方法 / 构造函数 <c>M:</c>。索引器与带参方法允许 XML 条目带参数列表，故用「精确名或前缀」匹配。
/// </para>
/// </summary>
internal static class ElDocumentationGuard
{
    /// <summary>返回该程序集中缺少 XML 文档的公共成员标识（已排序，空列表表示全部覆盖）。</summary>
    public static IReadOnlyList<string> FindUndocumented(Assembly assembly)
    {
        var xmlPath = ResolveXmlPath(assembly);
        if (xmlPath is null)
        {
            throw new InvalidOperationException(
                $"找不到 {assembly.GetName().Name} 的 XML 文档文件（需 GenerateDocumentationFile=true，且测试输出目录含 *.xml）");
        }

        var documented = new HashSet<string>(StringComparer.Ordinal);
        foreach (var member in XDocument.Load(xmlPath).Descendants("member"))
        {
            var name = (string?)member.Attribute("name");
            if (name is null || name.Length == 0)
            {
                continue;
            }

            documented.Add(name);
        }

        var missing = new List<string>();
        foreach (var type in assembly.GetExportedTypes())
        {
            var typeName = DocTypeName(type);
            var typeId = "T:" + typeName;
            if (!documented.Contains(typeId))
            {
                missing.Add(typeId);
            }

            // 委托的方法由编译器生成，只要求类型本身有文档。
            if (typeof(Delegate).IsAssignableFrom(type))
            {
                continue;
            }

            foreach (var member in type.GetMembers(BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly))
            {
                if (member.MemberType is MemberTypes.NestedType)
                {
                    continue; // 已由 GetExportedTypes 覆盖
                }

                // 编译器生成的成员（record 的 Equals / GetHashCode / ToString、匿名类型等）不要求文档；
                // 枚举的 value__ 是运行时后备字段，不可见也不可文档化。
                if (member.GetCustomAttribute<CompilerGeneratedAttribute>() is not null
                    || member is FieldInfo { Name: "value__" })
                {
                    continue;
                }

                var id = DocMemberId(typeName, member);
                if (id is null)
                {
                    continue;
                }

                // record 位置属性（getter 由编译器生成）：文档写在 record 声明 / 主构造函数上，
                // 编译器不会为它们生成 P: 条目，不单独要求。
                if (member is PropertyInfo property
                    && (property.GetMethod?.GetCustomAttribute<CompilerGeneratedAttribute>() is not null
                        || property.SetMethod?.GetCustomAttribute<CompilerGeneratedAttribute>() is not null))
                {
                    continue;
                }

                var found = documented.Contains(id)
                    || documented.Any(name => name.StartsWith(id + "(", StringComparison.Ordinal));
                if (!found)
                {
                    missing.Add(id);
                }
            }
        }

        missing.Sort(StringComparer.Ordinal);
        return missing;
    }

    /// <summary>
    /// 定位 XML 文档文件：net9 下与程序集同目录；net48 的测试宿主会影子复制程序集到临时目录，
    /// 文档仍留在测试输出目录（<see cref="AppContext.BaseDirectory"/>），故依次尝试。
    /// </summary>
    private static string? ResolveXmlPath(Assembly assembly)
    {
        var fileName = assembly.GetName().Name + ".xml";
        var candidates = new[]
        {
            Path.ChangeExtension(assembly.Location, ".xml"),
            Path.Combine(AppContext.BaseDirectory, fileName),
        };

        return candidates.FirstOrDefault(File.Exists);
    }

    /// <summary>XML 文档 ID 中的类型名：嵌套类型用 <c>.</c> 分隔，泛型保留 <c>`n</c> 元数。</summary>
    private static string DocTypeName(Type type) => (type.FullName ?? type.Name).Replace('+', '.');

    private static string? DocMemberId(string typeName, MemberInfo member)
    {
        switch (member)
        {
            case PropertyInfo property:
                return "P:" + typeName + "." + property.Name;
            case FieldInfo field:
                return "F:" + typeName + "." + field.Name;
            case EventInfo @event:
                return "E:" + typeName + "." + @event.Name;
            case MethodInfo method:
                // 属性 / 事件访问器与运算符都有对应成员，不单独要求文档。
                if (method.IsSpecialName && !method.Name.StartsWith("op_", StringComparison.Ordinal))
                {
                    return null;
                }

                var name = method.IsConstructor ? "#ctor" : method.Name;
                if (method.IsGenericMethodDefinition)
                {
                    name += "``" + method.GetGenericArguments().Length;
                }

                return "M:" + typeName + "." + name;
            default:
                return null;
        }
    }
}
