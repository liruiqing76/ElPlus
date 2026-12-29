using System.Windows;
using System.Windows.Controls;

namespace ElPlus;

/// <summary>工具栏：横向/纵向排列常用命令按钮与分隔区域。</summary>
public class ElToolBar : ItemsControl
{
    static ElToolBar()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(ElToolBar), new FrameworkPropertyMetadata(typeof(ElToolBar)));
    }

    /// <summary>排列方向，默认 Horizontal。</summary>
    public static readonly DependencyProperty OrientationProperty = DependencyProperty.Register(
        nameof(Orientation), typeof(Orientation), typeof(ElToolBar), new FrameworkPropertyMetadata(Orientation.Horizontal));

    /// <summary>项间距（DIP），默认 8。</summary>
    public static readonly DependencyProperty SpacingProperty = DependencyProperty.Register(
        nameof(Spacing), typeof(double), typeof(ElToolBar), new FrameworkPropertyMetadata(8d));

    /// <summary>排列方向。</summary>
    public Orientation Orientation { get => (Orientation)GetValue(OrientationProperty); set => SetValue(OrientationProperty, value); }
    /// <summary>项间距（DIP）。</summary>
    public double Spacing { get => (double)GetValue(SpacingProperty); set => SetValue(SpacingProperty, value); }
}
