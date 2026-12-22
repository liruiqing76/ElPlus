using System.Windows;
using System.Windows.Controls;

namespace ElPlus.Tests;

public class ElSpaceTests
{
    [Fact]
    public void Defaults_ShouldBeExpected()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var space = new ElSpace();
            Assert.Equal(ElSpaceDirection.Horizontal, space.Direction);
            Assert.Equal(ElSpaceAlignment.Center, space.Alignment);
            Assert.False(space.Wrap);
            Assert.Null(space.Size);
            Assert.Equal(ElSize.Default, ElSizeScope.GetEffectiveSize(space));
        });
    }

    [Fact]
    public void Horizontal_ShouldPlaceChildrenWithDefaultGap_AndCenterVertically()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var space = new ElSpace();
            var a = Child(20, 10);
            var b = Child(20, 10);
            var c = Child(20, 10);
            var hidden = Child(30, 10);
            hidden.Visibility = Visibility.Collapsed;
            space.Children.Add(a);
            space.Children.Add(hidden);
            space.Children.Add(b);
            space.Children.Add(c);

            var window = Wpf.ShowOffscreen(space, 300, 60);
            try
            {
                Wpf.DoEvents();
                Assert.Equal(0, X(a, space), 2);
                Assert.Equal(32, X(b, space), 2);
                Assert.Equal(64, X(c, space), 2);
                var expectedY = (space.ActualHeight - 10) / 2;
                Assert.Equal(expectedY, Y(a, space), 2);
                Assert.Equal(expectedY, Y(b, space), 2);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void Size_ShouldSwitchGapAcrossThreeTiers_AndInheritFromScope()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var space = new ElSpace();
            var a = Child(20, 10);
            var b = Child(20, 10);
            var c = Child(20, 10);
            space.Children.Add(a);
            space.Children.Add(b);
            space.Children.Add(c);

            var window = Wpf.ShowOffscreen(space, 300, 60);
            try
            {
                Wpf.DoEvents();
                Assert.Equal(32, X(b, space), 2);

                space.Size = ElSize.Small;
                Wpf.DoEvents();
                Assert.Equal(28, X(b, space), 2);
                Assert.Equal(56, X(c, space), 2);

                space.Size = ElSize.Large;
                Wpf.DoEvents();
                Assert.Equal(36, X(b, space), 2);
                Assert.Equal(72, X(c, space), 2);

                space.Size = null;
                Wpf.DoEvents();
                Assert.Equal(32, X(b, space), 2);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }

            var host = new StackPanel();
            var scoped = new ElSpace();
            var s1 = Child(20, 10);
            var s2 = Child(20, 10);
            scoped.Children.Add(s1);
            scoped.Children.Add(s2);
            host.Children.Add(scoped);
            var window2 = Wpf.ShowOffscreen(host, 300, 60);
            try
            {
                ElSizeScope.SetSize(host, ElSize.Large);
                Wpf.DoEvents();
                Assert.Equal(ElSize.Large, scoped.Size);
                Assert.Equal(36, X(s2, scoped), 2);

                ElSizeScope.ClearSize(host);
                Wpf.DoEvents();
                Assert.Equal(32, X(s2, scoped), 2);
            }
            finally
            {
                ElSizeScope.ClearSize(host);
                window2.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void Vertical_ShouldStackWithGap_AndApplyCrossAlignment()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var space = new ElSpace { Direction = ElSpaceDirection.Vertical };
            var a = Child(20, 10);
            var b = Child(20, 10);
            var c = Child(20, 10);
            space.Children.Add(a);
            space.Children.Add(b);
            space.Children.Add(c);

            var window = Wpf.ShowOffscreen(space, 300, 200);
            try
            {
                Wpf.DoEvents();
                Assert.Equal(0, Y(a, space), 2);
                Assert.Equal(22, Y(b, space), 2);
                Assert.Equal(44, Y(c, space), 2);
                Assert.Equal((space.ActualWidth - 20) / 2, X(a, space), 2);

                space.Alignment = ElSpaceAlignment.Start;
                Wpf.DoEvents();
                Assert.Equal(0, X(a, space), 2);

                space.Alignment = ElSpaceAlignment.End;
                Wpf.DoEvents();
                Assert.Equal(space.ActualWidth - 20, X(a, space), 2);

                space.Alignment = ElSpaceAlignment.Stretch;
                a.Width = double.NaN;
                Wpf.DoEvents();
                Assert.Equal(space.ActualWidth, a.ActualWidth, 2);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void Alignment_ShouldOffsetChildrenOnCrossAxis()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var space = new ElSpace();
            var child = Child(20, 10);
            space.Children.Add(child);

            var window = Wpf.ShowOffscreen(space, 300, 60);
            try
            {
                Wpf.DoEvents();
                Assert.Equal((space.ActualHeight - 10) / 2, Y(child, space), 2);

                space.Alignment = ElSpaceAlignment.Start;
                Wpf.DoEvents();
                Assert.Equal(0, Y(child, space), 2);

                space.Alignment = ElSpaceAlignment.End;
                Wpf.DoEvents();
                Assert.Equal(space.ActualHeight - 10, Y(child, space), 2);

                space.Alignment = ElSpaceAlignment.Stretch;
                child.Height = double.NaN;
                Wpf.DoEvents();
                Assert.Equal(space.ActualHeight, child.ActualHeight, 2);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void Wrap_ShouldFlowToNextRow_WhenWidthIsExceeded()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var space = new ElSpace
            {
                Wrap = true,
                Alignment = ElSpaceAlignment.Start,
                Width = 100,
                HorizontalAlignment = HorizontalAlignment.Left,
            };
            var a = Child(40, 10);
            var b = Child(40, 10);
            var c = Child(40, 10);
            space.Children.Add(a);
            space.Children.Add(b);
            space.Children.Add(c);

            var window = Wpf.ShowOffscreen(space, 300, 200);
            try
            {
                Wpf.DoEvents();
                Assert.Equal(0, X(a, space), 2);
                Assert.Equal(0, Y(a, space), 2);
                Assert.Equal(52, X(b, space), 2);
                Assert.Equal(0, Y(b, space), 2);
                Assert.Equal(0, X(c, space), 2);
                Assert.Equal(22, Y(c, space), 2);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    private static Border Child(double width, double height) => new() { Width = width, Height = height };

    private static double X(UIElement child, UIElement parent) => child.TranslatePoint(new Point(0, 0), parent).X;

    private static double Y(UIElement child, UIElement parent) => child.TranslatePoint(new Point(0, 0), parent).Y;
}
