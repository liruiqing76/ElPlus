namespace ElPlus.Tests;
public class ElStatusBarTests
{
    [Fact]
    public void Template_ShouldLoad()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var c = new ElStatusBar();
            var w = new System.Windows.Window { Content = c, Width = 200, Height = 40, ShowInTaskbar = false, ShowActivated = false, Left = -3000, Top = -3000, WindowStyle = System.Windows.WindowStyle.None };
            w.Show(); Wpf.DoEvents();
            try { Assert.NotNull(c.Template); }
            finally { w.Close(); Wpf.DoEvents(); }
        });
    }
}
