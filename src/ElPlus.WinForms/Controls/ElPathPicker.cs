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
    private readonly ElInput _input;
    private readonly ElButton _button;

    /// <summary>初始化路径选择器。</summary>
    public ElPathPicker()
    {
        Size = new Size(360, 32);
        _input = new ElInput { Dock = DockStyle.Fill };
        _button = new ElButton { Text = "浏览...", Width = 88, Dock = DockStyle.Right };
        _button.Click += (_, _) => Browse();
        _input.TextChanged += (_, _) =>
        {
            OnTextChanged(EventArgs.Empty);
            PathChanged?.Invoke(this, Path);
        };
        Controls.Add(_input);
        Controls.Add(_button);
        Padding = new Padding(0, 0, 4, 0);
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

    /// <summary>文件过滤器。</summary>
    [DefaultValue("所有文件|*.*")]
    public string Filter { get; set; } = "所有文件|*.*";

    /// <summary>对话框标题。</summary>
    [DefaultValue("请选择路径")]
    public string DialogTitle { get; set; } = "请选择路径";

    /// <summary>占位文本。</summary>
    [DefaultValue("请选择路径")]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string Placeholder
    {
        get => _input.Placeholder;
        set => _input.Placeholder = value ?? string.Empty;
    }

    /// <summary>按钮文本。</summary>
    [DefaultValue("浏览...")]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string ButtonText
    {
        get => _button.Text;
        set => _button.Text = value ?? string.Empty;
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
