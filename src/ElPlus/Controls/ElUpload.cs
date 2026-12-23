using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using Microsoft.Win32;

namespace ElPlus;

/// <summary>
/// Element Plus 风格上传控件。用法：
/// <c>&lt;el:ElUpload Transport="{Binding Uploader}" AutoUpload="True" /&gt;</c>。
/// <para>
/// 对应 Element Plus 的 <c>el-upload</c>：支持点击选择（<see cref="SelectFiles"/>）与拖拽添加（<see cref="Drag"/>）、
/// 文件列表、自动 / 手动上传（<see cref="AutoUpload"/> / <see cref="Submit"/>）、进度、大小与数量校验
/// （<see cref="MaxSize"/> / <see cref="Limit"/>）与取消（<see cref="Abort"/>）。
/// 上传动作通过抽象 <see cref="IUploadTransport"/> 完成，库不耦合 HTTP 客户端。
/// </para>
/// </summary>
[TemplatePart(Name = PartSelect, Type = typeof(Button))]
[TemplatePart(Name = PartList, Type = typeof(ItemsControl))]
public class ElUpload : Control
{
    /// <summary>「点击上传」按钮部件名。</summary>
    public const string PartSelect = "PART_Select";

    /// <summary>文件列表部件名。</summary>
    public const string PartList = "PART_List";

    private static readonly DependencyPropertyKey IsDragOverPropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(IsDragOver),
        typeof(bool),
        typeof(ElUpload),
        new FrameworkPropertyMetadata(false));

    private static readonly DependencyPropertyKey HasFilesPropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(HasFiles),
        typeof(bool),
        typeof(ElUpload),
        new FrameworkPropertyMetadata(false));

    private readonly Dictionary<string, CancellationTokenSource> _cancellations = new(StringComparer.Ordinal);
    private Button? _selectButton;
    private ItemsControl? _listControl;

    static ElUpload()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(ElUpload), new FrameworkPropertyMetadata(typeof(ElUpload)));
    }

    /// <summary>初始化上传控件，开启拖拽支持并监听文件列表变化。</summary>
    public ElUpload()
    {
        AllowDrop = true;
        Files.CollectionChanged += OnFilesCollectionChanged;
    }

    /// <summary>文件列表（自动反映添加、移除与清空）。</summary>
    public ObservableCollection<ElUploadFile> Files { get; } = new();

    /// <summary>上传传输器；未设置时上传会直接失败并给出提示。</summary>
    public static readonly DependencyProperty TransportProperty = DependencyProperty.Register(
        nameof(Transport),
        typeof(IUploadTransport),
        typeof(ElUpload),
        new FrameworkPropertyMetadata(null));

    /// <summary>是否选择文件后自动上传，默认 true。</summary>
    public static readonly DependencyProperty AutoUploadProperty = DependencyProperty.Register(
        nameof(AutoUpload),
        typeof(bool),
        typeof(ElUpload),
        new FrameworkPropertyMetadata(true));

    /// <summary>是否允许多选（及拖拽多个文件），默认 false。</summary>
    public static readonly DependencyProperty MultipleProperty = DependencyProperty.Register(
        nameof(Multiple),
        typeof(bool),
        typeof(ElUpload),
        new FrameworkPropertyMetadata(false));

    /// <summary>文件类型过滤（如 <c>.png,.jpg</c>），默认 null 表示不过滤。</summary>
    public static readonly DependencyProperty AcceptProperty = DependencyProperty.Register(
        nameof(Accept),
        typeof(string),
        typeof(ElUpload),
        new FrameworkPropertyMetadata(null));

    /// <summary>单文件大小上限（字节）；0（默认）表示不限制。</summary>
    public static readonly DependencyProperty MaxSizeProperty = DependencyProperty.Register(
        nameof(MaxSize),
        typeof(long),
        typeof(ElUpload),
        new FrameworkPropertyMetadata(0L));

    /// <summary>文件数量上限；0（默认）表示不限制。</summary>
    public static readonly DependencyProperty LimitProperty = DependencyProperty.Register(
        nameof(Limit),
        typeof(int),
        typeof(ElUpload),
        new FrameworkPropertyMetadata(0));

    /// <summary>是否允许拖拽文件到控件上添加，默认 true。</summary>
    public static readonly DependencyProperty DragProperty = DependencyProperty.Register(
        nameof(Drag),
        typeof(bool),
        typeof(ElUpload),
        new FrameworkPropertyMetadata(true));

    /// <summary>是否显示文件列表，默认 true。</summary>
    public static readonly DependencyProperty ShowFileListProperty = DependencyProperty.Register(
        nameof(ShowFileList),
        typeof(bool),
        typeof(ElUpload),
        new FrameworkPropertyMetadata(true));

    /// <summary>是否正在拖拽文件经过控件（只读）。</summary>
    public static readonly DependencyProperty IsDragOverProperty = IsDragOverPropertyKey.DependencyProperty;

    /// <summary>当前是否有文件（只读）。</summary>
    public static readonly DependencyProperty HasFilesProperty = HasFilesPropertyKey.DependencyProperty;

    /// <summary>上传传输器，默认 null。</summary>
    public IUploadTransport? Transport
    {
        get => (IUploadTransport?)GetValue(TransportProperty);
        set => SetValue(TransportProperty, value);
    }

    /// <summary>是否自动上传，默认 true。</summary>
    public bool AutoUpload
    {
        get => (bool)GetValue(AutoUploadProperty);
        set => SetValue(AutoUploadProperty, value);
    }

    /// <summary>是否允许多选，默认 false。</summary>
    public bool Multiple
    {
        get => (bool)GetValue(MultipleProperty);
        set => SetValue(MultipleProperty, value);
    }

    /// <summary>文件类型过滤，默认 null。</summary>
    public string? Accept
    {
        get => (string?)GetValue(AcceptProperty);
        set => SetValue(AcceptProperty, value);
    }

    /// <summary>单文件大小上限（字节），0 表示不限制。</summary>
    public long MaxSize
    {
        get => (long)GetValue(MaxSizeProperty);
        set => SetValue(MaxSizeProperty, value);
    }

    /// <summary>文件数量上限，0 表示不限制。</summary>
    public int Limit
    {
        get => (int)GetValue(LimitProperty);
        set => SetValue(LimitProperty, value);
    }

    /// <summary>是否允许拖拽添加，默认 true。</summary>
    public bool Drag
    {
        get => (bool)GetValue(DragProperty);
        set => SetValue(DragProperty, value);
    }

    /// <summary>是否显示文件列表，默认 true。</summary>
    public bool ShowFileList
    {
        get => (bool)GetValue(ShowFileListProperty);
        set => SetValue(ShowFileListProperty, value);
    }

    /// <summary>是否正在拖拽文件经过控件（只读）。</summary>
    public bool IsDragOver => (bool)GetValue(IsDragOverProperty);

    /// <summary>当前是否有文件（只读）。</summary>
    public bool HasFiles => (bool)GetValue(HasFilesProperty);

    /// <summary>文件列表发生变化（添加 / 移除 / 状态变化）时触发。</summary>
    public event EventHandler? FilesChanged;

    /// <summary>单个文件上传成功时触发。</summary>
    public event EventHandler<ElUploadFileEventArgs>? UploadSuccess;

    /// <summary>单个文件上传失败时触发。</summary>
    public event EventHandler<ElUploadFileEventArgs>? UploadError;

    /// <summary>上传进度变化时触发。</summary>
    public event EventHandler<ElUploadFileEventArgs>? ProgressChanged;

    /// <summary>超出 <see cref="Limit"/> 限制时触发。</summary>
    public event EventHandler? Exceed;

    /// <summary>文件因大小校验未通过被拒绝时触发。</summary>
    public event EventHandler<ElUploadRejectedEventArgs>? FileRejected;

    /// <inheritdoc />
    public override void OnApplyTemplate()
    {
        if (_selectButton is not null)
        {
            _selectButton.Click -= OnSelectClick;
        }

        if (_listControl is not null)
        {
            _listControl.RemoveHandler(ButtonBase.ClickEvent, new RoutedEventHandler(OnListButtonClick));
        }

        base.OnApplyTemplate();

        _selectButton = GetTemplateChild(PartSelect) as Button;
        _listControl = GetTemplateChild(PartList) as ItemsControl;

        if (_selectButton is not null)
        {
            _selectButton.Click += OnSelectClick;
        }

        if (_listControl is not null)
        {
            _listControl.AddHandler(ButtonBase.ClickEvent, new RoutedEventHandler(OnListButtonClick));
        }
    }

    /// <summary>弹出系统文件选择对话框并添加选中的文件。</summary>
    public void SelectFiles()
    {
        var dialog = new OpenFileDialog
        {
            Multiselect = Multiple,
            Filter = BuildDialogFilter(Accept),
        };
        if (dialog.ShowDialog() != true)
        {
            return;
        }

        var files = new List<ElUploadFile>();
        foreach (var path in dialog.FileNames)
        {
            files.Add(CreateFileFromPath(path));
        }

        AddFiles(files);
    }

    /// <summary>添加一个待上传文件（经过大小 / 数量校验，自动上传开启时立即上传）。</summary>
    /// <param name="file">待添加文件。</param>
    public void AddFile(ElUploadFile file) => AddFiles(new[] { file });

    /// <summary>批量添加待上传文件（经过大小 / 数量校验，自动上传开启时立即上传）。</summary>
    /// <param name="files">待添加文件集合。</param>
    public void AddFiles(IEnumerable<ElUploadFile> files)
    {
        ArgumentNullException.ThrowIfNull(files);
        var incoming = files.ToList();
        if (incoming.Count == 0)
        {
            return;
        }

        if (!Multiple && Files.Count > 0)
        {
            ClearFilesInternal();
        }

        var started = false;
        foreach (var file in incoming)
        {
            if (Limit > 0 && Files.Count >= Limit)
            {
                Exceed?.Invoke(this, EventArgs.Empty);
                break;
            }

            if (MaxSize > 0 && file.Size > MaxSize)
            {
                FileRejected?.Invoke(this, new ElUploadRejectedEventArgs(file, $"文件大小超过限制（最大 {ElUploadFile.FormatSize(MaxSize)}）"));
                continue;
            }

            file.Status = ElUploadFileStatus.Ready;
            file.Progress = 0;
            file.Error = null;
            Files.Add(file);
            started = true;
            if (AutoUpload)
            {
                _ = UploadFileAsync(file);
            }
        }

        if (started)
        {
            FilesChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <summary>上传所有处于待上传状态的文件（<see cref="AutoUpload"/> 为 false 时使用）。</summary>
    public void Submit() => _ = SubmitAsync();

    /// <summary>上传所有处于待上传状态的文件并等待全部完成（便于测试与异步编排）。</summary>
    public async Task SubmitAsync()
    {
        var pending = Files.Where(f => f.Status == ElUploadFileStatus.Ready).ToList();
        await Task.WhenAll(pending.Select(UploadFileAsync)).ConfigureAwait(true);
    }

    /// <summary>取消指定文件的上传（若正在上传），文件保留在列表中并回到待上传状态。</summary>
    /// <param name="file">要取消的文件。</param>
    public void Abort(ElUploadFile file)
    {
        ArgumentNullException.ThrowIfNull(file);
        if (_cancellations.TryGetValue(file.Uid, out var cts))
        {
            cts.Cancel();
        }

        if (file.Status == ElUploadFileStatus.Uploading)
        {
            file.Status = ElUploadFileStatus.Ready;
            file.Progress = 0;
            file.Error = null;
            FilesChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <summary>移除指定文件（正在上传时先取消上传）。</summary>
    /// <param name="file">要移除的文件。</param>
    public void RemoveFile(ElUploadFile file)
    {
        ArgumentNullException.ThrowIfNull(file);
        Abort(file);
        Files.Remove(file);
    }

    /// <summary>取消全部上传并清空文件列表。</summary>
    public void ClearFiles() => ClearFilesInternal();

    private void ClearFilesInternal()
    {
        foreach (var cts in _cancellations.Values.ToList())
        {
            cts.Cancel();
        }

        _cancellations.Clear();
        Files.Clear();
    }

    private async Task UploadFileAsync(ElUploadFile file)
    {
        if (file.Status != ElUploadFileStatus.Ready)
        {
            return;
        }

        var transport = Transport;
        if (transport is null)
        {
            file.Status = ElUploadFileStatus.Fail;
            file.Error = "未配置上传传输器";
            UploadError?.Invoke(this, new ElUploadFileEventArgs(file));
            FilesChanged?.Invoke(this, EventArgs.Empty);
            return;
        }

        var cts = new CancellationTokenSource();
        _cancellations[file.Uid] = cts;
        file.Status = ElUploadFileStatus.Uploading;
        file.Progress = 0;
        file.Error = null;
        FilesChanged?.Invoke(this, EventArgs.Empty);

        try
        {
            var progress = new UploadProgress(Dispatcher, value =>
            {
                file.Progress = value;
                ProgressChanged?.Invoke(this, new ElUploadFileEventArgs(file));
            });
            var result = await transport.UploadAsync(file, progress, cts.Token).ConfigureAwait(true);
            if (cts.IsCancellationRequested)
            {
                file.Status = ElUploadFileStatus.Ready;
                file.Progress = 0;
                file.Error = null;
                FilesChanged?.Invoke(this, EventArgs.Empty);
                return;
            }

            if (result is null || !result.Success)
            {
                file.Status = ElUploadFileStatus.Fail;
                file.Error = result?.Message ?? "上传失败";
                UploadError?.Invoke(this, new ElUploadFileEventArgs(file));
            }
            else
            {
                file.Status = ElUploadFileStatus.Success;
                file.Progress = 100;
                file.Url = result.Url;
                file.Response = result.Data;
                UploadSuccess?.Invoke(this, new ElUploadFileEventArgs(file));
            }
        }
        catch (OperationCanceledException)
        {
            file.Status = ElUploadFileStatus.Ready;
            file.Progress = 0;
            file.Error = null;
        }
        catch (Exception ex)
        {
            if (cts.IsCancellationRequested)
            {
                file.Status = ElUploadFileStatus.Ready;
                file.Progress = 0;
                file.Error = null;
            }
            else
            {
                file.Status = ElUploadFileStatus.Fail;
                file.Error = ex.Message;
                UploadError?.Invoke(this, new ElUploadFileEventArgs(file));
            }
        }
        finally
        {
            _cancellations.Remove(file.Uid);
            cts.Dispose();
            FilesChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <inheritdoc />
    protected override void OnDragEnter(DragEventArgs e)
    {
        base.OnDragEnter(e);
        UpdateDragOver(e);
    }

    /// <inheritdoc />
    protected override void OnDragOver(DragEventArgs e)
    {
        base.OnDragOver(e);
        UpdateDragOver(e);
    }

    /// <inheritdoc />
    protected override void OnDragLeave(DragEventArgs e)
    {
        base.OnDragLeave(e);
        SetValue(IsDragOverPropertyKey, false);
    }

    /// <inheritdoc />
    protected override void OnDrop(DragEventArgs e)
    {
        base.OnDrop(e);
        SetValue(IsDragOverPropertyKey, false);
        if (!Drag || !e.Data.GetDataPresent(DataFormats.FileDrop))
        {
            return;
        }

        if (e.Data.GetData(DataFormats.FileDrop) is not string[] paths || paths.Length == 0)
        {
            return;
        }

        var files = paths.Select(CreateFileFromPath).ToList();
        AddFiles(files);
        e.Handled = true;
    }

    private void UpdateDragOver(DragEventArgs e)
    {
        if (!Drag || !e.Data.GetDataPresent(DataFormats.FileDrop))
        {
            SetValue(IsDragOverPropertyKey, false);
            return;
        }

        e.Effects = DragDropEffects.Copy;
        SetValue(IsDragOverPropertyKey, true);
        e.Handled = true;
    }

    private static ElUploadFile CreateFileFromPath(string path)
    {
        var info = new FileInfo(path);
        return new ElUploadFile
        {
            Name = info.Name,
            Size = info.Exists ? info.Length : 0,
            LocalPath = path,
        };
    }

    private static string BuildDialogFilter(string? accept)
    {
        if (string.IsNullOrWhiteSpace(accept))
        {
            return "所有文件|*.*";
        }

        var patterns = accept.Split(new[] { ',', ';' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        return patterns.Length == 0 ? "所有文件|*.*" : $"允许的文件|{string.Join(";", patterns)}|所有文件|*.*";
    }

    private void OnFilesCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        var has = Files.Count > 0;
        if (!Equals(HasFiles, has))
        {
            SetValue(HasFilesPropertyKey, has);
        }

        FilesChanged?.Invoke(this, EventArgs.Empty);
    }

    private void OnSelectClick(object sender, RoutedEventArgs e) => SelectFiles();

    private void OnListButtonClick(object sender, RoutedEventArgs e)
    {
        if (e.OriginalSource is FrameworkElement { Tag: ElUploadFile file })
        {
            RemoveFile(file);
            e.Handled = true;
        }
    }

    private sealed class UploadProgress : IProgress<double>
    {
        private readonly System.Windows.Threading.Dispatcher _dispatcher;
        private readonly Action<double> _action;

        public UploadProgress(System.Windows.Threading.Dispatcher dispatcher, Action<double> action)
        {
            _dispatcher = dispatcher;
            _action = action;
        }

        public void Report(double value)
        {
            if (_dispatcher.CheckAccess())
            {
                _action(value);
            }
            else
            {
                _dispatcher.BeginInvoke(() => _action(value));
            }
        }
    }
}
