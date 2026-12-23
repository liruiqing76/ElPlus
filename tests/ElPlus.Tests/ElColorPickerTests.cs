using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace ElPlus.Tests;

[Collection("M4")]
public class ElColorPickerTests
{
    [Fact]
    public void ColorUtil_ShouldNormalizeAndParse()
    {
        Assert.True(ElColorUtil.TryNormalize("#abc", true, out var shortHex));
        Assert.Equal("#AABBCC", shortHex);
        Assert.True(ElColorUtil.TryNormalize("409eff", true, out var noHash));
        Assert.Equal("#409EFF", noHash);
        Assert.True(ElColorUtil.TryNormalize("#80ff0000", true, out var withAlpha));
        Assert.Equal("#80FF0000", withAlpha);
        Assert.False(ElColorUtil.TryNormalize("#80FF0000", false, out _));
        Assert.False(ElColorUtil.TryNormalize("xyz", true, out _));
        Assert.False(ElColorUtil.TryNormalize("#12345", true, out _));

        Assert.True(ElColorUtil.TryParse("#409EFF", out var color));
        Assert.Equal((byte)0x40, color.R);
        Assert.Equal((byte)0x9E, color.G);
        Assert.Equal((byte)0xFF, color.B);
        Assert.Equal((byte)0xFF, color.A);
        Assert.False(ElColorUtil.TryParse("zzz", out _));

        var brush = ElColorUtil.ToBrush("#409EFF");
        Assert.IsType<SolidColorBrush>(brush);
        Assert.Equal(Color.FromRgb(0x40, 0x9E, 0xFF), ((SolidColorBrush)brush).Color);
        Assert.Equal("invalid", ElColorUtil.Normalize("invalid"));
        Assert.Equal("#409EFF", ElColorUtil.Normalize("#409eff"));
        Assert.Equal(20, ElColorUtil.DefaultPresets.Count);
    }

    [Fact]
    public void Defaults_ShouldBeExpected()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var picker = new ElColorPicker();
            Assert.Null(picker.Value);
            Assert.False(picker.ShowAlpha);
            Assert.False(picker.Clearable);
            Assert.False(picker.IsDropDownOpen);
            Assert.Equal(string.Empty, picker.DisplayText);
            Assert.False(picker.HasSelection);
            Assert.Null(picker.SwatchBrush);
            Assert.Null(picker.Placeholder);
            Assert.Null(picker.Size);
            Assert.Equal(20, picker.PresetOptions.Count);
        });
    }

    [Fact]
    public void Template_ShouldApply()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var picker = new ElColorPicker { Placeholder = "选择颜色" };
            var window = Wpf.ShowOffscreen(picker, 320, 160);
            try
            {
                Wpf.DoEvents();
                Assert.NotNull(picker.Template);
                Assert.IsType<Border>(picker.Template!.FindName(ElColorPicker.PartRoot, picker));
                Assert.IsType<Button>(picker.Template.FindName(ElColorPicker.PartClear, picker));
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void Value_ShouldNormalizeAndUpdateVisuals()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var picker = new ElColorPicker();
            var changes = 0;
            picker.ValueChanged += (_, _) => changes++;
            var window = Wpf.ShowOffscreen(picker, 320, 160);
            try
            {
                Wpf.DoEvents();
                picker.Value = "#409eff";
                Wpf.DoEvents();
                Assert.Equal("#409EFF", picker.Value);
                Assert.Equal("#409EFF", picker.DisplayText);
                Assert.True(picker.HasSelection);
                Assert.NotNull(picker.SwatchBrush);
                Assert.Equal(Color.FromRgb(0x40, 0x9E, 0xFF), ((SolidColorBrush)picker.SwatchBrush!).Color);
                Assert.True(picker.PresetOptions.Single(o => o.Value == "#409EFF").IsSelected);
                Assert.Equal(1, changes);

                picker.Value = null;
                Wpf.DoEvents();
                Assert.False(picker.HasSelection);
                Assert.Null(picker.SwatchBrush);
                Assert.Equal(string.Empty, picker.DisplayText);
                Assert.DoesNotContain(picker.PresetOptions, o => o.IsSelected);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void HexInput_ShouldApplyAndClose()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var picker = new ElColorPicker();
            var window = Wpf.ShowOffscreen(picker, 320, 200);
            try
            {
                Wpf.DoEvents();
                picker.IsDropDownOpen = true;
                Wpf.DoEvents();
                Assert.Equal(1, OverlayManager.GetOpenCount(window));

                var hexBox = M4TestUtil.FindDescendant<TextBox>(window);
                Assert.NotNull(hexBox);
                hexBox!.Text = "#ff0000";
                M4TestUtil.RaiseKey(hexBox, Key.Enter);

                Assert.Equal("#FF0000", picker.Value);
                Assert.False(picker.IsDropDownOpen);
                Assert.Equal(0, OverlayManager.GetOpenCount(window));
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void HexInput_Invalid_ShouldRestoreAndStayOpen()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var picker = new ElColorPicker { Value = "#409EFF" };
            var window = Wpf.ShowOffscreen(picker, 320, 200);
            try
            {
                Wpf.DoEvents();
                picker.IsDropDownOpen = true;
                Wpf.DoEvents();
                var hexBox = M4TestUtil.FindDescendant<TextBox>(window)!;
                Assert.Equal("#409EFF", hexBox.Text);
                hexBox.Text = "xyz";
                M4TestUtil.RaiseKey(hexBox, Key.Enter);

                Assert.Equal("#409EFF", picker.Value);
                Assert.Equal("#409EFF", hexBox.Text);
                Assert.True(picker.IsDropDownOpen);

                picker.ShowAlpha = false;
                hexBox.Text = "#80FF0000";
                M4TestUtil.RaiseKey(hexBox, Key.Enter);
                Assert.Equal("#409EFF", picker.Value);
                Assert.True(picker.IsDropDownOpen);

                picker.ShowAlpha = true;
                hexBox.Text = "#80ff0000";
                M4TestUtil.RaiseKey(hexBox, Key.Enter);
                Assert.Equal("#80FF0000", picker.Value);
                Assert.False(picker.IsDropDownOpen);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void PresetClick_ShouldSelectColor()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var picker = new ElColorPicker();
            var window = Wpf.ShowOffscreen(picker, 320, 220);
            try
            {
                Wpf.DoEvents();
                picker.IsDropDownOpen = true;
                Wpf.DoEvents();
                var preset = M4TestUtil.FindDescendants<Border>(window)
                    .First(b => b.DataContext is ElColorOption option && option.Value == picker.PresetOptions[1].Value);
                var presetHost = M4TestUtil.FindDescendant<ItemsControl>(window)!;
                var args = new MouseButtonEventArgs(Mouse.PrimaryDevice, 0, MouseButton.Left)
                {
                    RoutedEvent = UIElement.PreviewMouseLeftButtonUpEvent,
                    Source = preset,
                };
                presetHost.RaiseEvent(args);

                Assert.Equal(picker.PresetOptions[1].Value, picker.Value);
                Assert.True(picker.HasSelection);
                Assert.True(picker.PresetOptions[1].IsSelected);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void Predefine_ShouldReplacePresetOptions()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var picker = new ElColorPicker();
            var window = Wpf.ShowOffscreen(picker, 320, 160);
            try
            {
                Wpf.DoEvents();
                picker.Predefine.Add("#123456");
                Wpf.DoEvents();
                var only = Assert.Single(picker.PresetOptions);
                Assert.Equal("#123456", only.Value);
                Assert.NotNull(only.Brush);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void ClearableAndEscape_ShouldWork()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var picker = new ElColorPicker { Clearable = true };
            var window = Wpf.ShowOffscreen(picker, 320, 200);
            try
            {
                Wpf.DoEvents();
                picker.Value = "#FF0000";
                Wpf.DoEvents();
                var clear = (Button)picker.Template!.FindName(ElColorPicker.PartClear, picker)!;
                Assert.Equal(Visibility.Visible, clear.Visibility);
                M4TestUtil.Click(clear);
                Assert.Null(picker.Value);
                Assert.False(picker.HasSelection);

                picker.IsDropDownOpen = true;
                Wpf.DoEvents();
                var hexBox = M4TestUtil.FindDescendant<TextBox>(window)!;
                M4TestUtil.RaiseKey(hexBox, Key.Escape);
                Wpf.DoEvents();
                Assert.False(picker.IsDropDownOpen);
                Assert.Equal(0, OverlayManager.GetOpenCount(window));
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
            var picker = new ElColorPicker();
            var window = Wpf.ShowOffscreen(picker, 320, 160);
            try
            {
                Wpf.DoEvents();
                picker.Value = "#FF0000";
                Assert.Equal("#FF0000", ((IElFormControl)picker).GetFormValue());
                ((IElFormControl)picker).ResetFormValue();
                Assert.Null(picker.Value);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }
}
