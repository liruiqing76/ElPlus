using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace ElPlus.Tests;

[Collection("M4")]
public class ElTimePickerTests
{
    [Fact]
    public void Defaults_ShouldBeExpected()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var picker = new ElTimePicker();
            Assert.Null(picker.Value);
            Assert.Equal("HH:mm:ss", picker.Format);
            Assert.True(picker.Editable);
            Assert.False(picker.Clearable);
            Assert.False(picker.IsDropDownOpen);
            Assert.Equal(string.Empty, picker.DisplayText);
            Assert.False(picker.HasSelection);
            Assert.Null(picker.Placeholder);
            Assert.Null(picker.Size);
        });
    }

    [Fact]
    public void Template_ShouldApply()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var picker = new ElTimePicker();
            var window = Wpf.ShowOffscreen(picker, 300, 160);
            try
            {
                Wpf.DoEvents();
                Assert.NotNull(picker.Template);
                Assert.IsType<Border>(picker.Template!.FindName(ElTimePicker.PartRoot, picker));
                Assert.IsType<TextBox>(picker.Template.FindName(ElTimePicker.PartTextBox, picker));
                Assert.IsType<Button>(picker.Template.FindName(ElTimePicker.PartClear, picker));
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void ManualInput_ShouldCommitValidText()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var picker = new ElTimePicker();
            var window = Wpf.ShowOffscreen(picker, 300, 160);
            try
            {
                Wpf.DoEvents();
                var box = (TextBox)picker.Template!.FindName(ElTimePicker.PartTextBox, picker)!;
                box.Text = "09:30:15";
                M4TestUtil.RaiseKey(box, Key.Enter);

                Assert.Equal(new TimeSpan(9, 30, 15), picker.Value);
                Assert.Equal("09:30:15", picker.DisplayText);
                Assert.True(picker.HasSelection);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void ManualInput_InvalidText_ShouldRestorePreviousValue()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var picker = new ElTimePicker { Value = new TimeSpan(8, 0, 0) };
            var window = Wpf.ShowOffscreen(picker, 300, 160);
            try
            {
                Wpf.DoEvents();
                var box = (TextBox)picker.Template!.FindName(ElTimePicker.PartTextBox, picker)!;
                Assert.Equal("08:00:00", box.Text);
                box.Text = "not-a-time";
                M4TestUtil.RaiseKey(box, Key.Enter);

                Assert.Equal(new TimeSpan(8, 0, 0), picker.Value);
                Assert.Equal("08:00:00", box.Text);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void ManualInput_Empty_ShouldClearValue()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var picker = new ElTimePicker { Value = new TimeSpan(8, 0, 0) };
            var window = Wpf.ShowOffscreen(picker, 300, 160);
            try
            {
                Wpf.DoEvents();
                var box = (TextBox)picker.Template!.FindName(ElTimePicker.PartTextBox, picker)!;
                box.Text = string.Empty;
                M4TestUtil.RaiseKey(box, Key.Enter);
                Assert.Null(picker.Value);
                Assert.False(picker.HasSelection);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void PanelColumns_ShouldUpdateValue_AndConfirmCloses()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var picker = new ElTimePicker();
            var window = Wpf.ShowOffscreen(picker, 300, 200);
            try
            {
                Wpf.DoEvents();
                picker.IsDropDownOpen = true;
                Wpf.DoEvents();
                Assert.Equal(1, OverlayManager.GetOpenCount(window));

                var lists = M4TestUtil.FindDescendants<ListBox>(window);
                Assert.Equal(3, lists.Count);
                Assert.True(VirtualizingPanel.GetIsVirtualizing(lists[0]));

                lists[0].SelectedItem = lists[0].Items.Cast<ElSelectOption>().Single(o => Equals(o.Value, 10));
                Wpf.DoEvents();
                Assert.Equal(new TimeSpan(10, 0, 0), picker.Value);
                Assert.Equal("10:00:00", picker.DisplayText);

                lists[1].SelectedItem = lists[1].Items.Cast<ElSelectOption>().Single(o => Equals(o.Value, 30));
                Wpf.DoEvents();
                Assert.Equal(new TimeSpan(10, 30, 0), picker.Value);

                var confirm = M4TestUtil.FindDescendants<Button>(window).Single(b => Equals(b.Content, "确定"));
                M4TestUtil.Click(confirm);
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
    public void NowButton_ShouldUseInjectedClock()
    {
        Wpf.EnsureTheme();
        try
        {
            ElClock.SetProvider(() => new DateTime(2026, 3, 15, 14, 25, 36));
            Wpf.Run(() =>
            {
                var picker = new ElTimePicker();
                var window = Wpf.ShowOffscreen(picker, 300, 200);
                try
                {
                    Wpf.DoEvents();
                    picker.IsDropDownOpen = true;
                    Wpf.DoEvents();
                    var nowButton = M4TestUtil.FindDescendants<Button>(window).Single(b => Equals(b.Content, "此刻"));
                    M4TestUtil.Click(nowButton);
                    Assert.Equal(new TimeSpan(14, 25, 36), picker.Value);
                    Assert.Equal("14:25:36", picker.DisplayText);
                }
                finally
                {
                    window.Close();
                    Wpf.DoEvents();
                }
            });
        }
        finally
        {
            ElClock.SetProvider(null);
        }
    }

    [Fact]
    public void ClearButton_ShouldClearValue()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var picker = new ElTimePicker { Clearable = true, Value = new TimeSpan(10, 0, 0) };
            var window = Wpf.ShowOffscreen(picker, 300, 160);
            try
            {
                Wpf.DoEvents();
                var clear = (Button)picker.Template!.FindName(ElTimePicker.PartClear, picker)!;
                Assert.Equal(Visibility.Visible, clear.Visibility);
                M4TestUtil.Click(clear);
                Assert.Null(picker.Value);
                Assert.False(picker.HasSelection);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void KeyboardDown_ShouldOpenPanel_EscapeShouldClose()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var picker = new ElTimePicker();
            var window = Wpf.ShowOffscreen(picker, 300, 200);
            try
            {
                Wpf.DoEvents();
                M4TestUtil.RaiseKey(picker, Key.Down);
                Wpf.DoEvents();
                Assert.True(picker.IsDropDownOpen);

                var list = M4TestUtil.FindDescendant<ListBox>(window)!;
                M4TestUtil.RaiseKey(list, Key.Escape);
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
    public void NonEditable_ShouldMakeTextBoxReadOnly()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var picker = new ElTimePicker { Editable = false };
            var window = Wpf.ShowOffscreen(picker, 300, 160);
            try
            {
                Wpf.DoEvents();
                var box = (TextBox)picker.Template!.FindName(ElTimePicker.PartTextBox, picker)!;
                Assert.True(box.IsReadOnly);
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
            var picker = new ElTimePicker();
            var window = Wpf.ShowOffscreen(picker, 300, 160);
            try
            {
                Wpf.DoEvents();
                picker.Value = new TimeSpan(11, 0, 0);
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
