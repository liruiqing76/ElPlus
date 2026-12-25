using System.Collections.ObjectModel;
using System.Drawing;
using System.Reflection;
using System.Windows.Forms;
using Xunit;

namespace ElPlus.WinForms.Tests;

/// <summary>ElUpload 与 WPF / Element Plus 语义对齐测试（31 项补齐成员 + 旧版兼容）。</summary>
public class ElUploadParityTests
{
    private static ElUploadFile File(string name, long size = 10) => new(name, string.Empty, size);

    private static List<RectangleF> Rects(ElUpload upload, string field) =>
        (List<RectangleF>)typeof(ElUpload).GetField(field, BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(upload)!;

    private static void RenderNow(ElUpload upload)
    {
        var theme = typeof(ElControlBase).GetProperty("Theme", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(upload)!;
        var render = typeof(ElControlBase).GetMethod("Render", BindingFlags.Instance | BindingFlags.NonPublic)!;
        using var bitmap = new Bitmap(Math.Max(1, upload.Width), Math.Max(1, upload.Height));
        using var graphics = Graphics.FromImage(bitmap);
        try
        {
            render.Invoke(upload, new object[] { graphics, theme, new RectangleF(0, 0, upload.Width, upload.Height) });
        }
        catch (TargetInvocationException ex) when (ex.InnerException is not null)
        {
            throw ex.InnerException;
        }
    }

    [Fact]
    public void Defaults_MatchWpfAndLegacy()
    {
        WinFormsTestHost.Run(() =>
        {
            using var upload = new ElUpload();
            Assert.True(upload.AutoUpload);
            Assert.False(upload.Multiple);
            Assert.Equal(0L, upload.MaxSize);
            Assert.Null(upload.MaxSizeMb);
            Assert.Equal(0, upload.Limit);
            Assert.True(upload.Drag);
            Assert.True(upload.AllowDrop);
            Assert.False(upload.IsDragOver);
            Assert.True(upload.ShowFileList);
            Assert.Equal(ElUploadListType.Text, upload.ListType);
            Assert.Equal("预览", upload.PreviewText);
            Assert.Equal("file", upload.Name);
            Assert.Null(upload.Headers);
            Assert.Null(upload.Data);
            Assert.Null(upload.Transport);
            Assert.Null(upload.FileList);
            Assert.False(upload.WithCredentials);
            Assert.False(upload.HasFiles);
            Assert.True(upload.Enabled);
            Assert.Equal("选择文件", upload.ButtonText);
            Assert.Equal("支持一次选择多个本地文件", upload.TipText);
            Assert.Equal("所有文件 (*.*)|*.*", upload.Accept);
            Assert.True(upload.AllowMultiple);
        });
    }

    [Fact]
    public void AddFiles_AddsMultipleAndHonorsSingleMode()
    {
        WinFormsTestHost.Run(() =>
        {
            using var upload = new ElUpload { AutoUpload = false, Multiple = true };
            var changed = 0;
            var detail = 0;
            upload.FilesChanged += (_, _) => changed++;
            upload.Change += (_, _) => detail++;

            upload.AddFiles(new[] { File("a.png"), File("b.png") });
            Assert.Equal(2, upload.Files.Count);
            Assert.True(upload.HasFiles);
            Assert.Equal(1, changed);
            Assert.Equal(2, detail);

            upload.Multiple = false;
            upload.AddFiles(new[] { File("c.png") });
            Assert.Single(upload.Files);
            Assert.Equal("c.png", upload.Files[0].FileName);
            Assert.Equal(ElUploadStatus.Ready, upload.Files[0].Status);
        });
    }

    [Fact]
    public void SelectFiles_UsesMultipleAcceptAndAutoUploadPipeline()
    {
        WinFormsTestHost.Run(() =>
        {
            using var upload = new ElUpload { AutoUpload = false, Multiple = true, Accept = ".png" };
            upload.Enabled = false;
            upload.SelectFiles(); // 禁用时不弹对话框
            upload.Enabled = true;

            upload.AddSelectedPaths(new[] { "a.png", "b.exe" });
            Assert.Single(upload.Files);
            Assert.Equal("a.png", upload.Files[0].FileName);
            Assert.Equal(ElUploadStatus.Ready, upload.Files[0].Status);
        });
    }

    [Fact]
    public void AutoUpload_FalseAndSubmit_UploadReadyFiles()
    {
        WinFormsTestHost.Run(() =>
        {
            var transport = new FakeTransport();
            using var upload = new ElUpload { AutoUpload = false, Transport = transport };
            upload.AddFiles(new[] { File("a.png"), File("b.png") });
            Assert.Equal(0, transport.Calls);
            Assert.All(upload.Files, f => Assert.Equal(ElUploadStatus.Ready, f.Status));

            upload.Submit();
            Assert.Equal(2, transport.Calls);
            Assert.All(upload.Files, f => Assert.Equal(ElUploadStatus.Success, f.Status));
        });
    }

    [Fact]
    public async Task SubmitAsync_AwaitsUploadCompletion()
    {
        var transport = new FakeTransport();
        var upload = WinFormsTestHost.Run(() => new ElUpload { AutoUpload = false, Transport = transport });
        try
        {
            WinFormsTestHost.Run(() => upload.AddFiles(new[] { File("a.png") }));
            var task = WinFormsTestHost.Run(() => upload.SubmitAsync());
            await task;
            WinFormsTestHost.Run(() =>
            {
                Assert.Equal(1, transport.Calls);
                Assert.Equal(ElUploadStatus.Success, upload.Files[0].Status);
                Assert.Equal(100d, upload.Files[0].Progress);
            });
        }
        finally
        {
            WinFormsTestHost.Run(() => upload.Dispose());
        }
    }

    [Fact]
    public async Task Abort_CancelsInFlightUploadAndRestoresReady()
    {
        var gate = new TaskCompletionSource<ElUploadResult>(TaskCreationOptions.RunContinuationsAsynchronously);
        var transport = new FakeTransport
        {
            Handler = (_, _, ct) =>
            {
                ct.Register(() => gate.TrySetCanceled(ct));
                return gate.Task;
            },
        };
        var upload = WinFormsTestHost.Run(() => new ElUpload { Transport = transport });
        try
        {
            var task = WinFormsTestHost.Run(() =>
            {
                upload.AddFiles(new[] { File("slow.bin") });
                return upload.SubmitAsync();
            });
            WinFormsTestHost.Run(() =>
            {
                Assert.Equal(ElUploadStatus.Uploading, upload.Files[0].Status);
                upload.Abort(upload.Files[0]);
                Assert.Equal(ElUploadStatus.Ready, upload.Files[0].Status);
                Assert.Equal(0d, upload.Files[0].Progress);
            });
            await task;
            WinFormsTestHost.Run(() => Assert.Equal(ElUploadStatus.Ready, upload.Files[0].Status));
        }
        finally
        {
            WinFormsTestHost.Run(() => upload.Dispose());
        }
    }

    [Fact]
    public void Limit_AndExceed_CapFileCount()
    {
        WinFormsTestHost.Run(() =>
        {
            using var upload = new ElUpload { AutoUpload = false, Multiple = true, Limit = 2 };
            var exceed = 0;
            upload.Exceed += (_, _) => exceed++;
            upload.AddFiles(new[] { File("a.png"), File("b.png"), File("c.png") });
            Assert.Equal(2, upload.Files.Count);
            Assert.Equal(1, exceed);
        });
    }

    [Fact]
    public void MaxSize_AndFileRejected_RejectOversizeFiles()
    {
        WinFormsTestHost.Run(() =>
        {
            using var upload = new ElUpload { AutoUpload = false, Multiple = true, MaxSize = 100 };
            var rejections = new List<ElUploadRejectedEventArgs>();
            upload.FileRejected += (_, args) => rejections.Add(args);

            upload.AddFiles(new[] { File("ok.bin", 100), File("huge.bin", 101) });
            Assert.Single(upload.Files);
            Assert.Equal("ok.bin", upload.Files[0].FileName);
            Assert.Single(rejections);
            Assert.Equal("huge.bin", rejections[0].File.FileName);
            Assert.Contains("超过", rejections[0].Reason);

            upload.MaxSizeMb = 2;
            Assert.Equal(2L * 1024 * 1024, upload.MaxSize);
        });
    }

    [Fact]
    public void BeforeUpload_AndFileRejected_CanCancelFile()
    {
        WinFormsTestHost.Run(() =>
        {
            using var upload = new ElUpload { AutoUpload = false, Multiple = true };
            ElUploadRejectedEventArgs? rejected = null;
            upload.FileRejected += (_, args) => rejected = args;
            upload.BeforeUpload = f => !f.FileName.EndsWith(".exe", StringComparison.OrdinalIgnoreCase);

            upload.AddFiles(new[] { File("a.png"), File("virus.exe") });
            Assert.Single(upload.Files);
            Assert.NotNull(rejected);
            Assert.Equal("virus.exe", rejected!.File.FileName);
        });
    }

    [Fact]
    public void BeforeRemove_RemoveFileAndRemoveEvent_RespectCallback()
    {
        WinFormsTestHost.Run(() =>
        {
            using var upload = new ElUpload { AutoUpload = false, Multiple = true };
            upload.AddFiles(new[] { File("keep.txt"), File("drop.txt") });
            var removed = new List<ElUploadFile>();
            upload.Remove += (_, args) => removed.Add(args.File);
            upload.BeforeRemove = f => f.FileName != "keep.txt";

            upload.RemoveFile(upload.Files[0]);
            Assert.Equal(2, upload.Files.Count);
            Assert.Empty(removed);

            upload.BeforeRemove = null;
            upload.RemoveFile(upload.Files[1]);
            Assert.Single(upload.Files);
            Assert.Equal("keep.txt", upload.Files[0].FileName);
            Assert.Single(removed);
            Assert.Equal("drop.txt", removed[0].FileName);
        });
    }

    [Fact]
    public void ClearFiles_ClearsAllAndHonorsBeforeRemove()
    {
        WinFormsTestHost.Run(() =>
        {
            using var upload = new ElUpload { AutoUpload = false, Multiple = true, Transport = new FakeTransport() };
            upload.AddFiles(new[] { File("keep.txt"), File("drop.txt") });
            upload.BeforeRemove = f => f.FileName != "keep.txt";
            upload.ClearFiles();
            Assert.Single(upload.Files);
            Assert.Equal("keep.txt", upload.Files[0].FileName);

            upload.BeforeRemove = null;
            upload.ClearFiles();
            Assert.Empty(upload.Files);
            Assert.False(upload.HasFiles);
        });
    }

    [Fact]
    public void IsAccepted_MatchesElementPlusAndLegacyPatterns()
    {
        Assert.True(ElUpload.IsAccepted(string.Empty, "a.png"));
        Assert.True(ElUpload.IsAccepted(".png", @"C:\tmp\a.png"));
        Assert.True(ElUpload.IsAccepted("*.PNG", "a.png"));
        Assert.True(ElUpload.IsAccepted("image/*", "a.jpg"));
        Assert.False(ElUpload.IsAccepted("image/*", "a.exe"));
        Assert.True(ElUpload.IsAccepted("所有文件 (*.*)|*.*", "a.txt"));
        Assert.True(ElUpload.IsAccepted("图片|*.png;*.jpg|所有文件|*.*", "b.jpg"));
        Assert.False(ElUpload.IsAccepted("图片|*.png;*.jpg", "b.exe"));
        Assert.True(ElUpload.IsAccepted("*/*", "a.bin"));
        Assert.False(ElUpload.IsAccepted(".png", "noext"));
    }

    [Fact]
    public void Drag_IsDragOver_AndDropPaths_ValidateAccept()
    {
        WinFormsTestHost.Run(() =>
        {
            using var upload = new ElUpload { AutoUpload = false, Multiple = true, Accept = ".png" };
            var rejections = new List<ElUploadRejectedEventArgs>();
            upload.FileRejected += (_, args) => rejections.Add(args);

            Assert.True(upload.UpdateDragOverState(new[] { "a.png" }));
            Assert.True(upload.IsDragOver);
            Assert.False(upload.UpdateDragOverState(new[] { "a.exe" }));
            Assert.False(upload.IsDragOver);

            upload.ProcessDroppedPaths(new[] { "a.png", "b.exe" });
            Assert.Single(upload.Files);
            Assert.Equal("a.png", upload.Files[0].FileName);
            Assert.Single(rejections);
            Assert.Equal("文件类型不合法", rejections[0].Reason);

            upload.Drag = false;
            Assert.False(upload.AllowDrop);
            Assert.False(upload.UpdateDragOverState(new[] { "a.png" }));
            Assert.False(upload.IsDragOver);
        });
    }

    [Fact]
    public void FileList_SyncsBothWays()
    {
        WinFormsTestHost.Run(() =>
        {
            using var upload = new ElUpload { AutoUpload = false, Multiple = true };
            var external = new ObservableCollection<ElUploadFile> { File("ext.png") };
            upload.FileList = external;
            Assert.Single(upload.Files);
            Assert.Equal("ext.png", upload.Files[0].FileName);

            upload.AddFiles(new[] { File("inner.png") });
            Assert.Equal(2, external.Count);

            external.Clear();
            Assert.Empty(upload.Files);
            Assert.False(upload.HasFiles);
        });
    }

    [Fact]
    public void ShowFileList_AndListType_ChangeLayout()
    {
        WinFormsTestHost.Run(() =>
        {
            using var upload = new ElUpload { AutoUpload = false, Multiple = true, Width = 420 };
            using var form = WinFormsTestHost.ShowOffscreen(upload, 440, 360);
            upload.AddFiles(new[] { File("a.png"), File("b.png"), File("c.png") });
            var textHeight = upload.Height;
            Assert.True(textHeight > 32);

            upload.ListType = ElUploadListType.PictureCard;
            var cardHeight = upload.Height;
            Assert.True(cardHeight > textHeight);

            upload.ShowFileList = false;
            Assert.Equal(32, upload.Height);
            upload.ShowFileList = true;
            Assert.Equal(cardHeight, upload.Height);
        });
    }

    [Fact]
    public void PreviewText_AndPreviewEvent_WorkOnList()
    {
        WinFormsTestHost.Run(() =>
        {
            using var upload = new ElUpload { AutoUpload = false };
            ElUploadFile? previewed = null;
            upload.Preview += (_, args) => previewed = args.File;
            upload.AddFiles(new[] { File("a.png") });
            using var form = WinFormsTestHost.ShowOffscreen(upload, 420, 200);
            RenderNow(upload);

            var previewRects = Rects(upload, "_previewRects");
            Assert.Single(previewRects);
            Assert.True(previewRects[0].Width > 0);

            var onMouseUp = typeof(ElUpload).GetMethod("OnMouseUp", BindingFlags.Instance | BindingFlags.NonPublic)!;
            var rect = previewRects[0];
            onMouseUp.Invoke(upload, new object[] { new MouseEventArgs(MouseButtons.Left, 1, (int)(rect.X + rect.Width / 2f), (int)(rect.Y + rect.Height / 2f), 0) });
            Assert.NotNull(previewed);
            Assert.Equal("a.png", previewed!.FileName);

            upload.PreviewText = string.Empty;
            RenderNow(upload);
            Assert.Equal(0f, Rects(upload, "_previewRects")[0].Width);
        });
    }

    [Fact]
    public void Transport_Headers_Name_Data_WithCredentials_ArePropagated()
    {
        WinFormsTestHost.Run(() =>
        {
            var transport = new FakeTransport();
            using var upload = new ElUpload { Transport = transport };
            upload.Name = "avatar";
            upload.Headers = new Dictionary<string, string> { ["X-Token"] = "secret" };
            upload.Data = new Dictionary<string, object?> { ["folder"] = "docs" };
            upload.WithCredentials = true;

            upload.AddFiles(new[] { File("a.png") });
            Assert.Same(transport, upload.Transport);
            Assert.Equal("avatar", transport.LastFile!.FieldName);
            Assert.Equal("secret", transport.LastFile.Headers!["X-Token"]);
            Assert.Equal("docs", transport.LastFile.FormData!["folder"]);
            Assert.True(transport.LastFile.WithCredentials);
        });
    }

    [Fact]
    public void UploadSuccess_AndProgressChanged_ReportProgressAndUrl()
    {
        WinFormsTestHost.Run(() =>
        {
            var transport = new FakeTransport { ProgressSteps = new[] { 25d, 75d, 100d }, Url = "https://example.test/a.png" };
            using var upload = new ElUpload { Transport = transport };
            var progress = new List<double>();
            var success = new List<ElUploadFile>();
            upload.ProgressChanged += (_, args) => progress.Add(args.File.Progress);
            upload.UploadSuccess += (_, args) => success.Add(args.File);

            upload.AddFiles(new[] { File("a.png") });
            Assert.Equal(new[] { 25d, 75d, 100d }, progress);
            Assert.Single(success);
            Assert.Equal(ElUploadStatus.Success, success[0].Status);
            Assert.Equal(100d, success[0].Progress);
            Assert.Equal("https://example.test/a.png", success[0].Url);
            Assert.Equal("https://example.test/a.png", success[0].PreviewUrl);
        });
    }

    [Fact]
    public void UploadError_MarksFileFailed()
    {
        WinFormsTestHost.Run(() =>
        {
            using var upload = new ElUpload { Transport = new FakeTransport { Success = false, Message = "boom" } };
            var errors = new List<ElUploadFile>();
            upload.UploadError += (_, args) => errors.Add(args.File);

            upload.AddFiles(new[] { File("a.png") });
            Assert.Single(errors);
            Assert.Equal(ElUploadStatus.Fail, errors[0].Status);
            Assert.Equal("boom", errors[0].Error);
        });
    }

    [Fact]
    public void LegacyApi_RemainsCompatible()
    {
        WinFormsTestHost.Run(() =>
        {
            using var upload = new ElUpload { MaxSizeMb = 1 };
            var added1 = upload.AddFile("a.txt", 100);
            var added2 = upload.AddFile("huge.bin", 2L * 1024 * 1024);
            Assert.NotNull(added1);
            Assert.Null(added2);
            Assert.Single(upload.Files);
            Assert.True(upload.RemoveAt(0));
            Assert.False(upload.RemoveAt(0));
            Assert.Empty(upload.Files);
        });
    }

    private sealed class FakeTransport : IUploadTransport
    {
        public int Calls { get; private set; }
        public ElUploadFile? LastFile { get; private set; }
        public double[]? ProgressSteps { get; set; }
        public string? Url { get; set; } = "https://example.test/file";
        public bool Success { get; set; } = true;
        public string? Message { get; set; }
        public Func<ElUploadFile, IProgress<double>?, CancellationToken, Task<ElUploadResult>>? Handler { get; set; }

        public Task<ElUploadResult> UploadAsync(ElUploadFile file, IProgress<double>? progress, CancellationToken cancellationToken)
        {
            Calls++;
            LastFile = file;
            if (Handler is not null)
            {
                return Handler(file, progress, cancellationToken);
            }

            if (ProgressSteps is not null)
            {
                foreach (var value in ProgressSteps)
                {
                    progress?.Report(value);
                }
            }

            cancellationToken.ThrowIfCancellationRequested();
            return Task.FromResult(new ElUploadResult { Success = Success, Url = Url, Message = Message, Data = "ok" });
        }
    }
}
