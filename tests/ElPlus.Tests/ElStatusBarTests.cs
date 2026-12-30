using System.Windows;

namespace ElPlus.Tests;

public class ElStatusBarTests
{
    [Fact]
    public void Template_ShouldLoad_AndUseStatusBarPaddingToken()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var c = new ElStatusBar();
            var w = new Window { Content = c, Width = 200, Height = 40, ShowInTaskbar = false, ShowActivated = false, Left = -3000, Top = -3000, WindowStyle = WindowStyle.None };
            w.Show();
            Wpf.DoEvents();
            try
            {
                Assert.NotNull(c.Template);
                var expected = Assert.IsType<Thickness>(Application.Current.TryFindResource("ElStatusBarPadding"));
                Assert.Equal(expected, c.Padding);
            }
            finally
            {
                w.Close();
                Wpf.DoEvents();
            }
        });
    }
}
