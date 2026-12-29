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
}
