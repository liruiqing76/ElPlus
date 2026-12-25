using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;

namespace ElPlus;

/// <summary>
/// 模态消息框服务，对应 Element Plus 的 <c>ElMessageBox</c>。提供 Alert / Confirm / Prompt 三种命令式调用：
/// <list type="bullet">
///   <item><description><see cref="AlertAsync"/>：仅确认按钮，返回 <c>Task&lt;bool&gt;</c>（点击确认返回 true，关闭按钮 / 遮罩 / Esc 返回 false）；</description></item>
///   <item><description><see cref="ConfirmAsync"/>：确认 / 取消，确认返回 true，取消或点遮罩 / Esc 返回 false；</description></item>
///   <item><description><see cref="PromptAsync"/>：带输入框，确认返回输入文本，取消返回 null。</description></item>
///   <item><description><see cref="ConfirmWithResultAsync"/> / <see cref="PromptWithResultAsync"/>：返回 <see cref="ElMessageBoxResult"/>，可配合 <see cref="ElMessageBoxOptions.DistinguishCancelAndClose"/> 区分取消与关闭。</description></item>
/// </list>
/// 所有消息框通过 <see cref="OverlayManager"/> 以模态视口居中显示，不创建新窗口。
/// </summary>
public static class ElMessageBox
{
    /// <summary>浮层表面根边框部件名（属于 <c>ElMessageBoxSurface</c> 样式模板）。</summary>
    public const string PartSurface = "PART_Surface";

    /// <summary>标题栏容器部件名（属于 <c>ElMessageBoxSurface</c> 样式模板）。</summary>
    public const string PartHeader = "PART_Header";

    /// <summary>标题文本部件名（属于 <c>ElMessageBoxSurface</c> 样式模板）。</summary>
    public const string PartTitle = "PART_Title";

    /// <summary>关闭按钮部件名（属于 <c>ElMessageBoxSurface</c> 样式模板）。</summary>
    public const string PartClose = "PART_Close";

    /// <summary>正文区容器部件名（属于 <c>ElMessageBoxSurface</c> 样式模板）。</summary>
    public const string PartBody = "PART_Body";

    /// <summary>类型图标部件名（属于 <c>ElMessageBoxSurface</c> 样式模板）。</summary>
    public const string PartIcon = "PART_Icon";

    /// <summary>正文文字部件名（属于 <c>ElMessageBoxSurface</c> 样式模板）。</summary>
    public const string PartMessage = "PART_Message";

    /// <summary>输入框部件名（属于 <c>ElMessageBoxSurface</c> 样式模板）。</summary>
    public const string PartInput = "PART_Input";

    /// <summary>输入校验错误文字部件名（属于 <c>ElMessageBoxSurface</c> 样式模板）。</summary>
    public const string PartInputError = "PART_InputError";

    /// <summary>底部区容器部件名（属于 <c>ElMessageBoxSurface</c> 样式模板）。</summary>
    public const string PartFooter = "PART_Footer";

    /// <summary>取消按钮部件名（属于 <c>ElMessageBoxSurface</c> 样式模板）。</summary>
    public const string PartCancel = "PART_Cancel";

    /// <summary>确认按钮部件名（属于 <c>ElMessageBoxSurface</c> 样式模板）。</summary>
    public const string PartConfirm = "PART_Confirm";

    /// <summary>显示仅含确认按钮的提示框。</summary>
    /// <param name="message">正文；为 null 抛出 <see cref="ArgumentNullException"/>。</param>
    /// <param name="title">标题；null 不显示标题文字。</param>
    /// <param name="options">配置；null 使用默认值。</param>
    /// <returns>点击确认按钮返回 true；点击关闭按钮、点击遮罩或按 Esc 关闭返回 false。</returns>
    public static Task<bool> AlertAsync(string message, string? title = null, ElMessageBoxOptions? options = null)
    {
        var opts = Clone(options);
        return ShowCore(message, title, opts, prompt: false, showCancel: false, mapResult: (action, _) => action == ElMessageBoxResult.Confirm);
    }

    /// <summary>显示确认框。</summary>
    /// <param name="message">正文；为 null 抛出 <see cref="ArgumentNullException"/>。</param>
    /// <param name="title">标题；null 不显示标题文字。</param>
    /// <param name="options">配置；null 使用默认值。</param>
    /// <returns>确认返回 true；取消、关闭按钮、点遮罩或按 Esc 返回 false。</returns>
    public static Task<bool> ConfirmAsync(string message, string? title = null, ElMessageBoxOptions? options = null)
    {
        var opts = Clone(options);
        return ShowCore(message, title, opts, prompt: false, showCancel: opts.ShowCancelButton, mapResult: (action, _) => action == ElMessageBoxResult.Confirm);
    }

    /// <summary>显示带输入框的输入框。</summary>
    /// <param name="message">正文；为 null 抛出 <see cref="ArgumentNullException"/>。</param>
    /// <param name="title">标题；null 不显示标题文字。</param>
    /// <param name="options">配置；null 使用默认值。</param>
    /// <returns>确认返回输入文本（可能为空字符串）；取消返回 null。</returns>
    public static Task<string?> PromptAsync(string message, string? title = null, ElMessageBoxOptions? options = null)
    {
        var opts = Clone(options);
        return ShowCore<string?>(message, title, opts, prompt: true, showCancel: opts.ShowCancelButton, mapResult: (action, value) => action == ElMessageBoxResult.Confirm ? value ?? string.Empty : null);
    }

    /// <summary>显示确认框并返回具体动作（可区分取消与关闭）。</summary>
    /// <param name="message">正文；为 null 抛出 <see cref="ArgumentNullException"/>。</param>
    /// <param name="title">标题；null 不显示标题文字。</param>
    /// <param name="options">配置；null 使用默认值。</param>
    /// <returns>最终动作：<see cref="ElMessageBoxResult.Confirm"/> / <see cref="ElMessageBoxResult.Cancel"/> / <see cref="ElMessageBoxResult.Close"/>。</returns>
    public static Task<ElMessageBoxResult> ConfirmWithResultAsync(string message, string? title = null, ElMessageBoxOptions? options = null)
    {
        var opts = Clone(options);
        return ShowCore(message, title, opts, prompt: false, showCancel: opts.ShowCancelButton, mapResult: (action, _) => action);
    }

    /// <summary>显示带输入框的消息框并返回具体动作与输入值（可区分取消与关闭）。</summary>
    /// <param name="message">正文；为 null 抛出 <see cref="ArgumentNullException"/>。</param>
    /// <param name="title">标题；null 不显示标题文字。</param>
    /// <param name="options">配置；null 使用默认值。</param>
    /// <returns>结果对象，包含最终动作与确认时的输入文本。</returns>
    public static Task<ElMessageBoxPromptResult> PromptWithResultAsync(string message, string? title = null, ElMessageBoxOptions? options = null)
    {
        var opts = Clone(options);
        return ShowCore(
            message,
            title,
            opts,
            prompt: true,
            showCancel: opts.ShowCancelButton,
            mapResult: (action, value) => new ElMessageBoxPromptResult
            {
                Result = action,
                Value = action == ElMessageBoxResult.Confirm ? value ?? string.Empty : null,
            });
    }

    private static Task<T> ShowCore<T>(
        string message,
        string? title,
        ElMessageBoxOptions options,
        bool prompt,
        bool showCancel,
        Func<ElMessageBoxResult, string?, T> mapResult)
    {
        ArgumentNullException.ThrowIfNull(message);
        var window = OverlayServiceHelper.ResolveOwner(options.Owner);
        var locale = ElLocale.For(options.Owner ?? window);
        var tcs = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);

        var model = new MessageBoxModel
        {
            Title = title,
            Message = message,
            Type = options.Type,
            ShowIcon = options.ShowIcon,
            ConfirmButtonText = string.IsNullOrEmpty(options.ConfirmButtonText) ? locale.ConfirmText : options.ConfirmButtonText,
            CancelButtonText = string.IsNullOrEmpty(options.CancelButtonText) ? locale.CancelText : options.CancelButtonText,
            InputValue = options.InputValue ?? string.Empty,
            InputPlaceholder = options.InputPlaceholder ?? string.Empty,
            InputType = options.InputType,
            CloseIcon = options.CloseIcon,
        };

        var surface = new ContentControl
        {
            DataContext = model,
            Tag = options.CustomClass,
        };
        if (options.CustomStyle is not null)
        {
            surface.Style = options.CustomStyle;
        }
        else if (OverlayServiceHelper.ResolveStyle("ElMessageBoxSurface") is { } style)
        {
            surface.Style = style;
        }

        surface.Width = OverlayServiceHelper.ReadToken("ElMessageBoxWidth", 420d);
        surface.ApplyTemplate();

        ElInput? input = null;
        TextBlock? errorText = null;
        OverlayHandle? overlay = null;
        var wired = false;
        var closedByResult = false;
        var processing = false;

        ElMessageBoxResult Normalize(ElMessageBoxResult action) =>
            action == ElMessageBoxResult.Close && !options.DistinguishCancelAndClose
                ? ElMessageBoxResult.Cancel
                : action;

        void Complete(ElMessageBoxResult rawAction, string? value)
        {
            var action = Normalize(rawAction);
            closedByResult = true;
            options.Callback?.Invoke(action);
            tcs.TrySetResult(mapResult(action, value));
            overlay?.Close();
        }

        async Task<bool> AllowCloseAsync(ElMessageBoxResult rawAction)
        {
            if (options.BeforeClose is null)
            {
                return true;
            }

            try
            {
                return await options.BeforeClose(Normalize(rawAction));
            }
            catch (Exception)
            {
                return false;
            }
        }

        void ShowError()
        {
            if (errorText is not null)
            {
                errorText.Text = string.IsNullOrWhiteSpace(options.InputErrorMessage) ? locale.MessageBoxInputError : options.InputErrorMessage;
                errorText.Visibility = Visibility.Visible;
            }
        }

        bool ValidateInput(string? value)
        {
            var text = value ?? string.Empty;
            if (options.InputPattern is { Length: > 0 } pattern && !MatchesPattern(text, pattern))
            {
                return false;
            }

            if (options.InputValidator is { } validator && !validator(text))
            {
                return false;
            }

            return true;
        }

        void Wire()
        {
            if (wired || surface.Template is not { } template)
            {
                return;
            }

            var confirm = template.FindName(PartConfirm, surface) as ButtonBase;
            var cancel = template.FindName(PartCancel, surface) as ButtonBase;
            if (confirm is null)
            {
                return;
            }

            wired = true;
            input = template.FindName(PartInput, surface) as ElInput;
            errorText = template.FindName(PartInputError, surface) as TextBlock;

            confirm.Click += async (_, _) =>
            {
                if (processing)
                {
                    return;
                }

                if (prompt && !ValidateInput(input?.Text ?? model.InputValue))
                {
                    ShowError();
                    return;
                }

                processing = true;
                if (!await AllowCloseAsync(ElMessageBoxResult.Confirm))
                {
                    processing = false;
                    return;
                }

                Complete(ElMessageBoxResult.Confirm, prompt ? input?.Text ?? model.InputValue ?? string.Empty : null);
            };

            if (cancel is not null)
            {
                cancel.Click += async (_, _) =>
                {
                    if (processing)
                    {
                        return;
                    }

                    processing = true;
                    if (!await AllowCloseAsync(ElMessageBoxResult.Cancel))
                    {
                        processing = false;
                        return;
                    }

                    Complete(ElMessageBoxResult.Cancel, null);
                };
                cancel.Visibility = showCancel ? Visibility.Visible : Visibility.Collapsed;
            }

            if (template.FindName(PartIcon, surface) is FrameworkElement icon)
            {
                icon.Visibility = model.ShowIcon ? Visibility.Visible : Visibility.Collapsed;
            }

            if (template.FindName(PartClose, surface) is ButtonBase close)
            {
                System.Windows.Automation.AutomationProperties.SetName(close, locale.CloseMessageBoxText);
                close.Click += async (_, _) =>
                {
                    if (processing)
                    {
                        return;
                    }

                    processing = true;
                    if (!await AllowCloseAsync(ElMessageBoxResult.Close))
                    {
                        processing = false;
                        return;
                    }

                    Complete(ElMessageBoxResult.Close, null);
                };
                close.Visibility = options.ShowClose ? Visibility.Visible : Visibility.Collapsed;
            }

            var titleText = template.FindName(PartTitle, surface) as TextBlock;
            if (titleText is not null)
            {
                titleText.Text = model.Title ?? string.Empty;
                titleText.Visibility = string.IsNullOrEmpty(model.Title) ? Visibility.Collapsed : Visibility.Visible;
            }

            if (input is not null)
            {
                input.Visibility = prompt ? Visibility.Visible : Visibility.Collapsed;
                input.Type = model.InputType;
                if (prompt)
                {
                    input.ValueChanged += (_, _) =>
                    {
                        if (errorText is not null)
                        {
                            errorText.Visibility = Visibility.Collapsed;
                        }
                    };
                }
            }

            if (options.Center || options.AlignCenter)
            {
                // Center 负责内容水平居中；AlignCenter 负责消息框在视口中垂直居中（同时保持内容水平居中）
                if (titleText is not null)
                {
                    titleText.TextAlignment = TextAlignment.Center;
                    titleText.HorizontalAlignment = HorizontalAlignment.Center;
                }

                if (template.FindName(PartBody, surface) is FrameworkElement body)
                {
                    body.HorizontalAlignment = HorizontalAlignment.Center;
                }

                if (template.FindName(PartMessage, surface) is TextBlock messageText)
                {
                    messageText.TextAlignment = TextAlignment.Center;
                }

                if (template.FindName(PartFooter, surface) is FrameworkElement footer)
                {
                    footer.HorizontalAlignment = HorizontalAlignment.Center;
                }
            }

            if (options.Draggable && template.FindName(PartHeader, surface) is FrameworkElement header)
            {
                TranslateTransform? dragTransform = null;
                Point dragStart = default;
                double originX = 0;
                double originY = 0;
                var dragging = false;

                header.MouseLeftButtonDown += (_, e) =>
                {
                    dragging = true;
                    dragStart = e.GetPosition(surface);
                    dragTransform = surface.RenderTransform as TranslateTransform ?? new TranslateTransform();
                    surface.RenderTransform = dragTransform;
                    originX = dragTransform.X;
                    originY = dragTransform.Y;
                    header.CaptureMouse();
                    e.Handled = true;
                };

                header.MouseMove += (_, e) =>
                {
                    if (!dragging || dragTransform is null || e.LeftButton != MouseButtonState.Pressed)
                    {
                        return;
                    }

                    var current = e.GetPosition(surface);
                    dragTransform.X = originX + (current.X - dragStart.X);
                    dragTransform.Y = originY + (current.Y - dragStart.Y);
                };

                header.MouseLeftButtonUp += (_, _) =>
                {
                    if (!dragging)
                    {
                        return;
                    }

                    dragging = false;
                    header.ReleaseMouseCapture();
                };
            }
        }

        Wire();
        surface.Loaded += (_, _) => Wire();

        var overlayOptions = new OverlayOptions
        {
            // 视口正中：水平与垂直均居中；AlignCenter 显式强调垂直居中（与仅控制内容水平对齐的 Center 区分）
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
            BeforeClose = options.BeforeClose is null ? null : () => AllowCloseAsync(ElMessageBoxResult.Close),
        };

        var shownOverlay = OverlayManager.ShowForWindow(window, surface, overlayOptions);
        overlay = shownOverlay;
        shownOverlay.Closed += (_, _) =>
        {
            if (!closedByResult)
            {
                closedByResult = true;
                var action = Normalize(ElMessageBoxResult.Close);
                options.Callback?.Invoke(action);
                tcs.TrySetResult(mapResult(action, null));
            }
        };

        return tcs.Task;
    }

    private static bool MatchesPattern(string text, string pattern)
    {
        try
        {
            return Regex.IsMatch(text, pattern);
        }
        catch (ArgumentException)
        {
            // 非法正则视为校验失败，保持消息框打开并显示错误文案，而不是把异常抛给调用方
            return false;
        }
    }

    private static ElMessageBoxOptions Clone(ElMessageBoxOptions? source)
    {
        source ??= new ElMessageBoxOptions();
        return new ElMessageBoxOptions
        {
            ConfirmButtonText = source.ConfirmButtonText,
            CancelButtonText = source.CancelButtonText,
            Type = source.Type,
            ShowIcon = source.ShowIcon,
            ShowCancelButton = source.ShowCancelButton,
            ShowClose = source.ShowClose,
            CloseIcon = source.CloseIcon,
            CloseOnClickModal = source.CloseOnClickModal,
            CloseOnPressEscape = source.CloseOnPressEscape,
            InputValue = source.InputValue,
            InputPlaceholder = source.InputPlaceholder,
            InputType = source.InputType,
            InputPattern = source.InputPattern,
            InputValidator = source.InputValidator,
            InputErrorMessage = source.InputErrorMessage,
            DistinguishCancelAndClose = source.DistinguishCancelAndClose,
            Draggable = source.Draggable,
            Center = source.Center,
            AlignCenter = source.AlignCenter,
            BeforeClose = source.BeforeClose,
            Callback = source.Callback,
            CustomClass = source.CustomClass,
            CustomStyle = source.CustomStyle,
            Owner = source.Owner,
        };
    }

    private sealed class MessageBoxModel
    {
        public string? Title { get; init; }

        public string Message { get; init; } = string.Empty;

        public ElMessageType Type { get; init; }

        public bool ShowIcon { get; init; } = true;

        public string ConfirmButtonText { get; init; } = "确定";

        public string CancelButtonText { get; init; } = "取消";

        public string InputValue { get; init; } = string.Empty;

        public string InputPlaceholder { get; init; } = string.Empty;

        public ElInputType InputType { get; init; } = ElInputType.Text;

        public Geometry? CloseIcon { get; init; }
    }
}
