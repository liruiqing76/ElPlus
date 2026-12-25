using System.Windows;
using System.Windows.Automation.Peers;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using ElPlus.Icons;

namespace ElPlus;

/// <summary>文本域可调整尺寸方向，对应 Element Plus <c>el-input</c> 的 <c>resize</c>。</summary>
public enum ElInputResize
{
    /// <summary>不可调整（默认）。</summary>
    None,

    /// <summary>水平与垂直方向均可调整。</summary>
    Both,

    /// <summary>仅可水平调整。</summary>
    Horizontal,

    /// <summary>仅可垂直调整。</summary>
    Vertical,
}

/// <summary>输入框类型，对应 Element Plus <c>el-input</c> 的 <c>type</c>。</summary>
public enum ElInputType
{
    /// <summary>单行文本（默认）。</summary>
    Text,

    /// <summary>密码输入（掩码显示，可用 <see cref="ElInput.ShowPassword"/> 切换明文）。</summary>
    Password,

    /// <summary>多行文本域（自动换行、可纵向滚动）。</summary>
    TextArea,
}

/// <summary>
/// Element Plus 风格输入框。用法：<c>&lt;el:ElInput Text="{Binding Name}" Clearable="True" /&gt;</c>。
/// <para>
/// 对应 Element Plus 的 <c>type</c>（text / password / textarea）、<c>clearable</c>、<c>show-password</c>、
/// <c>maxlength</c> + <c>show-word-limit</c>、<c>prefix-icon</c> / <c>suffix-icon</c>、<c>readonly</c>、<c>size</c>、<c>autofocus</c>；
/// 禁用沿用 WPF 的 <see cref="UIElement.IsEnabled"/>。中文输入法组合期间不触发校验变化，组合提交后再触发。
/// </para>
/// </summary>
[TemplatePart(Name = PartRoot, Type = typeof(Border))]
[TemplatePart(Name = PartTextBox, Type = typeof(TextBox))]
[TemplatePart(Name = PartPassword, Type = typeof(PasswordBox))]
[TemplatePart(Name = PartClear, Type = typeof(Button))]
[TemplatePart(Name = PartClearIcon, Type = typeof(ElIcon))]
[TemplatePart(Name = PartTogglePassword, Type = typeof(Button))]
[TemplatePart(Name = PartWordLimit, Type = typeof(TextBlock))]
[TemplatePart(Name = PartResize, Type = typeof(Thumb))]
public class ElInput : Control, IElFormControl
{
    /// <summary>模板根元素部件名。</summary>
    public const string PartRoot = "PART_Root";

    /// <summary>单行 / 明文文本框部件名。</summary>
    public const string PartTextBox = "PART_TextBox";

    /// <summary>密码掩码框部件名。</summary>
    public const string PartPassword = "PART_Password";

    /// <summary>清除按钮部件名。</summary>
    public const string PartClear = "PART_Clear";

    /// <summary>清除按钮图标部件名。</summary>
    public const string PartClearIcon = "PART_ClearIcon";

    /// <summary>切换密码可见性按钮部件名。</summary>
    public const string PartTogglePassword = "PART_TogglePassword";

    /// <summary>字数统计文本部件名。</summary>
    public const string PartWordLimit = "PART_WordLimit";

    /// <summary>文本域右下角缩放拖拽部件名。</summary>
    public const string PartResize = "PART_Resize";

    private static readonly DependencyPropertyKey HasTextPropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(HasText),
        typeof(bool),
        typeof(ElInput),
        new FrameworkPropertyMetadata(false));

    private static readonly DependencyPropertyKey WordLimitTextPropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(WordLimitText),
        typeof(string),
        typeof(ElInput),
        new FrameworkPropertyMetadata(string.Empty));

    private static readonly DependencyPropertyKey PasswordVisiblePropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(PasswordVisible),
        typeof(bool),
        typeof(ElInput),
        new FrameworkPropertyMetadata(false));

    private static readonly DependencyPropertyKey HasMinLengthErrorPropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(HasMinLengthError),
        typeof(bool),
        typeof(ElInput),
        new FrameworkPropertyMetadata(false));

    private TextBox? _textBox;
    private PasswordBox? _passwordBox;
    private Button? _clearButton;
    private Button? _togglePasswordButton;
    private Thumb? _resizeThumb;
    private bool _syncing;
    private bool _fromInput;
    private bool _imeComposing;
    private bool _pendingImeChange;
    private string _initialText = string.Empty;
    private bool _initialCaptured;

    static ElInput()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(ElInput), new FrameworkPropertyMetadata(typeof(ElInput)));
    }

    /// <summary>初始化输入框，捕获初始值并在加载时处理自动聚焦。</summary>
    public ElInput()
    {
        Loaded += OnLoaded;
    }

    /// <summary>输入文本（双向绑定默认开启），默认空字符串。</summary>
    public static readonly DependencyProperty TextProperty = DependencyProperty.Register(
        nameof(Text),
        typeof(string),
        typeof(ElInput),
        new FrameworkPropertyMetadata(string.Empty, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnTextChanged));

    /// <summary>占位提示文本，默认 null。</summary>
    public static readonly DependencyProperty PlaceholderProperty = DependencyProperty.Register(
        nameof(Placeholder),
        typeof(string),
        typeof(ElInput),
        new FrameworkPropertyMetadata(null));

    /// <summary>输入框类型，默认 <see cref="ElInputType.Text"/>。</summary>
    public static readonly DependencyProperty TypeProperty = DependencyProperty.Register(
        nameof(Type),
        typeof(ElInputType),
        typeof(ElInput),
        new FrameworkPropertyMetadata(ElInputType.Text, OnTypeChanged));

    /// <summary>是否可清空（有内容时显示清除按钮），默认 false。</summary>
    public static readonly DependencyProperty ClearableProperty = DependencyProperty.Register(
        nameof(Clearable),
        typeof(bool),
        typeof(ElInput),
        new FrameworkPropertyMetadata(false));

    /// <summary>密码类型时是否显示明文切换按钮，默认 false。</summary>
    public static readonly DependencyProperty ShowPasswordProperty = DependencyProperty.Register(
        nameof(ShowPassword),
        typeof(bool),
        typeof(ElInput),
        new FrameworkPropertyMetadata(false));

    /// <summary>最小输入长度，默认 0 表示不限制。</summary>
    public static readonly DependencyProperty MinLengthProperty = DependencyProperty.Register(
        nameof(MinLength),
        typeof(int),
        typeof(ElInput),
        new FrameworkPropertyMetadata(0, OnMaxLengthChanged), IsValidMaxLength);

    /// <summary>多行文本域的默认行数，默认 3。</summary>
    public static readonly DependencyProperty RowsProperty = DependencyProperty.Register(
        nameof(Rows),
        typeof(int),
        typeof(ElInput),
        new FrameworkPropertyMetadata(3, OnTextAreaLayoutChanged), IsValidRows);

    /// <summary>多行文本域是否随内容自动增高，默认 false。</summary>
    public static readonly DependencyProperty AutosizeProperty = DependencyProperty.Register(
        nameof(Autosize),
        typeof(bool),
        typeof(ElInput),
        new FrameworkPropertyMetadata(false, OnTextAreaLayoutChanged));

    /// <summary>自动增高时的最大行数，0 表示不限制，默认 0。</summary>
    public static readonly DependencyProperty MaxLinesProperty = DependencyProperty.Register(
        nameof(MaxLines),
        typeof(int),
        typeof(ElInput),
        new FrameworkPropertyMetadata(0, OnTextAreaLayoutChanged), IsValidMaxLength);

    /// <summary>显示格式化委托（把原始值转为展示文本），默认 null。</summary>
    public static readonly DependencyProperty FormatterProperty = DependencyProperty.Register(
        nameof(Formatter),
        typeof(Func<string, string>),
        typeof(ElInput),
        new FrameworkPropertyMetadata(null, OnTextChanged));

    /// <summary>输入解析委托（把用户输入转回原始值），默认 null。</summary>
    public static readonly DependencyProperty ParserProperty = DependencyProperty.Register(
        nameof(Parser),
        typeof(Func<string, string>),
        typeof(ElInput),
        new FrameworkPropertyMetadata(null));

    /// <summary>最大输入长度，默认 0 表示不限制。</summary>
    public static readonly DependencyProperty MaxLengthProperty = DependencyProperty.Register(
        nameof(MaxLength),
        typeof(int),
        typeof(ElInput),
        new FrameworkPropertyMetadata(0, OnMaxLengthChanged), IsValidMaxLength);

    /// <summary>是否显示字数统计（需同时设置 <see cref="MaxLength"/> 大于 0），默认 false。</summary>
    public static readonly DependencyProperty ShowWordLimitProperty = DependencyProperty.Register(
        nameof(ShowWordLimit),
        typeof(bool),
        typeof(ElInput),
        new FrameworkPropertyMetadata(false));

    /// <summary>是否只读，默认 false。</summary>
    public static readonly DependencyProperty ReadonlyProperty = DependencyProperty.Register(
        nameof(Readonly),
        typeof(bool),
        typeof(ElInput),
        new FrameworkPropertyMetadata(false));

    /// <summary>前置图标几何数据，默认 null。</summary>
    public static readonly DependencyProperty PrefixIconProperty = DependencyProperty.Register(
        nameof(PrefixIcon),
        typeof(Geometry),
        typeof(ElInput),
        new FrameworkPropertyMetadata(null));

    /// <summary>后置图标几何数据，默认 null。</summary>
    public static readonly DependencyProperty SuffixIconProperty = DependencyProperty.Register(
        nameof(SuffixIcon),
        typeof(Geometry),
        typeof(ElInput),
        new FrameworkPropertyMetadata(null));

    /// <summary>清除按钮图标几何数据，默认 <see cref="ElIcons.CircleClose"/>（内置圆形关闭图标）。</summary>
    public static readonly DependencyProperty ClearIconProperty = DependencyProperty.Register(
        nameof(ClearIcon),
        typeof(Geometry),
        typeof(ElInput),
        new FrameworkPropertyMetadata(ElIcons.CircleClose));

    /// <summary>加载后是否自动聚焦，默认 false。</summary>
    public static readonly DependencyProperty AutofocusProperty = DependencyProperty.Register(
        nameof(Autofocus),
        typeof(bool),
        typeof(ElInput),
        new FrameworkPropertyMetadata(false));

    /// <summary>文本域可调整尺寸方向，默认 <see cref="ElInputResize.None"/>；单行模式不生效。</summary>
    public static readonly DependencyProperty ResizeProperty = DependencyProperty.Register(
        nameof(Resize),
        typeof(ElInputResize),
        typeof(ElInput),
        new FrameworkPropertyMetadata(ElInputResize.None));

    /// <summary>输入文本水平对齐方式，默认 <see cref="TextAlignment.Left"/>（等价于 Element Plus 的 input-style 文本对齐配置）。</summary>
    public static readonly DependencyProperty TextAlignmentProperty = DependencyProperty.Register(
        nameof(TextAlignment),
        typeof(System.Windows.TextAlignment),
        typeof(ElInput),
        new FrameworkPropertyMetadata(System.Windows.TextAlignment.Left));

    /// <summary>控件尺寸；null 表示继承 <see cref="ElSizeScope"/> 作用域，默认 null。</summary>
    public static readonly DependencyProperty SizeProperty = ElSizeScope.AddOwner(typeof(ElInput));

    /// <summary>当前是否有非空文本（只读）。</summary>
    public static readonly DependencyProperty HasTextProperty = HasTextPropertyKey.DependencyProperty;

    /// <summary>字数统计显示文本（只读），格式为“当前长度/最大长度”；未设置最大长度时为空字符串。</summary>
    public static readonly DependencyProperty WordLimitTextProperty = WordLimitTextPropertyKey.DependencyProperty;

    /// <summary>密码是否处于明文可见状态（只读）。</summary>
    public static readonly DependencyProperty PasswordVisibleProperty = PasswordVisiblePropertyKey.DependencyProperty;

    /// <summary>当前文本是否少于 <see cref="MinLength"/>（只读），默认 false；空文本不视为长度不足。</summary>
    public static readonly DependencyProperty HasMinLengthErrorProperty = HasMinLengthErrorPropertyKey.DependencyProperty;

    /// <summary>输入文本，默认空字符串。</summary>
    public string Text
    {
        get => (string?)GetValue(TextProperty) ?? string.Empty;
        set => SetValue(TextProperty, value);
    }

    /// <summary>占位提示文本，默认 null。</summary>
    public string? Placeholder
    {
        get => (string?)GetValue(PlaceholderProperty);
        set => SetValue(PlaceholderProperty, value);
    }

    /// <summary>输入框类型，默认 <see cref="ElInputType.Text"/>。</summary>
    public ElInputType Type
    {
        get => (ElInputType)GetValue(TypeProperty);
        set => SetValue(TypeProperty, value);
    }

    /// <summary>是否可清空，默认 false。</summary>
    public bool Clearable
    {
        get => (bool)GetValue(ClearableProperty);
        set => SetValue(ClearableProperty, value);
    }

    /// <summary>密码类型时是否显示明文切换按钮，默认 false。</summary>
    public bool ShowPassword
    {
        get => (bool)GetValue(ShowPasswordProperty);
        set => SetValue(ShowPasswordProperty, value);
    }

    /// <summary>最小输入长度，默认 0 表示不限制。</summary>
    public int MinLength
    {
        get => (int)GetValue(MinLengthProperty);
        set => SetValue(MinLengthProperty, value);
    }

    /// <summary>多行文本域的默认行数，默认 3。</summary>
    public int Rows
    {
        get => (int)GetValue(RowsProperty);
        set => SetValue(RowsProperty, value);
    }

    /// <summary>多行文本域是否随内容自动增高，默认 false。</summary>
    public bool Autosize
    {
        get => (bool)GetValue(AutosizeProperty);
        set => SetValue(AutosizeProperty, value);
    }

    /// <summary>自动增高时的最大行数，0 表示不限制，默认 0。</summary>
    public int MaxLines
    {
        get => (int)GetValue(MaxLinesProperty);
        set => SetValue(MaxLinesProperty, value);
    }

    /// <summary>显示格式化委托，默认 null。</summary>
    public Func<string, string>? Formatter
    {
        get => (Func<string, string>?)GetValue(FormatterProperty);
        set => SetValue(FormatterProperty, value);
    }

    /// <summary>输入解析委托，默认 null。</summary>
    public Func<string, string>? Parser
    {
        get => (Func<string, string>?)GetValue(ParserProperty);
        set => SetValue(ParserProperty, value);
    }

    /// <summary>最大输入长度，默认 0 表示不限制。</summary>
    public int MaxLength
    {
        get => (int)GetValue(MaxLengthProperty);
        set => SetValue(MaxLengthProperty, value);
    }

    /// <summary>是否显示字数统计，默认 false。</summary>
    public bool ShowWordLimit
    {
        get => (bool)GetValue(ShowWordLimitProperty);
        set => SetValue(ShowWordLimitProperty, value);
    }

    /// <summary>是否只读，默认 false。</summary>
    public bool Readonly
    {
        get => (bool)GetValue(ReadonlyProperty);
        set => SetValue(ReadonlyProperty, value);
    }

    /// <summary>前置图标几何数据，默认 null。</summary>
    public Geometry? PrefixIcon
    {
        get => (Geometry?)GetValue(PrefixIconProperty);
        set => SetValue(PrefixIconProperty, value);
    }

    /// <summary>后置图标几何数据，默认 null。</summary>
    public Geometry? SuffixIcon
    {
        get => (Geometry?)GetValue(SuffixIconProperty);
        set => SetValue(SuffixIconProperty, value);
    }

    /// <summary>清除按钮图标几何数据，默认 <see cref="ElIcons.CircleClose"/>。</summary>
    public Geometry? ClearIcon
    {
        get => (Geometry?)GetValue(ClearIconProperty);
        set => SetValue(ClearIconProperty, value);
    }

    /// <summary>加载后是否自动聚焦，默认 false。</summary>
    public bool Autofocus
    {
        get => (bool)GetValue(AutofocusProperty);
        set => SetValue(AutofocusProperty, value);
    }

    /// <summary>文本域可调整尺寸方向，默认 <see cref="ElInputResize.None"/>。</summary>
    public ElInputResize Resize
    {
        get => (ElInputResize)GetValue(ResizeProperty);
        set => SetValue(ResizeProperty, value);
    }

    /// <summary>输入文本水平对齐方式，默认 <see cref="TextAlignment.Left"/>。</summary>
    public System.Windows.TextAlignment TextAlignment
    {
        get => (System.Windows.TextAlignment)GetValue(TextAlignmentProperty);
        set => SetValue(TextAlignmentProperty, value);
    }

    /// <summary>控件尺寸；null 表示继承 <see cref="ElSizeScope"/> 作用域。</summary>
    public ElSize? Size
    {
        get => ElSizeScope.GetSize(this);
        set => ElSizeScope.SetSize(this, value);
    }

    /// <summary>当前是否有非空文本（只读）。</summary>
    public bool HasText => (bool)GetValue(HasTextProperty);

    /// <summary>字数统计显示文本（只读）。</summary>
    public string WordLimitText => (string?)GetValue(WordLimitTextProperty) ?? string.Empty;

    /// <summary>密码是否处于明文可见状态（只读）。</summary>
    public bool PasswordVisible => (bool)GetValue(PasswordVisibleProperty);

    /// <summary>当前文本是否少于 <see cref="MinLength"/>（只读）；空文本不视为长度不足。</summary>
    public bool HasMinLengthError => (bool)GetValue(HasMinLengthErrorProperty);

    /// <summary>文本发生变化时触发（用户输入、清空、密码切换或外部赋值都会触发）。</summary>
    public event EventHandler? ValueChanged;

    /// <summary>点击清除按钮清空文本时触发（清空后会再触发一次 <see cref="ValueChanged"/>）。</summary>
    public event EventHandler? Clear;

    /// <inheritdoc />
    protected override AutomationPeer OnCreateAutomationPeer() => new ElInputAutomationPeer(this);

    /// <inheritdoc />
    public override void OnApplyTemplate()
    {
        DetachParts();

        base.OnApplyTemplate();

        _textBox = GetTemplateChild(PartTextBox) as TextBox;
        _passwordBox = GetTemplateChild(PartPassword) as PasswordBox;
        _clearButton = GetTemplateChild(PartClear) as Button;
        _togglePasswordButton = GetTemplateChild(PartTogglePassword) as Button;
        _resizeThumb = GetTemplateChild(PartResize) as Thumb;

        if (_textBox is not null)
        {
            _textBox.TextChanged += OnTextBoxTextChanged;
            _textBox.LostKeyboardFocus += OnInnerLostKeyboardFocus;
            _textBox.AddHandler(TextCompositionManager.TextInputStartEvent, new TextCompositionEventHandler(OnImeStart));
            _textBox.AddHandler(TextCompositionManager.TextInputEvent, new TextCompositionEventHandler(OnImeEnd));
        }

        if (_passwordBox is not null)
        {
            _passwordBox.PasswordChanged += OnPasswordBoxPasswordChanged;
            _passwordBox.LostKeyboardFocus += OnInnerLostKeyboardFocus;
            _passwordBox.PreviewTextInput += OnPasswordPreviewTextInput;
            _passwordBox.PreviewKeyDown += OnPasswordPreviewKeyDown;
        }

        if (_clearButton is not null)
        {
            _clearButton.Click += OnClearClick;
        }

        if (_togglePasswordButton is not null)
        {
            _togglePasswordButton.Click += OnTogglePasswordClick;
        }

        if (_resizeThumb is not null)
        {
            _resizeThumb.DragDelta += OnResizeDragDelta;
        }

        SyncToInputs();
        UpdateMaxLength();
        UpdateTextAreaLayout();
        UpdateComputed();
    }

    /// <inheritdoc />
    protected override void OnLostKeyboardFocus(KeyboardFocusChangedEventArgs e)
    {
        base.OnLostKeyboardFocus(e);
        if (!IsKeyboardFocusWithin)
        {
            ElValidate.RaiseValidateRequested(this, ElFormTrigger.Blur);
        }
    }

    /// <inheritdoc />
    object? IElFormControl.GetFormValue() => Text;

    /// <inheritdoc />
    void IElFormControl.ResetFormValue()
    {
        if (!_initialCaptured)
        {
            _initialText = Text;
            _initialCaptured = true;
        }

        Text = _initialText;
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        if (!_initialCaptured)
        {
            _initialText = Text;
            _initialCaptured = true;
        }

        if (Autofocus)
        {
            FocusInput();
        }

        RefreshStandaloneValidationState();
    }

    private void DetachParts()
    {
        if (_textBox is not null)
        {
            _textBox.TextChanged -= OnTextBoxTextChanged;
            _textBox.LostKeyboardFocus -= OnInnerLostKeyboardFocus;
            _textBox.RemoveHandler(TextCompositionManager.TextInputStartEvent, new TextCompositionEventHandler(OnImeStart));
            _textBox.RemoveHandler(TextCompositionManager.TextInputEvent, new TextCompositionEventHandler(OnImeEnd));
        }

        if (_passwordBox is not null)
        {
            _passwordBox.PasswordChanged -= OnPasswordBoxPasswordChanged;
            _passwordBox.LostKeyboardFocus -= OnInnerLostKeyboardFocus;
            _passwordBox.PreviewTextInput -= OnPasswordPreviewTextInput;
            _passwordBox.PreviewKeyDown -= OnPasswordPreviewKeyDown;
        }

        if (_clearButton is not null)
        {
            _clearButton.Click -= OnClearClick;
        }

        if (_togglePasswordButton is not null)
        {
            _togglePasswordButton.Click -= OnTogglePasswordClick;
        }

        if (_resizeThumb is not null)
        {
            _resizeThumb.DragDelta -= OnResizeDragDelta;
        }
    }

    private void OnResizeDragDelta(object sender, DragDeltaEventArgs e)
    {
        if (Type != ElInputType.TextArea || Resize == ElInputResize.None)
        {
            return;
        }

        if (Resize is ElInputResize.Vertical or ElInputResize.Both)
        {
            var currentHeight = double.IsNaN(Height) || Height <= 0 ? ActualHeight : Height;
            var minHeight = double.IsNaN(MinHeight) || MinHeight <= 0 ? 0d : MinHeight;
            var next = Math.Max(minHeight, currentHeight + e.VerticalChange);
            if (next > 0)
            {
                Height = next;
            }
        }

        if (Resize is ElInputResize.Horizontal or ElInputResize.Both)
        {
            var currentWidth = double.IsNaN(Width) || Width <= 0 ? ActualWidth : Width;
            var next = Math.Max(0d, currentWidth + e.HorizontalChange);
            if (next > 0)
            {
                Width = next;
            }
        }
    }

    private static void OnTextChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var input = (ElInput)d;
        input.SyncToInputs();
        input.UpdateComputed();
        if (!input._fromInput)
        {
            input.ValueChanged?.Invoke(input, EventArgs.Empty);
        }
    }

    private static void OnTypeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var input = (ElInput)d;
        input.SetPasswordVisible(false);
        input.SyncToInputs();
        input.UpdateTextAreaLayout();
    }

    private static void OnMaxLengthChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var input = (ElInput)d;
        input.UpdateMaxLength();
        input.UpdateComputed();
    }

    private static bool IsValidMaxLength(object value) => value is int length && length >= 0;

    private static bool IsValidRows(object value) => value is int rows && rows > 0;

    private static void OnTextAreaLayoutChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
        ((ElInput)d).UpdateTextAreaLayout();

    private void UpdateTextAreaLayout()
    {
        if (_textBox is null)
        {
            return;
        }

        if (Type == ElInputType.TextArea)
        {
            _textBox.MinLines = Rows;
            _textBox.MaxLines = Autosize
                ? (MaxLines > 0 ? MaxLines : int.MaxValue)
                : Rows;
        }
        else
        {
            _textBox.MinLines = 1;
            _textBox.MaxLines = int.MaxValue;
        }
    }

    private void SyncToInputs()
    {
        _syncing = true;
        try
        {
            var text = Text;
            var display = Formatter?.Invoke(text) ?? text;
            if (_textBox is not null && !string.Equals(_textBox.Text, display, StringComparison.Ordinal))
            {
                _textBox.Text = display;
            }

            if (_passwordBox is not null && !string.Equals(_passwordBox.Password, text, StringComparison.Ordinal))
            {
                _passwordBox.Password = text;
            }
        }
        finally
        {
            _syncing = false;
        }
    }

    private void UpdateMaxLength()
    {
        if (_textBox is not null)
        {
            _textBox.MaxLength = MaxLength;
        }

        if (_passwordBox is not null)
        {
            _passwordBox.MaxLength = MaxLength > 0 ? MaxLength : 0;
        }
    }

    private void UpdateComputed()
    {
        var text = Text;
        var hasText = text.Length > 0;
        if (!Equals(HasText, hasText))
        {
            SetValue(HasTextPropertyKey, hasText);
        }

        var limit = MaxLength > 0 ? $"{text.Length}/{MaxLength}" : string.Empty;
        if (!string.Equals(WordLimitText, limit, StringComparison.Ordinal))
        {
            SetValue(WordLimitTextPropertyKey, limit);
        }

        var hasMinLengthError = MinLength > 0 && text.Length > 0 && text.Length < MinLength;
        if (!Equals(HasMinLengthError, hasMinLengthError))
        {
            SetValue(HasMinLengthErrorPropertyKey, hasMinLengthError);
        }

        if (IsLoaded)
        {
            RefreshStandaloneValidationState();
        }
    }

    private void RefreshStandaloneValidationState()
    {
        if (FindAncestorFormItem() is not null)
        {
            return;
        }

        var current = ElValidate.GetState(this);
        if (MinLength <= 0)
        {
            if (current == ElValidationState.Error)
            {
                ElValidate.SetState(this, ElValidationState.None);
            }

            return;
        }

        var next = HasMinLengthError ? ElValidationState.Error : ElValidationState.None;
        if (current != next)
        {
            ElValidate.SetState(this, next);
        }
    }

    private DependencyObject? FindAncestorFormItem()
    {
        DependencyObject? current = this;
        while (current is not null)
        {
            DependencyObject? parent = current is Visual ? VisualTreeHelper.GetParent(current) : null;
            parent ??= LogicalTreeHelper.GetParent(current);
            if (parent is ElFormItem)
            {
                return parent;
            }

            current = parent;
        }

        return null;
    }

    internal string? ValidateMinLength(object? value, string label)
    {
        if (MinLength <= 0)
        {
            return null;
        }

        var length = ElFormValueHelper.GetLength(value);
        if (length is null || length.Value == 0 || length.Value >= MinLength)
        {
            return null;
        }

        return ElLocale.For(this).InputMinLength(label, MinLength);
    }

    private void OnTextBoxTextChanged(object sender, TextChangedEventArgs e)
    {
        if (_syncing || _textBox is null)
        {
            return;
        }

        _fromInput = true;
        try
        {
            var raw = _textBox.Text;
            SetCurrentValue(TextProperty, Parser?.Invoke(raw) ?? raw);
        }
        finally
        {
            _fromInput = false;
        }

        if (_imeComposing)
        {
            _pendingImeChange = true;
            return;
        }

        NotifyUserEdited();
    }

    private void OnPasswordBoxPasswordChanged(object sender, RoutedEventArgs e)
    {
        if (_syncing || _passwordBox is null)
        {
            return;
        }

        _fromInput = true;
        try
        {
            SetCurrentValue(TextProperty, _passwordBox.Password);
        }
        finally
        {
            _fromInput = false;
        }

        NotifyUserEdited();
    }

    private void OnImeStart(object sender, TextCompositionEventArgs e) => BeginImeComposition();

    private void OnImeEnd(object sender, TextCompositionEventArgs e) => EndImeComposition();

    internal void BeginImeComposition()
    {
        _imeComposing = true;
    }

    internal void EndImeComposition()
    {
        _imeComposing = false;
        if (!_pendingImeChange)
        {
            return;
        }

        _pendingImeChange = false;
        if (_textBox is not null && !string.Equals(Text, _textBox.Text, StringComparison.Ordinal))
        {
            _fromInput = true;
            try
            {
                SetCurrentValue(TextProperty, _textBox.Text);
            }
            finally
            {
                _fromInput = false;
            }
        }

        NotifyUserEdited();
    }

    private void NotifyUserEdited()
    {
        RefreshStandaloneValidationState();
        ValueChanged?.Invoke(this, EventArgs.Empty);
        ElValidate.RaiseValidateRequested(this, ElFormTrigger.Change);
    }

    private void OnInnerLostKeyboardFocus(object sender, KeyboardFocusChangedEventArgs e)
    {
        if (!IsKeyboardFocusWithin)
        {
            RefreshStandaloneValidationState();
        }
    }

    private void OnPasswordPreviewTextInput(object sender, TextCompositionEventArgs e)
    {
        if (Readonly)
        {
            e.Handled = true;
        }
    }

    private void OnPasswordPreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (!Readonly)
        {
            return;
        }

        if (e.Key is not (Key.Tab or Key.Left or Key.Right or Key.Up or Key.Down or Key.Home or Key.End))
        {
            e.Handled = true;
        }
    }

    private void OnClearClick(object sender, RoutedEventArgs e)
    {
        e.Handled = true;
        _fromInput = true;
        try
        {
            SetCurrentValue(TextProperty, string.Empty);
        }
        finally
        {
            _fromInput = false;
        }

        Clear?.Invoke(this, EventArgs.Empty);
        NotifyUserEdited();
        FocusInput();
    }

    private void OnTogglePasswordClick(object sender, RoutedEventArgs e)
    {
        e.Handled = true;
        SetPasswordVisible(!PasswordVisible);
        SyncToInputs();
        FocusInput();
    }

    private void SetPasswordVisible(bool value)
    {
        if (!Equals(PasswordVisible, value))
        {
            SetValue(PasswordVisiblePropertyKey, value);
        }
    }

    private void FocusInput()
    {
        if (Type == ElInputType.Password && !PasswordVisible && _passwordBox is not null)
        {
            _passwordBox.Focus();
            return;
        }

        _textBox?.Focus();
    }
}
