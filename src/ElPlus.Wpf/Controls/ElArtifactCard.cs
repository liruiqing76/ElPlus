using System.Windows;
using System.Windows.Controls;

namespace ElPlus;

/// <summary>
/// AI 生成产物卡片：展示文件 / 图表 / 代码产物的标题、副标题、尺寸与内容预览，并提供下载动作入口。
/// <para>
/// 点击下载按钮触发 <see cref="DownloadRequested"/>；控件不自行读写文件，由消费方决定保存 / 打开方式。
/// </para>
/// </summary>
[TemplatePart(Name = PartBorder, Type = typeof(Border))]
[TemplatePart(Name = PartActionButton, Type = typeof(Button))]
public class ElArtifactCard : Control
{
    /// <summary>模板外框部件名。</summary>
    public const string PartBorder = "PART_Border";

    /// <summary>下载按钮部件名。</summary>
    public const string PartActionButton = "PART_ActionButton";

    private Button? _actionButton;

    static ElArtifactCard()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(ElArtifactCard), new FrameworkPropertyMetadata(typeof(ElArtifactCard)));
    }

    /// <summary>产物标题，默认“未命名产物”。</summary>
    public static readonly DependencyProperty TitleProperty = DependencyProperty.Register(
        nameof(Title),
        typeof(string),
        typeof(ElArtifactCard),
        new FrameworkPropertyMetadata("未命名产物"));

    /// <summary>产物类型（文件 / 图表 / 代码），默认 <see cref="ElArtifactKind.File"/>；决定类型徽标的文本与语义色。</summary>
    public static readonly DependencyProperty KindProperty = DependencyProperty.Register(
        nameof(Kind),
        typeof(ElArtifactKind),
        typeof(ElArtifactCard),
        new FrameworkPropertyMetadata(ElArtifactKind.File));

    /// <summary>副标题（如文件路径 / 生成说明）；null 或空白表示不展示。</summary>
    public static readonly DependencyProperty SubtitleProperty = DependencyProperty.Register(
        nameof(Subtitle),
        typeof(string),
        typeof(ElArtifactCard),
        new FrameworkPropertyMetadata(null));

    /// <summary>内容预览文本（如代码片段 / 图表摘要）；null 或空白表示不展示。</summary>
    public static readonly DependencyProperty PreviewProperty = DependencyProperty.Register(
        nameof(Preview),
        typeof(string),
        typeof(ElArtifactCard),
        new FrameworkPropertyMetadata(null));

    /// <summary>右侧附属信息（如文件大小 / 行数）；null 或空白表示不展示。</summary>
    public static readonly DependencyProperty SizeTextProperty = DependencyProperty.Register(
        nameof(SizeText),
        typeof(string),
        typeof(ElArtifactCard),
        new FrameworkPropertyMetadata(null));

    /// <summary>下载按钮文案，默认“下载”。</summary>
    public static readonly DependencyProperty DownloadTextProperty = DependencyProperty.Register(
        nameof(DownloadText),
        typeof(string),
        typeof(ElArtifactCard),
        new FrameworkPropertyMetadata("下载"));

    /// <summary>产物标题。</summary>
    public string Title
    {
        get => (string)GetValue(TitleProperty);
        set => SetValue(TitleProperty, value);
    }

    /// <summary>产物类型。</summary>
    public ElArtifactKind Kind
    {
        get => (ElArtifactKind)GetValue(KindProperty);
        set => SetValue(KindProperty, value);
    }

    /// <summary>副标题；未设置时为 null。</summary>
    public string? Subtitle
    {
        get => (string?)GetValue(SubtitleProperty);
        set => SetValue(SubtitleProperty, value);
    }

    /// <summary>内容预览文本；未设置时为 null。</summary>
    public string? Preview
    {
        get => (string?)GetValue(PreviewProperty);
        set => SetValue(PreviewProperty, value);
    }

    /// <summary>右侧附属信息；未设置时为 null。</summary>
    public string? SizeText
    {
        get => (string?)GetValue(SizeTextProperty);
        set => SetValue(SizeTextProperty, value);
    }

    /// <summary>下载按钮文案。</summary>
    public string DownloadText
    {
        get => (string)GetValue(DownloadTextProperty);
        set => SetValue(DownloadTextProperty, value);
    }

    /// <summary>用户点击下载按钮时触发；由宿主决定保存或打开产物。</summary>
    public event EventHandler? DownloadRequested;

    /// <inheritdoc />
    public override void OnApplyTemplate()
    {
        if (_actionButton is not null)
        {
            _actionButton.Click -= OnActionClick;
        }

        base.OnApplyTemplate();
        _ = GetTemplateChild(PartBorder);
        _actionButton = GetTemplateChild(PartActionButton) as Button;
        if (_actionButton is not null)
        {
            _actionButton.Click += OnActionClick;
        }
    }

    private void OnActionClick(object sender, RoutedEventArgs e) => DownloadRequested?.Invoke(this, EventArgs.Empty);
}
