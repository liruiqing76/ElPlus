using System.Collections;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;

namespace ElPlus;

/// <summary>
/// 复选框组，对应 Element Plus 的 <c>el-checkbox-group</c>。
/// 用法：<c>&lt;el:ElCheckboxGroup SelectedValues="{Binding Hobbies}"&gt; ... &lt;/el:ElCheckboxGroup&gt;</c>，
/// 子元素直接写 <see cref="ElCheckbox"/> / <see cref="ElCheckboxButton"/>。
/// <para>
/// 纯布局面板（<see cref="Panel"/> 派生）：横向排布子项（间距取 <c>ElCheckboxGroupGap</c> 令牌），
/// 维护选中值集合（每次变化写入新的 <see cref="IList"/> 实例以触发绑定更新），并同步各复选框的选中状态。
/// </para>
/// </summary>
public class ElCheckboxGroup : Panel, IElFormControl
{
    private bool _syncing;
    private IList? _initialValues;
    private bool _initialCaptured;

    /// <summary>当前选中的值集合（双向绑定默认开启），默认 null 视为空集合。</summary>
    public static readonly DependencyProperty SelectedValuesProperty = DependencyProperty.Register(
        nameof(SelectedValues),
        typeof(IList),
        typeof(ElCheckboxGroup),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnSelectedValuesChanged));

    /// <summary>控件尺寸；null 表示继承 <see cref="ElSizeScope"/> 作用域，默认 null。</summary>
    public static readonly DependencyProperty SizeProperty = ElSizeScope.AddOwner(typeof(ElCheckboxGroup));

    /// <summary>初始化复选框组并监听子复选框的选中 / 取消事件。</summary>
    public ElCheckboxGroup()
    {
        AddHandler(ToggleButton.CheckedEvent, new RoutedEventHandler(OnCheckboxToggled));
        AddHandler(ToggleButton.UncheckedEvent, new RoutedEventHandler(OnCheckboxToggled));
        Loaded += OnLoaded;
    }

    /// <summary>当前选中的值集合，默认 null。</summary>
    public IList? SelectedValues
    {
        get => (IList?)GetValue(SelectedValuesProperty);
        set => SetValue(SelectedValuesProperty, value);
    }

    /// <summary>控件尺寸；null 表示继承 <see cref="ElSizeScope"/> 作用域。</summary>
    public ElSize? Size
    {
        get => ElSizeScope.GetSize(this);
        set => ElSizeScope.SetSize(this, value);
    }

    /// <summary>用户勾选 / 取消勾选后触发。</summary>
    public event EventHandler? SelectionChanged;

    /// <inheritdoc />
    object? IElFormControl.GetFormValue() => SelectedValues;

    /// <inheritdoc />
    void IElFormControl.ResetFormValue()
    {
        if (!_initialCaptured)
        {
            _initialValues = CloneValues(SelectedValues);
            _initialCaptured = true;
        }

        SelectedValues = CloneValues(_initialValues);
    }

    /// <inheritdoc />
    protected override Size MeasureOverride(Size availableSize)
    {
        double width = 0;
        double height = 0;
        var gap = ResolveGap();
        var index = 0;
        foreach (UIElement child in InternalChildren)
        {
            if (child.Visibility != Visibility.Visible)
            {
                continue;
            }

            child.Measure(new Size(double.PositiveInfinity, availableSize.Height));
            if (index > 0)
            {
                width += gap;
            }

            width += child.DesiredSize.Width;
            height = Math.Max(height, child.DesiredSize.Height);
            index++;
        }

        return new Size(width, height);
    }

    /// <inheritdoc />
    protected override Size ArrangeOverride(Size finalSize)
    {
        var gap = ResolveGap();
        double x = 0;
        foreach (UIElement child in InternalChildren)
        {
            if (child.Visibility != Visibility.Visible)
            {
                continue;
            }

            var width = child.DesiredSize.Width;
            var height = child.DesiredSize.Height;
            child.Arrange(new Rect(x, 0, width, height));
            x += width + gap;
        }

        return finalSize;
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        if (!_initialCaptured)
        {
            _initialValues = CloneValues(SelectedValues);
            _initialCaptured = true;
        }

        SyncCheckboxesFromValues();
    }

    private static void OnSelectedValuesChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
        ((ElCheckboxGroup)d).SyncCheckboxesFromValues();

    private void OnCheckboxToggled(object sender, RoutedEventArgs e)
    {
        if (_syncing || e.OriginalSource is not ElCheckbox checkbox || !checkbox.IsEnabled)
        {
            return;
        }

        var value = checkbox.EffectiveValue;
        var list = new List<object?>();
        if (SelectedValues is not null)
        {
            foreach (var item in SelectedValues)
            {
                list.Add(item);
            }
        }

        if (checkbox.IsChecked == true)
        {
            if (!list.Any(v => Equals(v, value)))
            {
                list.Add(value);
            }
        }
        else
        {
            list.RemoveAll(v => Equals(v, value));
        }

        SelectedValues = list;
        SyncCheckboxesFromValues();
        SelectionChanged?.Invoke(this, EventArgs.Empty);
        ElValidate.RaiseValidateRequested(this, ElFormTrigger.Change);
    }

    private void SyncCheckboxesFromValues()
    {
        _syncing = true;
        try
        {
            var values = SelectedValues;
            foreach (var checkbox in Checkboxes())
            {
                var selected = values is not null && ContainsValue(values, checkbox.EffectiveValue);
                checkbox.SuppressValidation = true;
                try
                {
                    checkbox.IsChecked = selected;
                }
                finally
                {
                    checkbox.SuppressValidation = false;
                }
            }
        }
        finally
        {
            _syncing = false;
        }
    }

    private static bool ContainsValue(IList values, object? value)
    {
        foreach (var item in values)
        {
            if (Equals(item, value))
            {
                return true;
            }
        }

        return false;
    }

    private static IList? CloneValues(IList? source)
    {
        if (source is null)
        {
            return null;
        }

        var list = new List<object?>();
        foreach (var item in source)
        {
            list.Add(item);
        }

        return list;
    }

    private IEnumerable<ElCheckbox> Checkboxes()
    {
        foreach (UIElement child in InternalChildren)
        {
            if (child is ElCheckbox checkbox)
            {
                yield return checkbox;
            }
        }
    }

    private double ResolveGap() => TryFindResource("ElCheckboxGroupGap") is double gap ? gap : 24d;
}
