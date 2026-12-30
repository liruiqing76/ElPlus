using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using ElPlus.DiaryDemo.Models;
using ElPlus.DiaryDemo.Services;

namespace ElPlus.DiaryDemo.ViewModels;

/// <summary>日记本主视图模型：管理本地日记、筛选、树结构投影与增删还原。</summary>
public sealed class MainViewModel : INotifyPropertyChanged
{
    /// <summary>「全部日记」筛选项名称。</summary>
    public const string AllTagName = "(全部日记)";

    private static readonly string[] DefaultTags = { "工作笔记", "生活杂记", "心情随笔" };
    private static readonly string[] WeekdayNames = { "星期日", "星期一", "星期二", "星期三", "星期四", "星期五", "星期六" };

    private readonly DiaryStore _store;
    private readonly Func<DateTime> _now;
    private readonly DiaryNotebook _notebook;
    private readonly List<DiaryNote> _notes;
    private DiaryNote? _selectedNote;
    private DateTime _selectedDate;
    private string _searchText = string.Empty;
    private TagFilterItem? _selectedTagFilter;
    private string _saveStatus = "已保存";
    private int _wordCount;
    private int _caretLine = 1;
    private int _caretColumn = 1;
    private bool _refreshingTags;

    /// <summary>创建主视图模型并载入本地日记本。</summary>
    /// <param name="store">本地存储服务。</param>
    /// <param name="seedWhenEmpty">数据文件为空时是否写入示例数据；默认 true。</param>
    /// <param name="nowProvider">时间提供器（测试用）；为空时使用系统时间。</param>
    public MainViewModel(DiaryStore store, bool seedWhenEmpty = true, Func<DateTime>? nowProvider = null)
    {
        _store = store ?? throw new ArgumentNullException(nameof(store));
        _now = nowProvider ?? (() => DateTime.Now);
        _notebook = _store.Load();
        _notes = _notebook.Notes;
        if (_notes.Count == 0 && seedWhenEmpty)
        {
            _notebook = SampleData.Create(_now().Date);
            _notes = _notebook.Notes;
        }

        _notebook.Notes = _notes;
        _selectedDate = _now().Date;
        LastSavedAt = _now();
        RebuildTagFilters(selectAll: true);
        SelectedNote = PickInitialNote();
    }

    /// <summary>全部日记（含回收站）。</summary>
    public IReadOnlyList<DiaryNote> Notes => _notes;

    /// <summary>当前时间（由注入的时间提供器给出，便于测试与截图固定时间）。</summary>
    public DateTime CurrentTime => _now();

    /// <summary>标签筛选项集合。</summary>
    public ObservableCollection<TagFilterItem> TagFilters { get; } = new();

    /// <summary>当前选中的日记；为 null 表示当前日期没有日记。</summary>
    public DiaryNote? SelectedNote
    {
        get => _selectedNote;
        set
        {
            if (ReferenceEquals(_selectedNote, value))
            {
                return;
            }

            BeforeNoteChanged?.Invoke(this, _selectedNote);
            _selectedNote = value;
            if (value is not null)
            {
                SetBackingDate(value.Date.Date);
            }

            OnPropertyChanged();
            OnPropertyChanged(nameof(HasSelectedNote));
            OnPropertyChanged(nameof(IsRichNote));
            OnPropertyChanged(nameof(IsMarkdownNote));
            OnPropertyChanged(nameof(SelectedFormatText));
            OnPropertyChanged(nameof(IsDeletedSelected));
            OnPropertyChanged(nameof(CanDeleteSelected));
            OnPropertyChanged(nameof(SelectedDateText));
            WordCount = value is null ? 0 : CountWords(value.PlainText);
            CaretLine = 1;
            CaretColumn = 1;
        }
    }

    /// <summary>切换选中日记前触发，参数为即将被替换的旧日记；界面可在此把编辑器内容回写到旧日记。</summary>
    public event EventHandler<DiaryNote?>? BeforeNoteChanged;

    /// <summary>当前选中的日期（与日历双向绑定）；修改后会选中该日期的第一篇未删除日记，没有则清空选中。</summary>
    public DateTime SelectedDate
    {
        get => _selectedDate;
        set
        {
            var date = value.Date;
            if (_selectedDate == date)
            {
                return;
            }

            _selectedDate = date;
            OnPropertyChanged();
            OnPropertyChanged(nameof(SelectedDateText));
            var match = _notes
                .Where(n => !n.IsDeleted && n.Date.Date == date)
                .OrderByDescending(n => n.UpdatedAt)
                .FirstOrDefault();
            SelectedNote = match;
        }
    }

    /// <summary>选中日期对应的中文标题，例如「2026年12月30日 星期三」。</summary>
    public string SelectedDateText =>
        $"{_selectedDate:yyyy年M月d日} {WeekdayNames[(int)_selectedDate.DayOfWeek]}";

    /// <summary>搜索关键字（标题 / 正文 / 标签）；修改后重建树与标签计数。</summary>
    public string SearchText
    {
        get => _searchText;
        set
        {
            var text = value ?? string.Empty;
            if (_searchText == text)
            {
                return;
            }

            _searchText = text;
            OnPropertyChanged();
            RefreshDerived();
        }
    }

    /// <summary>当前标签筛选；为 null 或「全部日记」表示不按标签筛选。</summary>
    public TagFilterItem? SelectedTagFilter
    {
        get => _selectedTagFilter;
        set
        {
            if (ReferenceEquals(_selectedTagFilter, value))
            {
                return;
            }

            _selectedTagFilter = value ?? TagFilters.FirstOrDefault();
            OnPropertyChanged();
            if (!_refreshingTags)
            {
                BumpTreeRevision();
            }
        }
    }

    /// <summary>当前筛选条件下树结构需要重建时递增。</summary>
    public int TreeRevision { get; private set; }

    /// <summary>是否存在选中的日记。</summary>
    public bool HasSelectedNote => _selectedNote is not null;

    /// <summary>当前选中的是否为富文本日记。</summary>
    public bool IsRichNote => _selectedNote is { Format: DiaryFormat.RichText };

    /// <summary>当前选中的是否为 Markdown 日记。</summary>
    public bool IsMarkdownNote => _selectedNote is { Format: DiaryFormat.Markdown };

    /// <summary>当前选中日记格式的中文名称（富文本 / Markdown）。</summary>
    public string SelectedFormatText => _selectedNote?.Format == DiaryFormat.Markdown ? "Markdown" : "富文本";

    /// <summary>当前选中的日记是否在回收站中（只读）。</summary>
    public bool IsDeletedSelected => _selectedNote?.IsDeleted == true;

    /// <summary>当前是否可删除（选中且未删除）。</summary>
    public bool CanDeleteSelected => _selectedNote is { IsDeleted: false };

    /// <summary>保存状态文案，默认「已保存」。</summary>
    public string SaveStatus
    {
        get => _saveStatus;
        private set
        {
            if (_saveStatus == value)
            {
                return;
            }

            _saveStatus = value;
            OnPropertyChanged();
        }
    }

    /// <summary>最近一次保存时间。</summary>
    public DateTime? LastSavedAt { get; private set; }

    /// <summary>当前日记字数（中文按字、英文按词）。</summary>
    public int WordCount
    {
        get => _wordCount;
        private set
        {
            if (_wordCount == value)
            {
                return;
            }

            _wordCount = value;
            OnPropertyChanged();
        }
    }

    /// <summary>富文本编辑器光标所在行（从 1 开始）。</summary>
    public int CaretLine
    {
        get => _caretLine;
        private set
        {
            if (_caretLine == value)
            {
                return;
            }

            _caretLine = value;
            OnPropertyChanged();
        }
    }

    /// <summary>富文本编辑器光标所在列（从 1 开始）。</summary>
    public int CaretColumn
    {
        get => _caretColumn;
        private set
        {
            if (_caretColumn == value)
            {
                return;
            }

            _caretColumn = value;
            OnPropertyChanged();
        }
    }

    /// <summary>属性变化通知。</summary>
    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>按当前筛选条件构建 ElTree 根节点。</summary>
    public IReadOnlyList<ElTreeNode> BuildTreeNodes()
    {
        var active = FilteredActiveNotes().ToList();
        var deleted = _notes.Where(n => n.IsDeleted).OrderByDescending(n => n.Date).ThenBy(n => n.Title).ToList();

        var root = new ElTreeNode
        {
            Label = $"我的日记 ({active.Count})",
            Value = "all",
            Data = "root",
            IsExpanded = true,
        };

        foreach (var yearGroup in active.GroupBy(n => n.Date.Year).OrderByDescending(g => g.Key))
        {
            var yearNode = new ElTreeNode
            {
                Label = $"{yearGroup.Key}年 ({yearGroup.Count()})",
                Value = $"year:{yearGroup.Key}",
                Data = "year",
                IsExpanded = true,
            };
            foreach (var monthGroup in yearGroup.GroupBy(n => n.Date.Month).OrderByDescending(g => g.Key))
            {
                var monthNode = new ElTreeNode
                {
                    Label = $"{monthGroup.Key}月 ({monthGroup.Count()})",
                    Value = $"month:{yearGroup.Key}-{monthGroup.Key:00}",
                    Data = "month",
                    IsExpanded = true,
                };
                foreach (var note in monthGroup.OrderByDescending(n => n.Date).ThenBy(n => n.Title))
                {
                    monthNode.Children.Add(new ElTreeNode
                    {
                        Label = $"{note.Date:dd日}  {note.Title}",
                        Value = $"note:{note.Id}",
                        Data = "note",
                    });
                }

                yearNode.Children.Add(monthNode);
            }

            root.Children.Add(yearNode);
        }

        var recycle = new ElTreeNode
        {
            Label = $"回收站 ({deleted.Count})",
            Value = "recycle",
            Data = "recycle",
        };
        foreach (var note in deleted)
        {
            recycle.Children.Add(new ElTreeNode
            {
                Label = $"{note.Date:MM-dd}  {note.Title}",
                Value = $"note:{note.Id}",
                Data = "deleted",
            });
        }

        return new[] { root, recycle };
    }

    /// <summary>指定日期是否有未删除的日记（用于日历圆点标记）。</summary>
    public bool HasActiveNoteOn(DateTime date) =>
        _notes.Any(n => !n.IsDeleted && n.Date.Date == date.Date);

    /// <summary>重新计算树与标签计数（标题变化等场景由界面调用）。</summary>
    public void RefreshTree() => RefreshDerived();

    /// <summary>按节点值选中对应日记。</summary>
    public void SelectNodeValue(string? value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return;
        }

        if (value.StartsWith("note:", StringComparison.Ordinal))
        {
            SelectNoteById(value["note:".Length..]);
        }
    }

    /// <summary>按 Id 选中日记（含回收站）；不存在时忽略。</summary>
    public bool SelectNoteById(string id)
    {
        var note = _notes.FirstOrDefault(n => n.Id == id);
        if (note is null)
        {
            return false;
        }

        SelectedNote = note;
        return true;
    }

    /// <summary>新建一篇日记并选中。</summary>
    public DiaryNote CreateNote(DateTime date, DiaryFormat format)
    {
        var now = _now();
        var title = format == DiaryFormat.RichText
            ? $"{date:yyyy年M月d日}"
            : "未命名笔记";
        var note = new DiaryNote
        {
            Title = title,
            Date = date.Date,
            CreatedAt = now,
            UpdatedAt = now,
            Format = format,
            PlainText = string.Empty,
        };
        _notes.Insert(0, note);
        RefreshDerived();
        SelectedNote = note;
        SaveNow();
        return note;
    }

    /// <summary>打开今天的日记；若今天还没有则新建一篇富文本日记。</summary>
    public DiaryNote EnsureTodayNote()
    {
        var today = _now().Date;
        var existing = _notes
            .Where(n => !n.IsDeleted && n.Date.Date == today)
            .OrderByDescending(n => n.Format == DiaryFormat.RichText)
            .ThenByDescending(n => n.UpdatedAt)
            .FirstOrDefault();
        return existing ?? CreateNote(today, DiaryFormat.RichText);
    }

    /// <summary>在当前选中日期新建一篇日记。</summary>
    public DiaryNote CreateNoteOnSelectedDate(DiaryFormat format) => CreateNote(SelectedDate, format);

    /// <summary>把当前选中的未删除日记移入回收站。</summary>
    public bool DeleteSelected()
    {
        if (_selectedNote is null || _selectedNote.IsDeleted)
        {
            return false;
        }

        var note = _selectedNote;
        note.IsDeleted = true;
        note.UpdatedAt = _now();
        RefreshDerived();
        SaveNow();
        var fallback = FilteredActiveNotes()
            .OrderBy(n => Math.Abs((n.Date - note.Date).TotalDays))
            .FirstOrDefault();
        SelectedNote = fallback;
        return true;
    }

    /// <summary>还原回收站中当前选中的日记。</summary>
    public bool RestoreSelected()
    {
        if (_selectedNote is null || !_selectedNote.IsDeleted)
        {
            return false;
        }

        var note = _selectedNote;
        note.IsDeleted = false;
        note.UpdatedAt = _now();
        RefreshDerived();
        SaveNow();
        RaiseSelectionStateChanged();
        return true;
    }

    /// <summary>彻底删除回收站中当前选中的日记。</summary>
    public bool PurgeSelected()
    {
        if (_selectedNote is null || !_selectedNote.IsDeleted)
        {
            return false;
        }

        var removed = _selectedNote;
        _notes.Remove(removed);
        RefreshDerived();
        SaveNow();
        var fallback = _notes.Where(n => n.IsDeleted).OrderByDescending(n => n.Date).FirstOrDefault();
        SelectedNote = fallback;
        return true;
    }

    /// <summary>给当前选中的日记添加标签；空标签和重复标签忽略。</summary>
    public bool AddTagToSelected(string? tag)
    {
        if (_selectedNote is null || string.IsNullOrWhiteSpace(tag))
        {
            return false;
        }

        var trimmed = tag.Trim();
        if (_selectedNote.Tags.Contains(trimmed, StringComparer.Ordinal))
        {
            return false;
        }

        _selectedNote.Tags.Add(trimmed);
        _selectedNote.UpdatedAt = _now();
        RefreshDerived();
        MarkDirty();
        return true;
    }

    /// <summary>移除当前选中日记的指定标签。</summary>
    public bool RemoveTagFromSelected(string? tag)
    {
        if (_selectedNote is null || string.IsNullOrWhiteSpace(tag))
        {
            return false;
        }

        if (!_selectedNote.Tags.Remove(tag))
        {
            return false;
        }

        _selectedNote.UpdatedAt = _now();
        RefreshDerived();
        MarkDirty();
        return true;
    }

    /// <summary>更新当前选中日记的纯文本与字数。</summary>
    /// <param name="text">最新纯文本。</param>
    /// <param name="markDirty">是否标记为未保存；加载编辑器内容时传 false。</param>
    public void UpdatePlainText(string? text, bool markDirty = true)
    {
        if (_selectedNote is null)
        {
            return;
        }

        var value = text ?? string.Empty;
        if (_selectedNote.PlainText == value)
        {
            return;
        }

        _selectedNote.PlainText = value;
        WordCount = CountWords(value);
        if (markDirty)
        {
            MarkDirty();
        }
    }

    /// <summary>更新光标行列。</summary>
    public void UpdateCaret(int line, int column)
    {
        CaretLine = Math.Max(1, line);
        CaretColumn = Math.Max(1, column);
    }

    /// <summary>标记为有未保存修改。</summary>
    public void MarkDirty()
    {
        SaveStatus = "未保存";
    }

    /// <summary>立即把当前日记本写入本地文件。</summary>
    public void SaveNow()
    {
        _notebook.Notes = _notes;
        _store.Save(_notebook);
        LastSavedAt = _now();
        SaveStatus = "已保存";
    }

    /// <summary>统计字数：中文按字、连续英文/数字按词。</summary>
    public static int CountWords(string? text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return 0;
        }

        var count = 0;
        var inWord = false;
        foreach (var ch in text)
        {
            if (char.IsWhiteSpace(ch))
            {
                inWord = false;
                continue;
            }

            if (IsCjk(ch))
            {
                if (inWord)
                {
                    count++;
                    inWord = false;
                }

                count++;
                continue;
            }

            if (char.IsLetterOrDigit(ch) || ch == '_')
            {
                if (!inWord)
                {
                    inWord = true;
                    count++;
                }

                continue;
            }

            inWord = false;
        }

        return count;
    }

    private DiaryNote? PickInitialNote()
    {
        return _notes
            .Where(n => !n.IsDeleted && n.Date.Date == _selectedDate)
            .OrderByDescending(n => n.UpdatedAt)
            .FirstOrDefault()
            ?? _notes
                .Where(n => !n.IsDeleted)
                .OrderByDescending(n => n.Date)
                .ThenByDescending(n => n.UpdatedAt)
                .FirstOrDefault();
    }

    private IEnumerable<DiaryNote> FilteredActiveNotes()
    {
        var keyword = _searchText.Trim();
        var tag = _selectedTagFilter?.Tag;
        return _notes.Where(n =>
            !n.IsDeleted
            && (tag is null || n.Tags.Contains(tag, StringComparer.Ordinal))
            && MatchesSearch(n, keyword));
    }

    private static bool MatchesSearch(DiaryNote note, string keyword)
    {
        if (keyword.Length == 0)
        {
            return true;
        }

        return note.Title.Contains(keyword, StringComparison.OrdinalIgnoreCase)
            || note.PlainText.Contains(keyword, StringComparison.OrdinalIgnoreCase)
            || note.Tags.Any(t => t.Contains(keyword, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>通知当前日记的展示格式已变化（刷新编辑器可见性、格式文案与树节点）。</summary>
    internal void NotifySelectedNoteFormatChanged()
    {
        RaiseSelectionStateChanged();
        BumpTreeRevision();
    }

    private void RaiseSelectionStateChanged()
    {
        OnPropertyChanged(nameof(HasSelectedNote));
        OnPropertyChanged(nameof(IsRichNote));
        OnPropertyChanged(nameof(IsMarkdownNote));
        OnPropertyChanged(nameof(SelectedFormatText));
        OnPropertyChanged(nameof(IsDeletedSelected));
        OnPropertyChanged(nameof(CanDeleteSelected));
    }

    private void RefreshDerived()
    {
        RebuildTagFilters(selectAll: false);
        BumpTreeRevision();
    }

    private void BumpTreeRevision()
    {
        TreeRevision++;
        OnPropertyChanged(nameof(TreeRevision));
    }

    private void RebuildTagFilters(bool selectAll)
    {
        _refreshingTags = true;
        try
        {
            var previousTag = selectAll ? null : _selectedTagFilter?.Tag;
            var active = _notes.Where(n => !n.IsDeleted).ToList();
            var searched = active.Where(n => MatchesSearch(n, _searchText.Trim())).ToList();
            var tags = new List<string>(DefaultTags);
            foreach (var tag in active.SelectMany(n => n.Tags))
            {
                if (!tags.Contains(tag, StringComparer.Ordinal))
                {
                    tags.Add(tag);
                }
            }

            TagFilters.Clear();
            TagFilters.Add(new TagFilterItem { Name = AllTagName, Tag = null, Count = searched.Count });
            foreach (var tag in tags)
            {
                TagFilters.Add(new TagFilterItem
                {
                    Name = tag,
                    Tag = tag,
                    Count = searched.Count(n => n.Tags.Contains(tag, StringComparer.Ordinal)),
                });
            }

            var match = previousTag is null
                ? null
                : TagFilters.FirstOrDefault(t => t.Tag == previousTag);
            _selectedTagFilter = match ?? TagFilters[0];
            OnPropertyChanged(nameof(SelectedTagFilter));
        }
        finally
        {
            _refreshingTags = false;
        }
    }

    private void SetBackingDate(DateTime date)
    {
        if (_selectedDate == date)
        {
            return;
        }

        _selectedDate = date;
        OnPropertyChanged(nameof(SelectedDate));
        OnPropertyChanged(nameof(SelectedDateText));
    }

    private static bool IsCjk(char ch) =>
        (ch >= 0x4E00 && ch <= 0x9FFF)
        || (ch >= 0x3400 && ch <= 0x4DBF)
        || (ch >= 0xF900 && ch <= 0xFAFF);

    private void OnPropertyChanged([CallerMemberName] string? propertyName = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
}
