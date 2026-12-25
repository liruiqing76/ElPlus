using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace ElPlus;

/// <summary>
/// 标签输入框，对应 Element Plus 的 <c>el-input-tag</c>。
/// 用法：<c>&lt;el:ElInputTag Placeholder="输入后回车" /&gt;</c>，输入文本后按回车或分隔符（默认逗号）生成标签。
/// <para>
/// 标签保存在 <see cref="Tags"/> 集合；<see cref="Closable"/> 控制标签是否显示关闭按钮；
/// <see cref="MaxCount"/> 大于 0 时限制最多标签数；退格键在输入为空时删除末尾标签。
/// 默认占位文案走语言包（<c>el.inputTag.placeholder</c>），显式设置 <see cref="Placeholder"/> 优先。
/// </para>
/// </summary>
[TemplatePart(Name = PartInput, Type = typeof(TextBox))]
[TemplatePart(Name = PartTags, Type = typeof(ItemsControl))]
public class ElInputTag : Control
{
    /// <summary>模板输入框部件名。</summary>
    public const string PartInput = "PART_Input";

    /// <summary>模板标签列表部件名。</summary>
    public const string PartTags = "PART_Tags";

    /// <summary>输入框文本，默认空字符串。</summary>
    public static readonly DependencyProperty TextProperty = DependencyProperty.Register(
        nameof(Text),
        typeof(string),
        typeof(ElInputTag),
        new FrameworkPropertyMetadata(string.Empty, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault));

    /// <summary>占位文案，默认「请输入后按回车添加」（受当前语言包影响）。</summary>
    public static readonly DependencyProperty PlaceholderProperty = DependencyProperty.Register(
        nameof(Placeholder),
        typeof(string),
        typeof(ElInputTag),
        new FrameworkPropertyMetadata(null));

    /// <summary>标签是否显示关闭按钮，默认 true。</summary>
    public static readonly DependencyProperty ClosableProperty = DependencyProperty.Register(
        nameof(Closable),
        typeof(bool),
        typeof(ElInputTag),
        new FrameworkPropertyMetadata(true));

    /// <summary>最多标签数；0 表示不限制，默认 0。</summary>
    public static readonly DependencyProperty MaxCountProperty = DependencyProperty.Register(
        nameof(MaxCount),
        typeof(int),
        typeof(ElInputTag),
        new FrameworkPropertyMetadata(0));

    /// <summary>分隔符字符串，默认逗号「,」；输入回车始终会生成标签。</summary>
    public static readonly DependencyProperty DelimiterProperty = DependencyProperty.Register(
        nameof(Delimiter),
        typeof(string),
        typeof(ElInputTag),
        new FrameworkPropertyMetadata(","));

    /// <summary>控件尺寸；null 表示继承 <see cref="ElSizeScope"/> 作用域，默认 null。</summary>
    public static readonly DependencyProperty SizeProperty = ElSizeScope.AddOwner(typeof(ElInputTag));

    private TextBox? _input;
    private ItemsControl? _tags;
    private readonly RoutedEventHandler _tagCloseHandler;

    static ElInputTag()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(ElInputTag), new FrameworkPropertyMetadata(typeof(ElInputTag)));
    }

    /// <summary>初始化标签输入框。</summary>
    public ElInputTag()
    {
        _tagCloseHandler = OnTagClose;
    }

    /// <summary>标签集合（按添加顺序保存）。</summary>
    public ObservableCollection<string> Tags { get; } = new();

    /// <summary>输入框文本，默认空字符串。</summary>
    public string Text
    {
        get => (string)GetValue(TextProperty);
        set => SetValue(TextProperty, value);
    }

    /// <summary>占位文案；默认使用当前语言包文案。</summary>
    public string Placeholder
    {
        get => ElLocale.ReadDefaultText(this, PlaceholderProperty, "el.inputTag.placeholder");
        set => SetValue(PlaceholderProperty, value);
    }

    /// <summary>标签是否显示关闭按钮，默认 true。</summary>
    public bool Closable
    {
        get => (bool)GetValue(ClosableProperty);
        set => SetValue(ClosableProperty, value);
    }

    /// <summary>最多标签数；0 表示不限制。</summary>
    public int MaxCount
    {
        get => (int)GetValue(MaxCountProperty);
        set => SetValue(MaxCountProperty, value);
    }

    /// <summary>分隔符字符串，默认「,」。</summary>
    public string Delimiter
    {
        get => (string)GetValue(DelimiterProperty);
        set => SetValue(DelimiterProperty, value);
    }

    /// <summary>控件尺寸；null 表示继承 <see cref="ElSizeScope"/> 作用域。</summary>
    public ElSize? Size
    {
        get => ElSizeScope.GetSize(this);
        set => ElSizeScope.SetSize(this, value);
    }

    /// <summary>添加一个标签后触发。</summary>
    public event EventHandler<ElTagChangedEventArgs>? TagAdded;

    /// <summary>移除一个标签后触发。</summary>
    public event EventHandler<ElTagChangedEventArgs>? TagRemoved;

    /// <summary>向 <see cref="Tags"/> 添加一个标签；空白、超限时返回 false。</summary>
    /// <param name="value">标签文本，首尾空白会被去除。</param>
    /// <returns>成功添加返回 true；文本为空或达到 <see cref="MaxCount"/> 返回 false。</returns>
    public bool AddTag(string? value)
    {
        var text = value?.Trim();
        if (string.IsNullOrEmpty(text))
        {
            return false;
        }

        if (MaxCount > 0 && Tags.Count >= MaxCount)
        {
            return false;
        }

        Tags.Add(text);
        TagAdded?.Invoke(this, new ElTagChangedEventArgs(text, Tags.Count - 1));
        return true;
    }

    /// <summary>移除指定下标的标签。</summary>
    /// <param name="index">标签下标。</param>
    /// <returns>下标合法并移除返回 true；越界返回 false。</returns>
    public bool RemoveAt(int index)
    {
        if (index < 0 || index >= Tags.Count)
        {
            return false;
        }

        var value = Tags[index];
        Tags.RemoveAt(index);
        TagRemoved?.Invoke(this, new ElTagChangedEventArgs(value, index));
        return true;
    }

    /// <summary>移除首个匹配的标签（按精确文本比较）。</summary>
    /// <param name="value">标签文本。</param>
    /// <returns>找到并移除返回 true。</returns>
    public bool RemoveTag(string? value)
    {
        if (value is null)
        {
            return false;
        }

        var index = Tags.IndexOf(value);
        return index >= 0 && RemoveAt(index);
    }

    /// <inheritdoc />
    public override void OnApplyTemplate()
    {
        if (_input is not null)
        {
            _input.KeyDown -= OnInputKeyDown;
            _input.LostFocus -= OnInputLostFocus;
        }

        if (_tags is not null)
        {
            _tags.RemoveHandler(ElTag.CloseEvent, _tagCloseHandler);
        }

        base.OnApplyTemplate();
        ElLocale.ApplyDefaultText(this, PlaceholderProperty, "el.inputTag.placeholder");

        _input = GetTemplateChild(PartInput) as TextBox;
        if (_input is not null)
        {
            _input.KeyDown += OnInputKeyDown;
            _input.LostFocus += OnInputLostFocus;
        }

        _tags = GetTemplateChild(PartTags) as ItemsControl;
        _tags?.AddHandler(ElTag.CloseEvent, _tagCloseHandler);
    }

    private void OnInputKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            CommitInput();
            e.Handled = true;
            return;
        }

        if (e.Key == Key.Back && string.IsNullOrEmpty(Text) && Tags.Count > 0)
        {
            RemoveAt(Tags.Count - 1);
            e.Handled = true;
            return;
        }

        if (!string.IsNullOrEmpty(Delimiter) && e.Key is Key.OemComma or Key.OemSemicolon or Key.OemPeriod or Key.Space)
        {
            var typed = GetTypedChar(e.Key);
            if (typed is not null && Delimiter.IndexOf(typed.Value) >= 0)
            {
                CommitInput();
                e.Handled = true;
            }
        }
    }

    private void OnInputLostFocus(object sender, RoutedEventArgs e) => CommitInput();

    private void CommitInput()
    {
        if (string.IsNullOrWhiteSpace(Text))
        {
            return;
        }

        var parts = string.IsNullOrEmpty(Delimiter)
            ? new[] { Text }
            : Text.Split(Delimiter.ToCharArray(), StringSplitOptions.RemoveEmptyEntries);

        foreach (var part in parts)
        {
            if (!AddTag(part) && MaxCount > 0 && Tags.Count >= MaxCount)
            {
                break;
            }
        }

        Text = string.Empty;
    }

    private void OnTagClose(object sender, RoutedEventArgs e)
    {
        if (e.OriginalSource is FrameworkElement { DataContext: string value })
        {
            RemoveTag(value);
            e.Handled = true;
        }
    }

    private static char? GetTypedChar(Key key) => key switch
    {
        Key.OemComma => ',',
        Key.OemSemicolon => ';',
        Key.OemPeriod => '.',
        Key.Space => ' ',
        _ => null,
    };
}
