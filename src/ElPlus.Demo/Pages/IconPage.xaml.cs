using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using ElPlus.Icons;

namespace ElPlus.Demo.Pages;

public partial class IconPage : UserControl
{
    private readonly List<IconItem> _all;

    public IconPage()
    {
        _all = ElIcons.Names.Select(name => new IconItem(name, ElIcons.ByName[name])).ToList();
        InitializeComponent();
        IconList.ItemsSource = _all;
        CountText.Text = $"共 {_all.Count} 个图标 · 点击单元格复制名称";
    }

    private void OnSearchChanged(object sender, TextChangedEventArgs e)
    {
        if (SearchPlaceholder is null)
        {
            return;
        }

        SearchPlaceholder.Visibility = string.IsNullOrEmpty(SearchBox.Text) ? Visibility.Visible : Visibility.Collapsed;
        var query = SearchBox.Text.Trim();
        if (query.Length == 0)
        {
            IconList.ItemsSource = _all;
            CountText.Text = $"共 {_all.Count} 个图标 · 点击单元格复制名称";
            return;
        }

        var filtered = _all.Where(item => item.Name.Contains(query, StringComparison.OrdinalIgnoreCase)).ToList();
        IconList.ItemsSource = filtered;
        CountText.Text = $"匹配 {filtered.Count} / {_all.Count} 个图标";
    }

    private void OnIconClick(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { DataContext: IconItem item })
        {
            return;
        }

        try
        {
            Clipboard.SetText(item.Name);
            CopyStatus.Text = $"已复制 {item.Name}";
        }
        catch (Exception)
        {
            CopyStatus.Text = "剪贴板不可用";
        }
    }

    public sealed record IconItem(string Name, Geometry Data);
}
