using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace ElPlus.Tests;

public class ElInputNumberTests
{
    [Fact]
    public void Defaults_ShouldBeExpected()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var input = new ElInputNumber();
            Assert.Null(input.Value);
            Assert.Equal(double.NegativeInfinity, input.Min);
            Assert.Equal(double.PositiveInfinity, input.Max);
            Assert.Equal(1d, input.Step);
            Assert.False(input.StepStrictly);
            Assert.Equal(-1, input.Precision);
            Assert.Equal(ElInputNumberControlsPosition.Default, input.ControlsPosition);
            Assert.False(input.Readonly);
            Assert.Null(input.Size);
        });
    }

    [Fact]
    public void IncreaseDecrease_ShouldClampToMinMaxAndApplyStepStrictly()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var input = new ElInputNumber { Value = 0, Min = 0, Max = 10, Step = 2 };
            var window = Wpf.ShowOffscreen(input, 220, 120);
            try
            {
                Wpf.DoEvents();
                input.Increase();
                Assert.Equal(2d, input.Value);
                input.Increase();
                Assert.Equal(4d, input.Value);
                input.Decrease();
                Assert.Equal(2d, input.Value);
                input.Decrease();
                Assert.Equal(0d, input.Value);
                input.Decrease();
                Assert.Equal(0d, input.Value);

                input.Value = 100;
                Assert.Equal(10d, input.Value);

                input.StepStrictly = true;
                input.Value = 3;
                Assert.Equal(4d, input.Value);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void Precision_ShouldRoundAndFormatText()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var input = new ElInputNumber { Value = 1.234, Precision = 2, Step = 0.1 };
            var window = Wpf.ShowOffscreen(input, 220, 120);
            try
            {
                Wpf.DoEvents();
                var textBox = Assert.IsType<TextBox>(input.Template!.FindName(ElInputNumber.PartTextBox, input));
                Assert.Equal(1.23d, input.Value);
                Assert.Equal("1.23", textBox.Text);

                input.Increase();
                Assert.Equal("1.33", textBox.Text);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void TypedText_ShouldCommitOnEnterAndRevertInvalidInput()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var input = new ElInputNumber { Value = 1, Min = 0, Max = 10 };
            var window = Wpf.ShowOffscreen(input, 220, 120);
            try
            {
                Wpf.DoEvents();
                var textBox = Assert.IsType<TextBox>(input.Template!.FindName(ElInputNumber.PartTextBox, input));
                Assert.Equal("1", textBox.Text);

                textBox.Text = "7";
                textBox.RaiseEvent(new KeyEventArgs(Keyboard.PrimaryDevice, PresentationSource.FromVisual(textBox)!, 0, Key.Enter)
                {
                    RoutedEvent = Keyboard.PreviewKeyDownEvent,
                });
                Assert.Equal(7d, input.Value);

                textBox.Text = "not-a-number";
                textBox.RaiseEvent(new KeyEventArgs(Keyboard.PrimaryDevice, PresentationSource.FromVisual(textBox)!, 0, Key.Enter)
                {
                    RoutedEvent = Keyboard.PreviewKeyDownEvent,
                });
                Assert.Equal(7d, input.Value);
                Assert.Equal("7", textBox.Text);

                textBox.Text = "99";
                textBox.RaiseEvent(new KeyEventArgs(Keyboard.PrimaryDevice, PresentationSource.FromVisual(textBox)!, 0, Key.Enter)
                {
                    RoutedEvent = Keyboard.PreviewKeyDownEvent,
                });
                Assert.Equal(10d, input.Value);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void Buttons_ShouldStepAndRaiseValidationChange()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var input = new ElInputNumber { Value = 5 };
            var validationChanges = 0;
            input.AddHandler(ElValidate.ValidateRequestedEvent, new EventHandler<ElValidateRequestedEventArgs>((_, e) =>
            {
                if (e.Trigger == ElFormTrigger.Change)
                {
                    validationChanges++;
                }
            }));
            var window = Wpf.ShowOffscreen(input, 220, 120);
            try
            {
                Wpf.DoEvents();
                var increase = Assert.IsType<Button>(input.Template!.FindName(ElInputNumber.PartIncrease, input));
                var decrease = Assert.IsType<Button>(input.Template!.FindName(ElInputNumber.PartDecrease, input));
                increase.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                Assert.Equal(6d, input.Value);
                decrease.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                Assert.Equal(5d, input.Value);
                Assert.Equal(2, validationChanges);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void SizeAndControlsPosition_ShouldMapTokensAndLayout()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var input = new ElInputNumber { Value = 1 };
            var window = Wpf.ShowOffscreen(input, 220, 120);
            try
            {
                Wpf.DoEvents();
                var decrease = Assert.IsType<Button>(input.Template!.FindName(ElInputNumber.PartDecrease, input));
                var increase = Assert.IsType<Button>(input.Template!.FindName(ElInputNumber.PartIncrease, input));
                Assert.Equal(32d, input.Height);
                Assert.Equal(14d, input.FontSize);
                Assert.Equal(0, Grid.GetColumn(decrease));
                Assert.Equal(0, Grid.GetRow(decrease));
                Assert.Equal(2, Grid.GetRowSpan(decrease));
                Assert.Equal(2, Grid.GetColumn(increase));

                input.ControlsPosition = ElInputNumberControlsPosition.Right;
                Wpf.DoEvents();
                Assert.Equal(2, Grid.GetColumn(decrease));
                Assert.Equal(0, Grid.GetRow(decrease));
                Assert.Equal(1, Grid.GetRowSpan(decrease));
                Assert.Equal(2, Grid.GetColumn(increase));
                Assert.Equal(1, Grid.GetRow(increase));

                input.Size = ElSize.Small;
                Wpf.DoEvents();
                Assert.Equal(24d, input.Height);
                Assert.Equal(12d, input.FontSize);
                Assert.Equal(new Thickness(7, 0, 7, 0), input.Padding);

                input.Size = ElSize.Large;
                Wpf.DoEvents();
                Assert.Equal(40d, input.Height);
                Assert.Equal(16d, input.FontSize);
                Assert.Equal(new Thickness(15, 0, 15, 0), input.Padding);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void ValidationState_ShouldChangeBorderColorAndResetShouldRestoreValue()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var input = new ElInputNumber { Value = 3 };
            var window = Wpf.ShowOffscreen(input, 220, 120);
            try
            {
                Wpf.DoEvents();
                var root = Assert.IsType<Border>(input.Template!.FindName(ElInputNumber.PartRoot, input));
                ElValidate.SetState(input, ElValidationState.Error);
                Wpf.DoEvents();
                Assert.Equal(ColorOf("ElBrushDanger"), ColorOf(root.BorderBrush));

                input.Value = 9;
                ((IElFormControl)input).ResetFormValue();
                Assert.Equal(3d, input.Value);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void Keyboard_ShouldStepAndCommitOnEnter()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var input = new ElInputNumber { Value = 5 };
            var window = Wpf.ShowOffscreen(input, 220, 120);
            try
            {
                Wpf.DoEvents();
                var textBox = Assert.IsType<TextBox>(input.Template!.FindName(ElInputNumber.PartTextBox, input));
                RaiseKey(textBox, Key.Up);
                Assert.Equal(6d, input.Value);
                RaiseKey(textBox, Key.Down);
                Assert.Equal(5d, input.Value);

                textBox.Text = "7";
                RaiseKey(textBox, Key.Enter);
                Assert.Equal(7d, input.Value);
                Assert.Equal("7", textBox.Text);

                textBox.Text = "abc";
                RaiseKey(textBox, Key.Enter);
                Assert.Equal(7d, input.Value);
                Assert.Equal("7", textBox.Text);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void InvalidStepOrPrecision_ShouldThrow()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var input = new ElInputNumber();
            Assert.Throws<ArgumentException>(() => input.Step = 0);
            Assert.Throws<ArgumentException>(() => input.Step = -1);
            Assert.Throws<ArgumentException>(() => input.Precision = 16);
            Assert.Throws<ArgumentException>(() => input.Precision = -2);
        });
    }

    [Fact]
    public void ValueChanged_ShouldFireOnceWhenValueIsNormalized()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var input = new ElInputNumber { Value = 0, Min = 0, Max = 10 };
            var changes = 0;
            input.ValueChanged += (_, _) => changes++;
            var window = Wpf.ShowOffscreen(input, 220, 120);
            try
            {
                Wpf.DoEvents();
                input.Value = 100;
                Assert.Equal(10d, input.Value);
                Assert.Equal(1, changes);

                input.Value = -5;
                Assert.Equal(0d, input.Value);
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
            RoutedEvent = Keyboard.PreviewKeyDownEvent,
        });
    }

    private static Color ColorOf(string tokenKey) =>
        ColorOf(Assert.IsType<SolidColorBrush>(Application.Current!.TryFindResource(tokenKey)));

    private static Color ColorOf(Brush? brush) =>
        Assert.IsType<SolidColorBrush>(brush).Color;
}
