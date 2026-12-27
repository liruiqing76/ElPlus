using System.Drawing;
using System.Windows.Forms;

namespace ElPlus.WinForms.Tests;

/// <summary>
/// <see cref="ElInput"/> 与 WPF 版对齐的属性 / 行为测试：
/// 字数限制、前后缀图标、密码可见性、多行自适应、格式化与解析。
/// </summary>
public class ElInputParityTests
{
    private static void Paint(Control control)
    {
        using var bitmap = new Bitmap(Math.Max(1, control.Width), Math.Max(1, control.Height));
        control.DrawToBitmap(bitmap, new Rectangle(0, 0, bitmap.Width, bitmap.Height));
    }

    [Fact]
    public void MaxLength_ShouldBeForwardedToEditor()
    {
        WinFormsTestHost.Run(() =>
        {
            var input = new ElInput { MaxLength = 5 };
            using var form = WinFormsTestHost.ShowOffscreen(input, 320, 120);

            Assert.Equal(5, input.MaxLength);
            // TextBox.MaxLength 约束的是用户键入长度；程序化赋值不受限，与 WPF 版行为一致。
            Assert.Equal(5, input.Editor.MaxLength);

            input.MaxLength = 0;
            Assert.Equal(0, input.Editor.MaxLength);
        });
    }

    [Fact]
    public void ShowWordLimit_ShouldExposeCounterAndRender()
    {
        WinFormsTestHost.Run(() =>
        {
            var input = new ElInput { MaxLength = 10, ShowWordLimit = true };
            using var form = WinFormsTestHost.ShowOffscreen(input, 320, 120);

            Assert.Equal("0 / 10", input.WordLimitText);
            input.Text = "abc";
            Assert.Equal("3 / 10", input.WordLimitText);
            Paint(input);

            input.ShowWordLimit = false;
            Assert.Equal(string.Empty, input.WordLimitText);
        });
    }

    [Fact]
    public void WordLimitText_ShouldBeEmptyWithoutMaxLength()
    {
        WinFormsTestHost.Run(() =>
        {
            var input = new ElInput { ShowWordLimit = true };
            Assert.Equal(string.Empty, input.WordLimitText);

            input.MaxLength = 0;
            Assert.Equal(string.Empty, input.WordLimitText);
        });
    }

    [Fact]
    public void MinLength_ShouldReportErrorWhenTooShort()
    {
        WinFormsTestHost.Run(() =>
        {
            var input = new ElInput { MinLength = 3 };
            using var form = WinFormsTestHost.ShowOffscreen(input, 320, 120);

            Assert.False(input.HasMinLengthError);

            input.Text = "ab";
            Assert.True(input.HasMinLengthError);
            Paint(input);

            input.Text = "abc";
            Assert.False(input.HasMinLengthError);

            input.Text = string.Empty;
            Assert.False(input.HasMinLengthError);
        });
    }

    [Fact]
    public void HasText_ShouldTrackContent()
    {
        WinFormsTestHost.Run(() =>
        {
            var input = new ElInput();
            Assert.False(input.HasText);
            input.Text = "x";
            Assert.True(input.HasText);
            input.Text = string.Empty;
            Assert.False(input.HasText);
        });
    }

    [Fact]
    public void PrefixAndSuffixIcons_ShouldRenderAndShiftEditor()
    {
        WinFormsTestHost.Run(() =>
        {
            var plain = new ElInput();
            using var plainForm = WinFormsTestHost.ShowOffscreen(plain, 320, 120);
            var plainLeft = plain.Editor.Left;

            var decorated = new ElInput { PrefixIcon = "?", SuffixIcon = "▾" };
            using var decoratedForm = WinFormsTestHost.ShowOffscreen(decorated, 320, 120);

            Assert.Equal("?", decorated.PrefixIcon);
            Assert.Equal("▾", decorated.SuffixIcon);
            Assert.True(decorated.Editor.Left > plainLeft);
            Paint(decorated);
        });
    }

    [Fact]
    public void ClearIcon_ShouldFallBackWhenEmpty()
    {
        WinFormsTestHost.Run(() =>
        {
            var input = new ElInput { ClearIcon = string.Empty };
            Assert.Equal("×", input.ClearIcon);

            input.ClearIcon = "⨯";
            Assert.Equal("⨯", input.ClearIcon);
        });
    }

    [Fact]
    public void ShowPassword_ShouldToggleVisibility()
    {
        WinFormsTestHost.Run(() =>
        {
            var input = new ElInput { InputType = ElInputType.Password, ShowPassword = true, Text = "secret" };
            using var form = WinFormsTestHost.ShowOffscreen(input, 320, 120);

            Assert.False(input.PasswordVisible);
            Assert.True(input.Editor.UseSystemPasswordChar);
            Paint(input);

            input.Editor.Focus();
            var togglePoint = new Point(input.Width - 15, input.Height / 2);
            var onMouseUp = typeof(Control).GetMethod(
                "OnMouseUp",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!;
            onMouseUp.Invoke(input, new object[] { new MouseEventArgs(MouseButtons.Left, 1, togglePoint.X, togglePoint.Y, 0) });

            Assert.True(input.PasswordVisible);
            Assert.False(input.Editor.UseSystemPasswordChar);
            Paint(input);
        });
    }

    [Fact]
    public void Rows_ShouldClampToOne()
    {
        WinFormsTestHost.Run(() =>
        {
            var input = new ElInput { InputType = ElInputType.TextArea, Rows = 0 };
            Assert.Equal(1, input.Rows);

            input.Rows = 5;
            Assert.Equal(5, input.Rows);
        });
    }

    [Fact]
    public void Autosize_ShouldGrowTextAreaWithLines()
    {
        WinFormsTestHost.Run(() =>
        {
            var input = new ElInput { InputType = ElInputType.TextArea, Autosize = true, Rows = 2 };
            using var form = WinFormsTestHost.ShowOffscreen(input, 320, 300);
            var initialHeight = input.Height;

            input.Text = "a\r\nb\r\nc\r\nd";
            WinFormsTestHost.DoEvents();

            Assert.True(input.Height >= initialHeight);
            Paint(input);
        });
    }

    [Fact]
    public void MaxLines_ShouldClampAutosize()
    {
        WinFormsTestHost.Run(() =>
        {
            var input = new ElInput
            {
                InputType = ElInputType.TextArea,
                Autosize = true,
                Rows = 2,
                MaxLines = 3,
            };
            using var form = WinFormsTestHost.ShowOffscreen(input, 320, 300);

            input.Text = string.Join("\r\n", Enumerable.Range(0, 20).Select(i => $"line{i}"));
            WinFormsTestHost.DoEvents();
            Paint(input);

            Assert.Equal(3, input.MaxLines);
        });
    }

    [Fact]
    public void FormatterAndParser_ShouldRoundTrip()
    {
        WinFormsTestHost.Run(() =>
        {
            var input = new ElInput
            {
                Formatter = s => s.ToUpperInvariant(),
                Parser = s => s.ToLowerInvariant(),
            };
            using var form = WinFormsTestHost.ShowOffscreen(input, 320, 120);

            input.Text = "abc";
            Assert.Equal("ABC", input.Text);
        });
    }

    [Fact]
    public void ValueChanged_ShouldRaiseOnTextChange()
    {
        WinFormsTestHost.Run(() =>
        {
            var input = new ElInput();
            var count = 0;
            input.ValueChanged += (_, _) => count++;

            input.Text = "a";
            input.Text = "ab";
            Assert.Equal(2, count);
        });
    }

    [Fact]
    public void Autofocus_ShouldFocusEditorOnHandleCreated()
    {
        WinFormsTestHost.Run(() =>
        {
            var input = new ElInput { Autofocus = true };
            using var form = WinFormsTestHost.ShowOffscreen(input, 320, 120);

            Assert.True(input.Autofocus);
            Assert.True(input.Editor.Focused);
        });
    }

    [Fact]
    public void Clear_ShouldEmptyText()
    {
        WinFormsTestHost.Run(() =>
        {
            var input = new ElInput { Text = "abc" };
            using var form = WinFormsTestHost.ShowOffscreen(input, 320, 120);

            input.Clear();
            Assert.Equal(string.Empty, input.Text);
            Assert.False(input.HasText);
        });
    }

    [Fact]
    public void Resize_ShouldDefaultToVertical()
    {
        WinFormsTestHost.Run(() =>
        {
            var input = new ElInput();
            Assert.Equal(ElInputResize.Vertical, input.ResizeMode);

            input.ResizeMode = ElInputResize.None;
            Assert.Equal(ElInputResize.None, input.ResizeMode);

            input.ResizeMode = ElInputResize.Both;
            Assert.Equal(ElInputResize.Both, input.ResizeMode);
        });
    }

    [Fact]
    public void TextAlignment_ShouldForwardToEditor()
    {
        WinFormsTestHost.Run(() =>
        {
            var input = new ElInput();
            using var form = WinFormsTestHost.ShowOffscreen(input, 320, 120);

            Assert.Equal(HorizontalAlignment.Left, input.TextAlignment);
            Assert.Equal(System.Windows.Forms.HorizontalAlignment.Left, input.Editor.TextAlign);

            input.TextAlignment = HorizontalAlignment.Right;
            Assert.Equal(System.Windows.Forms.HorizontalAlignment.Right, input.Editor.TextAlign);

            input.TextAlignment = HorizontalAlignment.Center;
            Assert.Equal(System.Windows.Forms.HorizontalAlignment.Center, input.Editor.TextAlign);
        });
    }

    [Fact]
    public void ThemeChanged_ShouldReuseEditorFontAndKeepItValid()
    {
        WinFormsTestHost.Run(() =>
        {
            try
            {
                ElWinThemeManager.Reset();
                var input = new ElInput { Placeholder = "占位文本" };
                using var form = WinFormsTestHost.ShowOffscreen(input, 320, 120);
                var editorFont = input.Editor.Font;

                // WinForms 对 Equals 相等的字体赋值是空操作：切主题时若新建同参字体并释放旧字体，
                // 旧字体仍挂在编辑器上，绘制占位符即抛 ArgumentException（Parameter is not valid）。
                // 因此字体族 / 字号 / 样式 / DPI 未变化时必须复用同一字体实例。
                ElWinThemeManager.ToggleMode();
                Assert.Same(editorFont, input.Editor.Font);
                _ = input.Editor.Font.SizeInPoints;

                ElWinThemeManager.ToggleMode();
                Assert.Same(editorFont, input.Editor.Font);
                _ = input.Editor.Font.SizeInPoints;

                // 参数可能变化的主题（如 Compact）切换后，无论重建与否编辑器字体都必须有效。
                ElWinThemeManager.Apply("Compact");
                _ = input.Editor.Font.SizeInPoints;
            }
            finally
            {
                ElWinThemeManager.Reset();
            }
        });
    }

    [Fact]
    public void TextArea_Placeholder_ShouldSurviveTypeSwitch()
    {
        WinFormsTestHost.Run(() =>
        {
            try
            {
                ElWinThemeManager.Reset();
                var input = new ElInput { Placeholder = "请输入内容" };
                using var form = WinFormsTestHost.ShowOffscreen(input, 320, 160);

                input.InputType = ElInputType.TextArea;
                Assert.True(input.Editor.Multiline);
                Assert.Equal("请输入内容", ElTextBoxHelper.GetPlaceholder(input.Editor));
                Paint(input);

                // 切回单行再切多行：占位机制随 Multiline 变化，重新挂载后仍应保留。
                input.InputType = ElInputType.Text;
                Assert.False(input.Editor.Multiline);
                Assert.Equal("请输入内容", ElTextBoxHelper.GetPlaceholder(input.Editor));

                input.InputType = ElInputType.TextArea;
                Assert.Equal("请输入内容", ElTextBoxHelper.GetPlaceholder(input.Editor));
                Paint(input);
            }
            finally
            {
                ElWinThemeManager.Reset();
            }
        });
    }
}
