using System.Drawing;
using System.Reflection;
using System.Threading;
using System.Windows.Forms;

namespace ElPlus.WinForms.Tests;

public class NewComponentTests
{
    [Fact]
    public void Kbd_ShouldMeasureByTextAndSizeTier()
    {
        WinFormsTestHost.Run(() =>
        {
            try
            {
                ElWinThemeManager.Reset();
                var small = new ElKbd { Text = "Ctrl", ControlSize = ElSize.Small };
                var large = new ElKbd { Text = "Ctrl", ControlSize = ElSize.Large };
                using var panel = new Panel { Width = 400, Height = 200 };
                panel.Controls.Add(small);
                panel.Controls.Add(large);
                using var form = WinFormsTestHost.ShowOffscreen(panel);

                var scale = small.DeviceDpi / 96.0;
                Assert.Equal((int)Math.Round(18 * scale), small.Height);
                Assert.Equal((int)Math.Round(26 * scale), large.Height);
                Assert.True(small.Width >= (int)Math.Round(20 * scale));

                var preferredBefore = large.Width;
                large.Text = "LeftCtrl+Shift";
                Assert.True(large.Width > preferredBefore);
                Assert.True(large.GetPreferredSize(Size.Empty).Width >= large.Width);

                using var bitmap = new Bitmap(small.Width, small.Height);
                small.DrawToBitmap(bitmap, new Rectangle(0, 0, bitmap.Width, bitmap.Height));
            }
            finally
            {
                ElWinThemeManager.Reset();
            }
        });
    }

    [Fact]
    public void NoticeBar_ShouldDefaultsApplyHeightAndClose()
    {
        WinFormsTestHost.Run(() =>
        {
            try
            {
                ElWinThemeManager.Reset();
                var bar = new ElNoticeBar { Text = "公告", Width = 360, Closable = true };
                Assert.Equal(ElAlertType.Info, bar.Type);
                Assert.True(bar.ShowIcon);
                Assert.True(bar.Closable);

                var closed = 0;
                bar.Close += (_, _) => closed++;
                using var form = WinFormsTestHost.ShowOffscreen(bar);

                var scale = bar.DeviceDpi / 96.0;
                Assert.Equal((int)Math.Round(32 * scale), bar.Height);

                using (var bitmap = new Bitmap(bar.Width, bar.Height))
                {
                    bar.DrawToBitmap(bitmap, new Rectangle(0, 0, bitmap.Width, bitmap.Height));
                }

                var closePoint = new Point(bar.Width - (int)Math.Round(16 * scale), bar.Height / 2);
                var onMouseUp = typeof(Control).GetMethod("OnMouseUp", BindingFlags.Instance | BindingFlags.NonPublic)!;
                onMouseUp.Invoke(bar, new object[] { new MouseEventArgs(MouseButtons.Left, 1, closePoint.X, closePoint.Y, 0) });
                Assert.Equal(1, closed);
                Assert.False(bar.Visible);

                bar.Type = ElAlertType.Warning;
                bar.ControlSize = ElSize.Large;
                Assert.Equal(ElAlertType.Warning, bar.Type);
                Assert.Equal((int)Math.Round(40 * scale), bar.Height);
            }
            finally
            {
                ElWinThemeManager.Reset();
            }
        });
    }

    [Fact]
    public void PinBox_ShouldSanitizeInputAndRaiseEvents()
    {
        WinFormsTestHost.Run(() =>
        {
            try
            {
                ElWinThemeManager.Reset();
                var box = new ElPinBox { Length = 4, Width = 240 };
                var changed = 0;
                var completed = 0;
                box.ValueChanged += (_, _) => changed++;
                box.Completed += (_, _) => completed++;
                using var form = WinFormsTestHost.ShowOffscreen(box);

                var scale = box.DeviceDpi / 96.0;
                Assert.Equal((int)Math.Round(32 * scale), box.Height);

                box.InputText("a1b2");
                Assert.Equal("12", box.Value);
                Assert.Equal(1, changed);
                Assert.Equal(0, completed);

                box.InputText("345");
                Assert.Equal("1234", box.Value);
                Assert.Equal(2, changed);
                Assert.Equal(1, completed);

                box.InputText("xyz");
                Assert.Equal("1234", box.Value);

                box.Value = "9x8y7z6w5";
                Assert.Equal("9876", box.Value);

                for (var attempt = 0; attempt < 20; attempt++)
                {
                    try
                    {
                        System.Windows.Forms.Clipboard.SetText("a8b9");
                        if (System.Windows.Forms.Clipboard.GetText() == "a8b9")
                        {
                            break;
                        }
                    }
                    catch (Exception)
                    {
                        // 剪贴板可能被其他进程短暂占用，稍后重试
                    }

                    WinFormsTestHost.DoEvents();
                    Thread.Sleep(25);
                }

                box.Value = "12";
                Assert.True(box.PasteFromClipboard());
                Assert.Equal("1289", box.Value);

                using (var bitmap = new Bitmap(box.Width, box.Height))
                {
                    box.DrawToBitmap(bitmap, new Rectangle(0, 0, bitmap.Width, bitmap.Height));
                }
            }
            finally
            {
                ElWinThemeManager.Reset();
            }
        });
    }

    [Fact]
    public void PinBox_ShouldHandleKeyboardAndMaskAndLength()
    {
        WinFormsTestHost.Run(() =>
        {
            try
            {
                ElWinThemeManager.Reset();
                var box = new ElPinBox { Length = 6, Value = "123456", Width = 360 };
                using var form = WinFormsTestHost.ShowOffscreen(box);
                var onKeyDown = typeof(ElPinBox).GetMethod("OnKeyDown", BindingFlags.Instance | BindingFlags.NonPublic)!;
                void Press(Keys key) => onKeyDown.Invoke(box, new object[] { new KeyEventArgs(key) });

                Press(Keys.Back);
                Assert.Equal("12345", box.Value);

                Press(Keys.Left);
                box.InputText("9");
                Assert.Equal("12349", box.Value);

                Press(Keys.Home);
                box.InputText("8");
                Assert.Equal("82349", box.Value);

                Press(Keys.Delete);
                Assert.Equal("8349", box.Value);

                Press(Keys.End);
                box.InputText("7");
                Assert.Equal("83497", box.Value);

                box.Mask = true;
                Assert.Equal("83497", box.Value);
                using (var bitmap = new Bitmap(box.Width, box.Height))
                {
                    box.DrawToBitmap(bitmap, new Rectangle(0, 0, bitmap.Width, bitmap.Height));
                }

                box.Length = 3;
                Assert.Equal("834", box.Value);

                Press(Keys.Home);
                Press(Keys.Right);
                Press(Keys.Back);
                Assert.Equal("84", box.Value);

                box.ControlSize = ElSize.Small;
                Assert.True(box.Height < (int)Math.Round(32 * box.DeviceDpi / 96.0));
            }
            finally
            {
                ElWinThemeManager.Reset();
            }
        });
    }
}
