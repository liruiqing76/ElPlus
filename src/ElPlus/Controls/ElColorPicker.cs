using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;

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
    private Border? _svPanel;
    private Border? _svThumb;
    private Border? _hueBar;
    private Border? _hueThumb;
    private bool _syncingPanel;
    private double _hue;
    private double _saturation;
    private double _value;
    private FrameworkElement? _eyedropRoot;
    private Window? _eyedropWindow;
    private byte[]? _eyedropPixels;
    private int _eyedropWidth;
    private int _eyedropHeight;
    private Button? _eyedropperButton;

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

    /// <summary>颜色值（按 <see cref="ColorFormat"/> 输出 hex / rgb() / hsl() 文本，双向绑定默认开启），默认 null。</summary>
    public static readonly DependencyProperty ValueProperty = DependencyProperty.Register(
        nameof(Value),
        typeof(string),
        typeof(ElColorPicker),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnValueChanged, CoerceValue));

    /// <summary>是否允许透明度，默认 false；false 时解析与输出都会剥离 alpha 通道。</summary>
    public static readonly DependencyProperty ShowAlphaProperty = DependencyProperty.Register(
        nameof(ShowAlpha),
        typeof(bool),
        typeof(ElColorPicker),
        new FrameworkPropertyMetadata(false, OnShowAlphaChanged));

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

    /// <summary>值输出与解析格式（Hex / Rgb / Hsl），默认 <see cref="ElColorFormat.Hex"/>；变更时会按新格式重写 <see cref="Value"/>。</summary>
    public static readonly DependencyProperty ColorFormatProperty = DependencyProperty.Register(
        nameof(ColorFormat),
        typeof(ElColorFormat),
        typeof(ElColorPicker),
        new FrameworkPropertyMetadata(ElColorFormat.Hex, OnFormatOptionChanged));

    /// <summary>是否为浮层传送模式（WPF 经 OverlayManager 显示，接受该属性以对齐 Element Plus），默认 true。</summary>
    public static readonly DependencyProperty TeleportedProperty = DependencyProperty.Register(
        nameof(Teleported),
        typeof(bool),
        typeof(ElColorPicker),
        new FrameworkPropertyMetadata(true));

    /// <summary>浮层样式资源键：设置后在资源中查找同名 Style 应用到下拉面板，默认 null。</summary>
    public static readonly DependencyProperty PopperClassProperty = DependencyProperty.Register(
        nameof(PopperClass),
        typeof(string),
        typeof(ElColorPicker),
        new FrameworkPropertyMetadata(null));

    /// <summary>面板是否显示吸管按钮（点击后从窗口绘制结果取色），默认 true。</summary>
    public static readonly DependencyProperty ShowEyedropperProperty = DependencyProperty.Register(
        nameof(ShowEyedropper),
        typeof(bool),
        typeof(ElColorPicker),
        new FrameworkPropertyMetadata(true));

    /// <summary>当前显示文本（按 <see cref="ColorFormat"/> 与 <see cref="ShowAlpha"/> 格式化后的颜色值，只读），未选中时为空字符串。</summary>
    public static readonly DependencyProperty DisplayTextProperty = DisplayTextPropertyKey.DependencyProperty;

    /// <summary>当前是否存在选中值（只读）。</summary>
    public static readonly DependencyProperty HasSelectionProperty = HasSelectionPropertyKey.DependencyProperty;

    /// <summary>当前选中颜色的色块画刷（只读），未选中时为 null。</summary>
    public static readonly DependencyProperty SwatchBrushProperty = SwatchBrushPropertyKey.DependencyProperty;

    /// <summary>当前预设色板选项（只读，含选中标记）。</summary>
    public static readonly DependencyProperty PresetOptionsProperty = PresetOptionsPropertyKey.DependencyProperty;

    /// <summary>颜色值（按 <see cref="ColorFormat"/> 输出文本），默认 null。</summary>
    public string? Value
    {
        get => (string?)GetValue(ValueProperty);
        set => SetValue(ValueProperty, value);
    }

    /// <summary>是否允许透明度，默认 false；false 时解析与输出都会剥离 alpha 通道。</summary>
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

    /// <summary>值输出与解析格式，默认 Hex；变更时按新格式重写 <see cref="Value"/>。</summary>
    public ElColorFormat ColorFormat
    {
        get => (ElColorFormat)GetValue(ColorFormatProperty);
        set => SetValue(ColorFormatProperty, value);
    }

    /// <summary>是否为浮层传送模式，默认 true。</summary>
    public bool Teleported
    {
        get => (bool)GetValue(TeleportedProperty);
        set => SetValue(TeleportedProperty, value);
    }

    /// <summary>浮层样式资源键，默认 null。</summary>
    public string? PopperClass
    {
        get => (string?)GetValue(PopperClassProperty);
        set => SetValue(PopperClassProperty, value);
    }

    /// <summary>面板是否显示吸管按钮，默认 true。</summary>
    public bool ShowEyedropper
    {
        get => (bool)GetValue(ShowEyedropperProperty);
        set => SetValue(ShowEyedropperProperty, value);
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
        var picker = (ElColorPicker)d;
        if (value is not string text || string.IsNullOrWhiteSpace(text))
        {
            return value;
        }

        if (!ElColorPickerMath.TryParseColor(text, true, out var color))
        {
            return value;
        }

        return ElColorPickerMath.Format(color, picker.ColorFormat, picker.ShowAlpha);
    }

    private static void OnValueChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var picker = (ElColorPicker)d;
        picker.UpdateVisuals();
        picker.SyncPanelFromValue();
        picker.ValueChanged?.Invoke(picker, EventArgs.Empty);
    }

    private static void OnFormatOptionChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var picker = (ElColorPicker)d;
        RecanonicalizeValue(picker);
        picker.UpdateVisuals();
        picker.SyncPanelFromValue();
    }

    private static void OnShowAlphaChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var picker = (ElColorPicker)d;
        RecanonicalizeValue(picker);
        picker.UpdateVisuals();
        picker.SyncPanelFromValue();
    }

    private static void RecanonicalizeValue(ElColorPicker picker)
    {
        if (picker.Value is not string text || string.IsNullOrWhiteSpace(text))
        {
            return;
        }

        if (!ElColorPickerMath.TryParseColor(text, true, out var color))
        {
            return;
        }

        var canonical = ElColorPickerMath.Format(color, picker.ColorFormat, picker.ShowAlpha);
        if (!string.Equals(canonical, text, StringComparison.Ordinal))
        {
            picker.SetCurrentValue(ValueProperty, canonical);
        }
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

    private string FormatDisplay(string value)
    {
        if (ElColorPickerMath.TryParseColor(value, true, out var color))
        {
            return ElColorPickerMath.Format(color, ColorFormat, ShowAlpha);
        }

        return ColorFormat == ElColorFormat.Hex ? ElColorUtil.Normalize(value) : value;
    }

    private void UpdateVisuals()
    {
        var value = Value;
        var has = !string.IsNullOrWhiteSpace(value);
        var display = has ? FormatDisplay(value!) : string.Empty;
        if (!string.Equals(DisplayText, display, StringComparison.Ordinal))
        {
            SetValue(DisplayTextPropertyKey, display);
        }

        if (!Equals(HasSelection, has))
        {
            SetValue(HasSelectionPropertyKey, has);
        }

        string? currentKey = null;
        if (has && ElColorPickerMath.TryParseColor(value, true, out var currentColor))
        {
            currentKey = ElColorPickerMath.Format(currentColor, ElColorFormat.Hex, ShowAlpha);
        }

        Brush? brush = null;
        if (currentKey is not null && ElColorUtil.TryParse(currentKey, out var swatchColor))
        {
            brush = ElColorPickerMath.ToBrush(swatchColor);
        }

        SetValue(SwatchBrushPropertyKey, brush);

        var source = Predefine.Count > 0 ? Predefine.ToList() : ElColorUtil.DefaultPresets.ToList();
        var options = new List<ElColorOption>(source.Count);
        foreach (var item in source)
        {
            if (!ElColorUtil.TryNormalize(item, true, out var normalized))
            {
                continue;
            }

            var presetKey = ElColorPickerMath.TryParseColor(normalized, true, out var presetColor)
                ? ElColorPickerMath.Format(presetColor, ElColorFormat.Hex, ShowAlpha)
                : normalized;
            options.Add(new ElColorOption
            {
                Value = normalized,
                Brush = ElColorUtil.ToBrush(normalized),
                IsSelected = currentKey is not null && string.Equals(presetKey, currentKey, StringComparison.OrdinalIgnoreCase),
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
        if (!string.IsNullOrWhiteSpace(PopperClass) && TryFindResource(PopperClass!) is Style popperStyle)
        {
            _surface.Style = popperStyle;
        }

        var root = new StackPanel();
        root.SetResourceReference(FrameworkElement.WidthProperty, "ElColorPickerPanelWidth");

        BuildHsvPanel(root);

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

        if (ShowEyedropper)
        {
            _eyedropperButton = new Button { Content = ElLocale.For(this).ColorPickerEyedropper, HorizontalAlignment = HorizontalAlignment.Right };
            if (TryFindResource("ElColorPickerPanelButtonStyle") is Style eyedropperStyle)
            {
                _eyedropperButton.Style = eyedropperStyle;
            }

            _eyedropperButton.SetResourceReference(FrameworkElement.MarginProperty, "ElColorPickerHexRowMargin");
            _eyedropperButton.Click += OnEyedropperClick;
            root.Children.Add(_eyedropperButton);
        }

        if (Clearable)
        {
            var clearButton = new Button { Content = ElLocale.For(this).ClearText, HorizontalAlignment = HorizontalAlignment.Right };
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

        SyncPanelFromValue(force: true);
        if (_surface.IsLoaded)
        {
            _hexBox.Focus();
        }
    }

    private double ReadTokenDouble(string key, double fallback) =>
        TryFindResource(key) is double value ? value : fallback;

    private void BuildHsvPanel(StackPanel root)
    {
        var panelSize = ReadTokenDouble("ElColorPickerPanelWidth", 220d);
        var thumbSize = ReadTokenDouble("ElColorPickerPresetSize", 12d);

        _svPanel = new Border
        {
            Width = panelSize,
            Height = panelSize * 0.65,
            ClipToBounds = true,
            Cursor = Cursors.Cross,
            Background = ElColorPickerMath.CreateSaturationLayer(0),
        };
        _svPanel.SetResourceReference(FrameworkElement.MarginProperty, "ElColorPickerHexRowMargin");
        var svGrid = new Grid();
        var valueLayer = new Border
        {
            Background = ElColorPickerMath.CreateValueLayer(),
            IsHitTestVisible = false,
        };
        svGrid.Children.Add(valueLayer);

        _svThumb = new Border
        {
            Width = thumbSize,
            Height = thumbSize,
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Top,
            IsHitTestVisible = false,
            Background = ElColorPickerMath.ToBrush(ElColorPickerMath.CreateColor(255, 255, 255, 255)),
            RenderTransform = new TranslateTransform(),
        };
        _svThumb.SetResourceReference(Border.BorderBrushProperty, "ElBrushWhite");
        _svThumb.SetResourceReference(Border.BorderThicknessProperty, "ElColorPickerBorderWidth");
        _svThumb.SetResourceReference(Border.CornerRadiusProperty, "ElCornerRadiusCircle");
        svGrid.Children.Add(_svThumb);
        _svPanel.Child = svGrid;
        _svPanel.MouseLeftButtonDown += OnSvMouseDown;
        _svPanel.MouseMove += OnSvMouseMove;
        _svPanel.MouseLeftButtonUp += OnSvMouseUp;
        _svPanel.SizeChanged += OnPanelSizeChanged;
        root.Children.Add(_svPanel);

        _hueBar = new Border
        {
            Height = thumbSize,
            Cursor = Cursors.SizeWE,
            Background = ElColorPickerMath.CreateHueLayer(),
        };
        _hueThumb = new Border
        {
            Width = thumbSize,
            Height = thumbSize,
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Center,
            IsHitTestVisible = false,
            Background = ElColorPickerMath.ToBrush(ElColorPickerMath.CreateColor(255, 255, 255, 255)),
            RenderTransform = new TranslateTransform(),
        };
        var hueGrid = new Grid();
        hueGrid.Children.Add(_hueThumb);
        _hueBar.Child = hueGrid;
        _hueThumb.SetResourceReference(Border.BorderBrushProperty, "ElBrushWhite");
        _hueThumb.SetResourceReference(Border.BorderThicknessProperty, "ElColorPickerBorderWidth");
        _hueThumb.SetResourceReference(Border.CornerRadiusProperty, "ElCornerRadiusCircle");
        _hueBar.SetResourceReference(FrameworkElement.MarginProperty, "ElColorPickerHexRowMargin");
        _hueBar.MouseLeftButtonDown += OnHueMouseDown;
        _hueBar.MouseMove += OnHueMouseMove;
        _hueBar.MouseLeftButtonUp += OnHueMouseUp;
        _hueBar.SizeChanged += OnPanelSizeChanged;
        root.Children.Add(_hueBar);
    }

    private void OnPanelSizeChanged(object sender, SizeChangedEventArgs e) => UpdatePanelVisuals();

    private void OnSvMouseDown(object sender, MouseButtonEventArgs e)
    {
        if (_svPanel is null)
        {
            return;
        }

        _svPanel.CaptureMouse();
        UpdateSvFromPoint(e.GetPosition(_svPanel));
        e.Handled = true;
    }

    private void OnSvMouseMove(object sender, MouseEventArgs e)
    {
        if (_svPanel is not null && _svPanel.IsMouseCaptured && e.LeftButton == MouseButtonState.Pressed)
        {
            UpdateSvFromPoint(e.GetPosition(_svPanel));
        }
    }

    private void OnSvMouseUp(object sender, MouseButtonEventArgs e)
    {
        if (_svPanel is not null && _svPanel.IsMouseCaptured)
        {
            _svPanel.ReleaseMouseCapture();
        }
    }

    private void UpdateSvFromPoint(Point point)
    {
        if (_svPanel is null)
        {
            return;
        }

        var width = Math.Max(1, _svPanel.ActualWidth);
        var height = Math.Max(1, _svPanel.ActualHeight);
        _saturation = Math.Clamp(point.X / width, 0, 1);
        _value = 1 - Math.Clamp(point.Y / height, 0, 1);
        ApplyHsvToValue();
    }

    private void OnHueMouseDown(object sender, MouseButtonEventArgs e)
    {
        if (_hueBar is null)
        {
            return;
        }

        _hueBar.CaptureMouse();
        UpdateHueFromPoint(e.GetPosition(_hueBar));
        e.Handled = true;
    }

    private void OnHueMouseMove(object sender, MouseEventArgs e)
    {
        if (_hueBar is not null && _hueBar.IsMouseCaptured && e.LeftButton == MouseButtonState.Pressed)
        {
            UpdateHueFromPoint(e.GetPosition(_hueBar));
        }
    }

    private void OnHueMouseUp(object sender, MouseButtonEventArgs e)
    {
        if (_hueBar is not null && _hueBar.IsMouseCaptured)
        {
            _hueBar.ReleaseMouseCapture();
        }
    }

    private void UpdateHueFromPoint(Point point)
    {
        if (_hueBar is null)
        {
            return;
        }

        var width = Math.Max(1, _hueBar.ActualWidth);
        _hue = Math.Clamp(point.X / width, 0, 1) * 360d;
        ApplyHsvToValue();
    }

    private void ApplyHsvToValue()
    {
        var alpha = (byte)255;
        if (ShowAlpha && ElColorPickerMath.TryParseColor(Value, true, out var current))
        {
            alpha = current.A;
        }

        var color = ElColorPickerMath.FromHsv(_hue, _saturation, _value, ShowAlpha ? alpha : (byte)255);
        var canonical = ElColorPickerMath.Format(color, ColorFormat, ShowAlpha);
        _syncingPanel = true;
        try
        {
            SetCurrentValue(ValueProperty, canonical);
            ElValidate.RaiseValidateRequested(this, ElFormTrigger.Change);
        }
        finally
        {
            _syncingPanel = false;
        }

        UpdatePanelVisuals();
    }

    private void SyncPanelFromValue(bool force = false)
    {
        if ((_syncingPanel && !force) || _svPanel is null)
        {
            return;
        }

        if (ElColorPickerMath.TryParseColor(Value, true, out var color))
        {
            ElColorPickerMath.ToHsv(color, out _hue, out _saturation, out _value);
        }

        UpdatePanelVisuals();
    }

    private void UpdatePanelVisuals()
    {
        if (_svPanel is not null)
        {
            _svPanel.Background = ElColorPickerMath.CreateSaturationLayer(_hue);
        }

        if (_svThumb is not null && _svPanel is not null)
        {
            var thumbSize = ReadTokenDouble("ElColorPickerPresetSize", 12d);
            var width = Math.Max(1, _svPanel.ActualWidth) - thumbSize;
            var height = Math.Max(1, _svPanel.ActualHeight) - thumbSize;
            if (_svThumb.RenderTransform is TranslateTransform svTransform)
            {
                svTransform.X = Math.Max(0, _saturation * width);
                svTransform.Y = Math.Max(0, (1 - _value) * height);
            }
        }

        if (_hueThumb is not null && _hueBar is not null)
        {
            var thumbSize = ReadTokenDouble("ElColorPickerPresetSize", 12d);
            var width = Math.Max(1, _hueBar.ActualWidth) - thumbSize;
            if (_hueThumb.RenderTransform is TranslateTransform hueTransform)
            {
                hueTransform.X = Math.Max(0, (_hue / 360d) * width);
            }
        }
    }

    private void OnEyedropperClick(object sender, RoutedEventArgs e)
    {
        StartEyedropper();
        e.Handled = true;
    }

    private void StartEyedropper()
    {
        var window = Window.GetWindow(this);
        if (window?.Content is not FrameworkElement content)
        {
            return;
        }

        var width = (int)Math.Ceiling(content.ActualWidth);
        var height = (int)Math.Ceiling(content.ActualHeight);
        if (width <= 0 || height <= 0)
        {
            return;
        }

        var bitmap = new RenderTargetBitmap(width, height, 96, 96, PixelFormats.Pbgra32);
        bitmap.Render(content);
        var pixels = new byte[width * height * 4];
        bitmap.CopyPixels(pixels, width * 4, 0);

        StopEyedropper();
        _eyedropWindow = window;
        _eyedropRoot = content;
        _eyedropPixels = pixels;
        _eyedropWidth = width;
        _eyedropHeight = height;
        window.AddHandler(UIElement.PreviewMouseLeftButtonDownEvent, new MouseButtonEventHandler(OnEyedropMouseDown), true);
        window.PreviewKeyDown += OnEyedropKeyDown;
    }

    private void StopEyedropper()
    {
        if (_eyedropWindow is not null)
        {
            _eyedropWindow.RemoveHandler(UIElement.PreviewMouseLeftButtonDownEvent, new MouseButtonEventHandler(OnEyedropMouseDown));
            _eyedropWindow.PreviewKeyDown -= OnEyedropKeyDown;
        }

        _eyedropWindow = null;
        _eyedropRoot = null;
        _eyedropPixels = null;
    }

    private void OnEyedropKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape)
        {
            StopEyedropper();
            e.Handled = true;
        }
    }

    private void OnEyedropMouseDown(object sender, MouseButtonEventArgs e)
    {
        if (_eyedropRoot is null || _eyedropPixels is null)
        {
            StopEyedropper();
            return;
        }

        var point = e.GetPosition(_eyedropRoot);
        var x = (int)Math.Clamp(point.X, 0, Math.Max(0, _eyedropWidth - 1));
        var y = (int)Math.Clamp(point.Y, 0, Math.Max(0, _eyedropHeight - 1));
        var index = (y * _eyedropWidth + x) * 4;
        var color = ElColorPickerMath.CreateColor(
            ShowAlpha ? _eyedropPixels[index + 3] : (byte)255,
            _eyedropPixels[index + 2],
            _eyedropPixels[index + 1],
            _eyedropPixels[index]);
        StopEyedropper();
        SetCurrentValue(ValueProperty, ElColorPickerMath.Format(color, ColorFormat, ShowAlpha));
        ElValidate.RaiseValidateRequested(this, ElFormTrigger.Change);

        IsDropDownOpen = false;
        e.Handled = true;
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

        if (_svPanel is not null)
        {
            _svPanel.MouseLeftButtonDown -= OnSvMouseDown;
            _svPanel.MouseMove -= OnSvMouseMove;
            _svPanel.MouseLeftButtonUp -= OnSvMouseUp;
            _svPanel.SizeChanged -= OnPanelSizeChanged;
        }

        if (_hueBar is not null)
        {
            _hueBar.MouseLeftButtonDown -= OnHueMouseDown;
            _hueBar.MouseMove -= OnHueMouseMove;
            _hueBar.MouseLeftButtonUp -= OnHueMouseUp;
            _hueBar.SizeChanged -= OnPanelSizeChanged;
        }

        if (_eyedropperButton is not null)
        {
            _eyedropperButton.Click -= OnEyedropperClick;
        }

        StopEyedropper();
        _presetControl = null;
        _hexBox = null;
        _surface = null;
        _svPanel = null;
        _svThumb = null;
        _hueBar = null;
        _hueThumb = null;
        _eyedropperButton = null;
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

        if (!ElColorPickerMath.TryParseColor(text, ShowAlpha, out var color))
        {
            _hexBox.Text = DisplayText;
            return;
        }

        SetCurrentValue(ValueProperty, ElColorPickerMath.Format(color, ColorFormat, ShowAlpha));
        ElValidate.RaiseValidateRequested(this, ElFormTrigger.Change);
        if (close)
        {
            IsDropDownOpen = false;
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
