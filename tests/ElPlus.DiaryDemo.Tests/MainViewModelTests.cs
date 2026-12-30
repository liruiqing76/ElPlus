using System.IO;
using ElPlus.DiaryDemo.Models;
using ElPlus.DiaryDemo.Services;
using ElPlus.DiaryDemo.ViewModels;

namespace ElPlus.DiaryDemo.Tests;

public sealed class MainViewModelTests : IDisposable
{
    private static readonly DateTime FixedNow = new(2026, 12, 30, 21, 0, 0);
    private readonly string _directory = Path.Combine(Path.GetTempPath(), "ElPlusDiaryVmTests", Guid.NewGuid().ToString("N"));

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
        }
    }

    private (MainViewModel Vm, DiaryStore Store, string Path) Create(bool seed = true)
    {
        var path = Path.Combine(_directory, "diary.json");
        var store = new DiaryStore(path);
        return (new MainViewModel(store, seed, () => FixedNow), store, path);
    }

    [Fact]
    public void InitialState_ShouldSelectTodayLatestNote_AndBuildTree()
    {
        var (vm, _, _) = Create();

        Assert.Equal("welcome", vm.SelectedNote?.Id);
        Assert.Equal("2026年12月30日 星期三", vm.SelectedDateText);
        Assert.True(vm.HasSelectedNote);
        Assert.True(vm.IsRichNote);
        Assert.Equal("富文本", vm.SelectedFormatText);
        Assert.Equal("已保存", vm.SaveStatus);
        Assert.Equal(FixedNow, vm.LastSavedAt);

        Assert.Equal(new[] { "(全部日记)", "工作笔记", "生活杂记", "心情随笔" }, vm.TagFilters.Select(t => t.Name));
        Assert.Equal(new[] { 6, 3, 2, 1 }, vm.TagFilters.Select(t => t.Count));

        var roots = vm.BuildTreeNodes();
        Assert.Equal(2, roots.Count);
        Assert.Equal("我的日记 (6)", roots[0].Label);
        Assert.Equal("回收站 (1)", roots[1].Label);
        Assert.Equal(new[] { "2026年 (5)", "2025年 (1)" }, roots[0].Children.Select(n => n.Label));
        var dec = roots[0].Children[0].Children[0];
        Assert.Equal("12月 (4)", dec.Label);
        Assert.Equal(4, dec.Children.Count);
        Assert.Contains(dec.Children, n => n.Label.Contains("欢迎使用 ElPlus 日记"));
        Assert.All(dec.Children, n => Assert.StartsWith("note:", n.Value?.ToString(), StringComparison.Ordinal));
        Assert.Equal("2025年 (1)", roots[0].Children[1].Label);
        var recycled = Assert.Single(roots[1].Children);
        Assert.Contains("已删除的草稿", recycled.Label);
        Assert.Equal("deleted", recycled.Data);
    }

    [Fact]
    public void Search_ShouldFilterTreeAndTagCounts()
    {
        var (vm, _, _) = Create();
        var revisions = 0;
        vm.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(MainViewModel.TreeRevision))
            {
                revisions++;
            }
        };

        vm.SearchText = "周会";

        Assert.True(revisions > 0);
        var root = vm.BuildTreeNodes()[0];
        Assert.Equal("我的日记 (1)", root.Label);
        Assert.Equal("2026年 (1)", Assert.Single(root.Children).Label);
        Assert.Contains("项目周会纪要", Assert.Single(Assert.Single(root.Children).Children).Children.Single().Label);
        Assert.Equal(1, vm.TagFilters[0].Count);
        Assert.Equal(1, vm.TagFilters.Single(t => t.Tag == "工作笔记").Count);
        Assert.Equal(0, vm.TagFilters.Single(t => t.Tag == "心情随笔").Count);

        vm.SearchText = string.Empty;
        Assert.Equal("我的日记 (6)", vm.BuildTreeNodes()[0].Label);
    }

    [Fact]
    public void TagFilter_ShouldFilterTree_AndSearchCombines()
    {
        var (vm, _, _) = Create();
        var work = vm.TagFilters.Single(t => t.Tag == "工作笔记");
        vm.SelectedTagFilter = work;

        var root = vm.BuildTreeNodes()[0];
        Assert.Equal("我的日记 (3)", root.Label);
        Assert.Equal(3, root.Children.Sum(y => y.Children.Sum(m => m.Children.Count)));

        vm.SearchText = "Markdown";
        root = vm.BuildTreeNodes()[0];
        Assert.Equal("我的日记 (1)", root.Label);
        Assert.Contains("Markdown 笔记示例", root.Children.SelectMany(y => y.Children).SelectMany(m => m.Children).Single().Label);

        vm.SearchText = string.Empty;
        vm.SelectedTagFilter = vm.TagFilters.Single(t => t.IsAll);
        Assert.Equal("我的日记 (6)", vm.BuildTreeNodes()[0].Label);
    }

    [Fact]
    public void SelectedDate_ShouldPickNoteOnDate_OrClear_ThenCreateNote()
    {
        var (vm, store, _) = Create();

        vm.SelectedDate = new DateTime(2026, 12, 28);
        Assert.Equal("weekly-meeting", vm.SelectedNote?.Id);
        Assert.Equal(new DateTime(2026, 12, 28), vm.SelectedNote?.Date);

        vm.SelectedDate = new DateTime(2026, 12, 20);
        Assert.Null(vm.SelectedNote);
        Assert.False(vm.HasSelectedNote);

        var created = vm.CreateNoteOnSelectedDate(DiaryFormat.RichText);
        Assert.Equal("2026年12月20日", created.Title);
        Assert.Equal(new DateTime(2026, 12, 20), created.Date);
        Assert.Equal(created.Id, vm.SelectedNote?.Id);
        Assert.Equal(8, vm.Notes.Count);
        Assert.Equal("我的日记 (7)", vm.BuildTreeNodes()[0].Label);
        Assert.Contains(vm.BuildTreeNodes()[0].Children.SelectMany(y => y.Children).SelectMany(m => m.Children),
            n => Equals(n.Value, "note:" + created.Id));

        vm.SaveNow();
        var reloaded = new MainViewModel(store, seedWhenEmpty: false, nowProvider: () => FixedNow);
        Assert.Contains(reloaded.Notes, n => n.Id == created.Id && n.Date == new DateTime(2026, 12, 20));
    }

    [Fact]
    public void EnsureTodayNote_ShouldReuseExistingRichNote_OrCreateWhenEmpty()
    {
        var (seeded, _, _) = Create();
        Assert.Equal("welcome", seeded.EnsureTodayNote().Id);
        Assert.Equal(7, seeded.Notes.Count);

        var emptyPath = Path.Combine(_directory, "empty.json");
        var empty = new MainViewModel(new DiaryStore(emptyPath), seedWhenEmpty: false, nowProvider: () => FixedNow);
        Assert.Null(empty.SelectedNote);

        var note = empty.EnsureTodayNote();
        Assert.Equal(FixedNow.Date, note.Date);
        Assert.Equal(DiaryFormat.RichText, note.Format);
        Assert.Equal("2026年12月30日", note.Title);
        Assert.Single(empty.Notes);
        Assert.True(File.Exists(emptyPath));
    }

    [Fact]
    public void DeleteRestorePurge_ShouldMoveBetweenTreeAndRecycleBin()
    {
        var (vm, _, _) = Create();

        Assert.True(vm.DeleteSelected());
        Assert.Equal(2, vm.Notes.Count(n => n.IsDeleted));
        Assert.Equal("markdown-sample", vm.SelectedNote?.Id);
        Assert.Equal("我的日记 (5)", vm.BuildTreeNodes()[0].Label);
        Assert.Equal("回收站 (2)", vm.BuildTreeNodes()[1].Label);

        Assert.True(vm.SelectNoteById("trash-note"));
        Assert.False(vm.DeleteSelected());

        Assert.True(vm.SelectNoteById("welcome"));
        Assert.True(vm.IsDeletedSelected);
        Assert.False(vm.CanDeleteSelected);
        Assert.True(vm.RestoreSelected());
        Assert.False(vm.IsDeletedSelected);
        Assert.True(vm.CanDeleteSelected);
        Assert.Equal("welcome", vm.SelectedNote?.Id);
        Assert.Equal("我的日记 (6)", vm.BuildTreeNodes()[0].Label);
        Assert.Equal("回收站 (1)", vm.BuildTreeNodes()[1].Label);

        Assert.True(vm.SelectNoteById("trash-note"));
        Assert.True(vm.PurgeSelected());
        Assert.Equal(6, vm.Notes.Count);
        Assert.Null(vm.SelectedNote);
        Assert.Equal("回收站 (0)", vm.BuildTreeNodes()[1].Label);

        Assert.False(vm.RestoreSelected());
        Assert.False(vm.PurgeSelected());
    }

    [Fact]
    public void Tags_ShouldAddRemoveAndRefreshFilterCounts()
    {
        var (vm, _, _) = Create();

        Assert.True(vm.AddTagToSelected("  新标签 "));
        Assert.Contains("新标签", vm.SelectedNote!.Tags);
        Assert.Equal(1, vm.TagFilters.Single(t => t.Tag == "新标签").Count);
        Assert.Equal(2, vm.TagFilters.Single(t => t.Tag == "生活杂记").Count);
        Assert.False(vm.AddTagToSelected("新标签"));
        Assert.False(vm.AddTagToSelected("   "));

        Assert.True(vm.RemoveTagFromSelected("新标签"));
        Assert.DoesNotContain("新标签", vm.SelectedNote.Tags);
        Assert.DoesNotContain(vm.TagFilters, t => t.Tag == "新标签");
        Assert.False(vm.RemoveTagFromSelected("新标签"));
    }

    [Fact]
    public void PlainTextWordCountAndCaret_ShouldUpdate()
    {
        var (vm, _, _) = Create();
        Assert.True(vm.WordCount > 0);

        vm.UpdatePlainText("你好 ElPlus 2026");
        Assert.Equal(4, vm.WordCount);
        Assert.Equal("未保存", vm.SaveStatus);
        Assert.Equal("你好 ElPlus 2026", vm.SelectedNote!.PlainText);

        vm.UpdatePlainText("加载中", markDirty: false);
        Assert.Equal(3, vm.WordCount);
        Assert.Equal("未保存", vm.SaveStatus);

        vm.UpdateCaret(3, 5);
        Assert.Equal(3, vm.CaretLine);
        Assert.Equal(5, vm.CaretColumn);
        vm.UpdateCaret(0, -2);
        Assert.Equal(1, vm.CaretLine);
        Assert.Equal(1, vm.CaretColumn);
    }

    [Theory]
    [InlineData("", 0)]
    [InlineData("   ", 0)]
    [InlineData("你好", 2)]
    [InlineData("你好 ElPlus 2026", 4)]
    [InlineData("hello, world!", 2)]
    [InlineData("C# 与 WPF", 3)]
    public void CountWords_ShouldCountCjkCharsAndWords(string text, int expected) =>
        Assert.Equal(expected, MainViewModel.CountWords(text));

    [Fact]
    public void SaveNow_ShouldPersistChanges_AndReload()
    {
        var (vm, store, _) = Create();
        vm.SelectedNote!.Title = "修改后的标题";
        vm.AddTagToSelected("新标签");
        var extra = vm.CreateNote(new DateTime(2026, 12, 24), DiaryFormat.Markdown);
        extra.Title = "平安夜";

        vm.SaveNow();
        Assert.Equal("已保存", vm.SaveStatus);
        Assert.Equal(FixedNow, vm.LastSavedAt);

        var reloaded = new MainViewModel(store, seedWhenEmpty: false, nowProvider: () => FixedNow);
        Assert.Equal(8, reloaded.Notes.Count);
        Assert.Equal("修改后的标题", reloaded.Notes.Single(n => n.Id == "welcome").Title);
        Assert.Contains("新标签", reloaded.Notes.Single(n => n.Id == "welcome").Tags);
        var reloadedExtra = reloaded.Notes.Single(n => n.Id == extra.Id);
        Assert.Equal("平安夜", reloadedExtra.Title);
        Assert.Equal(DiaryFormat.Markdown, reloadedExtra.Format);
    }
}
