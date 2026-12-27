using System.Windows.Media;

namespace ElPlus.Icons;

/// <summary>Element Plus 官方图标（293 个）的矢量几何集合；各图标字段由 <c>tools/ElPlus.IconGen</c> 生成到 <c>ElIcons.g.cs</c>。</summary>
public static partial class ElIcons
{
    /// <summary>单个 path 的 SVG 路径数据转 WPF Geometry。</summary>
    private static Geometry Create(string data)
    {
        var geometry = Geometry.Parse(data);
        geometry.Freeze();
        return geometry;
    }

    /// <summary>多个 path 组合成一个 GeometryGroup（nonzero 填充规则，与 SVG 多 path 叠加等价）。</summary>
    private static Geometry CreateGroup(params string[] datas)
    {
        var group = new GeometryGroup { FillRule = FillRule.Nonzero };
        foreach (var data in datas)
        {
            var geometry = Geometry.Parse(data);
            geometry.Freeze();
            group.Children.Add(geometry);
        }

        group.Freeze();
        return group;
    }
}
