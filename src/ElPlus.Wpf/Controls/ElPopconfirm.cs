using System.Windows;
using System.Windows.Input;

namespace ElPlus;

/// <summary>
/// 气泡确认框，对应 Element Plus 的 <c>el-popconfirm</c>。
/// 用法：<c>&lt;el:ElPopconfirm Title="确定删除吗？" Confirm="OnConfirm"&gt;&lt;el:ElButton Content="删除" /&gt;&lt;/el:ElPopconfirm&gt;</c>。
/// <para>
/// 继承 <see cref="ElPopover"/>：<see cref="ElPopover.Title"/> 作为确认提示文案，默认点击触发；
/// 点击确认 / 取消按钮分别触发 <see cref="Confirm"/> / <see cref="Cancel"/> 并自动关闭气泡。
/// 浮层统一经 <see cref="OverlayManager"/> 显示，样式见 <c>Themes/Controls/ElPopconfirm.xaml</c>。
/// </para>
/// </summary>
public class ElPopconfirm : ElPopover
{
    /// <summary>确认按钮文案，默认「确定」（受当前语言包影响）。</summary>
    public static readonly DependencyProperty ConfirmButtonTextProperty = DependencyProperty.Register(
        nameof(ConfirmButtonText),
        typeof(string),
        typeof(ElPopconfirm),
        new FrameworkPropertyMetadata("确定"));

    /// <summary>取消按钮文案，默认「取消」（受当前语言包影响）。</summary>
    public static readonly DependencyProperty CancelButtonTextProperty = DependencyProperty.Register(
        nameof(CancelButtonText),
        typeof(string),
        typeof(ElPopconfirm),
        new FrameworkPropertyMetadata("取消"));

    /// <summary>确认按钮类型，默认 <see cref="ElButtonType.Primary"/>。</summary>
    public static readonly DependencyProperty ConfirmButtonTypeProperty = DependencyProperty.Register(
        nameof(ConfirmButtonType),
        typeof(ElButtonType),
        typeof(ElPopconfirm),
        new FrameworkPropertyMetadata(ElButtonType.Primary));

    /// <summary>取消按钮类型，默认 <see cref="ElButtonType.Default"/>。</summary>
    public static readonly DependencyProperty CancelButtonTypeProperty = DependencyProperty.Register(
        nameof(CancelButtonType),
        typeof(ElButtonType),
        typeof(ElPopconfirm),
        new FrameworkPropertyMetadata(ElButtonType.Default));

    /// <summary>是否显示取消按钮，默认 true。</summary>
    public static readonly DependencyProperty ShowCancelButtonProperty = DependencyProperty.Register(
        nameof(ShowCancelButton),
        typeof(bool),
        typeof(ElPopconfirm),
        new FrameworkPropertyMetadata(true));

    private readonly ICommand _confirmCommand;
    private readonly ICommand _cancelCommand;

    static ElPopconfirm()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(ElPopconfirm), new FrameworkPropertyMetadata(typeof(ElPopconfirm)));
    }

    /// <summary>初始化气泡确认框：默认点击触发、悬停不自动隐藏。</summary>
    public ElPopconfirm()
    {
        Trigger = ElOverlayTrigger.Click;
        HideAfter = 0;
        _confirmCommand = new RelayCommand(ExecuteConfirm);
        _cancelCommand = new RelayCommand(ExecuteCancel);
    }

    /// <summary>确认按钮文案，默认「确定」（受当前语言包影响）。</summary>
    public string ConfirmButtonText
    {
        get => ElLocale.ReadDefaultText(this, ConfirmButtonTextProperty, "el.common.confirm");
        set => SetValue(ConfirmButtonTextProperty, value);
    }

    /// <summary>取消按钮文案，默认「取消」（受当前语言包影响）。</summary>
    public string CancelButtonText
    {
        get => ElLocale.ReadDefaultText(this, CancelButtonTextProperty, "el.common.cancel");
        set => SetValue(CancelButtonTextProperty, value);
    }

    /// <summary>确认按钮类型，默认 <see cref="ElButtonType.Primary"/>。</summary>
    public ElButtonType ConfirmButtonType
    {
        get => (ElButtonType)GetValue(ConfirmButtonTypeProperty);
        set => SetValue(ConfirmButtonTypeProperty, value);
    }

    /// <summary>取消按钮类型，默认 <see cref="ElButtonType.Default"/>。</summary>
    public ElButtonType CancelButtonType
    {
        get => (ElButtonType)GetValue(CancelButtonTypeProperty);
        set => SetValue(CancelButtonTypeProperty, value);
    }

    /// <summary>是否显示取消按钮，默认 true。</summary>
    public bool ShowCancelButton
    {
        get => (bool)GetValue(ShowCancelButtonProperty);
        set => SetValue(ShowCancelButtonProperty, value);
    }

    /// <summary>确认命令：触发 <see cref="Confirm"/> 并关闭气泡。</summary>
    public ICommand ConfirmCommand => _confirmCommand;

    /// <summary>取消命令：触发 <see cref="Cancel"/> 并关闭气泡。</summary>
    public ICommand CancelCommand => _cancelCommand;

    /// <summary>点击确认按钮后触发。</summary>
    public event EventHandler? Confirm;

    /// <summary>点击取消按钮后触发。</summary>
    public event EventHandler? Cancel;

    /// <inheritdoc />
    protected override string SurfaceStyleKey => "ElPopconfirmSurface";

    /// <inheritdoc />
    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        ElLocale.ApplyDefaultText(this, ConfirmButtonTextProperty, "el.common.confirm");
        ElLocale.ApplyDefaultText(this, CancelButtonTextProperty, "el.common.cancel");
    }

    private void ExecuteConfirm()
    {
        ClosePopup();
        Confirm?.Invoke(this, EventArgs.Empty);
    }

    private void ExecuteCancel()
    {
        ClosePopup();
        Cancel?.Invoke(this, EventArgs.Empty);
    }

    private sealed class RelayCommand : ICommand
    {
        private readonly Action _execute;

        public RelayCommand(Action execute) => _execute = execute;

        public event EventHandler? CanExecuteChanged
        {
            add { }
            remove { }
        }

        public bool CanExecute(object? parameter) => true;

        public void Execute(object? parameter) => _execute();
    }
}
