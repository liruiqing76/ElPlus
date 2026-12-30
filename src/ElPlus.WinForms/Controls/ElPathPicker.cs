using System.ComponentModel;
using System.Drawing;
using System.IO;

namespace ElPlus.WinForms;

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

/// <summary>路径选择器：输入框 + 浏览按钮。</summary>
public class ElPathPicker : ElControlBase
{
    private const float DefaultWidthDip = 360f;
    private const float DefaultHeightDip = 32f;
    private const float ButtonWidthDip = 88f;
    private const float RightPadDip = 4f;

    private readonly ElInput _input;
    private readonly ElButton _button;
    private string _filter = string.Empty;
    private string _dialogTitle = string.Empty;
    private string _placeholder = string.Empty;
    private string _buttonText = string.Empty;

    /// <summary>初始化路径选择器。</summary>
    public ElPathPicker()
    {
        Size = new Size(360, 32);
        _input = new ElInput { Dock = DockStyle.Fill };
        _button = new ElButton { Dock = DockStyle.Right };
        _button.Click += (_, _) => Browse();
        _input.TextChanged += (_, _) =>
        {
            OnTextChanged(EventArgs.Empty);
            PathChanged?.Invoke(this, Path);
        };
        Controls.Add(_input);
        Controls.Add(_button);
        ApplyMetrics();
        ApplyLocale();
    }

    /// <summary>当前路径。</summary>
    [Browsable(true)]
    [DefaultValue("")]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string Path
    {
        get => _input.Text;
        set => _input.Text = value ?? string.Empty;
    }

    /// <summary>选择模式。</summary>
    [DefaultValue(ElPathPickerMode.OpenFile)]
    public ElPathPickerMode Mode { get; set; } = ElPathPickerMode.OpenFile;

    /// <summary>文件过滤器，默认取 <see cref="ElWinLocale"/> 文案（中文为“所有文件|*.*”）。</summary>
    [DefaultValue("")]
    public string Filter
    {
        get => _filter.Length > 0 ? _filter : ElWinLocale.Current.Get("el.common.allFilesFilter");
        set => _filter = value ?? string.Empty;
    }

    /// <summary>对话框标题，默认取 <see cref="ElWinLocale"/> 文案（中文为“请选择路径”）。</summary>
    [DefaultValue("")]
    public string DialogTitle
    {
        get => _dialogTitle.Length > 0 ? _dialogTitle : ElWinLocale.Current.Get("el.common.pathDialogTitle");
        set => _dialogTitle = value ?? string.Empty;
    }

    /// <summary>占位文本，默认取 <see cref="ElWinLocale"/> 文案（中文为“请选择路径”）。</summary>
    [DefaultValue("")]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string Placeholder
    {
        get => _placeholder.Length > 0 ? _placeholder : ElWinLocale.Current.Get("el.common.pathPlaceholder");
        set
        {
            _placeholder = value ?? string.Empty;
            _input.Placeholder = Placeholder;
        }
    }

    /// <summary>按钮文本，默认取 <see cref="ElWinLocale"/> 文案（中文为“浏览...”）。</summary>
    [DefaultValue("")]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string ButtonText
    {
        get => _buttonText.Length > 0 ? _buttonText : ElWinLocale.Current.Get("el.common.browse");
        set
        {
            _buttonText = value ?? string.Empty;
            _button.Text = ButtonText;
        }
    }

    /// <summary>是否只读。</summary>
    [DefaultValue(false)]
    public bool Readonly
    {
        get => _input.Readonly;
        set => _input.Readonly = value;
    }

    /// <summary>路径变化事件。</summary>
    public event EventHandler<string>? PathChanged;

    /// <inheritdoc />
    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        ApplyMetrics();
        ApplyLocale();
    }

    /// <inheritdoc />
    protected override void OnDpiChangedAfterParent(EventArgs e)
    {
        base.OnDpiChangedAfterParent(e);
        ApplyMetrics();
    }

    /// <inheritdoc />
    protected override void OnLocaleChanged()
    {
        base.OnLocaleChanged();
        ApplyLocale();
    }

    private void ApplyMetrics()
    {
        _button.Width = ScaleDip(ButtonWidthDip);
        Padding = new Padding(0, 0, ScaleDip(RightPadDip), 0);
    }

    private void ApplyLocale()
    {
        _button.Text = ButtonText;
        _input.Placeholder = Placeholder;
    }

    private void Browse()
    {
        var selected = Mode switch
        {
            ElPathPickerMode.SaveFile => PickSave(),
            ElPathPickerMode.Folder => PickFolder(),
            _ => PickOpen(),
        };
        if (!string.IsNullOrWhiteSpace(selected))
        {
            Path = selected!;
        }
    }

    private string? PickOpen()
    {
        using var dialog = new OpenFileDialog { Title = DialogTitle, Filter = Filter, CheckFileExists = true, FileName = Path };
        TrySetInitialDirectory(dialog, Path);
        return dialog.ShowDialog() == DialogResult.OK ? dialog.FileName : null;
    }

    private string? PickSave()
    {
        using var dialog = new SaveFileDialog { Title = DialogTitle, Filter = Filter, FileName = Path, OverwritePrompt = true };
        TrySetInitialDirectory(dialog, Path);
        return dialog.ShowDialog() == DialogResult.OK ? dialog.FileName : null;
    }

    private string? PickFolder()
    {
        using var dialog = new FolderBrowserDialog { Description = DialogTitle, SelectedPath = Directory.Exists(Path) ? Path : string.Empty, ShowNewFolderButton = true };
        return dialog.ShowDialog() == DialogResult.OK ? dialog.SelectedPath : null;
    }

    private static void TrySetInitialDirectory(FileDialog dialog, string? path)
    {
        if (string.IsNullOrWhiteSpace(path)) return;
        var dir = Directory.Exists(path) ? path : System.IO.Path.GetDirectoryName(path);
        if (!string.IsNullOrWhiteSpace(dir) && Directory.Exists(dir)) dialog.InitialDirectory = dir;
    }

    /// <inheritdoc />
    protected override void Render(Graphics g, ElWinTheme theme, RectangleF bounds)
    {
    }
}
