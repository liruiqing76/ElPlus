using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace ElPlus.WinForms;

/// <summary>
/// TextBox 占位文本辅助：双目标统一入口。net9 走原生 PlaceholderText 属性；
/// net48（.NET Framework 无该属性）单行走 Win32 <c>EM_SETCUEBANNER</c>，
/// 多行（TextArea）因 cue banner 不支持，改用 <see cref="NativeWindow"/> 拦截
/// <c>WM_PAINT</c> 在控件自身绘制完成后补画灰色提示文字。
/// </summary>
internal static class ElTextBoxHelper
{
#if NETFRAMEWORK
    private const int EM_SETCUEBANNER = 0x1501;
    private const int WM_PAINT = 0x000F;
    private const int WM_NCDESTROY = 0x0082;
    private const int WM_PRINTCLIENT = 0x0318;

    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern IntPtr SendMessageW(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);

    // 键弱引用：控件释放后宿主子类化对象随之回收，不产生静态泄漏。
    private static readonly ConditionalWeakTable<TextBox, MultilinePlaceholder> MultilineHosts = new();

    // 已应用的占位文本：net48 无法可靠读回系统 cue banner（EM_GETCUEBANNER 在部分环境返回失败），
    // 这里记录最后一次设置值供 GetPlaceholder 返回（测试与诊断用），不参与绘制。
    private static readonly ConditionalWeakTable<TextBox, PlaceholderState> Applied = new();

    /// <summary>设置占位提示文本。单行走系统 cue banner；多行走 WM_PAINT 自绘兜底。</summary>
    public static void SetPlaceholder(TextBox textBox, string? text)
    {
        if (textBox is null)
        {
            return;
        }

        var value = text ?? string.Empty;
        Applied.GetOrCreateValue(textBox).Text = value;

        if (textBox.Multiline)
        {
            var host = MultilineHosts.GetOrCreateValue(textBox);
            host.Attach(textBox);
            host.Placeholder = value;
            if (textBox.IsHandleCreated)
            {
                textBox.Invalidate();
            }

            return;
        }

        if (!textBox.IsHandleCreated)
        {
            return;
        }

        // 显式以 UTF-16 非托管内存传入字符串，避免依赖 P/Invoke 对 string lParam 的隐式编组。
        var pointer = Marshal.StringToHGlobalUni(value);
        try
        {
            SendMessageW(textBox.Handle, EM_SETCUEBANNER, (IntPtr)1, pointer);
        }
        finally
        {
            Marshal.FreeHGlobal(pointer);
        }
    }

    /// <summary>读取最近一次应用到该输入框的占位提示文本。</summary>
    public static string GetPlaceholder(TextBox textBox)
        => textBox is not null && Applied.TryGetValue(textBox, out var state) ? state.Text : string.Empty;

    /// <summary>占位文本记录（弱引用，随 TextBox 回收）。</summary>
    private sealed class PlaceholderState
    {
        public string Text { get; set; } = string.Empty;
    }

    /// <summary>多行占位宿主：先让 TextBox 正常绘制，再在空文本时叠加提示文字。</summary>
    private sealed class MultilinePlaceholder : NativeWindow
    {
        private TextBox? _owner;

        public string Placeholder { get; set; } = string.Empty;

        public void Attach(TextBox textBox)
        {
            if (ReferenceEquals(_owner, textBox) && Handle != IntPtr.Zero)
            {
                return;
            }

            _owner = textBox;
            if (textBox.IsHandleCreated)
            {
                AssignHandle(textBox.Handle);
            }
            else
            {
                textBox.HandleCreated += OnHandleCreated;
            }
        }

        private void OnHandleCreated(object? sender, EventArgs e)
        {
            if (_owner is { IsHandleCreated: true } box)
            {
                box.HandleCreated -= OnHandleCreated;
                if (Handle == IntPtr.Zero)
                {
                    AssignHandle(box.Handle);
                }
            }
        }

        protected override void WndProc(ref Message m)
        {
            base.WndProc(ref m);

            if (m.Msg == WM_NCDESTROY)
            {
                ReleaseHandle();
                return;
            }

            if (m.Msg == WM_PRINTCLIENT)
            {
                // DrawToBitmap / 打印预览走 WM_PRINTCLIENT，不经过 WM_PAINT，需同样补画。
                using var dc = Graphics.FromHdc(m.WParam);
                DrawPlaceholder(dc);
                return;
            }

            if (m.Msg != WM_PAINT)
            {
                return;
            }

            if (Placeholder.Length == 0 || _owner is not { TextLength: 0 } box || !box.IsHandleCreated)
            {
                return;
            }

            using var g = box.CreateGraphics();
            DrawPlaceholder(g);
        }

        private void DrawPlaceholder(Graphics g)
        {
            var box = _owner;
            if (box is null || Placeholder.Length == 0 || box.TextLength != 0 || !box.IsHandleCreated)
            {
                return;
            }

            var area = new Rectangle(2, 1, box.ClientSize.Width - 4, box.ClientSize.Height - 2);
            var placeholderColor = ElWinThemeManager.ResolveFor(box).Color("TextPlaceholder");
            TextRenderer.DrawText(
                g,
                Placeholder,
                box.Font,
                area,
                placeholderColor,
                TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix);
        }
    }
#else
    /// <summary>设置占位提示文本（走 .NET 9 原生 PlaceholderText）。</summary>
    public static void SetPlaceholder(TextBox textBox, string? text)
    {
        textBox.PlaceholderText = text ?? string.Empty;
    }

    /// <summary>读取当前生效的占位提示文本（走 .NET 9 原生 PlaceholderText）。</summary>
    public static string GetPlaceholder(TextBox textBox) => textBox.PlaceholderText ?? string.Empty;
#endif
}
