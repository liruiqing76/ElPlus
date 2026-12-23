using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;

namespace ElPlus;

/// <summary>
/// 模态消息框服务，对应 Element Plus 的 <c>ElMessageBox</c>。提供 Alert / Confirm / Prompt 三种命令式调用：
/// <list type="bullet">
///   <item><description><see cref="AlertAsync"/>：仅确认按钮，返回 <c>Task&lt;bool&gt;</c>（关闭即 true）；</description></item>
///   <item><description><see cref="ConfirmAsync"/>：确认 / 取消，确认返回 true，取消或点遮罩 / Esc 返回 false；</description></item>
///   <item><description><see cref="PromptAsync"/>：带输入框，确认返回输入文本，取消返回 null。</description></item>
/// </list>
/// 所有消息框通过 <see cref="OverlayManager"/> 以模态视口居中显示，不创建新窗口。
/// </summary>
public static class ElMessageBox
{
    /// <summary>显示仅含确认按钮的提示框。</summary>
    /// <param name="message">正文。</param>
    /// <param name="title">标题；null 不显示标题文字。</param>
    /// <param name="options">配置；null 使用默认值。</param>
    /// <returns>关闭后返回 true。</returns>
    public static Task<bool> AlertAsync(string message, string? title = null, ElMessageBoxOptions? options = null)
    {
        var opts = Clone(options);
        return ShowCore<bool>(message, title, opts, prompt: false, showCancel: false, confirmResult: _ => true, cancelResult: false);
    }

    /// <summary>显示确认框。</summary>
    /// <param name="message">正文。</param>
    /// <param name="title">标题；null 不显示标题文字。</param>
    /// <param name="options">配置；null 使用默认值。</param>
    /// <returns>确认返回 true；取消、关闭按钮、点遮罩或按 Esc 返回 false。</returns>
    public static Task<bool> ConfirmAsync(string message, string? title = null, ElMessageBoxOptions? options = null)
    {
        var opts = Clone(options);
        return ShowCore<bool>(message, title, opts, prompt: false, showCancel: opts.ShowCancelButton, confirmResult: _ => true, cancelResult: false);
    }

    /// <summary>显示带输入框的输入框。</summary>
    /// <param name="message">正文。</param>
    /// <param name="title">标题；null 不显示标题文字。</param>
    /// <param name="options">配置；null 使用默认值。</param>
    /// <returns>确认返回输入文本（可能为空字符串）；取消返回 null。</returns>
    public static Task<string?> PromptAsync(string message, string? title = null, ElMessageBoxOptions? options = null)
    {
        var opts = Clone(options);
        return ShowCore<string?>(message, title, opts, prompt: true, showCancel: opts.ShowCancelButton, confirmResult: input => input ?? string.Empty, cancelResult: null);
    }

    private static Task<T> ShowCore<T>(
        string message,
        string? title,
        ElMessageBoxOptions options,
        bool prompt,
        bool showCancel,
        Func<string?, T> confirmResult,
        T cancelResult)
    {
        ArgumentNullException.ThrowIfNull(message);
        var window = OverlayServiceHelper.ResolveOwner(options.Owner);
        var tcs = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);

        var model = new MessageBoxModel
        {
            Title = title,
            Message = message,
            Type = options.Type,
            ConfirmButtonText = options.ConfirmButtonText,
            CancelButtonText = options.CancelButtonText,
            InputValue = options.InputValue ?? string.Empty,
            InputPlaceholder = options.InputPlaceholder ?? string.Empty,
        };

        var surface = new ContentControl { DataContext = model };
        if (OverlayServiceHelper.ResolveStyle("ElMessageBoxSurface") is { } style)
        {
            surface.Style = style;
        }

        surface.Width = OverlayServiceHelper.ReadToken("ElMessageBoxWidth", 420d);
        surface.ApplyTemplate();

        ElInput? input = null;
        OverlayHandle? overlay = null;
        var wired = false;
        var closedByResult = false;

        void Wire()
        {
            if (wired || surface.Template is not { } template)
            {
                return;
            }

            var confirm = template.FindName("PART_Confirm", surface) as ButtonBase;
            var cancel = template.FindName("PART_Cancel", surface) as ButtonBase;
            if (confirm is null)
            {
                return;
            }

            wired = true;
            input = template.FindName("PART_Input", surface) as ElInput;

            confirm.Click += (_, _) =>
            {
                closedByResult = true;
                var value = prompt ? input?.Text ?? model.InputValue ?? string.Empty : null;
                tcs.TrySetResult(confirmResult(value));
                overlay?.Close();
            };

            void Cancel()
            {
                closedByResult = true;
                tcs.TrySetResult(cancelResult);
                overlay?.Close();
            }

            if (cancel is not null)
            {
                cancel.Click += (_, _) => Cancel();
                cancel.Visibility = showCancel ? Visibility.Visible : Visibility.Collapsed;
            }

            if (template.FindName("PART_Close", surface) is ButtonBase close)
            {
                close.Click += (_, _) => Cancel();
                close.Visibility = options.ShowClose ? Visibility.Visible : Visibility.Collapsed;
            }

            if (template.FindName("PART_Title", surface) is TextBlock titleText)
            {
                titleText.Text = model.Title ?? string.Empty;
                titleText.Visibility = string.IsNullOrEmpty(model.Title) ? Visibility.Collapsed : Visibility.Visible;
            }

            if (input is not null)
            {
                input.Visibility = prompt ? Visibility.Visible : Visibility.Collapsed;
            }
        }

        Wire();
        surface.Loaded += (_, _) => Wire();

        var overlayOptions = new OverlayOptions
        {
            Placement = OverlayPlacement.ViewportCenter,
            Offset = 0,
            Padding = 4,
            Flip = false,
            ShowArrow = false,
            Modal = true,
            DismissOnClickOutside = options.CloseOnClickModal,
            DismissOnEscape = options.CloseOnPressEscape,
            FocusTrap = true,
            RestoreFocus = true,
        };

        overlay = OverlayManager.ShowForWindow(window, surface, overlayOptions);
        overlay.Closed += (_, _) =>
        {
            if (!closedByResult)
            {
                tcs.TrySetResult(cancelResult);
            }
        };

        return tcs.Task;
    }

    private static ElMessageBoxOptions Clone(ElMessageBoxOptions? source)
    {
        source ??= new ElMessageBoxOptions();
        return new ElMessageBoxOptions
        {
            ConfirmButtonText = source.ConfirmButtonText,
            CancelButtonText = source.CancelButtonText,
            Type = source.Type,
            ShowCancelButton = source.ShowCancelButton,
            ShowClose = source.ShowClose,
            CloseOnClickModal = source.CloseOnClickModal,
            CloseOnPressEscape = source.CloseOnPressEscape,
            InputValue = source.InputValue,
            InputPlaceholder = source.InputPlaceholder,
            Owner = source.Owner,
        };
    }

    private sealed class MessageBoxModel
    {
        public string? Title { get; init; }

        public string Message { get; init; } = string.Empty;

        public ElMessageType Type { get; init; }

        public string ConfirmButtonText { get; init; } = "确定";

        public string CancelButtonText { get; init; } = "取消";

        public string InputValue { get; init; } = string.Empty;

        public string InputPlaceholder { get; init; } = string.Empty;
    }
}
