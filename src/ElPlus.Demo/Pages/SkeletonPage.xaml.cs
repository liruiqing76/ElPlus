using System.Windows;
using System.Windows.Controls;

namespace ElPlus.Demo.Pages;

public partial class SkeletonPage : UserControl
{
    public SkeletonPage()
    {
        InitializeComponent();
    }

    private void OnToggleLoading(object sender, RoutedEventArgs e)
    {
        LoadingSkeleton.Loading = !LoadingSkeleton.Loading;
        LoadingStateText.Text = LoadingSkeleton.Loading
            ? "Loading=True：显示 3 条占位线"
            : "Loading=False：占位线收起（此块 Content 为空，所以留白）";
    }
}
