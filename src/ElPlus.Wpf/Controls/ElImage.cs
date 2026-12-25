using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace ElPlus;

/// <summary>图片填充方式，对应 Element Plus <c>el-image</c> 的 <c>fit</c>。</summary>
public enum ElImageFit
{
    /// <summary>拉伸填满（默认）。</summary>
    Fill,

    /// <summary>保持比例完整显示。</summary>
    Contain,

    /// <summary>保持比例填满并裁剪。</summary>
    Cover,

    /// <summary>原始尺寸。</summary>
    None,

    /// <summary>保持比例且不超过原始尺寸。</summary>
    ScaleDown,
}

/// <summary>
/// Element Plus 风格图片。用法：<c>&lt;el:ElImage Source="{Binding Photo}" Fit="Cover" Previewable="True" /&gt;</c>。
/// <para>
/// 对应 Element Plus <c>el-image</c>：支持填充方式、占位态（无图时）、加载失败态与点击预览；
/// 预览浮层经 <see cref="OverlayManager"/> 居中显示，支持 Esc 与点击外部关闭。
/// </para>
/// </summary>
[TemplatePart(Name = PartRoot, Type = typeof(Border))]
[TemplatePart(Name = PartImage, Type = typeof(Image))]
[TemplatePart(Name = PartPlaceholder, Type = typeof(FrameworkElement))]
[TemplatePart(Name = PartError, Type = typeof(FrameworkElement))]
[TemplatePart(Name = PartPlaceholderTemplate, Type = typeof(ContentPresenter))]
[TemplatePart(Name = PartErrorTemplate, Type = typeof(ContentPresenter))]
public class ElImage : Control
{
    /// <summary>模板根元素部件名。</summary>
    public const string PartRoot = "PART_Root";

    /// <summary>图片部件名。</summary>
    public const string PartImage = "PART_Image";

    /// <summary>占位层部件名。</summary>
    public const string PartPlaceholder = "PART_Placeholder";

    /// <summary>错误层部件名。</summary>
    public const string PartError = "PART_Error";

    /// <summary>自定义占位模板部件名。</summary>
    public const string PartPlaceholderTemplate = "PART_PlaceholderTemplate";

    /// <summary>自定义错误模板部件名。</summary>
    public const string PartErrorTemplate = "PART_ErrorTemplate";

    private static readonly DependencyPropertyKey HasErrorPropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(HasError), typeof(bool), typeof(ElImage),
        new FrameworkPropertyMetadata(false, (d, _) => ((ElImage)d).UpdateVisuals()));

    private Border? _root;
    private Image? _image;
    private FrameworkElement? _placeholder;
    private FrameworkElement? _error;
    private ContentPresenter? _placeholderTemplate;
    private ContentPresenter? _errorTemplate;

    static ElImage()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(ElImage), new FrameworkPropertyMetadata(typeof(ElImage)));
    }

    /// <summary>初始化图片并监听加载事件（用于 <see cref="Lazy"/> 延迟加载）。</summary>
    public ElImage()
    {
        Loaded += (_, _) => UpdateVisuals();
    }

    /// <summary>图片源，默认 null。</summary>
    public static readonly DependencyProperty SourceProperty = DependencyProperty.Register(
        nameof(Source), typeof(ImageSource), typeof(ElImage),
        new FrameworkPropertyMetadata(null, OnVisualInputChanged));

    /// <summary>预览时使用的图片源，默认 null（回退为 <see cref="Source"/>）。</summary>
    public static readonly DependencyProperty PreviewSourceProperty = DependencyProperty.Register(
        nameof(PreviewSource), typeof(ImageSource), typeof(ElImage), new FrameworkPropertyMetadata(null));

    /// <summary>是否允许点击预览，默认 true。</summary>
    public static readonly DependencyProperty PreviewableProperty = DependencyProperty.Register(
        nameof(Previewable), typeof(bool), typeof(ElImage),
        new FrameworkPropertyMetadata(true, OnVisualInputChanged));

    /// <summary>图片填充方式，默认 <see cref="ElImageFit.Fill"/>。</summary>
    public static readonly DependencyProperty FitProperty = DependencyProperty.Register(
        nameof(Fit), typeof(ElImageFit), typeof(ElImage),
        new FrameworkPropertyMetadata(ElImageFit.Fill, OnVisualInputChanged));

    /// <summary>替代文本（用于无障碍名称），默认 null。</summary>
    public static readonly DependencyProperty AltProperty = DependencyProperty.Register(
        nameof(Alt), typeof(string), typeof(ElImage), new FrameworkPropertyMetadata(null));

    /// <summary>加载失败时显示的文本，默认“加载失败”。</summary>
    public static readonly DependencyProperty ErrorTextProperty = DependencyProperty.Register(
        nameof(ErrorText), typeof(string), typeof(ElImage), new FrameworkPropertyMetadata("加载失败"));

    /// <summary>是否处于加载失败态（只读），默认 false。</summary>
    public static readonly DependencyProperty HasErrorProperty = HasErrorPropertyKey.DependencyProperty;

    /// <summary>预览图片列表（多图预览），默认 null（回退到 <see cref="PreviewSource"/> / <see cref="Source"/> 单图）。</summary>
    public static readonly DependencyProperty PreviewSourceListProperty = DependencyProperty.Register(
        nameof(PreviewSourceList), typeof(IList<ImageSource>), typeof(ElImage),
        new FrameworkPropertyMetadata(null));

    /// <summary>打开预览时的初始索引（从 0 开始），默认 0。</summary>
    public static readonly DependencyProperty InitialIndexProperty = DependencyProperty.Register(
        nameof(InitialIndex), typeof(int), typeof(ElImage), new FrameworkPropertyMetadata(0));

    /// <summary>多图预览是否循环切换（首尾相连），默认 false。</summary>
    public static readonly DependencyProperty InfiniteProperty = DependencyProperty.Register(
        nameof(Infinite), typeof(bool), typeof(ElImage), new FrameworkPropertyMetadata(false));

    /// <summary>预览缩放步进倍率（每次放大 / 缩小的比例），默认 1.2。</summary>
    public static readonly DependencyProperty ZoomRateProperty = DependencyProperty.Register(
        nameof(ZoomRate), typeof(double), typeof(ElImage), new FrameworkPropertyMetadata(1.2d));

    /// <summary>预览最小缩放比例，默认 0.2。</summary>
    public static readonly DependencyProperty MinScaleProperty = DependencyProperty.Register(
        nameof(MinScale), typeof(double), typeof(ElImage), new FrameworkPropertyMetadata(0.2d));

    /// <summary>预览最大缩放比例，默认 7。</summary>
    public static readonly DependencyProperty MaxScaleProperty = DependencyProperty.Register(
        nameof(MaxScale), typeof(double), typeof(ElImage), new FrameworkPropertyMetadata(7d));

    /// <summary>预览时点击遮罩是否关闭，默认 true。</summary>
    public static readonly DependencyProperty HideOnClickModalProperty = DependencyProperty.Register(
        nameof(HideOnClickModal), typeof(bool), typeof(ElImage), new FrameworkPropertyMetadata(true));

    /// <summary>是否延迟加载图片（控件进入可视树后才赋值给 <see cref="Image"/>），默认 false。</summary>
    public static readonly DependencyProperty LazyProperty = DependencyProperty.Register(
        nameof(Lazy), typeof(bool), typeof(ElImage),
        new FrameworkPropertyMetadata(false, OnVisualInputChanged));

    /// <summary>占位层自定义模板（DataContext 为 <see cref="Source"/>），默认 null。</summary>
    public static readonly DependencyProperty PlaceholderTemplateProperty = DependencyProperty.Register(
        nameof(PlaceholderTemplate), typeof(DataTemplate), typeof(ElImage),
        new FrameworkPropertyMetadata(null, OnVisualInputChanged));

    /// <summary>错误层自定义模板（DataContext 为 <see cref="Source"/>），默认 null。</summary>
    public static readonly DependencyProperty ErrorTemplateProperty = DependencyProperty.Register(
        nameof(ErrorTemplate), typeof(DataTemplate), typeof(ElImage),
        new FrameworkPropertyMetadata(null, OnVisualInputChanged));

    /// <summary>图片源，默认 null。</summary>
    public ImageSource? Source
    {
        get => (ImageSource?)GetValue(SourceProperty);
        set => SetValue(SourceProperty, value);
    }

    /// <summary>预览时使用的图片源，默认 null。</summary>
    public ImageSource? PreviewSource
    {
        get => (ImageSource?)GetValue(PreviewSourceProperty);
        set => SetValue(PreviewSourceProperty, value);
    }

    /// <summary>是否允许点击预览，默认 true。</summary>
    public bool Previewable
    {
        get => (bool)GetValue(PreviewableProperty);
        set => SetValue(PreviewableProperty, value);
    }

    /// <summary>图片填充方式，默认 <see cref="ElImageFit.Fill"/>。</summary>
    public ElImageFit Fit
    {
        get => (ElImageFit)GetValue(FitProperty);
        set => SetValue(FitProperty, value);
    }

    /// <summary>替代文本，默认 null。</summary>
    public string? Alt
    {
        get => (string?)GetValue(AltProperty);
        set => SetValue(AltProperty, value);
    }

    /// <summary>加载失败时显示的文本，默认“加载失败”。</summary>
    public string ErrorText
    {
        get => ElLocale.ReadDefaultText(this, ErrorTextProperty, "el.image.error");
        set => SetValue(ErrorTextProperty, value);
    }

    /// <summary>是否处于加载失败态（只读）。</summary>
    public bool HasError => (bool)GetValue(HasErrorProperty);

    /// <summary>预览图片列表，默认 null。</summary>
    public IList<ImageSource>? PreviewSourceList
    {
        get => (IList<ImageSource>?)GetValue(PreviewSourceListProperty);
        set => SetValue(PreviewSourceListProperty, value);
    }

    /// <summary>打开预览时的初始索引，默认 0。</summary>
    public int InitialIndex
    {
        get => (int)GetValue(InitialIndexProperty);
        set => SetValue(InitialIndexProperty, value);
    }

    /// <summary>多图预览是否循环切换，默认 false。</summary>
    public bool Infinite
    {
        get => (bool)GetValue(InfiniteProperty);
        set => SetValue(InfiniteProperty, value);
    }

    /// <summary>预览缩放步进倍率，默认 1.2。</summary>
    public double ZoomRate
    {
        get => (double)GetValue(ZoomRateProperty);
        set => SetValue(ZoomRateProperty, value);
    }

    /// <summary>预览最小缩放比例，默认 0.2。</summary>
    public double MinScale
    {
        get => (double)GetValue(MinScaleProperty);
        set => SetValue(MinScaleProperty, value);
    }

    /// <summary>预览最大缩放比例，默认 7。</summary>
    public double MaxScale
    {
        get => (double)GetValue(MaxScaleProperty);
        set => SetValue(MaxScaleProperty, value);
    }

    /// <summary>预览时点击遮罩是否关闭，默认 true。</summary>
    public bool HideOnClickModal
    {
        get => (bool)GetValue(HideOnClickModalProperty);
        set => SetValue(HideOnClickModalProperty, value);
    }

    /// <summary>是否延迟加载图片，默认 false。</summary>
    public bool Lazy
    {
        get => (bool)GetValue(LazyProperty);
        set => SetValue(LazyProperty, value);
    }

    /// <summary>占位层自定义模板，默认 null。</summary>
    public DataTemplate? PlaceholderTemplate
    {
        get => (DataTemplate?)GetValue(PlaceholderTemplateProperty);
        set => SetValue(PlaceholderTemplateProperty, value);
    }

    /// <summary>错误层自定义模板，默认 null。</summary>
    public DataTemplate? ErrorTemplate
    {
        get => (DataTemplate?)GetValue(ErrorTemplateProperty);
        set => SetValue(ErrorTemplateProperty, value);
    }

    /// <inheritdoc />
    public override void OnApplyTemplate()
    {
        if (_image is not null)
        {
            _image.ImageFailed -= OnImageFailed;
        }

        if (_root is not null)
        {
            _root.MouseLeftButtonUp -= OnRootMouseLeftButtonUp;
        }

        base.OnApplyTemplate();
        ElLocale.ApplyDefaultText(this, ErrorTextProperty, "el.image.error");

        _root = GetTemplateChild(PartRoot) as Border;
        _image = GetTemplateChild(PartImage) as Image;
        _placeholder = GetTemplateChild(PartPlaceholder) as FrameworkElement;
        _error = GetTemplateChild(PartError) as FrameworkElement;
        _placeholderTemplate = GetTemplateChild(PartPlaceholderTemplate) as ContentPresenter;
        _errorTemplate = GetTemplateChild(PartErrorTemplate) as ContentPresenter;

        if (_image is not null)
        {
            _image.ImageFailed += OnImageFailed;
        }

        if (_root is not null)
        {
            _root.MouseLeftButtonUp += OnRootMouseLeftButtonUp;
        }

        UpdateVisuals();
    }

    private void OnImageFailed(object? sender, ExceptionRoutedEventArgs e) => SetValue(HasErrorPropertyKey, true);

    private void OnRootMouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (!Previewable || Source is null || !IsEnabled)
        {
            return;
        }

        ShowPreview();
        e.Handled = true;
    }

    private void UpdateVisuals()
    {
        var hasSource = Source is not null;
        var hasError = HasError;
        var ready = hasSource && (!Lazy || IsLoaded);
        if (_image is not null)
        {
            _image.Source = ready ? Source : null;
            _image.Stretch = ToStretch(Fit);
            _image.Visibility = ready && !hasError ? Visibility.Visible : Visibility.Collapsed;
        }

        var showPlaceholder = !ready && !hasError;
        var usePlaceholderTemplate = PlaceholderTemplate is not null;
        if (_placeholder is not null)
        {
            _placeholder.Visibility = showPlaceholder && !usePlaceholderTemplate ? Visibility.Visible : Visibility.Collapsed;
        }

        if (_placeholderTemplate is not null)
        {
            _placeholderTemplate.Content = Source;
            _placeholderTemplate.Visibility = showPlaceholder && usePlaceholderTemplate ? Visibility.Visible : Visibility.Collapsed;
        }

        var useErrorTemplate = ErrorTemplate is not null;
        if (_error is not null)
        {
            _error.Visibility = hasError && !useErrorTemplate ? Visibility.Visible : Visibility.Collapsed;
        }

        if (_errorTemplate is not null)
        {
            _errorTemplate.Content = Source;
            _errorTemplate.Visibility = hasError && useErrorTemplate ? Visibility.Visible : Visibility.Collapsed;
        }

        if (_root is not null)
        {
            _root.Cursor = Previewable && hasSource && !hasError ? Cursors.Hand : null;
        }

        if (Alt is not null)
        {
            AutomationProperties.SetName(this, Alt);
        }
    }

    private void ShowPreview()
    {
        if (Source is null)
        {
            return;
        }

        var sources = PreviewSourceList is { Count: > 0 }
            ? PreviewSourceList.ToList()
            : new List<ImageSource> { PreviewSource ?? Source };
        var index = Math.Clamp(InitialIndex, 0, sources.Count - 1);
        var scale = new ScaleTransform(1d, 1d);
        var previewImage = new Image
        {
            Source = sources[index],
            Stretch = Stretch.Uniform,
            MaxWidth = ReadDoubleToken("ElImagePreviewMaxWidth", 900d),
            MaxHeight = ReadDoubleToken("ElImagePreviewMaxHeight", 600d),
            RenderTransform = scale,
            RenderTransformOrigin = new Point(0.5d, 0.5d),
        };

        OverlayHandle? handle = null;
        void ApplyScale(double factor)
        {
            var min = Math.Max(0.05d, MinScale);
            var max = Math.Max(min, MaxScale);
            var next = Math.Clamp(scale.ScaleX * factor, min, max);
            scale.ScaleX = next;
            scale.ScaleY = next;
        }

        var toolbar = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Center,
            Margin = ReadThicknessToken("ElImagePreviewToolbarGap", new Thickness(0, 10, 0, 0)),
        };
        var buttonGap = ReadThicknessToken("ElImagePreviewGap", new Thickness(10, 0, 0, 0));
        ElButton CreateButton(string content)
        {
            var button = new ElButton { Content = content, Size = ElSize.Small, Margin = buttonGap };
            toolbar.Children.Add(button);
            return button;
        }

        var locale = ElLocale.For(this);
        var prevButton = CreateButton(locale.ImagePrevText);
        var nextButton = CreateButton(locale.ImageNextText);
        var zoomInButton = CreateButton(locale.ImageZoomInText);
        var zoomOutButton = CreateButton(locale.ImageZoomOutText);
        var closeButton = CreateButton(locale.ImageCloseText);

        void ShowCurrent()
        {
            previewImage.Source = sources[index];
            prevButton.IsEnabled = Infinite || index > 0;
            nextButton.IsEnabled = Infinite || index < sources.Count - 1;
        }

        void Move(int delta)
        {
            if (sources.Count <= 1)
            {
                return;
            }

            var next = index + delta;
            if (next < 0)
            {
                next = Infinite ? sources.Count - 1 : 0;
            }
            else if (next >= sources.Count)
            {
                next = Infinite ? 0 : sources.Count - 1;
            }

            index = next;
            ShowCurrent();
        }

        prevButton.Visibility = sources.Count > 1 ? Visibility.Visible : Visibility.Collapsed;
        nextButton.Visibility = sources.Count > 1 ? Visibility.Visible : Visibility.Collapsed;
        prevButton.Click += (_, _) => Move(-1);
        nextButton.Click += (_, _) => Move(1);
        zoomInButton.Click += (_, _) => ApplyScale(Math.Max(1.01d, ZoomRate));
        zoomOutButton.Click += (_, _) => ApplyScale(1d / Math.Max(1.01d, ZoomRate));
        closeButton.Click += (_, _) => handle?.Close();
        previewImage.MouseWheel += (_, e) =>
        {
            ApplyScale(e.Delta > 0 ? Math.Max(1.01d, ZoomRate) : 1d / Math.Max(1.01d, ZoomRate));
            e.Handled = true;
        };
        ShowCurrent();

        var panel = new StackPanel
        {
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
        };
        panel.Children.Add(previewImage);
        panel.Children.Add(toolbar);

        var surface = new Border
        {
            Child = panel,
            Padding = ReadThicknessToken("ElImagePreviewPadding", new Thickness(16)),
            BorderThickness = ReadThicknessToken("ElPopupBorderWidth", new Thickness(1)),
            CornerRadius = ReadCornerRadiusToken("ElImagePreviewRadius", new CornerRadius(4)),
        };
        surface.SetResourceReference(Border.BackgroundProperty, "ElBrushBgOverlay");
        surface.SetResourceReference(Border.BorderBrushProperty, "ElBrushBorderLight");

        var options = new OverlayOptions
        {
            Placement = OverlayPlacement.ViewportCenter,
            Offset = 0,
            Padding = 0,
            Modal = true,
            DismissOnClickOutside = HideOnClickModal,
            DismissOnEscape = true,
        };
        handle = OverlayManager.Show(this, surface, options);
    }

    private static Stretch ToStretch(ElImageFit fit) => fit switch
    {
        ElImageFit.Contain => Stretch.Uniform,
        ElImageFit.Cover => Stretch.UniformToFill,
        ElImageFit.None => Stretch.None,
        ElImageFit.ScaleDown => Stretch.Uniform,
        _ => Stretch.Fill,
    };

    private static void OnVisualInputChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var image = (ElImage)d;
        if (e.Property == SourceProperty)
        {
            image.SetValue(HasErrorPropertyKey, false);
        }

        image.UpdateVisuals();
    }

    private double ReadDoubleToken(string key, double fallback) =>
        TryFindResource(key) is double value ? value : fallback;

    private Thickness ReadThicknessToken(string key, Thickness fallback) =>
        TryFindResource(key) is Thickness value ? value : fallback;

    private CornerRadius ReadCornerRadiusToken(string key, CornerRadius fallback) =>
        TryFindResource(key) is CornerRadius value ? value : fallback;
}
