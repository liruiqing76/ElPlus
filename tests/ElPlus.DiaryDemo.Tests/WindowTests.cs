using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using ElPlus.DiaryDemo.Models;
using ElPlus.DiaryDemo.Services;
using ElPlus.DiaryDemo.ViewModels;

namespace ElPlus.DiaryDemo.Tests;

/// <summary>MainWindow 装配测试：真实加载窗口、切换日记 / 主题 / 回收站并检查组件交互。</summary>
public class WindowTests
{
    private static readonly DateTime FixedNow = new(2026, 12, 30, 21, 0, 0);

    private sealed class Scope : IDisposable
    {
        private readonly string _directory;

        private Scope(MainWindow window, string directory)
        {
            Window = window;
            _directory = directory;
        }

        public MainWindow Window { get; }

        public MainViewModel Vm => Window.ViewModel;

        public static Scope Create()
        {
            Wpf.ResetTheme();
            var directory = Path.Combine(Path.GetTempPath(), "ElPlusDiaryWindowTests", Guid.NewGuid().ToString("N"));
            var store = new DiaryStore(Path.Combine(directory, "diary.json"));
            var window = new MainWindow(store, seedWhenEmpty: true, nowProvider: () => FixedNow)
            {
                WindowStyle = WindowStyle.None,
                ResizeMode = ResizeMode.NoResize,
                ShowInTaskbar = false,
                ShowActivated = false,
                WindowStartupLocation = WindowStartupLocation.Manual,
                Left = -4000,
                Top = -4000,
            };
            window.Show();
            Wpf.DoEvents();
            Wpf.DoEvents();
            return new Scope(window, directory);
        }

        public void Dispose()
        {
            Window.Close();
            Wpf.DoEvents();
            ElTheme.SetMode(ElThemeMode.Light);
            Wpf.DoEvents();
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
    }

    [Fact]
    public void Window_ShouldLoad_AndPopulateTreeCalendarEditorAndTags()
    {
        Wpf.Run(() =>
        {
            using var scope = Scope.Create();
            var window = scope.Window;
            var vm = scope.Vm;

            Assert.Equal("welcome", vm.SelectedNote?.Id);
            Assert.Equal(2, window.DiaryTree.Nodes.Count);
            Assert.Equal("我的日记 (6)", window.DiaryTree.Nodes[0].Label);
            Assert.Equal("回收站 (1)", window.DiaryTree.Nodes[1].Label);
            Assert.Equal("2026年 (5)", window.DiaryTree.Nodes[0].Children[0].Label);

            var cell30 = window.DiaryCalendar.Cells.Single(c => c.Date == new DateTime(2026, 12, 30));
            var cell29 = window.DiaryCalendar.Cells.Single(c => c.Date == new DateTime(2026, 12, 29));
            var cell28 = window.DiaryCalendar.Cells.Single(c => c.Date == new DateTime(2026, 12, 28));
            Assert.Equal("HasNotes", cell30.ClassName);
            Assert.Equal("HasNotes", cell28.ClassName);
            Assert.Equal(string.Empty, cell29.ClassName);

            Assert.Equal(Visibility.Visible, window.RichEditor.Visibility);
            Assert.Equal(Visibility.Collapsed, window.MarkdownEditor.Visibility);
            Assert.Equal(Visibility.Collapsed, window.EmptyPanel.Visibility);
            Assert.Equal(Visibility.Collapsed, window.RestoreButton.Visibility);
            Assert.Equal(Visibility.Visible, window.DeleteButton.Visibility);
            Assert.Contains("欢迎使用 ElPlus 日记", window.RichEditor.Text);
            Assert.False(string.IsNullOrWhiteSpace(window.RichEditor.GetRtf()));

            var placeholder = Assert.IsType<TextBlock>(window.RichEditor.Template!.FindName("PART_Placeholder", window.RichEditor));
            Assert.Equal(Visibility.Collapsed, placeholder.Visibility);

            Assert.Equal("欢迎使用 ElPlus 日记", window.TitleInput.Text);
            Assert.Contains("生活杂记", window.TagInput.Tags);
            Assert.Equal(4, window.TagList.Items.Count);
            Assert.True(vm.WordCount > 0);
            Assert.Equal(1, vm.CaretLine);
            Assert.Equal(1, vm.CaretColumn);
            Assert.Equal(new DateTime(2026, 12, 30), window.DiaryCalendar.Value.Date);
        });
    }

    [Fact]
    public void SwitchingNotesAndTreeSelection_ShouldSwapEditors_AndKeepContent()
    {
        Wpf.Run(() =>
        {
            using var scope = Scope.Create();
            var window = scope.Window;
            var vm = scope.Vm;

            vm.SelectNoteById("markdown-sample");
            Wpf.DoEvents();
            Assert.Equal(Visibility.Collapsed, window.RichEditor.Visibility);
            Assert.Equal(Visibility.Visible, window.MarkdownEditor.Visibility);
            Assert.Contains("# Markdown 笔记示例", window.MarkdownEditor.Source);
            Assert.Equal(ElMarkdownMode.Split, window.MarkdownEditor.Mode);
            Assert.Contains("工作笔记", window.TagInput.Tags);
            Assert.Equal("Markdown 笔记示例", window.TitleInput.Text);
            Assert.Equal("note:markdown-sample", window.DiaryTree.SelectedValue?.ToString());

            vm.SelectNoteById("welcome");
            Wpf.DoEvents();
            Assert.Equal(Visibility.Visible, window.RichEditor.Visibility);
            Assert.Contains("欢迎使用 ElPlus 日记", window.RichEditor.Text);
            Assert.False(string.IsNullOrWhiteSpace(window.RichEditor.GetRtf()));

            // 通过 ElTree 选中节点驱动视图模型切换
            window.DiaryTree.SelectedValue = "note:weekly-meeting";
            Wpf.DoEvents();
            Assert.Equal("weekly-meeting", vm.SelectedNote?.Id);
            Assert.Contains("项目周会纪要", window.RichEditor.Text);
            Assert.Equal(new DateTime(2026, 12, 28), window.DiaryCalendar.Value.Date);
        });
    }

    [Fact]
    public void EditingRichText_ShouldUpdateWordCount_AndPersistOnFlush()
    {
        Wpf.Run(() =>
        {
            using var scope = Scope.Create();
            var window = scope.Window;
            var vm = scope.Vm;
            var rich = Assert.IsType<RichTextBox>(window.RichEditor.Template!.FindName(ElRichText.PartEditor, window.RichEditor));
            rich.CaretPosition = rich.Document.ContentEnd;
            rich.Selection.Select(rich.Document.ContentStart, rich.Document.ContentEnd);
            rich.Selection.Text = "今天的测试内容 ElPlus";
            Wpf.DoEvents();

            Assert.Contains("今天的测试内容", window.RichEditor.Text);
            Assert.Contains("今天的测试内容", vm.SelectedNote!.PlainText);
            Assert.Equal(MainViewModel.CountWords(window.RichEditor.Text), vm.WordCount);
            Assert.Equal("未保存", vm.SaveStatus);

            window.FlushPendingSaveForTest();
            Wpf.DoEvents();
            Assert.Equal("已保存", vm.SaveStatus);

            // 重新从磁盘读取确认持久化
            var saved = new DiaryStore(window.DataFilePath).Load().Notes.Single(n => n.Id == "welcome");
            Assert.Contains("今天的测试内容", saved.PlainText);
            Assert.False(string.IsNullOrWhiteSpace(saved.RichTextRtf));
            Assert.Equal(FixedNow, saved.UpdatedAt);
        });
    }

    [Fact]
    public void ThemeSwitch_ShouldRecolorRichText_AndKeepPlaceholderHidden()
    {
        Wpf.Run(() =>
        {
            using var scope = Scope.Create();
            var window = scope.Window;
            var rich = Assert.IsType<RichTextBox>(window.RichEditor.Template!.FindName(ElRichText.PartEditor, window.RichEditor));
            var lightColor = Assert.IsType<SolidColorBrush>(rich.Foreground).Color;

            window.ThemeButton.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
            Wpf.DoEvents();
            Assert.Equal(ElThemeMode.Dark, ElTheme.Mode);
            var darkColor = Assert.IsType<SolidColorBrush>(rich.Foreground).Color;
            Assert.NotEqual(lightColor, darkColor);

            var run = EnumerateRuns(rich.Document).First(r => r.Text.Contains("欢迎使用"));
            var range = new TextRange(run.ContentStart, run.ContentEnd);
            var runColor = Assert.IsType<SolidColorBrush>(range.GetPropertyValue(TextElement.ForegroundProperty)).Color;
            Assert.Equal(darkColor, runColor);

            var placeholder = Assert.IsType<TextBlock>(window.RichEditor.Template!.FindName("PART_Placeholder", window.RichEditor));
            Assert.Equal(Visibility.Collapsed, placeholder.Visibility);

            window.ThemeButton.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
            Wpf.DoEvents();
            Assert.Equal(ElThemeMode.Light, ElTheme.Mode);
            Assert.Equal(lightColor, Assert.IsType<SolidColorBrush>(rich.Foreground).Color);
        });
    }

    [Fact]
    public void RecycleNote_ShouldBeReadOnly_AndRestoreFromHeaderAction()
    {
        Wpf.Run(() =>
        {
            using var scope = Scope.Create();
            var window = scope.Window;
            var vm = scope.Vm;

            vm.SelectNoteById("trash-note");
            Wpf.DoEvents();
            Assert.Equal(Visibility.Visible, window.RestoreButton.Visibility);
            Assert.Equal(Visibility.Collapsed, window.DeleteButton.Visibility);
            Assert.True(window.RichEditor.IsReadOnly);
            Assert.False(window.TagInput.IsEnabled);
            Assert.Contains("心情随笔", window.TagInput.Tags);
            Assert.Contains("这是一篇放在回收站里的草稿", window.RichEditor.Text);

            window.RestoreButton.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
            Wpf.DoEvents();
            Assert.False(vm.IsDeletedSelected);
            Assert.False(window.RichEditor.IsReadOnly);
            Assert.Equal(Visibility.Collapsed, window.RestoreButton.Visibility);
            Assert.Equal(Visibility.Visible, window.DeleteButton.Visibility);
            Assert.True(window.TagInput.IsEnabled);
            Assert.Equal("我的日记 (7)", window.DiaryTree.Nodes[0].Label);
            Assert.Equal("回收站 (0)", window.DiaryTree.Nodes[1].Label);
        });
    }

    [Fact]
    public void EmptyDate_ShouldShowEmptyState_AndCreateNoteForSelectedDate()
    {
        Wpf.Run(() =>
        {
            using var scope = Scope.Create();
            var window = scope.Window;
            var vm = scope.Vm;

            vm.SelectedDate = new DateTime(2026, 12, 25);
            Wpf.DoEvents();
            Assert.Equal("weekend-walk", vm.SelectedNote?.Id);
            Assert.Equal(new DateTime(2026, 12, 25), window.DiaryCalendar.Value.Date);
            Assert.Contains("周末散步", window.RichEditor.Text);

            vm.SelectedDate = new DateTime(2026, 12, 20);
            Wpf.DoEvents();
            Assert.Null(vm.SelectedNote);
            Assert.Equal(Visibility.Visible, window.EmptyPanel.Visibility);
            Assert.Equal(Visibility.Collapsed, window.RichEditor.Visibility);
            Assert.Equal(Visibility.Collapsed, window.DeleteButton.Visibility);

            window.EmptyWriteButton.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
            Wpf.DoEvents();
            Assert.NotNull(vm.SelectedNote);
            Assert.Equal(new DateTime(2026, 12, 20), vm.SelectedNote!.Date);
            Assert.Equal(Visibility.Visible, window.RichEditor.Visibility);
            Assert.Equal(Visibility.Collapsed, window.EmptyPanel.Visibility);
            Assert.Equal("我的日记 (7)", window.DiaryTree.Nodes[0].Label);
        });
    }

    [Fact]
    public void MarkdownEditing_ShouldUpdateNoteBindings_AndPersistOnFlush()
    {
        Wpf.Run(() =>
        {
            using var scope = Scope.Create();
            var window = scope.Window;
            var vm = scope.Vm;

            vm.SelectNoteById("markdown-sample");
            Wpf.DoEvents();
            var sourceBox = Assert.IsType<TextBox>(window.MarkdownEditor.Template!.FindName(ElMarkdown.PartSource, window.MarkdownEditor));
            const string updated = "# 新的标题\n\n- [ ] 测试任务\n\n更新后的 Markdown 正文。";
            sourceBox.Text = updated;
            Wpf.DoEvents();

            Assert.Equal(updated, window.MarkdownEditor.Source);
            Assert.Equal(updated, vm.SelectedNote!.Markdown);
            Assert.Equal(updated, vm.SelectedNote.PlainText);
            Assert.Equal("未保存", vm.SaveStatus);

            window.FlushPendingSaveForTest();
            Wpf.DoEvents();
            var saved = new DiaryStore(window.DataFilePath).Load().Notes.Single(n => n.Id == "markdown-sample");
            Assert.Equal(updated, saved.Markdown);
            Assert.Equal(FixedNow, saved.UpdatedAt);
        });
    }

    [Fact]
    public void TagInput_ShouldAddTagOnEnter_AndIgnoreDuplicate()
    {
        Wpf.Run(() =>
        {
            using var scope = Scope.Create();
            var window = scope.Window;
            var vm = scope.Vm;
            var inputBox = Assert.IsType<TextBox>(window.TagInput.Template!.FindName(ElInputTag.PartInput, window.TagInput));

            window.TagInput.Text = "新标签";
            var source = PresentationSource.FromVisual(inputBox);
            Assert.NotNull(source);
            inputBox.RaiseEvent(new KeyEventArgs(Keyboard.PrimaryDevice, source!, Environment.TickCount, Key.Enter)
            {
                RoutedEvent = Keyboard.KeyDownEvent,
            });
            Wpf.DoEvents();

            Assert.Contains("新标签", vm.SelectedNote!.Tags);
            Assert.Contains("新标签", window.TagInput.Tags);
            Assert.Contains(vm.TagFilters, t => t.Tag == "新标签" && t.Count == 1);
            Assert.Equal("未保存", vm.SaveStatus);

            // 重复添加：ElInputTag 只保留一个，标签集合不出现重复项
            window.TagInput.Text = "新标签";
            inputBox.RaiseEvent(new KeyEventArgs(Keyboard.PrimaryDevice, source!, Environment.TickCount, Key.Enter)
            {
                RoutedEvent = Keyboard.KeyDownEvent,
            });
            Wpf.DoEvents();
            Assert.Single(vm.SelectedNote.Tags, t => t == "新标签");
            Assert.Single(window.TagInput.Tags, t => t == "新标签");
        });
    }

    [Fact]
    public void SearchAndTagList_ShouldFilterTreeThroughBindings()
    {
        Wpf.Run(() =>
        {
            using var scope = Scope.Create();
            var window = scope.Window;
            var vm = scope.Vm;

            window.SearchBox.Text = "周会";
            Wpf.DoEvents();
            Assert.Equal("周会", vm.SearchText);
            Assert.Equal("我的日记 (1)", window.DiaryTree.Nodes[0].Label);

            window.SearchBox.Text = string.Empty;
            Wpf.DoEvents();
            Assert.Equal("我的日记 (6)", window.DiaryTree.Nodes[0].Label);

            var work = vm.TagFilters.Single(t => t.Tag == "工作笔记");
            window.TagList.SelectedItem = work;
            Wpf.DoEvents();
            Assert.Equal("工作笔记", vm.SelectedTagFilter?.Tag);
            Assert.Equal("我的日记 (3)", window.DiaryTree.Nodes[0].Label);
        });
    }

    private static string CreatePng()
    {
        var pixels = new byte[16 * 16 * 4];
        for (var i = 0; i < pixels.Length; i += 4)
        {
            pixels[i] = 0x40;
            pixels[i + 1] = 0x80;
            pixels[i + 2] = 0xC0;
            pixels[i + 3] = 0xFF;
        }

        var source = BitmapSource.Create(16, 16, 96, 96, PixelFormats.Bgra32, null, pixels, 16 * 4);
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(source));
        var path = Path.Combine(Path.GetTempPath(), $"elplus-diary-{Guid.NewGuid():N}.png");
        using var stream = File.Create(path);
        encoder.Save(stream);
        return path;
    }

    private static int CountImages(MainWindow window)
    {
        var rich = Assert.IsType<RichTextBox>(window.RichEditor.Template!.FindName(ElRichText.PartEditor, window.RichEditor));
        return rich.Document.Blocks.OfType<Paragraph>()
            .SelectMany(p => p.Inlines.OfType<InlineUIContainer>())
            .Count(c => c.Child is Image);
    }

    [Fact]
    public void RichTextImage_ShouldCopyToNoteAttachments_AndPersistAcrossNoteSwitch()
    {
        Wpf.Run(() =>
        {
            using var scope = Scope.Create();
            var window = scope.Window;
            var vm = scope.Vm;
            var source = CreatePng();
            try
            {
                var attachments = Path.Combine(Path.GetDirectoryName(window.DataFilePath)!, "attachments", "welcome");
                Assert.Equal(attachments, window.RichEditor.AttachmentDirectory);

                window.RichEditor.InsertImageFromFile(source);
                Wpf.DoEvents();
                Assert.Equal(1, CountImages(window));
                var copied = Assert.Single(Directory.GetFiles(attachments));
                Assert.Equal(".png", Path.GetExtension(copied));

                window.FlushPendingSaveForTest();
                Wpf.DoEvents();
                var saved = new DiaryStore(window.DataFilePath).Load().Notes.Single(n => n.Id == "welcome");
                Assert.Contains(@"{\*\elplusxaml ", saved.RichTextRtf);
                Assert.Equal(1, CountImages(window));

                File.Delete(source);
                vm.SelectNoteById("markdown-sample");
                Wpf.DoEvents();
                Assert.Equal(Path.Combine(Path.GetDirectoryName(window.DataFilePath)!, "attachments", "markdown-sample"), window.RichEditor.AttachmentDirectory);

                vm.SelectNoteById("welcome");
                Wpf.DoEvents();
                Assert.Equal(1, CountImages(window));
                Assert.Contains(@"{\*\elplusxaml ", window.RichEditor.GetRtf());
            }
            finally
            {
                if (File.Exists(source))
                {
                    File.Delete(source);
                }
            }
        });
    }

    [Fact]
    public void MarkdownNoteViewState_ShouldPersistCaretAndScroll_AcrossNoteSwitch()
    {
        Wpf.Run(() =>
        {
            using var scope = Scope.Create();
            var window = scope.Window;
            var vm = scope.Vm;
            vm.SelectNoteById("markdown-sample");
            Wpf.DoEvents();

            var source = Assert.IsType<TextBox>(window.MarkdownEditor.Template!.FindName(ElMarkdown.PartSource, window.MarkdownEditor));
            source.Text = string.Join("\n", Enumerable.Range(1, 80).Select(i => $"## 第 {i} 行\n\n这是第 {i} 行正文内容，用于验证滚动位置。"));
            Wpf.DoEvents();
            source.CaretIndex = 17;
            source.ScrollToVerticalOffset(60);
            Wpf.DoEvents();
            var expectedScroll = source.VerticalOffset;
            Assert.True(expectedScroll > 0);

            window.FlushPendingSaveForTest();
            Wpf.DoEvents();
            var saved = new DiaryStore(window.DataFilePath).Load().Notes.Single(n => n.Id == "markdown-sample");
            Assert.Equal(17, saved.CaretOffset);
            Assert.Equal(expectedScroll, saved.ScrollOffset, 1);

            vm.SelectNoteById("welcome");
            Wpf.DoEvents();
            vm.SelectNoteById("markdown-sample");
            Wpf.DoEvents();

            var restored = Assert.IsType<TextBox>(window.MarkdownEditor.Template!.FindName(ElMarkdown.PartSource, window.MarkdownEditor));
            Assert.Equal(17, restored.CaretIndex);
            Assert.Equal(expectedScroll, restored.VerticalOffset, 2);
        });
    }

    [Fact]
    public void RichTextNoteViewState_ShouldPersistCaretAndScroll_AcrossNoteSwitch()
    {
        Wpf.Run(() =>
        {
            using var scope = Scope.Create();
            var window = scope.Window;
            var vm = scope.Vm;
            var rich = Assert.IsType<RichTextBox>(window.RichEditor.Template!.FindName(ElRichText.PartEditor, window.RichEditor));
            window.RichEditor.Text = string.Join("\n", Enumerable.Range(1, 80).Select(i => $"第 {i} 行正文内容，用于验证滚动位置。"));
            Wpf.DoEvents();

            rich.CaretPosition = rich.Document.ContentStart.GetPositionAtOffset(25) ?? rich.Document.ContentStart;
            Wpf.DoEvents();
            var expectedBeforeCaret = new TextRange(rich.Document.ContentStart, rich.CaretPosition).Text;
            Assert.NotEmpty(expectedBeforeCaret);
            var maxScroll = Math.Max(0, rich.ExtentHeight - rich.ViewportHeight);
            Assert.True(maxScroll > 10);
            rich.ScrollToVerticalOffset(Math.Min(90, maxScroll));
            Wpf.DoEvents();
            var expectedScroll = rich.VerticalOffset;
            Assert.True(expectedScroll > 0);

            window.FlushPendingSaveForTest();
            Wpf.DoEvents();
            var saved = new DiaryStore(window.DataFilePath).Load().Notes.Single(n => n.Id == "welcome");
            Assert.True(saved.CaretOffset > 0);
            Assert.Equal(expectedScroll, saved.ScrollOffset, 1);

            vm.SelectNoteById("markdown-sample");
            Wpf.DoEvents();
            vm.SelectNoteById("welcome");
            Wpf.DoEvents();

            var restoredRich = Assert.IsType<RichTextBox>(window.RichEditor.Template!.FindName(ElRichText.PartEditor, window.RichEditor));
            Assert.Equal(expectedBeforeCaret.Trim(), new TextRange(restoredRich.Document.ContentStart, restoredRich.CaretPosition).Text.Trim());
            Assert.Equal(expectedScroll, restoredRich.VerticalOffset, 2);
        });
    }

    private static (TcpListener Listener, string Url) StartPngServer(byte[] png)
    {
        var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var port = ((IPEndPoint)listener.LocalEndpoint).Port;
        _ = Task.Run(async () =>
        {
            try
            {
                using var client = await listener.AcceptTcpClientAsync();
                using var stream = client.GetStream();
                using var reader = new StreamReader(stream);
                while (true)
                {
                    var line = await reader.ReadLineAsync();
                    if (string.IsNullOrEmpty(line))
                    {
                        break;
                    }
                }

                var header = Encoding.ASCII.GetBytes(
                    "HTTP/1.1 200 OK\r\n" +
                    "Content-Type: image/png\r\n" +
                    $"Content-Length: {png.Length}\r\n" +
                    "Connection: close\r\n\r\n");
                await stream.WriteAsync(header);
                await stream.WriteAsync(png);
                await stream.FlushAsync();
            }
            catch (Exception)
            {
                // 测试服务端忽略连接异常
            }
        });
        return (listener, $"http://127.0.0.1:{port}/image.png");
    }

    [Fact]
    public void ConvertSelectedNoteFormat_ShouldConvertRichToMarkdownAndBack()
    {
        Wpf.Run(() =>
        {
            using var scope = Scope.Create();
            var window = scope.Window;
            var vm = scope.Vm;

            Assert.True(window.ConvertSelectedNoteFormat());
            Wpf.DoEvents();
            Assert.Equal(DiaryFormat.Markdown, vm.SelectedNote!.Format);
            Assert.Equal(Visibility.Visible, window.MarkdownEditor.Visibility);
            Assert.Equal(Visibility.Collapsed, window.RichEditor.Visibility);
            Assert.Contains("# 欢迎使用 ElPlus 日记", window.MarkdownEditor.Source);
            Assert.Contains("- 本地 JSON 存储", window.MarkdownEditor.Source);
            Assert.Contains("[Element Plus](https://element-plus.org/)", window.MarkdownEditor.Source);

            window.FlushPendingSaveForTest();
            Wpf.DoEvents();
            var savedMarkdown = new DiaryStore(window.DataFilePath).Load().Notes.Single(n => n.Id == "welcome");
            Assert.Equal(DiaryFormat.Markdown, savedMarkdown.Format);
            Assert.Contains("# 欢迎使用 ElPlus 日记", savedMarkdown.Markdown);

            Assert.True(window.ConvertSelectedNoteFormat());
            Wpf.DoEvents();
            Assert.Equal(DiaryFormat.RichText, vm.SelectedNote.Format);
            Assert.Equal(Visibility.Visible, window.RichEditor.Visibility);
            Assert.Contains("欢迎使用 ElPlus 日记", window.RichEditor.Text);
            Assert.Contains("本地 JSON 存储", window.RichEditor.Text);

            vm.SelectNoteById("markdown-sample");
            Wpf.DoEvents();
            Assert.True(window.ConvertSelectedNoteFormat());
            Wpf.DoEvents();
            Assert.Equal(DiaryFormat.RichText, vm.SelectedNote!.Format);
            Assert.Contains("Markdown 笔记示例", window.RichEditor.Text);
            Assert.Contains("搭好日记本骨架", window.RichEditor.Text);
            Assert.Contains("ElCalendar", window.RichEditor.Text);
        });
    }

    [Fact]
    public void BuildCurrentNoteHtml_ShouldRenderRichAndMarkdownNotes_AndEscapeTitle()
    {
        Wpf.Run(() =>
        {
            using var scope = Scope.Create();
            var window = scope.Window;
            var vm = scope.Vm;
            vm.SelectedNote!.Title = "周会 <记录>";
            Wpf.DoEvents();

            var richHtml = window.BuildCurrentNoteHtml();
            Assert.StartsWith("<!DOCTYPE html>", richHtml);
            Assert.Contains("<title>周会 &lt;记录&gt;</title>", richHtml);
            Assert.Contains("欢迎使用 ElPlus 日记", richHtml);
            Assert.Contains("<a href=\"https://element-plus.org/\"", richHtml);
            Assert.Contains("<ul>", richHtml);
            Assert.Contains("本地 JSON 存储", richHtml);

            vm.SelectNoteById("markdown-sample");
            Wpf.DoEvents();
            var markdownHtml = window.BuildCurrentNoteHtml();
            Assert.Contains("Markdown 笔记示例", markdownHtml);
            Assert.Contains("<table>", markdownHtml);
            Assert.Contains("<pre><code>", markdownHtml);
            Assert.Contains("<li>☑ 搭好日记本骨架</li>", markdownHtml);
        });
    }

    [Fact]
    public void RemoteImage_ShouldDownloadToAttachments_AndPersistInNote()
    {
        Wpf.Run(() =>
        {
            using var scope = Scope.Create();
            var window = scope.Window;
            var source = CreatePng();
            var png = File.ReadAllBytes(source);
            var (listener, url) = StartPngServer(png);
            try
            {
                var task = window.InsertRemoteImageFromUrlAsync(url);
                var deadline = Environment.TickCount64 + 5000;
                while (!task.IsCompleted && Environment.TickCount64 < deadline)
                {
                    Wpf.DoEvents();
                    Thread.Sleep(10);
                }

                Assert.True(task.IsCompleted, "远程图片下载超时");
                Assert.True(task.Result);
                Wpf.DoEvents();
                Assert.Equal(1, CountImages(window));
                var attachments = Path.Combine(Path.GetDirectoryName(window.DataFilePath)!, "attachments", "welcome");
                Assert.Single(Directory.GetFiles(attachments));

                window.FlushPendingSaveForTest();
                Wpf.DoEvents();
                var saved = new DiaryStore(window.DataFilePath).Load().Notes.Single(n => n.Id == "welcome");
                Assert.Contains(@"{\*\elplusxaml ", saved.RichTextRtf);
                Assert.False(window.InsertRemoteImageFromUrlAsync("ftp://example.com/a.png").GetAwaiter().GetResult());

                scope.Vm.SelectNoteById("markdown-sample");
                Wpf.DoEvents();
                Assert.False(window.InsertRemoteImageFromUrlAsync(url).GetAwaiter().GetResult());
            }
            finally
            {
                listener.Stop();
                if (File.Exists(source))
                {
                    File.Delete(source);
                }
            }
        });
    }

    private static IEnumerable<Run> EnumerateRuns(DependencyObject root)
    {
        foreach (var child in LogicalTreeHelper.GetChildren(root))
        {
            if (child is Run run)
            {
                yield return run;
            }
            else if (child is TextElement element)
            {
                foreach (var nested in EnumerateRuns(element))
                {
                    yield return nested;
                }
            }
        }
    }
}
