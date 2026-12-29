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
}
