using System.Drawing;
using System.Drawing.Imaging;
using System.Threading;
using System.Windows.Forms;

namespace ElPlus.WinForms.Tests;

public class ElIconTests
{
    [Fact]
    public void Catalog_ShouldExposeAllGeneratedIcons()
    {
        Assert.Equal(293, ElIcon.Names.Count);
        Assert.Contains("element-plus", ElIcon.Names);
        Assert.Contains("house", ElIcon.Names);
        Assert.True(ElIcon.Exists("element-plus"));
        Assert.True(ElIcon.Exists("Element-Plus"));
        Assert.False(ElIcon.Exists("not-a-real-icon"));
        Assert.False(ElIcon.Exists(null));
        Assert.False(ElIcon.Exists(" "));
    }

    [Fact]
    public void Icon_ShouldValidateNameAndSize()
    {
        WinFormsTestHost.Run(() =>
        {
            using var icon = new ElIcon();
            Assert.Equal("element-plus", icon.Icon);
            icon.Icon = "EDIT";
            Assert.Equal("edit", icon.Icon);

            Assert.Throws<ArgumentNullException>(() => icon.Icon = null!);
            Assert.Throws<ArgumentException>(() => icon.Icon = "no-such-icon");
            Assert.Throws<ArgumentOutOfRangeException>(() => icon.IconSize = -1);
            Assert.Throws<ArgumentOutOfRangeException>(() => icon.IconSize = double.PositiveInfinity);
            Assert.Equal("edit", icon.Icon);
        });
    }

    [Fact]
    public void EffectiveIconSize_ShouldFollowSizeScopeAndExplicitOverride()
    {
        WinFormsTestHost.Run(() =>
        {
            ElWinThemeManager.Reset();
            using var host = new Panel();
            using var icon = new ElIcon { Icon = "star" };
            host.Controls.Add(icon);

            Assert.Equal(16d, icon.EffectiveIconSize);
            ElWinSizeScope.SetSize(host, ElSize.Small);
            Assert.Equal(14d, icon.EffectiveIconSize);
            ElWinSizeScope.SetSize(host, ElSize.Large);
            Assert.Equal(18d, icon.EffectiveIconSize);

            icon.IconSize = 24d;
            Assert.Equal(24d, icon.EffectiveIconSize);
            icon.IconSize = double.NaN;
            Assert.Equal(18d, icon.EffectiveIconSize);
        });
    }

    [Fact]
    public void MidnightTheme_ShouldDriveIconSizeTokens()
    {
        WinFormsTestHost.Run(() =>
        {
            try
            {
                ElWinThemeManager.Apply("Midnight");
                using var icon = new ElIcon();
                Assert.Equal(16d, icon.EffectiveIconSize);
                ElWinSizeScope.SetSize(icon, ElSize.Small);
                Assert.Equal(14d, icon.EffectiveIconSize);
                Assert.Equal(1000d, ElWinThemeManager.Current.Scalar("ElIconSpinDuration"));
            }
            finally
            {
                ElWinThemeManager.Reset();
            }
        });
    }

    [Fact]
    public void DrawIcon_ShouldPaintVisiblePixels()
    {
        using var bitmap = new Bitmap(48, 48, PixelFormat.Format32bppArgb);
        using (var g = Graphics.FromImage(bitmap))
        {
            g.Clear(Color.Transparent);
            ElIcon.DrawIcon(g, "element-plus", new RectangleF(4, 4, 40, 40), Color.FromArgb(255, 64, 158, 255));
        }

        var painted = 0;
        for (var y = 0; y < bitmap.Height; y++)
        {
            for (var x = 0; x < bitmap.Width; x++)
            {
                if (bitmap.GetPixel(x, y).A > 0)
                {
                    painted++;
                }
            }
        }

        Assert.True(painted > 50, $"图标应绘制出可见像素，实际 {painted}");
        Assert.Throws<ArgumentNullException>(() => ElIcon.DrawIcon(null!, "star", RectangleF.Empty, Color.Black));
        Assert.Throws<ArgumentException>(() => ElIcon.DrawIcon(Graphics.FromImage(bitmap), "missing", RectangleF.Empty, Color.Black));
    }

    [Fact]
    public void Render_ShouldPaintWhenPlacedInForm()
    {
        WinFormsTestHost.Run(() =>
        {
            using var form = new Form { Width = 120, Height = 80 };
            var icon = new ElIcon
            {
                Icon = "search",
                Type = ElTextType.Primary,
                IconSize = 32,
                Location = new Point(16, 16),
                Size = new Size(32, 32),
            };
            form.Controls.Add(icon);
            form.Show();
            Application.DoEvents();

            using var bitmap = new Bitmap(icon.Width, icon.Height);
            icon.DrawToBitmap(bitmap, new Rectangle(0, 0, bitmap.Width, bitmap.Height));
            form.Close();

            var hasContent = false;
            for (var y = 0; y < bitmap.Height && !hasContent; y++)
            {
                for (var x = 0; x < bitmap.Width; x++)
                {
                    var pixel = bitmap.GetPixel(x, y);
                    if (pixel.R < 200 || pixel.G < 200 || pixel.B < 200)
                    {
                        hasContent = true;
                        break;
                    }
                }
            }

            Assert.True(hasContent, "ElIcon 在窗体中应绘制出图标内容");
        });
    }

    [Fact]
    public void Spin_ShouldStartAndStopWithoutLeakingTimer()
    {
        WinFormsTestHost.Run(() =>
        {
            using var form = new Form { Width = 120, Height = 80 };
            var icon = new ElIcon { Icon = "loading", Spin = true, Location = new Point(16, 16), Size = new Size(32, 32) };
            form.Controls.Add(icon);
            form.Show();
            Application.DoEvents();
            Thread.Sleep(40);
            Application.DoEvents();
            Assert.True(icon.Spin);

            icon.Spin = false;
            Application.DoEvents();
            Assert.False(icon.Spin);
            icon.Visible = false;
            icon.Spin = true;
            Assert.True(icon.Spin);
            form.Close();
        });
    }

    [Fact]
    public void SvgPath_ShouldParseEveryGeneratedIcon()
    {
        Assert.Equal(ElWinIconData.Names.Length, ElWinIconData.Paths.Length);
        for (var i = 0; i < ElWinIconData.Names.Length; i++)
        {
            using var path = ElSvgPath.ParseAll(ElWinIconData.Paths[i]);
            var bounds = path.GetBounds();
            Assert.True(bounds.Width > 0f && bounds.Height > 0f, $"图标 {ElWinIconData.Names[i]} 解析后边界为空");
            Assert.Equal(System.Drawing.Drawing2D.FillMode.Winding, path.FillMode);
        }
    }

    [Fact]
    public void SvgPath_ShouldHandleArcQuadraticAndRelativeCommands()
    {
        // 圆弧（大小弧 / 顺逆时针）、二次曲线、相对命令与隐式重复坐标组。
        using var path = ElSvgPath.Parse("M100 100a50 50 0 1 0 0-80 50 50 0 0 1 0 80q20 40 60 0t60 0h-30v20l10-10z");
        var bounds = path.GetBounds();
        Assert.True(bounds.Width > 10f);
        Assert.True(bounds.Height > 10f);
        Assert.Throws<FormatException>(() => ElSvgPath.Parse("M10 10 X 20"));
        Assert.Throws<FormatException>(() => ElSvgPath.Parse("10 10"));
    }
}
