using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace ElPlus.Demo.Pages;

public partial class TablePage : UserControl
{
    private static readonly string[] Depts = { "研发", "产品", "设计", "运营", "测试" };
    private static readonly string[] Titles = { "前端工程师", "后端工程师", "产品经理", "交互设计师", "测试工程师" };
    private static readonly string[] Cities = { "上海", "北京", "杭州", "深圳", "成都" };
    private static readonly string[] Statuses = { "在职", "试用", "休假" };

    public ObservableCollection<DemoRow> Rows { get; } = new();

    public TablePage()
    {
        InitializeComponent();
        for (var i = 1; i <= 500; i++)
        {
            Rows.Add(new DemoRow
            {
                Id = i,
                Name = $"用户{i:000}",
                Dept = Depts[i % Depts.Length],
                Title = Titles[i % Titles.Length],
                City = Cities[i % Cities.Length],
                Email = $"user{i:000}@elplus.dev",
                HiredAt = new DateTime(2024, 1, 1).AddDays(i * 3),
                Status = Statuses[i % Statuses.Length],
                Salary = 12000 + (i % 17) * 1500,
            });
        }

        DemoTable.ItemsSource = Rows;
        DemoImage.Source = BuildPreviewImage();
        DemoCollapse.Expand("1");
    }

    /// <summary>截图准备：选中前两行并展开折叠项。</summary>
    public void PrepareTableDemo()
    {
        DemoTable.SelectAll(false);
        if (Rows.Count >= 2)
        {
            DemoTable.SetRowSelected(Rows[0], true);
            DemoTable.SetRowSelected(Rows[1], true);
        }

        DemoCollapse.Expand("1");
    }

    private void OnSelectTwoClick(object sender, RoutedEventArgs e) => PrepareTableDemo();

    private void OnSortSalaryClick(object sender, RoutedEventArgs e)
    {
        var salary = DemoTable.Columns.FirstOrDefault(c => c.BindingPath == "Salary");
        if (salary is not null)
        {
            salary.SortOrder = salary.SortOrder == ElTableSortOrder.Descending
                ? ElTableSortOrder.Ascending
                : ElTableSortOrder.Descending;
        }
    }

    private void OnClearSelectionClick(object sender, RoutedEventArgs e) => DemoTable.ClearSelection();

    private void OnToggleLoadingClick(object sender, RoutedEventArgs e) =>
        DemoTable.IsLoading = !DemoTable.IsLoading;

    private void OnTableSelectionChanged(object? sender, EventArgs e)
    {
        var count = DemoTable.SelectedItems?.Count ?? 0;
        TableStatusText.Text = $"已选 {count} 行 · 点击表头可排序";
    }

    private void OnTableRowClick(object? sender, ElTableRowEventArgs e)
    {
        RowClickText.Text = e.Row is DemoRow row
            ? $"行点击：第 {e.RowIndex} 行 · {row.Name}（{row.Dept} / {row.Title}）"
            : $"行点击：第 {e.RowIndex} 行";
    }

    private void OnTableSortChanged(object? sender, ElTableSortEventArgs e)
    {
        var order = e.Order switch
        {
            ElTableSortOrder.Ascending => "升序",
            ElTableSortOrder.Descending => "降序",
            _ => "取消",
        };
        TableStatusText.Text = $"排序：{e.Column?.EffectiveHeader ?? "无"} {order}";
    }

    private void OnPageChanged(object? sender, int page) =>
        RowClickText.Text = $"分页跳转到第 {page} 页";

    private static ImageSource BuildPreviewImage()
    {
        var palette = ElTheme.Palette;
        var brush = new LinearGradientBrush(palette.PrimaryColor, palette.SuccessColor, 45);
        var group = new DrawingGroup();
        group.Children.Add(new GeometryDrawing(brush, null, new RectangleGeometry(new Rect(0, 0, 320, 180))));
        return new DrawingImage(group);
    }
}

public sealed class DemoRow
{
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public string Dept { get; set; } = string.Empty;

    public string Title { get; set; } = string.Empty;

    public string City { get; set; } = string.Empty;

    public string Email { get; set; } = string.Empty;

    public DateTime HiredAt { get; set; }

    public string Status { get; set; } = string.Empty;

    public int Salary { get; set; }
}
