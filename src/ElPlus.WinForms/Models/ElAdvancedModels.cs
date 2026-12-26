using System.Drawing;

namespace ElPlus.WinForms;

/// <summary>上传文件状态。</summary>
public enum ElUploadStatus
{
    /// <summary>已选择，等待上传。</summary>
    Ready,

    /// <summary>上传中。</summary>
    Uploading,

    /// <summary>上传成功。</summary>
    Success,

    /// <summary>上传失败。</summary>
    Fail,
}

/// <summary>文件列表展示类型，对应 Element Plus <c>el-upload</c> 的 <c>list-type</c>。</summary>
public enum ElUploadListType
{
    /// <summary>文本列表（默认），每行显示名称、大小与状态。</summary>
    Text,

    /// <summary>图片列表：横向排列并显示缩略图。</summary>
    Picture,

    /// <summary>图片卡片列表：横向排列、显示缩略图与删除按钮。</summary>
    PictureCard,
}

/// <summary>级联选择器的一个选项节点，对应 Element Plus <c>el-cascader</c> 的 options 节点。</summary>
public sealed class ElCascaderOption
{
    /// <summary>初始化级联选项。</summary>
    public ElCascaderOption()
    {
    }

    /// <summary>初始化级联选项。</summary>
    /// <param name="label">显示文本。</param>
    /// <param name="value">选项值；为 null 时使用显示文本。</param>
    /// <param name="children">子选项。</param>
    public ElCascaderOption(string label, object? value = null, params ElCascaderOption[] children)
    {
        Label = label;
        Value = value;
        if (children is not null)
        {
            Children.AddRange(children);
        }
    }

    /// <summary>显示文本。</summary>
    public string Label { get; set; } = string.Empty;

    /// <summary>选项值；为 null 时使用 <see cref="Label"/>。</summary>
    public object? Value { get; set; }

    /// <summary>是否禁用，默认 false。</summary>
    public bool Disabled { get; set; }

    /// <summary>子选项列表。</summary>
    public List<ElCascaderOption> Children { get; } = new();

    /// <summary>是否存在子选项。</summary>
    public bool HasChildren => Children.Count > 0;

    /// <summary>实际值：<see cref="Value"/> 为 null 时回退到 <see cref="Label"/>。</summary>
    public object EffectiveValue => Value ?? Label;

    /// <summary>返回显示文本。</summary>
    public override string ToString() => Label;
}

/// <summary>上传控件中的一个文件条目。</summary>
public sealed class ElUploadFile
{
    /// <summary>初始化上传文件条目。</summary>
    /// <param name="fileName">文件名（含扩展名）。</param>
    /// <param name="fullPath">完整路径，可为空字符串。</param>
    /// <param name="size">文件字节数，默认 0。</param>
    public ElUploadFile(string fileName, string fullPath = "", long size = 0)
    {
        FileName = fileName ?? string.Empty;
        FullPath = fullPath ?? string.Empty;
        Size = Math.Max(0, size);
    }

    /// <summary>文件名。</summary>
    public string FileName { get; }

    /// <summary>完整路径；手动添加时可省略。</summary>
    public string FullPath { get; set; }

    /// <summary>文件大小（字节）。</summary>
    public long Size { get; }

    /// <summary>上传状态，默认 <see cref="ElUploadStatus.Ready"/>。</summary>
    public ElUploadStatus Status { get; set; } = ElUploadStatus.Ready;

    /// <summary>条目标识（用于取消上传时定位）；创建时自动生成，默认非空。</summary>
    public string Uid { get; } = Guid.NewGuid().ToString("N");

    /// <summary>文件名别名，对应 WPF 侧 <c>ElUploadFile.Name</c>。</summary>
    public string Name => FileName;

    /// <summary>本地完整路径别名，对应 WPF 侧 <c>ElUploadFile.LocalPath</c>。</summary>
    public string LocalPath
    {
        get => FullPath;
        set => FullPath = value ?? string.Empty;
    }

    /// <summary>MIME 内容类型，默认 null（由传输器自行推断）。</summary>
    public string? ContentType { get; set; }

    /// <summary>文件二进制内容，默认 null（按需由传输器读取 <see cref="FullPath"/>）。</summary>
    public byte[]? Content { get; set; }

    /// <summary>上传进度（0–100），默认 0。</summary>
    public double Progress { get; set; }

    /// <summary>失败原因文本，默认 null。</summary>
    public string? Error { get; set; }

    /// <summary>上传成功后的访问地址，默认 null。</summary>
    public string? Url { get; set; }

    /// <summary>传输器返回的原始响应数据，默认 null。</summary>
    public object? Response { get; set; }

    /// <summary>本次上传附加的请求头，默认 null。</summary>
    public IDictionary<string, string>? Headers { get; set; }

    /// <summary>本次上传附加的表单字段，默认 null。</summary>
    public IDictionary<string, object?>? FormData { get; set; }

    /// <summary>上传请求使用的文件字段名，默认 null。</summary>
    public string? FieldName { get; set; }

    /// <summary>上传请求是否携带凭据，默认 false。</summary>
    public bool WithCredentials { get; set; }

    /// <summary>图片预览地址（用于图片列表展示），默认 null。</summary>
    public string? PreviewUrl { get; set; }

    /// <summary>当前是否处于上传中。</summary>
    public bool IsUploading => Status == ElUploadStatus.Uploading;

    /// <summary>当前是否上传成功。</summary>
    public bool IsSuccess => Status == ElUploadStatus.Success;

    /// <summary>当前是否上传失败。</summary>
    public bool IsFail => Status == ElUploadStatus.Fail;

    /// <summary>格式化为易读的大小文本（B / KB / MB）。</summary>
    public string SizeText
    {
        get
        {
            if (Size < 1024)
            {
                return $"{Size} B";
            }

            if (Size < 1024 * 1024)
            {
                return $"{Size / 1024.0:0.#} KB";
            }

            return $"{Size / (1024.0 * 1024.0):0.##} MB";
        }
    }

    /// <summary>把字节数格式化为易读文本（B / KB / MB），与 <see cref="SizeText"/> 口径一致。</summary>
    /// <param name="size">字节数，负值按 0 处理。</param>
    public static string FormatSize(long size)
    {
        var value = Math.Max(0, size);
        if (value < 1024)
        {
            return $"{value} B";
        }

        return value < 1024 * 1024 ? $"{value / 1024.0:0.#} KB" : $"{value / (1024.0 * 1024.0):0.##} MB";
    }
}

/// <summary>颜色选择器的预置色板与颜色转换辅助（数据层，供自绘控件引用）。</summary>
public static class ElColorPalette
{
    private static readonly string[] PaletteHex =
    {
        "#409EFF", "#53A8FF", "#66B1FF", "#79BBFF", "#8CC5FF", "#A0CFFF", "#B3D8FF", "#C6E2FF", "#D9ECFF", "#ECF5FF",
        "#67C23A", "#85CE61", "#95D475", "#A4DA8F", "#B3E19D", "#C2E7B0", "#D1EDC4", "#E1F3D8", "#F0F9EB", "#F5FAF0",
        "#E6A23C", "#EBB563", "#EFC078", "#F3CC8C", "#F6D8A1", "#F9E3B6", "#FBEBCA", "#FDF2DF", "#FEF8F0", "#FFFBF7",
        "#F56C6C", "#F78989", "#F8A6A6", "#FBC2C2", "#FCD5D5", "#FDE2E2", "#FDECEC", "#FEF1F1", "#FEF5F5", "#FEF9F9",
        "#909399", "#A6A9AD", "#B1B3B8", "#BEC0C4", "#C0C4CC", "#C8CACD", "#CFD1D4", "#D3D4D6", "#DCDFE6", "#E4E7ED",
    };

    /// <summary>预置色板（50 个颜色）。</summary>
    public static IReadOnlyList<Color> Colors { get; } = PaletteHex.Select(ParseOrDefault).ToList();

    /// <summary>尝试解析 <c>#RRGGBB</c> 或 <c>#AARRGGBB</c> 颜色文本。</summary>
    /// <param name="hex">十六进制颜色文本，允许前导 #。</param>
    /// <param name="color">解析成功时的颜色。</param>
    public static bool TryParse(string? hex, out Color color)
    {
        color = Color.Empty;
        if (string.IsNullOrWhiteSpace(hex))
        {
            return false;
        }

        var text = hex!.Trim();
        if (!text.StartsWith("#", StringComparison.Ordinal))
        {
            text = "#" + text;
        }

        try
        {
            var el = ElColor.FromHex(text);
            color = Color.FromArgb(el.A, el.R, el.G, el.B);
            return true;
        }
        catch (FormatException)
        {
            return false;
        }
        catch (ArgumentException)
        {
            return false;
        }
    }

    /// <summary>把 Core 颜色转为 GDI+ 颜色。</summary>
    /// <param name="color">Core 颜色。</param>
    public static Color ToDrawing(ElColor color) => Color.FromArgb(color.A, color.R, color.G, color.B);

    private static Color ParseOrDefault(string hex) => TryParse(hex, out var color) ? color : Color.Empty;
}
