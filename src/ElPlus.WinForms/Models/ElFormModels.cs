namespace ElPlus.WinForms;

/// <summary>表单标签位置，对应 Element Plus <c>el-form</c> 的 <c>label-position</c>。</summary>
public enum ElFormLabelPosition
{
    /// <summary>标签在控件左侧并左对齐。</summary>
    Left,

    /// <summary>标签在控件左侧并右对齐（默认）。</summary>
    Right,

    /// <summary>标签在控件上方。</summary>
    Top,
}

/// <summary>表单校验触发时机。</summary>
public enum ElFormTrigger
{
    /// <summary>失焦时校验。</summary>
    Blur,

    /// <summary>值变化时校验。</summary>
    Change,

    /// <summary>提交或调用 Validate 时校验。</summary>
    Submit,

    /// <summary>失焦与值变化都校验（规则默认值）。</summary>
    All,
}

/// <summary>表单项校验状态。</summary>
public enum ElValidationState
{
    /// <summary>未校验。</summary>
    None,

    /// <summary>校验中（保留给异步校验）。</summary>
    Validating,

    /// <summary>校验通过。</summary>
    Success,

    /// <summary>校验失败。</summary>
    Error,
}

/// <summary>
/// 单条表单校验规则，支持必填、长度、正则、数值范围与自定义校验器。
/// 校验顺序：必填 → 长度 → 正则 → 数值范围 → 自定义；遇到第一条失败即返回消息。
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

    /// <summary>失败提示文案；为 null 时生成默认中文提示。</summary>
    public string? Message { get; set; }

    /// <summary>触发时机，默认 <see cref="ElFormTrigger.All"/>。</summary>
    public ElFormTrigger Trigger { get; set; } = ElFormTrigger.All;

    /// <summary>自定义同步校验器：返回 null / 空字符串表示通过，否则返回错误提示。</summary>
    public Func<object?, string?>? Validator { get; set; }

    /// <summary>创建一个必填规则。</summary>
    /// <param name="message">失败提示文案，可为 null 使用默认文案。</param>
    public static ElFormRule Require(string? message = null) => new() { Required = true, Message = message };
}

/// <summary>表单控件的值提供者：<see cref="ElFormItem"/> 通过它读取当前值并在重置时恢复初始值。</summary>
public interface IElWinFormControl
{
    /// <summary>当前用于校验 / 提交的值。</summary>
    object? GetFormValue();

    /// <summary>恢复到首次记录时的初始值。</summary>
    void ResetFormValue();

    /// <summary>校验失败状态（用于驱动控件边框变红）。</summary>
    bool IsInvalid { get; set; }
}

/// <summary>选项模型：用于下拉选择、分段控制器、单选 / 复选组等控件。</summary>
public sealed class ElOption
{
    /// <summary>初始化选项。</summary>
    public ElOption()
    {
    }

    /// <summary>初始化选项。</summary>
    /// <param name="label">显示文本。</param>
    /// <param name="value">选项值；为 null 时使用显示文本。</param>
    public ElOption(string label, object? value = null)
    {
        Label = label;
        Value = value;
    }

    /// <summary>显示文本，默认空字符串。</summary>
    public string Label { get; set; } = string.Empty;

    /// <summary>选项值；为 null 时视为 <see cref="Label"/>。</summary>
    public object? Value { get; set; }

    /// <summary>是否禁用，默认 false。</summary>
    public bool Disabled { get; set; }

    /// <summary>选项携带的业务数据（穿梭框筛选 / 格式化回调可访问原始对象），默认 null。</summary>
    public object? Data { get; set; }

    /// <summary>选项实际值：<see cref="Value"/> 为 null 时回退到 <see cref="Label"/>。</summary>
    public object EffectiveValue => Value ?? Label;

    /// <summary>返回显示文本。</summary>
    public override string ToString() => Label;
}

/// <summary>穿梭框右侧（目标）条目的排序方式，对应 Element Plus <c>target-order</c>。</summary>
public enum ElTransferTargetOrder
{
    /// <summary>按源数据顺序，默认。</summary>
    Original,

    /// <summary>按移入顺序追加到末尾。</summary>
    Push,

    /// <summary>按移入顺序插入到最前。</summary>
    Unshift,
}

/// <summary>表单整体校验结果。</summary>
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

    /// <summary>未通过字段的错误消息（字段名 → 消息）。</summary>
    public IReadOnlyDictionary<string, string> Errors { get; }

    /// <summary>取指定字段的错误消息，没有错误时返回 null。</summary>
    /// <param name="prop">字段名。</param>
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
