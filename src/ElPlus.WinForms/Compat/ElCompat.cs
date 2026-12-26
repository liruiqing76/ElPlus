using System.Runtime.CompilerServices;
// <summary>
// net48 多目标兼容层（P2-3）：attribute 桥接（IsExternalInit / CallerArgumentExpression）。
// ElMath / ElMathF / ElGuard 复用 ElPlus.Core 的定义（InternalsVisibleTo 已对 WinForms 开放 internal）。
// </summary>

#if NETFRAMEWORK
// C# 11 CallerArgumentExpression 在 net48 缺少特性定义，手写桥接
namespace System.Runtime.CompilerServices
{
    [AttributeUsage(AttributeTargets.Parameter, AllowMultiple = false, Inherited = false)]
    internal sealed class CallerArgumentExpressionAttribute : Attribute
    {
        public CallerArgumentExpressionAttribute(string parameterName) => ParameterName = parameterName;

        public string ParameterName { get; }
    }
}

// C# 9 init 访问器在 net48 缺少 IsExternalInit，手写桥接
namespace System.Runtime.CompilerServices
{
    internal static class IsExternalInit { }
}
#endif

#if NETFRAMEWORK
// PolySharp 对运行时引用型抑制特性不生成（net5+ 才有），net48 手写桥接
namespace System.Diagnostics.CodeAnalysis
{
    [AttributeUsage(AttributeTargets.Module | AttributeTargets.Class | AttributeTargets.Struct | AttributeTargets.Interface | AttributeTargets.Assembly | AttributeTargets.Method | AttributeTargets.Property | AttributeTargets.Constructor | AttributeTargets.Event, AllowMultiple = false, Inherited = false)]
    internal sealed class UnconditionalSuppressMessageAttribute : Attribute
    {
        public UnconditionalSuppressMessageAttribute(string category, string checkId)
        {
            Category = category;
            CheckId = checkId;
        }

        public string Category { get; }

        public string CheckId { get; }

        public string? Scope { get; set; }

        public string? Target { get; set; }

        public string? MessageId { get; set; }

        public string? Justification { get; set; }
    }
}
#endif
