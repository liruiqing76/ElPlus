using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace ElPlus.Tests;
public class ElImageCropperTests
{
    [Fact]
    public void Crop_ShouldReturnCroppedBitmap()
    {
        Wpf.Run(() =>
        {
            var bmp = new RenderTargetBitmap(100, 80, 96, 96, PixelFormats.Pbgra32);
            var c = new ElImageCropper { Source = bmp, CropRect = new Int32Rect(10, 10, 40, 20) };
            var result = c.Crop();
            Assert.NotNull(result);
            Assert.Equal(40, result!.PixelWidth);
            Assert.Equal(20, result.PixelHeight);
        });
    }

    [Fact]
    public void Properties_ShouldClampAndTemplateShouldLoadParts()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var c = new ElImageCropper();
            Assert.Equal(0d, c.AspectRatio);
            Assert.Equal(1d, c.Zoom);
            c.AspectRatio = -1d;
            Assert.Equal(0d, c.AspectRatio);
            c.AspectRatio = double.NaN;
            Assert.Equal(0d, c.AspectRatio);
            c.Zoom = 0d;
            Assert.Equal(1d, c.Zoom);
            c.Zoom = 99d;
            Assert.Equal(8d, c.Zoom);
            c.Zoom = double.NaN;
            Assert.Equal(1d, c.Zoom);

            var bmp = new RenderTargetBitmap(100, 80, 96, 96, PixelFormats.Pbgra32);
            c.Source = bmp;
            c.Visibility = Visibility.Visible;
            var window = Wpf.ShowOffscreen(c, 320, 200);
            try
            {
                c.ApplyTemplate();
                Wpf.DoEvents();
                Assert.NotNull(c.Template);
                Assert.NotNull(c.Template!.FindName(ElImageCropper.PartRoot, c));
                Assert.NotNull(c.Template.FindName(ElImageCropper.PartImage, c));
                Assert.NotNull(c.Template.FindName(ElImageCropper.PartCropRect, c));
                Assert.NotNull(c.Template.FindName("PART_MaskTop", c));
                Assert.NotNull(c.Template.FindName("PART_MaskBottom", c));
                Assert.NotNull(c.Template.FindName("PART_MaskLeft", c));
                Assert.NotNull(c.Template.FindName("PART_MaskRight", c));
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void Interaction_ShouldMoveResizeAndRespectAspectRatio()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var bmp = new RenderTargetBitmap(100, 80, 96, 96, PixelFormats.Pbgra32);
            var c = new ElImageCropper
            {
                Source = bmp,
                CropRect = new Int32Rect(10, 10, 40, 40),
                Visibility = Visibility.Visible,
            };
            var window = Wpf.ShowOffscreen(c, 320, 200);
            try
            {
                c.ApplyTemplate();
                Wpf.DoEvents();
                var display = c.GetImageDisplayRect();
                Assert.True(display.Width > 100, $"显示宽度应可用，实际 {display.Width}");
                var sx = display.Width / 100d;
                var sy = display.Height / 80d;
                var left = display.X + 10 * sx;
                var top = display.Y + 10 * sy;
                var right = display.X + 50 * sx;
                var bottom = display.Y + 50 * sy;
                var center = new Point((left + right) / 2, (top + bottom) / 2);

                Assert.Equal(ElCropHandle.Move, c.HitTestHandle(center));
                Assert.Equal(ElCropHandle.NW, c.HitTestHandle(new Point(left, top)));
                Assert.Equal(ElCropHandle.NE, c.HitTestHandle(new Point(right, top)));
                Assert.Equal(ElCropHandle.SW, c.HitTestHandle(new Point(left, bottom)));
                Assert.Equal(ElCropHandle.SE, c.HitTestHandle(new Point(right, bottom)));
                Assert.Equal(ElCropHandle.N, c.HitTestHandle(new Point(center.X, top)));
                Assert.Equal(ElCropHandle.S, c.HitTestHandle(new Point(center.X, bottom)));
                Assert.Equal(ElCropHandle.W, c.HitTestHandle(new Point(left, center.Y)));
                Assert.Equal(ElCropHandle.E, c.HitTestHandle(new Point(right, center.Y)));
                Assert.Equal(ElCropHandle.None, c.HitTestHandle(new Point(display.X + display.Width * 0.95, display.Y + display.Height * 0.95)));

                c.BeginInteraction(ElCropHandle.Move, center);
                c.UpdateInteraction(new Point(center.X + 20, center.Y + 10));
                c.EndInteraction();
                Assert.Equal(10 + (int)Math.Round(20 / sx), c.CropRect.X);
                Assert.Equal(10 + (int)Math.Round(10 / sy), c.CropRect.Y);
                Assert.Equal(40, c.CropRect.Width);
                Assert.Equal(40, c.CropRect.Height);

                c.CropRect = new Int32Rect(10, 10, 40, 40);
                var se = new Point(display.X + 50 * sx, display.Y + 50 * sy);
                c.BeginInteraction(ElCropHandle.SE, se);
                c.UpdateInteraction(new Point(se.X + 10, se.Y + 10));
                c.EndInteraction();
                Assert.Equal(40 + (int)Math.Round(10 / sx), c.CropRect.Width);
                Assert.Equal(40 + (int)Math.Round(10 / sy), c.CropRect.Height);
                Assert.Equal(10, c.CropRect.X);
                Assert.Equal(10, c.CropRect.Y);

                // 比例锁定：在 40x40 内居中收敛为 40x20
                c.CropRect = new Int32Rect(10, 10, 40, 40);
                c.AspectRatio = 2d;
                Assert.Equal(40, c.CropRect.Width);
                Assert.Equal(20, c.CropRect.Height);
                Assert.Equal(10, c.CropRect.X);
                Assert.Equal(20, c.CropRect.Y);
                Assert.Equal(2d, c.CropRect.Width / (double)c.CropRect.Height, 2);

                var ratioSe = new Point(display.X + 50 * sx, display.Y + 40 * sy);
                c.BeginInteraction(ElCropHandle.SE, ratioSe);
                c.UpdateInteraction(new Point(ratioSe.X + 20, ratioSe.Y));
                c.EndInteraction();
                Assert.True(c.CropRect.Width > 40);
                Assert.Equal(10, c.CropRect.X);
                Assert.Equal(20, c.CropRect.Y);
                Assert.Equal(2d, c.CropRect.Width / (double)c.CropRect.Height, 2);

                // 拖拽超出边界时钳制
                c.AspectRatio = 0d;
                c.CropRect = new Int32Rect(10, 10, 40, 40);
                c.BeginInteraction(ElCropHandle.Move, center);
                c.UpdateInteraction(new Point(center.X + 1000, center.Y + 1000));
                c.EndInteraction();
                Assert.Equal(60, c.CropRect.X);
                Assert.Equal(40, c.CropRect.Y);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void Zoom_ShouldScaleDisplayAndAllowPanWhenZoomed()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var bmp = new RenderTargetBitmap(100, 80, 96, 96, PixelFormats.Pbgra32);
            var c = new ElImageCropper
            {
                Source = bmp,
                CropRect = new Int32Rect(10, 10, 40, 40),
                Visibility = Visibility.Visible,
            };
            var window = Wpf.ShowOffscreen(c, 320, 200);
            try
            {
                c.ApplyTemplate();
                Wpf.DoEvents();
                var baseDisplay = c.GetImageDisplayRect();
                c.Zoom = 2d;
                var display = c.GetImageDisplayRect();
                Assert.Equal(baseDisplay.Width * 2, display.Width, 3);
                Assert.Equal(baseDisplay.Height * 2, display.Height, 3);

                var cx = display.X + 30 * (display.Width / 100d);
                var cy = display.Y + 30 * (display.Height / 80d);
                Assert.Equal(ElCropHandle.Move, c.HitTestHandle(new Point(cx, cy)));
                var panPoint = new Point(display.X + 70 * (display.Width / 100d), display.Y + 30 * (display.Height / 80d));
                Assert.Equal(ElCropHandle.Pan, c.HitTestHandle(panPoint));
                c.BeginInteraction(ElCropHandle.Pan, panPoint);
                c.UpdateInteraction(new Point(panPoint.X - 30, panPoint.Y));
                c.EndInteraction();
                var afterPan = c.GetImageDisplayRect();
                Assert.Equal(display.X - 30, afterPan.X, 2);

                c.Zoom = 1d;
                var reset = c.GetImageDisplayRect();
                Assert.Equal(baseDisplay.X, reset.X, 2);
                Assert.Equal(baseDisplay.Y, reset.Y, 2);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }
}
