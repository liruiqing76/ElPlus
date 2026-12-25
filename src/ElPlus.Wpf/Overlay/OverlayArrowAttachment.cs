using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;

namespace ElPlus;

/// <summary>
/// 浮层表面箭头的布局控制器：在模板约定的 <c>PART_Surface</c>（Border）与 <c>PART_Arrow</c>（Path）之间
/// 按实际方位调整箭头位置、旋转角度与交叉轴偏移，并给表面让出箭头厚度。
/// 只改布局属性，不涉及颜色（颜色由模板令牌控制）。
/// </summary>
internal static class OverlayArrowAttachment
{
    /// <summary>浮层表面根边框部件名（由各 <c>*Surface</c> 样式模板约定）。</summary>
    internal const string PartSurface = "PART_Surface";

    /// <summary>箭头图形部件名（由带箭头的浮层 <c>*Surface</c> 样式模板约定）。</summary>
    internal const string PartArrow = "PART_Arrow";

    public static void Apply(Control surface, bool showArrow, OverlayPlacement placement, double offset)
    {
        if (surface.Template is not { } template)
        {
            return;
        }

        if (template.FindName(PartSurface, surface) is not Border border
            || template.FindName(PartArrow, surface) is not Path arrow)
        {
            return;
        }

        if (!showArrow || placement >= OverlayPlacement.ViewportCenter)
        {
            arrow.Visibility = Visibility.Collapsed;
            border.Margin = default;
            return;
        }

        arrow.Visibility = Visibility.Visible;
        var size = arrow.Width;
        if (double.IsNaN(size) || size <= 0)
        {
            size = 8;
        }

        var rotate = new RotateTransform();
        var translate = new TranslateTransform();
        arrow.RenderTransform = new TransformGroup { Children = { rotate, translate } };

        switch (placement)
        {
            case OverlayPlacement.TopStart:
            case OverlayPlacement.Top:
            case OverlayPlacement.TopEnd:
                // 浮层在目标上方：箭头贴在浮层底边、指向下方
                arrow.HorizontalAlignment = HorizontalAlignment.Center;
                arrow.VerticalAlignment = VerticalAlignment.Bottom;
                rotate.Angle = 180;
                translate.X = offset;
                border.Margin = new Thickness(0, 0, 0, size);
                break;

            case OverlayPlacement.LeftStart:
            case OverlayPlacement.Left:
            case OverlayPlacement.LeftEnd:
                // 浮层在目标左侧：箭头贴在浮层右边、指向右方
                arrow.HorizontalAlignment = HorizontalAlignment.Right;
                arrow.VerticalAlignment = VerticalAlignment.Center;
                rotate.Angle = 90;
                translate.Y = offset;
                border.Margin = new Thickness(0, 0, size, 0);
                break;

            case OverlayPlacement.RightStart:
            case OverlayPlacement.Right:
            case OverlayPlacement.RightEnd:
                // 浮层在目标右侧：箭头贴在浮层左边、指向左方
                arrow.HorizontalAlignment = HorizontalAlignment.Left;
                arrow.VerticalAlignment = VerticalAlignment.Center;
                rotate.Angle = 270;
                translate.Y = offset;
                border.Margin = new Thickness(size, 0, 0, 0);
                break;

            default:
                // 浮层在目标下方：箭头贴在浮层顶边、指向上方
                arrow.HorizontalAlignment = HorizontalAlignment.Center;
                arrow.VerticalAlignment = VerticalAlignment.Top;
                rotate.Angle = 0;
                translate.X = offset;
                border.Margin = new Thickness(0, size, 0, 0);
                break;
        }
    }
}
