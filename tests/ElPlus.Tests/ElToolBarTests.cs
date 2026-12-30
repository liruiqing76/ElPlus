using System.Windows;
using System.Windows.Controls;

namespace ElPlus.Tests;

public class ElToolBarTests
{
    [Fact]
    public void Defaults_ShouldBeExpected()
    {
        Wpf.Run(() =>
        {
            var c = new ElToolBar();
            Assert.Equal(Orientation.Horizontal, c.Orientation);
            Assert.Equal(8d, c.Spacing);
        });
    }

    [Fact]
    public void Template_ShouldUseToolBarPaddingToken_AndSpacingShouldApplyToContainers()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var bar = new ElToolBar();
            bar.Items.Add(new Button { Content = "A" });
            bar.Items.Add(new Button { Content = "B" });
            bar.Items.Add(new Button { Content = "C" });
            var window = Wpf.ShowOffscreen(bar, 320, 80);
            try
            {
                bar.ApplyTemplate();
                Wpf.DoEvents();
                Assert.NotNull(bar.Template);
                var expectedPadding = Assert.IsType<Thickness>(Application.Current.TryFindResource("ElToolBarPadding"));
                Assert.Equal(expectedPadding, bar.Padding);

                var first = Assert.IsAssignableFrom<FrameworkElement>(bar.ItemContainerGenerator.ContainerFromIndex(0));
                var second = Assert.IsAssignableFrom<FrameworkElement>(bar.ItemContainerGenerator.ContainerFromIndex(1));
                Assert.Equal(0d, first.Margin.Left);
                Assert.Equal(8d, second.Margin.Left);
                Assert.Equal(0d, second.Margin.Top);

                bar.Spacing = 12;
                Wpf.DoEvents();
                Assert.Equal(12d, second.Margin.Left);

                bar.Orientation = Orientation.Vertical;
                Wpf.DoEvents();
                Assert.Equal(0d, second.Margin.Left);
                Assert.Equal(12d, second.Margin.Top);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }
}
