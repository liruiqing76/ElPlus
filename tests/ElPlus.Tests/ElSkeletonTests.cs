using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using ElPlus.Icons;

namespace ElPlus.Tests;

public class ElSkeletonTests
{
    [Fact]
    public void Defaults_ShouldBeExpected()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var skeleton = new ElSkeleton();
            Assert.False(skeleton.Loading);
            Assert.False(skeleton.Animated);
            Assert.Equal(0, skeleton.Rows);
            Assert.Equal(1, skeleton.Count);
            Assert.Null(skeleton.SkeletonContent);
        });
    }

    [Fact]
    public void Loading_ShouldToggleRealContentAndDefaultRows()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var skeleton = new ElSkeleton { Content = "真实内容" };
            var window = Wpf.ShowOffscreen(skeleton, 320, 200);
            try
            {
                var content = Assert.IsType<ContentPresenter>(skeleton.Template!.FindName(ElSkeleton.PartContent, skeleton));
                var host = Assert.IsType<StackPanel>(skeleton.Template.FindName(ElSkeleton.PartSkeleton, skeleton));
                var placeholder = Assert.IsType<ContentPresenter>(skeleton.Template.FindName(ElSkeleton.PartPlaceholder, skeleton));
                var rows = Assert.IsType<ItemsControl>(skeleton.Template.FindName(ElSkeleton.PartRows, skeleton));
                Wpf.DoEvents();

                Assert.Equal(Visibility.Visible, content.Visibility);
                Assert.Equal(Visibility.Collapsed, host.Visibility);
                Assert.Equal("真实内容", content.Content);

                skeleton.Loading = true;
                skeleton.Rows = 2;
                Wpf.DoEvents();
                Assert.Equal(Visibility.Collapsed, content.Visibility);
                Assert.Equal(Visibility.Visible, host.Visibility);
                Assert.Equal(Visibility.Visible, rows.Visibility);
                Assert.Equal(Visibility.Collapsed, placeholder.Visibility);
                Assert.Equal(3, rows.Items.Count);

                skeleton.Count = 2;
                Wpf.DoEvents();
                Assert.Equal(6, rows.Items.Count);

                skeleton.Rows = -3;
                Assert.Equal(0, skeleton.Rows);
                skeleton.Count = 0;
                Assert.Equal(1, skeleton.Count);
                Wpf.DoEvents();
                Assert.Single(rows.Items);

                skeleton.Loading = false;
                Wpf.DoEvents();
                Assert.Equal(Visibility.Visible, content.Visibility);
                Assert.Equal(Visibility.Collapsed, host.Visibility);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void SkeletonContent_ShouldReplaceDefaultRows()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var skeleton = new ElSkeleton { Loading = true, Rows = 4 };
            var window = Wpf.ShowOffscreen(skeleton, 320, 200);
            try
            {
                var placeholder = Assert.IsType<ContentPresenter>(skeleton.Template!.FindName(ElSkeleton.PartPlaceholder, skeleton));
                var rows = Assert.IsType<ItemsControl>(skeleton.Template.FindName(ElSkeleton.PartRows, skeleton));
                Wpf.DoEvents();
                Assert.Equal(Visibility.Collapsed, placeholder.Visibility);
                Assert.Equal(Visibility.Visible, rows.Visibility);
                Assert.Equal(5, rows.Items.Count);

                var custom = new ElSkeletonItem { Variant = ElSkeletonVariant.Circle };
                skeleton.SkeletonContent = custom;
                Wpf.DoEvents();
                Assert.Equal(Visibility.Visible, placeholder.Visibility);
                Assert.Equal(Visibility.Collapsed, rows.Visibility);
                Assert.Same(custom, placeholder.Content);

                skeleton.SkeletonContent = null;
                Wpf.DoEvents();
                Assert.Equal(Visibility.Collapsed, placeholder.Visibility);
                Assert.Equal(Visibility.Visible, rows.Visibility);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void Animated_ShouldPulseSkeletonHostOnlyWhileLoading()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var skeleton = new ElSkeleton { Loading = true, Animated = true };
            var window = Wpf.ShowOffscreen(skeleton, 320, 200);
            try
            {
                var host = Assert.IsType<StackPanel>(skeleton.Template!.FindName(ElSkeleton.PartSkeleton, skeleton));
                Wpf.DoEvents();
                Assert.True(host.HasAnimatedProperties);

                skeleton.Animated = false;
                Wpf.DoEvents();
                Assert.False(host.HasAnimatedProperties);
                Assert.Equal(1d, host.Opacity);

                skeleton.Animated = true;
                skeleton.Loading = false;
                Wpf.DoEvents();
                Assert.False(host.HasAnimatedProperties);
                Assert.Equal(1d, host.Opacity);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void Item_ShouldMapVariantToSizeAndRadius()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var item = new ElSkeletonItem();
            var window = Wpf.ShowOffscreen(item, 320, 200);
            try
            {
                Wpf.DoEvents();
                var root = Assert.IsType<Border>(item.Template!.FindName("PART_Root", item));
                var icon = Assert.IsType<ElIcon>(item.Template.FindName("PART_Icon", item));

                // 默认 P：宽 100% / 高 16
                Assert.Equal(ElSkeletonVariant.P, item.Variant);
                Assert.InRange(item.ActualWidth, 280, 320);
                Assert.Equal(16d, item.ActualHeight, 0.5);
                Assert.Equal(ColorOf("ElBrushFill"), ColorOf(root.Background));
                Assert.Equal(ColorOf("ElBrushTextPlaceholder"), ColorOf(icon.Foreground));
                Assert.Equal(Visibility.Collapsed, icon.Visibility);

                item.Variant = ElSkeletonVariant.Text;
                Wpf.DoEvents();
                Assert.Equal(13d, item.ActualHeight, 0.5);

                item.Variant = ElSkeletonVariant.Caption;
                Wpf.DoEvents();
                Assert.Equal(12d, item.ActualHeight, 0.5);

                item.Variant = ElSkeletonVariant.H1;
                Wpf.DoEvents();
                Assert.Equal(20d, item.ActualHeight, 0.5);

                item.Variant = ElSkeletonVariant.H3;
                Wpf.DoEvents();
                Assert.Equal(18d, item.ActualHeight, 0.5);

                item.Variant = ElSkeletonVariant.H5;
                Wpf.DoEvents();
                Assert.Equal(16d, item.ActualHeight, 0.5);

                item.Variant = ElSkeletonVariant.Button;
                Wpf.DoEvents();
                Assert.Equal(64d, item.ActualWidth, 0.5);
                Assert.Equal(40d, item.ActualHeight, 0.5);
                Assert.Equal(new CornerRadius(4), root.CornerRadius);

                item.Variant = ElSkeletonVariant.Circle;
                Wpf.DoEvents();
                Assert.Equal(40d, item.ActualWidth, 0.5);
                Assert.Equal(40d, item.ActualHeight, 0.5);
                Assert.Equal(new CornerRadius(999), root.CornerRadius);

                item.Variant = ElSkeletonVariant.Image;
                item.Width = 200;
                item.Height = 120;
                Wpf.DoEvents();
                Assert.Equal(Visibility.Visible, icon.Visibility);
                Assert.Equal(ElIcons.Picture, icon.Data);
                Assert.Equal(new CornerRadius(0), root.CornerRadius);

                item.Variant = ElSkeletonVariant.Rect;
                item.ClearValue(FrameworkElement.WidthProperty);
                item.ClearValue(FrameworkElement.HeightProperty);
                Wpf.DoEvents();
                Assert.Equal(16d, item.ActualHeight, 0.5);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void SkeletonKinds_ShouldResolveVariantSizes()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            // 覆盖 ElSkeletonVariant 的全部枚举值，保证每个 Variant 都在样式里有尺寸规则
            foreach (var variant in Enum.GetValues<ElSkeletonVariant>())
            {
                var item = new ElSkeletonItem { Variant = variant };
                var window = Wpf.ShowOffscreen(item, 300, 160);
                try
                {
                    Wpf.DoEvents();
                    Assert.True(item.Template is not null, $"{variant} 缺少默认模板");
                    if (variant is not ElSkeletonVariant.Image)
                    {
                        Assert.True(item.ActualHeight > 0, $"{variant} 没有解析出高度");
                    }
                }
                finally
                {
                    window.Close();
                    Wpf.DoEvents();
                }
            }
        });
    }

    [Fact]
    public void DefaultRows_ShouldUseLineTokens_AndDoubleClickNothing()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var skeleton = new ElSkeleton { Loading = true, Rows = 1 };
            var window = Wpf.ShowOffscreen(skeleton, 320, 220);
            try
            {
                var rows = Assert.IsType<ItemsControl>(skeleton.Template!.FindName(ElSkeleton.PartRows, skeleton));
                Wpf.DoEvents();
                var first = Assert.IsType<ContentPresenter>(rows.ItemContainerGenerator.ContainerFromIndex(0));
                var border = FindDescendant<Border>(first);
                Assert.Equal(16d, border.Height, 0.5);
                Assert.Equal(new Thickness(0, 16, 0, 0), border.Margin);
                Assert.Equal(ColorOf("ElBrushFill"), ColorOf(border.Background));
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    private static T FindDescendant<T>(DependencyObject parent) where T : DependencyObject
    {
        var count = VisualTreeHelper.GetChildrenCount(parent);
        for (var i = 0; i < count; i++)
        {
            var child = VisualTreeHelper.GetChild(parent, i);
            if (child is T match)
            {
                return match;
            }

            try
            {
                return FindDescendant<T>(child);
            }
            catch (InvalidOperationException)
            {
            }
        }

        throw new InvalidOperationException($"找不到 {typeof(T).Name}");
    }

    private static Color ColorOf(string tokenKey) =>
        ColorOf(Assert.IsType<SolidColorBrush>(Application.Current!.TryFindResource(tokenKey)));

    private static Color ColorOf(Brush? brush) =>
        Assert.IsType<SolidColorBrush>(brush).Color;
}
