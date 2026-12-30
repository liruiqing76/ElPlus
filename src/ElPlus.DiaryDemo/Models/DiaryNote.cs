using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace ElPlus.DiaryDemo.Models;

/// <summary>日记正文格式。</summary>
public enum DiaryFormat
{
    /// <summary>富文本（RTF 存储，由 ElRichText 编辑）。</summary>
    RichText,

    /// <summary>Markdown（源码存储，由 ElMarkdown 编辑与渲染）。</summary>
    Markdown,
}

/// <summary>一篇日记 / 笔记。</summary>
public sealed class DiaryNote : INotifyPropertyChanged
{
    private string _title = string.Empty;
    private List<string> _tags = new();
    private bool _isDeleted;
    private DiaryFormat _format = DiaryFormat.RichText;
    private string _richTextRtf = string.Empty;
    private string _markdown = string.Empty;
    private string _plainText = string.Empty;
    private int _caretOffset;
    private double _scrollOffset;

    /// <summary>唯一标识。</summary>
    public string Id { get; set; } = Guid.NewGuid().ToString("N");

    /// <summary>标题。</summary>
    public string Title
    {
        get => _title;
        set => SetField(ref _title, value ?? string.Empty);
    }

    /// <summary>日记所属日期（仅日期部分有意义）。</summary>
    public DateTime Date { get; set; } = DateTime.Today;

    /// <summary>创建时间。</summary>
    public DateTime CreatedAt { get; set; } = DateTime.Now;

    /// <summary>最后更新时间。</summary>
    public DateTime UpdatedAt { get; set; } = DateTime.Now;

    /// <summary>标签集合。</summary>
    public List<string> Tags
    {
        get => _tags;
        set => SetField(ref _tags, value ?? new List<string>());
    }

    /// <summary>是否在回收站中。</summary>
    public bool IsDeleted
    {
        get => _isDeleted;
        set => SetField(ref _isDeleted, value);
    }

    /// <summary>正文格式。</summary>
    public DiaryFormat Format
    {
        get => _format;
        set => SetField(ref _format, value);
    }

    /// <summary>富文本 RTF 内容（<see cref="DiaryFormat.RichText"/> 使用）。</summary>
    public string RichTextRtf
    {
        get => _richTextRtf;
        set => SetField(ref _richTextRtf, value ?? string.Empty);
    }

    /// <summary>Markdown 源码（<see cref="DiaryFormat.Markdown"/> 使用）。</summary>
    public string Markdown
    {
        get => _markdown;
        set => SetField(ref _markdown, value ?? string.Empty);
    }

    /// <summary>纯文本缓存（用于搜索、字数统计与 Markdown 数据）。</summary>
    public string PlainText
    {
        get => _plainText;
        set => SetField(ref _plainText, value ?? string.Empty);
    }

    /// <summary>上次离开该日记时的光标偏移（富文本为 FlowDocument 字符偏移，Markdown 为源码字符索引）。</summary>
    public int CaretOffset
    {
        get => _caretOffset;
        set => SetField(ref _caretOffset, Math.Max(0, value));
    }

    /// <summary>上次离开该日记时的纵向滚动偏移（DIP，非负）。</summary>
    public double ScrollOffset
    {
        get => _scrollOffset;
        set
        {
            var normalized = double.IsNaN(value) || double.IsInfinity(value) ? 0d : Math.Max(0d, value);
            SetField(ref _scrollOffset, normalized);
        }
    }

    /// <summary>属性变化通知。</summary>
    public event PropertyChangedEventHandler? PropertyChanged;

    private void SetField<T>(ref T field, T value, [CallerMemberName] string? propertyName = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value))
        {
            return;
        }

        field = value;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}

/// <summary>本地日记本文件结构。</summary>
public sealed class DiaryNotebook
{
    /// <summary>文件格式版本。</summary>
    public int Version { get; set; } = 1;

    /// <summary>全部日记（含回收站）。</summary>
    public List<DiaryNote> Notes { get; set; } = new();
}

/// <summary>标签筛选条目。</summary>
public sealed class TagFilterItem
{
    /// <summary>显示名称。</summary>
    public string Name { get; init; } = string.Empty;

    /// <summary>筛选的标签值；null 表示「全部日记」。</summary>
    public string? Tag { get; init; }

    /// <summary>命中的未删除日记数量。</summary>
    public int Count { get; init; }

    /// <summary>是否为「全部日记」项。</summary>
    public bool IsAll => Tag is null;
}
