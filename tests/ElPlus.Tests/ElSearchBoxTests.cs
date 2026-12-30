using System.Windows;
using System.Windows.Input;

namespace ElPlus.Tests;

public class ElSearchBoxTests
{
    private sealed class Cmd : ICommand
    {
        public int Count; public object? Param;
        public event EventHandler? CanExecuteChanged { add { } remove { } }
        public bool CanExecute(object? parameter) => true;
        public void Execute(object? parameter) { Count++; Param = parameter; }
    }

    [Fact]
    public void Defaults_ShouldBeExpected()
    {
        Wpf.Run(() =>
        {
            var c = new ElSearchBox();
            Assert.Equal(string.Empty, c.Text);
            Assert.Equal("搜索", c.Placeholder);
            Assert.True(c.Clearable);
            Assert.True(c.SearchOnEnter);
        });
    }

    [Fact]
    public void RaiseSearch_ShouldInvokeEventAndCommand()
    {
        Wpf.Run(() =>
        {
            var c = new ElSearchBox { Text = "abc" };
            var cmd = new Cmd();
            c.SearchCommand = cmd;
            string? text = null;
            c.Search += (_, t) => text = t;
            c.RaiseSearch();
            Assert.Equal("abc", text);
            Assert.Equal(1, cmd.Count);
            Assert.Equal("abc", cmd.Param);
        });
    }

    [Fact]
    public void Unloaded_ShouldStopPendingDebounceTimer()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var searched = 0;
            var c = new ElSearchBox
            {
                SearchOnTextChanged = true,
                DebounceMilliseconds = 100,
            };
            c.Search += (_, _) => searched++;
            var window = Wpf.ShowOffscreen(c, 260, 60);
            try
            {
                Wpf.DoEvents();
                c.Text = "关键词";
                // 防抖计时器已启动，但窗口在到期前关闭，Unloaded 应停止计时器
                window.Close();
                Wpf.DoEvents();
                M4TestUtil.PumpFor(260);
                Assert.Equal(0, searched);
            }
            finally
            {
                if (window.IsVisible)
                {
                    window.Close();
                }

                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void Placeholder_ShouldFollowLocale()
    {
        Wpf.Run(() =>
        {
            var previous = ElConfig.DefaultLocale;
            try
            {
                ElConfig.DefaultLocale = ElLocale.EnUS;
                var c = new ElSearchBox();
                Assert.Equal("Search", c.Placeholder);
            }
            finally
            {
                ElConfig.DefaultLocale = previous;
            }
        });
    }
}
