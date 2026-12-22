using System.Windows;
using System.Windows.Controls;

namespace ElPlus.Demo.Pages;

public partial class LinkPage : UserControl
{
    public LinkPage()
    {
        InitializeComponent();
    }

    private void OnLinkClick(object sender, RoutedEventArgs e)
    {
        if (sender is ElLink link)
        {
            LinkClickStatusText.Text = $"最近点击：{link.Content}（Type={link.Type}，Underline={link.Underline}）";
        }
    }

    private void OnLinkNavigate(object sender, RoutedEventArgs e)
    {
        if (sender is ElLink link)
        {
            LinkNavigateStatusText.Text = $"RequestNavigate：{link.Href}（由宿主决定如何打开，控件不启动浏览器）";
        }
    }
}
