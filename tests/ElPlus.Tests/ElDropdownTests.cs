using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace ElPlus.Tests;

public class ElDropdownTests
{
    private static List<ElDropdownItem> Items() => new()
    {
        new ElDropdownItem { Text = "新建", Command = "create" },
        new ElDropdownItem { Text = "编辑", Command = "edit", Divided = true },
        new ElDropdownItem { Text = "删除", Command = "delete", Disabled = true },
    };

    private static (OverlayTestHost Host, ElDropdown Dropdown) Create(double left = 100, double top = 100)
    {
        var host = new OverlayTestHost();
        var dropdown = new ElDropdown
        {
            ItemsSource = Items(),
            Content = new Button { Content = "更多操作" },
        };
        Canvas.SetLeft(dropdown, left);
        Canvas.SetTop(dropdown, top);
        host.Root.Children.Add(dropdown);
        host.Pump();
        return (host, dropdown);
    }

    [Fact]
    public void DefaultStyle_AppliesTemplate()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var (host, dropdown) = Create();
            using (host)
            {
                Assert.NotNull(dropdown.Template);
                Assert.NotNull(OverlayTestUtil.FindByName<ContentPresenter>(dropdown, "PART_Content"));
            }
        });
    }

    [Fact]
    public void IsOpen_Controlled_ShowsMenuWithAllItems()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var (host, dropdown) = Create();
            using (host)
            {
                dropdown.IsOpen = true;
                host.Pump();

                var surface = Assert.IsType<Border>(host.OverlayContents.Single());
                var listBox = Assert.IsType<ListBox>(surface.Child);
                Assert.Equal(3, listBox.Items.Count);
                Assert.NotNull(dropdown.Handle);
            }
        });
    }

    [Fact]
    public void Menu_ItemsTextsAreRenderedInOrder()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var (host, dropdown) = Create();
            using (host)
            {
                dropdown.IsOpen = true;
                host.Pump();

                var surface = host.OverlayContents.Single();
                var texts = OverlayTestUtil.Descendants<TextBlock>(surface)
                    .Where(t => t.Text is "新建" or "编辑" or "删除")
                    .Select(t => t.Text)
                    .ToList();
                Assert.Equal(new[] { "新建", "编辑", "删除" }, texts);
            }
        });
    }

    [Fact]
    public void EnterOnSelectedItem_RaisesCommand_AndClosesMenu()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var (host, dropdown) = Create();
            using (host)
            {
                ElDropdownCommandEventArgs? received = null;
                dropdown.Command += (_, e) => received = e;
                dropdown.IsOpen = true;
                host.Pump();

                var surface = host.OverlayContents.Single();
                var listBox = Assert.IsType<ListBox>(Assert.IsType<Border>(surface).Child);
                listBox.SelectedIndex = 1;
                OverlayTestUtil.RaiseKey(listBox, Key.Enter);
                host.Pump();

                Assert.NotNull(received);
                Assert.Equal("edit", received!.Command);
                Assert.Equal("编辑", received.Text);
                Assert.Same(dropdown.ItemsSource!.Cast<ElDropdownItem>().ElementAt(1), received.Item);
                Assert.False(dropdown.IsOpen);
                Assert.Null(dropdown.Handle);
            }
        });
    }

    [Fact]
    public void EnterOnDisabledItem_DoesNotRaiseCommandOrClose()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var (host, dropdown) = Create();
            using (host)
            {
                var fired = 0;
                dropdown.Command += (_, _) => fired++;
                dropdown.IsOpen = true;
                host.Pump();

                var surface = host.OverlayContents.Single();
                var listBox = Assert.IsType<ListBox>(Assert.IsType<Border>(surface).Child);
                listBox.SelectedIndex = 2;
                OverlayTestUtil.RaiseKey(listBox, Key.Enter);
                host.Pump();

                Assert.Equal(0, fired);
                Assert.True(dropdown.IsOpen);
            }
        });
    }

    [Fact]
    public void MouseClickOnItem_RaisesCommandAndClosesMenu()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var (host, dropdown) = Create();
            using (host)
            {
                ElDropdownCommandEventArgs? received = null;
                dropdown.Command += (_, e) => received = e;
                dropdown.IsOpen = true;
                host.Pump();

                var surface = host.OverlayContents.Single();
                var listBox = Assert.IsType<ListBox>(Assert.IsType<Border>(surface).Child);
                var container = Assert.IsType<ListBoxItem>(listBox.ItemContainerGenerator.ContainerFromIndex(0));
                container.RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice, 0, MouseButton.Left)
                {
                    RoutedEvent = UIElement.MouseUpEvent,
                });
                host.Pump();

                Assert.NotNull(received);
                Assert.Equal("create", received!.Command);
                Assert.False(dropdown.IsOpen);
                Assert.Null(dropdown.Handle);
            }
        });
    }

    [Fact]
    public void MouseClickOnDisabledItem_DoesNotRaiseCommandOrClose()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var (host, dropdown) = Create();
            using (host)
            {
                var fired = 0;
                dropdown.Command += (_, _) => fired++;
                dropdown.IsOpen = true;
                host.Pump();

                var surface = host.OverlayContents.Single();
                var listBox = Assert.IsType<ListBox>(Assert.IsType<Border>(surface).Child);
                var container = Assert.IsType<ListBoxItem>(listBox.ItemContainerGenerator.ContainerFromIndex(2));
                container.RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice, 0, MouseButton.Left)
                {
                    RoutedEvent = UIElement.MouseUpEvent,
                });
                host.Pump();

                Assert.Equal(0, fired);
                Assert.True(dropdown.IsOpen);
            }
        });
    }

    [Fact]
    public void ItemsSourceChange_WhileOpen_UpdatesMenuItems()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var (host, dropdown) = Create();
            using (host)
            {
                dropdown.IsOpen = true;
                host.Pump();

                dropdown.ItemsSource = new List<ElDropdownItem>
                {
                    new() { Text = "仅一项", Command = "only" },
                };
                host.Pump();

                var surface = host.OverlayContents.Single();
                var listBox = Assert.IsType<ListBox>(Assert.IsType<Border>(surface).Child);
                Assert.Single(listBox.Items);
            }
        });
    }

    [Fact]
    public void Placement_FlipNearBottomEdge_ResolvesToTopStart()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var host = new OverlayTestHost();
            using (host)
            {
                var dropdown = new ElDropdown
                {
                    ItemsSource = Items(),
                    Content = new Button { Content = "底部" },
                    Placement = OverlayPlacement.BottomStart,
                    IsOpen = true,
                };
                Canvas.SetLeft(dropdown, 350);
                Canvas.SetTop(dropdown, 540);
                host.Root.Children.Add(dropdown);
                host.Pump();

                Assert.NotNull(dropdown.Handle);
                Assert.Equal(OverlayPlacement.TopStart, dropdown.Handle!.ResolvedPlacement);
            }
        });
    }

    [Fact]
    public void Escape_ClosesMenu_AndSyncsIsOpen()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var (host, dropdown) = Create();
            using (host)
            {
                dropdown.IsOpen = true;
                host.Pump();
                host.RaiseEscape();
                host.Pump();

                Assert.Null(dropdown.Handle);
                Assert.False(dropdown.IsOpen);
            }
        });
    }

    [Fact]
    public void Disabled_PreventsOpening()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var (host, dropdown) = Create();
            using (host)
            {
                dropdown.Disabled = true;
                dropdown.IsOpen = true;
                host.Pump();

                Assert.Null(dropdown.Handle);
                Assert.Empty(host.OverlayContents);
            }
        });
    }

    [Fact]
    public void ClickTrigger_TogglesOpenAndClose()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var (host, dropdown) = Create();
            using (host)
            {
                dropdown.Trigger = ElOverlayTrigger.Click;
                dropdown.RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice, 0, MouseButton.Left) { RoutedEvent = UIElement.MouseLeftButtonUpEvent });
                host.Pump();
                Assert.NotNull(dropdown.Handle);

                dropdown.RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice, 0, MouseButton.Left) { RoutedEvent = UIElement.MouseLeftButtonUpEvent });
                host.Pump();
                Assert.Null(dropdown.Handle);
            }
        });
    }

    [Fact]
    public void Unloaded_ClosesMenu()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var (host, dropdown) = Create();
            using (host)
            {
                dropdown.IsOpen = true;
                host.Pump();
                host.Root.Children.Remove(dropdown);
                host.Pump();

                Assert.Null(dropdown.Handle);
                Assert.Empty(host.OverlayContents);
            }
        });
    }
}
