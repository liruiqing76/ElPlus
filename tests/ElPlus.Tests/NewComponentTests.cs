using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace ElPlus.Tests;

public class ElKbdTests
{
    [Fact]
    public void Defaults_ShouldBeExpected()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var kbd = new ElKbd();
            Assert.Equal(string.Empty, kbd.Text);
            Assert.Null(kbd.Size);
            Assert.Equal(ElSize.Default, ElSizeScope.GetEffectiveSize(kbd));
        });
    }

    [Fact]
    public void Template_ShouldLoad_AndShowText()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var kbd = new ElKbd { Text = "Ctrl" };
            var window = Wpf.ShowOffscreen(kbd, 160, 60);
            try
            {
                Wpf.DoEvents();
                Assert.NotNull(kbd.Template);
                var root = Assert.IsType<Border>(kbd.Template!.FindName(ElKbd.PartRoot, kbd));
                var text = Assert.IsType<TextBlock>(kbd.Template.FindName(ElKbd.PartText, kbd));
                Assert.Equal("Ctrl", text.Text);
                Assert.Equal(22d, kbd.ActualHeight);
                Assert.Equal(22d, root.ActualHeight);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void Size_ShouldSwitchHeightMetrics_AcrossThreeTiers()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var kbd = new ElKbd { Text = "K" };
            var window = Wpf.ShowOffscreen(kbd, 160, 60);
            try
            {
                Assert.Equal(22d, kbd.Height);
                Assert.Equal(new Thickness(7, 0, 7, 0), kbd.Padding);

                kbd.Size = ElSize.Small;
                Wpf.DoEvents();
                Assert.Equal(18d, kbd.Height);
                Assert.Equal(new Thickness(5, 0, 5, 0), kbd.Padding);

                kbd.Size = ElSize.Large;
                Wpf.DoEvents();
                Assert.Equal(26d, kbd.Height);
                Assert.Equal(new Thickness(9, 0, 9, 0), kbd.Padding);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }
}

public class ElNoticeBarTests
{
    private static Color BrushColor(string key) =>
        ((SolidColorBrush)Application.Current!.FindResource(key)).Color;

    [Fact]
    public void Defaults_ShouldBeExpected()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var bar = new ElNoticeBar();
            Assert.Null(bar.Text);
            Assert.Equal(ElAlertType.Info, bar.Type);
            Assert.True(bar.ShowIcon);
            Assert.False(bar.Closable);
            Assert.Null(bar.Size);
        });
    }

    [Fact]
    public void Template_ShouldLoad_AndExposeParts()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var bar = new ElNoticeBar { Text = "系统将于 22:00 维护", Closable = true };
            var window = Wpf.ShowOffscreen(bar, 420, 80);
            try
            {
                Wpf.DoEvents();
                Assert.NotNull(bar.Template);
                Assert.IsType<Border>(bar.Template!.FindName(ElNoticeBar.PartRoot, bar));
                var icon = Assert.IsType<ElIcon>(bar.Template.FindName(ElNoticeBar.PartIcon, bar));
                var text = Assert.IsType<TextBlock>(bar.Template.FindName(ElNoticeBar.PartText, bar));
                var close = Assert.IsType<Button>(bar.Template.FindName(ElNoticeBar.PartClose, bar));
                Assert.Equal("系统将于 22:00 维护", text.Text);
                Assert.Equal(Visibility.Visible, icon.Visibility);
                Assert.Equal(Visibility.Visible, close.Visibility);
                Assert.Equal(32d, bar.ActualHeight);
                Assert.Equal(14d, close.ActualWidth);
                var closeX = close.TranslatePoint(new Point(0, 0), bar).X;
                var closeIcon = M4TestUtil.FindDescendant<ElIcon>(close);
                Assert.NotNull(closeIcon);
                Assert.True(closeX > 300, $"closeX={closeX}");
                Assert.Equal(12d, closeIcon!.ActualWidth);
                Assert.Equal(BrushColor("ElBrushInfo"), ((SolidColorBrush)closeIcon.Foreground).Color);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void Close_ShouldRaiseEvent_AndCollapseSelf()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var bar = new ElNoticeBar { Text = "可关闭公告", Closable = true };
            var closed = 0;
            bar.Close += (_, _) => closed++;
            var window = Wpf.ShowOffscreen(bar, 420, 80);
            try
            {
                Wpf.DoEvents();
                var close = Assert.IsType<Button>(bar.Template!.FindName(ElNoticeBar.PartClose, bar));
                close.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent));
                Wpf.DoEvents();
                Assert.Equal(1, closed);
                Assert.Equal(Visibility.Collapsed, bar.Visibility);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void Type_ShouldMapSemanticBrushes_AndFollowThemeSwitch()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var app = Application.Current!;
            var bar = new ElNoticeBar { Text = "公告" };
            var window = Wpf.ShowOffscreen(bar, 420, 80);
            try
            {
                Wpf.DoEvents();
                var root = Assert.IsType<Border>(bar.Template!.FindName(ElNoticeBar.PartRoot, bar));
                Assert.Equal(BrushColor("ElBrushInfoLight9"), ((SolidColorBrush)root.Background).Color);
                Assert.Equal(BrushColor("ElBrushInfoLight8"), ((SolidColorBrush)root.BorderBrush).Color);
                Assert.Equal(BrushColor("ElBrushInfo"), ((SolidColorBrush)bar.Foreground).Color);

                bar.Type = ElAlertType.Warning;
                Wpf.DoEvents();
                Assert.Equal(BrushColor("ElBrushWarningLight9"), ((SolidColorBrush)root.Background).Color);
                Assert.Equal(BrushColor("ElBrushWarningLight8"), ((SolidColorBrush)root.BorderBrush).Color);
                Assert.Equal(BrushColor("ElBrushWarning"), ((SolidColorBrush)bar.Foreground).Color);

                bar.Type = ElAlertType.Error;
                Wpf.DoEvents();
                Assert.Equal(BrushColor("ElBrushDangerLight9"), ((SolidColorBrush)root.Background).Color);

                bar.Type = ElAlertType.Success;
                ElTheme.SetMode(ElThemeMode.Dark);
                Wpf.DoEvents();
                Assert.Equal(BrushColor("ElBrushSuccessLight9"), ((SolidColorBrush)root.Background).Color);
                Assert.Equal(BrushColor("ElBrushSuccess"), ((SolidColorBrush)bar.Foreground).Color);
            }
            finally
            {
                window.Close();
                ElTheme.Apply(app, ElThemeMode.Light, ElPalette.DefaultPrimary);
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void SizeAndFlags_ShouldDriveLayoutAndVisibility()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var bar = new ElNoticeBar { Text = "公告", ShowIcon = false };
            var window = Wpf.ShowOffscreen(bar, 420, 80);
            try
            {
                Wpf.DoEvents();
                var icon = Assert.IsType<ElIcon>(bar.Template!.FindName(ElNoticeBar.PartIcon, bar));
                var close = Assert.IsType<Button>(bar.Template.FindName(ElNoticeBar.PartClose, bar));
                Assert.Equal(Visibility.Collapsed, icon.Visibility);
                Assert.Equal(Visibility.Collapsed, close.Visibility);

                bar.ShowIcon = true;
                bar.Closable = true;
                Wpf.DoEvents();
                Assert.Equal(Visibility.Visible, icon.Visibility);
                Assert.Equal(Visibility.Visible, close.Visibility);

                bar.Size = ElSize.Small;
                Wpf.DoEvents();
                Assert.Equal(24d, bar.Height);
                Assert.Equal(new Thickness(10, 0, 10, 0), bar.Padding);

                bar.Size = ElSize.Large;
                Wpf.DoEvents();
                Assert.Equal(40d, bar.Height);
                Assert.Equal(new Thickness(18, 0, 18, 0), bar.Padding);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }
}

public class ElPinBoxTests
{
    [Fact]
    public void Defaults_ShouldBeExpected()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var box = new ElPinBox();
            Assert.Equal(6, box.Length);
            Assert.Equal(string.Empty, box.Value);
            Assert.False(box.Mask);
            Assert.Null(box.Size);
            Assert.Equal(6, box.Cells.Count);
            Assert.True(box.Cells[0].IsActive);
            Assert.All(box.Cells, cell => Assert.False(cell.IsFilled));
        });
    }

    [Fact]
    public void Template_ShouldLoad_AndRenderCells()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var box = new ElPinBox { Length = 4 };
            var window = Wpf.ShowOffscreen(box, 320, 80);
            try
            {
                Wpf.DoEvents();
                Assert.NotNull(box.Template);
                Assert.IsType<ItemsControl>(box.Template!.FindName("PART_Cells", box));
                var cells = M4TestUtil.FindDescendants<Border>(box).Where(b => b.Name == "Cell").ToList();
                Assert.Equal(4, cells.Count);
                Assert.Equal(40d, cells[0].Width);
                Assert.Equal(32d, cells[0].Height);

                box.InputText("12");
                Wpf.DoEvents();
                var digits = M4TestUtil.FindDescendants<TextBlock>(box).Where(t => t.Name == "Digit").Select(t => t.Text).ToArray();
                Assert.Equal(new[] { "1", "2", "", "" }, digits);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void InputText_ShouldSanitizeAndRaiseEvents()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var box = new ElPinBox { Length = 4 };
            var changed = 0;
            var completed = 0;
            box.ValueChanged += (_, _) => changed++;
            box.Completed += (_, _) => completed++;

            box.InputText("a1b2");
            Assert.Equal("12", box.Value);
            Assert.Equal(1, changed);
            Assert.Equal(0, completed);

            box.InputText("34567");
            Assert.Equal("1234", box.Value);
            Assert.Equal(2, changed);
            Assert.Equal(1, completed);

            // 非数字文本不应触发变化
            box.InputText("abc");
            Assert.Equal("1234", box.Value);
            Assert.Equal(2, changed);

            // 外部赋值同样规范化（去非数字并截断）
            box.Value = "9x8y7z6w5";
            Assert.Equal("9876", box.Value);
            Assert.Equal(3, changed);

            // 剪贴板粘贴仅保留数字并按活动格写入
            box.Value = "12";
            for (var attempt = 0; attempt < 20; attempt++)
            {
                try
                {
                    Clipboard.SetText("a8b9");
                    if (Clipboard.GetText() == "a8b9")
                    {
                        break;
                    }
                }
                catch (Exception)
                {
                    // 剪贴板可能被其他进程短暂占用，稍后重试
                }

                Wpf.DoEvents();
                Thread.Sleep(25);
            }

            Assert.True(box.PasteFromClipboard());
            Assert.Equal("1289", box.Value);
        });
    }

    [Fact]
    public void Keyboard_ShouldBackspaceMoveAndReplaceDigits()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var box = new ElPinBox { Length = 6, Value = "123456" };
            var window = Wpf.ShowOffscreen(box, 360, 80);
            try
            {
                box.Focus();
                Wpf.DoEvents();

                M4TestUtil.RaiseKey(box, Key.Back);
                Assert.Equal("12345", box.Value);

                M4TestUtil.RaiseKey(box, Key.Left);
                box.InputText("9");
                Assert.Equal("12349", box.Value);

                M4TestUtil.RaiseKey(box, Key.Home);
                box.InputText("8");
                Assert.Equal("82349", box.Value);

                M4TestUtil.RaiseKey(box, Key.Delete);
                Assert.Equal("8349", box.Value);

                M4TestUtil.RaiseKey(box, Key.End);
                box.InputText("7");
                Assert.Equal("83497", box.Value);

                // 活动格在中间时退格删除活动格字符，而不是固定删末尾
                M4TestUtil.RaiseKey(box, Key.Home);
                M4TestUtil.RaiseKey(box, Key.Right);
                M4TestUtil.RaiseKey(box, Key.Back);
                Assert.Equal("8497", box.Value);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void MaskLengthAndSize_ShouldUpdateCells()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var box = new ElPinBox { Length = 5, Value = "12345" };
            var window = Wpf.ShowOffscreen(box, 420, 100);
            try
            {
                Wpf.DoEvents();
                Assert.Equal(5, box.Cells.Count);
                Assert.True(box.Cells[4].IsActive);
                Assert.Equal("1", box.Cells[0].DisplayText);

                box.Mask = true;
                Wpf.DoEvents();
                Assert.Equal("●", box.Cells[0].DisplayText);
                Assert.Equal("12345", box.Value);

                box.Length = 3;
                Wpf.DoEvents();
                Assert.Equal("123", box.Value);
                Assert.Equal(3, box.Cells.Count);

                box.Size = ElSize.Small;
                Wpf.DoEvents();
                var cell = M4TestUtil.FindDescendants<Border>(box).First(b => b.Name == "Cell");
                Assert.Equal(32d, cell.Width);
                Assert.Equal(24d, cell.Height);

                box.Size = ElSize.Large;
                Wpf.DoEvents();
                Assert.Equal(48d, cell.Width);
                Assert.Equal(40d, cell.Height);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }
}
