using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace ElPlus.WinForms;

/// <summary>提示词附件：用于 <see cref="ElPromptComposer"/> 的附件列表，只保存展示信息，不读取文件内容。</summary>
public sealed class ElPromptAttachment
{
    /// <summary>初始化提示词附件。</summary>
    /// <param name="name">附件名称（展示文本，不能为空）。</param>
    /// <param name="detail">附件附加说明（如大小 / 类型）；null 表示不展示。</param>
    /// <exception cref="ArgumentException"><paramref name="name"/> 为 null 或空白时抛出。</exception>
    public ElPromptAttachment(string name, string? detail = null)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("附件名称不能为空。", nameof(name));
        }

        Name = name!.Trim();
        Detail = string.IsNullOrWhiteSpace(detail) ? null : detail!.Trim();
    }

    /// <summary>附件名称。</summary>
    public string Name { get; }

    /// <summary>附件附加说明；未设置时为 null。</summary>
    public string? Detail { get; }
}

/// <summary>推理 / 执行步骤的状态。</summary>
public enum ElReasoningStepStatus
{
    /// <summary>待处理。</summary>
    Pending,

    /// <summary>进行中。</summary>
    Running,

    /// <summary>已完成。</summary>
    Success,

    /// <summary>执行失败。</summary>
    Error,

    /// <summary>已跳过。</summary>
    Skipped,
}

/// <summary>推理 / 执行轨迹中的单个步骤，用于 <see cref="ElReasoningTrace"/>。</summary>
public class ElReasoningStep : INotifyPropertyChanged
{
    private string _title = string.Empty;
    private string? _detail;
    private ElReasoningStepStatus _status = ElReasoningStepStatus.Pending;
    private string? _durationText;

    /// <summary>初始化空步骤。</summary>
    public ElReasoningStep()
    {
    }

    /// <summary>初始化推理步骤。</summary>
    /// <param name="title">步骤标题。</param>
    /// <param name="detail">步骤详细说明；null 表示不展示。</param>
    /// <param name="status">初始状态，默认 <see cref="ElReasoningStepStatus.Pending"/>。</param>
    /// <param name="durationText">耗时文本（如“1.2 秒”）；null 表示不展示。</param>
    public ElReasoningStep(string title, string? detail = null, ElReasoningStepStatus status = ElReasoningStepStatus.Pending, string? durationText = null)
    {
        _title = title ?? string.Empty;
        _detail = detail;
        _status = status;
        _durationText = durationText;
    }

    /// <summary>属性变化时触发。</summary>
    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>步骤标题，默认空字符串。</summary>
    public string Title
    {
        get => _title;
        set => SetField(ref _title, value ?? string.Empty);
    }

    /// <summary>步骤详细说明；null 表示不展示。</summary>
    public string? Detail
    {
        get => _detail;
        set => SetField(ref _detail, value);
    }

    /// <summary>步骤状态，默认 <see cref="ElReasoningStepStatus.Pending"/>。</summary>
    public ElReasoningStepStatus Status
    {
        get => _status;
        set => SetField(ref _status, value);
    }

    /// <summary>耗时文本；null 表示不展示。</summary>
    public string? DurationText
    {
        get => _durationText;
        set => SetField(ref _durationText, value);
    }

    /// <summary>设置字段并在值变化时触发 <see cref="PropertyChanged"/>。</summary>
    /// <typeparam name="T">字段类型。</typeparam>
    /// <param name="field">字段引用。</param>
    /// <param name="value">新值。</param>
    /// <param name="propertyName">属性名（由编译器自动填入）。</param>
    /// <returns>值发生变化返回 true。</returns>
    protected bool SetField<T>(ref T field, T value, [CallerMemberName] string? propertyName = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value))
        {
            return false;
        }

        field = value;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        return true;
    }
}
