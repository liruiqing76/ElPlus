using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace ElPlus.WeChatDemo;

/// <summary>
/// 微信示例截图：把窗口模板根（含自定义标题栏与页面内容）渲染为 PNG。
/// 用法：ElPlus.WeChatDemo.exe --screenshot &lt;输出目录&gt;
/// </summary>
internal static class ScreenshotRunner
{
    public static async Task CaptureAllAsync(MainWindow window, string directory)
    {
        Directory.CreateDirectory(directory);
        await Task.Delay(700);
        for (var waited = 0; waited < 100; waited += 100)
        {
            if (window.ActualWidth >= window.Width - 1 && window.ActualHeight >= window.Height - 1)
            {
                break;
            }

            await Task.Delay(100);
        }

        await Task.Delay(300);
        Capture(window, Path.Combine(directory, "wechat-light.png"));
    }

    private static void Capture(Window window, string file)
    {
        var content = (Visual)window.Content;
        Visual top = content;
        while (VisualTreeHelper.GetParent(top) is Visual parent && !ReferenceEquals(parent, window))
        {
            top = parent;
        }

        var visualRoot = (FrameworkElement)top;
        window.UpdateLayout();
        var dpi = VisualTreeHelper.GetDpi(visualRoot);
        var width = Math.Max(1, (int)Math.Ceiling(visualRoot.ActualWidth * dpi.DpiScaleX));
        var height = Math.Max(1, (int)Math.Ceiling(visualRoot.ActualHeight * dpi.DpiScaleY));

        var bitmap = new RenderTargetBitmap(width, height, dpi.PixelsPerInchX, dpi.PixelsPerInchY, PixelFormats.Pbgra32);
        bitmap.Render(visualRoot);

        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(bitmap));
        using var stream = File.Create(file);
        encoder.Save(stream);
    }
}
