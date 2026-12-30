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

    /// <summary>断言控件当前引用的字体仍可用：字体被释放后访问其属性会抛 ArgumentException。</summary>
    private static void AssertFontAlive(Control control)
    {
        var font = control.Font;
        Assert.NotNull(font);
        _ = font.Height;
        _ = font.SizeInPoints;
    }

    [Fact]
    public void ElWinTheme_GetFont_ShouldCacheAndKeepSharedFontAliveAcrossThemes()
    {
        var spec = ElWinThemeManager.CurrentSpec;
        var a = new ElWinTheme(spec);
        var first = a.GetFont(37.5f, FontStyle.Regular, 1f);
        Assert.Same(first, a.GetFont(37.5f, FontStyle.Regular, 1f));

        // 同字体参数跨主题共享实例并引用计数：释放旧主题不得让新主题仍引用的字体失效
        var b = new ElWinTheme(spec);
        var shared = b.GetFont(37.5f, FontStyle.Regular, 1f);
        Assert.Same(first, shared);
        a.Dispose();
        Assert.Equal(37.5f, shared.Size);
        _ = shared.Height;

        b.Dispose();
        var c = new ElWinTheme(spec);
        try
        {
            var fresh = c.GetFont(37.5f, FontStyle.Regular, 1f);
            Assert.NotSame(first, fresh);
        }
        finally
        {
            c.Dispose();
        }
    }

    [Fact]
    public void ElControlBase_InitialFont_ShouldUseThemeTokensAndFollowThemeChange()
    {
        WinFormsTestHost.Run(() =>
        {
            try
            {
                ElWinThemeManager.Reset();
                var button = new ElButton();
                var scale = button.DeviceDpi <= 0 ? 1f : button.DeviceDpi / 96f;
                var theme = ElWinThemeManager.Current;
                var expected = theme.GetFont((float)theme.Scalar(ElTokenKeys.FontSizeBase), FontStyle.Regular, scale);
                Assert.Same(expected, button.Font);

                ElWinThemeManager.SetMode(ElThemeMode.Dark);
                var darkTheme = ElWinThemeManager.Current;
                var darkExpected = darkTheme.GetFont((float)darkTheme.Scalar(ElTokenKeys.FontSizeBase), FontStyle.Regular, scale);
                // WinForms 的 Control.Font setter 对「相等」字体的赋值是空操作：保留等价实例即可（旧实例仍可用、未被释放）。
                Assert.Equal(darkExpected.Name, button.Font.Name);
                Assert.Equal(darkExpected.Size, button.Font.Size);
                AssertFontAlive(button);
                button.Dispose();
            }
            finally
            {
                ElWinThemeManager.Reset();
            }
        });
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

    [Fact]
    public void WinFormsControls_DpiChange_ShouldRefreshMetricsAndKeepFontsAlive()
    {
        WinFormsTestHost.Run(() =>
        {
            try
            {
                ElWinThemeManager.Reset();
                using var probe = new DpiProbeControl();
                var sizeCallbacks = probe.SizeCallbackCount;
                probe.SimulateDpiChanged();
                Assert.Equal(sizeCallbacks + 1, probe.SizeCallbackCount);
                AssertFontAlive(probe);

                using var rich = new RichTextDpiProbe { Width = 240, Height = 100, Text = "文本" };
                rich.SimulateDpiChanged();
                AssertFontAlive(rich);

                using var markdown = new MarkdownDpiProbe { Width = 240, Height = 100, Source = "# 标题" };
                markdown.SimulateDpiChanged();
                AssertFontAlive(markdown);
            }
            finally
            {
                ElWinThemeManager.Reset();
            }
        });
    }

    [Fact]
    public void ElWinTheme_FontFamilyList_ShouldResolveInstalledFamilyInsteadOfGdiFallback()
    {
        var spec = ElThemeSpec.Create("FontListProbe", ElThemeMode.Light)
            .WithFontFamily("__ElPlusMissingFont__, Segoe UI, Arial");
        using var theme = new ElWinTheme(spec);
        using var font = theme.CreateFont(12f, FontStyle.Regular, 1f);
        Assert.NotEqual(FontFamily.GenericSansSerif.Name, font.Name);
        Assert.Equal("Segoe UI", font.Name);
    }

    [Fact]
    public void ElWinTheme_PooledFont_ShouldShareInstanceWhenDifferentListsResolveToSameFamily()
    {
        var specA = ElThemeSpec.Create("FontProbeA", ElThemeMode.Light)
            .WithFontFamily("__ElPlusMissingFontA__");
        var specB = ElThemeSpec.Create("FontProbeB", ElThemeMode.Light)
            .WithFontFamily("__ElPlusMissingFontB__");
        var a = new ElWinTheme(specA);
        var b = new ElWinTheme(specB);
        try
        {
            var first = a.GetFont(37.5f, FontStyle.Regular, 1f);
            var second = b.GetFont(37.5f, FontStyle.Regular, 1f);
            Assert.Same(first, second);
            a.Dispose();
            Assert.Equal(37.5f, second.Size);
            _ = second.Height;
        }
        finally
        {
            b.Dispose();
        }
    }

    [Fact]
    public void ThemeSwitchToDifferentFontFamily_ShouldKeepPlaceholderTextBoxFontAlive()
    {
        WinFormsTestHost.Run(() =>
        {
            try
            {
                ElWinThemeManager.Reset();
                var input = new ElInput { Placeholder = "切换主题占位", Width = 260, Height = 32 };
                using var form = WinFormsTestHost.ShowOffscreen(input, 320, 120);
                Paint(input);
                AssertFontAlive(input);
                AssertFontAlive(input.Editor);

                foreach (var theme in new[] { "Dark", "Fluent", "Compact", "Fluent", "Light" })
                {
                    ElWinThemeManager.Apply(theme);
                    Paint(input);
                    AssertFontAlive(input);
                    AssertFontAlive(input.Editor);
                }
            }
            finally
            {
                ElWinThemeManager.Reset();
            }
        });
    }

    private sealed class DpiProbeControl : ElControlBase
    {
        public int SizeCallbackCount { get; private set; }

        protected override void Render(Graphics g, ElWinTheme theme, RectangleF bounds)
        {
        }

        protected override void OnControlSizeChanged()
        {
            base.OnControlSizeChanged();
            SizeCallbackCount++;
        }

        public void SimulateDpiChanged() => OnDpiChangedAfterParent(EventArgs.Empty);
    }

    private sealed class RichTextDpiProbe : ElRichText
    {
        public void SimulateDpiChanged() => OnDpiChangedAfterParent(EventArgs.Empty);
    }

    private sealed class MarkdownDpiProbe : ElMarkdown
    {
        public void SimulateDpiChanged() => OnDpiChangedAfterParent(EventArgs.Empty);
    }
}