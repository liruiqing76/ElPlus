using System.Windows;

namespace ElPlus.Tests;

public class ElTableLayoutTests
{
    [Fact]
    public void Compute_ExplicitWidths_ShouldAccumulateOffsets()
    {
        var columns = new[]
        {
            new ElTableColumn { BindingPath = "A", Width = 100 },
            new ElTableColumn { BindingPath = "B", Width = 150 },
            new ElTableColumn { BindingPath = "C", Width = 50 },
        };

        var result = ElTableLayout.Compute(columns, 500);

        Assert.Equal(300, result.TotalWidth);
        Assert.Equal(3, result.Columns.Count);
        Assert.Equal(0, result.Columns[0].Left);
        Assert.Equal(100, result.Columns[1].Left);
        Assert.Equal(250, result.Columns[2].Left);
        Assert.Equal(100, result.Columns[0].Width);
        Assert.Equal(150, result.Columns[1].Width);
        Assert.Equal(50, result.Columns[2].Width);
    }

    [Fact]
    public void Compute_AutoWidths_ShouldShareRemainingWidth()
    {
        var columns = new[]
        {
            new ElTableColumn { BindingPath = "A", Width = 200 },
            new ElTableColumn { BindingPath = "B", MinWidth = 80 },
            new ElTableColumn { BindingPath = "C", MinWidth = 80 },
        };

        var result = ElTableLayout.Compute(columns, 600);

        Assert.Equal(600, result.TotalWidth, 3);
        Assert.Equal(200, result.Columns[0].Width);
        Assert.Equal(200, result.Columns[1].Width, 3);
        Assert.Equal(200, result.Columns[2].Width, 3);
    }

    [Fact]
    public void Compute_AutoWidths_ShouldRespectMinWidth()
    {
        var columns = new[]
        {
            new ElTableColumn { BindingPath = "A", MinWidth = 120 },
            new ElTableColumn { BindingPath = "B", MinWidth = 120 },
        };

        var result = ElTableLayout.Compute(columns, 200);

        Assert.Equal(120, result.Columns[0].Width);
        Assert.Equal(120, result.Columns[1].Width);
        Assert.Equal(240, result.TotalWidth);
    }

    [Fact]
    public void Compute_UnknownWidth_ShouldUseMinWidth()
    {
        var columns = new[]
        {
            new ElTableColumn { BindingPath = "A", MinWidth = 90 },
        };

        var result = ElTableLayout.Compute(columns, 0);

        Assert.Equal(90, result.Columns[0].Width);
    }

    [Fact]
    public void Compute_ShouldSkipHiddenColumns()
    {
        var columns = new[]
        {
            new ElTableColumn { BindingPath = "A", Width = 100 },
            new ElTableColumn { BindingPath = "B", Width = 100, IsVisible = false },
            new ElTableColumn { BindingPath = "C", Width = 100 },
        };

        var result = ElTableLayout.Compute(columns, 400);

        Assert.Equal(2, result.Columns.Count);
        Assert.Equal(200, result.TotalWidth);
        Assert.Equal(100, result.Columns[1].Left);
    }

    [Fact]
    public void Compute_SelectionColumn_ShouldBeFixedLeft()
    {
        var columns = new[]
        {
            new ElTableColumn { BindingPath = "A", Width = 100 },
            new ElTableColumn { BindingPath = "B", Width = 100 },
        };

        var result = ElTableLayout.Compute(columns, 400, showSelection: true, selectionWidth: 48);

        Assert.Equal(248, result.TotalWidth);
        Assert.True(result.Columns[0].IsSelection);
        Assert.Equal(ElTableColumnFixed.Left, result.Columns[0].Fixed);
        Assert.Equal(48, result.FixedLeftWidth);
        Assert.Equal(48, result.Columns[1].Left);
    }

    [Fact]
    public void Compute_FixedColumns_ShouldComputeFixedOffsets()
    {
        var columns = new[]
        {
            new ElTableColumn { BindingPath = "A", Width = 100, Fixed = ElTableColumnFixed.Left },
            new ElTableColumn { BindingPath = "B", Width = 200 },
            new ElTableColumn { BindingPath = "C", Width = 80, Fixed = ElTableColumnFixed.Right },
        };

        var result = ElTableLayout.Compute(columns, 300);

        Assert.Equal(380, result.TotalWidth);
        Assert.Equal(100, result.FixedLeftWidth);
        Assert.Equal(80, result.FixedRightWidth);
        Assert.Equal(0, result.Columns[0].FixedOffset);
        Assert.Equal(0, result.Columns[2].FixedOffset);
    }

    [Fact]
    public void Compute_ExplicitWidths_ShouldHonorExplicitAndClampToMax()
    {
        var columns = new[]
        {
            new ElTableColumn { BindingPath = "A", Width = 20, MinWidth = 60 },
            new ElTableColumn { BindingPath = "B", Width = 400, MaxWidth = 180 },
        };

        var result = ElTableLayout.Compute(columns, 800);

        Assert.Equal(20, result.Columns[0].Width);
        Assert.Equal(180, result.Columns[1].Width);
    }

    [Fact]
    public void GetCellValue_ShouldResolveNestedPath()
    {
        var row = new RowModel { Name = "Alice", Dept = new DeptModel { Title = "研发" } };

        Assert.Equal("Alice", ElTableLayout.GetCellValue(row, "Name"));
        Assert.Equal("研发", ElTableLayout.GetCellValue(row, "Dept.Title"));
        Assert.Null(ElTableLayout.GetCellValue(row, "Dept.Missing"));
        Assert.Null(ElTableLayout.GetCellValue(null, "Name"));
    }

    [Fact]
    public void CompareRows_ShouldSortAscendingAndDescending()
    {
        var column = new ElTableColumn { BindingPath = "Age" };
        var a = new RowModel { Age = 30 };
        var b = new RowModel { Age = 20 };

        Assert.True(ElTableLayout.CompareRows(a, b, column, ElTableSortOrder.Ascending) > 0);
        Assert.True(ElTableLayout.CompareRows(a, b, column, ElTableSortOrder.Descending) < 0);
        Assert.Equal(0, ElTableLayout.CompareRows(a, a, column, ElTableSortOrder.Ascending));
    }

    [Fact]
    public void CompareRows_NullShouldSortLastAscending()
    {
        var column = new ElTableColumn { BindingPath = "Name" };
        var a = new RowModel { Name = null };
        var b = new RowModel { Name = "Bob" };

        Assert.True(ElTableLayout.CompareRows(a, b, column, ElTableSortOrder.Ascending) > 0);
        Assert.True(ElTableLayout.CompareRows(b, a, column, ElTableSortOrder.Ascending) < 0);
    }

    internal sealed class RowModel
    {
        public string? Name { get; set; }

        public int Age { get; set; }

        public DeptModel? Dept { get; set; }
    }

    internal sealed class DeptModel
    {
        public string? Title { get; set; }
    }
}
