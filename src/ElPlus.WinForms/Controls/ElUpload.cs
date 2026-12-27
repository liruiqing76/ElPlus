using System.Collections;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Drawing;

namespace ElPlus.WinForms;

/// <summary>
/// WinForms 文件上传控件，对应 Element Plus 的 <c>el-upload</c> 与 WPF 侧同名控件语义。
/// 支持点击选择、拖拽添加、自动 / 手动上传、大小与数量校验、进度回调、取消与预览事件；
/// 上传动作通过抽象 <see cref="IUploadTransport"/> 完成，库不耦合 HTTP 客户端。
/// 同时保留旧版本地文件选择 API（<see cref="OpenFileDialog"/>、<see cref="AddFile(string, long, string?)"/>、
/// <see cref="RemoveAt"/>、<see cref="Clear"/>），旧 API 仅管理本地列表，不发起网络上传。
/// </summary>
public class ElUpload : ElControlBase
{
    private const int ButtonDip = 32;
    private const int RowDip = 30;
    private const int GapDip = 8;
    private const int CardWidthDip = 104;
    private const int CardHeightDip = 100;
    private const int CardGapDip = 8;

    private static readonly Dictionary<string, string[]> MimeCategoryExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ["image"] = new[] { ".png", ".jpg", ".jpeg", ".gif", ".bmp", ".webp", ".svg", ".ico", ".tif", ".tiff" },
        ["audio"] = new[] { ".mp3", ".wav", ".ogg", ".flac", ".aac", ".m4a" },
        ["video"] = new[] { ".mp4", ".mov", ".avi", ".mkv", ".webm", ".wmv" },
        ["text"] = new[] { ".txt", ".csv", ".md", ".json", ".xml", ".log" },
    };

    private readonly ObservableCollection<ElUploadFile> _files = new();
    private readonly Dictionary<string, CancellationTokenSource> _cancellations = new(StringComparer.Ordinal);
    private readonly List<RectangleF> _removeRects = new();
    private readonly List<RectangleF> _previewRects = new();
    private readonly List<RectangleF> _retryRects = new();
    private readonly List<ElUploadFile> _rowFiles = new();

    private RectangleF _buttonRect;
    private bool _hoverButton;
    private int _hoverRemove = -1;
    private int _hoverPreview = -1;
    private int _hoverRetry = -1;

    private string _buttonText = string.Empty;
    private string _tipText = string.Empty;
    private string _accept = string.Empty;
    private bool _allowMultiple = true;
    private int? _maxSizeMb;
    private long _maxSize;
    private string _fieldName = "file";
    private string _previewText = string.Empty;
    private bool _previewTextSet;
    private bool _autoUpload = true;
    private bool _multiple;
    private bool _drag = true;
    private bool _showFileList = true;
    private ElUploadListType _listType = ElUploadListType.Text;
    private int _limit;
    private IList? _fileList;
    private INotifyCollectionChanged? _observedFileList;
    private bool _syncingFileList;
    private bool _syncingExternalList;
    private bool _suppressFilesChanged;

    /// <summary>初始化上传控件，开启拖拽支持并监听文件列表变化。</summary>
    public ElUpload()
    {
        Size = new Size(460, 36);
        AllowDrop = true;
        AccessibleRole = AccessibleRole.Grouping;
        _files.CollectionChanged += OnFilesChanged;
    }

    /// <summary>已选文件列表（自动反映添加、移除与状态变化）。</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public ObservableCollection<ElUploadFile> Files => _files;

    /// <summary>选择按钮文本，默认取 <see cref="ElWinLocale"/> 对应文案（中文为“选择文件”）。</summary>
    [DefaultValue("")]
    public string ButtonText
    {
        get => _buttonText.Length > 0 ? _buttonText : ElWinLocale.Current.UploadSelectFileText;
        set
        {
            _buttonText = value ?? string.Empty;
            Invalidate();
        }
    }

    /// <summary>提示文本，默认取 <see cref="ElWinLocale"/> 对应文案（中文为“支持一次选择多个本地文件”）。</summary>
    [DefaultValue("")]
    public string TipText
    {
        get => _tipText.Length > 0 ? _tipText : ElWinLocale.Current.UploadMultipleHintText;
        set
        {
            _tipText = value ?? string.Empty;
            Invalidate();
        }
    }

    /// <summary>
    /// 文件类型过滤配置：既支持 Element Plus <c>accept</c> 语法（如 <c>.png,.jpg</c> / <c>image/*</c>），
    /// 也兼容旧版 <see cref="OpenFileDialog"/> 的 Filter 语法；默认取 <see cref="ElWinLocale"/> 对应文案（中文为“所有文件 (*.*)|*.*”）。
    /// </summary>
    [DefaultValue("")]
    public string Accept
    {
        get => _accept.Length > 0 ? _accept : ElWinLocale.Current.UploadAllFilesFilterText;
        set => _accept = string.IsNullOrWhiteSpace(value) ? string.Empty : value!;
    }

    /// <summary>旧版 API：是否允许一次选择多个文件，默认 true；Element Plus 对齐请使用 <see cref="Multiple"/>。</summary>
    [DefaultValue(true)]
    public bool AllowMultiple
    {
        get => _allowMultiple;
        set => _allowMultiple = value;
    }

    /// <summary>旧版 API：单文件大小上限（MB）；null 表示不限制，默认 null。</summary>
    [DefaultValue(null)]
    public int? MaxSizeMb
    {
        get => _maxSizeMb;
        set
        {
            _maxSizeMb = value is > 0 ? value : null;
            _maxSize = _maxSizeMb is null ? 0L : (long)_maxSizeMb.Value * 1024L * 1024L;
            Invalidate();
        }
    }

    /// <summary>上传传输器；未设置时上传会直接失败并触发 <see cref="UploadError"/>，默认 null。</summary>
    [DefaultValue(null)]
    public IUploadTransport? Transport { get; set; }

    /// <summary>选择文件后是否自动上传，默认 true。</summary>
    [DefaultValue(true)]
    public bool AutoUpload
    {
        get => _autoUpload;
        set => _autoUpload = value;
    }

    /// <summary>是否允许多选（及拖拽多个文件）；false 时添加新文件会先清空列表，默认 false。</summary>
    [DefaultValue(false)]
    public bool Multiple
    {
        get => _multiple;
        set
        {
            _multiple = value;
            Invalidate();
        }
    }

    /// <summary>单文件大小上限（字节）；0 表示不限制，默认 0。与 <see cref="MaxSizeMb"/> 联动。</summary>
    [DefaultValue(0L)]
    public long MaxSize
    {
        get => _maxSize;
        set
        {
            _maxSize = Math.Max(0L, value);
            var mb = _maxSize / (1024L * 1024L);
            _maxSizeMb = _maxSize > 0 && _maxSize % (1024L * 1024L) == 0 && mb <= int.MaxValue ? (int)mb : null;
            Invalidate();
        }
    }

    /// <summary>文件数量上限；0 表示不限制，默认 0。超出时触发 <see cref="Exceed"/>。</summary>
    [DefaultValue(0)]
    public int Limit
    {
        get => _limit;
        set
        {
            _limit = Math.Max(0, value);
            Invalidate();
        }
    }

    /// <summary>是否允许拖拽文件到控件上添加，默认 true。</summary>
    [DefaultValue(true)]
    public bool Drag
    {
        get => _drag;
        set
        {
            _drag = value;
            AllowDrop = value;
            if (!value)
            {
                IsDragOver = false;
            }

            Invalidate();
        }
    }

    /// <summary>是否显示文件列表，默认 true。</summary>
    [DefaultValue(true)]
    public bool ShowFileList
    {
        get => _showFileList;
        set
        {
            if (_showFileList == value)
            {
                return;
            }

            _showFileList = value;
            ReflowHeight();
            Invalidate();
        }
    }

    /// <summary>文件列表展示类型，默认 <see cref="ElUploadListType.Text"/>。</summary>
    [DefaultValue(ElUploadListType.Text)]
    public ElUploadListType ListType
    {
        get => _listType;
        set
        {
            _listType = value;
            ReflowHeight();
            Invalidate();
        }
    }

    /// <summary>文件列表中“预览”按钮的文本，默认取 <see cref="ElWinLocale"/> 对应文案（中文为“预览”）；显式设为空字符串时隐藏该按钮。</summary>
    [DefaultValue("")]
    public string PreviewText
    {
        get => _previewTextSet ? _previewText : ElWinLocale.Current.PreviewText;
        set
        {
            _previewText = value ?? string.Empty;
            _previewTextSet = true;
            Invalidate();
        }
    }

    /// <summary>上传请求的文件字段名，默认 <c>"file"</c>。</summary>
    [DefaultValue("file")]
    public new string Name
    {
        get => _fieldName;
        set => _fieldName = string.IsNullOrWhiteSpace(value) ? "file" : value!;
    }

    /// <summary>上传请求附加请求头，默认 null。</summary>
    [DefaultValue(null)]
    public IDictionary<string, string>? Headers { get; set; }

    /// <summary>上传请求附加表单数据，默认 null。</summary>
    [DefaultValue(null)]
    public IDictionary<string, object?>? Data { get; set; }

    /// <summary>上传请求是否携带凭据，默认 false。</summary>
    [DefaultValue(false)]
    public bool WithCredentials { get; set; }

    /// <summary>选择文件后、加入列表前的回调；返回 false 时取消该文件并触发 <see cref="FileRejected"/>，默认 null。</summary>
    [DefaultValue(null)]
    public Func<ElUploadFile, bool>? BeforeUpload { get; set; }

    /// <summary>移除文件前的回调；返回 false 时阻止移除，默认 null。</summary>
    [DefaultValue(null)]
    public Func<ElUploadFile, bool>? BeforeRemove { get; set; }

    /// <summary>受控文件列表：设置后与 <see cref="Files"/> 双向同步，默认 null。</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public IList? FileList
    {
        get => _fileList;
        set
        {
            if (ReferenceEquals(_fileList, value))
            {
                return;
            }

            ObserveFileList(value);
            _fileList = value;
            if (_syncingFileList)
            {
                return;
            }

            SyncFilesFromFileList();
        }
    }

    /// <summary>是否正在拖拽文件经过控件（只读），默认 false。</summary>
    [Browsable(false)]
    [DefaultValue(false)]
    public bool IsDragOver
    {
        get;
        private set;
    }

    /// <summary>当前是否有文件（只读），默认 false。</summary>
    [Browsable(false)]
    [DefaultValue(false)]
    public bool HasFiles => _files.Count > 0;

    /// <summary>文件列表发生变化（添加 / 移除 / 状态变化）时触发。</summary>
    public event EventHandler? FilesChanged;

    /// <summary>点击列表项的“预览”按钮时触发。</summary>
    public event EventHandler<ElUploadFileEventArgs>? Preview;

    /// <summary>文件被移除后触发。</summary>
    public event EventHandler<ElUploadFileEventArgs>? Remove;

    /// <summary>单个文件的列表状态发生变化（添加 / 移除 / 上传完成）时触发。</summary>
    public event EventHandler<ElUploadFileEventArgs>? Change;

    /// <summary>单个文件上传成功时触发。</summary>
    public event EventHandler<ElUploadFileEventArgs>? UploadSuccess;

    /// <summary>单个文件上传失败时触发。</summary>
    public event EventHandler<ElUploadFileEventArgs>? UploadError;

    /// <summary>上传进度变化时触发。</summary>
    public event EventHandler<ElUploadFileEventArgs>? ProgressChanged;

    /// <summary>超出 <see cref="Limit"/> 限制时触发。</summary>
    public event EventHandler? Exceed;

    /// <summary>文件因大小或类型校验未通过、或 <see cref="BeforeUpload"/> 拒绝时被拒绝时触发。</summary>
    public event EventHandler<ElUploadRejectedEventArgs>? FileRejected;

    /// <summary>弹出系统文件选择对话框并添加选中的文件（遵循 <see cref="Multiple"/> 与 <see cref="Accept"/>，自动上传开启时立即上传）。</summary>
    public void SelectFiles()
    {
        if (!Enabled)
        {
            return;
        }

        using var dialog = new OpenFileDialog
        {
            Multiselect = Multiple,
            Filter = BuildDialogFilter(Accept),
            Title = ButtonText,
        };
        if (dialog.ShowDialog(FindForm()) != DialogResult.OK)
        {
            return;
        }

        AddSelectedPaths(dialog.FileNames);
    }

    /// <summary>旧版 API：打开系统文件选择框并把选中的文件加入本地列表（不发起网络上传）。</summary>
    public void OpenFileDialog()
    {
        if (!Enabled)
        {
            return;
        }

        using var dialog = new OpenFileDialog
        {
            Multiselect = AllowMultiple,
            Filter = Accept,
            Title = ButtonText,
        };
        if (dialog.ShowDialog(FindForm()) == DialogResult.OK)
        {
            foreach (var fileName in dialog.FileNames)
            {
                AddFile(fileName);
            }
        }
    }

    /// <summary>添加一个待上传文件（经过大小 / 数量校验，自动上传开启时立即上传）。</summary>
    /// <param name="file">待添加文件。</param>
    public void AddFile(ElUploadFile file) => AddFiles(new[] { file });

    /// <summary>批量添加待上传文件（经过大小 / 数量校验，自动上传开启时立即上传）。</summary>
    /// <param name="files">待添加文件集合。</param>
    public void AddFiles(IEnumerable<ElUploadFile> files)
    {
        ElGuard.ThrowIfNull(files);
        var incoming = files.ToList();
        if (incoming.Count == 0)
        {
            return;
        }

        if (!Multiple && _files.Count > 0)
        {
            ClearFilesInternal();
        }

        var started = false;
        var toUpload = new List<ElUploadFile>();
        _suppressFilesChanged = true;
        try
        {
            foreach (var file in incoming)
            {
                if (Limit > 0 && _files.Count >= Limit)
                {
                    Exceed?.Invoke(this, EventArgs.Empty);
                    break;
                }

                if (MaxSize > 0 && file.Size > MaxSize)
                {
                    FileRejected?.Invoke(this, new ElUploadRejectedEventArgs(file, ElWinLocale.Current.UploadExceedText(ElUploadFile.FormatSize(MaxSize))));
                    continue;
                }

                if (BeforeUpload is not null && !BeforeUpload(file))
                {
                    FileRejected?.Invoke(this, new ElUploadRejectedEventArgs(file, ElWinLocale.Current.UploadCancelledText));
                    continue;
                }

                file.Status = ElUploadStatus.Ready;
                file.Progress = 0;
                file.Error = null;
                _files.Add(file);
                Change?.Invoke(this, new ElUploadFileEventArgs(file));
                started = true;
                if (AutoUpload)
                {
                    toUpload.Add(file);
                }
            }
        }
        finally
        {
            _suppressFilesChanged = false;
        }

        if (started)
        {
            FilesChanged?.Invoke(this, EventArgs.Empty);
        }

        foreach (var file in toUpload)
        {
            _ = UploadFileAsync(file);
        }
    }

    /// <summary>旧版 API：按完整路径添加本地文件（读取文件名与大小）；文件不存在或超出大小上限时返回 null。</summary>
    /// <param name="fullPath">本地文件完整路径。</param>
    public ElUploadFile? AddFile(string fullPath)
    {
        if (string.IsNullOrWhiteSpace(fullPath))
        {
            return null;
        }

        var info = new FileInfo(fullPath);
        if (!info.Exists)
        {
            return null;
        }

        return AddFile(info.Name, info.Length, info.FullName);
    }

    /// <summary>旧版 API：按文件名与大小添加文件条目（不访问磁盘）；超出 <see cref="MaxSize"/> 时返回 null。</summary>
    /// <param name="fileName">文件名。</param>
    /// <param name="fileSize">文件字节数，默认 0。</param>
    /// <param name="fullPath">完整路径，默认空字符串。</param>
    public ElUploadFile? AddFile(string fileName, long fileSize, string? fullPath = null)
    {
        if (string.IsNullOrWhiteSpace(fileName))
        {
            return null;
        }

        var size = Math.Max(0, fileSize);
        if (MaxSize > 0 && size > MaxSize)
        {
            FileRejected?.Invoke(this, new ElUploadRejectedEventArgs(new ElUploadFile(fileName, fullPath ?? string.Empty, size), ElWinLocale.Current.UploadExceedText(ElUploadFile.FormatSize(MaxSize))));
            return null;
        }

        var file = new ElUploadFile(fileName, fullPath ?? string.Empty, size);
        _files.Add(file);
        return file;
    }

    /// <summary>上传所有处于待上传状态的文件（<see cref="AutoUpload"/> 为 false 时使用）。</summary>
    public void Submit() => _ = SubmitAsync();

    /// <summary>上传所有处于待上传状态的文件并等待全部完成（便于测试与异步编排）。</summary>
    /// <returns>表示全部待上传文件处理完成的异步操作。</returns>
    public async Task SubmitAsync()
    {
        var pending = _files.Where(f => f.Status == ElUploadStatus.Ready).ToList();
        await Task.WhenAll(pending.Select(UploadFileAsync)).ConfigureAwait(true);
    }

    /// <summary>取消指定文件的上传（若正在上传），文件保留在列表中并回到待上传状态。</summary>
    /// <param name="file">要取消的文件。</param>
    public void Abort(ElUploadFile file)
    {
        ElGuard.ThrowIfNull(file);
        if (_cancellations.TryGetValue(file.Uid, out var cts))
        {
            cts.Cancel();
        }

        if (file.Status == ElUploadStatus.Uploading)
        {
            RestoreReady(file);
        }
    }

    /// <summary>移除指定文件（正在上传时先取消上传）。</summary>
    /// <param name="file">要移除的文件。</param>
    public void RemoveFile(ElUploadFile file)
    {
        ElGuard.ThrowIfNull(file);
        if (BeforeRemove is not null && !BeforeRemove(file))
        {
            return;
        }

        Abort(file);
        if (_files.Remove(file))
        {
            Remove?.Invoke(this, new ElUploadFileEventArgs(file));
            Change?.Invoke(this, new ElUploadFileEventArgs(file));
        }
    }

    /// <summary>旧版 API：按索引移除文件；索引无效返回 false。</summary>
    /// <param name="index">文件在列表中的索引。</param>
    public bool RemoveAt(int index)
    {
        if (index < 0 || index >= _files.Count)
        {
            return false;
        }

        RemoveFile(_files[index]);
        return true;
    }

    /// <summary>取消全部上传并清空文件列表。</summary>
    public void ClearFiles() => ClearFilesInternal();

    /// <summary>旧版 API：清空文件列表。</summary>
    public void Clear() => ClearFilesInternal();

    /// <summary>
    /// 拖拽 / 选择校验：根据 <c>accept</c> 判断文件路径是否允许（支持 <c>.png</c> / <c>*.png</c> /
    /// <c>image/*</c> / <c>*</c>，并兼容 <see cref="OpenFileDialog"/> 的 <c>|</c> 分隔 Filter）。
    /// </summary>
    /// <param name="accept">Accept 配置文本；空表示不过滤。</param>
    /// <param name="path">文件路径。</param>
    /// <returns>文件类型被接受时返回 true。</returns>
    public static bool IsAccepted(string? accept, string? path)
    {
        if (string.IsNullOrWhiteSpace(accept))
        {
            return true;
        }

        if (string.IsNullOrWhiteSpace(path))
        {
            return false;
        }

        var extension = Path.GetExtension(path);
        if (string.IsNullOrEmpty(extension))
        {
            return false;
        }

        var text = accept!;
        var patternsSource = text.Contains('|')
            ? string.Join(",", text.Split('|').Where((_, i) => i % 2 == 1))
            : text;
        var patterns = ElSplit.SplitTrim(patternsSource, new[] { ',', ';' });
        foreach (var pattern in patterns)
        {
            if (pattern is "*" or "*.*" or "*/*")
            {
                return true;
            }

            if (pattern.StartsWith("*.", StringComparison.Ordinal))
            {
                if (string.Equals(pattern[1..], extension, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }

                continue;
            }

            var slashIndex = pattern.IndexOf('/');
            if (slashIndex > 0)
            {
                var category = pattern[..slashIndex];
                var subtype = pattern[(slashIndex + 1)..];
                if (subtype == "*" && MimeCategoryExtensions.TryGetValue(category, out var extensions)
                    && extensions.Contains(extension, StringComparer.OrdinalIgnoreCase))
                {
                    return true;
                }

                continue;
            }

            var normalized = pattern.StartsWith(".", StringComparison.Ordinal) ? pattern : "." + pattern;
            if (string.Equals(normalized, extension, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    /// <inheritdoc />
    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        ReflowHeight();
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
    protected override void OnDragLeave(EventArgs e)
    {
        base.OnDragLeave(e);
        IsDragOver = false;
    }

    /// <inheritdoc />
    protected override void OnDragDrop(DragEventArgs e)
    {
        base.OnDragDrop(e);
        IsDragOver = false;
        if (!Enabled || !Drag || e.Data is null || !e.Data.GetDataPresent(DataFormats.FileDrop))
        {
            return;
        }

        if (e.Data.GetData(DataFormats.FileDrop) is not string[] paths || paths.Length == 0)
        {
            return;
        }

        ProcessDroppedPaths(paths);
        e.Effect = DragDropEffects.None;
    }

    /// <inheritdoc />
    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        var hoverButton = Enabled && _buttonRect.Contains(e.Location);
        var hoverRemove = -1;
        var hoverPreview = -1;
        var hoverRetry = -1;
        if (Enabled)
        {
            for (var i = 0; i < _removeRects.Count; i++)
            {
                if (_removeRects[i].Contains(e.Location))
                {
                    hoverRemove = i;
                    break;
                }
            }

            for (var i = 0; i < _previewRects.Count; i++)
            {
                if (_previewRects[i].Contains(e.Location))
                {
                    hoverPreview = i;
                    break;
                }
            }

            for (var i = 0; i < _retryRects.Count; i++)
            {
                if (_retryRects[i].Contains(e.Location))
                {
                    hoverRetry = i;
                    break;
                }
            }
        }

        if (hoverButton != _hoverButton || hoverRemove != _hoverRemove || hoverPreview != _hoverPreview || hoverRetry != _hoverRetry)
        {
            _hoverButton = hoverButton;
            _hoverRemove = hoverRemove;
            _hoverPreview = hoverPreview;
            _hoverRetry = hoverRetry;
            Invalidate();
        }
    }

    /// <inheritdoc />
    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        if (_hoverButton || _hoverRemove != -1 || _hoverPreview != -1 || _hoverRetry != -1)
        {
            _hoverButton = false;
            _hoverRemove = -1;
            _hoverPreview = -1;
            _hoverRetry = -1;
            Invalidate();
        }
    }

    /// <inheritdoc />
    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (!Enabled || e.Button != MouseButtons.Left)
        {
            return;
        }

        if (_buttonRect.Contains(e.Location))
        {
            SelectFiles();
            return;
        }

        for (var i = 0; i < _previewRects.Count; i++)
        {
            if (_previewRects[i].Contains(e.Location) && i < _rowFiles.Count)
            {
                NotifyPreview(_rowFiles[i]);
                return;
            }
        }

        for (var i = 0; i < _retryRects.Count; i++)
        {
            if (_retryRects[i].Contains(e.Location) && i < _rowFiles.Count)
            {
                RetryUpload(_rowFiles[i]);
                return;
            }
        }

        for (var i = 0; i < _removeRects.Count; i++)
        {
            if (_removeRects[i].Contains(e.Location) && i < _rowFiles.Count)
            {
                RemoveFile(_rowFiles[i]);
                return;
            }
        }
    }

    /// <inheritdoc />
    protected override void Render(Graphics g, ElWinTheme theme, RectangleF bounds)
    {
        var disabled = !Enabled;
        var radius = ScaleF((float)theme.Scalar(ElTokenKeys.CornerRadiusBase));
        using var font = theme.CreateFont((float)theme.Scalar(ElTokenKeys.FontSizeBase), FontStyle.Regular, DpiScale);
        using var smallFont = theme.CreateFont((float)theme.Scalar(ElTokenKeys.FontSizeSmall), FontStyle.Regular, DpiScale);

        var textSize = ElPainter.MeasureText(ButtonText, font);
        var buttonWidth = ScaleDip(ButtonDip + 28) + textSize.Width;
        _buttonRect = new RectangleF(bounds.X, bounds.Y, buttonWidth, ScaleF(ButtonDip));
        var buttonHighlight = (IsHover && _hoverButton) || IsDragOver;
        var buttonBg = disabled
            ? theme.Color("DisabledBg")
            : buttonHighlight ? theme.Color("PrimaryLight9") : theme.Color("BgBase");
        var buttonBorder = disabled
            ? theme.Color("DisabledBorder")
            : buttonHighlight ? theme.Color("Primary") : theme.Color("Border");
        ElPainter.FillRounded(g, _buttonRect, radius, buttonBg);
        ElPainter.DrawRounded(g, _buttonRect, radius, buttonBorder, 1f);

        var plusSize = ScaleF(12);
        var plusRect = new RectangleF(_buttonRect.X + ScaleDip(12), _buttonRect.Y + (_buttonRect.Height - plusSize) / 2f, plusSize, plusSize);
        var buttonColor = disabled ? theme.Color("DisabledText") : buttonHighlight ? theme.Color("Primary") : theme.Color("TextRegular");
        using var plusPen = new Pen(buttonColor, Math.Max(1f, 1.4f * DpiScale));
        g.DrawLine(plusPen, plusRect.X + plusSize / 2f, plusRect.Y, plusRect.X + plusSize / 2f, plusRect.Bottom);
        g.DrawLine(plusPen, plusRect.X, plusRect.Y + plusSize / 2f, plusRect.Right, plusRect.Y + plusSize / 2f);

        var labelRect = new Rectangle((int)(plusRect.Right + ScaleDip(8)), (int)_buttonRect.Y, (int)buttonWidth, (int)_buttonRect.Height);
        ElPainter.DrawText(
            g,
            ButtonText,
            labelRect,
            font,
            buttonColor,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);

        var tipLeft = _buttonRect.Right + ScaleDip(12);
        var tip = IsDragOver ? ElWinLocale.Current.UploadReleaseToAddText : TipText;
        if (!string.IsNullOrEmpty(tip) && tipLeft < bounds.Right)
        {
            ElPainter.DrawText(
                g,
                tip,
                new Rectangle((int)tipLeft, (int)_buttonRect.Y, Math.Max(0, (int)(bounds.Right - tipLeft)), (int)_buttonRect.Height),
                smallFont,
                disabled ? theme.Color("DisabledText") : IsDragOver ? theme.Color("Primary") : theme.Color("TextSecondary"),
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
        }

        _removeRects.Clear();
        _previewRects.Clear();
        _retryRects.Clear();
        _rowFiles.Clear();
        if (!ShowFileList || _files.Count == 0)
        {
            return;
        }

        if (ListType == ElUploadListType.Text)
        {
            RenderTextList(g, theme, bounds, radius, font, smallFont, disabled);
        }
        else
        {
            RenderPictureList(g, theme, bounds, radius, font, smallFont, disabled);
        }
    }

    private void RenderTextList(Graphics g, ElWinTheme theme, RectangleF bounds, float radius, Font font, Font smallFont, bool disabled)
    {
        var listTop = ScaleF(ButtonDip + GapDip);
        var rowHeight = ScaleF(RowDip);
        var removeSize = ScaleF(20);
        using var removeFont = theme.CreateFont((float)theme.Scalar(ElTokenKeys.FontSizeMedium), FontStyle.Regular, DpiScale);

        for (var i = 0; i < _files.Count; i++)
        {
            var file = _files[i];
            _rowFiles.Add(file);
            var rowRect = new RectangleF(bounds.X, listTop + i * rowHeight, bounds.Width, rowHeight);
            if (i == _hoverRemove || i == _hoverPreview || rowRect.Contains(PointToClient(Cursor.Position)))
            {
                ElPainter.FillRounded(g, RectangleF.Inflate(rowRect, 0, -ScaleF(1)), radius, theme.Color("FillLight"));
            }

            var iconSize = ScaleF(12);
            var iconRect = new RectangleF(rowRect.X + ScaleDip(4), rowRect.Y + (rowRect.Height - iconSize) / 2f, iconSize, iconSize * 1.15f);
            var iconColor = disabled ? theme.Color("DisabledText") : theme.Color("TextSecondary");
            ElPainter.DrawRounded(g, iconRect, ScaleF(2), iconColor, 1f);
            using (var iconPen = new Pen(iconColor, 1f))
            {
                g.DrawLine(iconPen, iconRect.X + iconSize * 0.25f, iconRect.Y + iconSize * 0.45f, iconRect.Right - iconSize * 0.25f, iconRect.Y + iconSize * 0.45f);
                g.DrawLine(iconPen, iconRect.X + iconSize * 0.25f, iconRect.Y + iconSize * 0.7f, iconRect.Right - iconSize * 0.25f, iconRect.Y + iconSize * 0.7f);
            }

            var removeRect = new RectangleF(rowRect.Right - removeSize - ScaleDip(4), rowRect.Y + (rowRect.Height - removeSize) / 2f, removeSize, removeSize);
            _removeRects.Add(removeRect);

            var previewWidth = string.IsNullOrEmpty(PreviewText) ? 0f : ElPainter.MeasureText(PreviewText, smallFont).Width + ScaleDip(12);
            var previewRect = new RectangleF(removeRect.X - ScaleDip(4) - previewWidth, rowRect.Y, previewWidth, rowRect.Height);
            _previewRects.Add(previewRect);
            if (previewWidth > 0)
            {
                ElPainter.DrawText(
                    g,
                    PreviewText,
                    Rectangle.Round(previewRect),
                    smallFont,
                    disabled ? theme.Color("DisabledText") : i == _hoverPreview ? theme.Color("PrimaryDark2") : theme.Color("Primary"),
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
            }

            var sizeText = file.Status == ElUploadStatus.Fail && !string.IsNullOrEmpty(file.Error) ? file.Error! : file.SizeText;
            var sizeColor = disabled
                ? theme.Color("DisabledText")
                : file.Status == ElUploadStatus.Fail ? theme.Color("Danger") : theme.Color("TextSecondary");
            var sizeWidth = ElPainter.MeasureText(sizeText, smallFont).Width;
            var sizeLeft = previewRect.X - ScaleDip(10) - sizeWidth;
            ElPainter.DrawText(
                g,
                sizeText,
                new Rectangle((int)sizeLeft, (int)rowRect.Y, Math.Max(0, sizeWidth + ScaleDip(4)), (int)rowRect.Height),
                smallFont,
                sizeColor,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);

            var statusSize = ScaleF(6);
            var statusColor = disabled
                ? theme.Color("DisabledText")
                : file.Status switch
                {
                    ElUploadStatus.Uploading => theme.Color("Primary"),
                    ElUploadStatus.Success => theme.Color("Success"),
                    ElUploadStatus.Fail => theme.Color("Danger"),
                    _ => theme.Color("TextPlaceholder"),
                };
            var statusRect = new RectangleF(iconRect.Right + ScaleDip(8), rowRect.Y + (rowRect.Height - statusSize) / 2f, statusSize, statusSize);
            using (var statusBrush = new SolidBrush(statusColor))
            {
                g.FillEllipse(statusBrush, statusRect);
            }

            var nameLeft = statusRect.Right + ScaleDip(6);
            var nameRect = new Rectangle((int)nameLeft, (int)rowRect.Y, Math.Max(0, (int)(sizeLeft - nameLeft - ScaleDip(8))), (int)rowRect.Height);
            ElPainter.DrawText(
                g,
                file.FileName,
                nameRect,
                font,
                disabled ? theme.Color("DisabledText") : theme.Color("TextRegular"),
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);

            if (file.Status == ElUploadStatus.Uploading && file.Progress > 0)
            {
                DrawProgress(g, theme, new RectangleF(nameRect.X, rowRect.Bottom - ScaleF(5), Math.Max(ScaleF(1), nameRect.Width), ScaleF(3)), file.Progress);
            }

            ElPainter.DrawText(
                g,
                "×",
                Rectangle.Round(removeRect),
                removeFont,
                disabled ? theme.Color("DisabledText") : i == _hoverRemove ? theme.Color("Danger") : theme.Color("TextPlaceholder"),
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
        }
    }

    private void RenderPictureList(Graphics g, ElWinTheme theme, RectangleF bounds, float radius, Font font, Font smallFont, bool disabled)
    {
        var listTop = ScaleF(ButtonDip + GapDip);
        var cardWidth = ScaleF(CardWidthDip);
        var cardHeight = ScaleF(CardHeightDip);
        var gap = ScaleF(CardGapDip);
        var columns = Math.Max(1, (int)((bounds.Width + gap) / (cardWidth + gap)));
        using var iconFont = theme.CreateFont((float)theme.Scalar(ElTokenKeys.FontSizeMedium), FontStyle.Regular, DpiScale);

        for (var i = 0; i < _files.Count; i++)
        {
            var file = _files[i];
            _rowFiles.Add(file);
            var col = i % columns;
            var row = i / columns;
            var cardRect = new RectangleF(bounds.X + col * (cardWidth + gap), listTop + row * (cardHeight + gap), cardWidth, cardHeight);
            ElPainter.FillRounded(g, cardRect, radius, theme.Color("FillLighter"));
            ElPainter.DrawRounded(g, cardRect, radius, theme.Color("Border"), 1f);

            var thumbSize = Math.Min(ScaleF(64), cardWidth - ScaleDip(16));
            var thumbRect = new RectangleF(cardRect.X + (cardWidth - thumbSize) / 2f, cardRect.Y + ScaleDip(6), thumbSize, thumbSize);
            ElPainter.FillRounded(g, thumbRect, radius, theme.Color("FillLight"));
            ElPainter.DrawRounded(g, thumbRect, radius, theme.Color("Border"), 1f);
            using (var picturePen = new Pen(disabled ? theme.Color("DisabledText") : theme.Color("TextPlaceholder"), 1f))
            {
                g.DrawRectangle(picturePen, Rectangle.Round(RectangleF.Inflate(thumbRect, -thumbSize * 0.28f, -thumbSize * 0.28f)));
                g.DrawLine(picturePen, thumbRect.X + thumbSize * 0.3f, thumbRect.Bottom - thumbSize * 0.3f, thumbRect.X + thumbSize * 0.45f, thumbRect.Y + thumbSize * 0.58f);
                g.DrawLine(picturePen, thumbRect.X + thumbSize * 0.45f, thumbRect.Y + thumbSize * 0.58f, thumbRect.X + thumbSize * 0.62f, thumbRect.Y + thumbSize * 0.75f);
            }

            var actionSize = ScaleF(20);
            var previewRect = new RectangleF(thumbRect.X + ScaleDip(6), thumbRect.Y + thumbRect.Height - actionSize - ScaleDip(4), actionSize, actionSize);
            var removeRect = new RectangleF(thumbRect.Right - actionSize - ScaleDip(6), previewRect.Y, actionSize, actionSize);
            _previewRects.Add(previewRect);
            _removeRects.Add(removeRect);
            ElPainter.FillRounded(g, previewRect, radius, theme.Color("BgBase"));
            ElPainter.DrawRounded(g, previewRect, radius, theme.Color("Primary"), 1f);
            ElPainter.DrawText(
                g,
                ElWinLocale.Current.UploadPreviewShortText,
                Rectangle.Round(previewRect),
                smallFont,
                disabled ? theme.Color("DisabledText") : theme.Color("Primary"),
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);

            ElPainter.FillRounded(g, removeRect, radius, theme.Color("BgBase"));
            ElPainter.DrawRounded(g, removeRect, radius, theme.Color("Border"), 1f);
            ElPainter.DrawText(
                g,
                "×",
                Rectangle.Round(removeRect),
                iconFont,
                disabled ? theme.Color("DisabledText") : i == _hoverRemove ? theme.Color("Danger") : theme.Color("TextSecondary"),
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);

            var footerTop = thumbRect.Bottom + ScaleDip(4);
            ElPainter.DrawText(
                g,
                file.FileName,
                new Rectangle((int)(cardRect.X + ScaleDip(4)), (int)footerTop, (int)(cardWidth - ScaleDip(8)), (int)ScaleF(16)),
                smallFont,
                disabled ? theme.Color("DisabledText") : theme.Color("TextSecondary"),
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);

            if (file.Status == ElUploadStatus.Fail)
            {
                var retryRect = new RectangleF(cardRect.X + (cardWidth - actionSize) / 2f, footerTop + ScaleF(16), actionSize, actionSize);
                _retryRects.Add(retryRect);
                ElPainter.DrawText(
                    g,
                    ElWinLocale.Current.UploadRetryShortText,
                    Rectangle.Round(retryRect),
                    smallFont,
                    disabled ? theme.Color("DisabledText") : i == _hoverRetry ? theme.Color("PrimaryDark2") : theme.Color("Primary"),
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
                if (!string.IsNullOrEmpty(file.Error))
                {
                    ElPainter.DrawText(
                        g,
                        file.Error,
                        new Rectangle((int)(cardRect.X + ScaleDip(4)), (int)(retryRect.Bottom + ScaleF(2)), (int)(cardWidth - ScaleDip(8)), (int)ScaleF(16)),
                        smallFont,
                        theme.Color("Danger"),
                        TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
                }
            }
            else
            {
                _retryRects.Add(RectangleF.Empty);
            }

            if (file.Status == ElUploadStatus.Uploading)
            {
                DrawProgress(g, theme, new RectangleF(cardRect.X + ScaleDip(6), cardRect.Bottom - ScaleF(8), cardWidth - ScaleDip(12), ScaleF(3)), file.Progress);
            }
        }
    }

    private static void DrawProgress(Graphics g, ElWinTheme theme, RectangleF rect, double progress)
    {
        ElPainter.FillRounded(g, rect, rect.Height / 2f, theme.Color("Fill"));
        var width = rect.Width * ElMath.Clamp(progress / 100d, 0d, 1d);
        if (width > 0.5f)
        {
            ElPainter.FillRounded(g, new RectangleF(rect.X, rect.Y, (float)width, rect.Height), rect.Height / 2f, theme.Color("Primary"));
        }
    }

    internal void AddSelectedPaths(IEnumerable<string> paths)
    {
        var accepted = new List<ElUploadFile>();
        foreach (var path in paths)
        {
            var file = CreateFileFromPath(path);
            if (!IsAccepted(Accept, path))
            {
                FileRejected?.Invoke(this, new ElUploadRejectedEventArgs(file, ElWinLocale.Current.UploadTypeInvalidText));
                continue;
            }

            accepted.Add(file);
        }

        if (accepted.Count > 0)
        {
            AddFiles(accepted);
        }
    }

    internal void NotifyPreview(ElUploadFile file) => Preview?.Invoke(this, new ElUploadFileEventArgs(file));

    internal bool UpdateDragOverState(string[]? paths)
    {
        if (!Enabled || !Drag || paths is null || paths.Length == 0 || !paths.Any(path => IsAccepted(Accept, path)))
        {
            IsDragOver = false;
            return false;
        }

        IsDragOver = true;
        return true;
    }

    internal void ProcessDroppedPaths(IEnumerable<string> paths)
    {
        var accepted = new List<ElUploadFile>();
        foreach (var path in paths)
        {
            var file = CreateFileFromPath(path);
            if (!IsAccepted(Accept, path))
            {
                FileRejected?.Invoke(this, new ElUploadRejectedEventArgs(file, ElWinLocale.Current.UploadTypeInvalidText));
                continue;
            }

            accepted.Add(file);
        }

        if (accepted.Count > 0)
        {
            AddFiles(accepted);
        }
    }

    private void UpdateDragOver(DragEventArgs e)
    {
        var paths = e.Data is not null && e.Data.GetDataPresent(DataFormats.FileDrop) ? e.Data.GetData(DataFormats.FileDrop) as string[] : null;
        if (UpdateDragOverState(paths))
        {
            e.Effect = DragDropEffects.Copy;
        }
        else
        {
            e.Effect = DragDropEffects.None;
        }
    }

    private void ObserveFileList(IList? list)
    {
        if (_observedFileList is not null)
        {
            _observedFileList.CollectionChanged -= OnExternalFileListChanged;
            _observedFileList = null;
        }

        if (list is INotifyCollectionChanged observable)
        {
            _observedFileList = observable;
            observable.CollectionChanged += OnExternalFileListChanged;
        }
    }

    private void OnExternalFileListChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        if (!_syncingFileList)
        {
            SyncFilesFromFileList();
        }
    }

    private void SyncFilesFromFileList()
    {
        if (_fileList is null)
        {
            return;
        }

        _syncingExternalList = true;
        try
        {
            _files.Clear();
            foreach (var item in _fileList)
            {
                if (item is ElUploadFile file)
                {
                    _files.Add(file);
                }
            }
        }
        finally
        {
            _syncingExternalList = false;
        }
    }

    private void SyncFileListFromFiles()
    {
        if (_fileList is null || _syncingExternalList)
        {
            return;
        }

        _syncingFileList = true;
        try
        {
            _fileList.Clear();
            foreach (var file in _files)
            {
                _fileList.Add(file);
            }
        }
        finally
        {
            _syncingFileList = false;
        }
    }

    private void ClearFilesInternal()
    {
        foreach (var cts in _cancellations.Values.ToList())
        {
            cts.Cancel();
        }

        _cancellations.Clear();
        if (BeforeRemove is not null)
        {
            var remove = _files.Where(file => BeforeRemove(file)).ToList();
            foreach (var file in remove)
            {
                _files.Remove(file);
            }
        }
        else
        {
            _files.Clear();
        }
    }

    private async Task UploadFileAsync(ElUploadFile file)
    {
        if (file.Status != ElUploadStatus.Ready)
        {
            return;
        }

        var transport = Transport;
        if (transport is null)
        {
            file.Status = ElUploadStatus.Fail;
            file.Error = ElWinLocale.Current.UploadNoTransportText;
            UploadError?.Invoke(this, new ElUploadFileEventArgs(file));
            FilesChanged?.Invoke(this, EventArgs.Empty);
            Invalidate();
            return;
        }

        file.Headers = Headers is null ? null : new Dictionary<string, string>(Headers);
        file.FormData = Data is null ? null : new Dictionary<string, object?>(Data);
        file.FieldName = Name;
        file.WithCredentials = WithCredentials;
        var cts = new CancellationTokenSource();
        _cancellations[file.Uid] = cts;
        file.Status = ElUploadStatus.Uploading;
        file.Progress = 0;
        file.Error = null;
        FilesChanged?.Invoke(this, EventArgs.Empty);
        Invalidate();

        try
        {
            var progress = new UploadProgress(this, value =>
            {
                file.Progress = value;
                ProgressChanged?.Invoke(this, new ElUploadFileEventArgs(file));
                Invalidate();
            });
            var result = await transport.UploadAsync(file, progress, cts.Token).ConfigureAwait(true);
            if (cts.IsCancellationRequested)
            {
                RestoreReady(file);
                return;
            }

            if (result is null || !result.Success)
            {
                file.Status = ElUploadStatus.Fail;
                file.Error = result?.Message ?? ElWinLocale.Current.UploadFailedText;
                UploadError?.Invoke(this, new ElUploadFileEventArgs(file));
            }
            else
            {
                file.Status = ElUploadStatus.Success;
                file.Progress = 100;
                file.Url = result.Url;
                file.Response = result.Data;
                file.PreviewUrl = result.Url ?? file.FullPath;
                UploadSuccess?.Invoke(this, new ElUploadFileEventArgs(file));
            }
        }
        catch (OperationCanceledException)
        {
            RestoreReady(file);
        }
        catch (Exception ex)
        {
            if (cts.IsCancellationRequested)
            {
                RestoreReady(file);
            }
            else
            {
                file.Status = ElUploadStatus.Fail;
                file.Error = ex.Message;
                UploadError?.Invoke(this, new ElUploadFileEventArgs(file));
            }
        }
        finally
        {
            _cancellations.Remove(file.Uid);
            cts.Dispose();
            FilesChanged?.Invoke(this, EventArgs.Empty);
            Change?.Invoke(this, new ElUploadFileEventArgs(file));
            Invalidate();
        }
    }

    private void RestoreReady(ElUploadFile file)
    {
        file.Status = ElUploadStatus.Ready;
        file.Progress = 0;
        file.Error = null;
        FilesChanged?.Invoke(this, EventArgs.Empty);
        Invalidate();
    }

    private void RetryUpload(ElUploadFile file)
    {
        if (!Enabled || file.Status == ElUploadStatus.Uploading)
        {
            return;
        }

        file.Status = ElUploadStatus.Ready;
        file.Progress = 0;
        file.Error = null;
        FilesChanged?.Invoke(this, EventArgs.Empty);
        _ = UploadFileAsync(file);
    }

    private string BuildDialogFilter(string? accept)
    {
        if (accept is null || !accept.Contains('|'))
        {
            var patterns = ElSplit.SplitTrim(accept ?? string.Empty, new[] { ',', ';' })
                .SelectMany(ExpandAcceptPattern)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToArray();
            if (patterns.Length == 0)
            {
                return ElWinLocale.Current.UploadAllFilesFilterText;
            }

            return ElWinLocale.Current.Format("el.upload.filterAllowed", string.Join(";", patterns));
        }

        return accept;
    }

    private static IEnumerable<string> ExpandAcceptPattern(string pattern)
    {
        if (pattern is "*" or "*.*" or "*/*")
        {
            yield return "*.*";
            yield break;
        }

        if (pattern.StartsWith("*.", StringComparison.Ordinal))
        {
            yield return pattern;
            yield break;
        }

        var slashIndex = pattern.IndexOf('/');
        if (slashIndex > 0)
        {
            var category = pattern[..slashIndex];
            if (pattern[(slashIndex + 1)..] == "*" && MimeCategoryExtensions.TryGetValue(category, out var extensions))
            {
                foreach (var ext in extensions)
                {
                    yield return "*" + ext;
                }
            }

            yield break;
        }

        yield return "*" + (pattern.StartsWith(".", StringComparison.Ordinal) ? pattern : "." + pattern);
    }

    private static ElUploadFile CreateFileFromPath(string path)
    {
        var info = new FileInfo(path);
        return new ElUploadFile(info.Name, path, info.Exists ? info.Length : 0);
    }

    private void OnFilesChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        ReflowHeight();
        Invalidate();
        SyncFileListFromFiles();
        if (!_suppressFilesChanged)
        {
            FilesChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    private void ReflowHeight()
    {
        if (!IsHandleCreated || IsDisposed)
        {
            return;
        }

        if (!ShowFileList || _files.Count == 0)
        {
            Height = Math.Max(1, ScaleDip(ButtonDip));
            return;
        }

        if (ListType != ElUploadListType.Text)
        {
            var columns = Math.Max(1, (int)((Width + ScaleDip(CardGapDip)) / (ScaleDip(CardWidthDip) + ScaleDip(CardGapDip))));
            var rows = (_files.Count + columns - 1) / columns;
            Height = Math.Max(1, ScaleDip(ButtonDip + GapDip) + rows * ScaleDip(CardHeightDip + CardGapDip));
            return;
        }

        Height = Math.Max(1, ScaleDip(ButtonDip + GapDip) + _files.Count * ScaleDip(RowDip) + ScaleDip(4));
    }

    private sealed class UploadProgress : IProgress<double>
    {
        private readonly ElUpload _owner;
        private readonly Action<double> _action;

        public UploadProgress(ElUpload owner, Action<double> action)
        {
            _owner = owner;
            _action = action;
        }

        public void Report(double value)
        {
            if (_owner.IsDisposed)
            {
                return;
            }

            if (_owner.InvokeRequired)
            {
                _owner.BeginInvoke(new Action(() =>
                {
                    if (!_owner.IsDisposed)
                    {
                        _action(value);
                    }
                }));
            }
            else
            {
                _action(value);
            }
        }
    }
}
