using System.Windows;
using System.Windows.Controls;

namespace ElPlus.Demo.Pages;

public partial class ComponentPage : UserControl
{
    public ComponentPage()
    {
        InitializeComponent();
    }

    private void OnButtonClick(object sender, RoutedEventArgs e)
    {
        if (sender is ElButton button)
        {
            ClickStatusText.Text = $"最近点击：{button.Content}";
        }
    }

    private async void OnLoadDemoClick(object sender, RoutedEventArgs e)
    {
        if (sender is not ElButton button || button.Loading)
        {
            return;
        }

        button.Loading = true;
        try
        {
            await Task.Delay(1200);
        }
        finally
        {
            button.Loading = false;
        }
    }
}
