using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;

namespace ElPlus;

/// <summary>
/// Windows 原生系统消息框（Win32 MessageBox）。与库内的 <see cref="ElMessageBox"/> 分开：
/// 前者由操作系统绘制、不参与 ElPlus 主题；后者走 <see cref="OverlayManager"/>、跟随主题与语言包。
/// <para>该能力属于 WPF / Windows 原生模块，不受「Element Plus 对齐层浮层唯一出口」约束。</para>
/// </summary>
public static class ElSystemMessage
{
    private const uint MbOk = 0x00000000;
    private const uint MbOkCancel = 0x00000001;
    private const uint MbYesNoCancel = 0x00000003;
    private const uint MbYesNo = 0x00000004;
    private const uint MbRetryCancel = 0x00000005;
    private const uint MbIconError = 0x00000010;
    private const uint MbIconQuestion = 0x00000020;
    private const uint MbIconWarning = 0x00000030;
    private const uint MbIconInformation = 0x00000040;
    private const uint MbDefButton2 = 0x00000100;
    private const uint MbDefButton3 = 0x00000200;
    private const uint MbTopMost = 0x00040000;

    /// <summary>
    /// 显示 Windows 原生系统消息框（模态，阻塞当前线程直到用户关闭）。
    /// </summary>
    /// <param name="message">消息正文，不能为空。</param>
    /// <param name="title">消息框标题，默认空字符串。</param>
    /// <param name="icon">图标类型，默认 <see cref="ElSystemMessageIcon.Information"/>。</param>
    /// <param name="buttons">按钮组合，默认 <see cref="ElSystemMessageButtons.Ok"/>。</param>
    /// <param name="owner">父窗口；非 null 时消息框以该窗口为 Owner。</param>
    /// <returns>用户选择的按钮结果。</returns>
    /// <exception cref="ArgumentException"><paramref name="message"/> 为 null、空串或仅空白字符。</exception>
    /// <exception cref="InvalidOperationException">未在 UI 线程调用。</exception>
    public static ElSystemMessageResult Show(
        string message,
        string? title = null,
        ElSystemMessageIcon icon = ElSystemMessageIcon.Information,
        ElSystemMessageButtons buttons = ElSystemMessageButtons.Ok,
        Window? owner = null)
        => Show(new ElSystemMessageOptions
        {
            Message = message,
            Title = title ?? string.Empty,
            Icon = icon,
            Buttons = buttons,
            Owner = owner,
        });

    /// <summary>
    /// 按配置显示 Windows 原生系统消息框。
    /// </summary>
    /// <param name="options">消息框配置。</param>
    /// <returns>用户选择的按钮结果。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="options"/> 为 null。</exception>
    /// <exception cref="ArgumentException"><see cref="ElSystemMessageOptions.Message"/> 为空或仅空白字符。</exception>
    /// <exception cref="InvalidOperationException">未在 UI 线程调用。</exception>
    public static ElSystemMessageResult Show(ElSystemMessageOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        if (string.IsNullOrWhiteSpace(options.Message))
        {
            throw new ArgumentException("系统消息内容不能为空。", nameof(options));
        }

        if (Application.Current?.Dispatcher is { } dispatcher && !dispatcher.CheckAccess())
        {
            throw new InvalidOperationException("ElSystemMessage 只能在 UI 线程调用；后台线程请先 Dispatcher.Invoke。");
        }

        var handle = ResolveOwnerHandle(options.Owner);
        var result = MessageBoxW(handle, options.Message, options.Title ?? string.Empty, BuildFlags(options));
        return MapResult(result);
    }

    internal static uint BuildFlags(ElSystemMessageOptions options)
    {
        var flags = options.Icon switch
        {
            ElSystemMessageIcon.Information => MbIconInformation,
            ElSystemMessageIcon.Warning => MbIconWarning,
            ElSystemMessageIcon.Error => MbIconError,
            ElSystemMessageIcon.Question => MbIconQuestion,
            _ => 0u,
        };

        flags |= options.Buttons switch
        {
            ElSystemMessageButtons.OkCancel => MbOkCancel,
            ElSystemMessageButtons.YesNo => MbYesNo,
            ElSystemMessageButtons.YesNoCancel => MbYesNoCancel,
            ElSystemMessageButtons.RetryCancel => MbRetryCancel,
            _ => MbOk,
        };

        flags |= options.DefaultButton switch
        {
            ElSystemMessageDefaultButton.Second => MbDefButton2,
            ElSystemMessageDefaultButton.Third => MbDefButton3,
            _ => 0u,
        };

        if (options.TopMost)
        {
            flags |= MbTopMost;
        }

        return flags;
    }

    internal static ElSystemMessageResult MapResult(int value) => value switch
    {
        1 => ElSystemMessageResult.Ok,
        2 => ElSystemMessageResult.Cancel,
        4 => ElSystemMessageResult.Retry,
        6 => ElSystemMessageResult.Yes,
        7 => ElSystemMessageResult.No,
        _ => ElSystemMessageResult.None,
    };

    internal static IntPtr ResolveOwnerHandle(Window? owner)
    {
        if (owner is not null)
        {
            var handle = new WindowInteropHelper(owner).Handle;
            if (handle != IntPtr.Zero)
            {
                return handle;
            }
        }

        if (Application.Current?.MainWindow is { } main)
        {
            var handle = new WindowInteropHelper(main).Handle;
            if (handle != IntPtr.Zero)
            {
                return handle;
            }
        }

        return IntPtr.Zero;
    }

    [DllImport("user32.dll", EntryPoint = "MessageBoxW", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern int MessageBoxW(IntPtr hWnd, string text, string caption, uint type);
}
