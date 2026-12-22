using System.Windows.Controls;

namespace ElPlus.Demo.Pages;

public partial class InputPage : UserControl
{
    public InputPage()
    {
        InitializeComponent();
    }

    private void OnNumberValueChanged(object? sender, EventArgs e)
    {
        if (sender is ElInputNumber number && NumberStatusText is not null)
        {
            NumberStatusText.Text = $"当前值：{number.Value?.ToString() ?? "空"}";
        }
    }
}
