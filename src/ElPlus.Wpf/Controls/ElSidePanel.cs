using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace ElPlus;

/// <summary>侧栏面板：带标题、关闭按钮、内容区的轻量容器。</summary>
[TemplatePart(Name = PartCloseButton, Type = typeof(Button))]
public class ElSidePanel : ContentControl
{
    /// <summary>关闭按钮部件名。</summary>
    public const string PartCloseButton = "PART_CloseButton";
    private Button? _closeButton;

    static ElSidePanel()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(ElSidePanel), new FrameworkPropertyMetadata(typeof(ElSidePanel)));
    }

    /// <summary>标题。</summary>
    public static readonly DependencyProperty TitleProperty = DependencyProperty.Register(
        nameof(Title), typeof(string), typeof(ElSidePanel), new FrameworkPropertyMetadata(string.Empty));
    /// <summary>是否显示关闭按钮。</summary>
    public static readonly DependencyProperty ClosableProperty = DependencyProperty.Register(
        nameof(Closable), typeof(bool), typeof(ElSidePanel), new FrameworkPropertyMetadata(true));
    /// <summary>是否显示面板。</summary>
    public static readonly DependencyProperty IsOpenProperty = DependencyProperty.Register(
        nameof(IsOpen), typeof(bool), typeof(ElSidePanel), new FrameworkPropertyMetadata(true, OnIsOpenChanged));
    /// <summary>头部右侧扩展内容。</summary>
    public static readonly DependencyProperty HeaderExtraProperty = DependencyProperty.Register(
        nameof(HeaderExtra), typeof(object), typeof(ElSidePanel), new FrameworkPropertyMetadata(null));

    /// <summary>标题。</summary>
    public string Title { get => (string)GetValue(TitleProperty); set => SetValue(TitleProperty, value); }
    /// <summary>是否可关闭。</summary>
    public bool Closable { get => (bool)GetValue(ClosableProperty); set => SetValue(ClosableProperty, value); }
    /// <summary>是否打开。</summary>
    public bool IsOpen { get => (bool)GetValue(IsOpenProperty); set => SetValue(IsOpenProperty, value); }
    /// <summary>头部扩展内容。</summary>
    public object? HeaderExtra { get => GetValue(HeaderExtraProperty); set => SetValue(HeaderExtraProperty, value); }

    /// <summary>关闭事件：<see cref="IsOpen"/> 由 true 变为 false 时触发（点关闭按钮或外部设置均触发）。</summary>
    public event RoutedEventHandler? Closed;

    /// <inheritdoc />
    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        if (_closeButton != null)
        {
            _closeButton.Click -= OnCloseClick;
        }

        _closeButton = GetTemplateChild(PartCloseButton) as Button;
        if (_closeButton != null)
        {
            _closeButton.Click += OnCloseClick;
        }
    }

    private static void OnIsOpenChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var panel = (ElSidePanel)d;
        if ((bool)e.OldValue && !(bool)e.NewValue)
        {
            panel.Closed?.Invoke(panel, new RoutedEventArgs());
        }
    }

    private void OnCloseClick(object sender, RoutedEventArgs e) => IsOpen = false;
}
