using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace ElPlus;

/// <summary>裁剪框交互手柄类型。</summary>
internal enum ElCropHandle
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
/// 图片裁剪器：显示图片并按裁剪区域导出位图；支持拖拽移动、8 向缩放、宽高比锁定、
/// Ctrl+滚轮缩放以及放大后拖拽空白区域平移。
/// </summary>
[TemplatePart(Name = PartRoot, Type = typeof(Grid))]
[TemplatePart(Name = PartImage, Type = typeof(Image))]
[TemplatePart(Name = PartCropRect, Type = typeof(FrameworkElement))]
[TemplatePart(Name = PartMaskTop, Type = typeof(FrameworkElement))]
[TemplatePart(Name = PartMaskBottom, Type = typeof(FrameworkElement))]
[TemplatePart(Name = PartMaskLeft, Type = typeof(FrameworkElement))]
[TemplatePart(Name = PartMaskRight, Type = typeof(FrameworkElement))]
public class ElImageCropper : Control
{
    /// <summary>根容器部件名。</summary>
    public const string PartRoot = "PART_Root";
    /// <summary>图片部件名。</summary>
    public const string PartImage = "PART_Image";
    /// <summary>裁剪框部件名。</summary>
    public const string PartCropRect = "PART_CropRect";

    /// <summary>上侧遮罩部件名。</summary>
    public const string PartMaskTop = "PART_MaskTop";
    /// <summary>下侧遮罩部件名。</summary>
    public const string PartMaskBottom = "PART_MaskBottom";
    /// <summary>左侧遮罩部件名。</summary>
    public const string PartMaskLeft = "PART_MaskLeft";
    /// <summary>右侧遮罩部件名。</summary>
    public const string PartMaskRight = "PART_MaskRight";

    private Grid? _root;
    private Image? _image;
    private FrameworkElement? _cropRectElement;
    private FrameworkElement? _maskTop;
    private FrameworkElement? _maskBottom;
    private FrameworkElement? _maskLeft;
    private FrameworkElement? _maskRight;
    private bool _dragging;
    private bool _normalizing;
    private ElCropHandle _dragHandle = ElCropHandle.None;
    private Point _dragStartPoint;
    private Int32Rect _dragStartRect;
    private double _dragScaleX = 1d;
    private double _dragScaleY = 1d;
    private double _dragPanX;
    private double _dragPanY;
    private double _panX;
    private double _panY;

    static ElImageCropper()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(ElImageCropper), new FrameworkPropertyMetadata(typeof(ElImageCropper)));
    }

    /// <summary>源图片。</summary>
    public static readonly DependencyProperty SourceProperty = DependencyProperty.Register(
        nameof(Source), typeof(ImageSource), typeof(ElImageCropper), new FrameworkPropertyMetadata(null, OnVisualChanged));
    /// <summary>裁剪区域（图片像素坐标）。</summary>
    public static readonly DependencyProperty CropRectProperty = DependencyProperty.Register(
        nameof(CropRect), typeof(Int32Rect), typeof(ElImageCropper), new FrameworkPropertyMetadata(Int32Rect.Empty, OnVisualChanged));
    /// <summary>裁剪框显示宽高比（0 表示自由，负值按 0 处理）。</summary>
    public static readonly DependencyProperty AspectRatioProperty = DependencyProperty.Register(
        nameof(AspectRatio), typeof(double), typeof(ElImageCropper),
        new FrameworkPropertyMetadata(0d, OnAspectRatioChanged, CoerceAspectRatio));
    /// <summary>显示缩放倍数（1–8，默认 1）；放大后可在裁剪框外拖拽平移。</summary>
    public static readonly DependencyProperty ZoomProperty = DependencyProperty.Register(
        nameof(Zoom), typeof(double), typeof(ElImageCropper),
        new FrameworkPropertyMetadata(1d, OnZoomChanged, CoerceZoom));

    /// <summary>源图片。</summary>
    public ImageSource? Source { get => (ImageSource?)GetValue(SourceProperty); set => SetValue(SourceProperty, value); }
    /// <summary>裁剪区域（图片像素坐标）。</summary>
    public Int32Rect CropRect { get => (Int32Rect)GetValue(CropRectProperty); set => SetValue(CropRectProperty, value); }
    /// <summary>裁剪框显示宽高比（0 表示自由）。</summary>
    public double AspectRatio { get => (double)GetValue(AspectRatioProperty); set => SetValue(AspectRatioProperty, value); }
    /// <summary>显示缩放倍数（1–8，默认 1）。</summary>
    public double Zoom { get => (double)GetValue(ZoomProperty); set => SetValue(ZoomProperty, value); }

    /// <inheritdoc />
    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        if (_root != null)
        {
            _root.MouseLeftButtonDown -= OnRootMouseDown;
            _root.MouseMove -= OnRootMouseMove;
            _root.MouseLeftButtonUp -= OnRootMouseUp;
            _root.LostMouseCapture -= OnRootLostCapture;
            _root.MouseWheel -= OnRootMouseWheel;
        }
        _root = GetTemplateChild(PartRoot) as Grid;
        _image = GetTemplateChild(PartImage) as Image;
        _cropRectElement = GetTemplateChild(PartCropRect) as FrameworkElement;
        _maskTop = GetTemplateChild(PartMaskTop) as FrameworkElement;
        _maskBottom = GetTemplateChild(PartMaskBottom) as FrameworkElement;
        _maskLeft = GetTemplateChild(PartMaskLeft) as FrameworkElement;
        _maskRight = GetTemplateChild(PartMaskRight) as FrameworkElement;
        if (_root != null)
        {
            _root.MouseLeftButtonDown += OnRootMouseDown;
            _root.MouseMove += OnRootMouseMove;
            _root.MouseLeftButtonUp += OnRootMouseUp;
            _root.LostMouseCapture += OnRootLostCapture;
            _root.MouseWheel += OnRootMouseWheel;
        }
        UpdateOverlay();
    }

    /// <inheritdoc />
    protected override void OnRenderSizeChanged(SizeChangedInfo sizeInfo)
    {
        base.OnRenderSizeChanged(sizeInfo);
        ClampPan();
        UpdateOverlay();
    }

    /// <summary>导出裁剪结果（无裁剪区时返回原图）。</summary>
    public BitmapSource? Crop()
    {
        if (Source is not BitmapSource bmp)
        {
            return Source as BitmapSource;
        }

        var rect = CropRect;
        if (rect.IsEmpty || rect.Width <= 0 || rect.Height <= 0)
        {
            return bmp;
        }

        rect = Clamp(rect, bmp.PixelWidth, bmp.PixelHeight);
        if (rect.Width <= 0 || rect.Height <= 0) return bmp;
        return new CroppedBitmap(bmp, rect);
    }

    /// <summary>命中测试：根据根容器坐标判断命中的裁剪交互类型。</summary>
    internal ElCropHandle HitTestHandle(Point point)
    {
        if (_root == null || Source is not BitmapSource bmp)
        {
            return ElCropHandle.None;
        }

        var display = GetImageDisplayRect();
        if (display.Width <= 0 || display.Height <= 0)
        {
            return ElCropHandle.None;
        }

        var crop = ToDisplayRect(GetEffectiveCropRect(bmp), display, bmp);
        var tolerance = ElChartPaint.TokenDouble(this, "ElImageCropperHandleSize", 8d);
        var nearLeft = Math.Abs(point.X - crop.Left) <= tolerance;
        var nearRight = Math.Abs(point.X - crop.Right) <= tolerance;
        var nearTop = Math.Abs(point.Y - crop.Top) <= tolerance;
        var nearBottom = Math.Abs(point.Y - crop.Bottom) <= tolerance;
        var withinExpandedX = point.X >= crop.Left - tolerance && point.X <= crop.Right + tolerance;
        var withinExpandedY = point.Y >= crop.Top - tolerance && point.Y <= crop.Bottom + tolerance;

        if (withinExpandedX && withinExpandedY)
        {
            if (nearLeft && nearTop) return ElCropHandle.NW;
            if (nearRight && nearTop) return ElCropHandle.NE;
            if (nearLeft && nearBottom) return ElCropHandle.SW;
            if (nearRight && nearBottom) return ElCropHandle.SE;
            var withinX = point.X > crop.Left && point.X < crop.Right;
            var withinY = point.Y > crop.Top && point.Y < crop.Bottom;
            if (nearTop && withinX) return ElCropHandle.N;
            if (nearBottom && withinX) return ElCropHandle.S;
            if (nearLeft && withinY) return ElCropHandle.W;
            if (nearRight && withinY) return ElCropHandle.E;
            if (point.X >= crop.Left && point.X <= crop.Right && point.Y >= crop.Top && point.Y <= crop.Bottom)
            {
                return ElCropHandle.Move;
            }
        }

        if (Zoom > 1d && point.X >= 0 && point.Y >= 0 && point.X <= _root.ActualWidth && point.Y <= _root.ActualHeight)
        {
            return ElCropHandle.Pan;
        }

        return ElCropHandle.None;
    }

    /// <summary>开始一次裁剪交互（鼠标或测试驱动）。</summary>
    internal void BeginInteraction(ElCropHandle handle, Point point)
    {
        if (handle == ElCropHandle.None || _root == null || Source is not BitmapSource bmp)
        {
            return;
        }

        var display = GetImageDisplayRect();
        if (display.Width <= 0 || display.Height <= 0)
        {
            return;
        }

        var rect = GetEffectiveCropRect(bmp);
        if (CropRect.IsEmpty)
        {
            CropRect = rect;
        }
        _dragHandle = handle;
        _dragging = true;
        _dragStartPoint = point;
        _dragStartRect = rect;
        _dragScaleX = bmp.PixelWidth / display.Width;
        _dragScaleY = bmp.PixelHeight / display.Height;
        _dragPanX = _panX;
        _dragPanY = _panY;
    }

    /// <summary>更新当前裁剪交互到指定根容器坐标。</summary>
    internal void UpdateInteraction(Point point)
    {
        if (!_dragging || _root == null || Source is not BitmapSource bmp)
        {
            return;
        }

        if (_dragHandle == ElCropHandle.Pan)
        {
            _panX = _dragPanX + (point.X - _dragStartPoint.X);
            _panY = _dragPanY + (point.Y - _dragStartPoint.Y);
            ClampPan();
            UpdateOverlay();
            return;
        }

        var dx = (point.X - _dragStartPoint.X) * _dragScaleX;
        var dy = (point.Y - _dragStartPoint.Y) * _dragScaleY;
        Int32Rect next;
        if (_dragHandle == ElCropHandle.Move)
        {
            next = Clamp(
                new Int32Rect(
                    (int)Math.Round(_dragStartRect.X + dx),
                    (int)Math.Round(_dragStartRect.Y + dy),
                    _dragStartRect.Width,
                    _dragStartRect.Height),
                bmp.PixelWidth,
                bmp.PixelHeight);
        }
        else
        {
            var minimum = ElChartPaint.TokenDouble(this, "ElImageCropperMinSize", 8d);
            next = ResizeRect(_dragStartRect, _dragHandle, dx, dy, bmp.PixelWidth, bmp.PixelHeight, AspectRatio, minimum);
        }
        if (next != CropRect)
        {
            CropRect = next;
        }
    }

    /// <summary>结束当前裁剪交互。</summary>
    internal void EndInteraction()
    {
        _dragging = false;
        _dragHandle = ElCropHandle.None;
    }

    /// <summary>当前显示区域中图片占据的矩形（根容器坐标）。</summary>
    internal Rect GetImageDisplayRect()
    {
        if (_root == null || _image == null || Source is not BitmapSource bmp || bmp.PixelWidth <= 0 || bmp.PixelHeight <= 0)
        {
            return Rect.Empty;
        }

        var bounds = new Rect(0, 0, _root.ActualWidth, _root.ActualHeight);
        if (bounds.Width <= 0 || bounds.Height <= 0) return Rect.Empty;
        var zoom = Math.Max(1d, Zoom);
        var scale = Math.Min(bounds.Width / bmp.PixelWidth, bounds.Height / bmp.PixelHeight) * zoom;
        var w = bmp.PixelWidth * scale;
        var h = bmp.PixelHeight * scale;
        return new Rect((bounds.Width - w) / 2d + _panX, (bounds.Height - h) / 2d + _panY, w, h);
    }

    private static object CoerceAspectRatio(DependencyObject d, object baseValue)
    {
        var value = (double)baseValue;
        return double.IsNaN(value) || double.IsInfinity(value) || value < 0d ? 0d : value;
    }

    private static object CoerceZoom(DependencyObject d, object baseValue)
    {
        var value = (double)baseValue;
        if (double.IsNaN(value) || double.IsInfinity(value) || value < 1d)
        {
            return 1d;
        }
        return Math.Min(value, 8d);
    }

    private static void OnAspectRatioChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var cropper = (ElImageCropper)d;
        cropper.NormalizeCropRect();
        cropper.UpdateOverlay();
    }

    private static void OnZoomChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var cropper = (ElImageCropper)d;
        cropper.ClampPan();
        cropper.UpdateOverlay();
    }

    private static void OnVisualChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var cropper = (ElImageCropper)d;
        if (e.Property == SourceProperty)
        {
            cropper._panX = 0;
            cropper._panY = 0;
        }
        cropper.NormalizeCropRect();
        cropper.UpdateOverlay();
    }

    private void OnRootMouseDown(object sender, MouseButtonEventArgs e)
    {
        if (_root == null || Source is not BitmapSource) return;
        if (e.ChangedButton != MouseButton.Left) return;
        var pos = e.GetPosition(_root);
        var handle = HitTestHandle(pos);
        if (handle == ElCropHandle.None) return;
        BeginInteraction(handle, pos);
        _root.CaptureMouse();
        e.Handled = true;
    }

    private void OnRootMouseMove(object sender, MouseEventArgs e)
    {
        if (_root == null) return;
        var pos = e.GetPosition(_root);
        if (_dragging)
        {
            UpdateInteraction(pos);
            e.Handled = true;
            return;
        }
        UpdateCursor(HitTestHandle(pos));
    }

    private void OnRootMouseUp(object sender, MouseButtonEventArgs e)
    {
        if (!_dragging) return;
        EndInteraction();
        _root?.ReleaseMouseCapture();
        if (_root != null)
        {
            UpdateCursor(HitTestHandle(e.GetPosition(_root)));
        }
        e.Handled = true;
    }

    private void OnRootLostCapture(object sender, MouseEventArgs e)
    {
        EndInteraction();
    }

    private void OnRootMouseWheel(object sender, MouseWheelEventArgs e)
    {
        if ((Keyboard.Modifiers & ModifierKeys.Control) == 0 || Source is not BitmapSource) return;
        var step = ElChartPaint.TokenDouble(this, "ElImageCropperZoomStep", 0.25d);
        Zoom = Math.Clamp(Zoom + (e.Delta > 0 ? step : -step), 1d, 8d);
        e.Handled = true;
    }

    private void UpdateCursor(ElCropHandle handle)
    {
        if (_root == null) return;
        _root.Cursor = handle switch
        {
            ElCropHandle.Move => Cursors.SizeAll,
            ElCropHandle.Pan => Cursors.Hand,
            ElCropHandle.NW or ElCropHandle.SE => Cursors.SizeNWSE,
            ElCropHandle.NE or ElCropHandle.SW => Cursors.SizeNESW,
            ElCropHandle.W or ElCropHandle.E => Cursors.SizeWE,
            ElCropHandle.N or ElCropHandle.S => Cursors.SizeNS,
            _ => Cursors.Arrow,
        };
    }

    private void NormalizeCropRect()
    {
        if (_normalizing || Source is not BitmapSource bmp || bmp.PixelWidth <= 0 || bmp.PixelHeight <= 0)
        {
            return;
        }

        var rect = CropRect;
        if (rect.IsEmpty && AspectRatio <= 0d)
        {
            return;
        }

        Int32Rect next;
        if (rect.IsEmpty)
        {
            next = DefaultCropRect(bmp, AspectRatio);
        }
        else if (AspectRatio > 0d)
        {
            next = FitToAspect(rect, AspectRatio, bmp.PixelWidth, bmp.PixelHeight);
        }
        else
        {
            next = Clamp(rect, bmp.PixelWidth, bmp.PixelHeight);
        }

        if (next == rect) return;
        _normalizing = true;
        try
        {
            CropRect = next;
        }
        finally
        {
            _normalizing = false;
        }
    }

    private void UpdateOverlay()
    {
        if (_cropRectElement == null || _image == null || _root == null)
        {
            return;
        }

        if (Source is not BitmapSource bmp || bmp.PixelWidth <= 0 || bmp.PixelHeight <= 0)
        {
            HideOverlay();
            return;
        }

        var display = GetImageDisplayRect();
        if (display.Width <= 0 || display.Height <= 0)
        {
            HideOverlay();
            return;
        }

        _image.Width = display.Width;
        _image.Height = display.Height;
        Canvas.SetLeft(_image, display.X);
        Canvas.SetTop(_image, display.Y);

        var rect = GetEffectiveCropRect(bmp);
        var crop = ToDisplayRect(rect, display, bmp);
        _cropRectElement.Visibility = Visibility.Visible;
        _cropRectElement.Width = Math.Max(0, crop.Width);
        _cropRectElement.Height = Math.Max(0, crop.Height);
        Canvas.SetLeft(_cropRectElement, crop.X);
        Canvas.SetTop(_cropRectElement, crop.Y);

        var rootWidth = _root.ActualWidth;
        var rootHeight = _root.ActualHeight;
        SetMask(_maskTop, 0, 0, rootWidth, Math.Max(0, crop.Top));
        SetMask(_maskBottom, 0, crop.Bottom, rootWidth, Math.Max(0, rootHeight - crop.Bottom));
        SetMask(_maskLeft, 0, crop.Top, Math.Max(0, crop.Left), crop.Height);
        SetMask(_maskRight, crop.Right, crop.Top, Math.Max(0, rootWidth - crop.Right), crop.Height);
    }

    private void HideOverlay()
    {
        if (_cropRectElement != null)
        {
            _cropRectElement.Visibility = Visibility.Collapsed;
        }
        if (_image != null)
        {
            _image.Width = 0;
            _image.Height = 0;
        }
        foreach (var mask in new[] { _maskTop, _maskBottom, _maskLeft, _maskRight })
        {
            if (mask != null)
            {
                mask.Visibility = Visibility.Collapsed;
            }
        }
    }

    private static void SetMask(FrameworkElement? mask, double x, double y, double width, double height)
    {
        if (mask == null) return;
        mask.Visibility = Visibility.Visible;
        mask.Width = Math.Max(0, width);
        mask.Height = Math.Max(0, height);
        Canvas.SetLeft(mask, x);
        Canvas.SetTop(mask, y);
    }

    private void ClampPan()
    {
        if (_root == null || Source is not BitmapSource bmp || bmp.PixelWidth <= 0 || bmp.PixelHeight <= 0)
        {
            _panX = 0;
            _panY = 0;
            return;
        }

        var bounds = new Rect(0, 0, _root.ActualWidth, _root.ActualHeight);
        if (bounds.Width <= 0 || bounds.Height <= 0) return;
        var scale = Math.Min(bounds.Width / bmp.PixelWidth, bounds.Height / bmp.PixelHeight) * Math.Max(1d, Zoom);
        var w = bmp.PixelWidth * scale;
        var h = bmp.PixelHeight * scale;
        var maxX = Math.Max(0d, (w - bounds.Width) / 2d);
        var maxY = Math.Max(0d, (h - bounds.Height) / 2d);
        _panX = Math.Max(-maxX, Math.Min(maxX, _panX));
        _panY = Math.Max(-maxY, Math.Min(maxY, _panY));
    }

    private Int32Rect GetEffectiveCropRect(BitmapSource bmp) =>
        CropRect.IsEmpty
            ? DefaultCropRect(bmp, AspectRatio)
            : Clamp(CropRect, bmp.PixelWidth, bmp.PixelHeight);

    private static Rect ToDisplayRect(Int32Rect rect, Rect display, BitmapSource bmp) => new(
        display.X + rect.X * display.Width / bmp.PixelWidth,
        display.Y + rect.Y * display.Height / bmp.PixelHeight,
        rect.Width * display.Width / bmp.PixelWidth,
        rect.Height * display.Height / bmp.PixelHeight);

    private static Int32Rect DefaultCropRect(BitmapSource bmp, double aspectRatio = 0d)
    {
        var w = Math.Max(1, bmp.PixelWidth / 2);
        var h = Math.Max(1, bmp.PixelHeight / 2);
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
            w = Math.Min(w, bmp.PixelWidth);
            h = Math.Min(h, bmp.PixelHeight);
            if (w / (double)h > aspectRatio)
            {
                w = Math.Max(1, (int)Math.Round(h * aspectRatio));
            }
            else
            {
                h = Math.Max(1, (int)Math.Round(w / aspectRatio));
            }
        }
        return Clamp(new Int32Rect((bmp.PixelWidth - w) / 2, (bmp.PixelHeight - h) / 2, w, h), bmp.PixelWidth, bmp.PixelHeight);
    }

    private static Int32Rect FitToAspect(Int32Rect rect, double aspectRatio, int imageWidth, int imageHeight)
    {
        if (aspectRatio <= 0d)
        {
            return Clamp(rect, imageWidth, imageHeight);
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
        return Clamp(new Int32Rect(x, y, w, h), imageWidth, imageHeight);
    }

    private static Int32Rect ResizeRect(
        Int32Rect start,
        ElCropHandle handle,
        double dx,
        double dy,
        int imageWidth,
        int imageHeight,
        double aspectRatio,
        double minimum)
    {
        var min = Math.Max(1d, minimum);
        var movesLeft = handle is ElCropHandle.NW or ElCropHandle.W or ElCropHandle.SW;
        var movesRight = handle is ElCropHandle.NE or ElCropHandle.E or ElCropHandle.SE;
        var movesTop = handle is ElCropHandle.NW or ElCropHandle.N or ElCropHandle.NE;
        var movesBottom = handle is ElCropHandle.SW or ElCropHandle.S or ElCropHandle.SE;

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

        if (handle is ElCropHandle.W or ElCropHandle.E)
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
            var top = Math.Clamp(centerY - height / 2d, 0d, Math.Max(0d, imageHeight - height));
            return RoundToRect(left, top, width, height, imageWidth, imageHeight, min);
        }

        if (handle is ElCropHandle.N or ElCropHandle.S)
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
            var left = Math.Clamp(centerX - width / 2d, 0d, Math.Max(0d, imageWidth - width));
            return RoundToRect(left, top, width, height, imageWidth, imageHeight, min);
        }

        // 四角缩放：以对角为锚点，按主导方向求宽高并保持比例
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
            candidateWidth = candidateHeight / aspectRatio;
        }
        var cornerLeft = movesLeft ? anchorCornerX - candidateWidth : anchorCornerX;
        var cornerTop = movesTop ? anchorCornerY - candidateHeight : anchorCornerY;
        return RoundToRect(cornerLeft, cornerTop, candidateWidth, candidateHeight, imageWidth, imageHeight, min);
    }

    private static Int32Rect RoundToRect(double left, double top, double width, double height, int imageWidth, int imageHeight, double minimum)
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
        return new Int32Rect(x, y, w, h);
    }

    private static Int32Rect Clamp(Int32Rect r, int w, int h)
    {
        var width = Math.Max(1, Math.Min(r.Width, w));
        var height = Math.Max(1, Math.Min(r.Height, h));
        var x = Math.Max(0, Math.Min(r.X, w - width));
        var y = Math.Max(0, Math.Min(r.Y, h - height));
        return new Int32Rect(x, y, width, height);
    }
}
