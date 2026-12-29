namespace ElPlus.Tests;
public class ElWizardTests
{
    [Fact]
    public void Defaults_ShouldBeExpected()
    {
        Wpf.Run(() =>
        {
            var c = new ElWizard();
            Assert.False(c.CanGoPrevious);
            Assert.True(c.CanGoNext);
            Assert.Equal("下一步", c.NextText);
        });
    }
}
