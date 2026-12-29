using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;

namespace ElPlus.WinForms;

/// <summary>WinForms 裁剪框交互手柄类型。</summary>
internal enum ElWinCropHandle
{
    None,
    Move,
    Pan,
    N,
    S,
    E,
    W,
    NE,
    NW,
    SE,
    SW,
}

/// <summary>
/// 图片裁剪器：按裁剪矩形导出位图；支持拖拽移动、8 向缩放、宽高比锁定、
/// Ctrl+滚轮缩放以及放大后拖拽空白区域平移。
/// </summary>
public class ElImageCropper : ElControlBase
{
    private Image? _source;
    private Rectangle _cropRect = new(20, 20, 120, 80);
    private double _aspectRatio;
    private double _zoom = 1d;
    private double _panX;
    private double _panY;
    private bool _dragging;
    private ElWinCropHandle _dragHandle = ElWinCropHandle.None;
    private Point _dragStartPoint;
    private Rectangle _dragStartRect;
    private double _dragScaleX = 1d;
    private double _dragScaleY = 1d;
    private double _dragPanX;
    private double _dragPanY;

    /// <summary>初始化裁剪器。</summary>
    public ElImageCropper()
    {
        Size = new Size(320, 200);
    }

    /// <summary>源图片。</summary>
    [DefaultValue(null)]
    public Image? Source
    {
        get => _source;
        set
        {
            _source = value;
            _panX = 0;
            _panY = 0;
            if (_aspectRatio > 0d && _source != null)
            {
                NormalizeAspect();
            }
            Invalidate();
        }
    }

    /// <summary>裁剪区域（图片像素坐标）。</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Rectangle CropRect
    {
        get => _cropRect;
        set
        {
            _cropRect = value;
            if (_aspectRatio > 0d && _source != null && _source.Width > 0 && _source.Height > 0)
            {
                _cropRect = FitToAspect(value, _aspectRatio, _source.Width, _source.Height);
            }
            Invalidate();
        }
    }

    /// <summary>裁剪框宽高比（0 表示自由，负值 / NaN 按 0 处理）。</summary>
    [DefaultValue(0d)]
    public double AspectRatio
    {
        get => _aspectRatio;
        set
        {
            _aspectRatio = double.IsNaN(value) || double.IsInfinity(value) || value < 0d ? 0d : value;
            if (_aspectRatio > 0d && _source != null && _source.Width > 0 && _source.Height > 0)
            {
                NormalizeAspect();
            }
            Invalidate();
        }
    }

    /// <summary>显示缩放倍数（1–8，默认 1）；放大后可在裁剪框外拖拽平移。</summary>
    [DefaultValue(1d)]
    public double Zoom
    {
        get => _zoom;
        set
        {
            var next = double.IsNaN(value) || double.IsInfinity(value) || value < 1d ? 1d : Math.Min(value, 8d);
            if (Math.Abs(next - _zoom) < 0.0001d)
            {
                return;
            }
            _zoom = next;
            ClampPan();
            Invalidate();
        }
    }

    /// <summary>导出裁剪结果。</summary>
    public Bitmap? Crop()
    {
        if (Source is not Bitmap bmp) return null;
        var rect = Rectangle.Intersect(_cropRect, new Rectangle(0, 0, bmp.Width, bmp.Height));
        if (rect.Width <= 0 || rect.Height <= 0) return (Bitmap)bmp.Clone();
        return bmp.Clone(rect, bmp.PixelFormat);
    }

    /// <summary>图片在控件中的显示矩形（含缩放与平移）。</summary>
    internal Rectangle GetImageRect()
    {
        if (Source == null || Source.Width <= 0 || Source.Height <= 0) return Rectangle.Empty;
        var padding = ScaleDip(10f);
        var availWidth = Math.Max(1, Width - padding * 2);
        var availHeight = Math.Max(1, Height - padding * 2);
        var scale = Math.Min((double)availWidth / Source.Width, (double)availHeight / Source.Height) * _zoom;
        var w = Math.Max(1, (int)Math.Round(Source.Width * scale));
        var h = Math.Max(1, (int)Math.Round(Source.Height * scale));
        var x = (int)Math.Round((Width - w) / 2d + _panX);
        var y = (int)Math.Round((Height - h) / 2d + _panY);
        return new Rectangle(x, y, w, h);
    }

    /// <summary>裁剪框在控件中的显示矩形。</summary>
    internal Rectangle GetCropDisplayRect()
    {
        if (Source == null) return Rectangle.Empty;
        return ToDisplayRect(GetEffectiveCropRect(), GetImageRect());
    }

    /// <summary>命中测试：判断控件坐标命中的交互类型。</summary>
    internal ElWinCropHandle HitTestHandle(Point point)
    {
        if (Source == null) return ElWinCropHandle.None;
        var crop = GetCropDisplayRect();
        if (crop.Width <= 0 || crop.Height <= 0) return ElWinCropHandle.None;
        var tolerance = ScaleDip(8f);
        var nearLeft = Math.Abs(point.X - crop.Left) <= tolerance;
        var nearRight = Math.Abs(point.X - crop.Right) <= tolerance;
        var nearTop = Math.Abs(point.Y - crop.Top) <= tolerance;
        var nearBottom = Math.Abs(point.Y - crop.Bottom) <= tolerance;
        var withinExpandedX = point.X >= crop.Left - tolerance && point.X <= crop.Right + tolerance;
        var withinExpandedY = point.Y >= crop.Top - tolerance && point.Y <= crop.Bottom + tolerance;
        if (withinExpandedX && withinExpandedY)
        {
            if (nearLeft && nearTop) return ElWinCropHandle.NW;
            if (nearRight && nearTop) return ElWinCropHandle.NE;
            if (nearLeft && nearBottom) return ElWinCropHandle.SW;
            if (nearRight && nearBottom) return ElWinCropHandle.SE;
            var withinX = point.X > crop.Left && point.X < crop.Right;
            var withinY = point.Y > crop.Top && point.Y < crop.Bottom;
            if (nearTop && withinX) return ElWinCropHandle.N;
            if (nearBottom && withinX) return ElWinCropHandle.S;
            if (nearLeft && withinY) return ElWinCropHandle.W;
            if (nearRight && withinY) return ElWinCropHandle.E;
            if (crop.Contains(point)) return ElWinCropHandle.Move;
        }
        if (_zoom > 1d && ClientRectangle.Contains(point))
        {
            return ElWinCropHandle.Pan;
        }
        return ElWinCropHandle.None;
    }

    /// <summary>开始一次裁剪交互（鼠标或测试驱动）。</summary>
    internal void BeginInteraction(ElWinCropHandle handle, Point point)
    {
        if (handle == ElWinCropHandle.None || Source == null) return;
        var imageRect = GetImageRect();
        if (imageRect.Width <= 0 || imageRect.Height <= 0 || Source.Width <= 0 || Source.Height <= 0) return;
        var rect = GetEffectiveCropRect();
        if (rect.Width <= 0 || rect.Height <= 0) return;
        if (_cropRect.Width <= 0 || _cropRect.Height <= 0)
        {
            _cropRect = rect;
        }
        _dragHandle = handle;
        _dragging = true;
        _dragStartPoint = point;
        _dragStartRect = rect;
        _dragScaleX = Source.Width / (double)imageRect.Width;
        _dragScaleY = Source.Height / (double)imageRect.Height;
        _dragPanX = _panX;
        _dragPanY = _panY;
    }

    /// <summary>更新当前裁剪交互到指定控件坐标。</summary>
    internal void UpdateInteraction(Point point)
    {
        if (!_dragging || Source == null || Source.Width <= 0 || Source.Height <= 0) return;
        if (_dragHandle == ElWinCropHandle.Pan)
        {
            _panX = _dragPanX + (point.X - _dragStartPoint.X);
            _panY = _dragPanY + (point.Y - _dragStartPoint.Y);
            ClampPan();
            Invalidate();
            return;
        }
        var dx = (point.X - _dragStartPoint.X) * _dragScaleX;
        var dy = (point.Y - _dragStartPoint.Y) * _dragScaleY;
        Rectangle next;
        if (_dragHandle == ElWinCropHandle.Move)
        {
            next = ClampRect(
                new Rectangle(
                    (int)Math.Round(_dragStartRect.X + dx),
                    (int)Math.Round(_dragStartRect.Y + dy),
                    _dragStartRect.Width,
                    _dragStartRect.Height),
                Source.Width,
                Source.Height);
        }
        else
        {
            next = ResizeRect(_dragStartRect, _dragHandle, dx, dy, Source.Width, Source.Height, _aspectRatio, 8d);
        }
        if (next != _cropRect)
        {
            _cropRect = next;
            Invalidate();
        }
    }

    /// <summary>结束当前裁剪交互。</summary>
    internal void EndInteraction()
    {
        _dragging = false;
        _dragHandle = ElWinCropHandle.None;
    }

    /// <inheritdoc />
    protected override void Render(Graphics g, ElWinTheme theme, RectangleF bounds)
    {
        g.Clear(theme.Color("FillLight"));
        using (var pen = new Pen(theme.Color("BorderLight"))) g.DrawRectangle(pen, 0, 0, Width - 1, Height - 1);
        if (Source == null) return;
        var imgRect = GetImageRect();
        g.DrawImage(Source, imgRect);
        var crop = ToDisplayRect(GetEffectiveCropRect(), imgRect);
        if (crop.Width <= 0 || crop.Height <= 0) return;
        using (var overlay = new SolidBrush(theme.Color("Mask")))
        {
            if (crop.Top > 0) g.FillRectangle(overlay, 0, 0, Width, crop.Top);
            if (crop.Bottom < Height) g.FillRectangle(overlay, 0, crop.Bottom, Width, Height - crop.Bottom);
            if (crop.Left > 0) g.FillRectangle(overlay, 0, crop.Top, crop.Left, crop.Height);
            if (crop.Right < Width) g.FillRectangle(overlay, crop.Right, crop.Top, Width - crop.Right, crop.Height);
        }
        using (var p = new Pen(theme.Color("Primary"), 1))
        {
            g.DrawRectangle(p, crop);
        }
        var handleSize = ScaleDip(8f);
        var half = handleSize / 2;
        var left = crop.Left;
        var right = crop.Right;
        var top = crop.Top;
        var bottom = crop.Bottom;
        var midX = (left + right) / 2;
        var midY = (top + bottom) / 2;
        using var handleBrush = new SolidBrush(theme.Color("Primary"));
        FillHandle(g, handleBrush, left, top, half, handleSize);
        FillHandle(g, handleBrush, midX, top, half, handleSize);
        FillHandle(g, handleBrush, right, top, half, handleSize);
        FillHandle(g, handleBrush, left, midY, half, handleSize);
        FillHandle(g, handleBrush, right, midY, half, handleSize);
        FillHandle(g, handleBrush, left, bottom, half, handleSize);
        FillHandle(g, handleBrush, midX, bottom, half, handleSize);
        FillHandle(g, handleBrush, right, bottom, half, handleSize);
    }

    /// <inheritdoc />
    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button != MouseButtons.Left || Source == null) return;
        var handle = HitTestHandle(e.Location);
        if (handle == ElWinCropHandle.None) return;
        BeginInteraction(handle, e.Location);
        Capture = true;
    }

    /// <inheritdoc />
    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (_dragging)
        {
            UpdateInteraction(e.Location);
            return;
        }
        Cursor = CursorFor(HitTestHandle(e.Location));
    }

    /// <inheritdoc />
    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (!_dragging) return;
        EndInteraction();
        Capture = false;
        Cursor = CursorFor(HitTestHandle(e.Location));
    }

    /// <inheritdoc />
    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        if (!_dragging)
        {
            Cursor = Cursors.Default;
        }
    }

    /// <inheritdoc />
    protected override void OnMouseWheel(MouseEventArgs e)
    {
        if ((ModifierKeys & Keys.Control) != 0 && Source != null)
        {
            Zoom = Math.Max(1d, Math.Min(8d, _zoom + (e.Delta > 0 ? 0.25d : -0.25d)));
            return;
        }
        base.OnMouseWheel(e);
    }

    /// <inheritdoc />
    protected override void OnMouseCaptureChanged(EventArgs e)
    {
        base.OnMouseCaptureChanged(e);
        if (!Capture && _dragging)
        {
            EndInteraction();
        }
    }

    private static double ClampValue(double value, double min, double max) => Math.Max(min, Math.Min(max, value));

    private static void FillHandle(Graphics g, Brush brush, int centerX, int centerY, int half, int size)
    {
        g.FillRectangle(brush, centerX - half, centerY - half, size, size);
    }

    private static Cursor CursorFor(ElWinCropHandle handle) => handle switch
    {
        ElWinCropHandle.Move => Cursors.SizeAll,
        ElWinCropHandle.Pan => Cursors.Hand,
        ElWinCropHandle.NW or ElWinCropHandle.SE => Cursors.SizeNWSE,
        ElWinCropHandle.NE or ElWinCropHandle.SW => Cursors.SizeNESW,
        ElWinCropHandle.W or ElWinCropHandle.E => Cursors.SizeWE,
        ElWinCropHandle.N or ElWinCropHandle.S => Cursors.SizeNS,
        _ => Cursors.Default,
    };

    private Rectangle GetEffectiveCropRect()
    {
        if (Source == null || Source.Width <= 0 || Source.Height <= 0) return Rectangle.Empty;
        var rect = _cropRect;
        if (rect.Width <= 0 || rect.Height <= 0)
        {
            rect = DefaultCropRect(Source.Width, Source.Height, _aspectRatio);
        }
        else if (_aspectRatio > 0d)
        {
            rect = FitToAspect(rect, _aspectRatio, Source.Width, Source.Height);
        }
        return ClampRect(rect, Source.Width, Source.Height);
    }

    private void NormalizeAspect()
    {
        if (Source == null || Source.Width <= 0 || Source.Height <= 0) return;
        _cropRect = GetEffectiveCropRect();
    }

    private Rectangle ToDisplayRect(Rectangle src, Rectangle imgRect)
    {
        if (Source == null || Source.Width <= 0 || Source.Height <= 0 || imgRect.Width <= 0 || imgRect.Height <= 0)
        {
            return Rectangle.Empty;
        }
        return new Rectangle(
            imgRect.X + (int)Math.Round(src.X * imgRect.Width / (double)Source.Width),
            imgRect.Y + (int)Math.Round(src.Y * imgRect.Height / (double)Source.Height),
            Math.Max(1, (int)Math.Round(src.Width * imgRect.Width / (double)Source.Width)),
            Math.Max(1, (int)Math.Round(src.Height * imgRect.Height / (double)Source.Height)));
    }

    private void ClampPan()
    {
        if (Source == null || Source.Width <= 0 || Source.Height <= 0)
        {
            _panX = 0;
            _panY = 0;
            return;
        }
        var padding = ScaleDip(10f);
        var availWidth = Math.Max(1, Width - padding * 2);
        var availHeight = Math.Max(1, Height - padding * 2);
        var scale = Math.Min((double)availWidth / Source.Width, (double)availHeight / Source.Height) * _zoom;
        var w = Source.Width * scale;
        var h = Source.Height * scale;
        var maxX = Math.Max(0d, (w - availWidth) / 2d);
        var maxY = Math.Max(0d, (h - availHeight) / 2d);
        _panX = Math.Max(-maxX, Math.Min(maxX, _panX));
        _panY = Math.Max(-maxY, Math.Min(maxY, _panY));
    }

    private static Rectangle DefaultCropRect(int imageWidth, int imageHeight, double aspectRatio)
    {
        var w = Math.Max(1, imageWidth / 2);
        var h = Math.Max(1, imageHeight / 2);
        if (aspectRatio > 0d)
        {
            if (w / (double)h > aspectRatio)
            {
                w = Math.Max(1, (int)Math.Round(h * aspectRatio));
            }
            else
            {
                h = Math.Max(1, (int)Math.Round(w / aspectRatio));
            }
            w = Math.Min(w, imageWidth);
            h = Math.Min(h, imageHeight);
            if (w / (double)h > aspectRatio)
            {
                w = Math.Max(1, (int)Math.Round(h * aspectRatio));
            }
            else
            {
                h = Math.Max(1, (int)Math.Round(w / aspectRatio));
            }
        }
        return ClampRect(new Rectangle((imageWidth - w) / 2, (imageHeight - h) / 2, w, h), imageWidth, imageHeight);
    }

    private static Rectangle FitToAspect(Rectangle rect, double aspectRatio, int imageWidth, int imageHeight)
    {
        if (aspectRatio <= 0d)
        {
            return ClampRect(rect, imageWidth, imageHeight);
        }
        var w = Math.Max(1, rect.Width);
        var h = Math.Max(1, rect.Height);
        if (w / (double)h > aspectRatio)
        {
            w = Math.Max(1, (int)Math.Round(h * aspectRatio));
        }
        else
        {
            h = Math.Max(1, (int)Math.Round(w / aspectRatio));
        }
        w = Math.Min(w, imageWidth);
        h = Math.Min(h, imageHeight);
        if (w / (double)h > aspectRatio)
        {
            w = Math.Max(1, (int)Math.Floor(h * aspectRatio));
        }
        else
        {
            h = Math.Max(1, (int)Math.Floor(w / aspectRatio));
        }
        w = Math.Max(1, Math.Min(w, imageWidth));
        h = Math.Max(1, Math.Min(h, imageHeight));
        var x = rect.X + (rect.Width - w) / 2;
        var y = rect.Y + (rect.Height - h) / 2;
        return ClampRect(new Rectangle(x, y, w, h), imageWidth, imageHeight);
    }

    private static Rectangle ClampRect(Rectangle r, int width, int height)
    {
        var w = Math.Max(1, Math.Min(r.Width, width));
        var h = Math.Max(1, Math.Min(r.Height, height));
        var x = Math.Max(0, Math.Min(r.X, width - w));
        var y = Math.Max(0, Math.Min(r.Y, height - h));
        return new Rectangle(x, y, w, h);
    }

    private static Rectangle ResizeRect(
        Rectangle start,
        ElWinCropHandle handle,
        double dx,
        double dy,
        int imageWidth,
        int imageHeight,
        double aspectRatio,
        double minimum)
    {
        var min = Math.Max(1d, minimum);
        var movesLeft = handle is ElWinCropHandle.NW or ElWinCropHandle.W or ElWinCropHandle.SW;
        var movesRight = handle is ElWinCropHandle.NE or ElWinCropHandle.E or ElWinCropHandle.SE;
        var movesTop = handle is ElWinCropHandle.NW or ElWinCropHandle.N or ElWinCropHandle.NE;
        var movesBottom = handle is ElWinCropHandle.SW or ElWinCropHandle.S or ElWinCropHandle.SE;

        if (aspectRatio <= 0d)
        {
            double left = start.X;
            double top = start.Y;
            double right = start.X + start.Width;
            double bottom = start.Y + start.Height;
            if (movesLeft) left = Math.Max(0, Math.Min(right - min, left + dx));
            if (movesRight) right = Math.Min(imageWidth, Math.Max(left + min, right + dx));
            if (movesTop) top = Math.Max(0, Math.Min(bottom - min, top + dy));
            if (movesBottom) bottom = Math.Min(imageHeight, Math.Max(top + min, bottom + dy));
            return RoundToRect(left, top, right - left, bottom - top, imageWidth, imageHeight, min);
        }

        if (handle is ElWinCropHandle.W or ElWinCropHandle.E)
        {
            var centerY = start.Y + start.Height / 2d;
            var anchorX = movesLeft ? start.X + start.Width : (double)start.X;
            var maxWidth = movesLeft ? anchorX : imageWidth - anchorX;
            var width = Math.Abs(start.Width + (movesRight ? dx : -dx));
            width = Math.Max(min, Math.Min(Math.Max(min, maxWidth), width));
            var height = width / aspectRatio;
            if (height > imageHeight)
            {
                height = imageHeight;
                width = height * aspectRatio;
            }
            if (height < min)
            {
                height = Math.Min(min, imageHeight);
                width = height * aspectRatio;
            }
            if (width > maxWidth)
            {
                width = maxWidth;
                height = width / aspectRatio;
            }
            var left = movesLeft ? anchorX - width : anchorX;
            var top = ClampValue(centerY - height / 2d, 0d, Math.Max(0d, imageHeight - height));
            return RoundToRect(left, top, width, height, imageWidth, imageHeight, min);
        }

        if (handle is ElWinCropHandle.N or ElWinCropHandle.S)
        {
            var centerX = start.X + start.Width / 2d;
            var anchorY = movesTop ? start.Y + start.Height : (double)start.Y;
            var maxHeight = movesTop ? anchorY : imageHeight - anchorY;
            var height = Math.Abs(start.Height + (movesBottom ? dy : -dy));
            height = Math.Max(min, Math.Min(Math.Max(min, maxHeight), height));
            var width = height * aspectRatio;
            if (width > imageWidth)
            {
                width = imageWidth;
                height = width / aspectRatio;
            }
            if (width < min)
            {
                width = Math.Min(min, imageWidth);
                height = width / aspectRatio;
            }
            if (height > maxHeight)
            {
                height = maxHeight;
                width = height * aspectRatio;
            }
            var top = movesTop ? anchorY - height : anchorY;
            var left = ClampValue(centerX - width / 2d, 0d, Math.Max(0d, imageWidth - width));
            return RoundToRect(left, top, width, height, imageWidth, imageHeight, min);
        }

        var anchorCornerX = movesLeft ? start.X + start.Width : (double)start.X;
        var anchorCornerY = movesTop ? start.Y + start.Height : (double)start.Y;
        var maxW = Math.Max(0d, movesLeft ? anchorCornerX : imageWidth - anchorCornerX);
        var maxH = Math.Max(0d, movesTop ? anchorCornerY : imageHeight - anchorCornerY);
        var rawWidth = start.Width + (movesRight ? dx : -dx);
        var rawHeight = start.Height + (movesBottom ? dy : -dy);
        double candidateWidth;
        double candidateHeight;
        if (Math.Abs(dx) >= Math.Abs(dy * aspectRatio))
        {
            candidateWidth = Math.Max(min, Math.Abs(rawWidth));
            candidateHeight = candidateWidth / aspectRatio;
        }
        else
        {
            candidateHeight = Math.Max(min, Math.Abs(rawHeight));
            candidateWidth = candidateHeight * aspectRatio;
        }
        if (candidateWidth > maxW)
        {
            candidateWidth = maxW;
            candidateHeight = candidateWidth / aspectRatio;
        }
        if (candidateHeight > maxH)
        {
            candidateHeight = maxH;
            candidateWidth = candidateHeight * aspectRatio;
        }
        if (candidateWidth < min && maxW >= min)
        {
            candidateWidth = Math.Min(min, maxW);
            candidateHeight = candidateWidth / aspectRatio;
        }
        if (candidateHeight < min && maxH >= min)
        {
            candidateHeight = Math.Min(min, maxH);
            candidateWidth = candidateHeight * aspectRatio;
        }
        if (candidateWidth > maxW)
        {
            candidateWidth = maxW;
            candidateHeight = candidateWidth / aspectRatio;
        }
        if (candidateHeight > maxH)
        {
            candidateHeight = maxH;
            candidateWidth = candidateHeight * aspectRatio;
        }
        var cornerLeft = movesLeft ? anchorCornerX - candidateWidth : anchorCornerX;
        var cornerTop = movesTop ? anchorCornerY - candidateHeight : anchorCornerY;
        return RoundToRect(cornerLeft, cornerTop, candidateWidth, candidateHeight, imageWidth, imageHeight, min);
    }

    private static Rectangle RoundToRect(double left, double top, double width, double height, int imageWidth, int imageHeight, double minimum)
    {
        var min = (int)Math.Round(minimum);
        var w = Math.Max(min, (int)Math.Round(width));
        var h = Math.Max(min, (int)Math.Round(height));
        w = Math.Min(w, imageWidth);
        h = Math.Min(h, imageHeight);
        var x = (int)Math.Round(left);
        var y = (int)Math.Round(top);
        x = Math.Max(0, Math.Min(x, imageWidth - w));
        y = Math.Max(0, Math.Min(y, imageHeight - h));
        return new Rectangle(x, y, w, h);
    }
}
