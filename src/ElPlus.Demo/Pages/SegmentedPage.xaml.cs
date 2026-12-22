using System.Windows.Controls;

namespace ElPlus.Demo.Pages;

public partial class SegmentedPage : UserControl
{
    public SegmentedPage()
    {
        InitializeComponent();
    }

    private void OnReportChanged(object sender, SelectionChangedEventArgs e)
    {
        if (SegmentedStatusText is null || ReportSegmented is null)
        {
            return;
        }

        var item = ReportSegmented.SelectedItem as ElSegmentedItem;
        SegmentedStatusText.Text = $"SelectionChanged：当前选中「{item?.Content}」（index {ReportSegmented.SelectedIndex}）";
    }
}
