using System.IO;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using ElPlus.DiaryDemo.Models;

namespace ElPlus.DiaryDemo.Services;

/// <summary>
/// 本地日记存储：把 <see cref="DiaryNotebook"/> 序列化为 JSON 文件，写入采用临时文件原子替换。
/// </summary>
public sealed class DiaryStore
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        Converters = { new JsonStringEnumConverter() },
        PropertyNameCaseInsensitive = true,
    };

    /// <summary>创建存储服务。</summary>
    /// <param name="filePath">数据文件完整路径；为空时使用 <c>%LocalAppData%\ElPlusDiaryDemo\diary.json</c>。</param>
    public DiaryStore(string? filePath = null)
    {
        FilePath = string.IsNullOrWhiteSpace(filePath) ? GetDefaultFilePath() : filePath;
    }

    /// <summary>数据文件完整路径。</summary>
    public string FilePath { get; }

    /// <summary>默认数据文件路径。</summary>
    public static string GetDefaultFilePath() =>
        Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "ElPlusDiaryDemo",
            "diary.json");

    /// <summary>获取指定日记的图片附件目录（与数据文件同级的 <c>attachments</c> 子目录）。</summary>
    /// <param name="noteId">日记标识；非法文件名字符会替换为下划线。</param>
    /// <returns>附件目录的完整路径（目录可能尚未创建）。</returns>
    public string GetAttachmentDirectory(string noteId)
    {
        var baseDirectory = Path.GetDirectoryName(Path.GetFullPath(FilePath)) ?? ".";
        var segment = new StringBuilder();
        foreach (var ch in string.IsNullOrWhiteSpace(noteId) ? "note" : noteId.Trim())
        {
            segment.Append(Path.GetInvalidFileNameChars().Contains(ch) || ch == '.' || ch == ':' ? '_' : ch);
        }

        var safe = segment.ToString().Trim('_');
        if (string.IsNullOrEmpty(safe))
        {
            safe = "note";
        }

        return Path.Combine(baseDirectory, "attachments", safe);
    }

    /// <summary>删除指定日记的图片附件目录；目录不存在或删除失败时忽略。</summary>
    /// <param name="noteId">日记标识。</param>
    public void DeleteAttachments(string noteId)
    {
        var directory = GetAttachmentDirectory(noteId);
        try
        {
            if (Directory.Exists(directory))
            {
                Directory.Delete(directory, recursive: true);
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // 清理失败不阻塞删除日记
        }
    }

    /// <summary>读取本地日记本；文件不存在或损坏时返回空日记本。</summary>
    public DiaryNotebook Load()
    {
        if (!File.Exists(FilePath))
        {
            return new DiaryNotebook();
        }

        try
        {
            var json = File.ReadAllText(FilePath, Encoding.UTF8);
            return JsonSerializer.Deserialize<DiaryNotebook>(json, JsonOptions) ?? new DiaryNotebook();
        }
        catch (JsonException)
        {
            return new DiaryNotebook();
        }
    }

    /// <summary>原子写入本地日记本：先写临时文件，再替换目标文件。</summary>
    public void Save(DiaryNotebook notebook)
    {
        ArgumentNullException.ThrowIfNull(notebook);
        var directory = Path.GetDirectoryName(FilePath);
        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }

        var json = JsonSerializer.Serialize(notebook, JsonOptions);
        var tempPath = FilePath + ".tmp";
        File.WriteAllText(tempPath, json, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
        File.Move(tempPath, FilePath, overwrite: true);
    }
}
