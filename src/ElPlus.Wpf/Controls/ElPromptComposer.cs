using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;

namespace ElPlus;

/// <summary>
/// AI 提示词输入器：多行输入、附件标签、状态 / 模型信息与发送 / 停止动作。
/// <para>
/// 默认 Enter 提交、Shift+Enter 换行（<see cref="SubmitOnEnter"/> 可关闭），忽略输入法组合中的 Enter；
/// <see cref="IsStreaming"/> 为 true 时动作按钮切换为 <see cref="StopText"/> 并触发 <see cref="StopRequested"/>。
/// 控件只负责状态、命令与事件，外观全部由默认样式与令牌控制。
/// </para>
/// </summary>
[TemplatePart(Name = PartBorder, Type = typeof(Border))]
[TemplatePart(Name = PartInput, Type = typeof(TextBox))]
[TemplatePart(Name = PartPlaceholder, Type = typeof(TextBlock))]
[TemplatePart(Name = PartAttachments, Type = typeof(ItemsControl))]
[TemplatePart(Name = PartStatusDot, Type = typeof(FrameworkElement))]
[TemplatePart(Name = PartActionButton, Type = typeof(Button))]
public class ElPromptComposer : Control
{
    /// <summary>模板外框部件名。</summary>
    public const string PartBorder = "PART_Border";

    /// <summary>模板多行输入框部件名。</summary>
    public const string PartInput = "PART_Input";

    /// <summary>模板占位文案部件名。</summary>
    public const string PartPlaceholder = "PART_Placeholder";

    /// <summary>模板附件列表部件名。</summary>
    public const string PartAttachments = "PART_Attachments";

    /// <summary>模板状态圆点部件名。</summary>
    public const string PartStatusDot = "PART_StatusDot";

    /// <summary>模板发送 / 停止按钮部件名。</summary>
    public const string PartActionButton = "PART_ActionButton";

    private static readonly DependencyPropertyKey CanSubmitPropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(CanSubmit),
        typeof(bool),
        typeof(ElPromptComposer),
        new FrameworkPropertyMetadata(false));

    private static readonly DependencyPropertyKey IsActionEnabledPropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(IsActionEnabled),
        typeof(bool),
        typeof(ElPromptComposer),
        new FrameworkPropertyMetadata(false));

    private static readonly DependencyPropertyKey ActionTextPropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(ActionText),
        typeof(string),
        typeof(ElPromptComposer),
        new FrameworkPropertyMetadata(string.Empty));

    /// <summary>是否可提交（文本非空白且未在流式中），默认 false（只读）。</summary>
    public static readonly DependencyProperty CanSubmitProperty = CanSubmitPropertyKey.DependencyProperty;

    /// <summary>动作按钮是否可用（流式中或可提交），默认 false（只读）。</summary>
    public static readonly DependencyProperty IsActionEnabledProperty = IsActionEnabledPropertyKey.DependencyProperty;

    /// <summary>动作按钮当前文案（发送文案或停止文案），只读。</summary>
    public static readonly DependencyProperty ActionTextProperty = ActionTextPropertyKey.DependencyProperty;

    /// <summary>输入文本（双向绑定默认开启），默认空字符串。</summary>
    public static readonly DependencyProperty TextProperty = DependencyProperty.Register(
        nameof(Text),
        typeof(string),
        typeof(ElPromptComposer),
        new FrameworkPropertyMetadata(string.Empty, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnStateChanged));

    /// <summary>占位文案，默认空字符串。</summary>
    public static readonly DependencyProperty PlaceholderProperty = DependencyProperty.Register(
        nameof(Placeholder),
        typeof(string),
        typeof(ElPromptComposer),
        new FrameworkPropertyMetadata(string.Empty));

    /// <summary>底部展示的模型名称，默认空字符串（不显示）。</summary>
    public static readonly DependencyProperty ModelNameProperty = DependencyProperty.Register(
        nameof(ModelName),
        typeof(string),
        typeof(ElPromptComposer),
        new FrameworkPropertyMetadata(string.Empty));

    /// <summary>底部展示的状态文本，默认空字符串（不显示）。</summary>
    public static readonly DependencyProperty StatusTextProperty = DependencyProperty.Register(
        nameof(StatusText),
        typeof(string),
        typeof(ElPromptComposer),
        new FrameworkPropertyMetadata(string.Empty));

    /// <summary>是否正在流式输出，默认 false；为 true 时动作按钮切换为停止。</summary>
    public static readonly DependencyProperty IsStreamingProperty = DependencyProperty.Register(
        nameof(IsStreaming),
        typeof(bool),
        typeof(ElPromptComposer),
        new FrameworkPropertyMetadata(false, OnStateChanged));

    /// <summary>是否允许按 Enter 提交（Shift+Enter 始终换行），默认 true。</summary>
    public static readonly DependencyProperty SubmitOnEnterProperty = DependencyProperty.Register(
        nameof(SubmitOnEnter),
        typeof(bool),
        typeof(ElPromptComposer),
        new FrameworkPropertyMetadata(true));

    /// <summary>非流式状态下动作按钮的文案，默认“发送”。</summary>
    public static readonly DependencyProperty SendTextProperty = DependencyProperty.Register(
        nameof(SendText),
        typeof(string),
        typeof(ElPromptComposer),
        new FrameworkPropertyMetadata("发送", OnStateChanged));

    /// <summary>流式状态下动作按钮的文案，默认“停止”。</summary>
    public static readonly DependencyProperty StopTextProperty = DependencyProperty.Register(
        nameof(StopText),
        typeof(string),
        typeof(ElPromptComposer),
        new FrameworkPropertyMetadata("停止", OnStateChanged));

    private TextBox? _input;
    private ItemsControl? _attachments;
    private Button? _actionButton;
    private readonly RoutedEventHandler _attachmentClickHandler;

    static ElPromptComposer()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(ElPromptComposer), new FrameworkPropertyMetadata(typeof(ElPromptComposer)));
    }

    /// <summary>初始化提示词输入器。</summary>
    public ElPromptComposer()
    {
        _attachmentClickHandler = OnAttachmentClick;
        Attachments.CollectionChanged += OnAttachmentsChanged;
        UpdateState();
    }

    /// <summary>附件集合（按添加顺序展示）。</summary>
    public ObservableCollection<ElPromptAttachment> Attachments { get; } = new();

    /// <summary>输入文本（双向绑定默认开启），默认空字符串。</summary>
    public string Text
    {
        get => (string?)GetValue(TextProperty) ?? string.Empty;
        set => SetValue(TextProperty, value ?? string.Empty);
    }

    /// <summary>占位文案，默认空字符串。</summary>
    public string Placeholder
    {
        get => (string?)GetValue(PlaceholderProperty) ?? string.Empty;
        set => SetValue(PlaceholderProperty, value ?? string.Empty);
    }

    /// <summary>底部展示的模型名称，默认空字符串（不显示）。</summary>
    public string ModelName
    {
        get => (string?)GetValue(ModelNameProperty) ?? string.Empty;
        set => SetValue(ModelNameProperty, value ?? string.Empty);
    }

    /// <summary>底部展示的状态文本，默认空字符串（不显示）。</summary>
    public string StatusText
    {
        get => (string?)GetValue(StatusTextProperty) ?? string.Empty;
        set => SetValue(StatusTextProperty, value ?? string.Empty);
    }

    /// <summary>是否正在流式输出，默认 false。</summary>
    public bool IsStreaming
    {
        get => (bool)GetValue(IsStreamingProperty);
        set => SetValue(IsStreamingProperty, value);
    }

    /// <summary>是否允许按 Enter 提交（Shift+Enter 始终换行），默认 true。</summary>
    public bool SubmitOnEnter
    {
        get => (bool)GetValue(SubmitOnEnterProperty);
        set => SetValue(SubmitOnEnterProperty, value);
    }

    /// <summary>非流式状态下动作按钮的文案，默认取 <see cref="ElLocale"/> 文案（中文为“发送”）。</summary>
    public string SendText
    {
        get => ElLocale.ReadDefaultText(this, SendTextProperty, "el.ai.composer.send");
        set => SetValue(SendTextProperty, value ?? string.Empty);
    }

    /// <summary>流式状态下动作按钮的文案，默认取 <see cref="ElLocale"/> 文案（中文为“停止”）。</summary>
    public string StopText
    {
        get => ElLocale.ReadDefaultText(this, StopTextProperty, "el.ai.composer.stop");
        set => SetValue(StopTextProperty, value ?? string.Empty);
    }

    /// <summary>附件移除按钮的提示文案，取当前 <see cref="ElLocale"/>（中文为“移除附件”）。</summary>
    public string RemoveAttachmentToolTip => ElLocale.For(this).Get("el.ai.composer.removeAttachment");

    /// <summary>是否可提交（文本非空白且未在流式中），默认 false（只读）。</summary>
    public bool CanSubmit => (bool)GetValue(CanSubmitProperty);

    /// <summary>动作按钮是否可用（流式中或可提交），默认 false（只读）。</summary>
    public bool IsActionEnabled => (bool)GetValue(IsActionEnabledProperty);

    /// <summary>动作按钮当前文案（发送文案或停止文案），只读。</summary>
    public string ActionText => (string)GetValue(ActionTextProperty);

    /// <summary>输入文本变化时触发。</summary>
    public event EventHandler? TextChanged;

    /// <summary>用户请求发送时触发（按钮点击或 Enter 提交）。</summary>
    public event EventHandler? SendRequested;

    /// <summary>流式状态下用户请求停止时触发（按钮点击或调用 <see cref="Submit"/>）。</summary>
    public event EventHandler? StopRequested;

    /// <summary>触发发送或停止：流式中触发 <see cref="StopRequested"/>，可提交时触发 <see cref="SendRequested"/>，否则不做任何事。</summary>
    public void Submit()
    {
        if (IsStreaming)
        {
            StopRequested?.Invoke(this, EventArgs.Empty);
            return;
        }

        if (CanSubmit)
        {
            SendRequested?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <summary>添加一个附件；名称为空白时不添加。</summary>
    /// <param name="name">附件名称（首尾空白会被去除）。</param>
    /// <param name="detail">附件附加说明；null 表示不展示。</param>
    /// <returns>添加成功的附件；名称为空白时返回 null。</returns>
    public ElPromptAttachment? AddAttachment(string name, string? detail = null)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return null;
        }

        var attachment = new ElPromptAttachment(name, detail);
        Attachments.Add(attachment);
        return attachment;
    }

    /// <summary>移除指定附件。</summary>
    /// <param name="attachment">要移除的附件。</param>
    /// <returns>找到并移除返回 true；否则返回 false。</returns>
    public bool RemoveAttachment(ElPromptAttachment? attachment)
    {
        return attachment is not null && Attachments.Remove(attachment);
    }

    /// <summary>清空输入文本与全部附件（不改变 <see cref="IsStreaming"/> 状态，也不触发发送 / 停止事件）。</summary>
    public void Clear()
    {
        Text = string.Empty;
        Attachments.Clear();
    }

    /// <inheritdoc />
    public override void OnApplyTemplate()
    {
        ElLocale.ApplyDefaultText(this, SendTextProperty, "el.ai.composer.send");
        ElLocale.ApplyDefaultText(this, StopTextProperty, "el.ai.composer.stop");
        if (_input is not null)
        {
            _input.PreviewKeyDown -= OnInputPreviewKeyDown;
        }

        if (_actionButton is not null)
        {
            _actionButton.Click -= OnActionButtonClick;
        }

        if (_attachments is not null)
        {
            _attachments.RemoveHandler(ButtonBase.ClickEvent, _attachmentClickHandler);
        }

        base.OnApplyTemplate();
        _input = GetTemplateChild(PartInput) as TextBox;
        if (_input is not null)
        {
            _input.PreviewKeyDown += OnInputPreviewKeyDown;
        }

        _attachments = GetTemplateChild(PartAttachments) as ItemsControl;
        if (_attachments is not null)
        {
            _attachments.AddHandler(ButtonBase.ClickEvent, _attachmentClickHandler);
        }

        _actionButton = GetTemplateChild(PartActionButton) as Button;
        if (_actionButton is not null)
        {
            _actionButton.Click += OnActionButtonClick;
        }

        UpdateState();
    }

    private static void OnStateChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var composer = (ElPromptComposer)d;
        composer.UpdateState();
        if (e.Property == TextProperty)
        {
            composer.TextChanged?.Invoke(composer, EventArgs.Empty);
        }
    }

    private void OnAttachmentsChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        UpdateState();
    }

    private void UpdateState()
    {
        var canSubmit = !IsStreaming && !string.IsNullOrWhiteSpace(Text);
        SetValue(CanSubmitPropertyKey, canSubmit);
        SetValue(IsActionEnabledPropertyKey, IsStreaming || canSubmit);
        SetValue(ActionTextPropertyKey, IsStreaming ? StopText : SendText);
    }

    private void OnActionButtonClick(object sender, RoutedEventArgs e)
    {
        Submit();
    }

    private void OnInputPreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.ImeProcessed)
        {
            return;
        }

        if (e.Key == Key.Enter && SubmitOnEnter && !IsStreaming && (Keyboard.Modifiers & ModifierKeys.Shift) == 0)
        {
            if (CanSubmit)
            {
                e.Handled = true;
                Submit();
            }
        }
    }

    private void OnAttachmentClick(object sender, RoutedEventArgs e)
    {
        if (e.OriginalSource is not DependencyObject source)
        {
            return;
        }

        var button = FindVisualParent<Button>(source);
        if (button?.DataContext is ElPromptAttachment attachment)
        {
            RemoveAttachment(attachment);
            e.Handled = true;
        }
    }

    private static T? FindVisualParent<T>(DependencyObject node) where T : DependencyObject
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
