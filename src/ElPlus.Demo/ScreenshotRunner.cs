using System.IO;
using System.Windows;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using ElPlus;

namespace ElPlus.Demo;

/// <summary>
/// 离屏截图验证：对每个页面 / 主题 / 浮层状态，把 Window 模板里的 AdornerDecorator（同时包含页面内容与浮层 AdornerLayer）
/// 渲染成 PNG，便于回归对比视觉。用法：ElPlus.Demo.exe --screenshot &lt;输出目录&gt;
/// </summary>
internal static class ScreenshotRunner
{
    public static async Task CaptureAllAsync(MainWindow window, string directory)
    {
        Directory.CreateDirectory(directory);
        await Task.Delay(700);
        // CI 虚拟屏上窗口启动初期可能发生 DPI / 布局迁移（实测过渡值 1028×749 持续约 8 秒），等待收敛后再开拍
        await WaitForStableWindowSizeAsync(window, 15000);

        var steps = new (string File, string Page, string Theme, ElThemeMode Mode, Color? Primary, Action<MainWindow>? Action)[]
        {
            ("01-overview-light.png", "overview", "Light", ElThemeMode.Light, null, null),
            ("02-overview-dark.png", "overview", "Light", ElThemeMode.Dark, null, null),
            ("03-theme-light.png", "theme", "Light", ElThemeMode.Light, null, null),
            ("04-theme-purple.png", "theme", "Light", ElThemeMode.Light, ElPalette.FromHex("#722ED1"), null),
            ("05-overlay-top-start.png", "overlay", "Light", ElThemeMode.Light, null, w => w.OverlayPage?.ShowPlacementDemo("top-start")),
            ("06-overlay-left-flip.png", "overlay", "Light", ElThemeMode.Light, null, w => w.OverlayPage?.ShowPlacementDemo("left-start")),
            ("07-overlay-modal.png", "overlay", "Light", ElThemeMode.Light, null, w => w.OverlayPage?.OpenModal()),
            ("08-icons-light.png", "icons", "Light", ElThemeMode.Light, null, null),
            ("09-icons-dark.png", "icons", "Light", ElThemeMode.Dark, null, null),
            ("10-theme-compact.png", "theme", "Compact", ElThemeMode.Light, null, null),
            ("11-theme-rounded.png", "theme", "Rounded", ElThemeMode.Light, null, null),
            ("12-theme-high-contrast.png", "theme", "HighContrast", ElThemeMode.Light, null, null),
            ("13-theme-high-contrast-dark.png", "theme", "HighContrast", ElThemeMode.Dark, null, null),
            ("14-components-light.png", "components", "Light", ElThemeMode.Light, null, null),
            ("15-components-dark.png", "components", "Light", ElThemeMode.Dark, null, null),
            ("16-components-compact.png", "components", "Compact", ElThemeMode.Light, null, null),
            ("17-tag-light.png", "tag", "Light", ElThemeMode.Light, null, null),
            ("18-tag-dark.png", "tag", "Light", ElThemeMode.Dark, null, null),
            ("19-tag-compact.png", "tag", "Compact", ElThemeMode.Light, null, null),
            ("20-link-light.png", "link", "Light", ElThemeMode.Light, null, null),
            ("21-link-dark.png", "link", "Light", ElThemeMode.Dark, null, null),
            ("22-link-compact.png", "link", "Compact", ElThemeMode.Light, null, null),
            ("23-typography-light.png", "typography", "Light", ElThemeMode.Light, null, null),
            ("24-typography-dark.png", "typography", "Light", ElThemeMode.Dark, null, null),
            ("25-typography-compact.png", "typography", "Compact", ElThemeMode.Light, null, null),
            ("26-layout-light.png", "layout", "Light", ElThemeMode.Light, null, null),
            ("27-layout-dark.png", "layout", "Light", ElThemeMode.Dark, null, null),
            ("28-layout-compact.png", "layout", "Compact", ElThemeMode.Light, null, null),
            ("29-badge-avatar-light.png", "badge-avatar", "Light", ElThemeMode.Light, null, null),
            ("30-badge-avatar-dark.png", "badge-avatar", "Light", ElThemeMode.Dark, null, null),
            ("31-badge-avatar-compact.png", "badge-avatar", "Compact", ElThemeMode.Light, null, null),
            ("32-card-alert-light.png", "card-alert", "Light", ElThemeMode.Light, null, null),
            ("33-card-alert-dark.png", "card-alert", "Light", ElThemeMode.Dark, null, null),
            ("34-card-alert-compact.png", "card-alert", "Compact", ElThemeMode.Light, null, null),
            ("35-empty-result-light.png", "empty-result", "Light", ElThemeMode.Light, null, null),
            ("36-empty-result-dark.png", "empty-result", "Light", ElThemeMode.Dark, null, null),
            ("37-empty-result-compact.png", "empty-result", "Compact", ElThemeMode.Light, null, null),
            ("38-progress-light.png", "progress", "Light", ElThemeMode.Light, null, null),
            ("39-progress-dark.png", "progress", "Light", ElThemeMode.Dark, null, null),
            ("40-progress-compact.png", "progress", "Compact", ElThemeMode.Light, null, null),
            ("41-skeleton-light.png", "skeleton", "Light", ElThemeMode.Light, null, null),
            ("42-skeleton-dark.png", "skeleton", "Light", ElThemeMode.Dark, null, null),
            ("43-skeleton-compact.png", "skeleton", "Compact", ElThemeMode.Light, null, null),
            ("44-segmented-light.png", "segmented", "Light", ElThemeMode.Light, null, null),
            ("45-segmented-dark.png", "segmented", "Light", ElThemeMode.Dark, null, null),
            ("46-segmented-compact.png", "segmented", "Compact", ElThemeMode.Light, null, null),
            ("47-composite-light.png", "composite", "Light", ElThemeMode.Light, null, null),
            ("48-composite-dark.png", "composite", "Light", ElThemeMode.Dark, null, null),
            ("49-composite-compact.png", "composite", "Compact", ElThemeMode.Light, null, null),
            ("50-form-light.png", "form", "Light", ElThemeMode.Light, null, null),
            ("51-form-dark.png", "form", "Light", ElThemeMode.Dark, null, null),
            ("52-form-compact.png", "form", "Compact", ElThemeMode.Light, null, null),
            ("53-input-light.png", "input", "Light", ElThemeMode.Light, null, null),
            ("54-input-dark.png", "input", "Light", ElThemeMode.Dark, null, null),
            ("55-input-compact.png", "input", "Compact", ElThemeMode.Light, null, null),
            ("56-choice-light.png", "choice", "Light", ElThemeMode.Light, null, null),
            ("57-choice-dark.png", "choice", "Light", ElThemeMode.Dark, null, null),
            ("58-choice-compact.png", "choice", "Compact", ElThemeMode.Light, null, null),
            ("59-select-light.png", "select", "Light", ElThemeMode.Light, null, null),
            ("60-select-dark.png", "select", "Light", ElThemeMode.Dark, null, null),
            ("61-select-compact.png", "select", "Compact", ElThemeMode.Light, null, null),
            ("62-select-dropdown.png", "select", "Light", ElThemeMode.Light, null, w => w.SelectPage?.OpenDemoDropDown()),
            ("63-slider-rate-light.png", "slider-rate", "Light", ElThemeMode.Light, null, null),
            ("64-slider-rate-dark.png", "slider-rate", "Light", ElThemeMode.Dark, null, null),
            ("65-slider-rate-compact.png", "slider-rate", "Compact", ElThemeMode.Light, null, null),
            ("66-feedback-light.png", "feedback", "Light", ElThemeMode.Light, null, null),
            ("67-feedback-dark.png", "feedback", "Light", ElThemeMode.Dark, null, null),
            ("68-feedback-compact.png", "feedback", "Compact", ElThemeMode.Light, null, null),
            ("69-tooltip-open.png", "feedback", "Light", ElThemeMode.Light, null, w => w.FeedbackPage?.ShowTooltipDemo()),
            ("70-popover-open.png", "feedback", "Light", ElThemeMode.Light, null, w => w.FeedbackPage?.ShowPopoverDemo()),
            ("71-dropdown-open.png", "feedback", "Light", ElThemeMode.Light, null, w => w.FeedbackPage?.ShowDropdownDemo()),
            ("72-dialog-open.png", "feedback", "Light", ElThemeMode.Light, null, w => w.FeedbackPage?.OpenDialogDemo()),
            ("73-drawer-open.png", "feedback", "Light", ElThemeMode.Light, null, w => w.FeedbackPage?.OpenDrawerDemo()),
            ("74-messagebox-confirm.png", "feedback", "Light", ElThemeMode.Light, null, w => w.FeedbackPage?.ShowMessageBoxDemo()),
            ("75-message-success.png", "feedback", "Light", ElThemeMode.Light, null, w => w.FeedbackPage?.ShowMessageDemo()),
            ("76-notification-success.png", "feedback", "Light", ElThemeMode.Light, null, w => w.FeedbackPage?.ShowNotificationDemo()),
            ("77-loading-card.png", "feedback", "Light", ElThemeMode.Light, null, w => w.FeedbackPage?.ShowLoadingDemo()),
            ("78-dialog-dark.png", "feedback", "Light", ElThemeMode.Dark, null, w => w.FeedbackPage?.OpenDialogDemo()),
            ("79-messagebox-dark.png", "feedback", "Light", ElThemeMode.Dark, null, w => w.FeedbackPage?.ShowMessageBoxDemo()),
            ("80-datetime-light.png", "datetime", "Light", ElThemeMode.Light, null, null),
            ("81-datetime-dark.png", "datetime", "Light", ElThemeMode.Dark, null, null),
            ("82-datetime-compact.png", "datetime", "Compact", ElThemeMode.Light, null, null),
            ("83-datepicker-open.png", "datetime", "Light", ElThemeMode.Light, null, w => w.DateTimePage?.OpenDatePickerDemo()),
            ("84-daterange-open.png", "datetime", "Light", ElThemeMode.Light, null, w => w.DateTimePage?.OpenDateRangeDemo()),
            ("85-datetimerange-open.png", "datetime", "Light", ElThemeMode.Light, null, w => w.DateTimePage?.OpenDateTimeRangeDemo()),
            ("86-timepicker-open.png", "datetime", "Light", ElThemeMode.Light, null, w => w.DateTimePage?.OpenTimePickerDemo()),
            ("87-timeselect-open.png", "datetime", "Light", ElThemeMode.Light, null, w => w.DateTimePage?.OpenTimeSelectDemo()),
            ("88-advanced-light.png", "advanced", "Light", ElThemeMode.Light, null, null),
            ("89-advanced-dark.png", "advanced", "Light", ElThemeMode.Dark, null, null),
            ("90-advanced-compact.png", "advanced", "Compact", ElThemeMode.Light, null, null),
            ("91-cascader-open.png", "advanced", "Light", ElThemeMode.Light, null, w => w.AdvancedPage?.OpenCascaderDemo()),
            ("92-treeselect-open.png", "advanced", "Light", ElThemeMode.Light, null, w => w.AdvancedPage?.OpenTreeSelectDemo()),
            ("93-autocomplete-open.png", "advanced", "Light", ElThemeMode.Light, null, w => w.AdvancedPage?.OpenAutoCompleteDemo()),
            ("94-colorpicker-open.png", "advanced", "Light", ElThemeMode.Light, null, w => w.AdvancedPage?.OpenColorPickerDemo()),
            ("95-table-light.png", "table", "Light", ElThemeMode.Light, null, w => w.TablePage?.PrepareTableDemo()),
            ("96-table-dark.png", "table", "Light", ElThemeMode.Dark, null, w => w.TablePage?.PrepareTableDemo()),
            ("97-table-compact.png", "table", "Compact", ElThemeMode.Light, null, w => w.TablePage?.PrepareTableDemo()),
            ("98-tree-light.png", "tree", "Light", ElThemeMode.Light, null, w => w.TreePage?.PrepareTreeDemo()),
            ("99-tree-dark.png", "tree", "Light", ElThemeMode.Dark, null, w => w.TreePage?.PrepareTreeDemo()),
            ("100-navigation-light.png", "navigation", "Light", ElThemeMode.Light, null, w => w.NavigationPage?.PrepareNavigationDemo()),
            ("101-navigation-dark.png", "navigation", "Light", ElThemeMode.Dark, null, w => w.NavigationPage?.PrepareNavigationDemo()),
            ("102-navigation-compact.png", "navigation", "Compact", ElThemeMode.Light, null, w => w.NavigationPage?.PrepareNavigationDemo()),
            ("103-admin-light.png", "admin", "Light", ElThemeMode.Light, null, null),
            ("104-admin-dark.png", "admin", "Light", ElThemeMode.Dark, null, null),
            ("105-theme-ocean.png", "theme", "Ocean", ElThemeMode.Light, null, null),
            ("106-theme-violet.png", "theme", "Violet", ElThemeMode.Light, null, null),
            ("107-extras-light.png", "extras", "Light", ElThemeMode.Light, null, null),
            ("108-extras-dark.png", "extras", "Light", ElThemeMode.Dark, null, null),
            ("109-docs-light.png", "docs", "Light", ElThemeMode.Light, null, null),
            ("110-docs-dark.png", "docs", "Light", ElThemeMode.Dark, null, null),
            ("111-modern-light.png", "modern", "Light", ElThemeMode.Light, null, null),
            ("112-modern-dark.png", "modern", "Light", ElThemeMode.Dark, null, null),
            ("113-modern-editors-light.png", "modern", "Light", ElThemeMode.Light, null, w => w.ScrollModernToEnd()),
            ("114-modern-editors-dark.png", "modern", "Light", ElThemeMode.Dark, null, w => w.ScrollModernToEnd()),
            ("115-native-light.png", "native", "Light", ElThemeMode.Light, null, null),
            ("116-native-dark.png", "native", "Light", ElThemeMode.Dark, null, null),
            ("117-ai-light.png", "ai", "Light", ElThemeMode.Light, null, null),
            ("118-ai-dark.png", "ai", "Light", ElThemeMode.Dark, null, null),
            ("119-ai-m2-light.png", "ai-m2", "Light", ElThemeMode.Light, null, null),
            ("120-ai-m2-dark.png", "ai-m2", "Light", ElThemeMode.Dark, null, null),
            ("121-ai-m3-light.png", "ai-m3", "Light", ElThemeMode.Light, null, null),
            ("122-ai-m3-dark.png", "ai-m3", "Light", ElThemeMode.Dark, null, null),
            ("123-client-light.png", "client", "Light", ElThemeMode.Light, null, null),
            ("124-client-dark.png", "client", "Light", ElThemeMode.Dark, null, null),
            ("125-chart-light.png", "chart", "Light", ElThemeMode.Light, null, null),
            ("126-chart-dark.png", "chart", "Light", ElThemeMode.Dark, null, null),
            ("127-chart-industrial-light.png", "chart", "Light", ElThemeMode.Light, null, w => w.ScrollChartToIndustrial()),
            ("128-chart-industrial-dark.png", "chart", "Light", ElThemeMode.Dark, null, w => w.ScrollChartToIndustrial()),
            ("129-ai-m4-light.png", "ai-m4", "Light", ElThemeMode.Light, null, null),
            ("130-ai-m4-dark.png", "ai-m4", "Light", ElThemeMode.Dark, null, null),
            ("131-theme-fluent.png", "theme", "Fluent", ElThemeMode.Light, null, null),
            ("132-theme-midnight.png", "theme", "Midnight", ElThemeMode.Dark, null, null),
            ("133-theme-material.png", "theme", "Material", ElThemeMode.Light, null, null),
            ("134-theme-carbon.png", "theme", "Carbon", ElThemeMode.Light, null, null),
            ("135-theme-nord.png", "theme", "Nord", ElThemeMode.Dark, null, null),
            ("136-theme-catppuccin.png", "theme", "Catppuccin", ElThemeMode.Dark, null, null),
            ("137-new-components-light.png", "new", "Light", ElThemeMode.Light, null, null),
            ("138-new-components-dark.png", "new", "Light", ElThemeMode.Dark, null, null),
        };

        foreach (var step in steps)
        {
            // 每一步都从指定的主题包重新开始，避免上一步的主色 / 运行时覆盖串场
            ElTheme.ApplyTheme(step.Theme);
            if (step.Primary is { } primary)
            {
                ElTheme.SetPrimaryColor(primary);
            }

            window.SetTheme(step.Mode);
            window.Navigate(step.Page);
            window.FeedbackPage?.ResetDemos();
            window.DateTimePage?.ResetDemos();
            window.AdvancedPage?.ResetDemos();
            await Task.Delay(300);
            step.Action?.Invoke(window);
            await Task.Delay(450);
            await WaitForStableWindowSizeAsync(window);

            // 导航滚动位置固定到顶部：选中靠后的导航项时 WPF 可能自动 BringIntoView，
            // 曾出现同一步截图导航区整体上移约 1.99%（逼近 2% 阈值）的偶发漂移
            window.NavScroll.ScrollToTop();
            Capture(window, Path.Combine(directory, step.File));

            if (step.Page is "overlay" or "select" or "feedback" or "datetime" or "advanced")
            {
                OverlayManager.CloseAll(window);
                window.FeedbackPage?.ResetDemos();
                window.DateTimePage?.ResetDemos();
                window.AdvancedPage?.ResetDemos();
                await Task.Delay(80);
            }
        }

        ElTheme.ApplyTheme("Light");
        window.SetTheme(ElThemeMode.Light);
    }

    /// <summary>
    /// 等待窗口尺寸收敛到 XAML 声明的目标值：CI 虚拟屏上窗口启动 / DPI 迁移期间实际尺寸会长时间停留在过渡值
    /// （实测 1028×749，持续约 8 秒），直接截图会与基线尺寸不符；此处等待实际尺寸达到声明值（允许 1 逻辑像素误差）。
    /// </summary>
    private static async Task WaitForStableWindowSizeAsync(Window window, int timeoutMs = 3000)
    {
        var targetWidth = double.IsNaN(window.Width) ? 0 : window.Width - 1;
        var targetHeight = double.IsNaN(window.Height) ? 0 : window.Height - 1;
        for (var waited = 0; waited < timeoutMs; waited += 100)
        {
            if (window.ActualWidth >= targetWidth && window.ActualHeight >= targetHeight)
            {
                return;
            }

            await Task.Delay(100);
        }

        // 等待超时：窗口未能达到声明尺寸（可能被虚拟屏 work area 钳制），输出遥测便于 CI 定位
        if (window.ActualWidth < targetWidth || window.ActualHeight < targetHeight)
        {
            Console.WriteLine(
                $"WAIT_TIMEOUT window={window.ActualWidth:F1}x{window.ActualHeight:F1} declared={window.Width:F0}x{window.Height:F0} " +
                $"screen={SystemParameters.PrimaryScreenWidth:F0}x{SystemParameters.PrimaryScreenHeight:F0} work={SystemParameters.WorkArea.Width:F0}x{SystemParameters.WorkArea.Height:F0}");
        }
    }

    private static void Capture(Window window, string file)
    {
        var content = (Visual)window.Content;
        if (FindAncestor<AdornerDecorator>(content) is null)
        {
            throw new InvalidOperationException("找不到 AdornerDecorator，无法截图。");
        }

        // 从页面内容升到 Window 模板根（其 Border.Background 绘制窗口底色），这样页面留白与 AdornerLayer 都能进入画面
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
        var bitmap = new RenderTargetBitmap(width, height, 96 * dpi.DpiScaleX, 96 * dpi.DpiScaleY, PixelFormats.Pbgra32);
        bitmap.Render(visualRoot);

        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(bitmap));
        using var stream = File.Create(file);
        encoder.Save(stream);
        Console.WriteLine(
            $"captured {Path.GetFileName(file)} ({width}x{height}) | window {window.ActualWidth:F1}x{window.ActualHeight:F1} state={window.WindowState} " +
            $"dpi={dpi.DpiScaleX:F2}/{dpi.DpiScaleY:F2} screen={SystemParameters.PrimaryScreenWidth:F0}x{SystemParameters.PrimaryScreenHeight:F0} " +
            $"work={SystemParameters.WorkArea.Width:F0}x{SystemParameters.WorkArea.Height:F0}");
    }

    private static T? FindAncestor<T>(DependencyObject? node) where T : DependencyObject
    {
        while (node is not null)
        {
            if (node is T match)
            {
                return match;
            }

            node = VisualTreeHelper.GetParent(node);
        }

        return null;
    }
}
