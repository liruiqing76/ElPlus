using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;

namespace ElPlus;

/// <summary>单选 / 复选框组的排布方向。</summary>
public enum ElGroupDirection
{
    /// <summary>横向排布（默认）。</summary>
    Horizontal,

    /// <summary>纵向排布。</summary>
    Vertical,
}

/// <summary>
/// 单选框组，对应 Element Plus 的 <c>el-radio-group</c>。
/// 用法：<c>&lt;el:ElRadioGroup SelectedValue="{Binding Gender}"&gt; ... &lt;/el:ElRadioGroup&gt;</c>，
/// 子元素直接写 <see cref="ElRadio"/> / <see cref="ElRadioButton"/>。
/// <para>
/// 这是纯布局面板（<see cref="Panel"/> 派生）：负责横向排布子项（间距取 <c>ElRadioGroupGap</c> 令牌）
/// 并同步 <see cref="SelectedValue"/> 与各单选框的选中状态，不拥有模板与样式（登记在守卫测试白名单）。
/// </para>
/// </summary>
public class ElRadioGroup : Panel, IElFormControl
{
    private bool _syncing;
    private object? _initialValue;
    private bool _initialCaptured;

    /// <summary>当前选中值（双向绑定默认开启），默认 null。</summary>
    public static readonly DependencyProperty SelectedValueProperty = DependencyProperty.Register(
        nameof(SelectedValue),
        typeof(object),
        typeof(ElRadioGroup),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnSelectedValueChanged));

    /// <summary>控件尺寸；null 表示继承 <see cref="ElSizeScope"/> 作用域，默认 null。</summary>
    public static readonly DependencyProperty SizeProperty = ElSizeScope.AddOwner(typeof(ElRadioGroup));

    /// <summary>子项排布方向，默认 <see cref="ElGroupDirection.Horizontal"/>。</summary>
    public static readonly DependencyProperty DirectionProperty = DependencyProperty.Register(
        nameof(Direction),
        typeof(ElGroupDirection),
        typeof(ElRadioGroup),
        new FrameworkPropertyMetadata(ElGroupDirection.Horizontal, FrameworkPropertyMetadataOptions.AffectsMeasure));

    /// <summary>初始化单选框组并监听子单选框的选中事件。</summary>
    public ElRadioGroup()
    {
        AddHandler(ToggleButton.CheckedEvent, new RoutedEventHandler(OnRadioChecked));
        Loaded += OnLoaded;
    }

    /// <summary>当前选中值，默认 null。</summary>
    public object? SelectedValue
    {
        get => GetValue(SelectedValueProperty);
        set => SetValue(SelectedValueProperty, value);
    }

    /// <summary>控件尺寸；null 表示继承 <see cref="ElSizeScope"/> 作用域。</summary>
    public ElSize? Size
    {
        get => ElSizeScope.GetSize(this);
        set => ElSizeScope.SetSize(this, value);
    }

    /// <summary>子项排布方向，默认 <see cref="ElGroupDirection.Horizontal"/>。</summary>
    public ElGroupDirection Direction
    {
        get => (ElGroupDirection)GetValue(DirectionProperty);
        set => SetValue(DirectionProperty, value);
    }

    /// <inheritdoc />
    object? IElFormControl.GetFormValue() => SelectedValue;

    /// <inheritdoc />
    void IElFormControl.ResetFormValue()
    {
        if (!_initialCaptured)
        {
            _initialValue = SelectedValue;
            _initialCaptured = true;
        }

        SelectedValue = _initialValue;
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
            if (Direction == ElGroupDirection.Vertical)
            {
                if (index > 0)
                {
                    height += gap;
                }

                width = Math.Max(width, child.DesiredSize.Width);
                height += child.DesiredSize.Height;
            }
            else
            {
                if (index > 0)
                {
                    width += gap;
                }

                width += child.DesiredSize.Width;
                height = Math.Max(height, child.DesiredSize.Height);
            }

            index++;
        }

        return new Size(width, height);
    }

    /// <inheritdoc />
    protected override Size ArrangeOverride(Size finalSize)
    {
        var gap = ResolveGap();
        double x = 0;
        double y = 0;
        foreach (UIElement child in InternalChildren)
        {
            if (child.Visibility != Visibility.Visible)
            {
                continue;
            }

            var width = child.DesiredSize.Width;
            var height = child.DesiredSize.Height;
            if (Direction == ElGroupDirection.Vertical)
            {
                child.Arrange(new Rect(0, y, width, height));
                y += height + gap;
            }
            else
            {
                child.Arrange(new Rect(x, 0, width, height));
                x += width + gap;
            }
        }

        return finalSize;
    }

    /// <inheritdoc />
    protected override void OnVisualChildrenChanged(DependencyObject? visualAdded, DependencyObject? visualRemoved)
    {
        base.OnVisualChildrenChanged(visualAdded, visualRemoved);
        if (visualAdded is not null)
        {
            SyncRadiosFromValue();
        }
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        if (!_initialCaptured)
        {
            _initialValue = SelectedValue;
            _initialCaptured = true;
        }

        SyncRadiosFromValue();
    }

    private static void OnSelectedValueChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
        ((ElRadioGroup)d).SyncRadiosFromValue();

    private void OnRadioChecked(object sender, RoutedEventArgs e)
    {
        if (_syncing || e.OriginalSource is not ElRadio radio || !radio.IsEnabled)
        {
            return;
        }

        if (!Equals(SelectedValue, radio.EffectiveValue))
        {
            SelectedValue = radio.EffectiveValue;
        }

        SyncRadiosFromValue();
        ElValidate.RaiseValidateRequested(this, ElFormTrigger.Change);
    }

    private void SyncRadiosFromValue()
    {
        _syncing = true;
        try
        {
            var value = SelectedValue;
            foreach (var radio in Radios())
            {
                var selected = value is not null && Equals(radio.EffectiveValue, value);
                radio.SuppressValidation = true;
                try
                {
                    radio.IsChecked = selected;
                }
                finally
                {
                    radio.SuppressValidation = false;
                }
            }
        }
        finally
        {
            _syncing = false;
        }
    }

    private IEnumerable<ElRadio> Radios()
    {
        var list = new List<ElRadio>();
        Collect(this, list);
        return list;

        static void Collect(DependencyObject node, List<ElRadio> target)
        {
            foreach (var child in LogicalTreeHelper.GetChildren(node))
            {
                if (child is not DependencyObject dependencyObject)
                {
                    continue;
                }

                if (dependencyObject is ElRadio radio)
                {
                    target.Add(radio);
                }

                Collect(dependencyObject, target);
            }
        }
    }

    private double ResolveGap() => TryFindResource("ElRadioGroupGap") is double gap ? gap : 24d;
}
