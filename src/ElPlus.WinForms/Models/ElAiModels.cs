using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Linq;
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
/// <summary>流式对话消息，用于 <see cref="ElChatStream"/>。</summary>
public class ElChatStreamMessage : INotifyPropertyChanged
{
    private string _text = string.Empty;
    private string _author = string.Empty;
    private bool _isUser;
    private bool _isStreaming;
    private bool _isError;
    private string? _errorText;

    /// <summary>初始化空消息。</summary>
    public ElChatStreamMessage()
    {
    }

    /// <summary>初始化流式对话消息。</summary>
    /// <param name="text">消息正文。</param>
    /// <param name="isUser">是否为用户消息（用户气泡靠右走主色），默认 false。</param>
    /// <param name="author">发送者展示名；null 表示不展示。</param>
    public ElChatStreamMessage(string text, bool isUser = false, string? author = null)
    {
        _text = text ?? string.Empty;
        _isUser = isUser;
        _author = author ?? string.Empty;
    }

    /// <summary>属性变化时触发。</summary>
    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>消息正文，默认空字符串。</summary>
    public string Text
    {
        get => _text;
        set
        {
            if (SetField(ref _text, value ?? string.Empty))
            {
                OnPropertyChanged(nameof(DisplayText));
            }
        }
    }

    /// <summary>发送者展示名，默认空字符串（不展示）。</summary>
    public string Author
    {
        get => _author;
        set => SetField(ref _author, value ?? string.Empty);
    }

    /// <summary>是否为用户消息，默认 false。</summary>
    public bool IsUser
    {
        get => _isUser;
        set => SetField(ref _isUser, value);
    }

    /// <summary>是否正在流式输出，默认 false；为 true 时 <see cref="DisplayText"/> 末尾带光标字符。</summary>
    public bool IsStreaming
    {
        get => _isStreaming;
        set
        {
            if (SetField(ref _isStreaming, value))
            {
                OnPropertyChanged(nameof(DisplayText));
            }
        }
    }

    /// <summary>是否失败，默认 false；为 true 时展示失败信息与重试入口。</summary>
    public bool IsError
    {
        get => _isError;
        set => SetField(ref _isError, value);
    }

    /// <summary>失败说明；null 或空字符串时不展示。</summary>
    public string? ErrorText
    {
        get => _errorText;
        set => SetField(ref _errorText, value);
    }

    /// <summary>展示文本：<see cref="Text"/>，流式输出时追加光标字符“▍”。</summary>
    public string DisplayText => _isStreaming ? _text + "▍" : _text;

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
        OnPropertyChanged(propertyName);
        return true;
    }

    private void OnPropertyChanged(string? propertyName) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
}

/// <summary>工具调用状态。</summary>
public enum ElToolCallStatus
{
    /// <summary>待调用。</summary>
    Pending,

    /// <summary>调用中。</summary>
    Running,

    /// <summary>调用成功。</summary>
    Success,

    /// <summary>调用失败。</summary>
    Error,
}

/// <summary>工具调用数据，用于 <see cref="ElToolCallCard"/>。</summary>
public class ElToolCall : INotifyPropertyChanged
{
    private string _name = string.Empty;
    private string _summary = string.Empty;
    private string _arguments = string.Empty;
    private string? _result;
    private ElToolCallStatus _status = ElToolCallStatus.Pending;
    private string? _durationText;
    private bool _isExpanded;

    /// <summary>初始化空工具调用。</summary>
    public ElToolCall()
    {
    }

    /// <summary>初始化工具调用。</summary>
    /// <param name="name">工具名称。</param>
    /// <param name="arguments">调用入参文本（通常是 JSON）；null 表示不展示。</param>
    /// <param name="status">初始状态，默认 <see cref="ElToolCallStatus.Pending"/>。</param>
    /// <param name="durationText">耗时文本（如“0.8 秒”）；null 表示不展示。</param>
    /// <param name="summary">工具用途摘要；null 表示不展示。</param>
    public ElToolCall(string name, string? arguments = null, ElToolCallStatus status = ElToolCallStatus.Pending, string? durationText = null, string? summary = null)
    {
        _name = name ?? string.Empty;
        _arguments = arguments ?? string.Empty;
        _status = status;
        _durationText = durationText;
        _summary = summary ?? string.Empty;
    }

    /// <summary>属性变化时触发。</summary>
    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>工具名称，默认空字符串。</summary>
    public string Name
    {
        get => _name;
        set => SetField(ref _name, value ?? string.Empty);
    }

    /// <summary>工具用途摘要，默认空字符串（不展示）。</summary>
    public string Summary
    {
        get => _summary;
        set => SetField(ref _summary, value ?? string.Empty);
    }

    /// <summary>调用入参文本，默认空字符串（不展示）。</summary>
    public string Arguments
    {
        get => _arguments;
        set => SetField(ref _arguments, value ?? string.Empty);
    }

    /// <summary>调用结果文本；null 或空字符串时不展示。</summary>
    public string? Result
    {
        get => _result;
        set => SetField(ref _result, value);
    }

    /// <summary>调用状态，默认 <see cref="ElToolCallStatus.Pending"/>。</summary>
    public ElToolCallStatus Status
    {
        get => _status;
        set => SetField(ref _status, value);
    }

    /// <summary>耗时文本；null 或空字符串时不展示。</summary>
    public string? DurationText
    {
        get => _durationText;
        set => SetField(ref _durationText, value);
    }

    /// <summary>是否展开入参 / 结果详情，默认 false。</summary>
    public bool IsExpanded
    {
        get => _isExpanded;
        set => SetField(ref _isExpanded, value);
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

/// <summary>代码 / 文本差异行的类型。</summary>
public enum ElDiffLineKind
{
    /// <summary>未变更的上下文行。</summary>
    Context,

    /// <summary>新增行。</summary>
    Added,

    /// <summary>删除行。</summary>
    Removed,
}

/// <summary>差异审核块的处理决定。</summary>
public enum ElDiffDecision
{
    /// <summary>待审核。</summary>
    Pending,

    /// <summary>已接受。</summary>
    Accepted,

    /// <summary>已拒绝。</summary>
    Rejected,
}

/// <summary>差异中的一行，用于 <see cref="ElDiffBlock"/>。</summary>
public sealed class ElDiffLine
{
    /// <summary>初始化差异行。</summary>
    /// <param name="kind">行类型（上下文 / 新增 / 删除）。</param>
    /// <param name="text">行文本。</param>
    public ElDiffLine(ElDiffLineKind kind, string text)
    {
        Kind = kind;
        Text = text ?? string.Empty;
    }

    /// <summary>行类型。</summary>
    public ElDiffLineKind Kind { get; }

    /// <summary>行文本。</summary>
    public string Text { get; }
}

/// <summary>可逐块接受或拒绝的差异块，用于 <see cref="ElDiffView"/>。</summary>
public class ElDiffBlock : INotifyPropertyChanged
{
    private string _title = string.Empty;
    private ElDiffDecision _decision = ElDiffDecision.Pending;

    /// <summary>初始化空差异块。</summary>
    public ElDiffBlock()
        : this(string.Empty, null)
    {
    }

    /// <summary>初始化差异块。</summary>
    /// <param name="title">块标题（如文件路径），默认空字符串。</param>
    /// <param name="lines">初始差异行；null 表示空集合。</param>
    public ElDiffBlock(string title, IEnumerable<ElDiffLine>? lines = null)
    {
        _title = title ?? string.Empty;
        Lines = new ObservableCollection<ElDiffLine>(lines ?? Enumerable.Empty<ElDiffLine>());
        Lines.CollectionChanged += OnLinesChanged;
    }

    /// <summary>属性变化时触发。</summary>
    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>块标题，默认空字符串。</summary>
    public string Title
    {
        get => _title;
        set
        {
            var next = value ?? string.Empty;
            if (_title == next)
            {
                return;
            }

            _title = next;
            OnPropertyChanged(nameof(Title));
        }
    }

    /// <summary>差异行集合（按展示顺序）。</summary>
    public ObservableCollection<ElDiffLine> Lines { get; }

    /// <summary>审核决定，默认 <see cref="ElDiffDecision.Pending"/>。</summary>
    public ElDiffDecision Decision
    {
        get => _decision;
        set
        {
            if (_decision == value)
            {
                return;
            }

            _decision = value;
            OnPropertyChanged(nameof(Decision));
        }
    }

    /// <summary>新增行数量。</summary>
    public int AddedCount => Lines.Count(line => line.Kind == ElDiffLineKind.Added);

    /// <summary>删除行数量。</summary>
    public int RemovedCount => Lines.Count(line => line.Kind == ElDiffLineKind.Removed);

    /// <summary>增删统计文本（格式“+新增 -删除”）。</summary>
    public string Summary => $"+{AddedCount} -{RemovedCount}";

    private void OnLinesChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        OnPropertyChanged(nameof(AddedCount));
        OnPropertyChanged(nameof(RemovedCount));
        OnPropertyChanged(nameof(Summary));
    }

    private void OnPropertyChanged(string propertyName) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
}

/// <summary>引用来源条目，用于 <see cref="ElCitationList"/>；只保存展示信息，不主动打开链接。</summary>
public sealed class ElCitationItem
{
    /// <summary>初始化引用来源。</summary>
    /// <param name="index">引用编号（从 1 开始）。</param>
    /// <param name="title">来源标题（不能为空白）。</param>
    /// <param name="domain">来源域名 / 站点；null 或空白表示不展示。</param>
    /// <param name="snippet">摘要文本；null 或空白表示不展示。</param>
    /// <param name="url">来源地址（由 <see cref="ElCitationList.ItemClicked"/> 的消费方决定如何打开）；null 表示未提供。</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="index"/> 小于 1 时抛出。</exception>
    /// <exception cref="ArgumentException"><paramref name="title"/> 为 null 或空白时抛出。</exception>
    public ElCitationItem(int index, string title, string? domain = null, string? snippet = null, string? url = null)
    {
        if (index < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(index), "引用编号必须大于等于 1。");
        }

        if (string.IsNullOrWhiteSpace(title))
        {
            throw new ArgumentException("引用标题不能为空。", nameof(title));
        }

        Index = index;
        Title = title.Trim();
        Domain = string.IsNullOrWhiteSpace(domain) ? null : domain!.Trim();
        Snippet = string.IsNullOrWhiteSpace(snippet) ? null : snippet!.Trim();
        Url = string.IsNullOrWhiteSpace(url) ? null : url!.Trim();
    }

    /// <summary>引用编号（从 1 开始）。</summary>
    public int Index { get; }

    /// <summary>来源标题。</summary>
    public string Title { get; }

    /// <summary>来源域名 / 站点；未设置时为 null。</summary>
    public string? Domain { get; }

    /// <summary>摘要文本；未设置时为 null。</summary>
    public string? Snippet { get; }

    /// <summary>来源地址；未设置时为 null。</summary>
    public string? Url { get; }
}

/// <summary><see cref="ElChatStream.RetryRequested"/> 的事件参数。</summary>
public sealed class ElChatRetryEventArgs : EventArgs
{
    /// <summary>初始化重试事件参数。</summary>
    /// <param name="message">用户请求重试的失败消息。</param>
    /// <exception cref="ArgumentNullException"><paramref name="message"/> 为 null 时抛出。</exception>
    public ElChatRetryEventArgs(ElChatStreamMessage message)
    {
        Message = message ?? throw new ArgumentNullException(nameof(message));
    }

    /// <summary>用户请求重试的失败消息。</summary>
    public ElChatStreamMessage Message { get; }
}

/// <summary><see cref="ElDiffView.DecisionChanged"/> 的事件参数。</summary>
public sealed class ElDiffDecisionEventArgs : EventArgs
{
    /// <summary>初始化差异决定事件参数。</summary>
    /// <param name="block">发生决定变更的差异块。</param>
    /// <param name="decision">新的决定。</param>
    /// <exception cref="ArgumentNullException"><paramref name="block"/> 为 null 时抛出。</exception>
    public ElDiffDecisionEventArgs(ElDiffBlock block, ElDiffDecision decision)
    {
        Block = block ?? throw new ArgumentNullException(nameof(block));
        Decision = decision;
    }

    /// <summary>发生决定变更的差异块。</summary>
    public ElDiffBlock Block { get; }

    /// <summary>新的决定。</summary>
    public ElDiffDecision Decision { get; }
}

/// <summary><see cref="ElCitationList.ItemClicked"/> 的事件参数。</summary>
public sealed class ElCitationEventArgs : EventArgs
{
    /// <summary>初始化引用点击事件参数。</summary>
    /// <param name="citation">被点击的引用来源。</param>
    /// <exception cref="ArgumentNullException"><paramref name="citation"/> 为 null 时抛出。</exception>
    public ElCitationEventArgs(ElCitationItem citation)
    {
        Citation = citation ?? throw new ArgumentNullException(nameof(citation));
    }

    /// <summary>被点击的引用来源。</summary>
    public ElCitationItem Citation { get; }
}

/// <summary>生成产物类型，用于 <see cref="ElArtifactCard"/>。</summary>
public enum ElArtifactKind
{
    /// <summary>文件产物（文档 / 数据文件等）。</summary>
    File,

    /// <summary>图表产物。</summary>
    Chart,

    /// <summary>代码 / 配置片段产物。</summary>
    Code,
}

/// <summary>Agent 任务计划步骤的状态，用于 <see cref="ElAgentStep"/> 与 <see cref="ElAgentPlan"/>。</summary>
public enum ElAgentStepStatus
{
    /// <summary>待执行。</summary>
    Pending,

    /// <summary>执行中。</summary>
    Running,

    /// <summary>已完成。</summary>
    Success,

    /// <summary>执行失败。</summary>
    Error,

    /// <summary>已跳过。</summary>
    Skipped,
}

/// <summary>Agent 任务计划中的单个步骤，用于 <see cref="ElAgentPlan"/>；属性变化通过 <see cref="INotifyPropertyChanged"/> 驱动刷新。</summary>
public class ElAgentStep : INotifyPropertyChanged
{
    private string _title = string.Empty;
    private string? _detail;
    private ElAgentStepStatus _status = ElAgentStepStatus.Pending;
    private string? _durationText;
    private string? _dependsOn;

    /// <summary>初始化空步骤。</summary>
    public ElAgentStep()
    {
    }

    /// <summary>初始化 Agent 任务步骤。</summary>
    /// <param name="title">步骤标题。</param>
    /// <param name="detail">步骤详细说明；null 表示不展示。</param>
    /// <param name="status">初始状态，默认 <see cref="ElAgentStepStatus.Pending"/>。</param>
    /// <param name="durationText">耗时文本（如“1.2 秒”）；null 表示不展示。</param>
    /// <param name="dependsOn">依赖的前置步骤说明；null 表示不展示。</param>
    public ElAgentStep(
        string title,
        string? detail = null,
        ElAgentStepStatus status = ElAgentStepStatus.Pending,
        string? durationText = null,
        string? dependsOn = null)
    {
        _title = title ?? string.Empty;
        _detail = detail;
        _status = status;
        _durationText = durationText;
        _dependsOn = dependsOn;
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

    /// <summary>步骤状态，默认 <see cref="ElAgentStepStatus.Pending"/>；变化时同步通知 <see cref="IsRetryEnabled"/>。</summary>
    public ElAgentStepStatus Status
    {
        get => _status;
        set
        {
            if (SetField(ref _status, value))
            {
                OnPropertyChanged(nameof(IsRetryEnabled));
            }
        }
    }

    /// <summary>耗时文本；null 表示不展示。</summary>
    public string? DurationText
    {
        get => _durationText;
        set => SetField(ref _durationText, value);
    }

    /// <summary>依赖的前置步骤说明；null 表示不展示。</summary>
    public string? DependsOn
    {
        get => _dependsOn;
        set => SetField(ref _dependsOn, value);
    }

    /// <summary>是否允许重新执行（状态为失败或跳过时为 true），只读。</summary>
    public bool IsRetryEnabled => _status is ElAgentStepStatus.Error or ElAgentStepStatus.Skipped;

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
        OnPropertyChanged(propertyName);
        return true;
    }

    private void OnPropertyChanged(string? propertyName) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
}

/// <summary>模型选项，用于 <see cref="ElModelPicker"/>；只保存展示信息，不绑定具体供应商实现。</summary>
public sealed class ElModelOption
{
    /// <summary>初始化模型选项。</summary>
    /// <param name="name">模型名称（不能为空白）。</param>
    /// <param name="provider">提供方 / 来源；null 或空白表示不展示。</param>
    /// <param name="detail">附加说明（如上下文长度 / 用途）；null 或空白表示不展示。</param>
    /// <exception cref="ArgumentException"><paramref name="name"/> 为 null 或空白时抛出。</exception>
    public ElModelOption(string name, string? provider = null, string? detail = null)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("模型名称不能为空。", nameof(name));
        }

        Name = name.Trim();
        var trimmedProvider = provider?.Trim();
        var trimmedDetail = detail?.Trim();
        Provider = string.IsNullOrEmpty(trimmedProvider) ? null : trimmedProvider;
        Detail = string.IsNullOrEmpty(trimmedDetail) ? null : trimmedDetail;
    }

    /// <summary>模型名称。</summary>
    public string Name { get; }

    /// <summary>提供方 / 来源；未设置时为 null。</summary>
    public string? Provider { get; }

    /// <summary>附加说明；未设置时为 null。</summary>
    public string? Detail { get; }
}

/// <summary>快捷建议指令条目，用于 <see cref="ElSuggestionChips"/>。</summary>
public sealed class ElSuggestionItem
{
    /// <summary>初始化快捷建议指令。</summary>
    /// <param name="text">建议指令文案（不能为空白）。</param>
    /// <param name="hint">悬停提示 / 补充说明；null 或空白表示不展示。</param>
    /// <exception cref="ArgumentException"><paramref name="text"/> 为 null 或空白时抛出。</exception>
    public ElSuggestionItem(string text, string? hint = null)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            throw new ArgumentException("建议指令文案不能为空。", nameof(text));
        }

        Text = text.Trim();
        var trimmedHint = hint?.Trim();
        Hint = string.IsNullOrEmpty(trimmedHint) ? null : trimmedHint;
    }

    /// <summary>建议指令文案。</summary>
    public string Text { get; }

    /// <summary>补充说明 / 悬停提示；未设置时为 null。</summary>
    public string? Hint { get; }
}

/// <summary>内联 AI 操作条目，用于 <see cref="ElInlineAiToolbar"/>。</summary>
public sealed class ElInlineAction
{
    /// <summary>初始化内联 AI 操作。</summary>
    /// <param name="id">操作标识（由消费方在事件中识别动作，不能为空白）。</param>
    /// <param name="text">操作展示文案（不能为空白）。</param>
    /// <exception cref="ArgumentException"><paramref name="id"/> 或 <paramref name="text"/> 为 null 或空白时抛出。</exception>
    public ElInlineAction(string id, string text)
    {
        if (string.IsNullOrWhiteSpace(id))
        {
            throw new ArgumentException("操作标识不能为空。", nameof(id));
        }

        if (string.IsNullOrWhiteSpace(text))
        {
            throw new ArgumentException("操作文案不能为空。", nameof(text));
        }

        Id = id.Trim();
        Text = text.Trim();
    }

    /// <summary>操作标识。</summary>
    public string Id { get; }

    /// <summary>操作展示文案。</summary>
    public string Text { get; }
}

/// <summary>上下文用量状态，用于 <see cref="ElContextMeter"/>。</summary>
public enum ElContextMeterState
{
    /// <summary>正常（低于警告阈值或未设置上限）。</summary>
    Normal,

    /// <summary>接近上限（达到警告阈值但未达到危险阈值）。</summary>
    Warning,

    /// <summary>接近耗尽（达到危险阈值）。</summary>
    Danger,
}

/// <summary><see cref="ElAgentPlan.StepRetryRequested"/> 的事件参数。</summary>
public sealed class ElAgentStepEventArgs : EventArgs
{
    /// <summary>初始化步骤事件参数。</summary>
    /// <param name="step">被请求重新执行的步骤。</param>
    /// <exception cref="ArgumentNullException"><paramref name="step"/> 为 null 时抛出。</exception>
    public ElAgentStepEventArgs(ElAgentStep step)
    {
        Step = step ?? throw new ArgumentNullException(nameof(step));
    }

    /// <summary>被请求重新执行的步骤。</summary>
    public ElAgentStep Step { get; }
}

/// <summary><see cref="ElSuggestionChips.ItemClicked"/> 的事件参数。</summary>
public sealed class ElSuggestionEventArgs : EventArgs
{
    /// <summary>初始化建议点击事件参数。</summary>
    /// <param name="suggestion">被点击的建议指令。</param>
    /// <exception cref="ArgumentNullException"><paramref name="suggestion"/> 为 null 时抛出。</exception>
    public ElSuggestionEventArgs(ElSuggestionItem suggestion)
    {
        Suggestion = suggestion ?? throw new ArgumentNullException(nameof(suggestion));
    }

    /// <summary>被点击的建议指令。</summary>
    public ElSuggestionItem Suggestion { get; }
}

/// <summary><see cref="ElInlineAiToolbar.ActionInvoked"/> 的事件参数。</summary>
public sealed class ElInlineActionEventArgs : EventArgs
{
    /// <summary>初始化内联操作事件参数。</summary>
    /// <param name="action">被触发的操作。</param>
    /// <exception cref="ArgumentNullException"><paramref name="action"/> 为 null 时抛出。</exception>
    public ElInlineActionEventArgs(ElInlineAction action)
    {
        Action = action ?? throw new ArgumentNullException(nameof(action));
    }

    /// <summary>被触发的操作。</summary>
    public ElInlineAction Action { get; }
}

/// <summary>审批卡片的风险等级，用于 <see cref="ElApprovalCard"/>；决定风险徽标的文案与语义色。</summary>
public enum ElApprovalRiskLevel
{
    /// <summary>低风险（只读查询等）。</summary>
    Low,

    /// <summary>中风险（写入文件 / 本地修改等）。</summary>
    Medium,

    /// <summary>高风险（终端命令 / 删除 / 发布等）。</summary>
    High,
}

/// <summary>审批卡片的决策结果，用于 <see cref="ElApprovalCard"/>。</summary>
public enum ElApprovalDecision
{
    /// <summary>等待用户决定。</summary>
    Pending,

    /// <summary>仅允许本次。</summary>
    Approved,

    /// <summary>始终允许同类操作。</summary>
    ApprovedAlways,

    /// <summary>拒绝本次操作。</summary>
    Rejected,
}

/// <summary><see cref="ElApprovalCard.Decided"/> 的事件参数。</summary>
public sealed class ElApprovalDecidedEventArgs : EventArgs
{
    /// <summary>初始化审批决策事件参数。</summary>
    /// <param name="decision">用户作出的决定，必须是 <see cref="ElApprovalDecision.Approved"/>、<see cref="ElApprovalDecision.ApprovedAlways"/> 或 <see cref="ElApprovalDecision.Rejected"/>。</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="decision"/> 不是已定义的非等待决策时抛出。</exception>
    public ElApprovalDecidedEventArgs(ElApprovalDecision decision)
    {
        if (decision is not (ElApprovalDecision.Approved or ElApprovalDecision.ApprovedAlways or ElApprovalDecision.Rejected))
        {
            throw new ArgumentOutOfRangeException(nameof(decision), decision, "审批决定必须是 Approved / ApprovedAlways / Rejected。");
        }

        Decision = decision;
    }

    /// <summary>用户作出的决定。</summary>
    public ElApprovalDecision Decision { get; }
}

/// <summary>终端输出行类型，用于 <see cref="ElTerminalLine"/> 与 <see cref="ElTerminalView"/>。</summary>
public enum ElTerminalLineKind
{
    /// <summary>普通标准输出。</summary>
    Output,

    /// <summary>输入的命令行。</summary>
    Command,

    /// <summary>错误输出（stderr / 失败信息）。</summary>
    Error,

    /// <summary>提示 / 次要信息。</summary>
    Info,

    /// <summary>成功信息。</summary>
    Success,
}

/// <summary>终端中的一行输出，用于 <see cref="ElTerminalView"/>；属性变化通过 <see cref="INotifyPropertyChanged"/> 驱动刷新。</summary>
public class ElTerminalLine : INotifyPropertyChanged
{
    private string _text = string.Empty;
    private ElTerminalLineKind _kind = ElTerminalLineKind.Output;

    /// <summary>初始化空输出行。</summary>
    public ElTerminalLine()
    {
    }

    /// <summary>初始化终端输出行。</summary>
    /// <param name="text">输出文本；null 按空字符串处理。</param>
    /// <param name="kind">输出行类型，默认 <see cref="ElTerminalLineKind.Output"/>。</param>
    public ElTerminalLine(string? text, ElTerminalLineKind kind = ElTerminalLineKind.Output)
    {
        _text = text ?? string.Empty;
        _kind = kind;
    }

    /// <summary>属性变化时触发。</summary>
    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>输出文本，默认空字符串；null 写入按空字符串处理。</summary>
    public string Text
    {
        get => _text;
        set => SetField(ref _text, value ?? string.Empty);
    }

    /// <summary>输出行类型，默认 <see cref="ElTerminalLineKind.Output"/>。</summary>
    public ElTerminalLineKind Kind
    {
        get => _kind;
        set => SetField(ref _kind, value);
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
        OnPropertyChanged(propertyName);
        return true;
    }

    private void OnPropertyChanged(string? propertyName) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
}

/// <summary>协作树节点，用于 <see cref="ElAgentTree"/>；支持嵌套子节点、状态与展开收起，属性变化通过 <see cref="INotifyPropertyChanged"/> 驱动刷新。</summary>
public class ElAgentNode : INotifyPropertyChanged
{
    private string _title = string.Empty;
    private string? _detail;
    private ElAgentStepStatus _status = ElAgentStepStatus.Pending;
    private string? _durationText;
    private bool _isExpanded = true;

    /// <summary>初始化空节点。</summary>
    public ElAgentNode()
    {
        Children.CollectionChanged += OnChildrenChanged;
    }

    /// <summary>初始化协作树节点。</summary>
    /// <param name="title">节点标题；null 按空字符串处理。</param>
    /// <param name="detail">节点说明；null 表示不展示。</param>
    /// <param name="status">节点状态，默认 <see cref="ElAgentStepStatus.Pending"/>。</param>
    /// <param name="durationText">耗时文本（如「0.8 秒」）；null 表示不展示。</param>
    /// <param name="isExpanded">是否展开子节点，默认 true。</param>
    public ElAgentNode(
        string? title,
        string? detail = null,
        ElAgentStepStatus status = ElAgentStepStatus.Pending,
        string? durationText = null,
        bool isExpanded = true)
        : this()
    {
        _title = title ?? string.Empty;
        _detail = detail;
        _status = status;
        _durationText = durationText;
        _isExpanded = isExpanded;
    }

    /// <summary>属性变化时触发。</summary>
    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>节点标题，默认空字符串；null 写入按空字符串处理。</summary>
    public string Title
    {
        get => _title;
        set => SetField(ref _title, value ?? string.Empty);
    }

    /// <summary>节点说明；null 表示不展示。</summary>
    public string? Detail
    {
        get => _detail;
        set => SetField(ref _detail, value);
    }

    /// <summary>节点状态，默认 <see cref="ElAgentStepStatus.Pending"/>。</summary>
    public ElAgentStepStatus Status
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

    /// <summary>是否展开子节点，默认 true。</summary>
    public bool IsExpanded
    {
        get => _isExpanded;
        set => SetField(ref _isExpanded, value);
    }

    /// <summary>子节点集合（按顺序展示）。</summary>
    public ObservableCollection<ElAgentNode> Children { get; } = new();

    /// <summary>是否存在子节点，只读；<see cref="Children"/> 增删时同步通知。</summary>
    public bool HasChildren => Children.Count > 0;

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
        OnPropertyChanged(propertyName);
        return true;
    }

    private void OnChildrenChanged(object? sender, NotifyCollectionChangedEventArgs e) =>
        OnPropertyChanged(nameof(HasChildren));

    private void OnPropertyChanged(string? propertyName) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
}

/// <summary><see cref="ElMarkdown.CodeCopied"/> 的事件参数。</summary>
public sealed class ElMarkdownCodeEventArgs : EventArgs
{
    /// <summary>初始化 Markdown 代码块复制事件参数。</summary>
    /// <param name="code">被复制的代码块内容。</param>
    /// <param name="language">代码块语言标识；null 或空白按 null 处理。</param>
    /// <exception cref="ArgumentNullException"><paramref name="code"/> 为 null 时抛出。</exception>
    public ElMarkdownCodeEventArgs(string code, string? language = null)
    {
        Code = code ?? throw new ArgumentNullException(nameof(code));
        Language = string.IsNullOrWhiteSpace(language) ? null : language!.Trim();
    }

    /// <summary>被复制的代码块内容。</summary>
    public string Code { get; }

    /// <summary>代码块语言标识；未声明语言时为 null。</summary>
    public string? Language { get; }
}
