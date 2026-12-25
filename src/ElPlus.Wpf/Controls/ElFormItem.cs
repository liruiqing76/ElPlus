using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Media3D;

namespace ElPlus;

/// <summary>
/// 表单项容器，对应 Element Plus 的 <c>el-form-item</c>：负责标签、必填星号、内容区与校验错误提示。
/// <para>
/// 用法：<c>&lt;el:ElFormItem Label="用户名" Prop="UserName"&gt;&lt;el:ElInput Text="{Binding UserName}"/&gt;&lt;/el:ElFormItem&gt;</c>。
/// 校验值优先取 <see cref="Value"/>，其次按 <see cref="Prop"/> 从所属 <see cref="ElForm.Model"/> 读取，
/// 最后取内容区中实现了 <see cref="IElFormControl"/> 的输入控件当前值。
/// 校验状态写入继承的 <see cref="ElValidate.StateProperty"/>，子控件模板自动联动边框颜色。
/// </para>
/// </summary>
[TemplatePart(Name = PartLabelColumn, Type = typeof(ColumnDefinition))]
[TemplatePart(Name = PartLabel, Type = typeof(FrameworkElement))]
[TemplatePart(Name = PartRequired, Type = typeof(FrameworkElement))]
[TemplatePart(Name = PartContent, Type = typeof(ContentPresenter))]
[TemplatePart(Name = PartError, Type = typeof(TextBlock))]
[TemplatePart(Name = PartStatusIcon, Type = typeof(FrameworkElement))]
public class ElFormItem : ContentControl
{
    /// <summary>标签列部件名（<see cref="ColumnDefinition"/>，按 <see cref="LabelWidth"/> 设置列宽）。</summary>
    public const string PartLabelColumn = "PART_LabelColumn";

    /// <summary>标签区域部件名（包含必填星号与标签文字）。</summary>
    public const string PartLabel = "PART_Label";

    /// <summary>必填星号部件名。</summary>
    public const string PartRequired = "PART_Required";

    /// <summary>内容承载部件名。</summary>
    public const string PartContent = "PART_Content";

    /// <summary>错误提示文本部件名。</summary>
    public const string PartError = "PART_Error";

    /// <summary>校验状态图标部件名。</summary>
    public const string PartStatusIcon = "PART_StatusIcon";

    private static readonly DependencyPropertyKey ErrorPropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(Error),
        typeof(string),
        typeof(ElFormItem),
        new FrameworkPropertyMetadata(null, OnErrorChanged));

    private static readonly DependencyPropertyKey HasErrorPropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(HasError),
        typeof(bool),
        typeof(ElFormItem),
        new FrameworkPropertyMetadata(false));

    private static readonly DependencyPropertyKey ShowErrorPropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(ShowError),
        typeof(bool),
        typeof(ElFormItem),
        new FrameworkPropertyMetadata(false));

    private static readonly DependencyPropertyKey IsRequiredPropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(IsRequired),
        typeof(bool),
        typeof(ElFormItem),
        new FrameworkPropertyMetadata(false));

    private static readonly DependencyPropertyKey ValidateStatePropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(ValidateState),
        typeof(ElValidationState),
        typeof(ElFormItem),
        new FrameworkPropertyMetadata(ElValidationState.None));

    private static readonly DependencyPropertyKey EffectiveLabelPositionPropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(EffectiveLabelPosition),
        typeof(ElFormLabelPosition),
        typeof(ElFormItem),
        new FrameworkPropertyMetadata(ElFormLabelPosition.Right, OnEffectiveLayoutChanged));

    private static readonly DependencyPropertyKey EffectiveLabelSuffixPropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(EffectiveLabelSuffix),
        typeof(string),
        typeof(ElFormItem),
        new FrameworkPropertyMetadata(null));

    private static readonly DependencyPropertyKey EffectiveHideRequiredAsteriskPropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(EffectiveHideRequiredAsterisk),
        typeof(bool),
        typeof(ElFormItem),
        new FrameworkPropertyMetadata(false));

    private static readonly DependencyPropertyKey EffectiveInlinePropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(EffectiveInline),
        typeof(bool),
        typeof(ElFormItem),
        new FrameworkPropertyMetadata(false));

    private static readonly DependencyPropertyKey EffectiveRequireAsteriskPositionPropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(EffectiveRequireAsteriskPosition),
        typeof(ElFormRequireAsteriskPosition),
        typeof(ElFormItem),
        new FrameworkPropertyMetadata(ElFormRequireAsteriskPosition.Left));

    private static readonly DependencyPropertyKey EffectiveStatusIconPropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(EffectiveStatusIcon),
        typeof(bool),
        typeof(ElFormItem),
        new FrameworkPropertyMetadata(false));

    private ColumnDefinition? _labelColumn;
    private ElForm? _form;
    private int _validateVersion;
    private bool _formDisabledApplied;

    static ElFormItem()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(ElFormItem), new FrameworkPropertyMetadata(typeof(ElFormItem)));
    }

    /// <summary>初始化表单项并订阅校验请求事件。</summary>
    public ElFormItem()
    {
        Rules.CollectionChanged += OnRulesChanged;
        AddHandler(ElValidate.ValidateRequestedEvent, new EventHandler<ElValidateRequestedEventArgs>(OnValidateRequested));
        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
    }

    /// <summary>字段名，对应 Element Plus 的 <c>prop</c>；用于从 <see cref="ElForm.Model"/> 取值与 <see cref="ElForm.ValidateField"/> 匹配。</summary>
    public static readonly DependencyProperty PropProperty = DependencyProperty.Register(
        nameof(Prop),
        typeof(string),
        typeof(ElFormItem),
        new FrameworkPropertyMetadata(null, OnFieldNameChanged));

    /// <summary>标签文字，默认 null。</summary>
    public static readonly DependencyProperty LabelProperty = DependencyProperty.Register(
        nameof(Label),
        typeof(string),
        typeof(ElFormItem),
        new FrameworkPropertyMetadata(null));

    /// <summary>标签宽度（DIP）；默认 <see cref="double.NaN"/> 表示继承表单设置或自适应。</summary>
    public static readonly DependencyProperty LabelWidthProperty = DependencyProperty.Register(
        nameof(LabelWidth),
        typeof(double),
        typeof(ElFormItem),
        new FrameworkPropertyMetadata(double.NaN, OnEffectiveLayoutChanged));

    /// <summary>标签位置；null（默认）表示继承所属 <see cref="ElForm.LabelPosition"/>。</summary>
    public static readonly DependencyProperty LabelPositionProperty = DependencyProperty.Register(
        nameof(LabelPosition),
        typeof(ElFormLabelPosition?),
        typeof(ElFormItem),
        new FrameworkPropertyMetadata(null, OnEffectiveLayoutChanged));

    /// <summary>是否强制显示必填星号（即使规则里没有 Required），默认 false。</summary>
    public static readonly DependencyProperty RequiredProperty = DependencyProperty.Register(
        nameof(Required),
        typeof(bool),
        typeof(ElFormItem),
        new FrameworkPropertyMetadata(false, OnRequiredChanged));

    /// <summary>是否显示错误文案；null（默认）表示继承所属 <see cref="ElForm.ShowMessage"/>。</summary>
    public static readonly DependencyProperty ShowMessageProperty = DependencyProperty.Register(
        nameof(ShowMessage),
        typeof(bool?),
        typeof(ElFormItem),
        new FrameworkPropertyMetadata(null, OnShowMessageChanged));

    /// <summary>错误文案是否以行内方式显示（不额外占用下方行），默认 false。</summary>
    public static readonly DependencyProperty InlineMessageProperty = DependencyProperty.Register(
        nameof(InlineMessage),
        typeof(bool),
        typeof(ElFormItem),
        new FrameworkPropertyMetadata(false));

    /// <summary>直接绑定的校验值（优先于模型字段与内容控件当前值），默认 null。</summary>
    public static readonly DependencyProperty ValueProperty = DependencyProperty.Register(
        nameof(Value),
        typeof(object),
        typeof(ElFormItem),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault));

    /// <summary>控件尺寸；null 表示继承 <see cref="ElSizeScope"/> 作用域。</summary>
    public static readonly DependencyProperty SizeProperty = ElSizeScope.AddOwner(typeof(ElFormItem));

    /// <summary>当前错误消息（只读），没有错误时为 null。</summary>
    public static readonly DependencyProperty ErrorProperty = ErrorPropertyKey.DependencyProperty;

    /// <summary>当前是否存在错误（只读）。</summary>
    public static readonly DependencyProperty HasErrorProperty = HasErrorPropertyKey.DependencyProperty;

    /// <summary>是否显示错误文案（只读，<see cref="HasError"/> 与生效的 <see cref="ShowMessage"/> 同时为真）。</summary>
    public static readonly DependencyProperty ShowErrorProperty = ShowErrorPropertyKey.DependencyProperty;

    /// <summary>是否显示必填星号（只读，由 <see cref="Required"/> 与规则推导）。</summary>
    public static readonly DependencyProperty IsRequiredProperty = IsRequiredPropertyKey.DependencyProperty;

    /// <summary>当前校验状态（只读），同时写入继承的 <see cref="ElValidate.StateProperty"/>。</summary>
    public static readonly DependencyProperty ValidateStateProperty = ValidateStatePropertyKey.DependencyProperty;

    /// <summary>生效的标签位置（只读，合并自身与所属表单的设置）。</summary>
    public static readonly DependencyProperty EffectiveLabelPositionProperty = EffectiveLabelPositionPropertyKey.DependencyProperty;

    /// <summary>生效的标签后缀（只读，来自所属 <see cref="ElForm.LabelSuffix"/>）。</summary>
    public static readonly DependencyProperty EffectiveLabelSuffixProperty = EffectiveLabelSuffixPropertyKey.DependencyProperty;

    /// <summary>是否隐藏必填星号（只读，来自所属 <see cref="ElForm.HideRequiredAsterisk"/>）。</summary>
    public static readonly DependencyProperty EffectiveHideRequiredAsteriskProperty = EffectiveHideRequiredAsteriskPropertyKey.DependencyProperty;

    /// <summary>是否处于行内表单（只读，来自所属 <see cref="ElForm.Inline"/>）。</summary>
    public static readonly DependencyProperty EffectiveInlineProperty = EffectiveInlinePropertyKey.DependencyProperty;

    /// <summary>生效的必填星号位置（只读，来自所属 <see cref="ElForm.RequireAsteriskPosition"/>）。</summary>
    public static readonly DependencyProperty EffectiveRequireAsteriskPositionProperty = EffectiveRequireAsteriskPositionPropertyKey.DependencyProperty;

    /// <summary>是否显示校验状态图标（只读，来自所属 <see cref="ElForm.StatusIcon"/>）。</summary>
    public static readonly DependencyProperty EffectiveStatusIconProperty = EffectiveStatusIconPropertyKey.DependencyProperty;

    /// <summary>本表单项的校验规则集合；与所属表单按字段名配置的规则合并生效。</summary>
    public ObservableCollection<ElFormRule> Rules { get; } = new();

    /// <summary>字段名，对应 Element Plus 的 <c>prop</c>，默认 null。</summary>
    public string? Prop
    {
        get => (string?)GetValue(PropProperty);
        set => SetValue(PropProperty, value);
    }

    /// <summary>标签文字，默认 null。</summary>
    public string? Label
    {
        get => (string?)GetValue(LabelProperty);
        set => SetValue(LabelProperty, value);
    }

    /// <summary>标签宽度（DIP），默认 <see cref="double.NaN"/> 表示继承表单设置或自适应。</summary>
    public double LabelWidth
    {
        get => (double)GetValue(LabelWidthProperty);
        set => SetValue(LabelWidthProperty, value);
    }

    /// <summary>标签位置；null（默认）表示继承所属表单设置。</summary>
    public ElFormLabelPosition? LabelPosition
    {
        get => (ElFormLabelPosition?)GetValue(LabelPositionProperty);
        set => SetValue(LabelPositionProperty, value);
    }

    /// <summary>是否强制显示必填星号，默认 false。</summary>
    public bool Required
    {
        get => (bool)GetValue(RequiredProperty);
        set => SetValue(RequiredProperty, value);
    }

    /// <summary>是否显示错误文案；null（默认）表示继承所属表单设置。</summary>
    public bool? ShowMessage
    {
        get => (bool?)GetValue(ShowMessageProperty);
        set => SetValue(ShowMessageProperty, value);
    }

    /// <summary>错误文案是否以行内方式显示，默认 false。</summary>
    public bool InlineMessage
    {
        get => (bool)GetValue(InlineMessageProperty);
        set => SetValue(InlineMessageProperty, value);
    }

    /// <summary>直接绑定的校验值，默认 null。</summary>
    public object? Value
    {
        get => GetValue(ValueProperty);
        set => SetValue(ValueProperty, value);
    }

    /// <summary>控件尺寸；null 表示继承 <see cref="ElSizeScope"/> 作用域。</summary>
    public ElSize? Size
    {
        get => ElSizeScope.GetSize(this);
        set => ElSizeScope.SetSize(this, value);
    }

    /// <summary>当前错误消息（只读）。</summary>
    public string? Error => (string?)GetValue(ErrorProperty);

    /// <summary>当前是否存在错误（只读）。</summary>
    public bool HasError => (bool)GetValue(HasErrorProperty);

    /// <summary>是否显示错误文案（只读）。</summary>
    public bool ShowError => (bool)GetValue(ShowErrorProperty);

    /// <summary>是否显示必填星号（只读）。</summary>
    public bool IsRequired => (bool)GetValue(IsRequiredProperty);

    /// <summary>当前校验状态（只读）。</summary>
    public ElValidationState ValidateState => (ElValidationState)GetValue(ValidateStateProperty);

    /// <summary>生效的标签位置（只读）。</summary>
    public ElFormLabelPosition EffectiveLabelPosition => (ElFormLabelPosition)GetValue(EffectiveLabelPositionProperty);

    /// <summary>生效的标签后缀（只读）。</summary>
    public string? EffectiveLabelSuffix => (string?)GetValue(EffectiveLabelSuffixProperty);

    /// <summary>是否隐藏必填星号（只读）。</summary>
    public bool EffectiveHideRequiredAsterisk => (bool)GetValue(EffectiveHideRequiredAsteriskProperty);

    /// <summary>是否处于行内表单（只读）。</summary>
    public bool EffectiveInline => (bool)GetValue(EffectiveInlineProperty);

    /// <summary>生效的必填星号位置（只读）。</summary>
    public ElFormRequireAsteriskPosition EffectiveRequireAsteriskPosition =>
        (ElFormRequireAsteriskPosition)GetValue(EffectiveRequireAsteriskPositionProperty);

    /// <summary>是否显示校验状态图标（只读）。</summary>
    public bool EffectiveStatusIcon => (bool)GetValue(EffectiveStatusIconProperty);

    /// <summary>表单结果里该字段使用的键：优先 <see cref="Prop"/>，其次控件 <c>Name</c>。</summary>
    internal string FieldKey =>
        !string.IsNullOrWhiteSpace(Prop) ? Prop!
        : !string.IsNullOrWhiteSpace(Name) ? Name
        : "field";

    /// <summary>
    /// 按触发时机校验本项（提交时校验全部规则；Blur / Change 只校验匹配触发器的规则）。
    /// </summary>
    /// <param name="trigger">触发时机，默认 <see cref="ElFormTrigger.Submit"/>。</param>
    public async Task<bool> ValidateAsync(ElFormTrigger trigger = ElFormTrigger.Submit)
    {
        var version = ++_validateVersion;
        var rules = GetAllRules();
        var applicable = trigger == ElFormTrigger.Submit
            ? rules
            : rules.Where(r => r.Trigger == ElFormTrigger.All || r.Trigger == trigger).ToList();
        var hasIntrinsicRule = HasIntrinsicMinLength();

        if (applicable.Count == 0 && !hasIntrinsicRule)
        {
            if (trigger == ElFormTrigger.Submit)
            {
                ClearValidate();
            }

            return true;
        }

        var value = ResolveValue();
        var label = string.IsNullOrWhiteSpace(Label) ? (Prop ?? string.Empty) : Label!;
        SetState(ElValidationState.Validating);

        string? error = null;
        foreach (var rule in applicable)
        {
            error = EvaluateRule(rule, value, label, ElLocale.For(this));
            if (error is not null)
            {
                break;
            }

            if (rule.AsyncValidator is not null)
            {
                error = await rule.AsyncValidator(value);
                if (!string.IsNullOrEmpty(error))
                {
                    break;
                }

                error = null;
            }

            if (version != _validateVersion)
            {
                return false;
            }
        }

        if (version != _validateVersion)
        {
            return false;
        }

        if (error is null)
        {
            error = EvaluateIntrinsicRules(value, label);
        }

        if (error is not null)
        {
            SetError(error);
            SetState(ElValidationState.Error);
            return false;
        }

        SetError(null);
        SetState(ElValidationState.Success);
        return true;
    }

    /// <summary>清除本项的校验状态与错误文案（不修改字段值）。</summary>
    public void ClearValidate()
    {
        _validateVersion++;
        SetError(null);
        SetState(ElValidationState.None);
    }

    /// <summary>重置本项内容控件到初始值，并清除校验状态。</summary>
    public void ResetField()
    {
        foreach (var control in FindFormControls())
        {
            control.ResetFormValue();
        }

        ClearValidate();
    }

    /// <summary>从所属表单同步标签宽度 / 位置 / 显示消息设置（由表单属性变化时调用）。</summary>
    internal void SyncFromForm()
    {
        UpdateEffectiveLayout();
        UpdateRequired();
        UpdateShowError();
        var suffix = _form?.LabelSuffix;
        if (!string.Equals(EffectiveLabelSuffix, suffix, StringComparison.Ordinal))
        {
            SetValue(EffectiveLabelSuffixPropertyKey, suffix);
        }

        var hideAsterisk = _form?.HideRequiredAsterisk ?? false;
        if (!Equals(EffectiveHideRequiredAsterisk, hideAsterisk))
        {
            SetValue(EffectiveHideRequiredAsteriskPropertyKey, hideAsterisk);
        }

        var inline = _form?.Inline ?? false;
        if (!Equals(EffectiveInline, inline))
        {
            SetValue(EffectiveInlinePropertyKey, inline);
        }

        var position = _form?.RequireAsteriskPosition ?? ElFormRequireAsteriskPosition.Left;
        if (!Equals(EffectiveRequireAsteriskPosition, position))
        {
            SetValue(EffectiveRequireAsteriskPositionPropertyKey, position);
        }

        var statusIcon = _form?.StatusIcon ?? false;
        if (!Equals(EffectiveStatusIcon, statusIcon))
        {
            SetValue(EffectiveStatusIconPropertyKey, statusIcon);
        }

        ApplyFormDisabled(_form?.Disabled ?? false);
    }

    internal void ApplyFormDisabled(bool disabled)
    {
        if (disabled)
        {
            // 仅接管表单项原本可用的状态；原本已禁用（如用户显式 IsEnabled=false）不记为由表单接管，
            // 避免表单 Disabled 恢复 false 时把用户自己的禁用态错误地改回启用。
            if (!_formDisabledApplied && IsEnabled)
            {
                IsEnabled = false;
                _formDisabledApplied = true;
            }

            return;
        }

        if (_formDisabledApplied)
        {
            _formDisabledApplied = false;
            IsEnabled = true;
        }
    }

    /// <inheritdoc />
    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        _labelColumn = GetTemplateChild(PartLabelColumn) as ColumnDefinition;
        UpdateEffectiveLayout();
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        _form = FindForm();
        _form?.RegisterItem(this);
        SyncFromForm();
    }

    private void OnUnloaded(object sender, RoutedEventArgs e)
    {
        _form?.UnregisterItem(this);
        _form = null;
    }

    private void OnRulesChanged(object? sender, NotifyCollectionChangedEventArgs e) => NotifyRulesChanged();

    internal void NotifyRulesChanged()
    {
        UpdateRequired();
        if ((_form?.ValidateOnRuleChange ?? false) && ValidateState != ElValidationState.None)
        {
            _ = ValidateFromEventAsync(ElFormTrigger.Submit);
        }
    }

    private void OnValidateRequested(object? sender, ElValidateRequestedEventArgs e)
    {
        if (e.Trigger is not (ElFormTrigger.Blur or ElFormTrigger.Change))
        {
            return;
        }

        e.Handled = true;
        _ = ValidateFromEventAsync(e.Trigger);
    }

    private async Task ValidateFromEventAsync(ElFormTrigger trigger)
    {
        try
        {
            await ValidateAsync(trigger);
        }
        catch (Exception ex)
        {
            SetError(ex.Message);
            SetState(ElValidationState.Error);
        }
    }

    private static void OnFieldNameChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) => ((ElFormItem)d).UpdateRequired();

    private static void OnRequiredChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) => ((ElFormItem)d).UpdateRequired();

    private static void OnShowMessageChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) => ((ElFormItem)d).UpdateShowError();

    private static void OnErrorChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) => ((ElFormItem)d).UpdateShowError();

    private static void OnEffectiveLayoutChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) => ((ElFormItem)d).UpdateEffectiveLayout();

    private void UpdateEffectiveLayout()
    {
        var width = !double.IsNaN(LabelWidth)
            ? LabelWidth
            : _form?.LabelWidth ?? double.NaN;
        var position = LabelPosition ?? _form?.LabelPosition ?? ElFormLabelPosition.Right;
        if (!Equals(EffectiveLabelPosition, position))
        {
            SetValue(EffectiveLabelPositionPropertyKey, position);
        }

        if (_labelColumn is not null)
        {
            _labelColumn.Width = !double.IsNaN(width) && width > 0
                ? new GridLength(width)
                : GridLength.Auto;
        }
    }

    private void UpdateRequired()
    {
        var required = Required || GetAllRules().Any(r => r.Required);
        if (!Equals(IsRequired, required))
        {
            SetValue(IsRequiredPropertyKey, required);
        }
    }

    private void UpdateShowError()
    {
        var showMessage = ShowMessage ?? _form?.ShowMessage ?? true;
        var show = HasError && showMessage;
        if (!Equals(ShowError, show))
        {
            SetValue(ShowErrorPropertyKey, show);
        }
    }

    private void SetError(string? message)
    {
        var hasError = !string.IsNullOrEmpty(message);
        SetValue(ErrorPropertyKey, hasError ? message : null);
        if (!Equals(HasError, hasError))
        {
            SetValue(HasErrorPropertyKey, hasError);
        }

        UpdateShowError();
    }

    private void SetState(ElValidationState state)
    {
        if (!Equals(ValidateState, state))
        {
            SetValue(ValidateStatePropertyKey, state);
        }

        ElValidate.SetState(this, state);
    }

    private List<ElFormRule> GetAllRules()
    {
        var rules = new List<ElFormRule>(Rules);
        var form = _form ?? FindForm();
        if (form is not null && !string.IsNullOrWhiteSpace(Prop))
        {
            rules.AddRange(form.GetFormRules(Prop));
        }

        return rules;
    }

    private bool HasIntrinsicMinLength()
    {
        foreach (var control in FindFormControls())
        {
            if (control is ElInput { MinLength: > 0 })
            {
                return true;
            }
        }

        return false;
    }

    private string? EvaluateIntrinsicRules(object? value, string label)
    {
        foreach (var control in FindFormControls())
        {
            if (control is ElInput input)
            {
                var message = input.ValidateMinLength(value, label);
                if (message is not null)
                {
                    return message;
                }
            }
        }

        return null;
    }

    private object? ResolveValue()
    {
        if (ReadLocalValue(ValueProperty) != DependencyProperty.UnsetValue)
        {
            return Value;
        }

        var form = _form ?? FindForm();
        if (form?.Model is not null && !string.IsNullOrWhiteSpace(Prop))
        {
            var resolved = ElFormValueHelper.ResolvePath(form.Model, Prop);
            if (!ReferenceEquals(resolved, ElFormValueHelper.NotFound))
            {
                return resolved;
            }
        }

        if (Content is not null)
        {
            var control = FindFormControls().FirstOrDefault();
            if (control is not null)
            {
                return control.GetFormValue();
            }
        }

        return Value;
    }

    private List<IElFormControl> FindFormControls()
    {
        var result = new List<IElFormControl>();
        if (Content is null)
        {
            return result;
        }

        var visited = new HashSet<object>(ReferenceEqualityComparer.Instance);
        if (Content is IElFormControl self)
        {
            result.Add(self);
            return result;
        }

        CollectFormControls(Content, result, visited);
        return result;
    }

    private static void CollectFormControls(object? node, List<IElFormControl> result, HashSet<object> visited)
    {
        if (node is null || !visited.Add(node))
        {
            return;
        }

        if (node is IElFormControl control)
        {
            result.Add(control);
            return;
        }

        if (node is DependencyObject dependencyObject)
        {
            foreach (object child in LogicalTreeHelper.GetChildren(dependencyObject))
            {
                CollectFormControls(child, result, visited);
            }

            if (node is Visual or Visual3D)
            {
                var count = VisualTreeHelper.GetChildrenCount(dependencyObject);
                for (var i = 0; i < count; i++)
                {
                    CollectFormControls(VisualTreeHelper.GetChild(dependencyObject, i), result, visited);
                }
            }
        }
    }

    private static string? EvaluateRule(ElFormRule rule, object? value, string label, ElLocale locale)
    {
        if (rule.Required && ElFormValueHelper.IsEmpty(value))
        {
            return rule.Message ?? locale.FormRequired(label);
        }

        if (ElFormValueHelper.IsEmpty(value))
        {
            return null;
        }

        if (rule.MinLength.HasValue || rule.MaxLength.HasValue)
        {
            var length = ElFormValueHelper.GetLength(value);
            if (length is null)
            {
                return rule.Message ?? locale.FormLength(label);
            }

            if (rule.MinLength.HasValue && length.Value < rule.MinLength.Value)
            {
                return rule.Message ?? locale.FormMinLength(label, rule.MinLength.Value);
            }

            if (rule.MaxLength.HasValue && length.Value > rule.MaxLength.Value)
            {
                return rule.Message ?? locale.FormMaxLength(label, rule.MaxLength.Value);
            }
        }

        if (!string.IsNullOrEmpty(rule.Pattern))
        {
            var text = value as string ?? Convert.ToString(value, System.Globalization.CultureInfo.InvariantCulture) ?? string.Empty;
            if (!System.Text.RegularExpressions.Regex.IsMatch(text, rule.Pattern))
            {
                return rule.Message ?? locale.FormPattern(label);
            }
        }

        if (rule.Min.HasValue || rule.Max.HasValue)
        {
            if (!ElFormValueHelper.TryGetNumber(value, out var number))
            {
                return rule.Message ?? locale.FormNumber(label);
            }

            if (rule.Min.HasValue && number < rule.Min.Value)
            {
                return rule.Message ?? locale.FormMin(label, rule.Min.Value);
            }

            if (rule.Max.HasValue && number > rule.Max.Value)
            {
                return rule.Message ?? locale.FormMax(label, rule.Max.Value);
            }
        }

        if (rule.Validator is not null)
        {
            var message = rule.Validator(value);
            if (!string.IsNullOrEmpty(message))
            {
                return message;
            }
        }

        return null;
    }

    private ElForm? FindForm()
    {
        DependencyObject? current = this;
        while (current is not null)
        {
            DependencyObject? parent = current is Visual or Visual3D
                ? VisualTreeHelper.GetParent(current)
                : null;
            parent ??= LogicalTreeHelper.GetParent(current);
            if (parent is ElForm form)
            {
                return form;
            }

            current = parent;
        }

        return null;
    }
}
