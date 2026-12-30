using System.ComponentModel;
using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Threading;
using ElPlus.DiaryDemo.Models;
using ElPlus.DiaryDemo.Services;
using ElPlus.DiaryDemo.ViewModels;
using ElPlus.Icons;
using Microsoft.Win32;

namespace ElPlus.DiaryDemo;

/// <summary>日记本主窗口：把 ElPlus 组件装配成 eDiary 风格的本地日记界面。</summary>
public partial class MainWindow : ElWindow
{
    private readonly DiaryStore _store;
    private readonly MainViewModel _vm;
    private readonly DispatcherTimer _saveTimer;
    private bool _loaded;
    private bool _loadingEditor;
    private bool _suppressTreeSelection;
    private bool _syncingTags;
    private bool _treeDirty;
    private string _loadedTitle = string.Empty;
    private string _loadedMarkdown = string.Empty;
    private bool _markdownSourceHooked;
    private bool _closed;

    /// <summary>使用默认本地数据文件创建主窗口。</summary>
    public MainWindow()
        : this(new DiaryStore())
    {
    }

    /// <summary>使用指定的存储服务创建主窗口（便于测试与截图模式）。</summary>
    /// <param name="store">本地存储服务。</param>
    /// <param name="seedWhenEmpty">数据为空时是否写入示例数据。</param>
    /// <param name="nowProvider">时间提供器。</param>
    public MainWindow(DiaryStore store, bool seedWhenEmpty = true, Func<DateTime>? nowProvider = null)
    {
        InitializeComponent();
        _store = store;
        _vm = new MainViewModel(store, seedWhenEmpty, nowProvider);
        DataContext = _vm;

        _saveTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(800) };
        _saveTimer.Tick += OnSaveTimerTick;

        _vm.PropertyChanged += OnViewModelPropertyChanged;
        _vm.BeforeNoteChanged += OnBeforeNoteChanged;
        RichEditor.TextChanged += OnRichTextChanged;
        RichEditor.SelectionChanged += OnRichSelectionChanged;
        HookMarkdownSourceChanged();

        LoadMenus();
        UpdateThemeButton();

        Loaded += OnLoaded;
        Closing += OnWindowClosing;
    }

    internal MainViewModel ViewModel => _vm;

    internal string DataFilePath => _store.FilePath;

    private void LoadMenus()
    {
        FileMenu.ItemsSource = new List<ElDropdownItem>
        {
            new() { Text = "新建富文本日记", Command = "new-rich", Icon = ElIcons.DocumentAdd },
            new() { Text = "新建 Markdown 笔记", Command = "new-markdown", Icon = ElIcons.EditPen },
            new() { Text = "保存", Command = "save", Divided = true, Icon = ElIcons.DocumentChecked },
            new() { Text = "导出当前日记为 Markdown", Command = "export-markdown", Icon = ElIcons.Download },
            new() { Text = "导出当前日记为 HTML", Command = "export-html", Icon = ElIcons.Download },
            new() { Text = "退出", Command = "exit", Divided = true, Icon = ElIcons.Close },
        };

        EditMenu.ItemsSource = new List<ElDropdownItem>
        {
            new() { Text = "转换当前日记格式（富文本 ⇄ Markdown）", Command = "convert-format", Icon = ElIcons.Switch },
            new() { Text = "插入远程图片（URL）", Command = "insert-remote-image", Icon = ElIcons.Picture, Divided = true },
            new() { Text = "删除当前日记（移入回收站）", Command = "delete", Divided = true, Icon = ElIcons.Delete },
            new() { Text = "还原回收站中的当前日记", Command = "restore", Icon = ElIcons.RefreshLeft },
            new() { Text = "彻底删除回收站中的当前日记", Command = "purge", Divided = true, Icon = ElIcons.DeleteFilled },
        };

        ViewMenu.ItemsSource = new List<ElDropdownItem>
        {
            new() { Text = "浅色主题", Command = "theme-light", Icon = ElIcons.Sunny },
            new() { Text = "深色主题", Command = "theme-dark", Icon = ElIcons.MoonNight },
            new() { Text = "切换主题", Command = "theme-toggle", Divided = true, Icon = ElIcons.Switch },
        };

        HelpMenu.ItemsSource = new List<ElDropdownItem>
        {
            new() { Text = "关于 ElPlus 日记", Command = "about", Icon = ElIcons.InfoFilled },
        };

        CreateMenu.ItemsSource = new List<ElDropdownItem>
        {
            new() { Text = "新建富文本日记", Command = "new-rich", Icon = ElIcons.DocumentAdd },
            new() { Text = "新建 Markdown 笔记", Command = "new-markdown", Icon = ElIcons.EditPen },
        };
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        if (_loaded)
        {
            return;
        }

        _loaded = true;
        UpdateCalendarMarkers();
        RebuildTree();
        LoadSelectedNoteIntoEditor();
    }

    private void OnWindowClosing(object? sender, CancelEventArgs e)
    {
        if (_closed)
        {
            return;
        }

        _closed = true;
        _saveTimer.Stop();
        if (_loaded)
        {
            CaptureCurrentNote();
            _vm.SaveNow();
        }

        _vm.PropertyChanged -= OnViewModelPropertyChanged;
        _vm.BeforeNoteChanged -= OnBeforeNoteChanged;
        RichEditor.TextChanged -= OnRichTextChanged;
        RichEditor.SelectionChanged -= OnRichSelectionChanged;
        UnhookMarkdownSourceChanged();
    }

    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (!_loaded)
        {
            return;
        }

        switch (e.PropertyName)
        {
            case nameof(MainViewModel.TreeRevision):
                RebuildTree();
                break;
            case nameof(MainViewModel.SelectedNote):
                LoadSelectedNoteIntoEditor();
                break;
            case nameof(MainViewModel.IsDeletedSelected):
                SyncTagInput();
                break;
        }
    }

    private void OnBeforeNoteChanged(object? sender, DiaryNote? oldNote)
    {
        if (_loadingEditor || oldNote is null || oldNote.IsDeleted)
        {
            return;
        }

        if (oldNote.Format == DiaryFormat.RichText)
        {
            var rtf = RichEditor.GetRtf();
            if (!string.IsNullOrEmpty(rtf) && rtf != oldNote.RichTextRtf)
            {
                oldNote.RichTextRtf = rtf;
                oldNote.UpdatedAt = _vm.CurrentTime;
                ScheduleSave();
            }

            oldNote.PlainText = RichEditor.Text;
        }
        else
        {
            oldNote.Markdown = MarkdownEditor.Source ?? string.Empty;
            oldNote.PlainText = oldNote.Markdown;
        }

        CaptureViewState(oldNote);
    }

    private void CaptureViewState(DiaryNote note)
    {
        if (_loadingEditor)
        {
            return;
        }

        if (note.Format == DiaryFormat.RichText)
        {
            if (RichEditor.Template?.FindName(ElRichText.PartEditor, RichEditor) is not RichTextBox rich)
            {
                return;
            }

            try
            {
                note.CaretOffset = Math.Max(0, rich.Document.ContentStart.GetOffsetToPosition(rich.CaretPosition));
            }
            catch (ArgumentException)
            {
                // 光标位置与文档不匹配时忽略
            }

            note.ScrollOffset = Math.Max(0d, rich.VerticalOffset);
        }
        else if (MarkdownEditor.Template?.FindName(ElMarkdown.PartSource, MarkdownEditor) is TextBox source)
        {
            note.CaretOffset = Math.Max(0, source.CaretIndex);
            note.ScrollOffset = Math.Max(0d, source.VerticalOffset);
        }
    }

    private void RestoreRichViewState(DiaryNote note, RichTextBox rich)
    {
        var endOffset = Math.Max(0, rich.Document.ContentStart.GetOffsetToPosition(rich.Document.ContentEnd));
        var offset = Math.Clamp(note.CaretOffset, 0, endOffset);
        rich.CaretPosition = rich.Document.ContentStart.GetPositionAtOffset(offset) ?? rich.Document.ContentStart;
        var scroll = Math.Max(0d, note.ScrollOffset);
        rich.ScrollToVerticalOffset(scroll);
        Dispatcher.BeginInvoke(DispatcherPriority.ContextIdle, new Action(() =>
        {
            if (!_closed && ReferenceEquals(_vm.SelectedNote, note) && note.Format == DiaryFormat.RichText)
            {
                rich.UpdateLayout();
                rich.ScrollToVerticalOffset(scroll);
            }
        }));
    }

    private void RestoreMarkdownViewState(DiaryNote note)
    {
        if (MarkdownEditor.Template?.FindName(ElMarkdown.PartSource, MarkdownEditor) is not TextBox source)
        {
            return;
        }

        var scroll = Math.Max(0d, note.ScrollOffset);
        var caret = Math.Max(0, note.CaretOffset);
        Dispatcher.BeginInvoke(DispatcherPriority.ContextIdle, new Action(() =>
        {
            if (_closed || !ReferenceEquals(_vm.SelectedNote, note) || note.Format != DiaryFormat.Markdown)
            {
                return;
            }

            if (MarkdownEditor.Template?.FindName(ElMarkdown.PartSource, MarkdownEditor) is TextBox current)
            {
                current.UpdateLayout();
                current.CaretIndex = Math.Clamp(caret, 0, current.Text.Length);
                current.ScrollToVerticalOffset(scroll);
            }
        }));
    }

    private void LoadSelectedNoteIntoEditor()
    {
        _loadingEditor = true;
        try
        {
            _vm.UpdateCaret(1, 1);
            var note = _vm.SelectedNote;
            RichEditor.AttachmentDirectory = note is null ? string.Empty : _store.GetAttachmentDirectory(note.Id);
            if (note is null)
            {
                RichEditor.Text = string.Empty;
                SyncTagInput();
                return;
            }

            if (note.Format == DiaryFormat.RichText)
            {
                if (string.IsNullOrEmpty(note.RichTextRtf))
                {
                    RichEditor.Text = string.Empty;
                }
                else
                {
                    RichEditor.SetRtf(note.RichTextRtf);
                }

                // 恢复该日记上次离开时的光标与滚动位置（新日记默认回到开头）
                if (RichEditor.Template?.FindName(ElRichText.PartEditor, RichEditor) is RichTextBox richBox)
                {
                    RestoreRichViewState(note, richBox);
                }

                _vm.UpdatePlainText(RichEditor.Text, markDirty: false);
                UpdateCaretFromEditor();
            }
            else
            {
                MarkdownEditor.GetBindingExpression(ElMarkdown.SourceProperty)?.UpdateTarget();
                _loadedMarkdown = MarkdownEditor.Source ?? string.Empty;
                _vm.UpdatePlainText(note.Markdown, markDirty: false);
                RestoreMarkdownViewState(note);
            }

            SyncTagInput();
            TitleInput.GetBindingExpression(ElInput.TextProperty)?.UpdateTarget();
            _loadedTitle = TitleInput.Text ?? string.Empty;
            SyncTreeSelection();
        }
        finally
        {
            _loadingEditor = false;
        }
    }

    private void RebuildTree()
    {
        if (!_loaded)
        {
            return;
        }

        _suppressTreeSelection = true;
        try
        {
            DiaryTree.Nodes.Clear();
            DiaryTree.AddRange(_vm.BuildTreeNodes());
        }
        finally
        {
            _suppressTreeSelection = false;
        }

        SyncTreeSelection();
        UpdateCalendarMarkers();
    }

    private void SyncTreeSelection()
    {
        if (!_loaded)
        {
            return;
        }

        _suppressTreeSelection = true;
        try
        {
            DiaryTree.SelectedValue = _vm.SelectedNote is null ? null : "note:" + _vm.SelectedNote.Id;
        }
        finally
        {
            _suppressTreeSelection = false;
        }
    }

    private void UpdateCalendarMarkers()
    {
        if (!_loaded)
        {
            return;
        }

        // 重新赋一个委托以触发 ElCalendar 重建日期单元格（ClassName 随数据变化）
        DiaryCalendar.CellClassName = date => _vm.HasActiveNoteOn(date) ? "HasNotes" : string.Empty;
    }

    private void SyncTagInput()
    {
        _syncingTags = true;
        try
        {
            TagInput.Tags.Clear();
            var note = _vm.SelectedNote;
            if (note is not null)
            {
                foreach (var tag in note.Tags)
                {
                    TagInput.Tags.Add(tag);
                }
            }

            TagInput.IsEnabled = note is { IsDeleted: false };
        }
        finally
        {
            _syncingTags = false;
        }
    }

    private void OnCalendarDateSelected(object? sender, EventArgs e)
    {
        var date = DiaryCalendar.Value.Date;
        if (_vm.SelectedDate != date)
        {
            _vm.SelectedDate = date;
        }
    }

    private void OnTreeSelectionChanged(object? sender, EventArgs e)
    {
        if (_suppressTreeSelection || !_loaded)
        {
            return;
        }

        if (DiaryTree.SelectedValue is string value)
        {
            _vm.SelectNodeValue(value);
        }
    }

    private void OnTagFilterSelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!_loaded || TagList.SelectedItem is not TagFilterItem item)
        {
            return;
        }

        if (!ReferenceEquals(_vm.SelectedTagFilter, item))
        {
            _vm.SelectedTagFilter = item;
        }
    }

    private void OnCreateMenuCommand(object? sender, ElDropdownCommandEventArgs e) => ExecuteCommand(e.Command);

    private void OnMenuCommand(object? sender, ElDropdownCommandEventArgs e) => ExecuteCommand(e.Command);

    private void ExecuteCommand(string? command)
    {
        switch (command)
        {
            case "new-rich":
                _vm.CreateNoteOnSelectedDate(DiaryFormat.RichText);
                break;
            case "new-markdown":
                _vm.CreateNoteOnSelectedDate(DiaryFormat.Markdown);
                break;
            case "save":
                SaveCurrent();
                break;
            case "export-markdown":
                ExportCurrentAsMarkdown();
                break;
            case "export-html":
                ExportCurrentAsHtml();
                break;
            case "convert-format":
                _ = ConvertCurrentFormatAsync();
                break;
            case "insert-remote-image":
                _ = InsertRemoteImageAsync();
                break;
            case "exit":
                Close();
                break;
            case "delete":
                _ = DeleteCurrentAsync();
                break;
            case "restore":
                _vm.RestoreSelected();
                break;
            case "purge":
                _ = PurgeCurrentAsync();
                break;
            case "theme-light":
                ApplyThemeMode(ElThemeMode.Light);
                break;
            case "theme-dark":
                ApplyThemeMode(ElThemeMode.Dark);
                break;
            case "theme-toggle":
                ApplyThemeMode(ElTheme.Toggle());
                break;
            case "about":
                _ = ElMessageBox.AlertAsync(
                    "ElPlus 日记（ElPlus.DiaryDemo）\n用 ElPlus WPF 组件搭建的本地日记工具，数据保存在本机 JSON 文件。",
                    "关于 ElPlus 日记");
                break;
        }
    }

    private void OnRailClick(object sender, RoutedEventArgs e)
    {
        if (sender is RadioButton { Tag: string tag } && tag != "diary")
        {
            ElMessage.Info("本地示例仅实现「日记」视图，其余入口为界面占位。", 1800);
        }
    }

    private void OnWriteTodayClick(object sender, RoutedEventArgs e)
    {
        _vm.EnsureTodayNote();
    }

    private void OnWriteSelectedDateClick(object sender, RoutedEventArgs e)
    {
        _vm.CreateNoteOnSelectedDate(DiaryFormat.RichText);
    }

    private void OnSaveClick(object sender, RoutedEventArgs e) => SaveCurrent();

    private async void OnDeleteClick(object sender, RoutedEventArgs e) => await DeleteCurrentAsync();

    private void OnRestoreClick(object sender, RoutedEventArgs e) => _vm.RestoreSelected();

    private async void OnPurgeClick(object sender, RoutedEventArgs e) => await PurgeCurrentAsync();

    private async Task DeleteCurrentAsync()
    {
        if (!_vm.CanDeleteSelected)
        {
            return;
        }

        var confirmed = await ElMessageBox.ConfirmAsync("确定把这篇日记移入回收站吗？", "删除日记");
        if (!confirmed)
        {
            return;
        }

        CaptureCurrentNote();
        if (_vm.DeleteSelected())
        {
            ElMessage.Success("已移入回收站");
        }
    }

    private async Task PurgeCurrentAsync()
    {
        if (!_vm.IsDeletedSelected)
        {
            return;
        }

        var confirmed = await ElMessageBox.ConfirmAsync("彻底删除后无法恢复，确定继续吗？", "彻底删除");
        var purgeId = _vm.SelectedNote?.Id;
        if (confirmed && _vm.PurgeSelected())
        {
            if (!string.IsNullOrEmpty(purgeId))
            {
                _store.DeleteAttachments(purgeId);
            }

            ElMessage.Success("已彻底删除");
        }
    }

    private void SaveCurrent()
    {
        CaptureCurrentNote();
        if (_treeDirty)
        {
            _treeDirty = false;
            _vm.RefreshTree();
        }

        _vm.SaveNow();
        ElMessage.Success("已保存");
    }

    private void ExportCurrentAsMarkdown()
    {
        var note = _vm.SelectedNote;
        if (note is null)
        {
            ElMessage.Warning("当前没有可导出的日记");
            return;
        }

        CaptureCurrentNote();
        var dialog = new SaveFileDialog
        {
            Filter = "Markdown 文件 (*.md)|*.md|文本文件 (*.txt)|*.txt",
            FileName = string.IsNullOrWhiteSpace(note.Title) ? "diary" : note.Title,
        };
        if (dialog.ShowDialog(this) != true)
        {
            return;
        }

        var content = note.Format == DiaryFormat.Markdown ? note.Markdown : note.PlainText;
        File.WriteAllText(dialog.FileName, content);
        ElMessage.Success("已导出 Markdown");
    }

    private async Task ConvertCurrentFormatAsync()
    {
        if (_vm.SelectedNote is null)
        {
            ElMessage.Warning("当前没有可转换的日记");
            return;
        }

        if (_vm.SelectedNote.IsDeleted)
        {
            ElMessage.Warning("回收站中的日记不能转换格式");
            return;
        }

        var confirmed = await ElMessageBox.ConfirmAsync(
            "转换后将使用目标格式重新保存，复杂格式可能简化，确定继续吗？",
            "转换日记格式");
        if (confirmed && ConvertSelectedNoteFormat())
        {
            ElMessage.Success("已转换日记格式");
        }
    }

    internal bool ConvertSelectedNoteFormat()
    {
        var note = _vm.SelectedNote;
        if (note is null || note.IsDeleted)
        {
            return false;
        }

        CaptureCurrentNote();
        if (note.Format == DiaryFormat.RichText)
        {
            if (RichEditor.Template?.FindName(ElRichText.PartEditor, RichEditor) is not RichTextBox rich)
            {
                return false;
            }

            var markdown = DiaryFormatConverter.ToMarkdown(rich.Document);
            note.Format = DiaryFormat.Markdown;
            note.Markdown = markdown;
            note.PlainText = markdown;
            note.RichTextRtf = string.Empty;
        }
        else
        {
            var markdown = note.Markdown ?? string.Empty;
            var document = DiaryFormatConverter.ToFlowDocument(markdown);
            note.Format = DiaryFormat.RichText;
            note.RichTextRtf = RichTextFactory.ToRtf(document);
            note.PlainText = new TextRange(document.ContentStart, document.ContentEnd).Text.TrimEnd();
            note.Markdown = string.Empty;
        }

        note.CaretOffset = 0;
        note.ScrollOffset = 0;
        _vm.NotifySelectedNoteFormatChanged();
        LoadSelectedNoteIntoEditor();
        _treeDirty = true;
        ScheduleSave();
        return true;
    }

    private async Task InsertRemoteImageAsync()
    {
        if (_vm.SelectedNote is not { IsDeleted: false, Format: DiaryFormat.RichText })
        {
            ElMessage.Warning("请先选中一篇富文本日记");
            return;
        }

        string? url;
        try
        {
            url = await ElMessageBox.PromptAsync("请输入图片地址（http / https）", "插入远程图片");
        }
        catch (InvalidOperationException)
        {
            ElMessage.Warning("无法显示输入框");
            return;
        }

        if (string.IsNullOrWhiteSpace(url))
        {
            return;
        }

        if (await InsertRemoteImageFromUrlAsync(url.Trim()))
        {
            ElMessage.Success("已插入远程图片");
        }
        else
        {
            ElMessage.Warning("图片下载失败或地址无效");
        }
    }

    internal async Task<bool> InsertRemoteImageFromUrlAsync(string url)
    {
        if (_vm.SelectedNote is not { IsDeleted: false, Format: DiaryFormat.RichText } || string.IsNullOrWhiteSpace(url))
        {
            return false;
        }

        var inserted = await RichEditor.InsertImageFromUrlAsync(url.Trim());
        if (inserted)
        {
            _vm.MarkDirty();
            ScheduleSave();
        }

        return inserted;
    }

    internal string BuildCurrentNoteHtml()
    {
        CaptureCurrentNote();
        var note = _vm.SelectedNote;
        if (note is null)
        {
            return string.Empty;
        }

        FlowDocument document;
        if (note.Format == DiaryFormat.RichText)
        {
            if (RichEditor.Template?.FindName(ElRichText.PartEditor, RichEditor) is not RichTextBox rich)
            {
                return string.Empty;
            }

            document = rich.Document;
        }
        else
        {
            document = DiaryFormatConverter.ToFlowDocument(MarkdownEditor.Source ?? note.Markdown);
        }

        var title = string.IsNullOrWhiteSpace(note.Title) ? "ElPlus 日记" : note.Title;
        return DiaryHtmlExporter.ToHtml(title, document);
    }

    private void ExportCurrentAsHtml()
    {
        var note = _vm.SelectedNote;
        if (note is null)
        {
            ElMessage.Warning("当前没有可导出的日记");
            return;
        }

        var html = BuildCurrentNoteHtml();
        if (string.IsNullOrEmpty(html))
        {
            ElMessage.Warning("当前没有可导出的日记");
            return;
        }

        var dialog = new SaveFileDialog
        {
            Filter = "HTML 文件 (*.html)|*.html|所有文件|*.*",
            FileName = string.IsNullOrWhiteSpace(note.Title) ? "diary" : note.Title,
        };
        if (dialog.ShowDialog(this) != true)
        {
            return;
        }

        File.WriteAllText(dialog.FileName, html, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
        ElMessage.Success("已导出 HTML");
    }

    private void OnTitleChanged(object? sender, EventArgs e)
    {
        if (!_loaded || _loadingEditor || _vm.SelectedNote is null)
        {
            return;
        }

        var title = TitleInput.Text ?? string.Empty;
        if (title == _loadedTitle)
        {
            return;
        }

        _loadedTitle = title;
        _vm.SelectedNote.Title = title;
        _vm.MarkDirty();
        _treeDirty = true;
        ScheduleSave();
    }

    private void OnTagAdded(object? sender, ElTagChangedEventArgs e)
    {
        if (_syncingTags)
        {
            return;
        }

        if (_vm.AddTagToSelected(e.Value))
        {
            _treeDirty = true;
            ScheduleSave();
        }
        else
        {
            SyncTagInput();
        }
    }

    private void OnTagRemoved(object? sender, ElTagChangedEventArgs e)
    {
        if (_syncingTags)
        {
            return;
        }

        if (_vm.RemoveTagFromSelected(e.Value))
        {
            _treeDirty = true;
            ScheduleSave();
        }
    }

    private void OnRichTextChanged(object? sender, EventArgs e)
    {
        if (_loadingEditor || !_vm.IsRichNote)
        {
            return;
        }

        _vm.UpdatePlainText(RichEditor.Text);
        UpdateCaretFromEditor();
        ScheduleSave();
    }

    private void OnRichSelectionChanged(object? sender, EventArgs e)
    {
        if (_loadingEditor)
        {
            return;
        }

        UpdateCaretFromEditor();
    }

    private void UpdateCaretFromEditor()
    {
        if (!_vm.IsRichNote)
        {
            return;
        }

        if (RichEditor.Template?.FindName(ElRichText.PartEditor, RichEditor) is not RichTextBox rich)
        {
            return;
        }

        var before = new TextRange(rich.Document.ContentStart, rich.CaretPosition).Text;
        var normalized = before.Replace("\r\n", "\n", StringComparison.Ordinal).Replace('\r', '\n');
        var lastBreak = normalized.LastIndexOf('\n');
        var line = 1;
        foreach (var ch in normalized)
        {
            if (ch == '\n')
            {
                line++;
            }
        }

        var column = lastBreak < 0 ? normalized.Length + 1 : normalized.Length - lastBreak;
        _vm.UpdateCaret(line, column);
    }

    private void OnMarkdownSourceChanged(object? sender, EventArgs e)
    {
        if (_loadingEditor || !_vm.IsMarkdownNote)
        {
            return;
        }

        var source = MarkdownEditor.Source ?? string.Empty;
        if (source == _loadedMarkdown)
        {
            return;
        }

        _loadedMarkdown = source;
        _vm.UpdatePlainText(source);
        ScheduleSave();
    }

    private void HookMarkdownSourceChanged()
    {
        if (_markdownSourceHooked)
        {
            return;
        }

        DependencyPropertyDescriptor
            .FromProperty(ElMarkdown.SourceProperty, typeof(ElMarkdown))
            ?.AddValueChanged(MarkdownEditor, OnMarkdownSourceChanged);
        _markdownSourceHooked = true;
    }

    private void UnhookMarkdownSourceChanged()
    {
        if (!_markdownSourceHooked)
        {
            return;
        }

        DependencyPropertyDescriptor
            .FromProperty(ElMarkdown.SourceProperty, typeof(ElMarkdown))
            ?.RemoveValueChanged(MarkdownEditor, OnMarkdownSourceChanged);
        _markdownSourceHooked = false;
    }

    private void CaptureCurrentNote()
    {
        if (_loadingEditor)
        {
            return;
        }

        var note = _vm.SelectedNote;
        if (note is null || note.IsDeleted)
        {
            return;
        }

        if (note.Format == DiaryFormat.RichText)
        {
            var rtf = RichEditor.GetRtf();
            if (!string.IsNullOrEmpty(rtf))
            {
                note.RichTextRtf = rtf;
            }

            note.PlainText = RichEditor.Text;
        }
        else
        {
            note.Markdown = MarkdownEditor.Source ?? string.Empty;
            note.PlainText = note.Markdown;
        }

        CaptureViewState(note);
        note.UpdatedAt = _vm.CurrentTime;
    }

    internal void FlushPendingSaveForTest()
    {
        _saveTimer.Stop();
        CaptureCurrentNote();
        var treeDirty = _treeDirty;
        _treeDirty = false;
        _vm.SaveNow();
        if (treeDirty)
        {
            _vm.RefreshTree();
        }
    }

    private void ScheduleSave()
    {
        if (_closed)
        {
            return;
        }

        _saveTimer.Stop();
        _saveTimer.Start();
    }

    private void OnSaveTimerTick(object? sender, EventArgs e)
    {
        _saveTimer.Stop();
        CaptureCurrentNote();
        if (_treeDirty)
        {
            _treeDirty = false;
            _vm.RefreshTree();
        }

        _vm.SaveNow();
    }

    private void OnToggleThemeClick(object sender, RoutedEventArgs e) => ApplyThemeMode(ElTheme.Toggle());

    private void ApplyThemeMode(ElThemeMode mode)
    {
        ElTheme.SetMode(mode);
        UpdateThemeButton();
    }

    private void UpdateThemeButton()
    {
        if (ThemeButton is null)
        {
            return;
        }

        ThemeButton.Icon = ElTheme.Mode == ElThemeMode.Dark ? ElIcons.Sunny : ElIcons.MoonNight;
    }

    internal void SelectNoteForScreenshot(string id)
    {
        _vm.SelectNoteById(id);
    }

    internal void SetMarkdownModeForScreenshot(ElMarkdownMode mode)
    {
        MarkdownEditor.Mode = mode;
    }

    internal void SetSearchForScreenshot(string keyword)
    {
        _vm.SearchText = keyword;
    }
}
