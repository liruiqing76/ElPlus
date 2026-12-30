using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Microsoft.Win32;

namespace ElPlus;

/// <summary>路径选择模式。</summary>
public enum ElPathPickerMode
{
    /// <summary>选择已有文件。</summary>
    OpenFile,
    /// <summary>选择保存路径。</summary>
    SaveFile,
    /// <summary>选择文件夹。</summary>
    Folder
}

/// <summary>
/// 路径选择器。用法：<c>&lt;el:ElPathPicker Path="{Binding FilePath}" Mode="OpenFile" /&gt;</c>。
/// <para>由输入框 + 浏览按钮组成；按钮打开系统对话框并回填路径。</para>
/// <para>可通过 <see cref="PathPicking"/> 事件取消或直接提供路径，也可通过 <see cref="DialogService"/> 注入自定义选择器。</para>
/// </summary>
[TemplatePart(Name = PartInput, Type = typeof(ElInput))]
[TemplatePart(Name = PartBrowse, Type = typeof(Button))]
public class ElPathPicker : Control
{
    /// <summary>输入框部件名。</summary>
    public const string PartInput = "PART_Input";
    /// <summary>浏览按钮部件名。</summary>
    public const string PartBrowse = "PART_Browse";

    private ElInput? _input;
    private Button? _browseButton;

    static ElPathPicker()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(ElPathPicker), new FrameworkPropertyMetadata(typeof(ElPathPicker)));
    }

    /// <summary>当前路径（双向绑定）。</summary>
    public static readonly DependencyProperty PathProperty = DependencyProperty.Register(
        nameof(Path), typeof(string), typeof(ElPathPicker),
        new FrameworkPropertyMetadata(string.Empty, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault));

    /// <summary>选择模式。</summary>
    public static readonly DependencyProperty ModeProperty = DependencyProperty.Register(
        nameof(Mode), typeof(ElPathPickerMode), typeof(ElPathPicker),
        new FrameworkPropertyMetadata(ElPathPickerMode.OpenFile));

    /// <summary>文件过滤器（OpenFile/SaveFile 有效），如 "文本文件|*.txt|所有文件|*.*"；默认取 <see cref="ElLocale"/> 文案。</summary>
    public static readonly DependencyProperty FilterProperty = DependencyProperty.Register(
        nameof(Filter), typeof(string), typeof(ElPathPicker),
        new FrameworkPropertyMetadata("所有文件|*.*"));

    /// <summary>对话框标题；默认取 <see cref="ElLocale"/> 文案（中文为“请选择路径”）。</summary>
    public static readonly DependencyProperty DialogTitleProperty = DependencyProperty.Register(
        nameof(DialogTitle), typeof(string), typeof(ElPathPicker),
        new FrameworkPropertyMetadata("请选择路径"));

    /// <summary>输入框占位文本；默认取 <see cref="ElLocale"/> 文案（中文为“请选择路径”）。</summary>
    public static readonly DependencyProperty PlaceholderProperty = DependencyProperty.Register(
        nameof(Placeholder), typeof(string), typeof(ElPathPicker),
        new FrameworkPropertyMetadata("请选择路径"));

    /// <summary>按钮文本；默认取 <see cref="ElLocale"/> 文案（中文为“浏览...”）。</summary>
    public static readonly DependencyProperty ButtonTextProperty = DependencyProperty.Register(
        nameof(ButtonText), typeof(string), typeof(ElPathPicker),
        new FrameworkPropertyMetadata("浏览..."));

    /// <summary>是否允许手工编辑路径。</summary>
    public static readonly DependencyProperty IsReadOnlyProperty = DependencyProperty.Register(
        nameof(IsReadOnly), typeof(bool), typeof(ElPathPicker),
        new FrameworkPropertyMetadata(false));

    /// <summary>默认文件名（SaveFile）。</summary>
    public static readonly DependencyProperty FileNameProperty = DependencyProperty.Register(
        nameof(FileName), typeof(string), typeof(ElPathPicker),
        new FrameworkPropertyMetadata(string.Empty));

    /// <summary>控件尺寸；null 表示继承作用域。</summary>
    public static readonly DependencyProperty SizeProperty = ElSizeScope.AddOwner(typeof(ElPathPicker));

    /// <summary>当前路径。</summary>
    public string Path { get => (string)GetValue(PathProperty); set => SetValue(PathProperty, value); }
    /// <summary>选择模式。</summary>
    public ElPathPickerMode Mode { get => (ElPathPickerMode)GetValue(ModeProperty); set => SetValue(ModeProperty, value); }
    /// <summary>文件过滤器，默认取 <see cref="ElLocale"/> 文案（中文为“所有文件|*.*”）。</summary>
    public string Filter
    {
        get => ElLocale.ReadDefaultText(this, FilterProperty, "el.common.allFilesFilter");
        set => SetValue(FilterProperty, value);
    }
    /// <summary>对话框标题，默认取 <see cref="ElLocale"/> 文案（中文为“请选择路径”）。</summary>
    public string DialogTitle
    {
        get => ElLocale.ReadDefaultText(this, DialogTitleProperty, "el.common.pathDialogTitle");
        set => SetValue(DialogTitleProperty, value);
    }
    /// <summary>输入框占位文本，默认取 <see cref="ElLocale"/> 文案（中文为“请选择路径”）。</summary>
    public string Placeholder
    {
        get => ElLocale.ReadDefaultText(this, PlaceholderProperty, "el.common.pathPlaceholder");
        set => SetValue(PlaceholderProperty, value);
    }
    /// <summary>按钮文本，默认取 <see cref="ElLocale"/> 文案（中文为“浏览...”）。</summary>
    public string ButtonText
    {
        get => ElLocale.ReadDefaultText(this, ButtonTextProperty, "el.common.browse");
        set => SetValue(ButtonTextProperty, value);
    }
    /// <summary>是否只读。</summary>
    public bool IsReadOnly { get => (bool)GetValue(IsReadOnlyProperty); set => SetValue(IsReadOnlyProperty, value); }
    /// <summary>默认文件名。</summary>
    public string FileName { get => (string)GetValue(FileNameProperty); set => SetValue(FileNameProperty, value); }
    /// <summary>控件尺寸。</summary>
    public ElSize? Size { get => ElSizeScope.GetSize(this); set => ElSizeScope.SetSize(this, value); }

    /// <summary>点击浏览按钮时触发，可取消或提供结果路径（不打开系统对话框）。</summary>
    public event EventHandler<ElPathPickingEventArgs>? PathPicking;

    /// <summary>可选的路径选择服务；设置后优先于内置系统对话框，返回 null / 空白表示取消。</summary>
    public Func<ElPathPicker, string?>? DialogService { get; set; }

    /// <summary>路径变化事件。</summary>
    public event EventHandler<string>? PathChanged;

    /// <inheritdoc />
    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        if (_browseButton != null)
        {
            _browseButton.Click -= OnBrowseClick;
        }

        _input = GetTemplateChild(PartInput) as ElInput;
        _browseButton = GetTemplateChild(PartBrowse) as Button;
        if (_browseButton != null)
        {
            _browseButton.Click += OnBrowseClick;
        }

        ElLocale.ApplyDefaultText(this, FilterProperty, "el.common.allFilesFilter");
        ElLocale.ApplyDefaultText(this, DialogTitleProperty, "el.common.pathDialogTitle");
        ElLocale.ApplyDefaultText(this, PlaceholderProperty, "el.common.pathPlaceholder");
        ElLocale.ApplyDefaultText(this, ButtonTextProperty, "el.common.browse");
    }

    private void OnBrowseClick(object sender, RoutedEventArgs e)
    {
        var args = new ElPathPickingEventArgs(Mode, DialogTitle, Filter);
        PathPicking?.Invoke(this, args);
        if (args.Cancel)
        {
            return;
        }

        var selected = args.SelectedPath ?? DialogService?.Invoke(this) ?? Mode switch
        {
            ElPathPickerMode.SaveFile => PickSaveFile(),
            ElPathPickerMode.Folder => PickFolder(),
            _ => PickOpenFile(),
        };

        if (string.IsNullOrWhiteSpace(selected))
        {
            return;
        }

        Path = selected;
        PathChanged?.Invoke(this, selected);
    }

    private string? PickOpenFile()
    {
        var dialog = new OpenFileDialog
        {
            Title = DialogTitle,
            Filter = Filter,
            CheckFileExists = true,
            FileName = FileName
        };
        TrySetInitialDirectory(dialog, Path);
        return dialog.ShowDialog() == true ? dialog.FileName : null;
    }

    private string? PickSaveFile()
    {
        var dialog = new SaveFileDialog
        {
            Title = DialogTitle,
            Filter = Filter,
            FileName = string.IsNullOrWhiteSpace(FileName) ? Path : FileName,
            OverwritePrompt = true,
        };
        TrySetInitialDirectory(dialog, Path);
        return dialog.ShowDialog() == true ? dialog.FileName : null;
    }

    private string? PickFolder()
    {
        var dialog = new OpenFolderDialog
        {
            Title = DialogTitle,
            Multiselect = false,
        };
        if (!string.IsNullOrWhiteSpace(Path) && Directory.Exists(Path))
        {
            dialog.InitialDirectory = Path;
        }
        return dialog.ShowDialog() == true ? dialog.FolderName : null;
    }

    private static void TrySetInitialDirectory(FileDialog dialog, string? path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            return;
        }

        var dir = Directory.Exists(path) ? path : System.IO.Path.GetDirectoryName(path);
        if (!string.IsNullOrWhiteSpace(dir) && Directory.Exists(dir))
        {
            dialog.InitialDirectory = dir;
        }
    }
}
