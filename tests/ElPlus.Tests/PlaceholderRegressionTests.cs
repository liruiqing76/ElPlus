using System.Windows;
using System.Windows.Controls;

namespace ElPlus.Tests;

/// <summary>占位文案在输入文本后必须隐藏（此前的 DataTrigger 绑定在控件内不会随 Text 更新）。</summary>
public class PlaceholderRegressionTests
{
    [Fact]
    public void InputTag_Placeholder_ShouldHideWhenTextPresent()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var control = new ElInputTag { Width = 300 };
            var window = Wpf.ShowOffscreen(control, 320, 80);
            try
            {
                Wpf.DoEvents();
                var placeholder = Assert.IsType<TextBlock>(control.Template!.FindName("PART_Placeholder", control));
                Assert.Equal(Visibility.Visible, placeholder.Visibility);

                control.Text = "abc";
                Wpf.DoEvents();
                Assert.Equal(Visibility.Collapsed, placeholder.Visibility);

                control.Text = string.Empty;
                Wpf.DoEvents();
                Assert.Equal(Visibility.Visible, placeholder.Visibility);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void Mention_Placeholder_ShouldHideWhenTextPresent()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var control = new ElMention { Width = 300 };
            var window = Wpf.ShowOffscreen(control, 320, 80);
            try
            {
                Wpf.DoEvents();
                var placeholder = Assert.IsType<TextBlock>(control.Template!.FindName("PART_Placeholder", control));
                Assert.Equal(Visibility.Visible, placeholder.Visibility);

                control.Text = "abc";
                Wpf.DoEvents();
                Assert.Equal(Visibility.Collapsed, placeholder.Visibility);

                control.Text = string.Empty;
                Wpf.DoEvents();
                Assert.Equal(Visibility.Visible, placeholder.Visibility);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }
}
