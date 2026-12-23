using System.ComponentModel;
using System.Globalization;
using System.Runtime.CompilerServices;

namespace ElPlus;

/// <summary>上传文件的状态。</summary>
public enum ElUploadFileStatus
{
    /// <summary>待上传。</summary>
    Ready,

    /// <summary>上传中。</summary>
    Uploading,

    /// <summary>上传成功。</summary>
    Success,

    /// <summary>上传失败。</summary>
    Fail,
}

/// <summary>
/// 上传文件模型（<see cref="ElUpload"/> 的文件列表项）。支持数据绑定通知：状态、进度、错误变化会通知界面。
/// </summary>
public sealed class ElUploadFile : INotifyPropertyChanged
{
    private ElUploadFileStatus _status = ElUploadFileStatus.Ready;
    private double _progress;
    private string? _error;

    /// <summary>文件唯一标识（创建时自动生成）。</summary>
    public string Uid { get; } = Guid.NewGuid().ToString("N");

    /// <summary>文件名（含扩展名）。</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>文件大小（字节）。</summary>
    public long Size { get; set; }

    /// <summary>MIME 类型，可选。</summary>
    public string? ContentType { get; set; }

    /// <summary>文件内容（内存中的字节）；null 时由传输器按 <see cref="LocalPath"/> 读取。</summary>
    public byte[]? Content { get; set; }

    /// <summary>本地文件路径（通过文件对话框或拖拽添加时提供）。</summary>
    public string? LocalPath { get; set; }

    /// <summary>上传状态，默认 <see cref="ElUploadFileStatus.Ready"/>。</summary>
    public ElUploadFileStatus Status
    {
        get => _status;
        set
        {
            if (_status == value)
            {
                return;
            }

            _status = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(IsUploading));
            OnPropertyChanged(nameof(IsSuccess));
            OnPropertyChanged(nameof(IsFail));
        }
    }

    /// <summary>上传进度（0–100），默认 0。</summary>
    public double Progress
    {
        get => _progress;
        set
        {
            var clamped = Math.Clamp(value, 0d, 100d);
            if (Math.Abs(_progress - clamped) < 0.001)
            {
                return;
            }

            _progress = clamped;
            OnPropertyChanged();
        }
    }

    /// <summary>失败原因，默认 null。</summary>
    public string? Error
    {
        get => _error;
        set
        {
            if (string.Equals(_error, value, StringComparison.Ordinal))
            {
                return;
            }

            _error = value;
            OnPropertyChanged();
        }
    }

    /// <summary>传输器返回的响应数据，默认 null。</summary>
    public object? Response { get; set; }

    /// <summary>上传成功后的访问地址，默认 null。</summary>
    public string? Url { get; set; }

    /// <summary>是否正在上传（只读）。</summary>
    public bool IsUploading => Status == ElUploadFileStatus.Uploading;

    /// <summary>是否上传成功（只读）。</summary>
    public bool IsSuccess => Status == ElUploadFileStatus.Success;

    /// <summary>是否上传失败（只读）。</summary>
    public bool IsFail => Status == ElUploadFileStatus.Fail;

    /// <summary>格式化后的文件大小文本（如 “1.2 KB”）。</summary>
    public string SizeText => FormatSize(Size);

    /// <inheritdoc />
    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>把字节数格式化为可读文本（B / KB / MB / GB）。</summary>
    /// <param name="size">字节数。</param>
    public static string FormatSize(long size)
    {
        if (size < 1024)
        {
            return $"{size} B";
        }

        double value = size;
        var units = new[] { "KB", "MB", "GB", "TB" };
        var index = -1;
        do
        {
            value /= 1024d;
            index++;
        }
        while (value >= 1024d && index < units.Length - 1);

        return $"{value.ToString("0.#", CultureInfo.InvariantCulture)} {units[index]}";
    }

    private void OnPropertyChanged([CallerMemberName] string? propertyName = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
}
