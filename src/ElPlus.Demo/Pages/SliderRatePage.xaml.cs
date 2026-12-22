using System.Windows.Controls;

namespace ElPlus.Demo.Pages;

public partial class SliderRatePage : UserControl
{
    public SliderRatePage()
    {
        InitializeComponent();
    }

    private void OnSliderChanged(object? sender, EventArgs e)
    {
        if (sender is ElSlider slider && SliderText is not null)
        {
            SliderText.Text = $"音量：{slider.Value:0.##}";
        }
    }

    private void OnRateChanged(object? sender, EventArgs e)
    {
        if (sender is ElRate rate && RateText is not null)
        {
            RateText.Text = $"评分：{rate.ScoreText}";
        }
    }
}
