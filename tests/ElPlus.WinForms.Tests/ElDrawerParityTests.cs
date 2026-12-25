namespace ElPlus.WinForms.Tests;

/// <summary>
/// <see cref="ElDrawerOptions"/> / <see cref="DrawerForm"/> 与 WPF <see cref="ElPlus.Wpf.ElDrawer"/> 对齐的测试：
/// 标题栏开关、底部区、关闭图标、Esc / 遮罩关闭、异步关闭确认、延迟回调与销毁策略。
/// </summary>
public class ElDrawerParityTests
{
    [Fact]
    public void Options_ShouldMatchElementPlusDefaults()
    {
        WinFormsTestHost.Run(() =>
        {
            var options = new ElDrawerOptions();
            Assert.Equal(string.Empty, options.Title);
            Assert.Equal(ElDrawerDirection.Right, options.Direction);
            Assert.Equal(360, options.Size);
            Assert.True(options.ShowClose);
            Assert.True(options.CloseOnPressEscape);
            Assert.True(options.CloseOnClickModal);
            Assert.True(options.WithHeader);
            Assert.Null(options.Header);
            Assert.Null(options.Footer);
            Assert.Equal("×", options.CloseIcon);
            Assert.True(options.Modal);
            Assert.Null(options.BeforeClose);
            Assert.False(options.DestroyOnClose);
            Assert.Equal(0d, options.OpenDelay);
            Assert.Equal(0d, options.CloseDelay);
            Assert.False(options.Resizable);
            Assert.True(options.LockScroll);
            Assert.False(options.AppendToBody);
            Assert.Null(options.ModalClass);
            Assert.Null(options.HeaderClass);
            Assert.Null(options.BodyClass);
            Assert.Null(options.FooterClass);
            Assert.Null(options.Opened);
            Assert.Null(options.Closed);
        });
    }

    [Fact]
    public void CloseOnPressEscape_ShouldMirrorCloseOnEsc()
    {
        WinFormsTestHost.Run(() =>
        {
            var options = new ElDrawerOptions();
            options.CloseOnPressEscape = false;
            Assert.False(options.CloseOnEsc);

            options.CloseOnEsc = true;
            Assert.True(options.CloseOnPressEscape);
        });
    }

    [Fact]
    public void DrawerForm_ShouldExposeContentAndOpenState()
    {
        WinFormsTestHost.Run(() =>
        {
            var content = new Panel { Width = 100 };
            using var form = new DrawerForm(new ElDrawerOptions { Title = "标题", ContentFactory = () => content });
            Assert.Same(content, form.Content);
            Assert.False(form.IsOpen);

            var owner = new Form { Width = 400, Height = 300, StartPosition = FormStartPosition.Manual };
            form.Show(owner);
            WinFormsTestHost.DoEvents();
            Assert.True(form.IsOpen);

            form.Close();
            owner.Dispose();
        });
    }

    [Fact]
    public void OpenedAndClosed_ShouldFireInOrder()
    {
        WinFormsTestHost.Run(() =>
        {
            var calls = new List<string>();
            var options = new ElDrawerOptions
            {
                Title = "回调",
                Opened = () => calls.Add("opened"),
                Closed = () => calls.Add("closed"),
            };
            var owner = new Form { Width = 400, Height = 300, StartPosition = FormStartPosition.Manual };
            using var form = new DrawerForm(options);
            form.Show(owner);
            WinFormsTestHost.DoEvents();
            Assert.Equal(new[] { "opened" }, calls);

            form.Close();
            WinFormsTestHost.DoEvents();
            Assert.Equal(new[] { "opened", "closed" }, calls);
            owner.Dispose();
        });
    }

    [Fact]
    public void BeforeClose_ShouldVetoClose()
    {
        WinFormsTestHost.Run(() =>
        {
            var owner = new Form { Width = 400, Height = 300, StartPosition = FormStartPosition.Manual };
            using var form = new DrawerForm(new ElDrawerOptions
            {
                Title = "确认",
                BeforeClose = () => Task.FromResult(false),
            });
            form.Show(owner);
            WinFormsTestHost.DoEvents();

            form.CloseWith(true);
            WinFormsTestHost.DoEvents();
            WinFormsTestHost.DoEvents();
            Assert.False(form.IsDisposed);
            Assert.False(form.Confirmed);

            form.Close();
            owner.Dispose();
        });
    }

    [Fact]
    public void BeforeClose_ShouldAllowClose()
    {
        WinFormsTestHost.Run(() =>
        {
            var owner = new Form { Width = 400, Height = 300, StartPosition = FormStartPosition.Manual };
            using var form = new DrawerForm(new ElDrawerOptions
            {
                Title = "确认",
                Modal = false,
                BeforeClose = () => Task.FromResult(true),
            });
            form.Show(owner);
            WinFormsTestHost.DoEvents();

            form.CloseWith(true);
            for (var i = 0; i < 8 && !form.IsDisposed; i++)
            {
                WinFormsTestHost.DoEvents();
            }

            Assert.True(form.Confirmed);
            owner.Dispose();
        });
    }

    [Fact]
    public void Footer_ShouldBeDockedIntoContent()
    {
        WinFormsTestHost.Run(() =>
        {
            var footer = new Panel();
            using var form = new DrawerForm(new ElDrawerOptions { Title = "底部", Footer = footer });
            Assert.Contains(footer, form.Content!.Parent!.Controls.Cast<Control>());
        });
    }

    [Fact]
    public void DestroyOnClose_ShouldDisposeContent()
    {
        WinFormsTestHost.Run(() =>
        {
            var content = new Panel();
            var options = new ElDrawerOptions { Title = "销毁", DestroyOnClose = true, ContentFactory = () => content };
            var owner = new Form { Width = 400, Height = 300, StartPosition = FormStartPosition.Manual };
            var form = new DrawerForm(options);
            form.Show(owner);
            WinFormsTestHost.DoEvents();
            form.Close();
            WinFormsTestHost.DoEvents();
            Assert.True(content.IsDisposed);
            form.Dispose();
            owner.Dispose();
        });
    }
}
