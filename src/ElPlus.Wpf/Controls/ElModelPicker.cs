using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;

namespace ElPlus;

/// <summary>
/// AI 模型选择器：展示当前模型与提供方 / 说明，点击后经 <see cref="OverlayManager"/> 弹出模型列表。
/// <para>
/// 选中模型通过 <see cref="SelectedModel"/>（双向绑定）暴露；列表支持鼠标点击与 Enter / Space 提交，Esc 或点击外部关闭。
/// 打开的浮层宽度匹配选择器、自动上下翻转；<see cref="Models"/> 为空时不展开。
/// </para>
/// </summary>
[TemplatePart(Name = PartBorder, Type = typeof(Border))]
[TemplatePart(Name = PartToggle, Type = typeof(Button))]
public class ElModelPicker : Control
{
    /// <summary>模板外框部件名。</summary>
    public const string PartBorder = "PART_Border";

    /// <summary>模板触发按钮部件名。</summary>
    public const string PartToggle = "PART_Toggle";

    private static readonly DependencyPropertyKey HasSelectionPropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(HasSelection),
        typeof(bool),
        typeof(ElModelPicker),
        new FrameworkPropertyMetadata(false));

    private static readonly DependencyPropertyKey DisplayTextPropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(DisplayText),
        typeof(string),
        typeof(ElModelPicker),
        new FrameworkPropertyMetadata(string.Empty));

    private static readonly DependencyPropertyKey DisplayDetailPropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(DisplayDetail),
        typeof(string),
        typeof(ElModelPicker),
        new FrameworkPropertyMetadata(string.Empty));

    /// <summary>只读依赖属性 <see cref="HasSelection"/> 的标识。</summary>
    public static readonly DependencyProperty HasSelectionProperty = HasSelectionPropertyKey.DependencyProperty;

    /// <summary>只读依赖属性 <see cref="DisplayText"/> 的标识。</summary>
    public static readonly DependencyProperty DisplayTextProperty = DisplayTextPropertyKey.DependencyProperty;

    /// <summary>只读依赖属性 <see cref="DisplayDetail"/> 的标识。</summary>
    public static readonly DependencyProperty DisplayDetailProperty = DisplayDetailPropertyKey.DependencyProperty;

    /// <summary>选中模型（双向绑定默认开启），默认 null；赋非空值时必须属于 <see cref="Models"/>。</summary>
    public static readonly DependencyProperty SelectedModelProperty = DependencyProperty.Register(
        nameof(SelectedModel),
        typeof(ElModelOption),
        typeof(ElModelPicker),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnSelectedModelChanged));

    /// <summary>下拉面板标题（供宿主 / 辅助技术识别），默认“选择模型”。</summary>
    public static readonly DependencyProperty TitleProperty = DependencyProperty.Register(
        nameof(Title),
        typeof(string),
        typeof(ElModelPicker),
        new FrameworkPropertyMetadata("选择模型"));

    /// <summary>未选中模型时的占位文案，默认“选择模型”。</summary>
    public static readonly DependencyProperty PlaceholderProperty = DependencyProperty.Register(
        nameof(Placeholder),
        typeof(string),
        typeof(ElModelPicker),
        new FrameworkPropertyMetadata("选择模型"));

    /// <summary>下拉面板是否打开（双向绑定默认开启），默认 false。</summary>
    public static readonly DependencyProperty IsOpenProperty = DependencyProperty.Register(
        nameof(IsOpen),
        typeof(bool),
        typeof(ElModelPicker),
        new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnIsOpenChanged));

    private Button? _toggle;
    private Border? _popup;
    private ListBox? _listBox;
    private OverlayHandle? _handle;
    private bool _suppressOpenSync;

    static ElModelPicker()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(ElModelPicker), new FrameworkPropertyMetadata(typeof(ElModelPicker)));
    }

    /// <summary>初始化模型选择器并监听模型集合变化与加载状态。</summary>
    public ElModelPicker()
    {
        Models.CollectionChanged += OnModelsChanged;
        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
    }

    /// <summary>可选模型集合（按展示顺序）；子项为 <see cref="ElModelOption"/>。</summary>
    public ObservableCollection<ElModelOption> Models { get; } = new();

    /// <summary>当前选中的模型，默认 null。</summary>
    public ElModelOption? SelectedModel
    {
        get => (ElModelOption?)GetValue(SelectedModelProperty);
        set
        {
            if (value is not null && !Models.Contains(value))
            {
                throw new ArgumentException("选中的模型必须属于 Models 集合。", nameof(value));
            }

            SetValue(SelectedModelProperty, value);
        }
    }

    /// <summary>下拉面板标题，默认“选择模型”。</summary>
    public string Title
    {
        get => (string)GetValue(TitleProperty);
        set => SetValue(TitleProperty, value);
    }

    /// <summary>未选中模型时的占位文案，默认“选择模型”。</summary>
    public string Placeholder
    {
        get => (string)GetValue(PlaceholderProperty);
        set => SetValue(PlaceholderProperty, value);
    }

    /// <summary>下拉面板是否打开，默认 false。</summary>
    public bool IsOpen
    {
        get => (bool)GetValue(IsOpenProperty);
        set => SetValue(IsOpenProperty, value);
    }

    /// <summary>是否已选中模型，只读。</summary>
    public bool HasSelection => (bool)GetValue(HasSelectionProperty);

    /// <summary>当前模型名称展示文本；未选中时为空字符串，只读。</summary>
    public string DisplayText => (string)GetValue(DisplayTextProperty);

    /// <summary>当前模型的提供方 / 说明组合文本；未选中时为空字符串，只读。</summary>
    public string DisplayDetail => (string)GetValue(DisplayDetailProperty);

    /// <summary><see cref="SelectedModel"/> 变化时触发。</summary>
    public event EventHandler? SelectionChanged;

    /// <summary>打开下拉面板；<see cref="Models"/> 为空或已打开时不执行。</summary>
    public void Open()
    {
        if (IsOpen || Models.Count == 0)
        {
            return;
        }

        SetCurrentValue(IsOpenProperty, true);
    }

    /// <summary>关闭下拉面板（若已打开）。</summary>
    public void Close()
    {
        if (!IsOpen)
        {
            CloseInternal();
            return;
        }

        SetCurrentValue(IsOpenProperty, false);
    }

    /// <summary>切换下拉面板的打开 / 关闭状态。</summary>
    public void Toggle()
    {
        if (IsOpen)
        {
            Close();
        }
        else
        {
            Open();
        }
    }

    /// <inheritdoc />
    public override void OnApplyTemplate()
    {
        if (_toggle is not null)
        {
            _toggle.Click -= OnToggleClick;
        }

        base.OnApplyTemplate();
        _ = GetTemplateChild(PartBorder);
        _toggle = GetTemplateChild(PartToggle) as Button;
        if (_toggle is not null)
        {
            _toggle.Click += OnToggleClick;
        }
    }

    private static void OnSelectedModelChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var picker = (ElModelPicker)d;
        picker.UpdateSelection();
        picker.SelectionChanged?.Invoke(picker, EventArgs.Empty);
    }

    private static void OnIsOpenChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var picker = (ElModelPicker)d;
        if (picker._suppressOpenSync)
        {
            return;
        }

        if ((bool)e.NewValue)
        {
            picker.OpenInternal();
        }
        else
        {
            picker.CloseInternal();
        }
    }

    private void UpdateSelection()
    {
        var model = SelectedModel;
        SetValue(HasSelectionPropertyKey, model is not null);
        SetValue(DisplayTextPropertyKey, model?.Name ?? string.Empty);
        SetValue(DisplayDetailPropertyKey, BuildDetail(model));
        if (_listBox is not null)
        {
            _listBox.SelectedItem = model;
        }
    }

    private static string BuildDetail(ElModelOption? model)
    {
        if (model is null)
        {
            return string.Empty;
        }

        if (!string.IsNullOrEmpty(model.Provider) && !string.IsNullOrEmpty(model.Detail))
        {
            return $"{model.Provider} · {model.Detail}";
        }

        return model.Provider ?? model.Detail ?? string.Empty;
    }

    private void OnToggleClick(object sender, RoutedEventArgs e)
    {
        Toggle();
        e.Handled = true;
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        if (IsOpen && _handle is null)
        {
            OpenInternal();
        }
    }

    private void OnUnloaded(object sender, RoutedEventArgs e)
    {
        if (_handle is not null || IsOpen)
        {
            Close();
        }
    }

    private void OnModelsChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        if (SelectedModel is not null && !Models.Contains(SelectedModel))
        {
            SetCurrentValue(SelectedModelProperty, null);
        }

        if (Models.Count == 0 && IsOpen)
        {
            Close();
        }
    }

    private void OpenInternal()
    {
        if (_handle is not null)
        {
            return;
        }

        if (Models.Count == 0)
        {
            _suppressOpenSync = true;
            try
            {
                SetCurrentValue(IsOpenProperty, false);
            }
            finally
            {
                _suppressOpenSync = false;
            }

            return;
        }

        if (!IsLoaded)
        {
            return;
        }

        _popup = new Border();
        if (TryFindResource("ElModelPickerPopupSurface") is Style surfaceStyle)
        {
            _popup.Style = surfaceStyle;
        }

        _listBox = new ListBox();
        if (TryFindResource("ElModelPickerList") is Style listStyle)
        {
            _listBox.Style = listStyle;
        }

        if (TryFindResource("ElModelPickerItemTemplate") is DataTemplate itemTemplate)
        {
            _listBox.ItemTemplate = itemTemplate;
        }

        _listBox.ItemsSource = Models;
        _listBox.SelectedItem = SelectedModel;
        _listBox.PreviewKeyDown += OnListPreviewKeyDown;
        _listBox.PreviewMouseLeftButtonUp += OnListPreviewMouseLeftButtonUp;
        _popup.Child = _listBox;
        _popup.Loaded += OnPopupLoaded;

        var offset = TryFindResource("ElModelPickerPopupOffset") is double value ? value : 4d;
        var options = new OverlayOptions
        {
            Placement = OverlayPlacement.BottomStart,
            Offset = offset,
            Flip = true,
            DismissOnClickOutside = true,
            DismissOnEscape = true,
            MatchTargetWidth = true,
        };

        try
        {
            _handle = OverlayManager.Show(this, _popup, options);
        }
        catch (InvalidOperationException)
        {
            CleanupPopup();
            return;
        }

        _handle.Closed += OnOverlayClosed;
        if (_popup.IsLoaded && _listBox is not null)
        {
            _listBox.Focus();
        }
    }

    private void CloseInternal()
    {
        var handle = _handle;
        _handle = null;
        if (handle is not null)
        {
            handle.Closed -= OnOverlayClosed;
            handle.Close();
        }

        CleanupPopup();
    }

    private void OnOverlayClosed(object? sender, EventArgs e)
    {
        _handle = null;
        CleanupPopup();
        if (IsOpen)
        {
            _suppressOpenSync = true;
            try
            {
                SetCurrentValue(IsOpenProperty, false);
            }
            finally
            {
                _suppressOpenSync = false;
            }
        }
    }

    private void CleanupPopup()
    {
        if (_listBox is not null)
        {
            _listBox.PreviewKeyDown -= OnListPreviewKeyDown;
            _listBox.PreviewMouseLeftButtonUp -= OnListPreviewMouseLeftButtonUp;
        }

        if (_popup is not null)
        {
            _popup.Loaded -= OnPopupLoaded;
        }

        _listBox = null;
        _popup = null;
    }

    private void OnPopupLoaded(object sender, RoutedEventArgs e)
    {
        if (_listBox is null)
        {
            return;
        }

        if (_listBox.SelectedItem is not null)
        {
            _listBox.ScrollIntoView(_listBox.SelectedItem);
        }

        _listBox.Focus();
    }

    private void OnListPreviewKeyDown(object sender, KeyEventArgs e)
    {
        switch (e.Key)
        {
            case Key.Enter:
            case Key.Space:
                if (_listBox?.SelectedItem is ElModelOption option)
                {
                    Commit(option);
                    e.Handled = true;
                }

                break;
            case Key.Escape:
                Close();
                e.Handled = true;
                break;
        }
    }

    private void OnListPreviewMouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        var source = e.OriginalSource as DependencyObject;
        var container = FindAncestor<ListBoxItem>(source);
        if (container?.DataContext is ElModelOption option)
        {
            Commit(option);
            e.Handled = true;
        }
    }

    private void Commit(ElModelOption option)
    {
        if (!ReferenceEquals(SelectedModel, option))
        {
            SetCurrentValue(SelectedModelProperty, option);
        }

        Close();
    }

    private static T? FindAncestor<T>(DependencyObject? node) where T : DependencyObject
    {
        for (var current = node; current is not null; current = VisualTreeHelper.GetParent(current))
        {
            if (current is T match)
            {
                return match;
            }
        }

        return null;
    }
}
