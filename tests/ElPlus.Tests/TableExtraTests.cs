using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using ElPlus.Icons;

namespace ElPlus.Tests;

/// <summary>ElTable 补充能力（当前行 / 事件 / 默认排序 / 默认展开 / 滚动）测试。</summary>
public class TableExtraTests
{
    private sealed class Row
    {
        public int Id { get; set; }

        public string Name { get; set; } = string.Empty;

        public int Age { get; set; }

        public List<Row> Children { get; } = new();

        public bool HasChildren { get; set; }
    }

    private static void WithWindow(UIElement content, Action<Window> assert, double width = 420, double height = 260)
    {
        var window = Wpf.ShowOffscreen(content, width, height);
        try
        {
            assert(window);
        }
        finally
        {
            window.Close();
            Wpf.DoEvents();
        }
    }

    [Fact]
    public void Table_CurrentRow_Api_Key_And_Events_ShouldWork()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var rows = new List<Row>
            {
                new() { Id = 1, Name = "甲", Age = 30 },
                new() { Id = 2, Name = "乙", Age = 20 },
            };
            var table = new ElTable
            {
                ItemsSource = rows,
                RowKey = "Id",
                HighlightCurrentRow = true,
                ShowSelection = true,
            };
            table.Columns.Add(new ElTableColumn { Header = "姓名", BindingPath = "Name", Width = 100 });
            table.Columns.Add(new ElTableColumn { Header = "年龄", BindingPath = "Age", Width = 80 });

            var currentChanges = new List<object?>();
            var selectEvents = new List<ElTableSelectionEventArgs>();
            var selectAllEvents = new List<ElTableSelectionEventArgs>();
            var expandEvents = new List<object?>();
            table.CurrentChanged += (_, e) => currentChanges.Add(e.Row);
            table.Select += (_, e) => selectEvents.Add(e);
            table.SelectAllChanged += (_, e) => selectAllEvents.Add(e);
            table.ExpandChanged += (_, e) => expandEvents.Add(e.Row);

            WithWindow(table, _ =>
            {
                table.SetCurrentRow(rows[1]);
                Assert.Same(rows[1], table.CurrentRow);
                Assert.Equal(2, table.CurrentRowKey);
                Assert.Equal(new object?[] { rows[1] }, currentChanges);
                var dataRows = M4TestUtil.FindDescendants<ElTableRow>(table)
                    .Where(row => !row.IsHeader && !row.IsSummary && row.IsVisible)
                    .ToList();
                Assert.Contains(dataRows, row => row.IsCurrent);

                table.CurrentRowKey = 1;
                Assert.Same(rows[0], table.CurrentRow);
                Assert.Equal(2, currentChanges.Count);

                table.SetRowSelected(rows[0], true);
                Assert.Single(selectEvents);
                Assert.Same(rows[0], selectEvents[0].Row);
                Assert.True(selectEvents[0].IsSelected);
                Assert.Equal(new object?[] { rows[0] }, table.GetSelectionRows());

                table.SelectAll(true);
                Assert.Single(selectAllEvents);
                Assert.True(selectAllEvents[0].IsAllSelected);
                Assert.Equal(2, table.GetSelectionRows().Count);

                table.SetRowExpanded(rows[0], true);
                Assert.Contains(rows[0], expandEvents);
                table.SetRowExpanded(rows[0], false);
                table.DoLayout();
                table.ScrollTo(1);
                table.SetScrollTop(0);
                table.SetScrollLeft(0);
            });
        });
    }

    [Fact]
    public void Table_DefaultSort_ShouldApplyWhenColumnsAdded()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var rows = new List<Row>
            {
                new() { Id = 1, Name = "甲", Age = 30 },
                new() { Id = 2, Name = "乙", Age = 20 },
            };
            var table = new ElTable
            {
                ItemsSource = rows,
                DefaultSort = new ElTableSortOption { Prop = "Age", Order = ElTableSortOrder.Descending },
            };
            var sorts = new List<ElTableSortEventArgs>();
            table.SortChanged += (_, e) => sorts.Add(e);
            table.Columns.Add(new ElTableColumn { Header = "姓名", BindingPath = "Name", Width = 100, Sortable = true });
            table.Columns.Add(new ElTableColumn { Header = "年龄", BindingPath = "Age", Width = 80, Sortable = true });

            Assert.Equal("Age", table.SortColumn?.BindingPath);
            Assert.Equal(ElTableSortOrder.Descending, table.SortOrder);
            Assert.Single(sorts);

            table.ClearSort();
            Assert.Null(table.SortColumn);
        });
    }

    [Fact]
    public void Table_DefaultExpandAll_And_ExpandRowKeys_ShouldExpandRows()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var parent = new Row { Id = 1, Name = "父", Age = 10 };
            var child = new Row { Id = 2, Name = "子", Age = 5 };
            parent.Children.Add(child);
            var treeTable = new ElTable
            {
                ItemsSource = new[] { parent },
                RowKey = "Id",
                TreeProps = new ElTableTreeProps(),
                DefaultExpandAll = true,
            };
            treeTable.Columns.Add(new ElTableColumn { Header = "姓名", BindingPath = "Name", Width = 120 });
            Assert.Equal(2, treeTable.RowCount);

            var expandTable = new ElTable
            {
                ItemsSource = new[]
                {
                    new Row { Id = 1, Name = "甲" },
                    new Row { Id = 2, Name = "乙" },
                },
                RowKey = "Id",
                ExpandRowKeys = new object[] { 2 },
            };
            expandTable.Columns.Add(new ElTableColumn { Type = ElTableColumnType.Expand, Width = 40 });
            expandTable.Columns.Add(new ElTableColumn { Header = "姓名", BindingPath = "Name", Width = 120 });
            WithWindow(expandTable, _ =>
            {
                var rows = M4TestUtil.FindDescendants<ElTableRow>(expandTable)
                    .Where(row => !row.IsHeader && !row.IsSummary && row.IsVisible)
                    .ToList();
                Assert.Contains(rows, row => row.IsExpanded);
            });
        });
    }

    [Fact]
    public void Table_IndexColumn_ShowHeader_And_LazyLoad_ShouldWork()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var rows = new List<Row>
            {
                new() { Id = 1, Name = "甲", Age = 30 },
                new() { Id = 2, Name = "乙", Age = 20 },
            };
            var table = new ElTable { ItemsSource = rows, ShowHeader = false };
            table.Columns.Add(new ElTableColumn { Type = ElTableColumnType.Index, Header = "序号", Width = 60, Index = 1 });
            table.Columns.Add(new ElTableColumn { Header = "姓名", BindingPath = "Name", Width = 120 });
            WithWindow(table, _ =>
            {
                var headerBorder = table.Template.FindName("PART_HeaderBorder", table) as Border;
                Assert.NotNull(headerBorder);
                Assert.Equal(Visibility.Collapsed, headerBorder!.Visibility);

                var texts = M4TestUtil.FindDescendants<TextBlock>(table).Select(text => text.Text).ToList();
                Assert.Contains("1", texts);
                Assert.Contains("2", texts);
            });

            var parent = new Row { Id = 10, Name = "父", Age = 40, HasChildren = true };
            var lazyTable = new ElTable
            {
                ItemsSource = new[] { parent },
                RowKey = "Id",
                TreeProps = new ElTableTreeProps(),
                Lazy = true,
                Load = async item =>
                {
                    await Task.Yield();
                    var row = (Row)item;
                    row.Children.Add(new Row { Id = 11, Name = "子", Age = 18 });
                    row.HasChildren = false;
                },
            };
            lazyTable.Columns.Add(new ElTableColumn { Header = "姓名", BindingPath = "Name", Width = 120 });
            WithWindow(lazyTable, _ =>
            {
                var icon = M4TestUtil.FindDescendants<System.Windows.Shapes.Path>(lazyTable)
                    .FirstOrDefault(path => path.Name == "TreeExpandIcon");
                Assert.NotNull(icon);
                icon!.RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice, 0, MouseButton.Left)
                {
                    RoutedEvent = Mouse.PreviewMouseDownEvent,
                });
                M4TestUtil.WaitFor(() => lazyTable.RowCount == 2);
                Assert.Equal(2, lazyTable.RowCount);
                Assert.Equal("子", parent.Children[0].Name);
            });
        });
    }

    [Fact]
    public void Table_MultiLevelHeader_EmptyAppend_And_ColumnVisibility_ShouldWork()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var rows = new List<Row>
            {
                new() { Id = 1, Name = "甲", Age = 30 },
                new() { Id = 2, Name = "乙", Age = 20 },
            };
            var table = new ElTable { ItemsSource = rows };
            var info = new ElTableColumn { Header = "基本信息" };
            var nameColumn = new ElTableColumn { Header = "姓名", BindingPath = "Name", Width = 100 };
            var ageColumn = new ElTableColumn { Header = "年龄", BindingPath = "Age", Width = 80 };
            info.Children.Add(nameColumn);
            info.Children.Add(ageColumn);
            table.Columns.Add(info);
            table.Columns.Add(new ElTableColumn { Header = "编号", BindingPath = "Id", Width = 60 });

            WithWindow(table, _ =>
            {
                var headers = M4TestUtil.FindDescendants<ElTableRow>(table).Where(row => row.IsHeader).ToList();
                Assert.Equal(2, headers.Count);
                var texts = M4TestUtil.FindDescendants<TextBlock>(table).Select(text => text.Text).ToList();
                Assert.Contains("基本信息", texts);
                Assert.Contains("姓名", texts);
                Assert.Contains("年龄", texts);
                Assert.Equal(3, table.GetVisibleColumns().Count);

                table.SetColumnVisible(ageColumn, false);
                Wpf.DoEvents();
                Assert.Equal(2, table.GetVisibleColumns().Count);
                Assert.DoesNotContain(ageColumn, table.GetVisibleColumns());
            });

            var empty = new ElTable
            {
                ItemsSource = Array.Empty<Row>(),
                EmptyContent = "自定义空态",
                AppendContent = "追加内容",
            };
            empty.Columns.Add(new ElTableColumn { Header = "姓名", BindingPath = "Name", Width = 100 });
            WithWindow(empty, _ =>
            {
                var emptyBorder = empty.Template.FindName(ElTable.PartEmpty, empty) as Border;
                Assert.NotNull(emptyBorder);
                Assert.Equal(Visibility.Visible, emptyBorder!.Visibility);
                var emptyContent = empty.Template.FindName("PART_EmptyContent", empty) as ContentPresenter;
                Assert.NotNull(emptyContent);
                Assert.Equal(Visibility.Visible, emptyContent!.Visibility);
                Assert.Equal("自定义空态", emptyContent.Content);
                var append = empty.Template.FindName("PART_AppendHost", empty) as ContentPresenter;
                Assert.NotNull(append);
                Assert.Equal(Visibility.Visible, append!.Visibility);
                Assert.Equal("追加内容", append.Content);
            });
        });
    }

    [Fact]
    public void Table_FilterPopup_ShouldApplyFilteredValue()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var rows = new List<Row>
            {
                new() { Id = 1, Name = "甲", Age = 30 },
                new() { Id = 2, Name = "乙", Age = 20 },
            };
            using var host = new OverlayTestHost();
            var table = new ElTable { ItemsSource = rows, Width = 320, Height = 200 };
            var nameColumn = new ElTableColumn
            {
                Header = "姓名",
                BindingPath = "Name",
                Width = 140,
                Filters = new object[] { "甲", "乙" },
            };
            table.Columns.Add(nameColumn);
            host.Root.Children.Add(table);
            host.Pump();
            Wpf.DoEvents();

            var filterIcon = M4TestUtil.FindDescendants<System.Windows.Shapes.Path>(table)
                .FirstOrDefault(path => ReferenceEquals(path.Data, ElIcons.Filter));
            Assert.NotNull(filterIcon);
            filterIcon!.RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice, 0, MouseButton.Left)
            {
                RoutedEvent = UIElement.MouseLeftButtonDownEvent,
            });
            host.Pump();
            Assert.Equal(1, OverlayManager.GetOpenCount(host.Window));

            var popup = host.OverlayContents.Single();
            Assert.Equal("ElTableFilterPopup", popup.Tag);
            var checks = M4TestUtil.FindDescendants<ElCheckbox>(popup).ToList();
            Assert.Equal(2, checks.Count);
            checks[1].IsChecked = false;
            var confirm = M4TestUtil.FindDescendants<ElButton>(popup).First(button => Equals(button.Content, "确定"));
            confirm.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent));
            host.Pump();
            Assert.NotNull(nameColumn.FilteredValue);
            Assert.Single(nameColumn.FilteredValue!.Cast<object?>());
            Assert.Equal("甲", nameColumn.FilteredValue[0]);
            Assert.Equal(1, table.RowCount);
        });
    }

    [Fact]
    public void Table_ClickAndContextEvents_ShouldFire()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var rows = new List<Row> { new() { Id = 1, Name = "甲", Age = 30 } };
            var table = new ElTable { ItemsSource = rows };
            table.Columns.Add(new ElTableColumn { Header = "姓名", BindingPath = "Name", Width = 120 });

            var cellClicks = 0;
            var rowClicks = 0;
            var doubleClicks = 0;
            var contextMenus = 0;
            table.CellClick += (_, _) => cellClicks++;
            table.RowClick += (_, _) => rowClicks++;
            table.RowDoubleClick += (_, _) => doubleClicks++;
            table.CellDoubleClick += (_, _) => doubleClicks++;
            table.RowContextMenu += (_, _) => contextMenus++;
            table.CellContextMenu += (_, _) => contextMenus++;

            WithWindow(table, _ =>
            {
                var row = M4TestUtil.FindDescendants<ElTableRow>(table)
                    .FirstOrDefault(item => !item.IsHeader && !item.IsSummary && item.IsVisible);
                Assert.NotNull(row);
                row!.RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice, 0, MouseButton.Left)
                {
                    RoutedEvent = UIElement.MouseLeftButtonUpEvent,
                });
                Assert.Equal(1, rowClicks);
                Assert.Equal(1, cellClicks);

                row.RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice, 0, MouseButton.Left)
                {
                    RoutedEvent = Control.MouseDoubleClickEvent,
                });
                Assert.Equal(2, doubleClicks);

                row.RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice, 0, MouseButton.Right)
                {
                    RoutedEvent = UIElement.MouseRightButtonUpEvent,
                });
                Assert.Equal(2, contextMenus);
            });
        });
    }
}
