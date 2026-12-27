using System.Drawing;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

namespace ElPlus.WinForms.Tests;

/// <summary>WinForms 单测基础：所有控件 / 窗体测试跑在同一个常驻 STA 线程与消息循环上。</summary>
internal static class WinFormsTestHost
{
    private static readonly Lazy<Control> Invoker = new(StartSta, LazyThreadSafetyMode.ExecutionAndPublication);

    private static Control StartSta()
    {
        var ready = new ManualResetEventSlim();
        Control? invoker = null;
        Exception? error = null;
        var thread = new Thread(() =>
        {
            try
            {
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                invoker = new Control();
                _ = invoker.Handle;
                SynchronizationContext.SetSynchronizationContext(new WindowsFormsSynchronizationContext());
                ready.Set();
                Application.Run(new ApplicationContext());
            }
            catch (Exception ex)
            {
                error = ex;
                ready.Set();
            }
        })
        {
            IsBackground = true,
            Name = "ElPlus.WinForms.Tests.STA",
        };
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        ready.Wait();
        if (error is not null)
        {
            throw new InvalidOperationException("无法启动 WinForms 测试 STA 线程。", error);
        }

        return invoker!;
    }

    public static void Run(Action action)
    {
        Exception? error = null;
        Invoker.Value.Invoke(() =>
        {
            try
            {
                action();
            }
            catch (Exception ex)
            {
                error = ex;
            }
        });
        if (error is not null)
        {
            throw new InvalidOperationException(error.Message, error);
        }
    }

    public static T Run<T>(Func<T> func)
    {
        object? result = null;
        Exception? error = null;
        Invoker.Value.Invoke(() =>
        {
            try
            {
                result = func();
            }
            catch (Exception ex)
            {
                error = ex;
            }
        });
        if (error is not null)
        {
            throw new InvalidOperationException(error.Message, error);
        }

        return (T)result!;
    }

    public static void DoEvents() => Application.DoEvents();

    private const uint WmKeyDown = 0x0100;
    private const uint WmKeyUp = 0x0101;

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool PostMessageW(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam);

    /// <summary>向控件窗口过程投递真实 WM_KEYDOWN / WM_KEYUP 消息，走 WinForms 的按键处理管线（非反射调用 OnKeyDown）。</summary>
    public static void SendKey(Control control, Keys key)
    {
        if (!control.IsHandleCreated)
        {
            _ = control.Handle;
        }

        _ = PostMessageW(control.Handle, WmKeyDown, (IntPtr)(int)key, IntPtr.Zero);
        DoEvents();
        _ = PostMessageW(control.Handle, WmKeyUp, (IntPtr)(int)key, IntPtr.Zero);
        DoEvents();
    }

    public static Form ShowOffscreen(Control content, int width = 420, int height = 260)
    {
        var form = new Form
        {
            Width = width,
            Height = height,
            StartPosition = FormStartPosition.Manual,
            Location = new Point(-3000, -3000),
            FormBorderStyle = FormBorderStyle.None,
            ShowInTaskbar = false,
            TopLevel = true,
        };
        form.Controls.Add(content);
        form.Show();
        DoEvents();
        return form;
    }
}
