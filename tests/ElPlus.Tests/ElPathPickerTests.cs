using System.Windows;

namespace ElPlus.Tests;

public class ElPathPickerTests
{
    [Fact]
    public void Defaults_ShouldBeExpected()
    {
        Wpf.Run(() =>
        {
            var control = new ElPathPicker();
            Assert.Equal(string.Empty, control.Path);
            Assert.Equal(ElPathPickerMode.OpenFile, control.Mode);
            Assert.Equal("浏览...", control.ButtonText);
            Assert.Equal("请选择路径", control.Placeholder);
        });
    }

    [Fact]
    public void Template_ShouldLoad_AndExposeParts()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var control = new ElPathPicker();
            var window = new Window { Content = control, Width = 320, Height = 80, WindowStyle = WindowStyle.None, ShowInTaskbar = false, ShowActivated = false, Left = -3000, Top = -3000 };
            window.Show();
            Wpf.DoEvents();
            try
            {
                Assert.NotNull(control.Template);
                Assert.NotNull(control.Template!.FindName(ElPathPicker.PartInput, control));
                Assert.NotNull(control.Template!.FindName(ElPathPicker.PartBrowse, control));
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void Browse_ShouldRespectCancelAndSelectedPathAndDialogService()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var control = new ElPathPicker();
            var window = Wpf.ShowOffscreen(control, 360, 80);
            try
            {
                control.ApplyTemplate();
                Wpf.DoEvents();
                var browse = Assert.IsAssignableFrom<System.Windows.Controls.Primitives.ButtonBase>(
                    control.Template!.FindName(ElPathPicker.PartBrowse, control));
                var changed = new List<string>();
                control.PathChanged += (_, p) => changed.Add(p);

                // 事件取消：不修改路径、不调用注入服务
                var serviceCalls = 0;
                var mode = 0;
                control.DialogService = _ =>
                {
                    serviceCalls++;
                    return "C:\from-service.txt";
                };
                control.PathPicking += (_, e) =>
                {
                    if (mode == 0)
                    {
                        e.Cancel = true;
                    }
                    else if (mode == 1)
                    {
                        e.SelectedPath = "C:\from-event.txt";
                    }
                };
                browse.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent));
                Assert.Empty(changed);
                Assert.Equal(0, serviceCalls);
                Assert.Equal(string.Empty, control.Path);

                // 事件直接提供结果：跳过对话框
                mode = 1;
                browse.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent));
                Assert.Equal(new[] { "C:\from-event.txt" }, changed);
                Assert.Equal(0, serviceCalls);

                // 无事件干预时走注入的 DialogService
                mode = 2;
                browse.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent));
                Assert.Equal(1, serviceCalls);
                Assert.Equal("C:\from-service.txt", control.Path);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void Texts_ShouldFollowLocale()
    {
        Wpf.Run(() =>
        {
            var previous = ElConfig.DefaultLocale;
            try
            {
                ElConfig.DefaultLocale = ElLocale.EnUS;
                var control = new ElPathPicker();
                Assert.Equal("Browse...", control.ButtonText);
                Assert.Equal("Select a path", control.Placeholder);
            }
            finally
            {
                ElConfig.DefaultLocale = previous;
            }
        });
    }
}
