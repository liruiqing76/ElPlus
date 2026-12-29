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
}
