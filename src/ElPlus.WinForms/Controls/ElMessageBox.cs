using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;

namespace ElPlus.WinForms;

/// <summary>
/// WinForms 消息确认框，对应 Element Plus 的 <c>ElMessageBox</c>。
/// 所有弹窗均经 <see cref="ElWinOverlayManager"/> 的 Dialog 宿主创建，不直接 `new Form()`。
/// </summary>
public static class ElMessageBox
{
    /// <summary>默认标题（提示），取自当前语言包。</summary>
    private static string DefaultAlertTitle => ElWinLocale.Current.AlertTitleText;

    /// <summary>默认标题（确认），取自当前语言包。</summary>
    private static string DefaultConfirmTitle => ElWinLocale.Current.ConfirmTitleText;

    /// <summary>默认标题（输入），取自当前语言包。</summary>
    private static string DefaultPromptTitle => ElWinLocale.Current.PromptTitleText;

    /// <summary>默认确认按钮文案，取自当前语言包。</summary>
    private static string DefaultConfirmText => ElWinLocale.Current.ConfirmText;

    /// <summary>默认取消按钮文案，取自当前语言包。</summary>
    private static string DefaultCancelText => ElWinLocale.Current.CancelText;

    /// <summary>显示仅含确认按钮的提示框。</summary>
    /// <param name="owner">父窗口，不能为 null。</param>
    /// <param name="message">提示内容。</param>
    /// <param name="title">标题；为 null 时取当前语言包（中文为“提示”）。</param>
    /// <param name="confirmText">确认按钮文本；为 null 时取当前语言包（中文为“确定”）。</param>
    /// <returns>点击确认返回 true，关闭 / Esc 返回 false。</returns>
    public static bool Alert(
        Form owner,
        string message,
        string? title = null,
        string? confirmText = null)
    {
        ElGuard.ThrowIfNull(message);
        var options = new ElMessageBoxOptions
        {
            ConfirmButtonText = confirmText,
            ShowCancelButton = false,
        };
        return Run(owner, message, title ?? DefaultAlertTitle, options) == ElMessageBoxResult.Confirm;
    }

    /// <summary>显示带确认 / 取消按钮的确认框。</summary>
    /// <param name="owner">父窗口，不能为 null。</param>
    /// <param name="message">确认内容。</param>
    /// <param name="title">标题；为 null 时取当前语言包（中文为“确认”）。</param>
    /// <param name="confirmText">确认按钮文本；为 null 时取当前语言包（中文为“确定”）。</param>
    /// <param name="cancelText">取消按钮文本；为 null 时取当前语言包（中文为“取消”）。</param>
    /// <returns>点击确认返回 true，取消 / 关闭 / Esc 返回 false。</returns>
    public static bool Confirm(
        Form owner,
        string message,
        string? title = null,
        string? confirmText = null,
        string? cancelText = null)
    {
        ElGuard.ThrowIfNull(message);
        var options = new ElMessageBoxOptions
        {
            ConfirmButtonText = confirmText ?? DefaultConfirmText,
            CancelButtonText = cancelText ?? DefaultCancelText,
        };
        return Run(owner, message, title ?? DefaultConfirmTitle, options) == ElMessageBoxResult.Confirm;
    }

    /// <summary>显示带单行输入框的输入框。</summary>
    /// <param name="owner">父窗口，不能为 null。</param>
    /// <param name="message">提示内容。</param>
    /// <param name="title">标题；为 null 时取当前语言包（中文为“输入”）。</param>
    /// <param name="defaultValue">输入框默认值，默认空字符串。</param>
    /// <param name="confirmText">确认按钮文本，默认“确定”。</param>
    /// <param name="cancelText">取消按钮文本，默认“取消”。</param>
    /// <returns>点击确认返回输入内容；取消 / 关闭 / Esc 返回 null。</returns>
    public static string? Prompt(
        Form owner,
        string message,
        string? title = null,
        string defaultValue = "",
        string? confirmText = null,
        string? cancelText = null)
    {
        ElGuard.ThrowIfNull(message);
        var options = new ElMessageBoxOptions
        {
            ConfirmButtonText = confirmText ?? DefaultConfirmText,
            CancelButtonText = cancelText,
            InputValue = defaultValue ?? string.Empty,
        };
        var result = RunPrompt(owner, message, title ?? DefaultPromptTitle, options);
        return result.Result == ElMessageBoxResult.Confirm ? result.Value ?? string.Empty : null;
    }

    /// <summary>
    /// 异步显示仅含确认按钮的提示框，对齐 Element Plus / WPF 侧的 <c>AlertAsync</c>。
    /// WinForms 宿主为同步模态 <see cref="Form.ShowDialog()"/>，因此返回的 Task 在消息框关闭时即已完成。
    /// </summary>
    /// <param name="owner">父窗口，不能为 null。</param>
    /// <param name="message">提示内容，不能为 null。</param>
    /// <param name="title">标题，默认“提示”。</param>
    /// <param name="options">可选配置；为 null 时使用默认配置，且始终只显示确认按钮。</param>
    /// <returns>点击确认返回 true，取消 / 关闭 / Esc 返回 false。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="owner"/> 或 <paramref name="message"/> 为 null。</exception>
    public static Task<bool> AlertAsync(
        Form owner,
        string message,
        string? title = null,
        ElMessageBoxOptions? options = null)
    {
        ElGuard.ThrowIfNull(owner);
        ElGuard.ThrowIfNull(message);
        var effective = Clone(options);
        effective.ShowCancelButton = false;
        return Invoke(owner, () => Run(owner, message, title ?? DefaultAlertTitle, effective) == ElMessageBoxResult.Confirm);
    }

    /// <summary>
    /// 异步显示带确认 / 取消按钮的确认框，对齐 Element Plus / WPF 侧的 <c>ConfirmAsync</c>。
    /// WinForms 宿主为同步模态，返回的 Task 在消息框关闭时即已完成。
    /// </summary>
    /// <param name="owner">父窗口，不能为 null。</param>
    /// <param name="message">确认内容，不能为 null。</param>
    /// <param name="title">标题，默认“确认”。</param>
    /// <param name="options">可选配置；为 null 时使用默认配置。</param>
    /// <returns>点击确认返回 true，取消 / 关闭 / Esc 返回 false。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="owner"/> 或 <paramref name="message"/> 为 null。</exception>
    public static Task<bool> ConfirmAsync(
        Form owner,
        string message,
        string? title = null,
        ElMessageBoxOptions? options = null)
    {
        ElGuard.ThrowIfNull(owner);
        ElGuard.ThrowIfNull(message);
        var effective = Clone(options);
        return Invoke(owner, () => Run(owner, message, title ?? DefaultConfirmTitle, effective) == ElMessageBoxResult.Confirm);
    }

    /// <summary>
    /// 异步显示带单行输入框的输入框，对齐 Element Plus / WPF 侧的 <c>PromptAsync</c>。
    /// WinForms 宿主为同步模态，返回的 Task 在消息框关闭时即已完成。
    /// </summary>
    /// <param name="owner">父窗口，不能为 null。</param>
    /// <param name="message">提示内容，不能为 null。</param>
    /// <param name="title">标题，默认“输入”。</param>
    /// <param name="options">可选配置；<see cref="ElMessageBoxOptions.InputValue"/> 为输入框初始值。</param>
    /// <returns>点击确认返回输入内容（可能为空字符串）；取消 / 关闭 / Esc 返回 null。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="owner"/> 或 <paramref name="message"/> 为 null。</exception>
    public static Task<string?> PromptAsync(
        Form owner,
        string message,
        string? title = null,
        ElMessageBoxOptions? options = null)
    {
        ElGuard.ThrowIfNull(owner);
        ElGuard.ThrowIfNull(message);
        var effective = Clone(options);
        return Invoke(owner, () =>
        {
            var result = RunPrompt(owner, message, title ?? DefaultPromptTitle, effective);
            return result.Result == ElMessageBoxResult.Confirm ? result.Value ?? string.Empty : null;
        });
    }

    /// <summary>
    /// 异步显示确认框并返回细分结果（区分取消与关闭），对齐 Element Plus / WPF 侧的 <c>ConfirmWithResultAsync</c>。
    /// 仅当 <see cref="ElMessageBoxOptions.DistinguishCancelAndClose"/> 为 true 时才可能返回 <see cref="ElMessageBoxResult.Close"/>。
    /// </summary>
    /// <param name="owner">父窗口，不能为 null。</param>
    /// <param name="message">确认内容，不能为 null。</param>
    /// <param name="title">标题，默认“确认”。</param>
    /// <param name="options">可选配置；为 null 时使用默认配置。</param>
    /// <returns>确认 / 取消 / 关闭三种结果之一。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="owner"/> 或 <paramref name="message"/> 为 null。</exception>
    public static Task<ElMessageBoxResult> ConfirmWithResultAsync(
        Form owner,
        string message,
        string? title = null,
        ElMessageBoxOptions? options = null)
    {
        ElGuard.ThrowIfNull(owner);
        ElGuard.ThrowIfNull(message);
        var effective = Clone(options);
        return Invoke(owner, () => Run(owner, message, title ?? DefaultConfirmTitle, effective));
    }

    /// <summary>
    /// 异步显示输入框并返回细分结果，对齐 Element Plus / WPF 侧的 <c>PromptWithResultAsync</c>。
    /// 仅当 <see cref="ElMessageBoxOptions.DistinguishCancelAndClose"/> 为 true 时才可能返回 <see cref="ElMessageBoxResult.Close"/>。
    /// </summary>
    /// <param name="owner">父窗口，不能为 null。</param>
    /// <param name="message">提示内容，不能为 null。</param>
    /// <param name="title">标题，默认“输入”。</param>
    /// <param name="options">可选配置；<see cref="ElMessageBoxOptions.InputValue"/> 为输入框初始值。</param>
    /// <returns>关闭方式与输入内容；取消 / 关闭时 <see cref="ElMessageBoxPromptResult.Value"/> 为 null。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="owner"/> 或 <paramref name="message"/> 为 null。</exception>
    public static Task<ElMessageBoxPromptResult> PromptWithResultAsync(
        Form owner,
        string message,
        string? title = null,
        ElMessageBoxOptions? options = null)
    {
        ElGuard.ThrowIfNull(owner);
        ElGuard.ThrowIfNull(message);
        var effective = Clone(options);
        return Invoke(owner, () => RunPrompt(owner, message, title ?? DefaultPromptTitle, effective));
    }

    private static ElMessageBoxOptions Clone(ElMessageBoxOptions? options) => options ?? new ElMessageBoxOptions();

    private static Task<T> Invoke<T>(Form owner, Func<T> factory)
    {
        // 消息框是同步模态：调用方在 UI 线程时直接执行（ShowDialog 自带消息泵），
        // 在后台线程时切回 owner 所在线程，避免跨线程创建窗体。
        if (owner.IsHandleCreated && owner.InvokeRequired)
        {
            #if NETFRAMEWORK
            return Task.FromResult((T)owner.Invoke(factory));
#else
            return Task.FromResult(owner.Invoke(factory));
#endif
        }

        return Task.FromResult(factory());
    }

    private static ElMessageBoxResult Run(
        Form owner,
        string message,
        string title,
        ElMessageBoxOptions options)
    {
        ElGuard.ThrowIfNull(owner);
        var dialog = new ElDialogOptions
        {
            Title = title,
            Width = 400,
            Height = 210,
            ShowFooter = true,
            ShowCancelButton = options.ShowCancelButton,
            ConfirmText = string.IsNullOrWhiteSpace(options.ConfirmButtonText) ? DefaultConfirmText : options.ConfirmButtonText!,
            CancelText = string.IsNullOrWhiteSpace(options.CancelButtonText) ? DefaultCancelText : options.CancelButtonText!,
            ShowClose = options.ShowClose,
            CloseOnEsc = options.CloseOnPressEscape,
            ContentFactory = () => CreateMessageContent(message, options),
        };

        var confirmed = ElWinOverlayManager.ShowDialog(owner, dialog);
        var result = confirmed
            ? ElMessageBoxResult.Confirm
            : options.DistinguishCancelAndClose && DialogForm.LastCloseWasDismiss
                ? ElMessageBoxResult.Close
                : ElMessageBoxResult.Cancel;
        options.Callback?.Invoke(result);
        return result;
    }

    private static ElMessageBoxPromptResult RunPrompt(
        Form owner,
        string message,
        string title,
        ElMessageBoxOptions options)
    {
        ElGuard.ThrowIfNull(owner);
        var input = new TextBox
        {
            Text = options.InputValue ?? string.Empty,
            Dock = DockStyle.Top,
        };
        if (options.InputType == ElInputType.Password)
        {
            input.UseSystemPasswordChar = true;
        }

        if (options.InputPlaceholder is not null)
        {
            ElTextBoxHelper.SetPlaceholder(input, options.InputPlaceholder);
        }

        var current = input.Text;
        input.TextChanged += (_, _) => current = input.Text;
        var dialog = new ElDialogOptions
        {
            Title = title,
            Width = 400,
            Height = 230,
            ShowFooter = true,
            ShowCancelButton = options.ShowCancelButton,
            ConfirmText = string.IsNullOrWhiteSpace(options.ConfirmButtonText) ? DefaultConfirmText : options.ConfirmButtonText!,
            CancelText = string.IsNullOrWhiteSpace(options.CancelButtonText) ? DefaultCancelText : options.CancelButtonText!,
            ShowClose = options.ShowClose,
            CloseOnEsc = options.CloseOnPressEscape,
            ContentFactory = () =>
            {
                var panel = new Panel { Dock = DockStyle.Fill };
                var label = CreateMessageLabel(message);
                label.Dock = DockStyle.Top;
                label.Height = 52;
                panel.Controls.Add(input);
                panel.Controls.Add(label);
                return panel;
            },
        };

        var confirmed = ElWinOverlayManager.ShowDialog(owner, dialog);
        ElMessageBoxResult result;
        if (confirmed && IsInputAccepted(current, options))
        {
            result = ElMessageBoxResult.Confirm;
        }
        else if (confirmed)
        {
            // 输入未通过校验时，按 Element Plus 的语义不算确认（不返回输入值）。
            result = ElMessageBoxResult.Cancel;
        }
        else
        {
            result = options.DistinguishCancelAndClose && DialogForm.LastCloseWasDismiss
                ? ElMessageBoxResult.Close
                : ElMessageBoxResult.Cancel;
        }

        options.Callback?.Invoke(result);
        return new ElMessageBoxPromptResult
        {
            Result = result,
            Value = result == ElMessageBoxResult.Confirm ? current : null,
        };
    }

    private static bool IsInputAccepted(string value, ElMessageBoxOptions options)
    {
        if (options.InputPattern is { Length: > 0 } pattern &&
            !System.Text.RegularExpressions.Regex.IsMatch(value ?? string.Empty, pattern))
        {
            return false;
        }

        return options.InputValidator is null || options.InputValidator(value ?? string.Empty);
    }

    private static Control CreateMessageContent(string message, ElMessageBoxOptions options)
    {
        var panel = new Panel { Dock = DockStyle.Fill };
        var label = CreateMessageLabel(message);
        if (options.AlignCenter)
        {
            label.TextAlign = ContentAlignment.MiddleCenter;
        }

        if (!options.ShowIcon)
        {
            panel.Controls.Add(label);
            return panel;
        }

        var icon = new MessageBoxIconControl(options.Type) { Dock = DockStyle.Left };
        panel.Controls.Add(label);
        panel.Controls.Add(icon);
        return panel;
    }

    private static Label CreateMessageLabel(string message) =>
        new()
        {
            Text = message ?? string.Empty,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft,
            AutoEllipsis = true,
        };
}

/// <summary>消息框左侧类型图标（自绘圆形 + 符号），颜色只引用语义令牌。</summary>
internal sealed class MessageBoxIconControl : Control
{
    private readonly ElMessageType _type;

    public MessageBoxIconControl(ElMessageType type)
    {
        _type = type;
        Width = 44;
        SetStyle(
            ControlStyles.UserPaint |
            ControlStyles.AllPaintingInWmPaint |
            ControlStyles.OptimizedDoubleBuffer |
            ControlStyles.ResizeRedraw,
            true);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var theme = ElWinThemeManager.Current;
        var scale = DeviceDpi <= 0 ? 1f : DeviceDpi / 96f;
        var g = e.Graphics;
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        g.Clear(Parent?.BackColor ?? theme.Color("BgOverlay"));

        var size = 22f * scale;
        var circle = new RectangleF((Width - size) / 2f, (Height - size) / 2f, size, size);
        var (token, symbol) = _type switch
        {
            ElMessageType.Success => ("Success", "✓"),
            ElMessageType.Warning => ("Warning", "!"),
            ElMessageType.Error => ("Danger", "×"),
            _ => ("Info", "i"),
        };

        ElPainter.FillRounded(g, circle, size / 2f, theme.Color(token));
        using var font = theme.CreateFont((float)theme.Scalar(ElTokenKeys.FontSizeSmall), FontStyle.Bold, scale);
        ElPainter.DrawText(
            g,
            symbol,
            Rectangle.Round(circle),
            font,
            theme.Color("White"),
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
    }
}
