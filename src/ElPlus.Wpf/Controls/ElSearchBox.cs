using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;

namespace ElPlus;

/// <summary>
/// 搜索框。用法：<c>&lt;el:ElSearchBox Text="{Binding Keyword}" Search="OnSearch" /&gt;</c>。
/// <para>在 <see cref="ElInput"/> 基础上提供搜索图标、清空与回车搜索事件/命令。</para>
/// </summary>
[TemplatePart(Name = PartInput, Type = typeof(ElInput))]
public class ElSearchBox : Control
{
    /// <summary>内部输入框部件名。</summary>
    public const string PartInput = "PART_Input";

    private ElInput? _input;
    private DispatcherTimer? _debounceTimer;

    static ElSearchBox()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(ElSearchBox), new FrameworkPropertyMetadata(typeof(ElSearchBox)));
    }

    /// <summary>初始化搜索框，并在卸载时停止未触发的防抖计时器。</summary>
    public ElSearchBox()
    {
        Unloaded += OnUnloaded;
    }

    /// <summary>搜索文本（双向绑定）。</summary>
    public static readonly DependencyProperty TextProperty = DependencyProperty.Register(
        nameof(Text), typeof(string), typeof(ElSearchBox),
        new FrameworkPropertyMetadata(string.Empty, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnTextPropertyChanged));

    /// <summary>占位文本；默认取 <see cref="ElLocale"/> 文案（中文为“搜索”）。</summary>
    public static readonly DependencyProperty PlaceholderProperty = DependencyProperty.Register(
        nameof(Placeholder), typeof(string), typeof(ElSearchBox),
        new FrameworkPropertyMetadata("搜索"));

    /// <summary>是否显示清空按钮。</summary>
    public static readonly DependencyProperty ClearableProperty = DependencyProperty.Register(
        nameof(Clearable), typeof(bool), typeof(ElSearchBox),
        new FrameworkPropertyMetadata(true));

    /// <summary>回车时是否触发搜索。</summary>
    public static readonly DependencyProperty SearchOnEnterProperty = DependencyProperty.Register(
        nameof(SearchOnEnter), typeof(bool), typeof(ElSearchBox),
        new FrameworkPropertyMetadata(true));

    /// <summary>文本变化时是否触发搜索。</summary>
    public static readonly DependencyProperty SearchOnTextChangedProperty = DependencyProperty.Register(
        nameof(SearchOnTextChanged), typeof(bool), typeof(ElSearchBox),
        new FrameworkPropertyMetadata(false));

    /// <summary>文本变化触发搜索的防抖毫秒数（仅 SearchOnTextChanged=true 时生效）。</summary>
    public static readonly DependencyProperty DebounceMillisecondsProperty = DependencyProperty.Register(
        nameof(DebounceMilliseconds), typeof(int), typeof(ElSearchBox),
        new FrameworkPropertyMetadata(0));

    /// <summary>搜索命令。</summary>
    public static readonly DependencyProperty SearchCommandProperty = DependencyProperty.Register(
        nameof(SearchCommand), typeof(ICommand), typeof(ElSearchBox),
        new FrameworkPropertyMetadata(null));

    /// <summary>搜索命令参数；为空时使用当前 Text。</summary>
    public static readonly DependencyProperty SearchCommandParameterProperty = DependencyProperty.Register(
        nameof(SearchCommandParameter), typeof(object), typeof(ElSearchBox),
        new FrameworkPropertyMetadata(null));

    /// <summary>控件尺寸。</summary>
    public static readonly DependencyProperty SizeProperty = ElSizeScope.AddOwner(typeof(ElSearchBox));

    /// <summary>搜索文本。</summary>
    public string Text { get => (string)GetValue(TextProperty); set => SetValue(TextProperty, value); }
    /// <summary>占位文本，默认取 <see cref="ElLocale"/> 文案（中文为“搜索”）。</summary>
    public string Placeholder
    {
        get => ElLocale.ReadDefaultText(this, PlaceholderProperty, "el.common.search");
        set => SetValue(PlaceholderProperty, value);
    }
    /// <summary>是否可清空。</summary>
    public bool Clearable { get => (bool)GetValue(ClearableProperty); set => SetValue(ClearableProperty, value); }
    /// <summary>回车触发搜索。</summary>
    public bool SearchOnEnter { get => (bool)GetValue(SearchOnEnterProperty); set => SetValue(SearchOnEnterProperty, value); }
    /// <summary>文本变化触发搜索。</summary>
    public bool SearchOnTextChanged { get => (bool)GetValue(SearchOnTextChangedProperty); set => SetValue(SearchOnTextChangedProperty, value); }
    /// <summary>防抖毫秒数。</summary>
    public int DebounceMilliseconds { get => (int)GetValue(DebounceMillisecondsProperty); set => SetValue(DebounceMillisecondsProperty, value); }
    /// <summary>搜索命令。</summary>
    public ICommand? SearchCommand { get => (ICommand?)GetValue(SearchCommandProperty); set => SetValue(SearchCommandProperty, value); }
    /// <summary>搜索命令参数。</summary>
    public object? SearchCommandParameter { get => GetValue(SearchCommandParameterProperty); set => SetValue(SearchCommandParameterProperty, value); }
    /// <summary>控件尺寸。</summary>
    public ElSize? Size { get => ElSizeScope.GetSize(this); set => ElSizeScope.SetSize(this, value); }

    /// <summary>触发搜索时发生。</summary>
    public event EventHandler<string>? Search;

    /// <inheritdoc />
    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        if (_input != null)
        {
            _input.KeyDown -= OnInputKeyDown;
        }

        _input = GetTemplateChild(PartInput) as ElInput;
        if (_input != null)
        {
            _input.KeyDown += OnInputKeyDown;
        }

        ElLocale.ApplyDefaultText(this, PlaceholderProperty, "el.common.search");
    }

    private void OnUnloaded(object sender, RoutedEventArgs e) => _debounceTimer?.Stop();

    /// <summary>主动触发搜索。</summary>
    public void RaiseSearch()
    {
        var text = Text ?? string.Empty;
        Search?.Invoke(this, text);
        var parameter = SearchCommandParameter ?? text;
        if (SearchCommand?.CanExecute(parameter) == true)
        {
            SearchCommand.Execute(parameter);
        }
    }

    private static void OnTextPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var box = (ElSearchBox)d;
        if (!box.SearchOnTextChanged)
        {
            return;
        }

        var delay = Math.Max(0, box.DebounceMilliseconds);
        if (delay <= 0)
        {
            box.RaiseSearch();
            return;
        }

        box._debounceTimer ??= new DispatcherTimer();
        box._debounceTimer.Stop();
        box._debounceTimer.Interval = TimeSpan.FromMilliseconds(delay);
        box._debounceTimer.Tick -= box.OnDebounceTick;
        box._debounceTimer.Tick += box.OnDebounceTick;
        box._debounceTimer.Start();
    }

    private void OnDebounceTick(object? sender, EventArgs e)
    {
        _debounceTimer?.Stop();
        RaiseSearch();
    }

    private void OnInputKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter && SearchOnEnter)
        {
            e.Handled = true;
            RaiseSearch();
        }
    }
}
