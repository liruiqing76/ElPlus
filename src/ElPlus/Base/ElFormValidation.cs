using System.Collections;
using System.Globalization;
using System.Text.RegularExpressions;
using System.Windows;

namespace ElPlus;

/// <summary>表单校验触发时机，对应 Element Plus 校验规则的 <c>trigger</c>。</summary>
public enum ElFormTrigger
{
    /// <summary>失焦时校验。</summary>
    Blur,

    /// <summary>值变化时校验。</summary>
    Change,

    /// <summary>提交 / 表单级 <c>Validate()</c> 时校验（始终执行，不受触发器过滤）。</summary>
    Submit,

    /// <summary>失焦与值变化都校验（规则默认值）。</summary>
    All,
}

/// <summary>
/// 单条表单校验规则。支持必填、长度、正则、数值范围与自定义同步 / 异步校验器。
/// <para>校验顺序：必填 → 长度 → 正则 → 数值范围 → 自定义同步 → 自定义异步；遇到第一条失败即返回该条消息。</para>
/// </summary>
public sealed class ElFormRule
{
    /// <summary>是否必填，默认 false；null、空字符串、空集合视为缺失。</summary>
    public bool Required { get; set; }

    /// <summary>最小长度（字符串按字符数、集合按元素个数），默认 null 不限制。</summary>
    public int? MinLength { get; set; }

    /// <summary>最大长度（字符串按字符数、集合按元素个数），默认 null 不限制。</summary>
    public int? MaxLength { get; set; }

    /// <summary>正则表达式（.NET 语法），默认 null 不校验。</summary>
    public string? Pattern { get; set; }

    /// <summary>数值下限（含），默认 null 不限制。</summary>
    public double? Min { get; set; }

    /// <summary>数值上限（含），默认 null 不限制。</summary>
    public double? Max { get; set; }

    /// <summary>失败提示文案；为 null 时按规则类型生成默认中文提示。</summary>
    public string? Message { get; set; }

    /// <summary>触发时机，默认 <see cref="ElFormTrigger.All"/>（失焦与变化都触发；提交时始终执行）。</summary>
    public ElFormTrigger Trigger { get; set; } = ElFormTrigger.All;

    /// <summary>自定义同步校验器：返回 null / 空字符串表示通过，否则返回错误提示。</summary>
    public Func<object?, string?>? Validator { get; set; }

    /// <summary>自定义异步校验器：返回 null / 空字符串表示通过，否则返回错误提示。</summary>
    public Func<object?, Task<string?>>? AsyncValidator { get; set; }

    /// <summary>创建一个必填规则。</summary>
    /// <param name="message">失败提示文案，可为 null 使用默认文案。</param>
    public static ElFormRule Require(string? message = null) => new() { Required = true, Message = message };
}

/// <summary>表单控件的值提供者：<see cref="ElFormItem"/> 通过它读取当前值并在重置时恢复初始值。</summary>
public interface IElFormControl
{
    /// <summary>读取用于校验 / 提交的当前值。</summary>
    object? GetFormValue();

    /// <summary>恢复到首次加载时记录的初始值（供 <see cref="ElForm.ResetFields"/> 调用）。</summary>
    void ResetFormValue();
}

/// <summary>校验请求事件参数：携带触发时机（Blur / Change）。</summary>
public sealed class ElValidateRequestedEventArgs : RoutedEventArgs
{
    /// <summary>初始化事件参数。</summary>
    /// <param name="routedEvent">路由事件标识。</param>
    /// <param name="source">触发源。</param>
    public ElValidateRequestedEventArgs(RoutedEvent routedEvent, object source)
        : base(routedEvent, source)
    {
    }

    /// <summary>触发时机（Blur / Change）。</summary>
    public ElFormTrigger Trigger { get; init; }
}

/// <summary>表单整体校验结果：是否通过，以及按字段名（<see cref="ElFormItem.Prop"/>）索引的错误消息。</summary>
public sealed class ElFormValidateResult
{
    /// <summary>初始化校验结果。</summary>
    /// <param name="isValid">是否全部通过。</param>
    /// <param name="errors">字段名 → 错误消息。</param>
    public ElFormValidateResult(bool isValid, IReadOnlyDictionary<string, string> errors)
    {
        IsValid = isValid;
        Errors = errors;
    }

    /// <summary>是否全部字段通过校验。</summary>
    public bool IsValid { get; }

    /// <summary>未通过字段的错误消息（字段名 → 消息）；全部通过时为空字典。</summary>
    public IReadOnlyDictionary<string, string> Errors { get; }

    /// <summary>取指定字段的错误消息，没有错误时返回 null。</summary>
    /// <param name="prop">字段名（<see cref="ElFormItem.Prop"/>）。</param>
    public string? GetError(string prop)
    {
        ArgumentNullException.ThrowIfNull(prop);
        return Errors.TryGetValue(prop, out var message) ? message : null;
    }
}

/// <summary>表单提交完成事件参数。</summary>
public sealed class ElFormSubmitEventArgs : EventArgs
{
    /// <summary>初始化事件参数。</summary>
    /// <param name="result">本次提交的校验结果。</param>
    public ElFormSubmitEventArgs(ElFormValidateResult result)
    {
        ArgumentNullException.ThrowIfNull(result);
        Result = result;
    }

    /// <summary>本次提交的校验结果。</summary>
    public ElFormValidateResult Result { get; }

    /// <summary>是否校验通过。</summary>
    public bool IsValid => Result.IsValid;
}

/// <summary>表单值处理的内部辅助：空值判断、长度、数值转换、模型路径读取。</summary>
internal static class ElFormValueHelper
{
    public static readonly object NotFound = new();

    public static bool IsEmpty(object? value)
    {
        if (value is null)
        {
            return true;
        }

        if (value is string text)
        {
            return text.Length == 0;
        }

        if (value is ICollection collection)
        {
            return collection.Count == 0;
        }

        if (value is IEnumerable enumerable and not string)
        {
            var enumerator = enumerable.GetEnumerator();
            try
            {
                return !enumerator.MoveNext();
            }
            finally
            {
                (enumerator as IDisposable)?.Dispose();
            }
        }

        return false;
    }

    public static int? GetLength(object? value)
    {
        if (value is string text)
        {
            return text.Length;
        }

        if (value is ICollection collection)
        {
            return collection.Count;
        }

        if (value is IEnumerable enumerable and not string)
        {
            var count = 0;
            foreach (var _ in enumerable)
            {
                count++;
            }

            return count;
        }

        return null;
    }

    public static bool TryGetNumber(object? value, out double number)
    {
        switch (value)
        {
            case double d:
                number = d;
                return !double.IsNaN(d);
            case float f:
                number = f;
                return !double.IsNaN(f);
            case decimal m:
                number = (double)m;
                return true;
            case int i:
                number = i;
                return true;
            case long l:
                number = l;
                return true;
            case short s:
                number = s;
                return true;
            case byte b:
                number = b;
                return true;
            case string text:
                return double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out number);
            default:
                number = 0;
                return false;
        }
    }

    public static bool TryMatchPattern(string pattern, object? value, out bool matched)
    {
        matched = false;
        if (value is null)
        {
            return true;
        }

        var text = value as string ?? Convert.ToString(value, CultureInfo.InvariantCulture);
        if (text is null)
        {
            return true;
        }

        matched = Regex.IsMatch(text, pattern);
        return true;
    }

    public static object? ResolvePath(object? model, string? path)
    {
        if (model is null || string.IsNullOrWhiteSpace(path))
        {
            return NotFound;
        }

        object? current = model;
        foreach (var segment in path.Split('.'))
        {
            if (current is null)
            {
                return NotFound;
            }

            var property = current.GetType().GetProperty(segment);
            if (property is null)
            {
                return NotFound;
            }

            current = property.GetValue(current);
        }

        return current;
    }
}
