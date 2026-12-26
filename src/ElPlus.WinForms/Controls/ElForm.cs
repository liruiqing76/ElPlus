using System.ComponentModel;

namespace ElPlus.WinForms;

/// <summary>
/// Element Plus 风格表单容器，对应 <c>el-form</c>。
/// 通过 <see cref="Model"/> + <see cref="Rules"/> / <see cref="ElFormItem.Rules"/> 驱动校验，
/// 提供 Validate / ValidateField / Submit / ResetFields / ClearValidate 完整闭环。
/// </summary>
public class ElForm : Panel
{
    private object? _model;
    private double _labelWidth = double.NaN;
    private ElFormLabelPosition _labelPosition = ElFormLabelPosition.Right;
    private bool _inline;
    private bool _disabled;
    private bool _showMessage = true;
    private string? _labelSuffix;
    private bool _hideRequiredAsterisk;
    private ElFormRequireAsteriskPosition _requireAsteriskPosition = ElFormRequireAsteriskPosition.Left;
    private bool _statusIcon;
    private bool _validateOnRuleChange = true;
    private bool _scrollToError;

    /// <summary>初始化表单容器。</summary>
    public ElForm()
    {
        AutoScroll = true;
        DoubleBuffered = true;
        Rules = new FormRules(this);
    }

    /// <summary>表单数据模型（按 <see cref="ElFormItem.Prop"/> 路径读取字段），默认 null。</summary>
    [DefaultValue(null)]
    public object? Model
    {
        get => _model;
        set
        {
            _model = value;
            InvalidateItems();
        }
    }

    /// <summary>标签宽度（DIP），默认 <see cref="double.NaN"/> 表示由表单项自适应或使用默认 80。</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public double LabelWidth
    {
        get => _labelWidth;
        set
        {
            _labelWidth = value;
            InvalidateItems();
        }
    }

    /// <summary>标签位置，默认 <see cref="ElFormLabelPosition.Right"/>。</summary>
    [DefaultValue(ElFormLabelPosition.Right)]
    public ElFormLabelPosition LabelPosition
    {
        get => _labelPosition;
        set
        {
            _labelPosition = value;
            InvalidateItems();
        }
    }

    /// <summary>是否为行内表单，默认 false。</summary>
    [DefaultValue(false)]
    public bool Inline
    {
        get => _inline;
        set
        {
            _inline = value;
            InvalidateItems();
        }
    }

    /// <summary>
    /// 标签后缀文字（追加在标签文字之后，如「：」），默认 null 表示不加后缀。
    /// 对齐 Element Plus <c>label-suffix</c>；表单项通过 <see cref="ElFormItem.EffectiveLabelSuffix"/> 读取生效值。
    /// </summary>
    [DefaultValue(null)]
    public string? LabelSuffix
    {
        get => _labelSuffix;
        set
        {
            if (string.Equals(_labelSuffix, value, StringComparison.Ordinal))
            {
                return;
            }

            _labelSuffix = value;
            InvalidateItems();
        }
    }

    /// <summary>
    /// 是否隐藏必填星号，默认 false。为 true 时必填字段不再绘制「*」，但校验行为不变。
    /// 对齐 Element Plus <c>hide-required-asterisk</c>。
    /// </summary>
    [DefaultValue(false)]
    public bool HideRequiredAsterisk
    {
        get => _hideRequiredAsterisk;
        set
        {
            if (_hideRequiredAsterisk == value)
            {
                return;
            }

            _hideRequiredAsterisk = value;
            InvalidateItems();
        }
    }

    /// <summary>
    /// 必填星号相对标签文字的位置，默认 <see cref="ElFormRequireAsteriskPosition.Left"/>。
    /// 对齐 Element Plus <c>require-asterisk-position</c>。
    /// </summary>
    [DefaultValue(ElFormRequireAsteriskPosition.Left)]
    public ElFormRequireAsteriskPosition RequireAsteriskPosition
    {
        get => _requireAsteriskPosition;
        set
        {
            if (_requireAsteriskPosition == value)
            {
                return;
            }

            _requireAsteriskPosition = value;
            InvalidateItems();
        }
    }

    /// <summary>
    /// 是否在表单项内容右侧预留并绘制校验状态图标（✓ / ✕），默认 false。
    /// 对齐 Element Plus <c>status-icon</c>；为 true 时内容区右侧让出 18 DIP 的图标槽位。
    /// </summary>
    [DefaultValue(false)]
    public bool StatusIcon
    {
        get => _statusIcon;
        set
        {
            if (_statusIcon == value)
            {
                return;
            }

            _statusIcon = value;
            InvalidateItems();
        }
    }

    /// <summary>
    /// 规则集合变化时是否自动重新校验「已经校验过」的字段，默认 true。
    /// 对齐 Element Plus <c>validate-on-rule-change</c>；仅影响 <see cref="ElFormItem.ValidateState"/> 非
    /// <see cref="ElValidationState.None"/> 的字段，从未校验过的字段不会被提前标红。
    /// </summary>
    [DefaultValue(true)]
    public bool ValidateOnRuleChange
    {
        get => _validateOnRuleChange;
        set => _validateOnRuleChange = value;
    }

    /// <summary>
    /// 校验失败时是否自动把第一个出错的表单项滚动到可见区域，默认 false。
    /// 对齐 Element Plus <c>scroll-to-error</c>；表单未启用 <see cref="ScrollableControl.AutoScroll"/> 时无副作用。
    /// </summary>
    [DefaultValue(false)]
    public bool ScrollToError
    {
        get => _scrollToError;
        set => _scrollToError = value;
    }

    /// <summary>是否禁用表单内全部输入控件，默认 false。</summary>
    [DefaultValue(false)]
    public bool Disabled
    {
        get => _disabled;
        set
        {
            _disabled = value;
            foreach (var item in CollectItems())
            {
                item.ApplyFormDisabled(value);
            }
        }
    }

    /// <summary>校验失败时是否显示错误文案，默认 true。</summary>
    [DefaultValue(true)]
    public bool ShowMessage
    {
        get => _showMessage;
        set
        {
            _showMessage = value;
            InvalidateItems();
        }
    }

    /// <summary>
    /// 按字段名集中配置的校验规则；与表单项自身的 <see cref="ElFormItem.Rules"/> 合并生效。
    /// 通过索引器赋值、<c>Add</c> / <c>TryAdd</c> / <c>Remove</c> / <c>Clear</c> 修改时会刷新必填状态，
    /// 并在 <see cref="ValidateOnRuleChange"/> 为 true 时重新校验已校验过的字段。
    /// </summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public FormRules Rules { get; }

    /// <summary>提交完成（校验全部执行后）触发。</summary>
    public event EventHandler<ElFormSubmitEventArgs>? Submitted;

    /// <summary>校验表单内全部字段并返回整体结果。</summary>
    public ElFormValidateResult Validate()
    {
        var errors = new Dictionary<string, string>(StringComparer.Ordinal);
        ElFormItem? firstError = null;
        foreach (var item in CollectItems())
        {
            if (!item.Validate(ElFormTrigger.Submit))
            {
                errors[item.FieldKey] = item.Error ?? string.Empty;
                firstError ??= item;
            }
        }

        if (firstError is not null && _scrollToError && IsHandleCreated)
        {
            ScrollControlIntoView(firstError);
        }

        return new ElFormValidateResult(errors.Count == 0, errors);
    }

    /// <summary>校验指定字段（按 <see cref="ElFormItem.Prop"/> 匹配）。</summary>
    /// <param name="prop">字段名。</param>
    public ElFormValidateResult ValidateField(string prop)
    {
        ElGuard.ThrowIfNull(prop);
        var errors = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var item in CollectItems().Where(i => string.Equals(i.Prop, prop, StringComparison.Ordinal)))
        {
            if (!item.Validate(ElFormTrigger.Submit))
            {
                errors[item.FieldKey] = item.Error ?? string.Empty;
            }
        }

        return new ElFormValidateResult(errors.Count == 0, errors);
    }

    /// <summary>清除全部字段的校验状态与错误文案。</summary>
    public void ClearValidate()
    {
        foreach (var item in CollectItems())
        {
            item.ClearValidate();
        }
    }

    /// <summary>重置全部字段到初始值并清除校验状态。</summary>
    public void ResetFields()
    {
        foreach (var item in CollectItems())
        {
            item.ResetField();
        }
    }

    /// <summary>提交表单：执行校验并触发 <see cref="Submitted"/>，返回结果。</summary>
    public ElFormValidateResult Submit()
    {
        var result = Validate();
        Submitted?.Invoke(this, new ElFormSubmitEventArgs(result));
        return result;
    }

    internal IReadOnlyList<ElFormRule> GetFormRules(string? prop)
    {
        if (!string.IsNullOrWhiteSpace(prop) && Rules.TryGetValue(prop!, out var list))
        {
            return list;
        }

        return Array.Empty<ElFormRule>();
    }

    internal List<ElFormItem> CollectItems()
    {
        var result = new List<ElFormItem>();
        Collect(this, result);
        return result;
    }

    /// <summary>规则集合变化后的统一通知：刷新必填 / 布局，并按需重校验已校验字段。</summary>
    internal void NotifyFormRulesChanged()
    {
        foreach (var item in CollectItems())
        {
            item.SyncFromForm();
            if (_validateOnRuleChange && item.ValidateState != ElValidationState.None)
            {
                item.Validate(ElFormTrigger.Submit);
            }
        }

        PerformLayout();
        Invalidate(true);
    }

    private static void Collect(Control root, List<ElFormItem> result)
    {
        foreach (Control child in root.Controls)
        {
            if (child is ElFormItem item)
            {
                result.Add(item);
            }

            Collect(child, result);
        }
    }

    private void InvalidateItems()
    {
        foreach (var item in CollectItems())
        {
            item.SyncFromForm();
        }

        PerformLayout();
        Invalidate(true);
    }

    /// <summary>
    /// 表单集中规则字典（键为字段名，值为规则列表）。
    /// 在 <see cref="Dictionary{TKey, TValue}"/> 基础上，通过索引器赋值、<c>Add</c>、<c>TryAdd</c>、
    /// <c>Remove</c>、<c>Clear</c> 修改时会通知所属表单刷新必填状态并按需重校验。
    /// 注意：直接修改列表内部（如 <c>Rules["Name"].Add(...)</c>）不会触发通知，
    /// 请整体替换规则列表，或改用表单项自身的 <see cref="ElFormItem.Rules"/>。
    /// </summary>
    public sealed class FormRules : Dictionary<string, List<ElFormRule>>
    {
        private readonly ElForm _form;

        internal FormRules(ElForm form)
            : base(StringComparer.Ordinal)
        {
            _form = form;
        }

        /// <summary>获取或替换指定字段的规则列表；赋值后通知表单刷新并重新校验。</summary>
        /// <param name="key">字段名。</param>
        public new List<ElFormRule> this[string key]
        {
            get => base[key];
            set
            {
                base[key] = value;
                _form.NotifyFormRulesChanged();
            }
        }

        /// <summary>添加指定字段的规则列表并通知表单刷新；键已存在时抛出异常。</summary>
        /// <param name="key">字段名。</param>
        /// <param name="value">规则列表。</param>
        public new void Add(string key, List<ElFormRule> value)
        {
            base.Add(key, value);
            _form.NotifyFormRulesChanged();
        }

        /// <summary>尝试添加指定字段的规则列表；添加成功时通知表单刷新。</summary>
        /// <param name="key">字段名。</param>
        /// <param name="value">规则列表。</param>
        /// <returns>是否添加成功（键不存在时返回 true）。</returns>
#if NET9_0_OR_GREATER
        public new bool TryAdd(string key, List<ElFormRule> value)
#else
        public bool TryAdd(string key, List<ElFormRule> value)
#endif
        {
#if NET9_0_OR_GREATER
            var added = base.TryAdd(key, value);
#else
            var added = !ContainsKey(key);
            if (added)
            {
                this[key] = value;
            }
#endif
            if (added)
            {
                _form.NotifyFormRulesChanged();
            }

            return added;
        }

        /// <summary>移除指定字段的规则列表；移除成功时通知表单刷新与重校验。</summary>
        /// <param name="key">字段名。</param>
        /// <returns>是否移除了规则。</returns>
        public new bool Remove(string key)
        {
            var removed = base.Remove(key);
            if (removed)
            {
                _form.NotifyFormRulesChanged();
            }

            return removed;
        }

        /// <summary>清空全部集中规则；清空后通知表单刷新与重校验。</summary>
        public new void Clear()
        {
            if (Count == 0)
            {
                return;
            }

            base.Clear();
            _form.NotifyFormRulesChanged();
        }
    }
}
