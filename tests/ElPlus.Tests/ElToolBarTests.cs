namespace ElPlus.Tests;
public class ElToolBarTests
{
    [Fact]
    public void Defaults_ShouldBeExpected()
    {
        Wpf.Run(() =>
        {
            var c = new ElToolBar();
            Assert.Equal(System.Windows.Controls.Orientation.Horizontal, c.Orientation);
            Assert.Equal(8d, c.Spacing);
        });
    }
}
