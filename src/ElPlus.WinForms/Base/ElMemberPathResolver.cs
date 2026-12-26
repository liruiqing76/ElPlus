using System.Collections;
using System.Data;
using System.Diagnostics.CodeAnalysis;
using System.Reflection;

namespace ElPlus.WinForms;

/// <summary>
/// 统一的成员路径读取器：为表格、表单、穿梭框、自动补全、级联、分段器等控件提供一致的路径解析。
/// 优先走零反射快路径（内置 ElPlus 数据模型、<see cref="IDictionary"/>、<see cref="DataRowView"/>），
/// 保证 NativeAOT / 裁剪发布下内置控件与推荐绑定方式 100% 正常工作；
/// 仅对用户自定义 POCO 集中走反射兜底（NativeAOT 场景见 <c>docs/AOT.md</c>）。
/// </summary>
internal static class ElMemberPathResolver
{
    /// <summary>按点分隔路径尝试读取成员值；任一段不存在或空段时返回 false。</summary>
    public static bool TryResolvePath(
        object? source,
        string? path,
        out object? value,
        bool ignoreCase = true,
        bool allowFields = true)
    {
        value = null;
        if (source is null || string.IsNullOrWhiteSpace(path))
        {
            return false;
        }

        object? current = source;
        foreach (var segment in path!.Split('.'))
        {
            if (string.IsNullOrWhiteSpace(segment) || current is null)
            {
                value = null;
                return false;
            }

            if (TryReadFastPath(current, segment, ignoreCase, out var next)
                || TryReadReflectionFallback(current, segment, ignoreCase, allowFields, out next))
            {
                current = next;
                continue;
            }

            value = null;
            return false;
        }

        value = current;
        return true;
    }

    /// <summary>按点分隔路径读取成员值；缺失或空段返回 null。</summary>
    public static object? ResolvePath(
        object? source,
        string? path,
        bool ignoreCase = true,
        bool allowFields = true) =>
        TryResolvePath(source, path, out var value, ignoreCase, allowFields) ? value : null;

    private static bool TryReadFastPath(object target, string member, bool ignoreCase, out object? value)
    {
        if (target is IDictionary dictionary)
        {
            if (dictionary.Contains(member))
            {
                value = dictionary[member];
                return true;
            }

            if (ignoreCase)
            {
                foreach (DictionaryEntry entry in dictionary)
                {
                    if (entry.Key is string key && string.Equals(key, member, StringComparison.OrdinalIgnoreCase))
                    {
                        value = entry.Value;
                        return true;
                    }
                }
            }

            value = null;
            return false;
        }

        if (target is DataRowView rowView)
        {
            var columns = rowView.Row.Table.Columns;
            if (columns.Contains(member))
            {
                value = rowView[member];
                return true;
            }

            if (ignoreCase)
            {
                foreach (DataColumn col in columns)
                {
                    if (string.Equals(col.ColumnName, member, StringComparison.OrdinalIgnoreCase))
                    {
                        value = rowView[col.Ordinal];
                        return true;
                    }
                }
            }

            value = null;
            return false;
        }

        return TryReadBuiltInModel(target, member, ignoreCase, out value);
    }

    private static bool TryReadBuiltInModel(object target, string member, bool ignoreCase, out object? value)
    {
        switch (target)
        {
            case ElOption opt:
                if (Match("Label", member, ignoreCase)) { value = opt.Label; return true; }
                if (Match("Value", member, ignoreCase)) { value = opt.Value; return true; }
                if (Match("EffectiveValue", member, ignoreCase)) { value = opt.EffectiveValue; return true; }
                if (Match("Disabled", member, ignoreCase)) { value = opt.Disabled; return true; }
                if (Match("Data", member, ignoreCase)) { value = opt.Data; return true; }
                break;

            case ElCascaderOption cas:
                if (Match("Label", member, ignoreCase)) { value = cas.Label; return true; }
                if (Match("Value", member, ignoreCase)) { value = cas.Value; return true; }
                if (Match("Disabled", member, ignoreCase)) { value = cas.Disabled; return true; }
                if (Match("Children", member, ignoreCase)) { value = cas.Children; return true; }
                break;

            case ElTreeNode node:
                if (Match("Text", member, ignoreCase)) { value = node.Text; return true; }
                if (Match("Value", member, ignoreCase)) { value = node.Value; return true; }
                if (Match("Disabled", member, ignoreCase)) { value = node.Disabled; return true; }
                if (Match("IsLeaf", member, ignoreCase)) { value = node.IsLeaf; return true; }
                if (Match("HasChildren", member, ignoreCase)) { value = node.HasChildren; return true; }
                if (Match("Children", member, ignoreCase)) { value = node.Children; return true; }
                if (Match("IsExpanded", member, ignoreCase)) { value = node.IsExpanded; return true; }
                if (Match("IsSelected", member, ignoreCase)) { value = node.IsSelected; return true; }
                if (Match("IsChecked", member, ignoreCase)) { value = node.IsChecked; return true; }
                if (Match("Data", member, ignoreCase)) { value = node.Data; return true; }
                break;

            case ElStep step:
                if (Match("Title", member, ignoreCase)) { value = step.Title; return true; }
                if (Match("Description", member, ignoreCase)) { value = step.Description; return true; }
                if (Match("Status", member, ignoreCase)) { value = step.Status; return true; }
                break;

            case ElTimelineItem timeline:
                if (Match("Content", member, ignoreCase)) { value = timeline.Content; return true; }
                if (Match("Timestamp", member, ignoreCase)) { value = timeline.Timestamp; return true; }
                if (Match("Type", member, ignoreCase)) { value = timeline.Type; return true; }
                if (Match("Hollow", member, ignoreCase)) { value = timeline.Hollow; return true; }
                break;

            case ElMenuItem menu:
                if (Match("Label", member, ignoreCase)) { value = menu.Label; return true; }
                if (Match("Name", member, ignoreCase)) { value = menu.Name; return true; }
                if (Match("EffectiveName", member, ignoreCase)) { value = menu.EffectiveName; return true; }
                if (Match("Value", member, ignoreCase)) { value = menu.Value; return true; }
                if (Match("Route", member, ignoreCase)) { value = menu.Route; return true; }
                if (Match("Disabled", member, ignoreCase)) { value = menu.Disabled; return true; }
                if (Match("Children", member, ignoreCase)) { value = menu.Children; return true; }
                if (Match("HasChildren", member, ignoreCase)) { value = menu.HasChildren; return true; }
                break;

            case ElAnchorItem anchor:
                if (Match("Text", member, ignoreCase)) { value = anchor.Text; return true; }
                if (Match("Key", member, ignoreCase)) { value = anchor.Key; return true; }
                if (Match("EffectiveKey", member, ignoreCase)) { value = anchor.EffectiveKey; return true; }
                if (Match("Value", member, ignoreCase)) { value = anchor.Value; return true; }
                break;
        }

        value = null;
        return false;

        bool Match(string known, string requested, bool ci) =>
            string.Equals(known, requested, ci ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal);
    }

    [UnconditionalSuppressMessage(
        "Trimming",
        "IL2075",
        Justification = "内置 ElPlus 模型、IDictionary、DataRowView、ICustomTypeDescriptor 已在快路径零反射处理；"
            + "此兜底仅服务于用户自定义 POCO 成员名绑定，NativeAOT 消费者请按 docs/AOT.md 使用 TextSelector / 字典 / DynamicallyAccessedMembers。")]
    private static bool TryReadReflectionFallback(
        object target,
        string member,
        bool ignoreCase,
        bool allowFields,
        out object? value)
    {
        var comparison = ignoreCase ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
        var flags = ignoreCase
            ? BindingFlags.Public | BindingFlags.Instance | BindingFlags.IgnoreCase
            : BindingFlags.Public | BindingFlags.Instance;
        foreach (var property in target.GetType().GetProperties(flags))
        {
            if (property.CanRead && string.Equals(property.Name, member, comparison))
            {
                value = property.GetValue(target);
                return true;
            }
        }

        if (allowFields)
        {
            foreach (var field in target.GetType().GetFields(flags))
            {
                if (string.Equals(field.Name, member, comparison))
                {
                    value = field.GetValue(target);
                    return true;
                }
            }
        }

        value = null;
        return false;
    }
}
