using System.ComponentModel;
using System.Runtime.InteropServices;

namespace ElPlus.WinForms;

/// <summary>
/// TextBox 占位文本辅助：双目标统一入口。net9 走原生 PlaceholderText 属性；
/// net48（.NET Framework 无该属性）走 Win32 <c>EM_SETCUEBANNER</c>（单行模式下的原生占位提示）。
/// </summary>
internal static class ElTextBoxHelper
{
#if NETFRAMEWORK
    private const int EM_SETCUEBANNER = 0x1501;

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern bool SendMessageW(IntPtr hWnd, int msg, IntPtr wParam, string lParam);
#endif

    /// <summary>设置占位提示文本。仅单行 TextBox 生效（cue banner 机制限制），多行时静默忽略。</summary>
    public static void SetPlaceholder(TextBox textBox, string? text)
    {
#if NETFRAMEWORK
        if (textBox is null || textBox.Multiline || !textBox.IsHandleCreated)
        {
            return;
        }

        SendMessageW(textBox.Handle, EM_SETCUEBANNER, (IntPtr)1, text ?? string.Empty);
#else
        textBox.PlaceholderText = text ?? string.Empty;
#endif
    }
}
