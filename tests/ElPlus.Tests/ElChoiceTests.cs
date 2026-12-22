using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;

namespace ElPlus.Tests;

public class ElChoiceTests
{
    [Fact]
    public void RadioGroup_ShouldSyncSelectedValueWithRadios()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var radioA = new ElRadio { Value = "a", Content = "选项 A" };
            var radioB = new ElRadio { Value = "b", Content = "选项 B" };
            var group = new ElRadioGroup();
            group.Children.Add(radioA);
            group.Children.Add(radioB);
            var window = Wpf.ShowOffscreen(group, 320, 100);
            try
            {
                Wpf.DoEvents();
                Assert.Null(group.SelectedValue);
                Assert.False(radioA.IsChecked == true);

                group.SelectedValue = "b";
                Wpf.DoEvents();
                Assert.True(radioB.IsChecked == true);
                Assert.False(radioA.IsChecked == true);

                radioA.IsChecked = true;
                Wpf.DoEvents();
                Assert.Equal("a", group.SelectedValue);
                Assert.True(radioA.IsChecked == true);
                Assert.False(radioB.IsChecked == true);

                var root = Assert.IsType<Border>(radioA.Template!.FindName("PART_Circle", radioA));
                Assert.Equal(ColorOf("ElBrushPrimary"), ColorOf(root.BorderBrush));
                var dot = Assert.IsType<Border>(radioA.Template!.FindName("PART_Dot", radioA));
                Assert.Equal(Visibility.Visible, dot.Visibility);

                ((IElFormControl)group).ResetFormValue();
                Assert.Null(group.SelectedValue);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void RadioGroup_ShouldRaiseValidationChangeAndSupportRadioButtons()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var radioA = new ElRadioButton { Value = 1, Content = "月付" };
            var radioB = new ElRadioButton { Value = 2, Content = "年付" };
            var group = new ElRadioGroup();
            group.Children.Add(radioA);
            group.Children.Add(radioB);
            var changes = new List<ElFormTrigger>();
            group.AddHandler(ElValidate.ValidateRequestedEvent, new EventHandler<ElValidateRequestedEventArgs>((_, e) => changes.Add(e.Trigger)));
            var window = Wpf.ShowOffscreen(group, 320, 100);
            try
            {
                Wpf.DoEvents();
                radioB.IsChecked = true;
                Wpf.DoEvents();
                Assert.Equal(2, group.SelectedValue);
                Assert.Contains(ElFormTrigger.Change, changes);

                var border = Assert.IsType<Border>(radioB.Template!.FindName("PART_Root", radioB));
                Assert.Equal(ColorOf("ElBrushPrimary"), ColorOf(border.Background));
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void Radio_ShouldMapSizeTokensAndDisabledStyle()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var radio = new ElRadio { Value = "a", Content = "选项" };
            var window = Wpf.ShowOffscreen(radio, 240, 100);
            try
            {
                Wpf.DoEvents();
                var circle = Assert.IsType<Border>(radio.Template!.FindName("PART_Circle", radio));
                Assert.Equal(32d, radio.Height);
                Assert.Equal(14d, radio.FontSize);
                Assert.Equal(14d, circle.Width);

                radio.Size = ElSize.Small;
                Wpf.DoEvents();
                Assert.Equal(24d, radio.Height);
                Assert.Equal(12d, radio.FontSize);
                Assert.Equal(12d, circle.Width);

                radio.Size = ElSize.Large;
                Wpf.DoEvents();
                Assert.Equal(40d, radio.Height);
                Assert.Equal(16d, radio.FontSize);
                Assert.Equal(16d, circle.Width);

                radio.IsEnabled = false;
                Wpf.DoEvents();
                Assert.Equal(ColorOf("ElBrushDisabledText"), ColorOf(radio.Foreground));
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void CheckboxGroup_ShouldCollectValuesAndToggleSelection()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var read = new ElCheckbox { Value = "read", Content = "阅读" };
            var music = new ElCheckbox { Value = "music", Content = "音乐" };
            var group = new ElCheckboxGroup { SelectedValues = new List<object> { "read" } };
            group.Children.Add(read);
            group.Children.Add(music);
            var selectionChanges = 0;
            var validationChanges = 0;
            group.SelectionChanged += (_, _) => selectionChanges++;
            group.AddHandler(ElValidate.ValidateRequestedEvent, new EventHandler<ElValidateRequestedEventArgs>((_, e) =>
            {
                if (e.Trigger == ElFormTrigger.Change)
                {
                    validationChanges++;
                }
            }));
            var window = Wpf.ShowOffscreen(group, 320, 100);
            try
            {
                Wpf.DoEvents();
                Assert.True(read.IsChecked == true);
                Assert.False(music.IsChecked == true);

                music.IsChecked = true;
                Wpf.DoEvents();
                Assert.Equal(2, group.SelectedValues!.Count);
                Assert.Contains("music", group.SelectedValues.Cast<object>());
                Assert.True(selectionChanges >= 1);
                Assert.True(validationChanges >= 1);

                read.IsChecked = false;
                Wpf.DoEvents();
                Assert.Single(group.SelectedValues!);
                Assert.Equal("music", group.SelectedValues[0]);

                var box = Assert.IsType<Border>(music.Template!.FindName("PART_Box", music));
                Assert.Equal(ColorOf("ElBrushPrimary"), ColorOf(box.Background));
                var check = Assert.IsType<System.Windows.Shapes.Path>(music.Template!.FindName("PART_Check", music));
                Assert.Equal(Visibility.Visible, check.Visibility);

                ((IElFormControl)group).ResetFormValue();
                Assert.Single(group.SelectedValues!);
                Assert.Equal("read", group.SelectedValues[0]);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void Checkbox_ShouldShowIndeterminateAndMapSizeTokens()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var checkbox = new ElCheckbox { Value = "x", Content = "全选", IsIndeterminate = true };
            var window = Wpf.ShowOffscreen(checkbox, 240, 100);
            try
            {
                Wpf.DoEvents();
                var box = Assert.IsType<Border>(checkbox.Template!.FindName("PART_Box", checkbox));
                var dash = Assert.IsType<System.Windows.Shapes.Path>(checkbox.Template!.FindName("PART_Dash", checkbox));
                Assert.Equal(Visibility.Visible, dash.Visibility);
                Assert.Equal(ColorOf("ElBrushPrimary"), ColorOf(box.Background));

                checkbox.IsIndeterminate = false;
                checkbox.IsChecked = true;
                Wpf.DoEvents();
                Assert.Equal(Visibility.Collapsed, dash.Visibility);
                var check = Assert.IsType<System.Windows.Shapes.Path>(checkbox.Template!.FindName("PART_Check", checkbox));
                Assert.Equal(Visibility.Visible, check.Visibility);

                checkbox.Size = ElSize.Small;
                Wpf.DoEvents();
                Assert.Equal(12d, box.Width);
                Assert.Equal(24d, checkbox.Height);
                Assert.Equal(12d, checkbox.FontSize);

                checkbox.Size = ElSize.Large;
                Wpf.DoEvents();
                Assert.Equal(16d, box.Width);
                Assert.Equal(40d, checkbox.Height);
                Assert.Equal(16d, checkbox.FontSize);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void CheckboxButton_ShouldUsePrimaryFillWhenChecked()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var button = new ElCheckboxButton { Value = 1, Content = "选项" };
            var window = Wpf.ShowOffscreen(button, 240, 100);
            try
            {
                Wpf.DoEvents();
                var root = Assert.IsType<Border>(button.Template!.FindName("PART_Root", button));
                Assert.Equal(ColorOf("ElBrushBgBase"), ColorOf(root.Background));
                button.IsChecked = true;
                Wpf.DoEvents();
                Assert.Equal(ColorOf("ElBrushPrimary"), ColorOf(root.Background));
                Assert.Equal(ColorOf("ElBrushWhite"), ColorOf(button.Foreground));
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void Switch_ShouldToggleVisualsAndRaiseValidationChange()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var toggle = new ElSwitch { ActiveText = "开", InactiveText = "关" };
            var changes = 0;
            toggle.AddHandler(ElValidate.ValidateRequestedEvent, new EventHandler<ElValidateRequestedEventArgs>((_, e) =>
            {
                if (e.Trigger == ElFormTrigger.Change)
                {
                    changes++;
                }
            }));
            var window = Wpf.ShowOffscreen(toggle, 240, 100);
            try
            {
                Wpf.DoEvents();
                var track = Assert.IsType<Border>(toggle.Template!.FindName("PART_Track", toggle));
                var thumb = Assert.IsType<Border>(toggle.Template!.FindName("PART_Thumb", toggle));
                var activeText = Assert.IsType<TextBlock>(toggle.Template!.FindName("PART_ActiveText", toggle));
                var inactiveText = Assert.IsType<TextBlock>(toggle.Template!.FindName("PART_InactiveText", toggle));
                Assert.Equal(ColorOf("ElBrushBorder"), ColorOf(track.Background));
                Assert.Equal(HorizontalAlignment.Left, thumb.HorizontalAlignment);
                Assert.Equal(Visibility.Collapsed, activeText.Visibility);
                Assert.Equal(Visibility.Visible, inactiveText.Visibility);

                toggle.IsChecked = true;
                Wpf.DoEvents();
                Assert.Equal(ColorOf("ElBrushPrimary"), ColorOf(track.Background));
                Assert.Equal(HorizontalAlignment.Right, thumb.HorizontalAlignment);
                Assert.Equal(Visibility.Visible, activeText.Visibility);
                Assert.Equal(Visibility.Collapsed, inactiveText.Visibility);
                Assert.True(changes >= 1);

                toggle.Size = ElSize.Large;
                Wpf.DoEvents();
                Assert.Equal(46d, track.Width);
                Assert.Equal(22d, track.Height);
                Assert.Equal(18d, thumb.Width);

                toggle.IsEnabled = false;
                Wpf.DoEvents();
                Assert.Equal(ColorOf("ElBrushPrimaryLight5"), ColorOf(track.Background));

                ((IElFormControl)toggle).ResetFormValue();
                Assert.False(toggle.IsChecked == true);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void Switch_ShouldMapSmallAndDefaultSizes()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var toggle = new ElSwitch();
            var window = Wpf.ShowOffscreen(toggle, 200, 100);
            try
            {
                Wpf.DoEvents();
                var track = Assert.IsType<Border>(toggle.Template!.FindName("PART_Track", toggle));
                var thumb = Assert.IsType<Border>(toggle.Template!.FindName("PART_Thumb", toggle));
                Assert.Equal(40d, track.Width);
                Assert.Equal(20d, track.Height);
                Assert.Equal(16d, thumb.Width);

                toggle.Size = ElSize.Small;
                Wpf.DoEvents();
                Assert.Equal(34d, track.Width);
                Assert.Equal(18d, track.Height);
                Assert.Equal(14d, thumb.Width);

                toggle.Size = ElSize.Default;
                Wpf.DoEvents();
                Assert.Equal(40d, track.Width);
                Assert.Equal(20d, track.Height);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void CheckboxGroup_ShouldResetToEmptyWhenInitialEmpty()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var read = new ElCheckbox { Value = "read", Content = "阅读" };
            var group = new ElCheckboxGroup();
            group.Children.Add(read);
            var window = Wpf.ShowOffscreen(group, 240, 100);
            try
            {
                Wpf.DoEvents();
                read.IsChecked = true;
                Wpf.DoEvents();
                Assert.Single(group.SelectedValues!);

                ((IElFormControl)group).ResetFormValue();
                Wpf.DoEvents();
                Assert.True(group.SelectedValues is null || group.SelectedValues.Count == 0);
                Assert.False(read.IsChecked == true);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void Radio_ShouldExposeEffectiveValueAndResetCheckedState()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var radio = new ElRadio { Content = "选项A" };
            var window = Wpf.ShowOffscreen(radio, 240, 100);
            try
            {
                Wpf.DoEvents();
                Assert.Equal("选项A", radio.EffectiveValue);

                radio.Value = "a";
                Assert.Equal("a", radio.EffectiveValue);

                radio.IsChecked = true;
                ((IElFormControl)radio).ResetFormValue();
                Assert.False(radio.IsChecked == true);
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
