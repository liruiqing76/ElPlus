using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace ElPlus;

/// <summary>
/// 提及输入框，对应 Element Plus 的 <c>el-mention</c>。
/// 用法：<c>&lt;el:ElMention Options="张三,李四,王五" Placeholder="输入 @ 提及成员" /&gt;</c>。
/// <para>
/// 在输入框中键入 <see cref="Prefix"/>（默认 <c>@</c>）后，按后续文本过滤 <see cref="Options"/>，
/// 经 <see cref="OverlayManager"/> 在输入框下方显示候选列表；支持上下键选择、回车 / 鼠标点击插入、
/// Esc 或点击外部关闭。<see cref="Text"/> 双向绑定默认开启，插入后触发 <see cref="Select"/>。
/// 默认占位文案走语言包（<c>el.mention.placeholder</c>），显式设置 <see cref="Placeholder"/> 优先。
/// </para>
/// </summary>
[TemplatePart(Name = PartInput, Type = typeof(TextBox))]
public class ElMention : Control
{
    /// <summary>模板输入框部件名。</summary>
    public const string PartInput = "PART_Input";

    private static readonly DependencyPropertyKey IsDropDownOpenPropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(IsDropDownOpen),
        typeof(bool),
        typeof(ElMention),
        new FrameworkPropertyMetadata(false));

    /// <summary>是否展开候选下拉，默认 false（只读）。</summary>
    public static readonly DependencyProperty IsDropDownOpenProperty = IsDropDownOpenPropertyKey.DependencyProperty;

    /// <summary>输入框文本（双向绑定默认开启），默认空字符串。</summary>
    public static readonly DependencyProperty TextProperty = DependencyProperty.Register(
        nameof(Text),
        typeof(string),
        typeof(ElMention),
        new FrameworkPropertyMetadata(string.Empty, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault));

    /// <summary>占位文案；默认使用当前语言包文案。</summary>
    public static readonly DependencyProperty PlaceholderProperty = DependencyProperty.Register(
        nameof(Placeholder),
        typeof(string),
        typeof(ElMention),
        new FrameworkPropertyMetadata(string.Empty));

    /// <summary>提及前缀，默认 <c>@</c>。</summary>
    public static readonly DependencyProperty PrefixProperty = DependencyProperty.Register(
        nameof(Prefix),
        typeof(string),
        typeof(ElMention),
        new FrameworkPropertyMetadata("@"));

    /// <summary>插入候选项后追加的分隔符，默认空格。</summary>
    public static readonly DependencyProperty SeparatorProperty = DependencyProperty.Register(
        nameof(Separator),
        typeof(string),
        typeof(ElMention),
        new FrameworkPropertyMetadata(" "));

    /// <summary>最多展示的候选项数量；0 表示不限制，默认 8。</summary>
    public static readonly DependencyProperty MaxSuggestionsProperty = DependencyProperty.Register(
        nameof(MaxSuggestions),
        typeof(int),
        typeof(ElMention),
        new FrameworkPropertyMetadata(8));

    /// <summary>控件尺寸；null 表示继承 <see cref="ElSizeScope"/> 作用域，默认 null。</summary>
    public static readonly DependencyProperty SizeProperty = ElSizeScope.AddOwner(typeof(ElMention));

    private TextBox? _input;
    private OverlayHandle? _handle;
    private ListBox? _listBox;
    private List<string> _suggestions = new();
    private int _triggerIndex = -1;

    static ElMention()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(ElMention), new FrameworkPropertyMetadata(typeof(ElMention)));
    }

    /// <summary>候选项集合（字符串）。</summary>
    public ObservableCollection<string> Options { get; } = new();

    /// <summary>是否展开候选下拉（只读），默认 false。</summary>
    public bool IsDropDownOpen => (bool)GetValue(IsDropDownOpenProperty);

    /// <summary>输入框文本（双向绑定默认开启），默认空字符串。</summary>
    public string Text
    {
        get => (string?)GetValue(TextProperty) ?? string.Empty;
        set => SetValue(TextProperty, value ?? string.Empty);
    }

    /// <summary>占位文案；默认使用当前语言包文案。</summary>
    public string Placeholder
    {
        get => ElLocale.ReadDefaultText(this, PlaceholderProperty, "el.mention.placeholder");
        set => SetValue(PlaceholderProperty, value);
    }

    /// <summary>提及前缀，默认 <c>@</c>。</summary>
    public string Prefix
    {
        get => (string?)GetValue(PrefixProperty) ?? "@";
        set => SetValue(PrefixProperty, value ?? string.Empty);
    }

    /// <summary>插入候选项后追加的分隔符，默认空格。</summary>
    public string Separator
    {
        get => (string?)GetValue(SeparatorProperty) ?? string.Empty;
        set => SetValue(SeparatorProperty, value ?? string.Empty);
    }

    /// <summary>最多展示的候选项数量；0 表示不限制，默认 8。</summary>
    public int MaxSuggestions
    {
        get => (int)GetValue(MaxSuggestionsProperty);
        set => SetValue(MaxSuggestionsProperty, value);
    }

    /// <summary>控件尺寸；null 表示继承 <see cref="ElSizeScope"/> 作用域。</summary>
    public ElSize? Size
    {
        get => ElSizeScope.GetSize(this);
        set => ElSizeScope.SetSize(this, value);
    }

    /// <summary>从候选列表选中一项并插入输入框后触发。</summary>
    public event EventHandler<ElMentionSelectEventArgs>? Select;

    /// <summary>候选下拉打开时触发。</summary>
    public event EventHandler? Opened;

    /// <summary>候选下拉关闭时触发。</summary>
    public event EventHandler? Closed;

    /// <inheritdoc />
    public override void OnApplyTemplate()
    {
        if (_input is not null)
        {
            _input.PreviewKeyDown -= OnInputPreviewKeyDown;
            _input.TextChanged -= OnInputTextChanged;
            _input.LostKeyboardFocus -= OnInputLostKeyboardFocus;
        }

        base.OnApplyTemplate();
        _input = GetTemplateChild(PartInput) as TextBox;
        if (_input is not null)
        {
            _input.PreviewKeyDown += OnInputPreviewKeyDown;
            _input.TextChanged += OnInputTextChanged;
            _input.LostKeyboardFocus += OnInputLostKeyboardFocus;
        }

        Unloaded -= OnUnloaded;
        Unloaded += OnUnloaded;
    }

    /// <summary>按当前输入框文本手动刷新候选下拉（供程序化修改文本后调用）。</summary>
    public void RefreshSuggestions()
    {
        UpdateSuggestionsFromInput();
    }

    private void OnUnloaded(object sender, RoutedEventArgs e) => CloseDropDown();

    private void OnInputLostKeyboardFocus(object sender, KeyboardFocusChangedEventArgs e)
    {
        // 点击候选列表时焦点会离开输入框，此时候选列表自己处理选择，不在这里立即关闭
        if (_listBox is not null && _listBox.IsKeyboardFocusWithin)
        {
            return;
        }

        CloseDropDown();
    }

    private void OnInputTextChanged(object sender, TextChangedEventArgs e) => UpdateSuggestionsFromInput();

    private void UpdateSuggestionsFromInput()
    {
        if (_input is null)
        {
            return;
        }

        var prefix = Prefix;
        if (string.IsNullOrEmpty(prefix) || !IsEnabled)
        {
            CloseDropDown();
            return;
        }

        var text = _input.Text ?? string.Empty;
        var caret = Math.Clamp(_input.CaretIndex, 0, text.Length);
        var before = text.Substring(0, caret);
        var prefixIndex = before.LastIndexOf(prefix, StringComparison.Ordinal);
        if (prefixIndex < 0)
        {
            CloseDropDown();
            return;
        }

        var query = before.Substring(prefixIndex + prefix.Length);
        if (query.Any(char.IsWhiteSpace))
        {
            CloseDropDown();
            return;
        }

        var matches = new List<string>();
        foreach (var option in Options)
        {
            if (string.IsNullOrEmpty(option))
            {
                continue;
            }

            if (option.Contains(query, StringComparison.OrdinalIgnoreCase))
            {
                matches.Add(option);
                if (MaxSuggestions > 0 && matches.Count >= MaxSuggestions)
                {
                    break;
                }
            }
        }

        if (matches.Count == 0)
        {
            CloseDropDown();
            return;
        }

        _triggerIndex = prefixIndex;
        _suggestions = matches;
        ShowOrUpdateDropDown();
    }

    private void ShowOrUpdateDropDown()
    {
        if (_handle is null)
        {
            var surface = new Border
            {
                Style = TryFindResource("ElMentionPopupSurface") as Style,
            };
            _listBox = new ListBox
            {
                Style = TryFindResource("ElMentionListStyle") as Style,
                ItemsSource = _suggestions,
                SelectedIndex = 0,
            };
            _listBox.MouseLeftButtonUp += OnSuggestionMouseLeftButtonUp;
            surface.Child = _listBox;

            var options = new OverlayOptions
            {
                Placement = OverlayPlacement.Bottom,
                Offset = ReadToken("ElMentionPopupOffset", 4d),
                Flip = true,
                ShowArrow = false,
                DismissOnClickOutside = true,
                DismissOnEscape = true,
                FocusTrap = false,
                RestoreFocus = false,
            };

            try
            {
                _handle = OverlayManager.Show(this, surface, options);
            }
            catch (InvalidOperationException)
            {
                _listBox = null;
                return;
            }

            _handle.Closed += OnOverlayClosed;
            SetValue(IsDropDownOpenPropertyKey, true);
            Opened?.Invoke(this, EventArgs.Empty);
            return;
        }

        if (_listBox is not null)
        {
            _listBox.ItemsSource = _suggestions;
            _listBox.SelectedIndex = 0;
        }
    }

    private void OnOverlayClosed(object? sender, EventArgs e)
    {
        if (sender is OverlayHandle handle)
        {
            handle.Closed -= OnOverlayClosed;
        }

        _handle = null;
        _listBox = null;
        if (IsDropDownOpen)
        {
            SetValue(IsDropDownOpenPropertyKey, false);
            Closed?.Invoke(this, EventArgs.Empty);
        }
    }

    private void CloseDropDown()
    {
        var handle = _handle;
        _handle = null;
        _listBox = null;
        if (handle is not null)
        {
            handle.Closed -= OnOverlayClosed;
            handle.Close();
        }

        if (IsDropDownOpen)
        {
            SetValue(IsDropDownOpenPropertyKey, false);
            Closed?.Invoke(this, EventArgs.Empty);
        }
    }

    private void OnSuggestionMouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (_listBox?.SelectedItem is string value)
        {
            Commit(value, _listBox.SelectedIndex);
            e.Handled = true;
        }
    }

    private void OnInputPreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (!IsDropDownOpen || _listBox is null)
        {
            return;
        }

        switch (e.Key)
        {
            case Key.Down:
                if (_listBox.Items.Count > 0)
                {
                    _listBox.SelectedIndex = Math.Min(_listBox.Items.Count - 1, _listBox.SelectedIndex + 1);
                }

                e.Handled = true;
                break;
            case Key.Up:
                if (_listBox.Items.Count > 0)
                {
                    _listBox.SelectedIndex = Math.Max(0, _listBox.SelectedIndex - 1);
                }

                e.Handled = true;
                break;
            case Key.Enter:
                if (_listBox.SelectedItem is string value)
                {
                    Commit(value, _listBox.SelectedIndex);
                }

                e.Handled = true;
                break;
            case Key.Escape:
                CloseDropDown();
                e.Handled = true;
                break;
        }
    }

    private void Commit(string value, int index)
    {
        if (_input is null || _triggerIndex < 0)
        {
            CloseDropDown();
            return;
        }

        var text = _input.Text ?? string.Empty;
        var caret = Math.Clamp(_input.CaretIndex, 0, text.Length);
        var start = Math.Clamp(_triggerIndex, 0, caret);
        var inserted = Prefix + value + Separator;
        var next = text.Substring(0, start) + inserted + text.Substring(caret);
        _triggerIndex = -1;
        CloseDropDown();
        _input.Text = next;
        _input.CaretIndex = start + inserted.Length;
        SetCurrentValue(TextProperty, next);
        _input.Focus();
        Select?.Invoke(this, new ElMentionSelectEventArgs(value, index));
    }

    private double ReadToken(string key, double fallback) =>
        TryFindResource(key) is double value ? value : fallback;
}
