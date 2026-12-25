using System.Drawing;
using System.Windows.Forms;

namespace ElPlus.WinForms.Tests;

/// <summary>
/// 编辑器字体生命周期回归测试：验证字体参数未变化时重复触发 <c>ApplyTokenMetrics</c>
/// 不会释放仍在被编辑器 <see cref="TextBox"/> 引用的字体（否则绘制占位符时抛
/// <see cref="ArgumentException"/>：Parameter is not valid）。
/// </summary>
public class ElTrackedFontTests
{
    private static void Paint(Control control)
    {
        using var bitmap = new Bitmap(Math.Max(1, control.Width), Math.Max(1, control.Height));
        control.DrawToBitmap(bitmap, new Rectangle(0, 0, bitmap.Width, bitmap.Height));
    }

    /// <summary>断言编辑器当前引用的字体仍可用：字体被释放后访问其属性会抛 ArgumentException。</summary>
    private static void AssertFontAlive(TextBox editor)
    {
        var font = editor.Font;
        Assert.NotNull(font);
        _ = font.Height;
        _ = font.SizeInPoints;
    }

    [Fact]
    public void ElInput_RepeatApplyTokenMetrics_ShouldReuseFontAndNotDisposeLiveReference()
    {
        WinFormsTestHost.Run(() =>
        {
            var input = new ElInput { Placeholder = "请输入内容", Width = 260, Height = 32 };
            using var form = WinFormsTestHost.ShowOffscreen(input, 320, 120);
            var fontAfterCreate = input.Editor.Font;
            Assert.NotNull(fontAfterCreate);

            // 模拟拖动窗口尺寸 / 主题刷新等重复触发路径：字体参数未变，必须复用同一实例。
            for (var i = 0; i < 3; i++)
            {
                input.ControlSize = ElSize.Small;
                input.ControlSize = ElSize.Default;
                Paint(input);
            }

            Assert.Same(fontAfterCreate, input.Editor.Font);
            AssertFontAlive(input.Editor);
        });
    }

    [Fact]
    public void ElInputNumber_RepeatApplyTokenMetrics_ShouldReuseFontAndNotDisposeLiveReference()
    {
        WinFormsTestHost.Run(() =>
        {
            var input = new ElInputNumber { Placeholder = "请输入数值", Width = 220, Height = 32 };
            using var form = WinFormsTestHost.ShowOffscreen(input, 300, 120);
            var fontAfterCreate = input.Editor.Font;
            Assert.NotNull(fontAfterCreate);

            for (var i = 0; i < 3; i++)
            {
                input.ControlSize = ElSize.Small;
                input.ControlSize = ElSize.Default;
                Paint(input);
            }

            Assert.Same(fontAfterCreate, input.Editor.Font);
            AssertFontAlive(input.Editor);
        });
    }

    [Fact]
    public void ElInputTag_RepeatApplyTokenMetrics_ShouldReuseFontAndNotDisposeLiveReference()
    {
        WinFormsTestHost.Run(() =>
        {
            var input = new ElInputTag { Placeholder = "请输入标签", Width = 260, Height = 32 };
            using var form = WinFormsTestHost.ShowOffscreen(input, 320, 120);
            var fontAfterCreate = input.Editor.Font;
            Assert.NotNull(fontAfterCreate);

            for (var i = 0; i < 3; i++)
            {
                input.ControlSize = ElSize.Small;
                input.ControlSize = ElSize.Default;
                Paint(input);
            }

            Assert.Same(fontAfterCreate, input.Editor.Font);
            AssertFontAlive(input.Editor);
        });
    }
}