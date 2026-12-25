namespace ElPlus.WinForms;

/// <summary>上传结果，对应 Element Plus <c>el-upload</c> 的请求返回。</summary>
public sealed class ElUploadResult
{
    /// <summary>是否成功，默认 true。</summary>
    public bool Success { get; set; } = true;

    /// <summary>成功后的访问地址，默认 null。</summary>
    public string? Url { get; set; }

    /// <summary>失败时的原因文本，默认 null。</summary>
    public string? Message { get; set; }

    /// <summary>传输器自定义的响应数据，默认 null。</summary>
    public object? Data { get; set; }
}

/// <summary>
/// 上传传输器抽象。库本身不耦合任何 HTTP 客户端，由使用方注入实现（HTTP、对象存储或 Demo 中的内存实现）；
/// 未注入时 <see cref="ElUpload"/> 会把文件标记为失败并触发 <see cref="ElUpload.UploadError"/>。
/// </summary>
public interface IUploadTransport
{
    /// <summary>上传单个文件。</summary>
    /// <param name="file">待上传文件。</param>
    /// <param name="progress">进度回调（0–100），可空。</param>
    /// <param name="cancellationToken">取消令牌（用户取消上传时触发）。</param>
    /// <returns>上传结果；抛出异常视为失败。</returns>
    Task<ElUploadResult> UploadAsync(ElUploadFile file, IProgress<double>? progress, CancellationToken cancellationToken);
}

/// <summary>携带单个上传文件的事件参数。</summary>
public sealed class ElUploadFileEventArgs : EventArgs
{
    /// <summary>创建事件参数。</summary>
    /// <param name="file">相关文件。</param>
    public ElUploadFileEventArgs(ElUploadFile file) => File = file;

    /// <summary>相关文件。</summary>
    public ElUploadFile File { get; }
}

/// <summary>文件被校验拒绝时的事件参数。</summary>
public sealed class ElUploadRejectedEventArgs : EventArgs
{
    /// <summary>创建事件参数。</summary>
    /// <param name="file">被拒绝的文件。</param>
    /// <param name="reason">拒绝原因。</param>
    public ElUploadRejectedEventArgs(ElUploadFile file, string reason)
    {
        File = file;
        Reason = reason;
    }

    /// <summary>被拒绝的文件。</summary>
    public ElUploadFile File { get; }

    /// <summary>拒绝原因。</summary>
    public string Reason { get; }
}
