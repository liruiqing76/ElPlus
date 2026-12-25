using System.Data;
using System.Drawing;

namespace ElPlus.WinForms.Tests;

/// <summary>
/// NativeAOT / 零反射成员路径回归测试：验证内置模型、字典、<see cref="DataRowView"/>
/// 与 <see cref="ElTableColumn.TextSelector"/>/<see cref="ElTableColumn.SortSelector"/>
/// 在不依赖反射裁剪的前提下均正常工作。
/// </summary>
public class ElAotCompatibilityTests
{
    [Fact]
    public void MemberPathResolver_ShouldResolveBuiltInModelsWithoutReflection()
    {
        Assert.True(ElMemberPathResolver.TryResolvePath(new ElOption("标签", "val"), "Label", out var label));
        Assert.Equal("标签", label);
        Assert.True(ElMemberPathResolver.TryResolvePath(new ElOption("标签", "val"), "Value", out var val));
        Assert.Equal("val", val);
        Assert.True(ElMemberPathResolver.TryResolvePath(new ElOption("标签", "val") { Disabled = true }, "Disabled", out var disabled));
        Assert.Equal(true, disabled);

        var cascader = new ElCascaderOption("浙江", "zj");
        Assert.Equal("浙江", ElMemberPathResolver.ResolvePath(cascader, "Label", ignoreCase: false, allowFields: false));
        Assert.Equal("zj", ElMemberPathResolver.ResolvePath(cascader, "Value", ignoreCase: false, allowFields: false));

        var node = new ElTreeNode { Text = "前端", Value = "fe", Disabled = true };
        Assert.Equal("前端", ElMemberPathResolver.ResolvePath(node, "Text"));
        Assert.Equal("fe", ElMemberPathResolver.ResolvePath(node, "Value"));
        Assert.Equal(true, ElMemberPathResolver.ResolvePath(node, "Disabled"));

        var menu = new ElMenuItem("概览", "overview") { Route = "/overview", Disabled = false };
        Assert.Equal("概览", ElMemberPathResolver.ResolvePath(menu, "Label"));
        Assert.Equal("/overview", ElMemberPathResolver.ResolvePath(menu, "Route"));

        var anchor = new ElAnchorItem("基础", "basic");
        Assert.Equal("基础", ElMemberPathResolver.ResolvePath(anchor, "Text"));
        Assert.Equal("basic", ElMemberPathResolver.ResolvePath(anchor, "EffectiveKey"));

        var step = new ElStep { Title = "完成", Description = "已提交" };
        Assert.Equal("完成", ElMemberPathResolver.ResolvePath(step, "Title"));
        Assert.Equal("已提交", ElMemberPathResolver.ResolvePath(step, "Description"));

        var timeline = new ElTimelineItem { Content = "上线", Timestamp = "2026-12-26", Hollow = true };
        Assert.Equal("上线", ElMemberPathResolver.ResolvePath(timeline, "Content"));
        Assert.Equal("2026-12-26", ElMemberPathResolver.ResolvePath(timeline, "Timestamp"));
        Assert.Equal(true, ElMemberPathResolver.ResolvePath(timeline, "Hollow"));
    }

    [Fact]
    public void MemberPathResolver_ShouldResolveDictionaryAndDataRowViewNestedPaths()
    {
        var dict = new Dictionary<string, object?>
        {
            ["User"] = new Dictionary<string, object?> { ["Name"] = "林晓", ["Age"] = 29 },
        };
        Assert.Equal("林晓", ElMemberPathResolver.ResolvePath(dict, "User.Name"));
        Assert.Equal(29, ElMemberPathResolver.ResolvePath(dict, "user.age"));
        Assert.False(ElMemberPathResolver.TryResolvePath(dict, "User.Missing", out _));

        using var table = new DataTable();
        table.Columns.Add("Name", typeof(string));
        table.Columns.Add("City", typeof(string));
        table.Rows.Add("陈默", "杭州");
        using var view = table.DefaultView;
        DataRowView rowView = view[0];

        Assert.Equal("陈默", ElMemberPathResolver.ResolvePath(rowView, "Name"));
        Assert.Equal("杭州", ElMemberPathResolver.ResolvePath(rowView, "city"));
    }

    [Fact]
    public void ElTable_WithDictionaryRows_ShouldRenderAndSortWithoutReflection()
    {
        WinFormsTestHost.Run(() =>
        {
            var table = new ElTable { Width = 420, Height = 200 };
            table.Columns.Add(new ElTableColumn("姓名", "Name", 120) { Sortable = true });
            table.Columns.Add(new ElTableColumn("年龄", "Age", 80) { Sortable = true });
            table.Items.Add(new Dictionary<string, object?> { ["Name"] = "周野", ["Age"] = 31 });
            table.Items.Add(new Dictionary<string, object?> { ["Name"] = "林晓", ["Age"] = 24 });

            using var form = WinFormsTestHost.ShowOffscreen(table, 480, 260);
            using var bmp = new Bitmap(table.Width, table.Height);
            table.DrawToBitmap(bmp, new Rectangle(0, 0, bmp.Width, bmp.Height));

            var sortSelectorCalls = 0;
            table.Columns[0].SortSelector = x =>
            {
                sortSelectorCalls++;
                return ((Dictionary<string, object?>)x)["Name"];
            };

            Assert.Equal("林晓", ElTable.ResolvePath(table.Items[1], "Name"));
            table.SortBy(0);
            table.DrawToBitmap(bmp, new Rectangle(0, 0, bmp.Width, bmp.Height));
            Assert.Equal(ElTableSortOrder.Ascending, table.SortOrder);
            Assert.Equal(ElTableSortOrder.Ascending, table.Columns[0].SortOrder);
            Assert.True(sortSelectorCalls > 0);
        });
    }

    private class BaseWithField
    {
        public string? Value = "from-base-field";
    }

    private sealed class DerivedWithNullProperty : BaseWithField
    {
        public new string? Value { get; set; }
    }

    [Fact]
    public void MemberPathResolver_ShouldNotFallThroughToFieldWhenPropertyIsNull()
    {
        var sample = new DerivedWithNullProperty { Value = null };
        Assert.Null(ElMemberPathResolver.ResolvePath(sample, "Value"));
    }
}
