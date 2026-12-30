using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Reflection;
using System.Text;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using ElPlus.Icons;

namespace ElPlus.Tests;

/// <summary>ElRichText 工具栏新增能力（字号、文字颜色、链接、图片、附件目录与持久化）的测试。</summary>
public class ElRichTextToolbarTests
{
    private static BitmapSource CreateBitmap()
    {
        var pixels = new byte[16 * 16 * 4];
        for (var i = 0; i < pixels.Length; i += 4)
        {
            pixels[i] = 0x40;
            pixels[i + 1] = 0x80;
            pixels[i + 2] = 0xC0;
            pixels[i + 3] = 0xFF;
        }

        return BitmapSource.Create(16, 16, 96, 96, PixelFormats.Bgra32, null, pixels, 16 * 4);
    }

    private static byte[] EncodePng(BitmapSource source)
    {
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(source));
        using var stream = new MemoryStream();
        encoder.Save(stream);
        return stream.ToArray();
    }

    private static string CreatePng()
    {
        var path = Path.Combine(Path.GetTempPath(), $"elplus-test-{Guid.NewGuid():N}.png");
        File.WriteAllBytes(path, EncodePng(CreateBitmap()));
        return path;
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

    private static IEnumerable<T> FindVisualChildren<T>(DependencyObject root) where T : DependencyObject
    {
        var count = VisualTreeHelper.GetChildrenCount(root);
        for (var i = 0; i < count; i++)
        {
            var child = VisualTreeHelper.GetChild(root, i);
            if (child is T match)
            {
                yield return match;
            }

            foreach (var nested in FindVisualChildren<T>(child))
            {
                yield return nested;
            }
        }
    }

    private static RichTextBox GetEditor(ElRichText editor) =>
        Assert.IsType<RichTextBox>(editor.Template!.FindName(ElRichText.PartEditor, editor));

    private static void SelectAll(ElRichText editor)
    {
        var rich = GetEditor(editor);
        rich.Selection.Select(rich.Document.ContentStart, rich.Document.ContentEnd);
    }

    private static int CountImages(FlowDocument document) =>
        document.Blocks.OfType<Paragraph>()
            .SelectMany(p => p.Inlines.OfType<InlineUIContainer>())
            .Count(c => c.Child is Image);

    [Fact]
    public void Toolbar_ShouldExposeNewPartsAndTooltips()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var editor = new ElRichText { Width = 520, Height = 220 };
            var window = Wpf.ShowOffscreen(editor, 560, 260);
            try
            {
                Wpf.DoEvents();
                Assert.NotNull(editor.Template!.FindName(ElRichText.PartFontSizeDecrease, editor));
                Assert.NotNull(editor.Template!.FindName(ElRichText.PartFontSizeIncrease, editor));
                Assert.NotNull(editor.Template!.FindName(ElRichText.PartColorDropdown, editor));
                Assert.NotNull(editor.Template!.FindName(ElRichText.PartLink, editor));
                Assert.NotNull(editor.Template!.FindName(ElRichText.PartImage, editor));

                var toolbar = Assert.IsType<Border>(editor.Template!.FindName(ElRichText.PartToolbar, editor));
                var buttons = FindVisualChildren<ButtonBase>(toolbar).Where(b => b.IsVisible).ToList();
                Assert.NotEmpty(buttons);
                Assert.All(buttons, button =>
                {
                    var tip = ToolTipService.GetToolTip(button);
                    Assert.False(string.IsNullOrWhiteSpace(tip?.ToString()));
                });

                var link = Assert.IsType<Button>(editor.Template!.FindName(ElRichText.PartLink, editor));
                Assert.IsType<ElIcon>(link.Content);
                var image = Assert.IsType<Button>(editor.Template!.FindName(ElRichText.PartImage, editor));
                Assert.IsType<ElIcon>(image.Content);

                var dropdown = Assert.IsType<ElDropdown>(editor.Template!.FindName(ElRichText.PartColorDropdown, editor));
                var items = Assert.IsAssignableFrom<IEnumerable<ElDropdownItem>>(dropdown.ItemsSource).ToList();
                Assert.Equal(6, items.Count);
                Assert.Equal("color:ElBrushTextRegular", items[0].Command);
                Assert.Equal("color:ElBrushDanger", items[4].Command);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void ToolbarButtonClick_ShouldReturnFocusToEditor()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var editor = new ElRichText { Width = 420, Height = 200 };
            var window = Wpf.ShowOffscreen(editor, 460, 240);
            try
            {
                window.Activate();
                Wpf.DoEvents();
                var rich = GetEditor(editor);
                rich.Focus();
                Wpf.DoEvents();
                Assert.True(rich.IsKeyboardFocused);

                var increase = Assert.IsType<Button>(editor.Template!.FindName(ElRichText.PartFontSizeIncrease, editor));
                increase.Focus();
                Wpf.DoEvents();
                Assert.True(increase.IsKeyboardFocused);

                increase.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
                Wpf.DoEvents();
                Wpf.DoEvents();
                Assert.True(rich.IsKeyboardFocused);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void SetFontSize_AndToolbarButtons_ShouldChangeSelectionFontSize()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var editor = new ElRichText { Width = 420, Height = 200 };
            var window = Wpf.ShowOffscreen(editor, 460, 240);
            try
            {
                Wpf.DoEvents();
                var rich = GetEditor(editor);
                editor.Text = "字号测试";
                SelectAll(editor);

                editor.SetFontSize(18);
                Wpf.DoEvents();
                var range = new TextRange(rich.Document.ContentStart, rich.Document.ContentEnd);
                Assert.Equal(18d, Assert.IsType<double>(range.GetPropertyValue(TextElement.FontSizeProperty)));

                SelectAll(editor);
                var increase = Assert.IsType<Button>(editor.Template!.FindName(ElRichText.PartFontSizeIncrease, editor));
                increase.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
                Wpf.DoEvents();
                Assert.Equal(20d, Assert.IsType<double>(range.GetPropertyValue(TextElement.FontSizeProperty)));

                SelectAll(editor);
                var decrease = Assert.IsType<Button>(editor.Template!.FindName(ElRichText.PartFontSizeDecrease, editor));
                decrease.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
                Wpf.DoEvents();
                Assert.Equal(18d, Assert.IsType<double>(range.GetPropertyValue(TextElement.FontSizeProperty)));

                editor.SetFontSize(double.NaN);
                editor.SetFontSize(0);
                editor.SetFontSize(-2);
                Wpf.DoEvents();
                Assert.Equal(18d, Assert.IsType<double>(range.GetPropertyValue(TextElement.FontSizeProperty)));
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void SetTextColor_AndColorCommand_ShouldApplyForeground()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var editor = new ElRichText { Width = 420, Height = 200 };
            var window = Wpf.ShowOffscreen(editor, 460, 240);
            try
            {
                Wpf.DoEvents();
                var rich = GetEditor(editor);
                editor.Text = "颜色测试";
                SelectAll(editor);

                editor.SetTextColor("#FF0000");
                Wpf.DoEvents();
                var range = new TextRange(rich.Document.ContentStart, rich.Document.ContentEnd);
                var brush = Assert.IsType<SolidColorBrush>(range.GetPropertyValue(TextElement.ForegroundProperty));
                Assert.Equal(Color.FromRgb(0xFF, 0, 0), brush.Color);

                editor.SetTextColor("not-a-color");
                editor.SetTextColor(null);
                Wpf.DoEvents();
                var unchanged = Assert.IsType<SolidColorBrush>(range.GetPropertyValue(TextElement.ForegroundProperty));
                Assert.Equal(Color.FromRgb(0xFF, 0, 0), unchanged.Color);

                var dropdown = Assert.IsType<ElDropdown>(editor.Template!.FindName(ElRichText.PartColorDropdown, editor));
                var danger = Assert.IsAssignableFrom<IEnumerable<ElDropdownItem>>(dropdown.ItemsSource)
                    .Single(i => i.Command == "color:ElBrushDanger");
                var onColor = typeof(ElRichText).GetMethod("OnColorCommand", BindingFlags.Instance | BindingFlags.NonPublic);
                Assert.NotNull(onColor);
                SelectAll(editor);
                onColor!.Invoke(editor, new object[] { dropdown, new ElDropdownCommandEventArgs(danger) });
                Wpf.DoEvents();
                var dangerBrush = Assert.IsType<SolidColorBrush>(range.GetPropertyValue(TextElement.ForegroundProperty));
                var expected = Assert.IsType<SolidColorBrush>(editor.TryFindResource("ElBrushDanger"));
                Assert.Equal(expected.Color, dangerBrush.Color);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void ReadOnly_ShouldIgnoreNewFormattingAndInsertionMethods()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var source = CreatePng();
            var directory = Path.Combine(Path.GetTempPath(), "ElPlusRichTextReadOnly", Guid.NewGuid().ToString("N"));
            var editor = new ElRichText { Width = 420, Height = 200, AttachmentDirectory = directory };
            var window = Wpf.ShowOffscreen(editor, 460, 240);
            try
            {
                Wpf.DoEvents();
                var rich = GetEditor(editor);
                editor.Text = "只读文本";
                SelectAll(editor);
                var before = Assert.IsType<double>(new TextRange(rich.Document.ContentStart, rich.Document.ContentEnd)
                    .GetPropertyValue(TextElement.FontSizeProperty));
                var beforeBrush = Assert.IsType<SolidColorBrush>(new TextRange(rich.Document.ContentStart, rich.Document.ContentEnd)
                    .GetPropertyValue(TextElement.ForegroundProperty));

                editor.IsReadOnly = true;
                Wpf.DoEvents();
                var toolbar = Assert.IsType<Border>(editor.Template!.FindName(ElRichText.PartToolbar, editor));
                Assert.False(toolbar.IsEnabled);
                Assert.False(Assert.IsType<Button>(editor.Template!.FindName(ElRichText.PartFontSizeIncrease, editor)).IsEnabled);

                SelectAll(editor);
                editor.SetFontSize(36);
                editor.SetTextColor("#00FF00");
                editor.InsertImageFromFile(source);
                editor.InsertImageFromBitmap(CreateBitmap());
                Assert.False(editor.InsertImageFromUrlAsync("https://example.com/image.png").GetAwaiter().GetResult());
                editor.InsertLink("链接", "https://example.com");
                Wpf.DoEvents();

                var range = new TextRange(rich.Document.ContentStart, rich.Document.ContentEnd);
                Assert.Equal(before, Assert.IsType<double>(range.GetPropertyValue(TextElement.FontSizeProperty)));
                var afterBrush = Assert.IsType<SolidColorBrush>(range.GetPropertyValue(TextElement.ForegroundProperty));
                Assert.Equal(beforeBrush.Color, afterBrush.Color);
                Assert.Equal("只读文本", editor.Text.Trim());
                Assert.Equal(0, CountImages(rich.Document));
                Assert.False(Directory.Exists(directory));
            }
            finally
            {
                if (Directory.Exists(directory))
                {
                    Directory.Delete(directory, recursive: true);
                }

                File.Delete(source);
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void InsertImageFromFile_ShouldCopyToAttachmentDirectory_AndRoundTripRtfAndXaml()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var source = CreatePng();
            var directory = Path.Combine(Path.GetTempPath(), "ElPlusRichTextAttachments", Guid.NewGuid().ToString("N"));
            var editor = new ElRichText { Width = 460, Height = 240, AttachmentDirectory = directory };
            var window = Wpf.ShowOffscreen(editor, 500, 280);
            try
            {
                Wpf.DoEvents();
                editor.Text = "前文";
                editor.InsertImageFromFile(source);
                Wpf.DoEvents();

                var rich = GetEditor(editor);
                Assert.Equal(1, CountImages(rich.Document));
                var copied = Assert.Single(Directory.GetFiles(directory));
                Assert.Equal(".png", Path.GetExtension(copied));
                Assert.Equal(new FileInfo(source).Length, new FileInfo(copied).Length);

                // 删掉原图，后续往返必须依赖附件副本
                File.Delete(source);

                var rtf = editor.GetRtf();
                Assert.Contains("{\\*\\elplusxaml ", rtf);

                var xaml = editor.GetXaml();
                Assert.StartsWith("<FlowDocument", xaml.TrimStart());
                Assert.Contains("Image", xaml);

                var editor2 = new ElRichText { Width = 460, Height = 240 };
                var window2 = Wpf.ShowOffscreen(editor2, 500, 280);
                try
                {
                    Wpf.DoEvents();
                    editor2.SetRtf(rtf);
                    Wpf.DoEvents();
                    var rich2 = GetEditor(editor2);
                    Assert.Equal(1, CountImages(rich2.Document));
                    Assert.Contains("前文", editor2.Text);
                    var image = rich2.Document.Blocks.OfType<Paragraph>()
                        .SelectMany(p => p.Inlines.OfType<InlineUIContainer>())
                        .Select(c => c.Child)
                        .OfType<Image>()
                        .Single();
                    var bitmap = Assert.IsType<BitmapImage>(image.Source);
                    Assert.Equal(new Uri(Path.GetFullPath(copied)), bitmap.UriSource);
                }
                finally
                {
                    window2.Close();
                    Wpf.DoEvents();
                }

                var editor3 = new ElRichText { Width = 460, Height = 240 };
                var window3 = Wpf.ShowOffscreen(editor3, 500, 280);
                try
                {
                    Wpf.DoEvents();
                    editor3.SetXaml(xaml);
                    Wpf.DoEvents();
                    var rich3 = GetEditor(editor3);
                    Assert.Equal(1, CountImages(rich3.Document));
                    Assert.Contains("前文", editor3.Text);
                }
                finally
                {
                    window3.Close();
                    Wpf.DoEvents();
                }
            }
            finally
            {
                if (Directory.Exists(directory))
                {
                    Directory.Delete(directory, recursive: true);
                }

                if (File.Exists(source))
                {
                    File.Delete(source);
                }

                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void InsertImageFromBitmap_ShouldSavePngAndInsert_AndPasteHandlerShouldInterceptBitmap()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var directory = Path.Combine(Path.GetTempPath(), "ElPlusRichTextClipboard", Guid.NewGuid().ToString("N"));
            var editor = new ElRichText { Width = 420, Height = 200, AttachmentDirectory = directory };
            var window = Wpf.ShowOffscreen(editor, 460, 240);
            try
            {
                Wpf.DoEvents();
                editor.InsertImageFromBitmap(CreateBitmap());
                Wpf.DoEvents();
                var rich = GetEditor(editor);
                Assert.Equal(1, CountImages(rich.Document));
                var saved = Assert.Single(Directory.GetFiles(directory));
                Assert.Equal(".png", Path.GetExtension(saved));

                // 通过 Pasting 路由事件模拟剪贴板位图粘贴
                var dataObject = new DataObject();
                dataObject.SetData(DataFormats.Bitmap, CreateBitmap());
                var args = new DataObjectPastingEventArgs(dataObject, false, DataFormats.Bitmap);
                rich.RaiseEvent(args);
                Wpf.DoEvents();
                Assert.True(args.CommandCancelled);
                Assert.Equal(2, CountImages(rich.Document));
                Assert.Equal(2, Directory.GetFiles(directory).Length);
                Assert.Contains(@"{\*\elplusxaml ", editor.GetRtf());
            }
            finally
            {
                if (Directory.Exists(directory))
                {
                    Directory.Delete(directory, recursive: true);
                }

                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void InsertImageFromUrlAsync_ShouldDownloadAndSaveToAttachmentDirectory()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var directory = Path.Combine(Path.GetTempPath(), "ElPlusRichTextRemote", Guid.NewGuid().ToString("N"));
            var png = EncodePng(CreateBitmap());
            var (listener, url) = StartPngServer(png);
            var editor = new ElRichText { Width = 420, Height = 200, AttachmentDirectory = directory };
            var window = Wpf.ShowOffscreen(editor, 460, 240);
            try
            {
                Wpf.DoEvents();
                var task = editor.InsertImageFromUrlAsync(url);
                var deadline = Environment.TickCount64 + 5000;
                while (!task.IsCompleted && Environment.TickCount64 < deadline)
                {
                    Wpf.DoEvents();
                    Thread.Sleep(10);
                }

                Assert.True(task.IsCompleted, "远程图片下载超时");
                Assert.True(task.Result);
                Wpf.DoEvents();
                var rich = GetEditor(editor);
                Assert.Equal(1, CountImages(rich.Document));
                var saved = Assert.Single(Directory.GetFiles(directory));
                Assert.True(new FileInfo(saved).Length > 0);

                Assert.False(editor.InsertImageFromUrlAsync("ftp://example.com/image.png").GetAwaiter().GetResult());
                Assert.False(editor.InsertImageFromUrlAsync("not a url").GetAwaiter().GetResult());
                Assert.Equal(1, CountImages(rich.Document));
            }
            finally
            {
                listener.Stop();
                if (Directory.Exists(directory))
                {
                    Directory.Delete(directory, recursive: true);
                }

                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void InsertImageFromFile_WithoutAttachmentDirectory_ShouldReferenceOriginalFile()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var source = CreatePng();
            var editor = new ElRichText { Width = 420, Height = 200 };
            var window = Wpf.ShowOffscreen(editor, 460, 240);
            try
            {
                Wpf.DoEvents();
                editor.InsertImageFromFile(source);
                Wpf.DoEvents();
                var rich = GetEditor(editor);
                var image = rich.Document.Blocks.OfType<Paragraph>()
                    .SelectMany(p => p.Inlines.OfType<InlineUIContainer>())
                    .Select(c => c.Child)
                    .OfType<Image>()
                    .Single();
                var bitmap = Assert.IsType<BitmapImage>(image.Source);
                Assert.Equal(new Uri(Path.GetFullPath(source)), bitmap.UriSource);
                Assert.Equal(120d, image.MaxHeight);
            }
            finally
            {
                File.Delete(source);
                window.Close();
                Wpf.DoEvents();
            }
        });
    }
}
