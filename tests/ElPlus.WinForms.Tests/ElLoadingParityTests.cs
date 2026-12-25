using System.Drawing;
using System.Windows.Forms;
using Xunit;

namespace ElPlus.WinForms.Tests;

/// <summary>ElLoading 的 Element Plus 语义补齐测试（对齐 WPF 同名附加成员与服务方法）。</summary>
public class ElLoadingParityTests
{
    [Fact]
    public void Loading_AttachedDefaults_ShouldMatchWpf()
    {
        WinFormsTestHost.Run(() =>
        {
            using var host = new Panel { Width = 320, Height = 180 };

            Assert.False(ElLoading.GetIsLoading(host));
            Assert.Null(ElLoading.GetText(host));
            Assert.Null(ElLoading.GetBackground(host));
            Assert.Null(ElLoading.GetCustomClass(host));
            Assert.Null(ElLoading.GetSpinner(host));
            Assert.True(ElLoading.GetLockScroll(host));
        });
    }

    [Fact]
    public void Loading_AttachedSetters_ShouldRoundtrip()
    {
        WinFormsTestHost.Run(() =>
        {
            using var host = new Panel { Width = 320, Height = 180 };
            using var form = WinFormsTestHost.ShowOffscreen(host, 340, 200);
            using var spinner = new Bitmap(16, 16);
            using var background = new Bitmap(4, 4);

            ElLoading.SetText(host, "拼命加载中");
            ElLoading.SetBackground(host, Color.FromArgb(20, 30, 40));
            ElLoading.SetCustomClass(host, "my-loading");
            ElLoading.SetSpinner(host, spinner);
            ElLoading.SetLockScroll(host, false);

            Assert.Equal("拼命加载中", ElLoading.GetText(host));
            Assert.Equal(Color.FromArgb(20, 30, 40), ElLoading.GetBackground(host));
            Assert.Equal("my-loading", ElLoading.GetCustomClass(host));
            Assert.Same(spinner, ElLoading.GetSpinner(host));
            Assert.False(ElLoading.GetLockScroll(host));
            background.Dispose();
        });
    }

    [Fact]
    public void Loading_SetIsLoading_ShouldAttachAndDetachOverlay()
    {
        WinFormsTestHost.Run(() =>
        {
            var host = new Panel { Width = 320, Height = 180 };
            using var form = WinFormsTestHost.ShowOffscreen(host, 340, 200);

            ElLoading.SetIsLoading(host, true);
            Assert.True(ElLoading.GetIsLoading(host));
            Assert.True(ElLoading.IsLoading(host));

            ElLoading.SetIsLoading(host, false);
            Assert.False(ElLoading.GetIsLoading(host));
            Assert.False(ElLoading.IsLoading(host));

            // 重复关闭不抛异常
            ElLoading.SetIsLoading(host, false);
        });
    }

    [Fact]
    public void Loading_SetTextWhileShown_ShouldUpdateOverlayWithoutClosing()
    {
        WinFormsTestHost.Run(() =>
        {
            var host = new Panel { Width = 320, Height = 180 };
            using var form = WinFormsTestHost.ShowOffscreen(host, 340, 200);

            var handle = ElLoading.Show(host, "第一步");
            Assert.True(ElLoading.IsLoading(host));

            ElLoading.SetText(host, "第二步");
            Assert.Equal("第二步", ElLoading.GetText(host));
            Assert.True(ElLoading.IsLoading(host));
            Assert.False(handle.IsClosed);

            handle.Close();
            Assert.False(ElLoading.IsLoading(host));
        });
    }

    [Fact]
    public void Loading_ShowTwice_ShouldReuseHandleAndUpdateText()
    {
        WinFormsTestHost.Run(() =>
        {
            var host = new Panel { Width = 320, Height = 180 };
            using var form = WinFormsTestHost.ShowOffscreen(host, 340, 200);

            var first = ElLoading.Show(host, "加载中");
            var second = ElLoading.Show(host, "重新加载");
            Assert.Same(first, second);
            Assert.True(ElLoading.IsLoading(host));
            Assert.True(first.IsClosed == false);

            first.Close();
            Assert.True(first.IsClosed);
            Assert.False(ElLoading.IsLoading(host));

            // 关闭后再次 Show 应拿到新句柄
            var third = ElLoading.Show(host);
            Assert.NotSame(first, third);
            Assert.True(ElLoading.IsLoading(host));
            third.Close();
        });
    }

    [Fact]
    public void Loading_HandleClose_ShouldResetAttachedState()
    {
        WinFormsTestHost.Run(() =>
        {
            var host = new Panel { Width = 320, Height = 180 };
            using var form = WinFormsTestHost.ShowOffscreen(host, 340, 200);

            var handle = ElLoading.Show(host, "加载中");
            Assert.True(ElLoading.GetIsLoading(host));

            handle.Close();
            Assert.True(handle.IsClosed);
            Assert.False(ElLoading.GetIsLoading(host));
            Assert.False(ElLoading.IsLoading(host));

            // 句柄幂等关闭
            handle.Close();
            Assert.True(handle.IsClosed);
        });
    }

    [Fact]
    public void Loading_DeferredTarget_ShouldAttachOnParented()
    {
        WinFormsTestHost.Run(() =>
        {
            var host = new Panel { Width = 320, Height = 180 };
            using var form = WinFormsTestHost.ShowOffscreen(host, 340, 200);
            var button = new ElButton { Text = "触发", Width = 100, Height = 32 };

            ElLoading.SetIsLoading(button, true);
            Assert.True(ElLoading.GetIsLoading(button));
            // 尚未加入容器：没有宿主可挂
            Assert.False(ElLoading.IsLoading(button));

            host.Controls.Add(button);
            Assert.True(ElLoading.IsLoading(button));
            Assert.True(ElLoading.IsLoading(host));

            ElLoading.SetIsLoading(button, false);
            Assert.False(ElLoading.IsLoading(host));
            Assert.False(ElLoading.GetIsLoading(button));
        });
    }

    [Fact]
    public void Loading_Hide_ShouldCloseOnlyOwnOverlay()
    {
        WinFormsTestHost.Run(() =>
        {
            var host = new Panel { Width = 320, Height = 180 };
            using var form = WinFormsTestHost.ShowOffscreen(host, 340, 200);

            var handle = ElLoading.Show(host, "加载中");
            Assert.True(ElLoading.IsLoading(host));

            ElLoading.Hide(host);
            Assert.False(ElLoading.IsLoading(host));
            Assert.True(handle.IsClosed);

            // 对从未加载的目标调用 Hide 是安全操作
            ElLoading.Hide(host);
        });
    }

    [Fact]
    public void Loading_ShouldBlockWheel_OnlyForLockedHostHierarchy()
    {
        WinFormsTestHost.Run(() =>
        {
            Assert.False(ElLoading.ShouldBlockWheel(IntPtr.Zero));

            var host = new Panel { Width = 320, Height = 180 };
            var inner = new ElButton { Text = "内部", Width = 80, Height = 32 };
            host.Controls.Add(inner);
            using var form = WinFormsTestHost.ShowOffscreen(host, 340, 200);
            var handle = ElLoading.Show(host, "加载中");
            foreach (Control child in host.Controls)
            {
                _ = child.Handle;
            }

            Assert.True(ElLoading.ShouldBlockWheel(host.Handle));
            Assert.True(ElLoading.ShouldBlockWheel(inner.Handle));

            handle.Close();
            Assert.False(ElLoading.ShouldBlockWheel(host.Handle));
            Assert.False(ElLoading.ShouldBlockWheel(inner.Handle));
        });
    }

    [Fact]
    public void Loading_NullArguments_ShouldThrow()
    {
        WinFormsTestHost.Run(() =>
        {
            Assert.Throws<ArgumentNullException>(() => ElLoading.GetIsLoading(null!));
            Assert.Throws<ArgumentNullException>(() => ElLoading.SetIsLoading(null!, true));
            Assert.Throws<ArgumentNullException>(() => ElLoading.GetText(null!));
            Assert.Throws<ArgumentNullException>(() => ElLoading.SetText(null!, "加载中"));
            Assert.Throws<ArgumentNullException>(() => ElLoading.GetBackground(null!));
            Assert.Throws<ArgumentNullException>(() => ElLoading.SetBackground(null!, Color.Black));
            Assert.Throws<ArgumentNullException>(() => ElLoading.GetCustomClass(null!));
            Assert.Throws<ArgumentNullException>(() => ElLoading.SetCustomClass(null!, "cls"));
            Assert.Throws<ArgumentNullException>(() => ElLoading.GetSpinner(null!));
            Assert.Throws<ArgumentNullException>(() => ElLoading.SetSpinner(null!, null));
            Assert.Throws<ArgumentNullException>(() => ElLoading.GetLockScroll(null!));
            Assert.Throws<ArgumentNullException>(() => ElLoading.SetLockScroll(null!, false));
            Assert.Throws<ArgumentNullException>(() => ElLoading.Show(null!));
            Assert.Throws<ArgumentNullException>(() => ElLoading.Hide(null!));
        });
    }
}
