using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;

namespace ElPlus;

/// <summary>
/// AI Agent 命令 / 沙箱终端输出视图：按行展示命令、标准输出、错误、提示与成功信息，并显示运行状态与退出码。
/// <para>
/// 通过 <see cref="AppendLine"/> 追加整行、<see cref="AppendChunk"/> 追加流式分块（同类型合并到末行）；
/// 只维护输出内容与状态，不启动任何进程。运行状态 / 退出码到状态文案与语义色的映射由模板触发器完成。
/// </para>
/// </summary>
[TemplatePart(Name = PartBorder, Type = typeof(Border))]
[TemplatePart(Name = PartScroll, Type = typeof(ScrollViewer))]
[TemplatePart(Name = PartItems, Type = typeof(ItemsControl))]
public class ElTerminalView : Control
{
    /// <summary>模板外框部件名。</summary>
    public const string PartBorder = "PART_Border";

    /// <summary>输出滚动容器部件名。</summary>
    public const string PartScroll = "PART_Scroll";

    /// <summary>输出行列表部件名。</summary>
    public const string PartItems = "PART_Items";

    private static readonly DependencyPropertyKey StatusTextPropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(StatusText),
        typeof(string),
        typeof(ElTerminalView),
        new FrameworkPropertyMetadata("就绪"));

    private static readonly DependencyPropertyKey IsSuccessPropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(IsSuccess),
        typeof(bool),
        typeof(ElTerminalView),
        new FrameworkPropertyMetadata(false));

    private static readonly DependencyPropertyKey IsErrorPropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(IsError),
        typeof(bool),
        typeof(ElTerminalView),
        new FrameworkPropertyMetadata(false));

    private ScrollViewer? _scroll;

    static ElTerminalView()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(ElTerminalView), new FrameworkPropertyMetadata(typeof(ElTerminalView)));
    }

    /// <summary>初始化终端输出视图。</summary>
    public ElTerminalView()
    {
        Lines.CollectionChanged += OnLinesChanged;
    }

    /// <summary>终端标题，默认“终端”。</summary>
    public static readonly DependencyProperty TitleProperty = DependencyProperty.Register(
        nameof(Title),
        typeof(string),
        typeof(ElTerminalView),
        new FrameworkPropertyMetadata("终端"));

    /// <summary>是否正在运行，默认 false；为 true 时状态显示“运行中”。</summary>
    public static readonly DependencyProperty IsRunningProperty = DependencyProperty.Register(
        nameof(IsRunning),
        typeof(bool),
        typeof(ElTerminalView),
        new FrameworkPropertyMetadata(false, OnRunStateChanged));

    /// <summary>进程退出码，默认 null；未运行时决定状态文案与成功 / 失败语义。</summary>
    public static readonly DependencyProperty ExitCodeProperty = DependencyProperty.Register(
        nameof(ExitCode),
        typeof(int?),
        typeof(ElTerminalView),
        new FrameworkPropertyMetadata(null, OnRunStateChanged));

    /// <summary>追加内容时是否自动滚动到底部，默认 true。</summary>
    public static readonly DependencyProperty AutoScrollProperty = DependencyProperty.Register(
        nameof(AutoScroll),
        typeof(bool),
        typeof(ElTerminalView),
        new FrameworkPropertyMetadata(true));

    /// <summary>只读派生状态文案：运行中 / 已就绪 / 已完成 · 退出码 0 / 失败 · 退出码 N。</summary>
    public static readonly DependencyProperty StatusTextProperty = StatusTextPropertyKey.DependencyProperty;

    /// <summary>只读派生属性：未运行且退出码为 0 时为 true。</summary>
    public static readonly DependencyProperty IsSuccessProperty = IsSuccessPropertyKey.DependencyProperty;

    /// <summary>只读派生属性：未运行且退出码非 0 时为 true。</summary>
    public static readonly DependencyProperty IsErrorProperty = IsErrorPropertyKey.DependencyProperty;

    /// <summary>终端输出行集合（按追加顺序展示）。</summary>
    public ObservableCollection<ElTerminalLine> Lines { get; } = new();

    /// <summary>终端标题。</summary>
    public string Title
    {
        get => (string)GetValue(TitleProperty);
        set => SetValue(TitleProperty, value);
    }

    /// <summary>是否正在运行。</summary>
    public bool IsRunning
    {
        get => (bool)GetValue(IsRunningProperty);
        set => SetValue(IsRunningProperty, value);
    }

    /// <summary>进程退出码；未退出时为 null。</summary>
    public int? ExitCode
    {
        get => (int?)GetValue(ExitCodeProperty);
        set => SetValue(ExitCodeProperty, value);
    }

    /// <summary>追加内容时是否自动滚动到底部。</summary>
    public bool AutoScroll
    {
        get => (bool)GetValue(AutoScrollProperty);
        set => SetValue(AutoScrollProperty, value);
    }

    /// <summary>只读派生状态文案。</summary>
    public string StatusText => (string)GetValue(StatusTextProperty);

    /// <summary>只读派生属性：未运行且退出码为 0。</summary>
    public bool IsSuccess => (bool)GetValue(IsSuccessProperty);

    /// <summary>只读派生属性：未运行且退出码非 0。</summary>
    public bool IsError => (bool)GetValue(IsErrorProperty);

    /// <summary>追加一行输出。</summary>
    /// <param name="text">行文本；null 按空行处理。</param>
    /// <param name="kind">输出行类型，默认 <see cref="ElTerminalLineKind.Output"/>。</param>
    public void AppendLine(string? text, ElTerminalLineKind kind = ElTerminalLineKind.Output)
    {
        Lines.Add(new ElTerminalLine(text, kind));
    }

    /// <summary>追加流式分块：末行与 <paramref name="kind"/> 相同则拼接到末行，否则新增一行；空 / null 文本忽略。</summary>
    /// <param name="text">分块文本。</param>
    /// <param name="kind">输出行类型，默认 <see cref="ElTerminalLineKind.Output"/>。</param>
    public void AppendChunk(string? text, ElTerminalLineKind kind = ElTerminalLineKind.Output)
    {
        if (string.IsNullOrEmpty(text))
        {
            return;
        }

        if (Lines.Count > 0 && Lines[^1].Kind == kind)
        {
            Lines[^1].Text += text;
            AutoScrollToEnd();
            return;
        }

        Lines.Add(new ElTerminalLine(text, kind));
    }

    /// <summary>清空输出行；不改变 <see cref="IsRunning"/> 与 <see cref="ExitCode"/>。</summary>
    public void Clear() => Lines.Clear();

    /// <inheritdoc />
    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        _ = GetTemplateChild(PartBorder);
        _scroll = GetTemplateChild(PartScroll) as ScrollViewer;
        _ = GetTemplateChild(PartItems);
        AutoScrollToEnd();
    }

    private static void OnRunStateChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
        ((ElTerminalView)d).UpdateDerived();

    private void UpdateDerived()
    {
        var running = IsRunning;
        var exitCode = ExitCode;

        if (running)
        {
            SetValue(StatusTextPropertyKey, "运行中");
            SetValue(IsSuccessPropertyKey, false);
            SetValue(IsErrorPropertyKey, false);
            return;
        }

        if (exitCode is int code)
        {
            var success = code == 0;
            SetValue(StatusTextPropertyKey, success ? "已完成 · 退出码 0" : $"失败 · 退出码 {code}");
            SetValue(IsSuccessPropertyKey, success);
            SetValue(IsErrorPropertyKey, !success);
            return;
        }

        SetValue(StatusTextPropertyKey, "就绪");
        SetValue(IsSuccessPropertyKey, false);
        SetValue(IsErrorPropertyKey, false);
    }

    private void OnLinesChanged(object? sender, NotifyCollectionChangedEventArgs e) => AutoScrollToEnd();

    private void AutoScrollToEnd()
    {
        if (!AutoScroll || _scroll is null)
        {
            return;
        }

        var scroll = _scroll;
        Dispatcher.BeginInvoke(
            new Action(() =>
            {
                if (AutoScroll)
                {
                    scroll.ScrollToEnd();
                }
            }),
            DispatcherPriority.Background);
    }
}
