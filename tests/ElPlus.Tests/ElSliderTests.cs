using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;

namespace ElPlus.Tests;

public class ElSliderTests
{
    [Fact]
    public void Defaults_ShouldBeExpected()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var slider = new ElSlider();
            Assert.Equal(0d, slider.Value);
            Assert.Equal(0d, slider.Min);
            Assert.Equal(100d, slider.Max);
            Assert.Equal(1d, slider.Step);
            Assert.Null(slider.Size);
        });
    }

    [Fact]
    public void Value_ShouldClampAndNormalizeToStep()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var slider = new ElSlider { Min = 0, Max = 10, Step = 2, StepStrictly = true };
            var window = Wpf.ShowOffscreen(slider, 240, 100);
            try
            {
                Wpf.DoEvents();
                slider.Value = 5;
                Assert.Equal(6d, slider.Value);
                slider.Value = 99;
                Assert.Equal(10d, slider.Value);
                slider.Value = -5;
                Assert.Equal(0d, slider.Value);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void Keyboard_ShouldAdjustValueAndRaiseValidationChange()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var slider = new ElSlider { Value = 50, Step = 5 };
            var changes = 0;
            slider.AddHandler(ElValidate.ValidateRequestedEvent, new EventHandler<ElValidateRequestedEventArgs>((_, e) =>
            {
                if (e.Trigger == ElFormTrigger.Change)
                {
                    changes++;
                }
            }));
            var window = Wpf.ShowOffscreen(slider, 240, 100);
            try
            {
                Wpf.DoEvents();
                RaiseKey(slider, Key.Right);
                Assert.Equal(55d, slider.Value);
                RaiseKey(slider, Key.Left);
                Assert.Equal(50d, slider.Value);
                RaiseKey(slider, Key.PageUp);
                Assert.Equal(100d, slider.Value);
                RaiseKey(slider, Key.PageDown);
                Assert.Equal(50d, slider.Value);
                RaiseKey(slider, Key.Home);
                Assert.Equal(0d, slider.Value);
                RaiseKey(slider, Key.End);
                Assert.Equal(100d, slider.Value);
                Assert.Equal(6, changes);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void Visuals_ShouldReflectValueAndSizeTokens()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var slider = new ElSlider { Value = 50 };
            var window = Wpf.ShowOffscreen(slider, 240, 100);
            try
            {
                Wpf.DoEvents();
                var fill = Assert.IsType<Border>(slider.Template!.FindName(ElSlider.PartFill, slider));
                var thumb = Assert.IsType<Thumb>(slider.Template!.FindName(ElSlider.PartThumb, slider));
                var track = Assert.IsType<Border>(slider.Template!.FindName(ElSlider.PartTrack, slider));
                Assert.Equal(32d, slider.Height);
                Assert.Equal(6d, track.Height);
                Assert.Equal(18d, thumb.Width);
                Assert.InRange(fill.Width, slider.ActualWidth * 0.5 - 1, slider.ActualWidth * 0.5 + 1);

                slider.Value = 100;
                Wpf.DoEvents();
                Assert.InRange(fill.Width, slider.ActualWidth - 1, slider.ActualWidth + 1);
                Assert.InRange(thumb.Margin.Left, slider.ActualWidth - thumb.Width - 1, slider.ActualWidth - thumb.Width + 1);

                slider.Size = ElSize.Small;
                Wpf.DoEvents();
                Assert.Equal(24d, slider.Height);
                Assert.Equal(4d, track.Height);
                Assert.Equal(14d, thumb.Width);

                slider.Size = ElSize.Large;
                Wpf.DoEvents();
                Assert.Equal(40d, slider.Height);
                Assert.Equal(8d, track.Height);
                Assert.Equal(22d, thumb.Width);

                slider.Value = 30;
                ((IElFormControl)slider).ResetFormValue();
                Assert.Equal(50d, slider.Value);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void Disabled_ShouldIgnoreKeyboardAdjustment()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var slider = new ElSlider { Value = 50, Step = 5 };
            var window = Wpf.ShowOffscreen(slider, 240, 100);
            try
            {
                Wpf.DoEvents();
                slider.IsEnabled = false;
                RaiseKey(slider, Key.Right);
                Assert.Equal(50d, slider.Value);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void ValueChanged_ShouldFireOnceWhenValueIsNormalized()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var slider = new ElSlider { Min = 0, Max = 10, Step = 2, StepStrictly = true };
            var changes = 0;
            slider.ValueChanged += (_, _) => changes++;
            var window = Wpf.ShowOffscreen(slider, 240, 100);
            try
            {
                Wpf.DoEvents();
                slider.Value = 5;
                Assert.Equal(6d, slider.Value);
                Assert.Equal(1, changes);

                slider.Value = 99;
                Assert.Equal(10d, slider.Value);
                Assert.Equal(2, changes);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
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
