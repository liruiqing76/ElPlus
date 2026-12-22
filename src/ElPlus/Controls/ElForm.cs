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

    /// <summary>校验失败时是否显示错误文案，默认 true。</summary>
    public static readonly DependencyProperty ShowMessageProperty = DependencyProperty.Register(
        nameof(ShowMessage),
        typeof(bool),
        typeof(ElForm),
        new FrameworkPropertyMetadata(true, OnFormSettingsChanged));

    /// <summary>控件尺寸；设置后沿作用域继承给表单内的输入控件，默认 null（继承祖先作用域）。</summary>
    public static readonly DependencyProperty SizeProperty = ElSizeScope.AddOwner(typeof(ElForm));

    /// <summary>按字段名（<see cref="ElFormItem.Prop"/>）集中配置的校验规则；与表单项自身的 <see cref="ElFormItem.Rules"/> 合并生效。</summary>
    public Dictionary<string, List<ElFormRule>> Rules { get; } = new(StringComparer.Ordinal);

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

    /// <summary>校验失败时是否显示错误文案，默认 true。</summary>
    public bool ShowMessage
    {
        get => (bool)GetValue(ShowMessageProperty);
        set => SetValue(ShowMessageProperty, value);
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

    private static void OnFormSettingsChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
        ((ElForm)d).NotifySettingsChanged();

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
        foreach (var item in items)
        {
            var ok = await item.ValidateAsync(trigger);
            if (!ok)
            {
                errors[item.FieldKey] = item.Error ?? string.Empty;
            }
        }

        return new ElFormValidateResult(errors.Count == 0, errors);
    }
}
