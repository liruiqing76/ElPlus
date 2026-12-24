using System.Collections;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;

namespace ElPlus.Tests;

public class ElTableTests
{
    private sealed class Row
    {
        public int Id { get; set; }

        public string Name { get; set; } = string.Empty;

        public int Age { get; set; }

        public string Dept { get; set; } = string.Empty;
    }

    private static List<Row> BuildRows(int count) => Enumerable.Range(1, count)
        .Select(i => new Row { Id = i, Name = $"用户{i:0000}", Age = 20 + (i % 30), Dept = i % 2 == 0 ? "研发" : "产品" })
        .ToList();

    private static ElTable CreateTable(IEnumerable<Row> rows, double width = 600, double height = 260)
    {
        var table = new ElTable
        {
            ItemsSource = rows,
            ShowSelection = true,
            EmptyText = "暂无数据",
        };
        table.Columns.Add(new ElTableColumn { Header = "编号", BindingPath = "Id", Width = 80, Sortable = true, Fixed = ElTableColumnFixed.Left });
        table.Columns.Add(new ElTableColumn { Header = "姓名", BindingPath = "Name", Width = 160, Sortable = true });
        table.Columns.Add(new ElTableColumn { Header = "年龄", BindingPath = "Age", Width = 120, Sortable = true });
        table.Columns.Add(new ElTableColumn { Header = "部门", BindingPath = "Dept", Width = 300, Fixed = ElTableColumnFixed.Right });
        return table;
    }

    [Fact]
    public void Defaults_ShouldBeExpected()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var table = new ElTable();
            Assert.Null(table.ItemsSource);
            Assert.False(table.ShowSelection);
            Assert.True(table.AutoSort);
            Assert.False(table.IsLoading);
            Assert.Equal("暂无数据", table.EmptyText);
            Assert.Equal(ElTableSortOrder.None, table.SortOrder);
            Assert.Null(table.SortColumn);
            Assert.Empty(table.Columns);
        });
    }

    [Fact]
    public void Template_ShouldLoadParts()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var table = CreateTable(BuildRows(5));
            var window = Wpf.ShowOffscreen(table, 600, 260);
            try
            {
                Assert.NotNull(table.Template.FindName(ElTable.PartRoot, table));
                Assert.NotNull(table.Template.FindName(ElTable.PartHeaderHost, table));
                Assert.NotNull(table.Template.FindName(ElTable.PartScrollViewer, table));
                Assert.Equal(5, table.RowCount);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void Virtualization_ShouldRealizeOnlyVisibleRows_AndRecycleOnScroll()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var table = CreateTable(BuildRows(10000), 600, 300);
            var window = Wpf.ShowOffscreen(table, 600, 300);
            try
            {
                Wpf.DoEvents();
                var panel = M4TestUtil.FindDescendant<ElTableRowsPanel>(table);
                Assert.NotNull(panel);
                Assert.True(panel!.RealizedCount > 0, "应至少实例化一行");
                Assert.True(panel.RealizedCount < 30, $"只应实例化可视区域附近的行，实际 {panel.RealizedCount}");

                var first = M4TestUtil.FindDescendant<ElTableRow>(panel);
                Assert.NotNull(first);
                panel.SetVerticalOffset(4000);
                Wpf.DoEvents();
                Assert.True(panel.RealizedCount < 30, "滚动后仍应保持少量实例化行");
                Assert.Equal(4000, panel.VerticalOffset);
                Assert.True(panel.RealizedCount <= 30);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void FixedColumns_ShouldStayInPlace_WhileMainLayerTranslates()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var table = CreateTable(BuildRows(20), 500, 260);
            var window = Wpf.ShowOffscreen(table, 500, 260);
            try
            {
                Wpf.DoEvents();
                var panel = M4TestUtil.FindDescendant<ElTableRowsPanel>(table)!;
                panel.SetHorizontalOffset(120);
                Wpf.DoEvents();

                var row = panel.Children.OfType<ElTableRow>().First();
                Assert.Equal(120, row.OffsetX);
                Assert.NotNull(row.MainCanvas);
                var transform = Assert.IsType<TranslateTransform>(row.MainCanvas!.RenderTransform);
                Assert.Equal(-120, transform.X);
                Assert.Equal(Visibility.Visible, row.FixedLeftCanvas!.Visibility);
                Assert.Equal(Visibility.Visible, row.FixedRightCanvas!.Visibility);
                Assert.Equal(128, row.FixedLeftCanvas.Width);
                Assert.Equal(300, row.FixedRightCanvas.Width);

                // 固定列单元格的左偏移不随横向滚动改变
                var leftCell = Assert.IsType<Border>(row.FixedLeftCanvas.Children.Cast<UIElement>().Last());
                Assert.Equal(48, Canvas.GetLeft(leftCell));
                var rightCell = Assert.IsType<Border>(row.FixedRightCanvas.Children.Cast<UIElement>().First());
                Assert.Equal(0, Canvas.GetLeft(rightCell));
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void Selection_ShouldUpdateSelectedItems_AndRaiseEvent()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var rows = BuildRows(5);
            var table = CreateTable(rows);
            var events = 0;
            table.SelectionChanged += (_, _) => events++;
            var window = Wpf.ShowOffscreen(table, 600, 260);
            try
            {
                table.SetRowSelected(rows[1], true);
                Assert.Equal(1, events);
                Assert.NotNull(table.SelectedItems);
                Assert.Single(table.SelectedItems!.Cast<object?>());
                Assert.Same(rows[1], table.SelectedItems.Cast<object?>().First());

                table.SelectAll(true);
                Assert.Equal(5, table.SelectedItems!.Count);
                table.ClearSelection();
                Assert.Empty(table.SelectedItems!.Cast<object?>());
                Assert.Equal(3, events);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void ExternalSelectedItems_ShouldSyncRowState()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var rows = BuildRows(5);
            var table = CreateTable(rows);
            var window = Wpf.ShowOffscreen(table, 600, 260);
            try
            {
                table.SelectedItems = new List<object?> { rows[0], rows[2] };
                Wpf.DoEvents();
                var panel = M4TestUtil.FindDescendant<ElTableRowsPanel>(table)!;
                var selectedRows = panel.Children.OfType<ElTableRow>().Where(r => r.IsSelected).ToList();
                Assert.Equal(2, selectedRows.Count);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void LocalSort_ShouldReorderView_WhenColumnSortOrderChanges()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var rows = BuildRows(5);
            var table = CreateTable(rows);
            var window = Wpf.ShowOffscreen(table, 600, 260);
            try
            {
                var ageColumn = table.Columns.First(c => c.BindingPath == "Age");
                var nameColumn = table.Columns.First(c => c.BindingPath == "Name");
                ageColumn.SortOrder = ElTableSortOrder.Ascending;
                Wpf.DoEvents();
                Assert.Same(ageColumn, table.SortColumn);
                Assert.Equal(ElTableSortOrder.Ascending, table.SortOrder);

                var panel = M4TestUtil.FindDescendant<ElTableRowsPanel>(table)!;
                var firstRow = panel.Children.OfType<ElTableRow>().First();
                var firstItem = (Row)table.GetViewItem(0)!;
                Assert.Equal(rows.Min(r => r.Age), firstItem.Age);

                nameColumn.SortOrder = ElTableSortOrder.Descending;
                Wpf.DoEvents();
                Assert.Same(nameColumn, table.SortColumn);
                Assert.Equal(ElTableSortOrder.None, ageColumn.SortOrder);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void ControlledSort_ShouldNotReorder_WhenAutoSortDisabled()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var rows = BuildRows(5);
            var table = CreateTable(rows);
            table.AutoSort = false;
            var args = new List<ElTableSortEventArgs>();
            table.SortChanged += (_, e) => args.Add(e);
            var window = Wpf.ShowOffscreen(table, 600, 260);
            try
            {
                var ageColumn = table.Columns.First(c => c.BindingPath == "Age");
                ageColumn.SortOrder = ElTableSortOrder.Descending;
                Wpf.DoEvents();
                Assert.Same(rows[0], table.GetViewItem(0));
                Assert.Single(args);
                Assert.Same(ageColumn, args[0].Column);
                Assert.Equal(ElTableSortOrder.Descending, args[0].Order);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void HeaderClick_ShouldCycleSortOrder()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var table = CreateTable(BuildRows(5));
            var window = Wpf.ShowOffscreen(table, 600, 260);
            try
            {
                Wpf.DoEvents();
                var headerHost = Assert.IsType<ContentPresenter>(table.Template.FindName(ElTable.PartHeaderHost, table));
                var headerRow = headerHost.Content is ElTableRow direct
                    ? direct
                    : Assert.IsType<StackPanel>(headerHost.Content).Children.OfType<ElTableRow>().First();
                var cell = headerRow.MainCanvas!.Children.OfType<Border>()
                    .First(b => b.Width == 160);
                cell.RaiseEvent(new System.Windows.Input.MouseButtonEventArgs(
                    System.Windows.Input.Mouse.PrimaryDevice, 0, System.Windows.Input.MouseButton.Left)
                {
                    RoutedEvent = UIElement.MouseLeftButtonDownEvent,
                });
                Wpf.DoEvents();
                Assert.Equal(ElTableSortOrder.Ascending, table.SortOrder);

                cell.RaiseEvent(new System.Windows.Input.MouseButtonEventArgs(
                    System.Windows.Input.Mouse.PrimaryDevice, 0, System.Windows.Input.MouseButton.Left)
                {
                    RoutedEvent = UIElement.MouseLeftButtonDownEvent,
                });
                Wpf.DoEvents();
                Assert.Equal(ElTableSortOrder.Descending, table.SortOrder);

                cell.RaiseEvent(new System.Windows.Input.MouseButtonEventArgs(
                    System.Windows.Input.Mouse.PrimaryDevice, 0, System.Windows.Input.MouseButton.Left)
                {
                    RoutedEvent = UIElement.MouseLeftButtonDownEvent,
                });
                Wpf.DoEvents();
                Assert.Equal(ElTableSortOrder.None, table.SortOrder);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void RowClick_ShouldRaiseEventWithRowData()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var rows = BuildRows(3);
            var table = CreateTable(rows);
            var clicked = new List<ElTableRowEventArgs>();
            table.RowClick += (_, e) => clicked.Add(e);
            var window = Wpf.ShowOffscreen(table, 600, 260);
            try
            {
                Wpf.DoEvents();
                table.RaiseRowClick(1);
                Assert.Single(clicked);
                Assert.Same(rows[1], clicked[0].Row);
                Assert.Equal(1, clicked[0].RowIndex);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void EmptyAndLoading_ShouldToggleOverlayVisibility()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var table = CreateTable(new List<Row>());
            var window = Wpf.ShowOffscreen(table, 600, 260);
            try
            {
                var empty = Assert.IsType<Border>(table.Template.FindName(ElTable.PartEmpty, table));
                var loading = Assert.IsType<Border>(table.Template.FindName(ElTable.PartLoading, table));
                Assert.Equal(Visibility.Visible, empty.Visibility);
                Assert.Equal(Visibility.Collapsed, loading.Visibility);

                table.IsLoading = true;
                Wpf.DoEvents();
                Assert.Equal(Visibility.Visible, loading.Visibility);
                Assert.Equal(Visibility.Collapsed, empty.Visibility);

                table.IsLoading = false;
                table.ItemsSource = BuildRows(2);
                Wpf.DoEvents();
                Assert.Equal(Visibility.Collapsed, empty.Visibility);
                Assert.Equal(2, table.RowCount);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void CustomCellTemplate_ShouldRenderContent()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var rows = BuildRows(2);
            var table = new ElTable { ItemsSource = rows };
            var template = new DataTemplate();
            template.VisualTree = new FrameworkElementFactory(typeof(TextBlock));
            template.VisualTree.SetBinding(TextBlock.TextProperty, new System.Windows.Data.Binding("Name"));
            table.Columns.Add(new ElTableColumn { Header = "自定义", BindingPath = "Name", Width = 150, CellTemplate = template });
            var window = Wpf.ShowOffscreen(table, 400, 200);
            try
            {
                Wpf.DoEvents();
                var panel = M4TestUtil.FindDescendant<ElTableRowsPanel>(table)!;
                var row = panel.Children.OfType<ElTableRow>().First();
                var cell = row.MainCanvas!.Children.OfType<Border>().First();
                Assert.IsType<ContentPresenter>(cell.Child);
                Assert.Same(rows[0], ((ContentPresenter)cell.Child).Content);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void Size_ShouldChangeRowHeight_FromSizeScope()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var table = CreateTable(BuildRows(3));
            var host = new StackPanel { Children = { table } };
            ElSizeScope.SetSize(host, ElSize.Small);
            var window = Wpf.ShowOffscreen(host, 600, 260);
            try
            {
                Wpf.DoEvents();
                var panel = M4TestUtil.FindDescendant<ElTableRowsPanel>(table)!;
                var row = panel.Children.OfType<ElTableRow>().First();
                Assert.Equal(32, row.Height);
                Assert.Equal(ElSize.Small, ElSizeScope.GetEffectiveSize(table));

                ElSizeScope.SetSize(host, ElSize.Large);
                Wpf.DoEvents();
                var rowAfter = panel.Children.OfType<ElTableRow>().First();
                Assert.Equal(48, rowAfter.Height);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void CellForeground_ShouldFollowThemeSwitch()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var app = Application.Current!;
            var table = CreateTable(BuildRows(2));
            var window = Wpf.ShowOffscreen(table, 600, 260);
            try
            {
                Wpf.DoEvents();
                var panel = M4TestUtil.FindDescendant<ElTableRowsPanel>(table)!;
                var row = panel.Children.OfType<ElTableRow>().First();
                var cell = row.MainCanvas!.Children.OfType<Border>().First();
                var text = Assert.IsType<TextBlock>(cell.Child);
                var lightColor = ((SolidColorBrush)text.Foreground).Color;

                ElTheme.SetMode(ElThemeMode.Dark);
                Wpf.DoEvents();
                var darkColor = ((SolidColorBrush)text.Foreground).Color;
                Assert.NotEqual(lightColor, darkColor);
            }
            finally
            {
                window.Close();
                ElTheme.Apply(app, ElThemeMode.Light, ElPalette.DefaultPrimary);
                Wpf.DoEvents();
            }
        });
    }
}
