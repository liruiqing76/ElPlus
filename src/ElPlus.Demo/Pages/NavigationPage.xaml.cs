using System.Windows;
using System.Windows.Controls;

namespace ElPlus.Demo.Pages;

public partial class NavigationPage : UserControl
{
    public NavigationPage()
    {
        InitializeComponent();
        VerticalMenu.SelectionChanged += (_, _) => UpdateMenuStatus();
        CollapsedMenu.SelectionChanged += (_, _) => UpdateMenuStatus();
        HorizontalMenu.SelectionChanged += (_, _) => UpdateMenuStatus();
        DemoSteps.Active = 1;
        UpdateStepsStatus();
    }

    /// <summary>截图准备：展开菜单子项、切换卡片标签并定位轮播。</summary>
    public void PrepareNavigationDemo()
    {
        if (VerticalMenu.Items.Count > 1 && VerticalMenu.Items[1] is ElSubMenu sub)
        {
            sub.IsExpanded = true;
        }

        CardTabs.SelectedName = "tab2";
        DemoCarousel.GoTo(1);
    }

    private void UpdateMenuStatus()
    {
        var name = VerticalMenu.SelectedName ?? CollapsedMenu.SelectedName ?? HorizontalMenu.SelectedName;
        MenuStatusText.Text = $"当前选中：{name}";
    }

    private void UpdateStepsStatus()
    {
        StepsStatusText.Text = $"当前步骤：{DemoSteps.Active + 1} / {DemoSteps.Items.Count}";
    }

    private void OnBreadcrumbClick(object? sender, ElBreadcrumbItem item) =>
        StepsStatusText.Text = $"面包屑点击：{item.Content} → {item.To ?? "（无跳转）"}";

    private void OnStepsPrevClick(object sender, RoutedEventArgs e)
    {
        if (DemoSteps.Active > 0)
        {
            DemoSteps.Active--;
            UpdateStepsStatus();
        }
    }

    private void OnStepsNextClick(object sender, RoutedEventArgs e)
    {
        if (DemoSteps.Active < DemoSteps.Items.Count - 1)
        {
            DemoSteps.Active++;
            UpdateStepsStatus();
        }
    }
}
