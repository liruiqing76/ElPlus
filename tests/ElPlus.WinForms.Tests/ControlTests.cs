using System.Drawing;
using System.Windows.Forms;

namespace ElPlus.WinForms.Tests;

public class ControlTests
{
    [Fact]
    public void Button_ShouldRaiseClickAndApplyTokenHeight()
    {
        WinFormsTestHost.Run(() =>
        {
            try
            {
                ElWinThemeManager.Reset();
                var button = new ElButton { Text = "Primary", Type = ElButtonType.Primary, Width = 100 };
                var clicks = 0;
                button.Click += (_, _) => clicks++;
                using var form = WinFormsTestHost.ShowOffscreen(button);

                var expectedHeight = (int)Math.Round(32 * button.DeviceDpi / 96.0);
                Assert.Equal(expectedHeight, button.Height);

                button.PerformClick();
                Assert.Equal(1, clicks);

                using var bitmap = new Bitmap(button.Width, button.Height);
                button.DrawToBitmap(bitmap, new Rectangle(0, 0, bitmap.Width, bitmap.Height));
                Assert.Equal(bitmap.Width, button.Width);
            }
            finally
            {
                ElWinThemeManager.Reset();
            }
        });
    }

    [Fact]
    public void Button_ShouldRespectSizeTokens()
    {
        WinFormsTestHost.Run(() =>
        {
            try
            {
                ElWinThemeManager.Reset();
                var small = new ElButton { ControlSize = ElSize.Small };
                var large = new ElButton { ControlSize = ElSize.Large };
                using var panel = new Panel();
                panel.Controls.Add(small);
                panel.Controls.Add(large);
                using var form = WinFormsTestHost.ShowOffscreen(panel);

                var scale = small.DeviceDpi / 96.0;
                Assert.Equal((int)Math.Round(24 * scale), small.Height);
                Assert.Equal((int)Math.Round(40 * scale), large.Height);
            }
            finally
            {
                ElWinThemeManager.Reset();
            }
        });
    }

    [Fact]
    public void Tag_ShouldRaiseCloseWhenClickingCloseButton()
    {
        WinFormsTestHost.Run(() =>
        {
            var tag = new ElTag { Text = "Tag", Closable = true, Width = 100 };
            var closed = 0;
            tag.Close += (_, _) => closed++;
            using var form = WinFormsTestHost.ShowOffscreen(tag);
            tag.DrawToBitmap(new Bitmap(tag.Width, tag.Height), new Rectangle(0, 0, tag.Width, tag.Height));

            var closePoint = new Point(tag.Width - 8, tag.Height / 2);
            var onMouseUp = typeof(Control).GetMethod("OnMouseUp", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!;
            onMouseUp.Invoke(tag, new object[] { new MouseEventArgs(MouseButtons.Left, 1, closePoint.X, closePoint.Y, 0) });
            Assert.Equal(1, closed);
        });
    }

    [Fact]
    public void Input_ShouldSyncTextWithNativeEditor()
    {
        WinFormsTestHost.Run(() =>
        {
            try
            {
                ElWinThemeManager.Reset();
                var input = new ElInput { Placeholder = "请输入", Clearable = true, Width = 220 };
                var changed = 0;
                input.TextChanged += (_, _) => changed++;
                using var form = WinFormsTestHost.ShowOffscreen(input);

                input.Text = "hello";
                Assert.Equal("hello", input.Text);
                Assert.Equal("hello", input.Editor.Text);
                Assert.Equal("请输入", input.Placeholder);
                Assert.Equal("请输入", ElTextBoxHelper.GetPlaceholder(input.Editor));
                Assert.True(changed >= 1);

                input.Editor.Text = "world";
                Assert.Equal("world", input.Text);

                input.InputType = ElInputType.Password;
                Assert.True(input.Editor.UseSystemPasswordChar);
                input.InputType = ElInputType.TextArea;
                Assert.True(input.Editor.Multiline);
                input.InputType = ElInputType.Text;
                Assert.False(input.Editor.Multiline);
            }
            finally
            {
                ElWinThemeManager.Reset();
            }
        });
    }

    [Fact]
    public void Input_ShouldNotExposeWpfOrUnexpectedState()
    {
        WinFormsTestHost.Run(() =>
        {
            var input = new ElInput { Readonly = true, IsInvalid = true };
            Assert.True(input.Readonly);
            Assert.True(input.IsInvalid);
            using var form = WinFormsTestHost.ShowOffscreen(input);
            using var bitmap = new Bitmap(input.Width, input.Height);
            input.DrawToBitmap(bitmap, new Rectangle(0, 0, bitmap.Width, bitmap.Height));
            Assert.True(input.Editor.ReadOnly);
        });
    }
}
