using System.Windows;

namespace ElPlus.Tests;

[Collection("M4")]
public class ElUploadTests
{
    private sealed class MemoryTransport : IUploadTransport
    {
        public int Calls { get; private set; }

        public bool FailNext { get; set; }

        public TaskCompletionSource<bool>? Gate { get; set; }

        public async Task<ElUploadResult> UploadAsync(ElUploadFile file, IProgress<double>? progress, CancellationToken cancellationToken)
        {
            Calls++;
            progress?.Report(50);
            if (Gate is not null)
            {
                await Gate.Task.WaitAsync(cancellationToken);
            }

            cancellationToken.ThrowIfCancellationRequested();
            progress?.Report(100);
            if (FailNext)
            {
                return new ElUploadResult { Success = false, Message = "服务器错误" };
            }

            return new ElUploadResult { Success = true, Url = "memory://" + file.Name, Data = "ok" };
        }
    }

    [Fact]
    public void Defaults_ShouldBeExpected()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var upload = new ElUpload();
            Assert.Null(upload.Transport);
            Assert.True(upload.AutoUpload);
            Assert.False(upload.Multiple);
            Assert.Null(upload.Accept);
            Assert.Equal(0L, upload.MaxSize);
            Assert.Equal(0, upload.Limit);
            Assert.True(upload.Drag);
            Assert.True(upload.ShowFileList);
            Assert.False(upload.IsDragOver);
            Assert.False(upload.HasFiles);
            Assert.Empty(upload.Files);
            Assert.True(upload.AllowDrop);
        });
    }

    [Fact]
    public void Template_ShouldApply()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var upload = new ElUpload();
            var window = Wpf.ShowOffscreen(upload, 360, 240);
            try
            {
                Wpf.DoEvents();
                Assert.NotNull(upload.Template);
                Assert.IsType<System.Windows.Controls.Button>(upload.Template!.FindName(ElUpload.PartSelect, upload));
                Assert.IsType<System.Windows.Controls.ItemsControl>(upload.Template.FindName(ElUpload.PartList, upload));
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void AutoUpload_ShouldSucceedWithProgress()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var transport = new MemoryTransport();
            var upload = new ElUpload { Transport = transport };
            var success = 0;
            var progress = 0;
            var changed = 0;
            upload.UploadSuccess += (_, _) => success++;
            upload.ProgressChanged += (_, _) => progress++;
            upload.FilesChanged += (_, _) => changed++;
            var window = Wpf.ShowOffscreen(upload, 360, 260);
            try
            {
                Wpf.DoEvents();
                var file = new ElUploadFile { Name = "a.txt", Size = 10, Content = new byte[] { 1, 2, 3 } };
                upload.AddFile(file);
                M4TestUtil.WaitFor(() => file.Status == ElUploadFileStatus.Success);

                Assert.Equal(1, transport.Calls);
                Assert.Equal(100, file.Progress);
                Assert.Equal("memory://a.txt", file.Url);
                Assert.Equal("ok", file.Response);
                Assert.Null(file.Error);
                Assert.Equal(1, success);
                Assert.True(progress >= 1);
                Assert.True(changed >= 1);
                Assert.True(upload.HasFiles);
                Assert.Contains(file, upload.Files);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void ManualUpload_ShouldWaitForSubmit()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var transport = new MemoryTransport();
            var upload = new ElUpload { Transport = transport, AutoUpload = false };
            var window = Wpf.ShowOffscreen(upload, 360, 260);
            try
            {
                Wpf.DoEvents();
                var file = new ElUploadFile { Name = "b.txt", Size = 20 };
                upload.AddFile(file);
                Wpf.DoEvents();
                Assert.Equal(0, transport.Calls);
                Assert.Equal(ElUploadFileStatus.Ready, file.Status);

                upload.Submit();
                M4TestUtil.WaitFor(() => file.Status == ElUploadFileStatus.Success);
                Assert.Equal(1, transport.Calls);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void MaxSize_ShouldRejectOversizedFile()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var upload = new ElUpload { AutoUpload = false, MaxSize = 1024 };
            ElUploadRejectedEventArgs? rejected = null;
            upload.FileRejected += (_, e) => rejected = e;
            upload.AddFile(new ElUploadFile { Name = "big.bin", Size = 2048 });
            Assert.NotNull(rejected);
            Assert.Equal("big.bin", rejected!.File.Name);
            Assert.Contains("文件大小超过限制", rejected.Reason);
            Assert.Empty(upload.Files);
        });
    }

    [Fact]
    public void Limit_ShouldRaiseExceed()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var upload = new ElUpload { AutoUpload = false, Multiple = true, Limit = 1 };
            var exceed = 0;
            upload.Exceed += (_, _) => exceed++;
            upload.AddFile(new ElUploadFile { Name = "1.txt", Size = 1 });
            upload.AddFile(new ElUploadFile { Name = "2.txt", Size = 1 });
            Assert.Equal(1, exceed);
            Assert.Single(upload.Files);
            Assert.Equal("1.txt", upload.Files[0].Name);
        });
    }

    [Fact]
    public void SingleMode_ShouldReplaceExistingFile()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var upload = new ElUpload { AutoUpload = false };
            upload.AddFile(new ElUploadFile { Name = "1.txt", Size = 1 });
            upload.AddFile(new ElUploadFile { Name = "2.txt", Size = 2 });
            var only = Assert.Single(upload.Files);
            Assert.Equal("2.txt", only.Name);
        });
    }

    [Fact]
    public void MissingTransport_ShouldFailWithMessage()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var upload = new ElUpload();
            var errors = 0;
            upload.UploadError += (_, _) => errors++;
            var window = Wpf.ShowOffscreen(upload, 360, 240);
            try
            {
                Wpf.DoEvents();
                var file = new ElUploadFile { Name = "a.txt", Size = 1 };
                upload.AddFile(file);
                M4TestUtil.WaitFor(() => file.Status == ElUploadFileStatus.Fail);
                Assert.Contains("未配置上传传输器", file.Error);
                Assert.Equal(1, errors);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void FailedResult_ShouldSetFailStatus()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var transport = new MemoryTransport { FailNext = true };
            var upload = new ElUpload { Transport = transport };
            var errors = 0;
            upload.UploadError += (_, _) => errors++;
            var window = Wpf.ShowOffscreen(upload, 360, 240);
            try
            {
                Wpf.DoEvents();
                var file = new ElUploadFile { Name = "a.txt", Size = 1 };
                upload.AddFile(file);
                M4TestUtil.WaitFor(() => file.Status == ElUploadFileStatus.Fail);
                Assert.Equal("服务器错误", file.Error);
                Assert.Equal(1, errors);
                Assert.True(file.IsFail);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void Abort_ShouldCancelAndReturnToReady()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var gate = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            var transport = new MemoryTransport { Gate = gate };
            var upload = new ElUpload { Transport = transport };
            var window = Wpf.ShowOffscreen(upload, 360, 240);
            try
            {
                Wpf.DoEvents();
                var file = new ElUploadFile { Name = "slow.txt", Size = 1 };
                upload.AddFile(file);
                M4TestUtil.WaitFor(() => file.Status == ElUploadFileStatus.Uploading);
                upload.Abort(file);
                M4TestUtil.WaitFor(() => file.Status == ElUploadFileStatus.Ready);
                Assert.Equal(0, file.Progress);
                Assert.Null(file.Error);
                Assert.Contains(file, upload.Files);
            }
            finally
            {
                gate.TrySetResult(true);
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void RemoveAndClear_ShouldUpdateFiles()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var upload = new ElUpload { AutoUpload = false, Multiple = true };
            var first = new ElUploadFile { Name = "1.txt", Size = 1 };
            var second = new ElUploadFile { Name = "2.txt", Size = 2 };
            upload.AddFile(first);
            upload.AddFile(second);
            Assert.Equal(2, upload.Files.Count);

            upload.RemoveFile(first);
            Assert.Single(upload.Files);
            Assert.Same(second, upload.Files[0]);

            upload.ClearFiles();
            Assert.Empty(upload.Files);
            Assert.False(upload.HasFiles);
        });
    }

    [Fact]
    public void FormatSize_ShouldUseReadableUnits()
    {
        Assert.Equal("512 B", ElUploadFile.FormatSize(512));
        Assert.Equal("1 KB", ElUploadFile.FormatSize(1024));
        Assert.Equal("1.5 KB", ElUploadFile.FormatSize(1536));
        Assert.Equal("1 MB", ElUploadFile.FormatSize(1024 * 1024));
    }
}
