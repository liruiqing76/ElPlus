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

    /// <inheritdoc />
    protected override void PrepareContainerForItemOverride(DependencyObject element, object item)
    {
        base.PrepareContainerForItemOverride(element, item);
        ApplyContainerSpacing(element);
    }

    /// <inheritdoc />
    protected override void ClearContainerForItemOverride(DependencyObject element, object item)
    {
        if (element is FrameworkElement element2)
        {
            element2.ClearValue(MarginProperty);
        }

        base.ClearContainerForItemOverride(element, item);
    }

    /// <inheritdoc />
    protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e)
    {
        base.OnPropertyChanged(e);
        if (e.Property == SpacingProperty || e.Property == OrientationProperty)
        {
            UpdateContainerSpacing();
        }
    }

    private void UpdateContainerSpacing()
    {
        if (ItemContainerGenerator is null)
        {
            return;
        }

        for (var i = 0; i < Items.Count; i++)
        {
            if (ItemContainerGenerator.ContainerFromIndex(i) is DependencyObject container)
            {
                ApplyContainerSpacing(container);
            }
        }
    }

    private void ApplyContainerSpacing(DependencyObject container)
    {
        if (container is not FrameworkElement element)
        {
            return;
        }

        var spacing = Math.Max(0d, Spacing);
        var index = ItemContainerGenerator?.IndexFromContainer(container) ?? -1;
        if (spacing <= 0d || index <= 0)
        {
            element.Margin = new Thickness(0);
            return;
        }

        element.Margin = Orientation == Orientation.Horizontal
            ? new Thickness(spacing, 0, 0, 0)
            : new Thickness(0, spacing, 0, 0);
    }
}
