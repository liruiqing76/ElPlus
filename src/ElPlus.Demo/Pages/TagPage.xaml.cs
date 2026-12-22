using System.Windows;
using System.Windows.Controls;

namespace ElPlus.Demo.Pages;

public partial class TagPage : UserControl
{
    public TagPage()
    {
        InitializeComponent();
    }

    private void OnTagClicked(object sender, RoutedEventArgs e)
    {
        if (sender is ElTag tag)
        {
            TagClickStatusText.Text = $"最近点击：{tag.Content}（Type={tag.Type}，Effect={tag.Effect}）";
        }
    }

    private void OnTagClose(object sender, RoutedEventArgs e)
    {
        if (sender is ElTag tag)
        {
            tag.Visibility = Visibility.Collapsed;
            TagCloseStatusText.Text = $"Close 已触发：{tag.Content}（由 Demo 隐藏，控件本身不自动移除）";
        }
    }

    private void OnTagReset(object sender, RoutedEventArgs e)
    {
        foreach (var tag in ClosableDemoPanel.Children.OfType<ElTag>())
        {
            tag.Visibility = Visibility.Visible;
        }

        TagCloseStatusText.Text = "已重置标签";
    }
}
