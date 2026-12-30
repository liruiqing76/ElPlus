using System.IO;
using ElPlus.DiaryDemo.Models;
using ElPlus.DiaryDemo.Services;

namespace ElPlus.DiaryDemo.Tests;

public sealed class DiaryStoreTests : IDisposable
{
    private readonly string _directory = Path.Combine(Path.GetTempPath(), "ElPlusDiaryStoreTests", Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        try
        {
            if (Directory.Exists(_directory))
            {
                Directory.Delete(_directory, recursive: true);
            }
        }
        catch (IOException)
        {
            // 清理失败不影响断言
        }
    }

    [Fact]
    public void SaveAndLoad_ShouldRoundTripRichAndMarkdownNotes()
    {
        var path = Path.Combine(_directory, "diary.json");
        var store = new DiaryStore(path);
        var notebook = new DiaryNotebook
        {
            Notes =
            {
                new DiaryNote
                {
                    Id = "rich",
                    Title = "富文本",
                    Date = new DateTime(2026, 12, 30),
                    Format = DiaryFormat.RichText,
                    Tags = new List<string> { "工作笔记" },
                    RichTextRtf = "{\\rtf1 测试}",
                    PlainText = "正文",
                },
                new DiaryNote
                {
                    Id = "md",
                    Title = "Markdown",
                    Date = new DateTime(2026, 12, 29),
                    Format = DiaryFormat.Markdown,
                    Tags = new List<string> { "生活杂记" },
                    Markdown = "# 标题\n\n- 列表",
                    IsDeleted = true,
                },
            },
        };

        store.Save(notebook);
        var loaded = store.Load();

        Assert.Equal(2, loaded.Notes.Count);
        var rich = loaded.Notes.Single(n => n.Id == "rich");
        Assert.Equal("富文本", rich.Title);
        Assert.Equal(DiaryFormat.RichText, rich.Format);
        Assert.Equal(new[] { "工作笔记" }, rich.Tags);
        Assert.Equal("{\\rtf1 测试}", rich.RichTextRtf);
        Assert.False(rich.IsDeleted);
        var md = loaded.Notes.Single(n => n.Id == "md");
        Assert.Equal(DiaryFormat.Markdown, md.Format);
        Assert.True(md.IsDeleted);
        Assert.Contains("# 标题", md.Markdown);
        Assert.False(File.Exists(path + ".tmp"));
    }

    [Fact]
    public void Load_ShouldReturnEmptyNotebook_WhenMissingOrCorrupt()
    {
        var path = Path.Combine(_directory, "missing.json");
        var store = new DiaryStore(path);
        Assert.Empty(store.Load().Notes);

        Directory.CreateDirectory(_directory);
        File.WriteAllText(path, "{ not valid json");
        Assert.Empty(store.Load().Notes);
    }

    [Fact]
    public void SaveTwice_ShouldOverwriteWithoutLeavingTempFile()
    {
        var path = Path.Combine(_directory, "nested", "diary.json");
        var store = new DiaryStore(path);
        store.Save(new DiaryNotebook { Notes = { new DiaryNote { Id = "one" } } });
        store.Save(new DiaryNotebook { Notes = { new DiaryNote { Id = "two" } } });

        Assert.True(File.Exists(path));
        Assert.False(File.Exists(path + ".tmp"));
        Assert.Equal("two", Assert.Single(store.Load().Notes).Id);
    }

    [Fact]
    public void GetAttachmentDirectory_ShouldUseSafePerNoteFolder_AndDelete()
    {
        var path = Path.Combine(_directory, "diary.json");
        var store = new DiaryStore(path);
        var first = store.GetAttachmentDirectory("note/with:bad*chars");
        var second = store.GetAttachmentDirectory("welcome");

        Assert.StartsWith(_directory, first, StringComparison.OrdinalIgnoreCase);
        Assert.Contains(Path.Combine("attachments", "note_with_bad_chars"), first, StringComparison.Ordinal);
        Assert.EndsWith(Path.Combine("attachments", "welcome"), second, StringComparison.Ordinal);
        Assert.NotEqual(first, second);

        Directory.CreateDirectory(second);
        File.WriteAllText(Path.Combine(second, "image.png"), "x");
        store.DeleteAttachments("welcome");
        Assert.False(Directory.Exists(second));
    }

    [Fact]
    public void DefaultFilePath_ShouldLiveUnderLocalAppData()
    {
        var path = DiaryStore.GetDefaultFilePath();
        Assert.EndsWith(Path.Combine("ElPlusDiaryDemo", "diary.json"), path, StringComparison.Ordinal);
        Assert.Equal(path, new DiaryStore().FilePath);
    }
}
