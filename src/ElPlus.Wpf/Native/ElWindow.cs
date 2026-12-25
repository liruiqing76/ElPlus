using System.Windows;
using System.Windows.Controls;

namespace ElPlus;

/// <summary>
/// WPF 独立顶层窗口。与 Element Plus 对齐层的浮层（<see cref="OverlayManager"/>）分开：
/// 需要真正独立 HWND、任务栏条目、原生窗口生命周期时使用本类或其服务 <see cref="ElWindowService"/>。
/// <para>
/// 默认外观由 <c>Themes/Controls/ElWindow.xaml</c> 的隐式样式提供，全部走主题令牌（背景、前景、字体与字号）；
/// 用户显式设置的同名属性优先。
/// </para>
/// </summary>
public class ElWindow : Window
{
    /// <summary>创建独立窗口并应用 ElPlus 默认令牌外观。</summary>
    public ElWindow()
    {
        if (TryFindResource(typeof(ElWindow)) is Style style)
        {
            Style = style;
        }
        else
        {
            SetResourceReference(BackgroundProperty, "ElBrushBgPage");
            SetResourceReference(ForegroundProperty, "ElBrushTextRegular");
            SetResourceReference(FontFamilyProperty, "ElFontFamily");
            SetResourceReference(FontSizeProperty, "ElFontSizeBase");
            UseLayoutRounding = true;
            SnapsToDevicePixels = true;
        }
    }
}
