using System.Runtime.CompilerServices;
// <summary>
// net48 多目标兼容层（P2-3）：双目标统一调用点，net9 下纯转发。仅本程序集内部使用。
// </summary>

// net48 缺少 KeyValuePair 的 Deconstruct 扩展（.NET Core 2.0+ 才有）
namespace System.Collections.Generic
{
    internal static class KeyValuePairDeconstructExtensions
    {
        /// <summary>解构键值对。</summary>
        public static void Deconstruct<TKey, TValue>(this KeyValuePair<TKey, TValue> pair, out TKey key, out TValue value)
        {
            key = pair.Key;
            value = pair.Value;
        }
    }
}

namespace ElPlus
{
    /// <summary>钳制辅助：双目标统一的 Math.Clamp 替代（net48 无 Math.Clamp）。</summary>
    internal static class ElMath
    {
        /// <summary>把值钳制到 [min, max] 区间。</summary>
        public static T Clamp<T>(T value, T min, T max) where T : IComparable<T> =>
            value.CompareTo(min) < 0 ? min : value.CompareTo(max) > 0 ? max : value;
    }

    /// <summary>float 数学辅助：双目标统一的 MathF 替代（net48 无 MathF）。</summary>
    internal static class ElMathF
    {
        /// <summary>圆周率（float）。</summary>
        public const float PI = (float)Math.PI;

        /// <summary>正弦。</summary>
        public static float Sin(float x) => (float)Math.Sin(x);

        /// <summary>余弦。</summary>
        public static float Cos(float x) => (float)Math.Cos(x);

        /// <summary>平方根。</summary>
        public static float Sqrt(float x) => (float)Math.Sqrt(x);

        /// <summary>绝对值。</summary>
        public static float Abs(float x) => Math.Abs(x);

        /// <summary>反正切。</summary>
        public static float Atan(float x) => (float)Math.Atan(x);

        /// <summary>双参数反正切。</summary>
        public static float Atan2(float y, float x) => (float)Math.Atan2(y, x);

        /// <summary>取较小值。</summary>
        public static float Min(float a, float b) => Math.Min(a, b);

        /// <summary>取较大值。</summary>
        public static float Max(float a, float b) => Math.Max(a, b);
    }

    /// <summary>空值断言辅助：双目标统一的 ArgumentNullException.ThrowIfNull 替代。</summary>
    internal static class ElGuard
    {
        /// <summary>参数为 null 时抛出 <see cref="ArgumentNullException"/>。</summary>
        public static void ThrowIfNull(object? argument, [CallerArgumentExpression(nameof(argument))] string? paramName = null)
        {
            if (argument is null)
            {
                throw new ArgumentNullException(paramName);
            }
        }
    }

    /// <summary>字符串切分辅助：双目标统一的 TrimEntries 替代（net48 无该枚举值）。先按分隔符切分，再逐段 Trim，可选去空段。</summary>
    internal static class ElSplit
    {
        /// <summary>按分隔符切分并修剪每段空白；<paramref name="removeEmptyEntries"/> 为 true 时丢弃空段。</summary>
        public static string[] SplitTrim(string source, char[] separators, bool removeEmptyEntries = true)
        {
            var parts = source.Split(separators);
            var result = new string[parts.Length];
            for (var i = 0; i < parts.Length; i++)
            {
                result[i] = parts[i].Trim();
            }

            return removeEmptyEntries ? result.Where(p => p.Length > 0).ToArray() : result;
        }
    }
}

#if NETFRAMEWORK
// net48 缺少 System.Globalization.ISOWeek（.NET Core 3.0+ 才有）
namespace System.Globalization
{
    /// <summary>ISO 8601 周数辅助（net48 桥接实现）。</summary>
    internal static class ISOWeek
    {
        /// <summary>返回指定日期的 ISO 8601 周数。</summary>
        public static int GetWeekOfYear(DateTime date)
        {
            var day = date.Date;
            // 调整到该周的星期四（ISO 周以包含周四的年份为准）
            var thursday = day.AddDays(3 - ((int)day.DayOfWeek + 6) % 7);
            var jan1 = new DateTime(thursday.Year, 1, 1);
            return (thursday - jan1).Days / 7 + 1;
        }

        /// <summary>返回指定日期所属的 ISO 周年份。</summary>
        public static int GetYear(DateTime date)
        {
            var day = date.Date;
            var thursday = day.AddDays(3 - ((int)day.DayOfWeek + 6) % 7);
            return thursday.Year;
        }
    }
}

// net48 缺少 System.Collections.Generic.ReferenceEqualityComparer（.NET 5+ 才有）
namespace System.Collections.Generic
{
    /// <summary>引用相等比较器（net48 桥接实现）。</summary>
    internal sealed class ReferenceEqualityComparer : IEqualityComparer<object>
    {
        /// <summary>默认实例。</summary>
        public static ReferenceEqualityComparer Instance { get; } = new();

        private ReferenceEqualityComparer()
        {
        }

        /// <inheritdoc />
        public new bool Equals(object? x, object? y) => ReferenceEquals(x, y);

        /// <inheritdoc />
        public int GetHashCode(object? obj) => RuntimeHelpers.GetHashCode(obj);
    }
}
#endif
