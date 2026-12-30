using System.Windows;
using System.Windows.Controls;

namespace ElPlus.Tests;

public class ElSidePanelTests
{
    [Fact]
    public void Defaults_ShouldBeExpected()
    {
        Wpf.Run(() =>
        {
            var c = new ElSidePanel();
            Assert.Equal(string.Empty, c.Title);
            Assert.True(c.Closable);
            Assert.True(c.IsOpen);
        });
    }

    [Fact]
    public void TemplateCloseAndIsOpen_ShouldToggleVisibilityAndRaiseClosedOnce()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var panel = new ElSidePanel { Title = "属性", Width = 220, Height = 160 };
            var closed = 0;
            panel.Closed += (_, _) => closed++;
            var window = Wpf.ShowOffscreen(panel, 240, 180);
            try
            {
                panel.ApplyTemplate();
                Wpf.DoEvents();
                Assert.NotNull(panel.Template);
                var close = Assert.IsType<Button>(panel.Template!.FindName(ElSidePanel.PartCloseButton, panel));
                Assert.Equal(Visibility.Visible, panel.Visibility);

                close.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent));
                Wpf.DoEvents();
                Assert.False(panel.IsOpen);
                Assert.Equal(Visibility.Collapsed, panel.Visibility);
                Assert.Equal(1, closed);

                panel.IsOpen = true;
                Wpf.DoEvents();
                Assert.Equal(Visibility.Visible, panel.Visibility);
                Assert.Equal(1, closed);

                // 外部设置 IsOpen=false 同样触发 Closed
                panel.IsOpen = false;
                Wpf.DoEvents();
                Assert.Equal(2, closed);
                Assert.Equal(Visibility.Collapsed, panel.Visibility);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }
}
