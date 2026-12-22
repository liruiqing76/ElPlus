using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace ElPlus.Tests;

public class ElRateTests
{
    [Fact]
    public void Defaults_ShouldBeExpected()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var rate = new ElRate();
            Assert.Equal(0d, rate.Value);
            Assert.Equal(5, rate.Max);
            Assert.False(rate.AllowHalf);
            Assert.False(rate.ShowScore);
            Assert.Null(rate.Size);
            Assert.Equal("0", rate.ScoreText);
        });
    }

    [Fact]
    public void Value_ShouldClampAndDriveStarFillWidths()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var rate = new ElRate { Value = 3 };
            var window = Wpf.ShowOffscreen(rate, 260, 100);
            try
            {
                Wpf.DoEvents();
                var stars = GetStars(rate);
                Assert.Equal(5, stars.Count);
                Assert.Equal(20d, stars[0].StarSize);
                Assert.Equal(20d, stars[0].FillWidth);
                Assert.Equal(20d, stars[2].FillWidth);
                Assert.Equal(0d, stars[3].FillWidth);

                rate.Value = 99;
                Assert.Equal(5d, rate.Value);
                rate.Value = -1;
                Assert.Equal(0d, rate.Value);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void AllowHalf_AndKeyboard_ShouldStepByHalfAndInteger()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var rate = new ElRate { Value = 2.5, AllowHalf = true };
            var window = Wpf.ShowOffscreen(rate, 260, 100);
            try
            {
                Wpf.DoEvents();
                var stars = GetStars(rate);
                Assert.Equal(20d, stars[1].FillWidth);
                Assert.Equal(10d, stars[2].FillWidth);
                Assert.Equal(0d, stars[3].FillWidth);

                RaiseKey(rate, Key.Right);
                Assert.Equal(3d, rate.Value);
                RaiseKey(rate, Key.Left);
                Assert.Equal(2.5d, rate.Value);
                RaiseKey(rate, Key.End);
                Assert.Equal(5d, rate.Value);
                RaiseKey(rate, Key.Home);
                Assert.Equal(0d, rate.Value);

                rate.AllowHalf = false;
                rate.Value = 3;
                RaiseKey(rate, Key.Left);
                Assert.Equal(2d, rate.Value);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void ShowScore_AndSize_ShouldDriveTextAndStarSize()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var rate = new ElRate { Value = 3.5, AllowHalf = true, ShowScore = true, Max = 10 };
            var window = Wpf.ShowOffscreen(rate, 360, 100);
            try
            {
                Wpf.DoEvents();
                var score = Assert.IsType<TextBlock>(rate.Template!.FindName(ElRate.PartScore, rate));
                Assert.Equal(Visibility.Visible, score.Visibility);
                Assert.Equal("3.5", score.Text);
                Assert.Equal(14d, score.FontSize);
                Assert.Equal(10, GetStars(rate).Count);

                rate.Size = ElSize.Small;
                Wpf.DoEvents();
                Assert.Equal(16d, GetStars(rate)[0].StarSize);
                Assert.Equal(12d, score.FontSize);

                rate.Size = ElSize.Large;
                Wpf.DoEvents();
                Assert.Equal(26d, GetStars(rate)[0].StarSize);
                Assert.Equal(16d, score.FontSize);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void FormReset_ShouldRestoreInitialValue()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var rate = new ElRate { Value = 4 };
            var window = Wpf.ShowOffscreen(rate, 260, 100);
            try
            {
                Wpf.DoEvents();
                rate.Value = 1;
                ((IElFormControl)rate).ResetFormValue();
                Assert.Equal(4d, rate.Value);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void Disabled_ShouldIgnoreKeyboard()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var rate = new ElRate { Value = 2 };
            var window = Wpf.ShowOffscreen(rate, 300, 120);
            try
            {
                Wpf.DoEvents();
                rate.IsEnabled = false;
                RaiseKey(rate, Key.Right);
                Assert.Equal(2d, rate.Value);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void ValueChanged_ShouldFireOnceWhenClamped()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var rate = new ElRate { Max = 5, Value = 2 };
            var changes = 0;
            rate.ValueChanged += (_, _) => changes++;
            var window = Wpf.ShowOffscreen(rate, 300, 120);
            try
            {
                Wpf.DoEvents();
                rate.Value = 10;
                Assert.Equal(5d, rate.Value);
                Assert.Equal(1, changes);

                rate.Value = -1;
                Assert.Equal(0d, rate.Value);
                Assert.Equal(2, changes);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    private static IReadOnlyList<ElRateStar> GetStars(ElRate rate)
    {
        var itemsControl = Assert.IsType<ItemsControl>(rate.Template!.FindName(ElRate.PartStars, rate));
        return itemsControl.Items.Cast<ElRateStar>().ToList();
    }

    private static void RaiseKey(UIElement target, Key key)
    {
        var source = PresentationSource.FromVisual(target)!;
        target.RaiseEvent(new KeyEventArgs(Keyboard.PrimaryDevice, source, 0, key)
        {
            RoutedEvent = Keyboard.KeyDownEvent,
        });
    }
}
