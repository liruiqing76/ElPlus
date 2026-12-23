using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace ElPlus.Tests;

[Collection("M4")]
public class ElTimeSelectTests
{
    [Fact]
    public void Defaults_ShouldBeExpected()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var select = new ElTimeSelect();
            Assert.Null(select.Value);
            Assert.Equal(new TimeSpan(9, 0, 0), select.Start);
            Assert.Equal(new TimeSpan(18, 0, 0), select.End);
            Assert.Equal(new TimeSpan(0, 30, 0), select.Step);
            Assert.Equal("HH:mm", select.Format);
            Assert.False(select.Clearable);
            Assert.False(select.IsDropDownOpen);
            Assert.Equal(string.Empty, select.DisplayText);
            Assert.False(select.HasSelection);
            Assert.Null(select.Placeholder);
            Assert.Null(select.Size);
        });
    }

    [Fact]
    public void BuildOptions_ShouldGenerateStepOptions()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var select = new ElTimeSelect();
            var options = select.BuildOptions();
            Assert.Equal(19, options.Count);
            Assert.Equal("09:00", options[0].Label);
            Assert.Equal(new TimeSpan(9, 0, 0), options[0].Value);
            Assert.Equal("18:00", options[^1].Label);
            Assert.Equal(new TimeSpan(18, 0, 0), options[^1].Value);

            select.Format = "H:mm";
            Assert.Equal("9:00", select.BuildOptions()[0].Label);

            select.Step = TimeSpan.Zero;
            Assert.Empty(select.BuildOptions());

            select.Step = new TimeSpan(0, 30, 0);
            select.Start = new TimeSpan(18, 0, 0);
            select.End = new TimeSpan(9, 0, 0);
            Assert.Empty(select.BuildOptions());
        });
    }

    [Fact]
    public void Template_ShouldApply()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var select = new ElTimeSelect();
            var window = Wpf.ShowOffscreen(select, 300, 160);
            try
            {
                Wpf.DoEvents();
                Assert.NotNull(select.Template);
                Assert.IsType<Border>(select.Template!.FindName(ElTimeSelect.PartRoot, select));
                Assert.IsType<Button>(select.Template.FindName(ElTimeSelect.PartClear, select));
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void SelectingFromDropDown_ShouldCommitAndClose()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var select = new ElTimeSelect();
            var changes = 0;
            select.ValueChanged += (_, _) => changes++;
            var window = Wpf.ShowOffscreen(select, 300, 200);
            try
            {
                Wpf.DoEvents();
                select.IsDropDownOpen = true;
                Wpf.DoEvents();
                Assert.Equal(1, OverlayManager.GetOpenCount(window));

                var listBox = M4TestUtil.FindDescendant<ListBox>(window);
                Assert.NotNull(listBox);
                Assert.True(VirtualizingPanel.GetIsVirtualizing(listBox!));
                var option = listBox!.Items.Cast<ElSelectOption>().Single(o => Equals(o.Value, new TimeSpan(10, 30, 0)));
                listBox.SelectedItem = option;
                M4TestUtil.RaiseKey(listBox, Key.Enter);

                Assert.Equal(new TimeSpan(10, 30, 0), select.Value);
                Assert.Equal("10:30", select.DisplayText);
                Assert.True(select.HasSelection);
                Assert.False(select.IsDropDownOpen);
                Assert.Equal(0, OverlayManager.GetOpenCount(window));
                Assert.True(changes >= 1);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void DropDown_ShouldCloseOnEscape_AndOnOverlayCloseAll()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var select = new ElTimeSelect();
            var window = Wpf.ShowOffscreen(select, 300, 200);
            try
            {
                Wpf.DoEvents();
                select.IsDropDownOpen = true;
                Wpf.DoEvents();
                var listBox = M4TestUtil.FindDescendant<ListBox>(window)!;
                M4TestUtil.RaiseKey(listBox, Key.Escape);
                Wpf.DoEvents();
                Assert.False(select.IsDropDownOpen);
                Assert.Equal(0, OverlayManager.GetOpenCount(window));

                select.IsDropDownOpen = true;
                Wpf.DoEvents();
                OverlayManager.CloseAll(window);
                Wpf.DoEvents();
                Assert.False(select.IsDropDownOpen);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void KeyboardDown_ShouldOpenDropDown()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var select = new ElTimeSelect();
            var window = Wpf.ShowOffscreen(select, 300, 200);
            try
            {
                Wpf.DoEvents();
                M4TestUtil.RaiseKey(select, Key.Down);
                Wpf.DoEvents();
                Assert.True(select.IsDropDownOpen);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void ClearButton_ShouldClearValue()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var select = new ElTimeSelect { Clearable = true, Value = new TimeSpan(10, 0, 0) };
            var window = Wpf.ShowOffscreen(select, 300, 160);
            try
            {
                Wpf.DoEvents();
                Assert.Equal("10:00", select.DisplayText);
                var clear = (Button)select.Template!.FindName(ElTimeSelect.PartClear, select)!;
                Assert.Equal(Visibility.Visible, clear.Visibility);
                M4TestUtil.Click(clear);
                Assert.Null(select.Value);
                Assert.Equal(string.Empty, select.DisplayText);
                Assert.False(select.HasSelection);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void Size_ShouldMapTokens()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var select = new ElTimeSelect();
            var window = Wpf.ShowOffscreen(select, 300, 160);
            try
            {
                Wpf.DoEvents();
                Assert.Equal(32d, select.Height);
                Assert.Equal(14d, select.FontSize);
                select.Size = ElSize.Small;
                Wpf.DoEvents();
                Assert.Equal(24d, select.Height);
                Assert.Equal(12d, select.FontSize);
                select.Size = ElSize.Large;
                Wpf.DoEvents();
                Assert.Equal(40d, select.Height);
                Assert.Equal(16d, select.FontSize);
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
            var select = new ElTimeSelect();
            var window = Wpf.ShowOffscreen(select, 300, 160);
            try
            {
                Wpf.DoEvents();
                select.Value = new TimeSpan(11, 0, 0);
                ((IElFormControl)select).ResetFormValue();
                Assert.Null(select.Value);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }
}
