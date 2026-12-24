using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Media3D;

namespace ElPlus;

/// <summary>表单标签位置，对应 Element Plus <c>el-form</c> 的 <c>label-position</c>。</summary>
public enum ElFormLabelPosition
{
    /// <summary>标签在输入框左侧并右对齐（默认）。</summary>
    Right,

    /// <summary>标签在输入框左侧并左对齐。</summary>
    Left,

    /// <summary>标签在输入框上方。</summary>
    Top,
}

/// <summary>必填星号位置，对应 Element Plus <c>el-form</c> 的 <c>require-asterisk-position</c>。</summary>
public enum ElFormRequireAsteriskPosition
{
    /// <summary>星号在标签左侧（默认）。</summary>
    Left,

    /// <summary>星号在标签右侧。</summary>
    Right,
}

/// <summary>
/// Element Plus 风格表单容器。用法：<c>&lt;el:ElForm Model="{Binding User}"&gt; ... &lt;/el:ElForm&gt;</c>。
/// <para>
/// 对应 Element Plus 的 <c>model</c> / <c>rules</c> / <c>label-width</c> / <c>label-position</c> / <c>show-message</c>：
/// 校验规则可写在 <see cref="ElFormItem.Rules"/> 上，也可通过 <see cref="Rules"/> 按字段名集中配置；
/// <see cref="Validate"/> / <see cref="ValidateField"/> / <see cref="ResetFields"/> / <see cref="ClearValidate"/> / <see cref="Submit"/>
/// 提供完整校验闭环，结果同时驱动各 <see cref="ElFormItem"/> 的 <see cref="ElValidate.StateProperty"/>。
/// </para>
/// <para>
/// 支持嵌套表单：外层表单校验时会一并校验其逻辑子树中的内层表单。
/// </para>
/// </summary>
[TemplatePart(Name = PartRoot, Type = typeof(Border))]
public class ElForm : ContentControl
{
    /// <summary>模板根元素部件名。</summary>
    public const string PartRoot = "PART_Root";

    private readonly List<ElFormItem> _items = new();
    private StackPanel? _inlinePanel;
    private Orientation? _inlinePanelOrientation;

    static ElForm()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(ElForm), new FrameworkPropertyMetadata(typeof(ElForm)));
    }

    /// <summary>表单数据模型（校验时按 <see cref="ElFormItem.Prop"/> 从模型读取字段值），默认 null。</summary>
    public static readonly DependencyProperty ModelProperty = DependencyProperty.Register(
        nameof(Model),
        typeof(object),
        typeof(ElForm),
        new FrameworkPropertyMetadata(null));

    /// <summary>标签宽度（DIP），默认 <see cref="double.NaN"/> 表示自适应；大于 0 时按该宽度对齐标签列。</summary>
    public static readonly DependencyProperty LabelWidthProperty = DependencyProperty.Register(
        nameof(LabelWidth),
        typeof(double),
        typeof(ElForm),
        new FrameworkPropertyMetadata(double.NaN, OnFormSettingsChanged));

    /// <summary>标签位置，默认 <see cref="ElFormLabelPosition.Right"/>。</summary>
    public static readonly DependencyProperty LabelPositionProperty = DependencyProperty.Register(
        nameof(LabelPosition),
        typeof(ElFormLabelPosition),
        typeof(ElForm),
        new FrameworkPropertyMetadata(ElFormLabelPosition.Right, OnFormSettingsChanged));

    /// <summary>标签后缀文字（追加在标签文字后），默认 null。</summary>
    public static readonly DependencyProperty LabelSuffixProperty = DependencyProperty.Register(
        nameof(LabelSuffix),
        typeof(string),
        typeof(ElForm),
        new FrameworkPropertyMetadata(null, OnFormSettingsChanged));

    /// <summary>是否隐藏必填星号，默认 false。</summary>
    public static readonly DependencyProperty HideRequiredAsteriskProperty = DependencyProperty.Register(
        nameof(HideRequiredAsterisk),
        typeof(bool),
        typeof(ElForm),
        new FrameworkPropertyMetadata(false, OnFormSettingsChanged));

    /// <summary>是否为行内表单（表单项紧凑横向排布），默认 false；为 true 时会把纵向内容面板切换为横向排列。</summary>
    public static readonly DependencyProperty InlineProperty = DependencyProperty.Register(
        nameof(Inline),
        typeof(bool),
        typeof(ElForm),
        new FrameworkPropertyMetadata(false, OnInlineChanged));

    /// <summary>必填星号位置，默认 <see cref="ElFormRequireAsteriskPosition.Left"/>。</summary>
    public static readonly DependencyProperty RequireAsteriskPositionProperty = DependencyProperty.Register(
        nameof(RequireAsteriskPosition),
        typeof(ElFormRequireAsteriskPosition),
        typeof(ElForm),
        new FrameworkPropertyMetadata(ElFormRequireAsteriskPosition.Left, OnFormSettingsChanged));

    /// <summary>是否在输入控件右侧显示校验状态图标，默认 false。</summary>
    public static readonly DependencyProperty StatusIconProperty = DependencyProperty.Register(
        nameof(StatusIcon),
        typeof(bool),
        typeof(ElForm),
        new FrameworkPropertyMetadata(false, OnFormSettingsChanged));

    /// <summary>规则变化时是否自动重新校验已经校验过的字段，默认 true。</summary>
    public static readonly DependencyProperty ValidateOnRuleChangeProperty = DependencyProperty.Register(
        nameof(ValidateOnRuleChange),
        typeof(bool),
        typeof(ElForm),
        new FrameworkPropertyMetadata(true));

    /// <summary>校验失败时是否自动滚动到第一个出错的表单项，默认 false。</summary>
    public static readonly DependencyProperty ScrollToErrorProperty = DependencyProperty.Register(
        nameof(ScrollToError),
        typeof(bool),
        typeof(ElForm),
        new FrameworkPropertyMetadata(false));

    /// <summary>是否禁用表单内的全部输入控件，默认 false。</summary>
    public static readonly DependencyProperty DisabledProperty = DependencyProperty.Register(
        nameof(Disabled),
        typeof(bool),
        typeof(ElForm),
        new FrameworkPropertyMetadata(false, OnFormDisabledChanged));

    /// <summary>校验失败时是否显示错误文案，默认 true。</summary>
    public static readonly DependencyProperty ShowMessageProperty = DependencyProperty.Register(
        nameof(ShowMessage),
        typeof(bool),
        typeof(ElForm),
        new FrameworkPropertyMetadata(true, OnFormSettingsChanged));

    /// <summary>控件尺寸；设置后沿作用域继承给表单内的输入控件，默认 null（继承祖先作用域）。</summary>
    public static readonly DependencyProperty SizeProperty = ElSizeScope.AddOwner(typeof(ElForm));

    /// <summary>
    /// 按字段名（<see cref="ElFormItem.Prop"/>）集中配置的校验规则；与表单项自身的 <see cref="ElFormItem.Rules"/> 合并生效。
    /// 通过索引器赋值、Add、Remove、Clear 修改时，会同步刷新各表单项的必填状态，
    /// 并在 <see cref="ValidateOnRuleChange"/> 为 true 时重新校验已校验过的字段。
    /// </summary>
    public FormRules Rules { get; }

    /// <summary>初始化表单容器并创建可通知变更的规则字典。</summary>
    public ElForm()
    {
        Rules = new FormRules(this);
    }

    /// <summary>表单数据模型，默认 null。</summary>
    public object? Model
    {
        get => GetValue(ModelProperty);
        set => SetValue(ModelProperty, value);
    }

    /// <summary>标签宽度（DIP），默认 <see cref="double.NaN"/> 表示自适应。</summary>
    public double LabelWidth
    {
        get => (double)GetValue(LabelWidthProperty);
        set => SetValue(LabelWidthProperty, value);
    }

    /// <summary>标签位置，默认 <see cref="ElFormLabelPosition.Right"/>。</summary>
    public ElFormLabelPosition LabelPosition
    {
        get => (ElFormLabelPosition)GetValue(LabelPositionProperty);
        set => SetValue(LabelPositionProperty, value);
    }

    /// <summary>标签后缀文字（追加在标签文字后），默认 null。</summary>
    public string? LabelSuffix
    {
        get => (string?)GetValue(LabelSuffixProperty);
        set => SetValue(LabelSuffixProperty, value);
    }

    /// <summary>是否隐藏必填星号，默认 false。</summary>
    public bool HideRequiredAsterisk
    {
        get => (bool)GetValue(HideRequiredAsteriskProperty);
        set => SetValue(HideRequiredAsteriskProperty, value);
    }

    /// <summary>校验失败时是否显示错误文案，默认 true。</summary>
    public bool ShowMessage
    {
        get => (bool)GetValue(ShowMessageProperty);
        set => SetValue(ShowMessageProperty, value);
    }

    /// <summary>是否为行内表单，默认 false。</summary>
    public bool Inline
    {
        get => (bool)GetValue(InlineProperty);
        set => SetValue(InlineProperty, value);
    }

    /// <summary>必填星号位置，默认 <see cref="ElFormRequireAsteriskPosition.Left"/>。</summary>
    public ElFormRequireAsteriskPosition RequireAsteriskPosition
    {
        get => (ElFormRequireAsteriskPosition)GetValue(RequireAsteriskPositionProperty);
        set => SetValue(RequireAsteriskPositionProperty, value);
    }

    /// <summary>是否显示校验状态图标，默认 false。</summary>
    public bool StatusIcon
    {
        get => (bool)GetValue(StatusIconProperty);
        set => SetValue(StatusIconProperty, value);
    }

    /// <summary>规则变化时是否自动重新校验已校验字段，默认 true。</summary>
    public bool ValidateOnRuleChange
    {
        get => (bool)GetValue(ValidateOnRuleChangeProperty);
        set => SetValue(ValidateOnRuleChangeProperty, value);
    }

    /// <summary>校验失败时是否滚动到第一个出错字段，默认 false。</summary>
    public bool ScrollToError
    {
        get => (bool)GetValue(ScrollToErrorProperty);
        set => SetValue(ScrollToErrorProperty, value);
    }

    /// <summary>是否禁用表单内全部输入控件，默认 false。</summary>
    public bool Disabled
    {
        get => (bool)GetValue(DisabledProperty);
        set => SetValue(DisabledProperty, value);
    }

    /// <summary>控件尺寸；null 表示继承 <see cref="ElSizeScope"/> 作用域。</summary>
    public ElSize? Size
    {
        get => ElSizeScope.GetSize(this);
        set => ElSizeScope.SetSize(this, value);
    }

    /// <summary>提交完成（校验全部执行后）触发；<see cref="ElFormSubmitEventArgs.IsValid"/> 表示是否通过。</summary>
    public event EventHandler<ElFormSubmitEventArgs>? Submitted;

    /// <summary>校验表单内全部字段；返回整体结果（不会因单个字段失败而中断）。</summary>
    public async Task<ElFormValidateResult> Validate()
    {
        var items = CollectItems();
        return await ValidateItemsAsync(items, ElFormTrigger.Submit);
    }

    /// <summary>校验指定字段（按 <see cref="ElFormItem.Prop"/> 匹配），返回只包含该字段的结果。</summary>
    /// <param name="prop">字段名。</param>
    /// <exception cref="ArgumentNullException"><paramref name="prop"/> 为 null。</exception>
    public async Task<ElFormValidateResult> ValidateField(string prop)
    {
        ArgumentNullException.ThrowIfNull(prop);
        var items = CollectItems().Where(i => string.Equals(i.Prop, prop, StringComparison.Ordinal)).ToList();
        return await ValidateItemsAsync(items, ElFormTrigger.Submit);
    }

    /// <summary>清除全部字段的校验状态与错误文案（不修改字段值）。</summary>
    public void ClearValidate()
    {
        foreach (var item in CollectItems())
        {
            item.ClearValidate();
        }
    }

    /// <summary>重置全部字段到初始值，并清除校验状态（对应 Element Plus 的 resetFields）。</summary>
    public void ResetFields()
    {
        foreach (var item in CollectItems())
        {
            item.ResetField();
        }
    }

    /// <summary>
    /// 提交表单：先执行 <see cref="Validate"/>，再触发 <see cref="Submitted"/>，返回校验结果。
    /// </summary>
    public async Task<ElFormValidateResult> Submit()
    {
        var result = await Validate();
        Submitted?.Invoke(this, new ElFormSubmitEventArgs(result));
        return result;
    }

    internal void RegisterItem(ElFormItem item)
    {
        if (!_items.Contains(item))
        {
            _items.Add(item);
        }
    }

    internal void UnregisterItem(ElFormItem item) => _items.Remove(item);

    internal IReadOnlyList<ElFormRule> GetFormRules(string? prop)
    {
        if (prop is not null && Rules.TryGetValue(prop, out var list))
        {
            return list;
        }

        return Array.Empty<ElFormRule>();
    }

    internal void NotifySettingsChanged()
    {
        foreach (var item in CollectItems())
        {
            item.SyncFromForm();
        }
    }

    internal void NotifyFormRulesChanged()
    {
        foreach (var item in CollectItems())
        {
            item.SyncFromForm();
            item.NotifyRulesChanged();
        }
    }

    /// <inheritdoc />
    protected override void OnContentChanged(object oldContent, object newContent)
    {
        base.OnContentChanged(oldContent, newContent);
        UpdateInlineLayout();
    }

    private static void OnFormSettingsChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
        ((ElForm)d).NotifySettingsChanged();

    private static void OnInlineChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var form = (ElForm)d;
        form.UpdateInlineLayout();
        form.NotifySettingsChanged();
    }

    private void UpdateInlineLayout()
    {
        if (_inlinePanel is not null && _inlinePanelOrientation.HasValue)
        {
            var panel = _inlinePanel;
            var orientation = _inlinePanelOrientation.Value;
            _inlinePanel = null;
            _inlinePanelOrientation = null;
            if (!ReferenceEquals(panel, Content))
            {
                panel.Orientation = orientation;
            }
            else if (!Inline)
            {
                panel.Orientation = orientation;
            }
        }

        if (Inline && Content is StackPanel stackPanel && stackPanel.Orientation == Orientation.Vertical)
        {
            _inlinePanel = stackPanel;
            _inlinePanelOrientation = stackPanel.Orientation;
            stackPanel.Orientation = Orientation.Horizontal;
        }
    }

    private static void OnFormDisabledChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var form = (ElForm)d;
        foreach (var item in form.CollectItems())
        {
            item.ApplyFormDisabled(form.Disabled);
        }
    }

    private List<ElFormItem> CollectItems()
    {
        var result = new List<ElFormItem>();
        var visitedItems = new HashSet<ElFormItem>();
        var visitedForms = new HashSet<ElForm>();
        Collect(this, result, visitedItems, visitedForms);
        return result;
    }

    private static void Collect(ElForm form, List<ElFormItem> result, HashSet<ElFormItem> visitedItems, HashSet<ElForm> visitedForms)
    {
        if (!visitedForms.Add(form))
        {
            return;
        }

        foreach (var item in form._items)
        {
            if (visitedItems.Add(item))
            {
                result.Add(item);
            }
        }

        foreach (var nested in FindDescendantForms(form))
        {
            Collect(nested, result, visitedItems, visitedForms);
        }
    }

    private static IEnumerable<ElForm> FindDescendantForms(DependencyObject root)
    {
        var queue = new Queue<DependencyObject>();
        if (root is ContentControl { Content: DependencyObject content })
        {
            queue.Enqueue(content);
        }

        foreach (object child in LogicalTreeHelper.GetChildren(root))
        {
            if (child is DependencyObject dependencyObject)
            {
                queue.Enqueue(dependencyObject);
            }
        }

        while (queue.Count > 0)
        {
            var current = queue.Dequeue();
            if (current is ElForm nested)
            {
                yield return nested;
                continue;
            }

            foreach (object child in LogicalTreeHelper.GetChildren(current))
            {
                if (child is DependencyObject dependencyObject)
                {
                    queue.Enqueue(dependencyObject);
                }
            }

            if (current is Visual or Visual3D)
            {
                var count = VisualTreeHelper.GetChildrenCount(current);
                for (var i = 0; i < count; i++)
                {
                    var child = VisualTreeHelper.GetChild(current, i);
                    if (child is not ElForm)
                    {
                        queue.Enqueue(child);
                    }
                }
            }
        }
    }

    private async Task<ElFormValidateResult> ValidateItemsAsync(IReadOnlyList<ElFormItem> items, ElFormTrigger trigger)
    {
        var errors = new Dictionary<string, string>(StringComparer.Ordinal);
        ElFormItem? firstError = null;
        foreach (var item in items)
        {
            var ok = await item.ValidateAsync(trigger);
            if (!ok)
            {
                errors[item.FieldKey] = item.Error ?? string.Empty;
                firstError ??= item;
            }
        }

        if (firstError is not null && ScrollToError)
        {
            firstError.BringIntoView();
        }

        return new ElFormValidateResult(errors.Count == 0, errors);
    }

    /// <summary>
    /// 表单集中规则字典（键为字段名，值为规则列表）。在 <see cref="Dictionary{TKey, TValue}"/> 基础上，
    /// 通过索引器赋值、Add、TryAdd、Remove、Clear 修改时会通知所属 <see cref="ElForm"/> 刷新必填状态并触发重校验。
    /// 注意：直接修改列表内部（如 <c>Rules["Name"].Add(...)</c>）不会触发通知，请整体替换规则列表或使用表单项的 <see cref="ElFormItem.Rules"/>（其支持集合变更通知）。
    /// </summary>
    public sealed class FormRules : Dictionary<string, List<ElFormRule>>
    {
        private readonly ElForm _form;

        internal FormRules(ElForm form)
            : base(StringComparer.Ordinal)
        {
            _form = form;
        }

        /// <summary>获取或替换指定字段的规则列表；赋值后会通知表单刷新并重新校验。</summary>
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
        public new bool TryAdd(string key, List<ElFormRule> value)
        {
            var added = base.TryAdd(key, value);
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

        /// <summary>移除指定字段的规则列表；移除成功时通知表单刷新与重校验。</summary>
        /// <param name="key">字段名。</param>
        /// <param name="value">被移除的规则列表。</param>
        /// <returns>是否移除了规则。</returns>
        public new bool Remove(string key, out List<ElFormRule> value)
        {
            var removed = base.Remove(key, out value!);
            if (removed)
            {
                _form.NotifyFormRulesChanged();
            }

            return removed;
        }

        /// <summary>清空全部规则；存在规则时通知表单刷新与重校验。</summary>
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
