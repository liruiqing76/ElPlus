using System.Windows;
using System.Windows.Controls;

namespace ElPlus.Demo.Pages;

public partial class CompositePage : UserControl
{
    public CompositePage()
    {
        InitializeComponent();
    }

    private void OnStart(object sender, RoutedEventArgs e)
    {
        ScanProgress.Percentage = 100;
        ScanProgress.Status = ElProgressStatus.Success;
        ScanStatusText.Text = "扫描完成：发现可释放 3.2 GB，待确认 18 项";
    }

    private void OnReset(object sender, RoutedEventArgs e)
    {
        ScanProgress.Percentage = 0;
        ScanProgress.Status = ElProgressStatus.None;
        ScanStatusText.Text = "尚未开始扫描";
    }

    private void OnCancel(object sender, RoutedEventArgs e)
    {
        ScanStatusText.Text = "已取消：可稍后从任务列表恢复";
    }
}
