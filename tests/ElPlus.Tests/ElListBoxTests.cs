using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;

namespace ElPlus.Tests;

public class ElListBoxTests
{
    [Fact]
    public void Defaults_ShouldBeExpected()
    {
        Wpf.Run(() =>
        {
            var control = new ElListBox();
            Assert.Null(control.Size);
            Assert.Equal("暂无数据", control.EmptyText);
            Assert.True(VirtualizingPanel.GetIsVirtualizing(control));
        });
    }

    [Fact]
    public void Template_ShouldLoad_AndExposeRootPart()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var control = new ElListBox();
            var window = new Window
            {
                Content = control,
                Width = 120,
                Height = 80,
                WindowStyle = WindowStyle.None,
                ShowInTaskbar = false,
                ShowActivated = false,
                Left = -3000,
                Top = -3000,
                WindowStartupLocation = WindowStartupLocation.Manual,
            };
            window.Show();
            Wpf.DoEvents();
            try
            {
                Assert.NotNull(control.Template);
                Assert.IsType<Border>(control.Template!.FindName(ElListBox.PartRoot, control));
                Assert.IsType<TextBlock>(control.Template!.FindName(ElListBox.PartEmpty, control));
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void SizeTrigger_ShouldSwitchItemContainerPaddingTokens()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var control = new ElListBox { ItemsSource = new[] { "A", "B" } };
            var window = Wpf.ShowOffscreen(control, 200, 120);
            try
            {
                Wpf.DoEvents();
                var item = Assert.IsType<ListBoxItem>(control.ItemContainerGenerator.ContainerFromIndex(0));
                var expectedDefault = Assert.IsType<Thickness>(Application.Current.TryFindResource("ElListBoxItemPaddingDefault"));
                Assert.Equal(expectedDefault, item.Padding);

                control.Size = ElSize.Small;
                Wpf.DoEvents();
                item = Assert.IsType<ListBoxItem>(control.ItemContainerGenerator.ContainerFromIndex(0));
                var expectedSmall = Assert.IsType<Thickness>(Application.Current.TryFindResource("ElListBoxItemPaddingSmall"));
                Assert.Equal(expectedSmall, item.Padding);

                control.Size = ElSize.Large;
                Wpf.DoEvents();
                item = Assert.IsType<ListBoxItem>(control.ItemContainerGenerator.ContainerFromIndex(0));
                var expectedLarge = Assert.IsType<Thickness>(Application.Current.TryFindResource("ElListBoxItemPaddingLarge"));
                Assert.Equal(expectedLarge, item.Padding);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void EmptyState_TogglesByItems()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var items = new ObservableCollection<string>();
            var control = new ElListBox { ItemsSource = items };
            var window = new Window { Content = control, Width = 200, Height = 120, ShowInTaskbar = false, ShowActivated = false, Left = -3000, Top = -3000, WindowStyle = WindowStyle.None };
            window.Show();
            Wpf.DoEvents();
            try
            {
                var empty = (TextBlock)control.Template!.FindName(ElListBox.PartEmpty, control);
                Assert.Equal(Visibility.Visible, empty.Visibility);
                items.Add("A");
                Wpf.DoEvents();
                Assert.Equal(Visibility.Collapsed, empty.Visibility);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }
}
