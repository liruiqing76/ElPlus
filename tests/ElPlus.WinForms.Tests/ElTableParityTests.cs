using System;
using System.Collections;
using System.Collections.Generic;
using System.Drawing;
using System.Reflection;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace ElPlus.WinForms.Tests;

/// <summary>ElTable 与 WPF / Element Plus 语义对齐测试。</summary>
public class ElTableParityTests
{
    private sealed class Row
    {
        public Row(int id, string name, int age)
        {
            Id = id;
            Name = name;
            Age = age;
        }

        public int Id { get; }
        public string Name { get; }
        public int Age { get; }
    }

    private sealed class TreeRow
    {
        public TreeRow(int id, string name, List<TreeRow>? children = null)
        {
            Id = id;
            Name = name;
            Children = children ?? new List<TreeRow>();
        }

        public int Id { get; }
        public string Name { get; }
        public List<TreeRow> Children { get; }
    }

    private static object? InvokeNonPublic(object target, string method, params object?[] args)
    {
        var type = target.GetType();
        MethodInfo? info = null;
        while (type is not null && info is null)
        {
            info = type.GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            type = type.BaseType;
        }
        return info!.Invoke(target, args);
    }

    private static void Paint(Control control)
    {
        using var bitmap = new Bitmap(Math.Max(1, control.Width), Math.Max(1, control.Height));
        control.DrawToBitmap(bitmap, new Rectangle(0, 0, bitmap.Width, bitmap.Height));
    }

    private static MouseEventArgs Mouse(MouseButtons button, int x, int y, int clicks = 1) => new(button, clicks, x, y, 0);

    private static void AssertEventHasNoSubscribers(ElTable table, string eventName)
    {
        var field = typeof(ElTable).GetField(eventName, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
        Assert.NotNull(field);
        Assert.Null(field!.GetValue(table));
    }

    private static ElTable CreateTable(params (string Header, string Property, int Width)[] columns)
    {
        var table = new ElTable { Width = 420, Height = 280 };
        foreach (var (header, property, width) in columns)
            table.Columns.Add(new ElTableColumn(header, property, width));
        WinFormsTestHost.ShowOffscreen(table, 420, 280);
        return table;
    }

    [Fact]
    public void Defaults_ShouldMatchWpfSemantics()
    {
        WinFormsTestHost.Run(() =>
        {
            var table = new ElTable();
            Assert.Null(table.AppendContent);          // AppendContent
            Assert.True(table.AutoSort);                // AutoSort
            AssertEventHasNoSubscribers(table, "CellContextMenu"); // CellContextMenu
            AssertEventHasNoSubscribers(table, "CellDoubleClick"); // CellDoubleClick
            Assert.False(table.ColumnDragEnabled);      // ColumnDragEnabled
            AssertEventHasNoSubscribers(table, "CurrentChanged"); // CurrentChanged
            Assert.Null(table.CurrentRow);              // CurrentRow
            Assert.Null(table.CurrentRowKey);           // CurrentRowKey
            Assert.False(table.DefaultExpandAll);       // DefaultExpandAll
            Assert.Null(table.DefaultSort);             // DefaultSort
            Assert.Null(table.EmptyContent);            // EmptyContent
            AssertEventHasNoSubscribers(table, "ExpandChanged"); // ExpandChanged
            Assert.Null(table.ExpandRowKeys);           // ExpandRowKeys
            AssertEventHasNoSubscribers(table, "FilterChanged"); // FilterChanged
            AssertEventHasNoSubscribers(table, "HeaderClick"); // HeaderClick
            AssertEventHasNoSubscribers(table, "HeaderContextMenu"); // HeaderContextMenu
            Assert.False(table.HighlightCurrentRow);    // HighlightCurrentRow
            Assert.False(table.IsLoading);              // IsLoading
            Assert.Null(table.ItemsSource);             // ItemsSource
            Assert.False(table.Lazy);                   // Lazy
            Assert.Null(table.Load);                    // Load
            Assert.False(table.ReserveSelection);       // ReserveSelection
            AssertEventHasNoSubscribers(table, "RowContextMenu"); // RowContextMenu
            Assert.Equal(0, table.RowCount);            // RowCount
            AssertEventHasNoSubscribers(table, "RowDoubleClick"); // RowDoubleClick
            Assert.False(table.RowDragEnabled);         // RowDragEnabled
            AssertEventHasNoSubscribers(table, "RowDrop"); // RowDrop
            Assert.Null(table.RowKey);                  // RowKey
            AssertEventHasNoSubscribers(table, "ScrollChanged"); // ScrollChanged
            AssertEventHasNoSubscribers(table, "Select"); // Select
            Assert.Null(table.Selectable);              // Selectable
            AssertEventHasNoSubscribers(table, "SelectAllChanged"); // SelectAllChanged
            Assert.Null(table.SelectedItems);           // SelectedItems
            AssertEventHasNoSubscribers(table, "SelectionChanged"); // SelectionChanged
            Assert.False(table.ShowOverflowTooltip);    // ShowOverflowTooltip
            Assert.False(table.ShowSelection);          // ShowSelection
            Assert.False(table.ShowSummary);            // ShowSummary
            Assert.Equal(ElTableSortOrder.None, table.SortOrder); // SortOrder
            Assert.Null(table.SpanMethod);              // SpanMethod
            Assert.Null(table.SummaryMethod);           // SummaryMethod
            Assert.Null(table.TreeProps);               // TreeProps
            Assert.Empty(table.GetSelectionRows());     // GetSelectionRows
            Assert.Empty(table.GetVisibleColumns());    // GetVisibleColumns
        });
    }

    [Fact]
    public void ItemsSource_And_RowCount_ShouldFollowSource()
    {
        WinFormsTestHost.Run(() =>
        {
            var table = CreateTable(("Name", "Name", 120), ("Age", "Age", 80));
            var source = new List<Row> { new(1, "A", 20), new(2, "B", 30), new(3, "C", 25) };
            table.ItemsSource = source;
            Assert.Same(source, table.ItemsSource);
            Assert.Equal(3, table.RowCount);
            Assert.Equal("A", table.GetCellText(0, table.Columns[0]));

            table.ItemsSource = null;
            table.Items.Add(new Row(4, "D", 40));
            Assert.Equal(1, table.RowCount);
            Assert.Equal("D", table.GetCellText(0, table.Columns[0]));
        });
    }

    [Fact]
    public void AutoSort_Sort_And_SortOrder_ShouldControlLocalReordering()
    {
        WinFormsTestHost.Run(() =>
        {
            var table = CreateTable(("Name", "Name", 120), ("Age", "Age", 80));
            table.Items.Add(new Row(1, "A", 20));
            table.Items.Add(new Row(2, "B", 30));
            table.Items.Add(new Row(3, "C", 25));

            var sortEvents = 0;
            table.SortChanged += (_, _) => sortEvents++;
            table.Sort("Age", ElTableSortOrder.Descending); // Sort
            Assert.Equal(ElTableSortOrder.Descending, table.SortOrder);
            Assert.False(table.SortAscending);
            Assert.Equal("B", table.GetCellText(0, table.Columns[0]));
            Assert.Equal(1, sortEvents);

            table.AutoSort = false;
            table.Sort("Age", ElTableSortOrder.Ascending);
            Assert.Equal(ElTableSortOrder.Ascending, table.SortOrder);
            Assert.Equal("B", table.GetCellText(0, table.Columns[0]));
            Assert.Equal(2, sortEvents);

            table.ClearSort();
            Assert.Equal(ElTableSortOrder.None, table.SortOrder);
            Assert.Equal("A", table.GetCellText(0, table.Columns[0]));
        });
    }

    [Fact]
    public void DefaultSort_ShouldApplyInitialOrder()
    {
        WinFormsTestHost.Run(() =>
        {
            var table = CreateTable(("Name", "Name", 120), ("Age", "Age", 80));
            table.Items.Add(new Row(1, "A", 20));
            table.Items.Add(new Row(2, "B", 30));
            table.Items.Add(new Row(3, "C", 25));
            table.DefaultSort = new ElTableSortOption("Age", ElTableSortOrder.Descending);
            Assert.Equal("B", table.GetCellText(0, table.Columns[0]));
            Assert.Equal(ElTableSortOrder.Descending, table.Columns[1].SortOrder);
        });
    }

    [Fact]
    public void ClearFilter_And_FilterChanged_ShouldFilterRows()
    {
        WinFormsTestHost.Run(() =>
        {
            var table = CreateTable(("Name", "Name", 120), ("Age", "Age", 80));
            table.Items.Add(new Row(1, "A", 20));
            table.Items.Add(new Row(2, "B", 30));
            table.Items.Add(new Row(3, "A", 25));
            var filterEvents = 0;
            table.FilterChanged += (_, _) => filterEvents++;

            table.Columns[0].FilteredValue = new ArrayList { "A" };
            Assert.Equal(2, table.RowCount);
            Assert.Equal(1, filterEvents);

            table.ClearFilter(); // ClearFilter
            Assert.Equal(3, table.RowCount);
            Assert.Null(table.Columns[0].FilteredValue);
            Assert.Equal(2, filterEvents);
        });
    }

    [Fact]
    public void SetRowSelected_ToggleRowSelection_ClearSelection_ShouldRaiseSelectionEvents()
    {
        WinFormsTestHost.Run(() =>
        {
            var table = CreateTable(("Name", "Name", 120));
            var a = new Row(1, "A", 20);
            var b = new Row(2, "B", 30);
            table.Items.Add(a);
            table.Items.Add(b);

            var selectEvents = new List<ElTableSelectionEventArgs>();
            var selectionChanged = 0;
            table.Select += (_, e) => selectEvents.Add(e); // Select
            table.SelectionChanged += (_, _) => selectionChanged++; // SelectionChanged

            table.SetRowSelected(a, true); // SetRowSelected
            Assert.Single(table.GetSelectionRows());
            Assert.Same(a, table.GetSelectionRows()[0]);
            Assert.Single(selectEvents);
            Assert.True(selectEvents[0].IsSelected);
            Assert.Equal(1, selectionChanged);

            table.ToggleRowSelection(b); // ToggleRowSelection
            Assert.Equal(2, table.GetSelectionRows().Count);
            table.ToggleRowSelection(a, false);
            Assert.Single(table.GetSelectionRows());

            table.ClearSelection(); // ClearSelection
            Assert.Empty(table.GetSelectionRows());
            Assert.Equal(3, selectEvents.Count);
        });
    }

    [Fact]
    public void SelectAll_ToggleAllSelection_Selectable_And_SelectAllChanged_ShouldWork()
    {
        WinFormsTestHost.Run(() =>
        {
            var table = CreateTable(("Name", "Name", 120));
            var a = new Row(1, "A", 20);
            var b = new Row(2, "B", 30);
            table.Items.Add(a);
            table.Items.Add(b);
            table.Selectable = (item, _) => item is Row r && r.Id == 1; // Selectable
            Assert.NotNull(table.Selectable);

            var allEvents = new List<ElTableSelectionEventArgs>();
            table.SelectAllChanged += (_, e) => allEvents.Add(e); // SelectAllChanged

            table.SelectAll(true); // SelectAll
            Assert.Single(table.GetSelectionRows());
            Assert.True(allEvents[0].IsAllSelected);
            Assert.True(allEvents[0].IsSelected);

            table.Selectable = null;
            table.ToggleAllSelection(); // ToggleAllSelection
            Assert.Equal(2, table.GetSelectionRows().Count);
            table.ToggleAllSelection();
            Assert.Empty(table.GetSelectionRows());
            Assert.Equal(3, allEvents.Count);
        });
    }

    [Fact]
    public void SelectedItems_And_ReserveSelection_ShouldSyncSelection()
    {
        WinFormsTestHost.Run(() =>
        {
            var table = CreateTable(("Name", "Name", 120));
            var a = new Row(1, "A", 20);
            var b = new Row(2, "B", 30);
            table.Items.Add(a);
            table.Items.Add(b);
            var external = new ArrayList { a };
            table.SelectedItems = external; // SelectedItems
            Assert.Same(external, table.SelectedItems);
            Assert.Single(table.GetSelectionRows());

            table.SetRowSelected(b, true);
            Assert.Equal(2, external.Count);

            table.ReserveSelection = true; // ReserveSelection
            Assert.True(table.ReserveSelection);
            table.Columns[0].FilteredValue = new ArrayList { "A" };
            Assert.Equal(2, table.GetSelectionRows().Count);
            table.ReserveSelection = false;
            Assert.Single(table.GetSelectionRows());
        });
    }

    [Fact]
    public void CurrentRow_CurrentRowKey_CurrentChanged_SetCurrentRow_And_HighlightCurrentRow_ShouldWork()
    {
        WinFormsTestHost.Run(() =>
        {
            var table = CreateTable(("Name", "Name", 120));
            table.RowKey = "Id"; // RowKey
            var a = new Row(1, "A", 20);
            var b = new Row(2, "B", 30);
            table.Items.Add(a);
            table.Items.Add(b);

            var events = new List<ElTableRowEventArgs>();
            table.CurrentChanged += (_, e) => events.Add(e); // CurrentChanged

            table.SetCurrentRow(b); // SetCurrentRow
            Assert.Same(b, table.CurrentRow);
            Assert.Equal(2, table.CurrentRowKey);
            Assert.Single(events);
            Assert.Same(b, events[0].Item);

            table.CurrentRowKey = 1;
            Assert.Same(a, table.CurrentRow);
            Assert.Equal(2, events.Count);

            table.HighlightCurrentRow = true; // HighlightCurrentRow
            Assert.True(table.HighlightCurrentRow);
            Paint(table);
        });
    }

    [Fact]
    public void SetColumnVisible_And_GetVisibleColumns_ShouldRespectVisibility()
    {
        WinFormsTestHost.Run(() =>
        {
            var table = CreateTable(("A", "Name", 80), ("B", "Age", 80), ("C", "Id", 80));
            Assert.Equal(3, table.GetVisibleColumns().Count); // GetVisibleColumns
            table.SetColumnVisible(table.Columns[1], false); // SetColumnVisible
            Assert.False(table.Columns[1].IsVisible);
            var visible = table.GetVisibleColumns();
            Assert.Equal(2, visible.Count);
            Assert.DoesNotContain(table.Columns[1], visible);
            table.SetColumnVisible(table.Columns[1], true);
            Assert.Equal(3, table.GetVisibleColumns().Count);
        });
    }

    [Fact]
    public void EmptyContent_AppendContent_IsLoading_And_ShowOverflowTooltip_ShouldToggle()
    {
        WinFormsTestHost.Run(() =>
        {
            var table = CreateTable(("Name", "Name", 120));
            table.EmptyContent = "自定义空状态"; // EmptyContent
            Assert.Equal("自定义空状态", table.EmptyContent);
            table.AppendContent = "自定义追加"; // AppendContent
            Assert.Equal("自定义追加", table.AppendContent);
            Paint(table);

            var emptyLabel = new Label { Text = "空控件" };
            var appendLabel = new Label { Text = "追加控件" };
            table.EmptyContent = emptyLabel;
            table.AppendContent = appendLabel;
            Assert.True(emptyLabel.Visible);
            Assert.True(appendLabel.Visible);

            table.IsLoading = true; // IsLoading
            Assert.True(table.IsLoading);
            Assert.False(emptyLabel.Visible);
            Paint(table);
            table.IsLoading = false;

            table.ShowOverflowTooltip = true; // ShowOverflowTooltip
            Assert.True(table.ShowOverflowTooltip);
            table.ShowOverflowTooltip = false;
        });
    }

    [Fact]
    public void HeaderClick_ContextMenus_And_DoubleClicks_ShouldRaiseEvents()
    {
        WinFormsTestHost.Run(() =>
        {
            var table = CreateTable(("Name", "Name", 120), ("Age", "Age", 80));
            var a = new Row(1, "A", 20);
            table.Items.Add(a);
            var headerH = 40;
            var rowH = (int)InvokeNonPublic(table, "get_RowHeight")!;

            ElTableCellEventArgs? headerClick = null, headerMenu = null, cellMenu = null, cellDouble = null;
            ElTableRowEventArgs? rowMenu = null, rowDouble = null;
            table.HeaderClick += (_, e) => headerClick = e;       // HeaderClick
            table.HeaderContextMenu += (_, e) => headerMenu = e;  // HeaderContextMenu
            table.CellContextMenu += (_, e) => cellMenu = e;      // CellContextMenu
            table.RowContextMenu += (_, e) => rowMenu = e;        // RowContextMenu
            table.CellDoubleClick += (_, e) => cellDouble = e;    // CellDoubleClick
            table.RowDoubleClick += (_, e) => rowDouble = e;      // RowDoubleClick

            InvokeNonPublic(table, "OnMouseDown", Mouse(MouseButtons.Left, 20, 10));
            InvokeNonPublic(table, "OnMouseUp", Mouse(MouseButtons.Left, 20, 10));
            Assert.NotNull(headerClick);
            Assert.Equal(-1, headerClick!.RowIndex);

            InvokeNonPublic(table, "OnMouseUp", Mouse(MouseButtons.Right, 20, 10));
            Assert.NotNull(headerMenu);

            InvokeNonPublic(table, "OnMouseUp", Mouse(MouseButtons.Right, 20, headerH + 5));
            Assert.NotNull(cellMenu);
            Assert.NotNull(rowMenu);
            Assert.Same(a, rowMenu!.Item);

            InvokeNonPublic(table, "OnMouseDown", Mouse(MouseButtons.Left, 20, headerH + 5, 2));
            Assert.NotNull(cellDouble);
            Assert.NotNull(rowDouble);
            Assert.Equal("A", cellDouble!.Value);
        });
    }

    [Fact]
    public void ColumnDragEnabled_ShouldReorderColumns()
    {
        WinFormsTestHost.Run(() =>
        {
            var table = CreateTable(("A", "Name", 80), ("B", "Age", 80));
            table.ColumnDragEnabled = true; // ColumnDragEnabled
            Assert.True(table.ColumnDragEnabled);
            InvokeNonPublic(table, "OnMouseDown", Mouse(MouseButtons.Left, 20, 10));
            InvokeNonPublic(table, "OnMouseMove", Mouse(MouseButtons.Left, 190, 10));
            InvokeNonPublic(table, "OnMouseUp", Mouse(MouseButtons.Left, 190, 10));
            var visible = table.GetVisibleColumns();
            Assert.Equal("B", visible[0].Header);
            Assert.Equal("A", visible[1].Header);
        });
    }

    [Fact]
    public void RowDragEnabled_And_RowDrop_ShouldReorderRows()
    {
        WinFormsTestHost.Run(() =>
        {
            var table = CreateTable(("Name", "Name", 120));
            var a = new Row(1, "A", 20);
            var b = new Row(2, "B", 30);
            var c = new Row(3, "C", 25);
            table.Items.Add(a);
            table.Items.Add(b);
            table.Items.Add(c);
            table.RowDragEnabled = true; // RowDragEnabled
            Assert.True(table.RowDragEnabled);

            ElTableRowDropEventArgs? drop = null;
            table.RowDrop += (_, e) => drop = e; // RowDrop
            var headerH = 40;
            var rowH = (int)InvokeNonPublic(table, "get_RowHeight")!;
            InvokeNonPublic(table, "OnMouseDown", Mouse(MouseButtons.Left, 20, headerH + 5));
            InvokeNonPublic(table, "OnMouseMove", Mouse(MouseButtons.Left, 20, headerH + 2 * rowH + 5));
            InvokeNonPublic(table, "OnMouseUp", Mouse(MouseButtons.Left, 20, headerH + 2 * rowH + 5));

            Assert.NotNull(drop);
            Assert.Equal(0, drop!.SourceIndex);
            Assert.Equal(2, drop.TargetIndex);
            Assert.Same(b, table.Items[0]);
            Assert.Same(a, table.Items[2]);
        });
    }

    [Fact]
    public void ExpandRowKeys_DefaultExpandAll_ExpandChanged_And_ExpansionToggles_ShouldWork()
    {
        WinFormsTestHost.Run(() =>
        {
            var table = CreateTable(("Name", "Name", 120));
            table.RowKey = "Id";
            table.TreeProps = new ElTableTreeProps(); // TreeProps
            Assert.Equal("Children", table.TreeProps.ChildrenPath);
            Assert.Equal("HasChildren", table.TreeProps.HasChildrenPath);
            var child = new TreeRow(2, "Child");
            var root = new TreeRow(1, "Root", new List<TreeRow> { child });
            table.Items.Add(root);
            Assert.Equal(1, table.RowCount);

            var expandEvents = new List<ElTableRowEventArgs>();
            table.ExpandChanged += (_, e) => expandEvents.Add(e); // ExpandChanged

            table.ExpandRowKeys = new[] { 1 }; // ExpandRowKeys
            Assert.Equal(2, table.RowCount);

            table.SetTreeRowExpanded(root, false); // SetTreeRowExpanded
            Assert.Equal(1, table.RowCount);
            Assert.Single(expandEvents);

            table.ToggleRowExpansion(root); // ToggleRowExpansion
            Assert.Equal(2, table.RowCount);
            Assert.Equal(2, expandEvents.Count);

            table.DefaultExpandAll = true; // DefaultExpandAll
            Assert.True(table.DefaultExpandAll);
            Assert.Equal(2, table.RowCount);

            table.TreeProps = null;
            table.SetRowExpanded(root, true); // SetRowExpanded
            Assert.Equal(3, expandEvents.Count);
            table.ToggleRowExpansion(root, false);
            Assert.Equal(4, expandEvents.Count);
        });
    }

    [Fact]
    public void Lazy_And_Load_ShouldInvokeOnTreeExpand()
    {
        WinFormsTestHost.Run(() =>
        {
            var table = CreateTable(("Name", "Name", 120));
            table.Lazy = true; // Lazy
            table.TreeProps = new ElTableTreeProps();
            table.RowKey = "Id";
            var loadCalls = 0;
            table.Load = item => { loadCalls++; return Task.CompletedTask; }; // Load
            Assert.NotNull(table.Load);

            var root = new TreeRow(1, "Root");
            table.Items.Add(root);
            table.SetTreeRowExpanded(root, true);
            Assert.Equal(1, loadCalls);
        });
    }

    [Fact]
    public void ScrollTo_And_ScrollChanged_ShouldUpdateOffset()
    {
        WinFormsTestHost.Run(() =>
        {
            var table = CreateTable(("Name", "Name", 120));
            for (var i = 0; i < 30; i++) table.Items.Add(new Row(i, $"R{i}", i));
            var events = 0;
            table.ScrollChanged += (_, _) => events++; // ScrollChanged

            table.ScrollTo(8); // ScrollTo(int)
            Assert.True(table.ScrollTop > 0);
            Assert.Equal(1, events);
            var target = table.Items[20];
            table.ScrollTo(target); // ScrollTo(object)
            Assert.True(table.ScrollTop > 0);
            Assert.Equal(2, events);
        });
    }

    [Fact]
    public void ShowSelection_ShowSummary_SummaryMethod_And_SpanMethod_ShouldRender()
    {
        WinFormsTestHost.Run(() =>
        {
            var table = CreateTable(("Name", "Name", 120), ("Age", "Age", 80));
            table.Items.Add(new Row(1, "A", 20));
            table.Items.Add(new Row(2, "B", 30));
            table.ShowSelection = true; // ShowSelection
            Assert.True(table.ShowSelection);

            table.ShowSummary = true; // ShowSummary
            table.SummaryMethod = ctx =>
            {
                Assert.Equal(2, ctx.Columns.Count);
                Assert.Equal(2, ctx.Data.Count);
                return new object?[] { "合计", 50 };
            }; // SummaryMethod
            Assert.NotNull(table.SummaryMethod);
            Assert.Equal(50, table.SummaryMethod(new ElTableSummaryContext(table.GetVisibleColumns(), table.Items))[1]);

            table.SpanMethod = ctx => ctx.RowIndex == 0 && ctx.ColumnIndex == 0
                ? ElTableSpan.Create(2, 1)
                : ElTableSpan.Default; // SpanMethod
            Assert.NotNull(table.SpanMethod);
            Assert.Equal(2, table.SpanMethod(new ElTableCellContext(table.Items[0], 0, 0, table.Columns[0])).RowSpan);
            Assert.Equal(1, ElTableSpan.Default.ColumnSpan);
            Assert.Equal(0, ElTableSpan.Empty.RowSpan);

            Paint(table);
        });
    }
}
