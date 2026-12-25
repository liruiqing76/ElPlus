namespace ElPlus.WinForms.Tests;

/// <summary>
/// <see cref="ElRate"/> 与 WPF 版对齐的属性 / 行为测试：
/// 分值文字、颜色表、字形图标、星形尺寸与取值钳制。
/// </summary>
public class ElRateParityTests
{
    [Fact]
    public void ScoreText_ShouldRespectTemplate()
    {
        WinFormsTestHost.Run(() =>
        {
            var rate = new ElRate { Value = 3.5 };
            Assert.Equal("3.5", rate.ScoreText);

            rate.ScoreTemplate = "{0:0.0} 分";
            Assert.Equal("3.5 分", rate.ScoreText);

            rate.Value = 4;
            Assert.Equal("4.0 分", rate.ScoreText);
        });
    }

    [Fact]
    public void CurrentText_ShouldPickByScore()
    {
        WinFormsTestHost.Run(() =>
        {
            var rate = new ElRate { Texts = new[] { "很差", "较差", "一般", "满意", "惊喜" } };
            Assert.Equal(string.Empty, rate.CurrentText);

            rate.Value = 1;
            Assert.Equal("很差", rate.CurrentText);

            rate.Value = 2.5;
            Assert.Equal("一般", rate.CurrentText);

            rate.Value = 5;
            Assert.Equal("惊喜", rate.CurrentText);

            rate.Texts = null;
            Assert.Equal(string.Empty, rate.CurrentText);
        });
    }

    [Fact]
    public void ShowText_ShouldDefaultToFalse()
    {
        WinFormsTestHost.Run(() =>
        {
            var rate = new ElRate();
            Assert.False(rate.ShowText);
            Assert.False(rate.ShowScore);

            rate.ShowText = true;
            rate.ShowScore = true;
            Assert.True(rate.ShowText);
            Assert.True(rate.ShowScore);
        });
    }

    [Fact]
    public void Icons_ShouldFallBackWhenEmpty()
    {
        WinFormsTestHost.Run(() =>
        {
            var rate = new ElRate();
            Assert.Equal(string.Empty, rate.VoidIcon);
            Assert.Equal(string.Empty, rate.ActiveIcon);

            rate.VoidIcon = "☆";
            rate.ActiveIcon = "★";
            Assert.Equal("☆", rate.VoidIcon);
            Assert.Equal("★", rate.ActiveIcon);

            rate.ActiveIcon = null!;
            Assert.Equal(string.Empty, rate.ActiveIcon);
        });
    }

    [Fact]
    public void StarSize_ShouldClampToAtLeastOne()
    {
        WinFormsTestHost.Run(() =>
        {
            var rate = new ElRate();
            Assert.Equal(22d, rate.StarSize);

            rate.StarSize = 36;
            Assert.Equal(36d, rate.StarSize);

            rate.StarSize = -5;
            Assert.Equal(1d, rate.StarSize);
        });
    }

    [Fact]
    public void Colors_ShouldBeReadable()
    {
        WinFormsTestHost.Run(() =>
        {
            var rate = new ElRate();
            Assert.Null(rate.Colors);
            Assert.Null(rate.VoidColor);
            Assert.Null(rate.DisabledVoidColor);

            rate.Colors = new[] { Color.Red, Color.Orange, Color.Green };
            rate.VoidColor = Color.LightGray;
            rate.DisabledVoidColor = Color.Gray;

            Assert.Equal(3, rate.Colors!.Count);
            Assert.Equal(Color.LightGray, rate.VoidColor);
            Assert.Equal(Color.Gray, rate.DisabledVoidColor);
        });
    }

    [Fact]
    public void Value_ShouldClampToMax()
    {
        WinFormsTestHost.Run(() =>
        {
            var rate = new ElRate { Max = 3 };
            rate.Value = 99;
            Assert.Equal(3d, rate.Value);

            rate.Value = -1;
            Assert.Equal(0d, rate.Value);

            // 放大上限不应改动既有分值。
            rate.Value = 3;
            rate.Max = 10;
            Assert.Equal(3d, rate.Value);

            // 收缩上限时超额分值被钳制到新上限。
            rate.Value = 8;
            rate.Max = 5;
            Assert.Equal(5d, rate.Value);
        });
    }
}
