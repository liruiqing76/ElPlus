using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using ElPlus.Icons;

namespace ElPlus.Tests;

public class ElInputTests
{
    [Fact]
    public void Defaults_ShouldBeExpected()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var input = new ElInput();
            Assert.Equal(string.Empty, input.Text);
            Assert.Equal(ElInputType.Text, input.Type);
            Assert.False(input.Clearable);
            Assert.False(input.ShowPassword);
            Assert.Equal(0, input.MaxLength);
            Assert.False(input.ShowWordLimit);
            Assert.False(input.Readonly);
            Assert.False(input.Autofocus);
            Assert.Null(input.Size);
            Assert.False(input.HasText);
            Assert.False(input.PasswordVisible);
            Assert.Equal(string.Empty, input.WordLimitText);
        });
    }

    [Fact]
    public void TemplateParts_ShouldSyncTextBothWays()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var input = new ElInput { Text = "init" };
            var window = Wpf.ShowOffscreen(input, 300, 120);
            try
            {
                Wpf.DoEvents();
                var textBox = Assert.IsType<TextBox>(input.Template!.FindName(ElInput.PartTextBox, input));
                Assert.Equal("init", textBox.Text);
                Assert.Equal(32d, input.ActualHeight);

                var changes = 0;
                input.ValueChanged += (_, _) => changes++;
                textBox.Text = "typed";
                Assert.Equal("typed", input.Text);
                Assert.Equal(1, changes);
                Assert.True(input.HasText);

                input.Text = "external";
                Assert.Equal("external", textBox.Text);
                Assert.Equal(2, changes);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void Clearable_ShouldClearTextAndRaiseValidationChange()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var input = new ElInput { Text = "abc", Clearable = true };
            var validationRequests = new List<ElFormTrigger>();
            input.AddHandler(ElValidate.ValidateRequestedEvent, new EventHandler<ElValidateRequestedEventArgs>((_, e) => validationRequests.Add(e.Trigger)));
            var window = Wpf.ShowOffscreen(input, 300, 120);
            try
            {
                Wpf.DoEvents();
                var clear = Assert.IsType<Button>(input.Template!.FindName(ElInput.PartClear, input));
                Assert.Equal(Visibility.Visible, clear.Visibility);

                clear.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                Assert.Equal(string.Empty, input.Text);
                Assert.Contains(ElFormTrigger.Change, validationRequests);
                Assert.Equal(Visibility.Collapsed, clear.Visibility);

                input.Text = "x";
                input.Clearable = false;
                Wpf.DoEvents();
                Assert.Equal(Visibility.Collapsed, clear.Visibility);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void Password_ShouldMaskAndToggleVisibility()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var input = new ElInput { Type = ElInputType.Password, ShowPassword = true, Text = "secret" };
            var window = Wpf.ShowOffscreen(input, 300, 120);
            try
            {
                Wpf.DoEvents();
                var textBox = Assert.IsType<TextBox>(input.Template!.FindName(ElInput.PartTextBox, input));
                var passwordBox = Assert.IsType<PasswordBox>(input.Template!.FindName(ElInput.PartPassword, input));
                var toggle = Assert.IsType<Button>(input.Template!.FindName(ElInput.PartTogglePassword, input));
                Assert.Equal(Visibility.Collapsed, textBox.Visibility);
                Assert.Equal(Visibility.Visible, passwordBox.Visibility);
                Assert.Equal("secret", passwordBox.Password);
                Assert.Equal(Visibility.Visible, toggle.Visibility);

                toggle.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                Wpf.DoEvents();
                Assert.True(input.PasswordVisible);
                Assert.Equal(Visibility.Visible, textBox.Visibility);
                Assert.Equal(Visibility.Collapsed, passwordBox.Visibility);
                Assert.Equal("secret", textBox.Text);

                passwordBox.Password = "changed";
                Assert.Equal("changed", input.Text);

                input.Type = ElInputType.Text;
                Wpf.DoEvents();
                Assert.False(input.PasswordVisible);
                Assert.Equal(Visibility.Visible, textBox.Visibility);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void TextArea_ShouldEnableMultilineAndApplySizeTokens()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var input = new ElInput { Type = ElInputType.TextArea };
            var window = Wpf.ShowOffscreen(input, 300, 160);
            try
            {
                Wpf.DoEvents();
                var textBox = Assert.IsType<TextBox>(input.Template!.FindName(ElInput.PartTextBox, input));
                Assert.True(textBox.AcceptsReturn);
                Assert.Equal(TextWrapping.Wrap, textBox.TextWrapping);
                Assert.Equal(56d, input.MinHeight);
                Assert.True(double.IsNaN(input.Height));

                input.Size = ElSize.Small;
                Wpf.DoEvents();
                Assert.Equal(48d, input.MinHeight);

                input.Size = ElSize.Large;
                Wpf.DoEvents();
                Assert.Equal(64d, input.MinHeight);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void MaxLength_ShouldDriveWordLimitAndTextBoxLimit()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var input = new ElInput { MaxLength = 10, ShowWordLimit = true, Text = "abc" };
            var window = Wpf.ShowOffscreen(input, 300, 120);
            try
            {
                Wpf.DoEvents();
                var textBox = Assert.IsType<TextBox>(input.Template!.FindName(ElInput.PartTextBox, input));
                var wordLimit = Assert.IsType<TextBlock>(input.Template!.FindName(ElInput.PartWordLimit, input));
                Assert.Equal(10, textBox.MaxLength);
                Assert.Equal("3/10", input.WordLimitText);
                Assert.Equal(Visibility.Visible, wordLimit.Visibility);

                input.Text = "1234567890";
                Assert.Equal("10/10", input.WordLimitText);

                input.MaxLength = 0;
                Assert.Equal(string.Empty, input.WordLimitText);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void SizeAndReadonly_ShouldMapTokensAndStyles()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var input = new ElInput { Readonly = true };
            var window = Wpf.ShowOffscreen(input, 300, 120);
            try
            {
                Wpf.DoEvents();
                var textBox = Assert.IsType<TextBox>(input.Template!.FindName(ElInput.PartTextBox, input));
                Assert.True(textBox.IsReadOnly);
                Assert.Equal(32d, input.Height);
                Assert.Equal(14d, input.FontSize);
                Assert.Equal(new Thickness(11, 0, 11, 0), input.Padding);
                Assert.Equal(ColorOf("ElBrushFillLight"), ColorOf(input.Background));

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

                input.IsEnabled = false;
                Wpf.DoEvents();
                Assert.Equal(ColorOf("ElBrushDisabledText"), ColorOf(input.Foreground));
                var root = Assert.IsType<Border>(input.Template!.FindName(ElInput.PartRoot, input));
                Assert.Equal(ColorOf("ElBrushDisabledBg"), ColorOf(root.Background));
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void ValidationState_ShouldChangeBorderColorViaTemplate()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var input = new ElInput();
            var window = Wpf.ShowOffscreen(input, 300, 120);
            try
            {
                Wpf.DoEvents();
                var root = Assert.IsType<Border>(input.Template!.FindName(ElInput.PartRoot, input));

                ElValidate.SetState(input, ElValidationState.Error);
                Wpf.DoEvents();
                Assert.Equal(ColorOf("ElBrushDanger"), ColorOf(root.BorderBrush));

                ElValidate.SetState(input, ElValidationState.Success);
                Wpf.DoEvents();
                Assert.Equal(ColorOf("ElBrushSuccess"), ColorOf(root.BorderBrush));

                ElValidate.SetState(input, ElValidationState.Warning);
                Wpf.DoEvents();
                Assert.Equal(ColorOf("ElBrushWarning"), ColorOf(root.BorderBrush));

                ElValidate.SetState(input, ElValidationState.Validating);
                Wpf.DoEvents();
                Assert.Equal(ColorOf("ElBrushPrimary"), ColorOf(root.BorderBrush));
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void ImeComposition_ShouldDeferChangeNotification()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var input = new ElInput();
            var changes = 0;
            var validationChanges = 0;
            input.ValueChanged += (_, _) => changes++;
            input.AddHandler(ElValidate.ValidateRequestedEvent, new EventHandler<ElValidateRequestedEventArgs>((_, e) =>
            {
                if (e.Trigger == ElFormTrigger.Change)
                {
                    validationChanges++;
                }
            }));
            var window = Wpf.ShowOffscreen(input, 300, 120);
            try
            {
                Wpf.DoEvents();
                var textBox = Assert.IsType<TextBox>(input.Template!.FindName(ElInput.PartTextBox, input));

                input.BeginImeComposition();
                textBox.Text = "ni";
                Assert.Equal("ni", input.Text);
                Assert.Equal(0, changes);
                Assert.Equal(0, validationChanges);

                input.EndImeComposition();
                Assert.Equal(1, changes);
                Assert.Equal(1, validationChanges);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void FormReset_ShouldRestoreInitialText()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var input = new ElInput { Text = "initial" };
            var window = Wpf.ShowOffscreen(input, 300, 120);
            try
            {
                Wpf.DoEvents();
                input.Text = "changed";
                ((IElFormControl)input).ResetFormValue();
                Assert.Equal("initial", input.Text);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void Placeholder_ShouldShowWhenEmptyAndHideWhenTyped()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var input = new ElInput { Placeholder = "请输入内容" };
            var window = Wpf.ShowOffscreen(input, 300, 120);
            try
            {
                Wpf.DoEvents();
                var placeholder = Assert.IsType<TextBlock>(input.Template!.FindName("PART_Placeholder", input));
                Assert.Equal("请输入内容", placeholder.Text);
                Assert.Equal(Visibility.Visible, placeholder.Visibility);

                input.Text = "x";
                Wpf.DoEvents();
                Assert.Equal(Visibility.Collapsed, placeholder.Visibility);

                input.Type = ElInputType.TextArea;
                input.Text = string.Empty;
                Wpf.DoEvents();
                Assert.Equal(Visibility.Visible, placeholder.Visibility);
                Assert.Equal(VerticalAlignment.Top, placeholder.VerticalAlignment);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void PrefixSuffixIcons_ShouldShowOnlyWhenSet()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var input = new ElInput();
            var window = Wpf.ShowOffscreen(input, 300, 120);
            try
            {
                Wpf.DoEvents();
                var prefix = Assert.IsType<ElIcon>(input.Template!.FindName("PART_Prefix", input));
                var suffix = Assert.IsType<ElIcon>(input.Template!.FindName("PART_Suffix", input));
                Assert.Equal(Visibility.Collapsed, prefix.Visibility);
                Assert.Equal(Visibility.Collapsed, suffix.Visibility);

                input.PrefixIcon = ElIcons.Search;
                input.SuffixIcon = ElIcons.Calendar;
                Wpf.DoEvents();
                Assert.Equal(Visibility.Visible, prefix.Visibility);
                Assert.Equal(Visibility.Visible, suffix.Visibility);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void ClearButton_ShouldHideWhenReadonlyOrDisabled()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var input = new ElInput { Text = "abc", Clearable = true, Readonly = true };
            var window = Wpf.ShowOffscreen(input, 300, 120);
            try
            {
                Wpf.DoEvents();
                var clear = Assert.IsType<Button>(input.Template!.FindName(ElInput.PartClear, input));
                Assert.Equal(Visibility.Collapsed, clear.Visibility);

                input.Readonly = false;
                Wpf.DoEvents();
                Assert.Equal(Visibility.Visible, clear.Visibility);

                input.IsEnabled = false;
                Wpf.DoEvents();
                Assert.Equal(Visibility.Collapsed, clear.Visibility);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void Password_ShouldRespectMaxLengthAndWordLimit()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var input = new ElInput { Type = ElInputType.Password, MaxLength = 6, ShowWordLimit = true, Text = "abc" };
            var window = Wpf.ShowOffscreen(input, 300, 120);
            try
            {
                Wpf.DoEvents();
                var passwordBox = Assert.IsType<PasswordBox>(input.Template!.FindName(ElInput.PartPassword, input));
                Assert.Equal(6, passwordBox.MaxLength);
                Assert.Equal("3/6", input.WordLimitText);

                passwordBox.Password = "123456";
                Assert.Equal("6/6", input.WordLimitText);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    private static Color ColorOf(string tokenKey) =>
        ColorOf(Assert.IsType<SolidColorBrush>(Application.Current!.TryFindResource(tokenKey)));

    private static Color ColorOf(Brush? brush) =>
        Assert.IsType<SolidColorBrush>(brush).Color;
}
