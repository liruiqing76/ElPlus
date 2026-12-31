using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace ElPlus.WinForms.Demo;

internal static class ScreenshotRunner
{
    private const uint PwRenderFullContent = 0x00000002;

    [DllImport("user32.dll")]
    private static extern bool PrintWindow(IntPtr hwnd, IntPtr hdcBlt, uint nFlags);

    public static void CaptureAll(string outputDirectory)
    {
        Directory.CreateDirectory(outputDirectory);
        var steps = new (string FileName, string Page, string Theme)[]
        {
            ("wf-01-overview-light.png", "overview", "Light"),
            ("wf-02-overview-dark.png", "overview", "Dark"),
            ("wf-03-controls-light.png", "controls", "Light"),
            ("wf-04-controls-dark.png", "controls", "Dark"),
            ("wf-05-display-light.png", "display", "Light"),
            ("wf-06-display-dark.png", "display", "Dark"),
            ("wf-07-form-light.png", "form", "Light"),
            ("wf-08-form-dark.png", "form", "Dark"),
            ("wf-09-overlay-light.png", "overlay", "Light"),
            ("wf-10-overlay-dark.png", "overlay", "Dark"),
            ("wf-11-data-light.png", "data", "Light"),
            ("wf-12-data-dark.png", "data", "Dark"),
            ("wf-13-advanced-light.png", "advanced", "Light"),
            ("wf-14-advanced-dark.png", "advanced", "Dark"),
            ("wf-15-navigation-light.png", "navigation", "Light"),
            ("wf-16-navigation-dark.png", "navigation", "Dark"),
            ("wf-17-phase7-light.png", "phase7", "Light"),
            ("wf-18-phase7-dark.png", "phase7", "Dark"),
            ("wf-19-phase8-light.png", "phase8", "Light"),
            ("wf-20-phase8-dark.png", "phase8", "Dark"),
            ("wf-21-phase9-light.png", "phase9", "Light"),
            ("wf-22-phase9-dark.png", "phase9", "Dark"),
            ("wf-23-chart-light.png", "chart", "Light"),
            ("wf-24-chart-dark.png", "chart", "Dark"),
            ("wf-25-docs-light.png", "docs", "Light"),
            ("wf-26-docs-dark.png", "docs", "Dark"),
            ("wf-27-ai-light.png", "ai", "Light"),
            ("wf-28-ai-dark.png", "ai", "Dark"),
            ("wf-29-ai-m2-light.png", "ai2", "Light"),
            ("wf-30-ai-m2-dark.png", "ai2", "Dark"),
            ("wf-31-ai-m3-light.png", "ai3", "Light"),
            ("wf-32-ai-m3-dark.png", "ai3", "Dark"),
            ("wf-33-ai-m4-light.png", "ai4", "Light"),
            ("wf-34-ai-m4-dark.png", "ai4", "Dark"),
            ("wf-35-client-light.png", "client", "Light"),
            ("wf-36-client-dark.png", "client", "Dark"),
            ("wf-37-overview-midnight.png", "overview", "Midnight"),
            ("wf-38-form-midnight.png", "form", "Midnight"),
            ("wf-39-overview-material.png", "overview", "Material"),
            ("wf-40-overview-carbon.png", "overview", "Carbon"),
            ("wf-41-overview-nord.png", "overview", "Nord"),
            ("wf-42-overview-catppuccin.png", "overview", "Catppuccin"),
            ("wf-43-new-components-light.png", "new", "Light"),
            ("wf-44-new-components-dark.png", "new", "Dark"),
        };

        foreach (var (fileName, pageKey, themeName) in steps)
        {
            ElWinThemeManager.Apply(themeName);
            using var form = new MainForm { StartPosition = FormStartPosition.Manual, Location = new Point(40, 40) };
            form.NavigateTo(pageKey);
            form.Show();
            Application.DoEvents();
            form.PerformLayout();
            form.Refresh();
            Application.DoEvents();
            Thread.Sleep(80);

            using var bitmap = new Bitmap(form.Width, form.Height);
            using (var g = Graphics.FromImage(bitmap))
            {
                var hdc = g.GetHdc();
                var ok = PrintWindow(form.Handle, hdc, PwRenderFullContent);
                g.ReleaseHdc(hdc);
                if (!ok)
                {
                    form.DrawToBitmap(bitmap, new Rectangle(0, 0, bitmap.Width, bitmap.Height));
                }
            }

            bitmap.Save(Path.Combine(outputDirectory, fileName), ImageFormat.Png);
            form.Close();
            Application.DoEvents();
        }

        ElWinThemeManager.Reset();
    }
}
