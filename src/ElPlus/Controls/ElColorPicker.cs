using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace ElPlus;

/// <summary>
/// Element Plus 风格颜色选择器。用法：<c>&lt;el:ElColorPicker Value="{Binding Color}" ShowAlpha="True" /&gt;</c>。
/// <para>
/// 对应 Element Plus 的 <c>el-color-picker</c>：触发区展示当前色块与十六进制文本，下拉面板（统一经
/// <see cref="OverlayManager"/> 显示）提供预设色板与 HEX 输入（支持 <c>#RGB</c> / <c>#RRGGBB</c> /
/// <c>#AARRGGBB</c>，<see cref="ShowAlpha"/> 控制是否允许带透明度），支持 <see cref="Predefine"/> 自定义色板、
/// 清空与键盘操作。
/// </para>
/// </summary>
[TemplatePart(Name = PartRoot, Type = typeof(Border))]
[TemplatePart(Name = PartClear, Type = typeof(Button))]
public class ElColorPicker : Control, IElFormControl
{
    /// <summary>模板根元素部件名。</summary>
    public const string PartRoot = "PART_Root";

    /// <summary>清除按钮部件名。</summary>
    public const string PartClear = "PART_Clear";

    private static readonly DependencyPropertyKey DisplayTextPropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(DisplayText),
        typeof(string),
        typeof(ElColorPicker),
        new FrameworkPropertyMetadata(string.Empty));

    private static readonly DependencyPropertyKey HasSelectionPropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(HasSelection),
        typeof(bool),
        typeof(ElColorPicker),
        new FrameworkPropertyMetadata(false));

    private static readonly DependencyPropertyKey SwatchBrushPropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(SwatchBrush),
        typeof(Brush),
        typeof(ElColorPicker),
        new FrameworkPropertyMetadata(null));

    private static readonly DependencyPropertyKey PresetOptionsPropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(PresetOptions),
        typeof(IReadOnlyList<ElColorOption>),
        typeof(ElColorPicker),
        new FrameworkPropertyMetadata(Array.Empty<ElColorOption>()));

    private Border? _root;
    private Button? _clearButton;
    private OverlayHandle? _handle;
    private Border? _surface;
    private ItemsControl? _presetControl;
    private TextBox? _hexBox;
    private bool _suppressDropDownChange;
    private bool _initialCaptured;
    private string? _initialValue;

    static ElColorPicker()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(ElColorPicker), new FrameworkPropertyMetadata(typeof(ElColorPicker)));
    }

    /// <summary>初始化颜色选择器并监听加载 / 卸载事件。</summary>
    public ElColorPicker()
    {
        Predefine.CollectionChanged += OnPredefineChanged;
        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
        UpdateVisuals();
    }

    /// <summary>自定义预设色板；为空时使用 <see cref="ElColorUtil.DefaultPresets"/>。</summary>
    public ObservableCollection<string> Predefine { get; } = new();

    /// <summary>颜色值（十六进制文本，双向绑定默认开启），默认 null。</summary>
    public static readonly DependencyProperty ValueProperty = DependencyProperty.Register(
        nameof(Value),
        typeof(string),
        typeof(ElColorPicker),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnValueChanged, CoerceValue));

    /// <summary>是否允许带透明度的 8 位 ARGB 颜色，默认 false。</summary>
    public static readonly DependencyProperty ShowAlphaProperty = DependencyProperty.Register(
        nameof(ShowAlpha),
        typeof(bool),
        typeof(ElColorPicker),
        new FrameworkPropertyMetadata(false, OnValueChanged));

    /// <summary>是否可清空，默认 false。</summary>
    public static readonly DependencyProperty ClearableProperty = DependencyProperty.Register(
        nameof(Clearable),
        typeof(bool),
        typeof(ElColorPicker),
        new FrameworkPropertyMetadata(false));

    /// <summary>占位提示文本，默认 null。</summary>
    public static readonly DependencyProperty PlaceholderProperty = DependencyProperty.Register(
        nameof(Placeholder),
        typeof(string),
        typeof(ElColorPicker),
        new FrameworkPropertyMetadata(null));

    /// <summary>下拉面板是否打开（双向绑定默认开启），默认 false。</summary>
    public static readonly DependencyProperty IsDropDownOpenProperty = DependencyProperty.Register(
        nameof(IsDropDownOpen),
        typeof(bool),
        typeof(ElColorPicker),
        new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnDropDownOpenChanged));

    /// <summary>控件尺寸；null 表示继承 <see cref="ElSizeScope"/> 作用域，默认 null。</summary>
    public static readonly DependencyProperty SizeProperty = ElSizeScope.AddOwner(typeof(ElColorPicker));

    /// <summary>当前显示文本（规范化后的颜色值，只读），未选中时为空字符串。</summary>
    public static readonly DependencyProperty DisplayTextProperty = DisplayTextPropertyKey.DependencyProperty;

    /// <summary>当前是否存在选中值（只读）。</summary>
    public static readonly DependencyProperty HasSelectionProperty = HasSelectionPropertyKey.DependencyProperty;

    /// <summary>当前选中颜色的色块画刷（只读），未选中时为 null。</summary>
    public static readonly DependencyProperty SwatchBrushProperty = SwatchBrushPropertyKey.DependencyProperty;

    /// <summary>当前预设色板选项（只读，含选中标记）。</summary>
    public static readonly DependencyProperty PresetOptionsProperty = PresetOptionsPropertyKey.DependencyProperty;

    /// <summary>颜色值（十六进制文本），默认 null。</summary>
    public string? Value
    {
        get => (string?)GetValue(ValueProperty);
        set => SetValue(ValueProperty, value);
    }

    /// <summary>是否允许带透明度的 8 位 ARGB 颜色，默认 false。</summary>
    public bool ShowAlpha
    {
        get => (bool)GetValue(ShowAlphaProperty);
        set => SetValue(ShowAlphaProperty, value);
    }

    /// <summary>是否可清空，默认 false。</summary>
    public bool Clearable
    {
        get => (bool)GetValue(ClearableProperty);
        set => SetValue(ClearableProperty, value);
    }

    /// <summary>占位提示文本，默认 null。</summary>
    public string? Placeholder
    {
        get => (string?)GetValue(PlaceholderProperty);
        set => SetValue(PlaceholderProperty, value);
    }

    /// <summary>下拉面板是否打开，默认 false。</summary>
    public bool IsDropDownOpen
    {
        get => (bool)GetValue(IsDropDownOpenProperty);
        set => SetValue(IsDropDownOpenProperty, value);
    }

    /// <summary>控件尺寸；null 表示继承 <see cref="ElSizeScope"/> 作用域。</summary>
    public ElSize? Size
    {
        get => ElSizeScope.GetSize(this);
        set => ElSizeScope.SetSize(this, value);
    }

    /// <summary>当前显示文本（只读）。</summary>
    public string DisplayText => (string?)GetValue(DisplayTextProperty) ?? string.Empty;

    /// <summary>当前是否存在选中值（只读）。</summary>
    public bool HasSelection => (bool)GetValue(HasSelectionProperty);

    /// <summary>当前选中颜色的色块画刷（只读）。</summary>
    public Brush? SwatchBrush => (Brush?)GetValue(SwatchBrushProperty);

    /// <summary>当前预设色板选项（只读）。</summary>
    public IReadOnlyList<ElColorOption> PresetOptions => (IReadOnlyList<ElColorOption>?)GetValue(PresetOptionsProperty) ?? Array.Empty<ElColorOption>();

    /// <summary>颜色值发生变化时触发。</summary>
    public event EventHandler? ValueChanged;

    /// <inheritdoc />
    public override void OnApplyTemplate()
    {
        if (_root is not null)
        {
            _root.PreviewMouseLeftButtonDown -= OnRootPreviewMouseLeftButtonDown;
        }

        if (_clearButton is not null)
        {
            _clearButton.Click -= OnClearClick;
        }

        base.OnApplyTemplate();

        _root = GetTemplateChild(PartRoot) as Border;
        _clearButton = GetTemplateChild(PartClear) as Button;

        if (_root is not null)
        {
            _root.PreviewMouseLeftButtonDown += OnRootPreviewMouseLeftButtonDown;
        }

        if (_clearButton is not null)
        {
            _clearButton.Click += OnClearClick;
        }

        UpdateVisuals();
    }

    /// <inheritdoc />
    protected override void OnPreviewKeyDown(KeyEventArgs e)
    {
        base.OnPreviewKeyDown(e);
        if (e.Handled || !IsEnabled)
        {
            return;
        }

        switch (e.Key)
        {
            case Key.Down:
            case Key.Enter:
            case Key.Space:
                if (!IsDropDownOpen)
                {
                    IsDropDownOpen = true;
                    e.Handled = true;
                }

                break;
            case Key.Escape:
                if (IsDropDownOpen)
                {
                    IsDropDownOpen = false;
                    e.Handled = true;
                }

                break;
        }
    }

    /// <inheritdoc />
    protected override void OnLostKeyboardFocus(KeyboardFocusChangedEventArgs e)
    {
        base.OnLostKeyboardFocus(e);
        if (!IsDropDownOpen && !IsKeyboardFocusWithin)
        {
            ElValidate.RaiseValidateRequested(this, ElFormTrigger.Blur);
        }
    }

    /// <inheritdoc />
    object? IElFormControl.GetFormValue() => Value;

    /// <inheritdoc />
    void IElFormControl.ResetFormValue()
    {
        if (!_initialCaptured)
        {
            _initialValue = Value;
            _initialCaptured = true;
        }

        Value = _initialValue;
    }

    /// <summary>清除选中颜色并触发校验变化。</summary>
    public void ClearSelection()
    {
        SetCurrentValue(ValueProperty, null);
        ElValidate.RaiseValidateRequested(this, ElFormTrigger.Change);
        if (IsLoaded)
        {
            Focus();
        }
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        if (!_initialCaptured)
        {
            _initialValue = Value;
            _initialCaptured = true;
        }

        UpdateVisuals();
        if (IsDropDownOpen && _handle is null)
        {
            OpenDropDownInternal();
        }
    }

    private void OnUnloaded(object sender, RoutedEventArgs e)
    {
        if (IsDropDownOpen)
        {
            _suppressDropDownChange = true;
            SetCurrentValue(IsDropDownOpenProperty, false);
            _suppressDropDownChange = false;
        }

        CloseDropDownInternal();
    }

    private void OnPredefineChanged(object? sender, NotifyCollectionChangedEventArgs e) => UpdateVisuals();

    private static object? CoerceValue(DependencyObject d, object? value)
    {
        if (value is string text && ElColorUtil.TryNormalize(text, true, out var normalized))
        {
            return normalized;
        }

        return value;
    }

    private static void OnValueChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var picker = (ElColorPicker)d;
        picker.UpdateVisuals();
        picker.ValueChanged?.Invoke(picker, EventArgs.Empty);
    }

    private static void OnDropDownOpenChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var picker = (ElColorPicker)d;
        if (picker._suppressDropDownChange)
        {
            return;
        }

        if ((bool)e.NewValue)
        {
            picker.OpenDropDownInternal();
        }
        else
        {
            picker.CloseDropDownInternal();
        }
    }

    private void UpdateVisuals()
    {
        var value = Value;
        var has = !string.IsNullOrWhiteSpace(value);
        var display = has ? ElColorUtil.Normalize(value) : string.Empty;
        if (!string.Equals(DisplayText, display, StringComparison.Ordinal))
        {
            SetValue(DisplayTextPropertyKey, display);
        }

        if (!Equals(HasSelection, has))
        {
            SetValue(HasSelectionPropertyKey, has);
        }

        var brush = has ? ElColorUtil.ToBrush(value) : null;
        SetValue(SwatchBrushPropertyKey, brush);

        var source = Predefine.Count > 0 ? Predefine.ToList() : ElColorUtil.DefaultPresets.ToList();
        var options = new List<ElColorOption>(source.Count);
        foreach (var item in source)
        {
            if (!ElColorUtil.TryNormalize(item, true, out var normalized))
            {
                continue;
            }

            options.Add(new ElColorOption
            {
                Value = normalized,
                Brush = ElColorUtil.ToBrush(normalized),
                IsSelected = has && string.Equals(normalized, display, StringComparison.OrdinalIgnoreCase),
            });
        }

        SetValue(PresetOptionsPropertyKey, options);
        if (_presetControl is not null)
        {
            _presetControl.ItemsSource = options;
        }

        if (_hexBox is not null && !string.Equals(_hexBox.Text, display, StringComparison.Ordinal))
        {
            _hexBox.Text = display;
        }
    }

    private void OnRootPreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (!IsEnabled)
        {
            return;
        }

        var source = e.OriginalSource as DependencyObject;
        if (_clearButton is not null && (ReferenceEquals(source, _clearButton) || IsDescendant(source, _clearButton)))
        {
            return;
        }

        Focus();
        IsDropDownOpen = !IsDropDownOpen;
        e.Handled = true;
    }

    private void OnClearClick(object sender, RoutedEventArgs e)
    {
        e.Handled = true;
        ClearSelection();
    }

    private void OpenDropDownInternal()
    {
        if (_handle is not null || !IsLoaded)
        {
            return;
        }

        _surface = ElDropDown.CreateSurface(this, "ElColorPickerDropdownSurface");
        var root = new StackPanel();
        root.SetResourceReference(FrameworkElement.WidthProperty, "ElColorPickerPanelWidth");

        _presetControl = new ItemsControl
        {
            ItemsSource = PresetOptions,
            Focusable = false,
        };
        _presetControl.SetResourceReference(ItemsControl.ItemTemplateProperty, "ElColorPickerPresetTemplate");
        var wrapFactory = new FrameworkElementFactory(typeof(WrapPanel));
        _presetControl.ItemsPanel = new ItemsPanelTemplate(wrapFactory);
        _presetControl.PreviewMouseLeftButtonUp += OnPresetMouseLeftButtonUp;
        root.Children.Add(_presetControl);

        var hexRow = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            VerticalAlignment = VerticalAlignment.Center,
        };
        hexRow.SetResourceReference(FrameworkElement.MarginProperty, "ElColorPickerHexRowMargin");
        var label = new TextBlock { Text = "HEX", VerticalAlignment = VerticalAlignment.Center };
        label.SetResourceReference(TextBlock.FontSizeProperty, "ElColorPickerLabelFontSize");
        label.SetResourceReference(TextBlock.ForegroundProperty, "ElBrushTextSecondary");
        label.SetResourceReference(FrameworkElement.MarginProperty, "ElDatePickerTimeLabelMargin");
        hexRow.Children.Add(label);

        _hexBox = new TextBox { Text = DisplayText };
        if (TryFindResource("ElColorPickerHexInputStyle") is Style hexStyle)
        {
            _hexBox.Style = hexStyle;
        }

        _hexBox.PreviewKeyDown += OnHexBoxPreviewKeyDown;
        hexRow.Children.Add(_hexBox);
        root.Children.Add(hexRow);

        if (Clearable)
        {
            var clearButton = new Button { Content = "清空", HorizontalAlignment = HorizontalAlignment.Right };
            if (TryFindResource("ElColorPickerPanelButtonStyle") is Style panelButtonStyle)
            {
                clearButton.Style = panelButtonStyle;
            }

            clearButton.SetResourceReference(FrameworkElement.MarginProperty, "ElColorPickerHexRowMargin");
            clearButton.Click += OnPanelClearClick;
            root.Children.Add(clearButton);
        }

        _surface.Child = root;
        _surface.Loaded += OnSurfaceLoaded;

        var offset = ElDropDown.ReadDouble(this, "ElColorPickerDropdownOffset", 4d);
        _handle = ElDropDown.Show(this, _surface, offset, matchTargetWidth: false);
        _handle.Closed += OnOverlayClosed;

        if (_surface.IsLoaded)
        {
            _hexBox.Focus();
        }
    }

    private void CloseDropDownInternal()
    {
        var handle = _handle;
        _handle = null;
        if (handle is not null)
        {
            handle.Closed -= OnOverlayClosed;
            handle.Close();
        }

        CleanupAfterClose();
    }

    private void OnOverlayClosed(object? sender, EventArgs e)
    {
        _handle = null;
        if (IsDropDownOpen)
        {
            _suppressDropDownChange = true;
            try
            {
                SetCurrentValue(IsDropDownOpenProperty, false);
            }
            finally
            {
                _suppressDropDownChange = false;
            }
        }

        CleanupAfterClose();
    }

    private void CleanupAfterClose()
    {
        if (_presetControl is not null)
        {
            _presetControl.PreviewMouseLeftButtonUp -= OnPresetMouseLeftButtonUp;
        }

        if (_hexBox is not null)
        {
            _hexBox.PreviewKeyDown -= OnHexBoxPreviewKeyDown;
        }

        if (_surface is not null)
        {
            _surface.Loaded -= OnSurfaceLoaded;
        }

        _presetControl = null;
        _hexBox = null;
        _surface = null;
        if (IsLoaded)
        {
            Focus();
        }
    }

    private void OnSurfaceLoaded(object sender, RoutedEventArgs e) => _hexBox?.Focus();

    private void OnPresetMouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        var option = FindPresetOption(e.OriginalSource) ?? FindPresetOption(e.Source);
        if (option is not null)
        {
            SetCurrentValue(ValueProperty, option.Value);
            ElValidate.RaiseValidateRequested(this, ElFormTrigger.Change);
            e.Handled = true;
        }
    }

    private static ElColorOption? FindPresetOption(object? source)
    {
        var node = source as DependencyObject;
        while (node is not null)
        {
            if (node is FrameworkElement { DataContext: ElColorOption option })
            {
                return option;
            }

            node = VisualTreeHelper.GetParent(node);
        }

        return null;
    }

    private void OnHexBoxPreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            ApplyHex(close: true);
            e.Handled = true;
        }
        else if (e.Key == Key.Escape)
        {
            IsDropDownOpen = false;
            e.Handled = true;
        }
    }

    private void ApplyHex(bool close)
    {
        if (_hexBox is null)
        {
            return;
        }

        var text = _hexBox.Text;
        if (string.IsNullOrWhiteSpace(text))
        {
            if (Value is not null)
            {
                SetCurrentValue(ValueProperty, null);
                ElValidate.RaiseValidateRequested(this, ElFormTrigger.Change);
            }

            if (close)
            {
                IsDropDownOpen = false;
            }

            return;
        }

        if (ElColorUtil.TryNormalize(text, ShowAlpha, out var normalized))
        {
            SetCurrentValue(ValueProperty, normalized);
            ElValidate.RaiseValidateRequested(this, ElFormTrigger.Change);
            if (close)
            {
                IsDropDownOpen = false;
            }
        }
        else
        {
            _hexBox.Text = DisplayText;
        }
    }

    private void OnPanelClearClick(object sender, RoutedEventArgs e)
    {
        SetCurrentValue(ValueProperty, null);
        ElValidate.RaiseValidateRequested(this, ElFormTrigger.Change);
        IsDropDownOpen = false;
    }

    private static bool IsDescendant(DependencyObject? node, DependencyObject ancestor)
    {
        while (node is not null)
        {
            if (ReferenceEquals(node, ancestor))
            {
                return true;
            }

            node = VisualTreeHelper.GetParent(node);
        }

        return false;
    }
}
