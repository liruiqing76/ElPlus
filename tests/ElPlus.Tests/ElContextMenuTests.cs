using System.Collections;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace ElPlus.Tests;

public class ElContextMenuTests
{
    private sealed class TestCommand : ICommand
    {
        public object? LastParameter { get; private set; }
        public int ExecuteCount { get; private set; }
        public event EventHandler? CanExecuteChanged { add { } remove { } }
        public bool CanExecute(object? parameter) => true;
        public void Execute(object? parameter)
        {
            ExecuteCount++;
            LastParameter = parameter;
        }
    }

    private static List<ElDropdownItem> Items() => new()
    {
        new ElDropdownItem { Text = "复制", Command = "copy" },
        new ElDropdownItem { Text = "删除", Command = "delete", Divided = true, Disabled = true },
        new ElDropdownItem { Text = "重命名", Command = "rename" },
    };

    [Fact]
    public void AttachedProperties_RoundTrip()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var border = new Border();
            var items = Items();
            var command = new TestCommand();
            ElContextMenu.SetItemsSource(border, items);
            ElContextMenu.SetCommand(border, command);
            ElContextMenu.SetPlacement(border, OverlayPlacement.TopStart);
            ElContextMenu.SetMaxHeight(border, 200);

            Assert.Same(items, ElContextMenu.GetItemsSource(border));
            Assert.Same(command, ElContextMenu.GetCommand(border));
            Assert.Equal(OverlayPlacement.TopStart, ElContextMenu.GetPlacement(border));
            Assert.Equal(200, ElContextMenu.GetMaxHeight(border));
        });
    }

    [Fact]
    public void Show_OpensMenu_AndExecuteCommand()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var host = new OverlayTestHost();
            using (host)
            {
                var target = new Border { Width = 100, Height = 30, Background = System.Windows.Media.Brushes.Transparent };
                Canvas.SetLeft(target, 50);
                Canvas.SetTop(target, 50);
                host.Root.Children.Add(target);
                host.Pump();

                var command = new TestCommand();
                var handle = ElContextMenu.Show(target, Items(), new Point(60, 60), command);
                host.Pump();

                Assert.NotNull(handle);
                Assert.True(handle!.IsOpen);
                var surface = Assert.IsType<Border>(host.OverlayContents.Single());
                var listBox = Assert.IsType<ListBox>(surface.Child);
                Assert.Equal(3, listBox.Items.Count);

                listBox.SelectedIndex = 2;
                OverlayTestUtil.RaiseKey(listBox, Key.Enter);
                host.Pump();

                Assert.Equal(1, command.ExecuteCount);
                var args = Assert.IsType<ElContextMenuClickArgs>(command.LastParameter);
                Assert.Equal("rename", args.Command);
                Assert.Equal("重命名", args.MenuItem?.Text);
                Assert.Null(args.Parameter);
                Assert.False(handle.IsOpen);
            }
        });
    }

    [Fact]
    public void Show_DisabledItem_DoesNotExecute()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var host = new OverlayTestHost();
            using (host)
            {
                var target = new Border { Width = 100, Height = 30, Background = System.Windows.Media.Brushes.Transparent };
                host.Root.Children.Add(target);
                host.Pump();

                var command = new TestCommand();
                var handle = ElContextMenu.Show(target, Items(), new Point(10, 10), command);
                host.Pump();
                var surface = Assert.IsType<Border>(host.OverlayContents.Single());
                var listBox = Assert.IsType<ListBox>(surface.Child);
                listBox.SelectedIndex = 1; // disabled
                OverlayTestUtil.RaiseKey(listBox, Key.Enter);
                host.Pump();

                Assert.Equal(0, command.ExecuteCount);
                Assert.True(handle!.IsOpen);
            }
        });
    }
}
