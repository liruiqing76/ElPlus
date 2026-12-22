using System.Windows;
using System.Windows.Controls;

namespace ElPlus.Demo.Pages;

public partial class CardAlertPage : UserControl
{
    public CardAlertPage()
    {
        InitializeComponent();
    }

    private void OnAlertClose(object sender, RoutedEventArgs e)
    {
        AlertStatusText.Text = "Close 事件已触发：提示条已把自身折叠（Visibility=Collapsed）";
    }

    private void OnResetAlert(object sender, RoutedEventArgs e)
    {
        ClosableAlert.Visibility = Visibility.Visible;
        AlertStatusText.Text = "已恢复提示条（Visibility=Visible）";
    }
}
