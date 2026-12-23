using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;

namespace ElPlus;

/// <summary>
/// 虚拟化下拉面板助手：统一创建基于 <see cref="VirtualizingStackPanel"/> 的下拉表面与列表，
/// 供 Cascader / TreeSelect / AutoComplete / TimeSelect 等复用（样式取自 ElSelect 样式字典）。
/// </summary>
internal static class ElDropDown
{
    /// <summary>创建下拉表面（应用 ElSelectDropdownSurface 样式）。</summary>
    public static Border CreateSurface(FrameworkElement owner, string styleKey = "ElSelectDropdownSurface")
    {
        var border = new Border();
        if (owner.TryFindResource(styleKey) is Style style)
        {
            border.Style = style;
        }

        return border;
    }

    /// <summary>创建虚拟化列表（应用 ElSelectPanel 样式，支持虚拟化与回收）。</summary>
    public static ListBox CreateListBox(FrameworkElement owner, string panelStyleKey = "ElSelectPanel")
    {
        var listBox = new ListBox();
        if (owner.TryFindResource(panelStyleKey) is Style style)
        {
            listBox.Style = style;
        }
        else
        {
            listBox.SetValue(VirtualizingPanel.IsVirtualizingProperty, true);
            listBox.SetValue(VirtualizingPanel.VirtualizationModeProperty, VirtualizationMode.Recycling);
            listBox.SetValue(ScrollViewer.CanContentScrollProperty, true);
        }

        return listBox;
    }

    /// <summary>以「与目标同宽 + 上下翻转」的默认配置显示下拉浮层。</summary>
    public static OverlayHandle Show(FrameworkElement target, FrameworkElement content, double offset, bool matchTargetWidth = true)
    {
        var options = new OverlayOptions
        {
            Placement = OverlayPlacement.BottomStart,
            Offset = offset,
            Flip = true,
            DismissOnClickOutside = true,
            DismissOnEscape = true,
            MatchTargetWidth = matchTargetWidth,
        };
        return OverlayManager.Show(target, content, options);
    }

    /// <summary>读取令牌数值（找不到时使用回退值）。</summary>
    public static double ReadDouble(FrameworkElement owner, string key, double fallback) =>
        owner.TryFindResource(key) is double value ? value : fallback;
}
