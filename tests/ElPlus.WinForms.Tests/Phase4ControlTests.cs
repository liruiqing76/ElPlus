using System.Drawing;
using System.Reflection;
using System.Windows.Forms;

namespace ElPlus.WinForms.Tests;

public class Phase4DataTests
{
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

    [Fact]
    public void Pagination_ShouldClampNavigateAndRaiseEvents()
    {
        WinFormsTestHost.Run(() =>
        {
            try
            {
                ElWinThemeManager.Reset();
                var pagination = new ElPagination { Width = 480, Total = 86, PageSize = 10 };
                var changes = 0;
                var sizeChanges = 0;
                pagination.CurrentChanged += (_, _) => changes++;
                pagination.PageSizeChanged += (_, _) => sizeChanges++;
                using var form = WinFormsTestHost.ShowOffscreen(pagination, 520, 80);

                Assert.Equal(9, pagination.PageCount);
                Assert.Equal(1, pagination.CurrentPage);
                pagination.Next();
                Assert.Equal(2, pagination.CurrentPage);
                Assert.Equal(1, changes);
                pagination.GoTo(99);
                Assert.Equal(9, pagination.CurrentPage);
                pagination.Previous();
                Assert.Equal(8, pagination.CurrentPage);
                pagination.GoTo(-5);
                Assert.Equal(1, pagination.CurrentPage);

                Paint(pagination);
                var buttonsField = typeof(ElPagination).GetField("_buttons", BindingFlags.Instance | BindingFlags.NonPublic)!;
                var buttons = ((System.Collections.IEnumerable)buttonsField.GetValue(pagination)!).Cast<object>().ToList();
                var nextTuple = (System.Runtime.CompilerServices.ITuple)buttons[^1];
                var nextRect = (RectangleF)nextTuple[0]!;
                var point = new Point((int)(nextRect.X + nextRect.Width / 2), (int)(nextRect.Y + nextRect.Height / 2));
                InvokeNonPublic(pagination, "OnMouseUp", new MouseEventArgs(MouseButtons.Left, 1, point.X, point.Y, 0));
                Assert.Equal(2, pagination.CurrentPage);

                pagination.PageSize = 5;
                Assert.Equal(18, pagination.PageCount);
                Assert.Equal(1, sizeChanges);
                pagination.Total = 0;
                Assert.Equal(1, pagination.PageCount);
                Assert.Equal(1, pagination.CurrentPage);
            }
            finally
            {
                ElWinThemeManager.Reset();
            }
        });
    }

    [Fact]
    public void Timeline_ShouldAutoMeasureAndPaint()
    {
        WinFormsTestHost.Run(() =>
        {
            try
            {
                ElWinThemeManager.Reset();
                var timeline = new ElTimeline { Width = 380 };
                timeline.Items.Add(new ElTimelineItem("第一条记录", "09:00"));
                timeline.Items.Add(new ElTimelineItem("第二条记录内容较长，用于验证自动换行与高度测量。", "10:30") { Type = ElTimelineItemType.Success, Hollow = true });
                using var form = WinFormsTestHost.ShowOffscreen(timeline, 440, 400);
                var firstHeight = timeline.Height;
                Assert.True(firstHeight > 80);
                Paint(timeline);

                timeline.Items.Add(new ElTimelineItem("第三条记录", "12:00") { Type = ElTimelineItemType.Warning });
                WinFormsTestHost.DoEvents();
                Assert.True(timeline.Height > firstHeight);

                timeline.Items.Clear();
                WinFormsTestHost.DoEvents();
                Assert.True(timeline.Height < firstHeight);
            }
            finally
            {
                ElWinThemeManager.Reset();
            }
        });
    }

    [Fact]
    public void Steps_ShouldDeriveStatusAndSwitchActive()
    {
        WinFormsTestHost.Run(() =>
        {
            try
            {
                ElWinThemeManager.Reset();
                var steps = new ElSteps { Width = 520, Active = 1 };
                steps.Items.Add(new ElStep("第一步", "描述一"));
                steps.Items.Add(new ElStep("第二步", "描述二"));
                steps.Items.Add(new ElStep("第三步"));
                var changes = 0;
                steps.ActiveChanged += (_, _) => changes++;
                using var form = WinFormsTestHost.ShowOffscreen(steps, 600, 160);

                Assert.Equal(ElStepStatus.Finish, steps.GetStatus(0));
                Assert.Equal(ElStepStatus.Process, steps.GetStatus(1));
                Assert.Equal(ElStepStatus.Wait, steps.GetStatus(2));
                Assert.True(steps.Height > 0);

                steps.Items[1].Status = ElStepStatus.Error;
                Assert.Equal(ElStepStatus.Error, steps.GetStatus(1));
                steps.SetActive(3);
                Assert.Equal(1, changes);
                Assert.Equal(ElStepStatus.Finish, steps.GetStatus(2));
                steps.SetActive(99);
                Assert.Equal(3, steps.Active);
                Assert.Equal(1, changes);
                Paint(steps);

                var empty = new ElSteps { Width = 300 };
                Paint(empty);
            }
            finally
            {
                ElWinThemeManager.Reset();
            }
        });
    }

    [Fact]
    public void Descriptions_ShouldWrapSpansAndMeasureHeight()
    {
        WinFormsTestHost.Run(() =>
        {
            try
            {
                ElWinThemeManager.Reset();
                var descriptions = new ElDescriptions { Width = 520, Column = 2, Border = true };
                descriptions.Items.Add(new ElDescriptionsItem("姓名", "ElPlus"));
                descriptions.Items.Add(new ElDescriptionsItem("角色", "组件库"));
                descriptions.Items.Add(new ElDescriptionsItem("备注", "跨两列的长描述", 2));
                using var form = WinFormsTestHost.ShowOffscreen(descriptions, 600, 300);
                WinFormsTestHost.DoEvents();
                var twoRowHeight = descriptions.Height;
                Assert.True(twoRowHeight > 0);
                Paint(descriptions);

                descriptions.Items[2].Span = 1;
                descriptions.Column = 3;
                WinFormsTestHost.DoEvents();
                Assert.True(descriptions.Height < twoRowHeight);

                descriptions.Items[2].Span = 2;
                descriptions.Border = false;
                descriptions.Column = 2;
                Paint(descriptions);
                Assert.True(descriptions.Height > twoRowHeight);
            }
            finally
            {
                ElWinThemeManager.Reset();
            }
        });
    }

    [Fact]
    public void Table_ShouldSelectSortScrollAndRaiseEvents()
    {
        WinFormsTestHost.Run(() =>
        {
            try
            {
                ElWinThemeManager.Reset();
                var table = new ElTable { Width = 460, Height = 220, Stripe = true, Border = true };
                var nameColumn = new ElTableColumn("姓名", "Name", 120) { Sortable = true };
                var ageColumn = new ElTableColumn("年龄", "Age", 80) { Sortable = true, Align = ElTableColumnAlign.Center };
                var extraColumn = new ElTableColumn("标签")
                {
                    TextSelector = item => $"#{((TableRow)item).Age * 2}",
                };
                table.Columns.Add(nameColumn);
                table.Columns.Add(ageColumn);
                table.Columns.Add(extraColumn);
                table.Items.Add(new TableRow("C", 30));
                table.Items.Add(new TableRow("A", 20));
                table.Items.Add(new TableRow("B", 10));

                var selectedChanges = 0;
                var rowClicks = 0;
                var cellClicks = 0;
                string? lastCell = null;
                var sortEvents = 0;
                table.SelectedIndexChanged += (_, _) => selectedChanges++;
                table.RowClick += (_, _) => rowClicks++;
                table.CellClick += (_, e) =>
                {
                    cellClicks++;
                    lastCell = $"{e.Column.Header}:{e.Value}";
                };
                table.SortChanged += (_, _) => sortEvents++;

                using var form = WinFormsTestHost.ShowOffscreen(table, 540, 300);
                Paint(table);

                Assert.Equal("C", table.GetCellText(0, nameColumn));
                Assert.Equal("#60", table.GetCellText(0, extraColumn));

                InvokeNonPublic(table, "OnMouseUp", new MouseEventArgs(MouseButtons.Left, 1, 30, 60, 0));
                Assert.Equal(0, table.SelectedIndex);
                Assert.Equal("C", ((TableRow)table.SelectedItem!).Name);
                Assert.Equal(1, selectedChanges);
                Assert.Equal(1, rowClicks);
                Assert.Equal(1, cellClicks);
                Assert.Equal("姓名:C", lastCell);

                InvokeNonPublic(table, "OnMouseUp", new MouseEventArgs(MouseButtons.Left, 1, 30, 100, 0));
                Assert.Equal(1, table.SelectedIndex);
                Assert.Equal("A", ((TableRow)table.SelectedItem!).Name);

                InvokeNonPublic(table, "OnKeyDown", new KeyEventArgs(Keys.Down));
                Assert.Equal(2, table.SelectedIndex);
                InvokeNonPublic(table, "OnKeyDown", new KeyEventArgs(Keys.Up));
                Assert.Equal(1, table.SelectedIndex);

                InvokeNonPublic(table, "OnMouseUp", new MouseEventArgs(MouseButtons.Left, 1, 30, 16, 0));
                Assert.Same(nameColumn, table.SortColumn);
                Assert.True(table.SortAscending);
                Assert.Equal(1, sortEvents);
                Assert.Equal("A", table.GetCellText(0, nameColumn));
                Assert.Equal("C", table.GetCellText(2, nameColumn));

                InvokeNonPublic(table, "OnMouseUp", new MouseEventArgs(MouseButtons.Left, 1, 30, 16, 0));
                Assert.False(table.SortAscending);
                Assert.Equal("C", table.GetCellText(0, nameColumn));
                Assert.Equal(2, sortEvents);

                InvokeNonPublic(table, "OnMouseUp", new MouseEventArgs(MouseButtons.Left, 1, 150, 16, 0));
                Assert.Same(ageColumn, table.SortColumn);
                Assert.True(table.SortAscending);
                Assert.Equal("B", table.GetCellText(0, nameColumn));
                Assert.Equal("C", table.GetCellText(2, nameColumn));

                table.ClearSort();
                Assert.Null(table.SortColumn);
                Assert.Equal("C", table.GetCellText(0, nameColumn));
                Paint(table);

                for (var i = 0; i < 12; i++)
                {
                    table.Items.Add(new TableRow($"R{i}", 40 + i));
                }

                InvokeNonPublic(table, "OnMouseWheel", new MouseEventArgs(MouseButtons.None, 0, 10, 10, -120));
                Paint(table);
                Assert.InRange(table.SelectedIndex, 0, 5);

                var empty = new ElTable { Width = 300, Height = 120, EmptyText = "空" };
                Paint(empty);
                var singleColumn = new ElTable { Width = 300, Height = 120 };
                singleColumn.Columns.Add(new ElTableColumn("值", "Name", 80));
                singleColumn.Items.Add(new TableRow("x", 1));
                Paint(singleColumn);
            }
            finally
            {
                ElWinThemeManager.Reset();
            }
        });
    }

    [Fact]
    public void Tree_ShouldExpandCollapseSelectAndNavigate()
    {
        WinFormsTestHost.Run(() =>
        {
            try
            {
                ElWinThemeManager.Reset();
                var tree = new ElTree { Width = 320, Height = 200, ShowLine = true };
                var rootA = new ElTreeNode("A");
                rootA.Children.Add(new ElTreeNode("A1"));
                rootA.Children.Add(new ElTreeNode("A2"));
                var rootB = new ElTreeNode("B");
                rootB.Children.Add(new ElTreeNode("B1"));
                var disabled = new ElTreeNode("D") { Disabled = true };
                tree.Nodes.Add(rootA);
                tree.Nodes.Add(rootB);
                tree.Nodes.Add(disabled);

                var selected = new List<string>();
                var expandedCount = 0;
                var collapsedCount = 0;
                tree.NodeSelected += (_, e) => selected.Add(e.Node.Text);
                tree.NodeExpanded += (_, _) => expandedCount++;
                tree.NodeCollapsed += (_, _) => collapsedCount++;

                using var form = WinFormsTestHost.ShowOffscreen(tree, 400, 260);
                Paint(tree);
                Assert.Null(tree.SelectedNode);

                InvokeNonPublic(tree, "OnMouseUp", new MouseEventArgs(MouseButtons.Left, 1, 14, 15, 0));
                Assert.True(rootA.IsExpanded);
                Assert.Equal(1, expandedCount);
                Paint(tree);

                InvokeNonPublic(tree, "OnMouseUp", new MouseEventArgs(MouseButtons.Left, 1, 80, 15, 0));
                Assert.Same(rootA, tree.SelectedNode);
                Assert.Equal("A", selected[^1]);

                InvokeNonPublic(tree, "OnKeyDown", new KeyEventArgs(Keys.Down));
                Assert.Equal("A1", tree.SelectedNode?.Text);
                InvokeNonPublic(tree, "OnKeyDown", new KeyEventArgs(Keys.Down));
                Assert.Equal("A2", tree.SelectedNode?.Text);
                InvokeNonPublic(tree, "OnKeyDown", new KeyEventArgs(Keys.Left));
                Assert.Equal("A", tree.SelectedNode?.Text);
                InvokeNonPublic(tree, "OnKeyDown", new KeyEventArgs(Keys.Left));
                Assert.True(!rootA.IsExpanded);
                Assert.Equal(1, collapsedCount);

                tree.ExpandNode(rootA);
                Assert.Equal(2, expandedCount);
                tree.ExpandAll();
                Assert.True(rootB.IsExpanded);
                Paint(tree);
                tree.CollapseAll();
                Assert.False(rootA.IsExpanded);
                Assert.False(rootB.IsExpanded);

                InvokeNonPublic(tree, "OnMouseUp", new MouseEventArgs(MouseButtons.Left, 1, 80, 75, 0));
                Assert.NotSame(disabled, tree.SelectedNode);

                tree.SelectedNode = rootB;
                Assert.Same(rootB, tree.SelectedNode);
                Assert.Equal("B", selected[^1]);
                tree.RefreshView();
                tree.CollapseNode(rootB);
                tree.ToggleNode(rootB);
                Assert.True(rootB.IsExpanded);
                Paint(tree);

                var empty = new ElTree { Width = 200, Height = 100, EmptyText = "空树" };
                Paint(empty);
            }
            finally
            {
                ElWinThemeManager.Reset();
            }
        });
    }

    private sealed class TableRow
    {
        public TableRow(string name, int age)
        {
            Name = name;
            Age = age;
        }

        public string Name { get; }

        public int Age { get; }
    }
}
