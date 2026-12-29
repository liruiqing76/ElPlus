namespace ElPlus.Tests;
public class ElNotificationCenterTests
{
    [Fact]
    public void AddAndClear_ShouldWork()
    {
        Wpf.Run(() =>
        {
            var c = new ElNotificationCenter();
            Assert.Empty(c.Items);
            c.Add(new ElNotificationItem { Title = "t", Message = "m" });
            Assert.Single(c.Items);
            c.MarkAllRead();
            Assert.True(c.Items[0].IsRead);
            c.Clear();
            Assert.Empty(c.Items);
        });
    }
}
