using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace ElPlus.Tests;

[Collection("M4")]
public class ElAutoCompleteTests
{
    private static void Type(ElAutoComplete auto, string text)
    {
        var box = (TextBox)auto.Template!.FindName(ElAutoComplete.PartTextBox, auto)!;
        box.Text = text;
        Wpf.DoEvents();
    }

    [Fact]
    public void Defaults_ShouldBeExpected()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var auto = new ElAutoComplete();
            Assert.Equal(string.Empty, auto.Text);
            Assert.Null(auto.Suggestions);
            Assert.Null(auto.DisplayMemberPath);
            Assert.Null(auto.SelectedItem);
            Assert.True(auto.TriggerOnFocus);
            Assert.False(auto.Clearable);
            Assert.False(auto.IsDropDownOpen);
            Assert.False(auto.HasText);
            Assert.Null(auto.Placeholder);
            Assert.Null(auto.Size);
            Assert.Null(auto.FetchSuggestions);
        });
    }

    [Fact]
    public void Template_ShouldApply()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var auto = new ElAutoComplete { Placeholder = "输入城市" };
            var window = Wpf.ShowOffscreen(auto, 320, 160);
            try
            {
                Wpf.DoEvents();
                Assert.NotNull(auto.Template);
                Assert.IsType<Border>(auto.Template!.FindName(ElAutoComplete.PartRoot, auto));
                Assert.IsType<TextBox>(auto.Template.FindName(ElAutoComplete.PartTextBox, auto));
                Assert.IsType<Button>(auto.Template.FindName(ElAutoComplete.PartClear, auto));
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void Typing_ShouldFilterSuggestions_AndPickByKeyboard()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var auto = new ElAutoComplete { Suggestions = new[] { "北京", "上海", "北京朝阳" } };
            var picked = 0;
            auto.SuggestionSelected += (_, _) => picked++;
            var window = Wpf.ShowOffscreen(auto, 320, 200);
            try
            {
                Wpf.DoEvents();
                Type(auto, "北");
                Assert.Equal("北", auto.Text);
                Assert.True(auto.HasText);
                Assert.True(auto.IsDropDownOpen);

                var listBox = M4TestUtil.FindDescendant<ListBox>(window);
                Assert.NotNull(listBox);
                Assert.True(VirtualizingPanel.GetIsVirtualizing(listBox!));
                var labels = listBox!.Items.Cast<ElSelectOption>().Select(o => o.Label).ToArray();
                Assert.Equal(new[] { "北京", "北京朝阳" }, labels);

                listBox.SelectedItem = listBox.Items.Cast<ElSelectOption>().First();
                M4TestUtil.RaiseKey(listBox, Key.Enter);

                Assert.Equal("北京", auto.Text);
                Assert.Equal("北京", auto.SelectedItem);
                Assert.False(auto.IsDropDownOpen);
                Assert.Equal(1, picked);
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
    public void Typing_NoMatch_ShouldCloseDropDown()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var auto = new ElAutoComplete { Suggestions = new[] { "北京", "上海" } };
            var window = Wpf.ShowOffscreen(auto, 320, 200);
            try
            {
                Wpf.DoEvents();
                Type(auto, "北");
                Assert.True(auto.IsDropDownOpen);
                Type(auto, "zzz");
                Assert.False(auto.IsDropDownOpen);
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
    public void FetchSuggestions_ShouldWorkAsynchronously()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var auto = new ElAutoComplete
            {
                FetchSuggestions = async query =>
                {
                    await Task.Delay(15);
                    return new[] { "远程-" + query + "1", "远程-" + query + "2" };
                },
            };
            var window = Wpf.ShowOffscreen(auto, 320, 200);
            try
            {
                Wpf.DoEvents();
                Type(auto, "深");
                M4TestUtil.WaitFor(() => auto.IsDropDownOpen);
                var listBox = M4TestUtil.FindDescendant<ListBox>(window)!;
                Assert.Equal(new[] { "远程-深1", "远程-深2" }, listBox.Items.Cast<ElSelectOption>().Select(o => o.Label).ToArray());

                listBox.SelectedItem = listBox.Items.Cast<ElSelectOption>().First();
                M4TestUtil.RaiseKey(listBox, Key.Enter);
                Assert.Equal("远程-深1", auto.Text);
                Assert.False(auto.IsDropDownOpen);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void DisplayMemberPath_ShouldMapObjects()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var city = new City { Name = "上海", Code = "sh" };
            var auto = new ElAutoComplete
            {
                Suggestions = new[] { city, new City { Name = "深圳", Code = "sz" } },
                DisplayMemberPath = "Name",
            };
            var window = Wpf.ShowOffscreen(auto, 320, 200);
            try
            {
                Wpf.DoEvents();
                Type(auto, "上");
                var listBox = M4TestUtil.FindDescendant<ListBox>(window)!;
                var option = Assert.Single(listBox.Items.Cast<ElSelectOption>());
                Assert.Equal("上海", option.Label);
                listBox.SelectedItem = option;
                M4TestUtil.RaiseKey(listBox, Key.Enter);
                Assert.Equal("上海", auto.Text);
                Assert.Same(city, auto.SelectedItem);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void Escape_ShouldCloseDropDown_AndClearShouldReset()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var auto = new ElAutoComplete { Suggestions = new[] { "北京", "上海" }, Clearable = true };
            var window = Wpf.ShowOffscreen(auto, 320, 200);
            try
            {
                Wpf.DoEvents();
                Type(auto, "北");
                var listBox = M4TestUtil.FindDescendant<ListBox>(window)!;
                M4TestUtil.RaiseKey(listBox, Key.Escape);
                Wpf.DoEvents();
                Assert.False(auto.IsDropDownOpen);

                var clear = (Button)auto.Template!.FindName(ElAutoComplete.PartClear, auto)!;
                Assert.Equal(Visibility.Visible, clear.Visibility);
                M4TestUtil.Click(clear);
                Assert.Equal(string.Empty, auto.Text);
                Assert.False(auto.HasText);
                Assert.Null(auto.SelectedItem);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void ExternalTextChange_ShouldRaiseEventAndSyncBox()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var auto = new ElAutoComplete();
            var changes = 0;
            auto.ValueChanged += (_, _) => changes++;
            var window = Wpf.ShowOffscreen(auto, 320, 160);
            try
            {
                Wpf.DoEvents();
                auto.IsDropDownOpen = false;
                Wpf.DoEvents();
                auto.Text = "手动文本";
                Wpf.DoEvents();
                var box = (TextBox)auto.Template!.FindName(ElAutoComplete.PartTextBox, auto)!;
                Assert.Equal("手动文本", box.Text);
                Assert.True(auto.HasText);
                Assert.True(changes >= 1);
                Assert.False(auto.IsDropDownOpen);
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
            var auto = new ElAutoComplete();
            var window = Wpf.ShowOffscreen(auto, 320, 160);
            try
            {
                Wpf.DoEvents();
                auto.Text = "abc";
                Assert.Equal("abc", ((IElFormControl)auto).GetFormValue());
                ((IElFormControl)auto).ResetFormValue();
                Assert.Equal(string.Empty, auto.Text);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    private sealed class City
    {
        public string Name { get; set; } = string.Empty;

        public string Code { get; set; } = string.Empty;
    }
}
