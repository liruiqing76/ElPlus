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

    private static readonly DependencyPropertyKey HasErrorPropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(HasError), typeof(bool), typeof(ElImage), new FrameworkPropertyMetadata(false));

    private Border? _root;
    private Image? _image;
    private FrameworkElement? _placeholder;
    private FrameworkElement? _error;

    static ElImage()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(ElImage), new FrameworkPropertyMetadata(typeof(ElImage)));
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
        get => (string?)GetValue(ErrorTextProperty) ?? "加载失败";
        set => SetValue(ErrorTextProperty, value);
    }

    /// <summary>是否处于加载失败态（只读）。</summary>
    public bool HasError => (bool)GetValue(HasErrorProperty);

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

        _root = GetTemplateChild(PartRoot) as Border;
        _image = GetTemplateChild(PartImage) as Image;
        _placeholder = GetTemplateChild(PartPlaceholder) as FrameworkElement;
        _error = GetTemplateChild(PartError) as FrameworkElement;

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
        if (_image is not null)
        {
            _image.Source = hasSource ? Source : null;
            _image.Stretch = ToStretch(Fit);
            _image.Visibility = hasSource && !hasError ? Visibility.Visible : Visibility.Collapsed;
        }

        if (_placeholder is not null)
        {
            _placeholder.Visibility = !hasSource && !hasError ? Visibility.Visible : Visibility.Collapsed;
        }

        if (_error is not null)
        {
            _error.Visibility = hasError ? Visibility.Visible : Visibility.Collapsed;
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

        var previewImage = new Image
        {
            Source = PreviewSource ?? Source,
            Stretch = Stretch.Uniform,
            MaxWidth = ReadDoubleToken("ElImagePreviewMaxWidth", 900d),
            MaxHeight = ReadDoubleToken("ElImagePreviewMaxHeight", 600d),
        };

        var closeButton = new ElButton
        {
            Content = "关闭",
            Size = ElSize.Small,
            HorizontalAlignment = HorizontalAlignment.Center,
            Margin = ReadThicknessToken("ElImagePreviewToolbarGap", new Thickness(0, 10, 0, 0)),
        };

        var panel = new StackPanel
        {
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
        };
        panel.Children.Add(previewImage);
        panel.Children.Add(closeButton);

        var surface = new Border
        {
            Child = panel,
            Padding = ReadThicknessToken("ElImagePreviewPadding", new Thickness(16)),
            BorderThickness = ReadThicknessToken("ElPopupBorderWidth", new Thickness(1)),
            CornerRadius = ReadCornerRadiusToken("ElImagePreviewRadius", new CornerRadius(4)),
        };
        surface.SetResourceReference(Border.BackgroundProperty, "ElBrushBgOverlay");
        surface.SetResourceReference(Border.BorderBrushProperty, "ElBrushBorderLight");

        OverlayHandle? handle = null;
        closeButton.Click += (_, _) => handle?.Close();
        var options = new OverlayOptions
        {
            Placement = OverlayPlacement.ViewportCenter,
            Offset = 0,
            Padding = 0,
            Modal = true,
            DismissOnClickOutside = true,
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
