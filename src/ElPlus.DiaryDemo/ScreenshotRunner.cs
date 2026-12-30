using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace ElPlus.DiaryDemo;

/// <summary>
/// 离屏截图验证：按固定步骤切换日记、主题与编辑模式并保存 PNG。
/// 用法：<c>ElPlus.DiaryDemo.exe --screenshot &lt;输出目录&gt;</c>。
/// </summary>
internal static class ScreenshotRunner
{
    public static async Task CaptureAllAsync(MainWindow window, string directory)
    {
        Directory.CreateDirectory(directory);
        await Task.Delay(700);
        await WaitForStableWindowSizeAsync(window);

        var steps = new (string File, Action Action)[]
        {
            ("01-main-light.png", () => { }),
            ("02-main-dark.png", () => ElTheme.SetMode(ElThemeMode.Dark)),
            ("03-markdown-light.png", () =>
            {
                ElTheme.SetMode(ElThemeMode.Light);
                window.SelectNoteForScreenshot("markdown-sample");
                window.SetMarkdownModeForScreenshot(ElMarkdownMode.Split);
            }),
            ("04-markdown-dark.png", () => ElTheme.SetMode(ElThemeMode.Dark)),
            ("05-recycle-light.png", () =>
            {
                ElTheme.SetMode(ElThemeMode.Light);
                window.SetMarkdownModeForScreenshot(ElMarkdownMode.Split);
                window.SelectNoteForScreenshot("trash-note");
            }),
            ("06-search-light.png", () =>
            {
                window.SelectNoteForScreenshot("welcome");
                window.SetSearchForScreenshot("周会");
            }),
            ("07-tag-filter-light.png", () =>
            {
                window.SetSearchForScreenshot(string.Empty);
                var tag = window.ViewModel.TagFilters.FirstOrDefault(t => t.Tag == "工作笔记");
                if (tag is not null)
                {
                    window.ViewModel.SelectedTagFilter = tag;
                }
            }),
        };

        foreach (var step in steps)
        {
            step.Action();
            await Task.Delay(350);
            window.UpdateLayout();
            await Task.Delay(150);
            Capture(window, Path.Combine(directory, step.File));
        }

        ElTheme.SetMode(ElThemeMode.Light);
    }

    private static async Task WaitForStableWindowSizeAsync(Window window, int timeoutMs = 4000)
    {
        for (var waited = 0; waited < timeoutMs; waited += 100)
        {
            if (window.ActualWidth >= window.Width - 2 && window.ActualHeight >= window.Height - 2)
            {
                return;
            }

            await Task.Delay(100);
        }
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
        var width = (int)Math.Ceiling(visualRoot.ActualWidth * dpi.DpiScaleX);
        var height = (int)Math.Ceiling(visualRoot.ActualHeight * dpi.DpiScaleY);
        if (width <= 0 || height <= 0)
        {
            throw new InvalidOperationException($"窗口尺寸无效：{visualRoot.ActualWidth}x{visualRoot.ActualHeight}");
        }

        var bitmap = new RenderTargetBitmap(width, height, 96 * dpi.DpiScaleX, 96 * dpi.DpiScaleY, PixelFormats.Pbgra32);
        bitmap.Render(visualRoot);

        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(bitmap));
        using var stream = File.Create(file);
        encoder.Save(stream);
        Console.WriteLine($"captured {Path.GetFileName(file)} ({width}x{height})");
    }
}
