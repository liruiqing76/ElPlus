using System.Drawing;
using System.Windows.Forms;

namespace ElPlus.WinForms.Tests;

/// <summary>
/// <see cref="ElSelect"/> 与 WPF 版对齐的属性 / 行为测试：
/// 多选、筛选、远程搜索、标签折叠、允许创建与占位文案。
/// </summary>
public class ElSelectParityTests
{
    private static ElSelect CreateSelect()
    {
        var select = new ElSelect();
        select.Items.Add(new ElOption("Apple", "a"));
        select.Items.Add(new ElOption("Banana", "b"));
        select.Items.Add(new ElOption("Cherry", "c"));
        return select;
    }

    private static void Paint(Control control)
    {
        using var bitmap = new Bitmap(Math.Max(1, control.Width), Math.Max(1, control.Height));
        control.DrawToBitmap(bitmap, new Rectangle(0, 0, bitmap.Width, bitmap.Height));
    }

    [Fact]
    public void Multiple_ShouldCollectSelectedOptions()
    {
        WinFormsTestHost.Run(() =>
        {
            var select = CreateSelect();
            select.Multiple = true;
            using var form = WinFormsTestHost.ShowOffscreen(select, 320, 120);

            select.SelectRange(new[] { select.Items[0], select.Items[2] });

            Assert.Equal(2, select.SelectedOptions.Count);
            Assert.Equal(new object[] { "a", "c" }, select.SelectedValues.ToArray());
            Assert.Equal(AccessibleRole.List, select.AccessibleRole);
            Paint(select);
        });
    }

    [Fact]
    public void Multiple_FalseShouldKeepAtMostOneSelection()
    {
        WinFormsTestHost.Run(() =>
        {
            var select = CreateSelect();
            select.Multiple = true;
            select.SelectRange(new[] { select.Items[0], select.Items[1] });

            select.Multiple = false;

            Assert.Single(select.SelectedOptions);
            Assert.Equal(AccessibleRole.ComboBox, select.AccessibleRole);
        });
    }

    [Fact]
    public void Clear_ShouldEmptySingleAndMultiple()
    {
        WinFormsTestHost.Run(() =>
        {
            var select = CreateSelect();
            using var form = WinFormsTestHost.ShowOffscreen(select, 320, 120);

            select.SelectedIndex = 1;
            select.Clear();
            Assert.Equal(-1, select.SelectedIndex);
            Assert.Null(select.SelectedItem);

            select.Multiple = true;
            select.Select(select.Items[0]);
            select.Clear();
            Assert.Empty(select.SelectedOptions);
        });
    }

    [Fact]
    public void RemoveTag_ShouldRemoveOnlyInMultipleMode()
    {
        WinFormsTestHost.Run(() =>
        {
            var select = CreateSelect();
            select.SelectedIndex = 0;

            select.RemoveTag(select.Items[0]);
            Assert.Equal(0, select.SelectedIndex);

            select.Multiple = true;
            select.Select(select.Items[0]);
            select.RemoveTag(select.Items[0]);
            Assert.Empty(select.SelectedOptions);
        });
    }

    [Fact]
    public void MultipleLimit_ShouldBeClampedAndReported()
    {
        WinFormsTestHost.Run(() =>
        {
            var select = CreateSelect();
            select.MultipleLimit = -5;
            Assert.Equal(0, select.MultipleLimit);

            select.MultipleLimit = 2;
            Assert.Equal(2, select.MultipleLimit);
        });
    }

    [Fact]
    public void Filterable_ShouldExposeFilterTextAndMatch()
    {
        WinFormsTestHost.Run(() =>
        {
            var select = CreateSelect();
            select.Filterable = true;
            using var form = WinFormsTestHost.ShowOffscreen(select, 320, 120);

            Assert.False(select.HasFilterText);
            select.FilterText = "ban";
            Assert.True(select.HasFilterText);
            Assert.Equal("ban", select.FilterText);

            select.FilterText = string.Empty;
            Assert.False(select.HasFilterText);
            Paint(select);
        });
    }

    [Fact]
    public void FilterMethod_ShouldOverrideDefaultMatching()
    {
        WinFormsTestHost.Run(() =>
        {
            var select = CreateSelect();
            select.Filterable = true;
            select.FilterMethod = (option, text) => option.Label.StartsWith(text, StringComparison.OrdinalIgnoreCase);

            Assert.NotNull(select.FilterMethod);
            select.FilterText = "c";
            Assert.True(select.HasFilterText);
        });
    }

    [Fact]
    public void PlaceholderTexts_ShouldBeConfigurable()
    {
        WinFormsTestHost.Run(() =>
        {
            var select = CreateSelect();

            Assert.Equal("无数据", select.EmptyText);
            Assert.Equal("无匹配数据", select.NoMatchText);
            Assert.Equal("加载中", select.LoadingText);

            select.EmptyText = "空";
            select.NoMatchText = "没匹配";
            select.LoadingText = "请稍候";
            Assert.Equal("空", select.EmptyText);
            Assert.Equal("没匹配", select.NoMatchText);
            Assert.Equal("请稍候", select.LoadingText);
        });
    }

    [Fact]
    public void Loading_ShouldBeToggleable()
    {
        WinFormsTestHost.Run(() =>
        {
            var select = CreateSelect();
            Assert.False(select.Loading);
            select.Loading = true;
            Assert.True(select.Loading);
        });
    }

    [Fact]
    public void RemoteMethod_ShouldBeAssignable()
    {
        WinFormsTestHost.Run(() =>
        {
            var select = CreateSelect();
            select.Filterable = true;
            select.Remote = true;
            select.RemoteMethod = (text, _) => Task.FromResult<IReadOnlyList<ElOption>>(
                new[] { new ElOption($"remote-{text}") });

            Assert.True(select.Remote);
            Assert.NotNull(select.RemoteMethod);
        });
    }

    [Fact]
    public void CollapseTags_ShouldReportHiddenCount()
    {
        WinFormsTestHost.Run(() =>
        {
            var select = CreateSelect();
            select.Multiple = true;
            select.SelectRange(new[] { select.Items[0], select.Items[1], select.Items[2] });
            using var form = WinFormsTestHost.ShowOffscreen(select, 320, 120);

            Assert.False(select.HasCollapsedTags);
            Assert.Equal(string.Empty, select.CollapsedTagsText);

            select.CollapseTags = true;
            select.MaxCollapseTags = 1;
            Assert.True(select.HasCollapsedTags);
            Assert.Equal("+2", select.CollapsedTagsText);
            Paint(select);

            select.MaxCollapseTags = 0;
            Assert.Equal("+3", select.CollapsedTagsText);
        });
    }

    [Fact]
    public void DisplayText_ShouldReflectSelection()
    {
        WinFormsTestHost.Run(() =>
        {
            var select = CreateSelect();
            select.Placeholder = "选一个";
            Assert.Equal("选一个", select.DisplayText);

            select.SelectedIndex = 1;
            Assert.Equal("Banana", select.DisplayText);

            // 单选 → 多选：单选结果迁移成第一个标签。
            select.Multiple = true;
            Assert.Equal("Banana", select.DisplayText);

            select.SelectRange(new[] { select.Items[0] });
            Assert.Equal("Banana, Apple", select.DisplayText);
        });
    }

    [Fact]
    public void DisplayMemberPath_ShouldOverrideLabel()
    {
        WinFormsTestHost.Run(() =>
        {
            var select = CreateSelect();
            select.DisplayMemberPath = option => option.Label.ToUpperInvariant();
            select.SelectedIndex = 0;

            Assert.Equal("APPLE", select.DisplayText);
        });
    }

    [Fact]
    public void ValueMemberPath_ShouldOverrideEffectiveValue()
    {
        WinFormsTestHost.Run(() =>
        {
            var select = CreateSelect();
            select.ValueMemberPath = option => $"id:{option.EffectiveValue}";
            select.Multiple = true;
            select.Select(select.Items[0]);

            Assert.Equal("id:a", select.SelectedValues[0]);
        });
    }

    [Fact]
    public void BooleanFlags_ShouldRoundTrip()
    {
        WinFormsTestHost.Run(() =>
        {
            var select = CreateSelect();
            select.Persistent = true;
            select.AutomaticDropdown = false;
            select.DefaultFirstOption = true;
            select.FitInputWidth = false;
            select.AllowCreate = true;
            select.PrefixIcon = "?";
            select.SuffixIcon = "▾";
            select.TagType = "Success";

            Assert.True(select.Persistent);
            Assert.False(select.AutomaticDropdown);
            Assert.True(select.DefaultFirstOption);
            Assert.False(select.FitInputWidth);
            Assert.True(select.AllowCreate);
            Assert.Equal("?", select.PrefixIcon);
            Assert.Equal("▾", select.SuffixIcon);
            Assert.Equal("Success", select.TagType);
        });
    }

    [Fact]
    public void FormValue_ShouldReturnValuesInMultipleMode()
    {
        WinFormsTestHost.Run(() =>
        {
            var select = CreateSelect();
            select.Multiple = true;
            using var form = WinFormsTestHost.ShowOffscreen(select, 320, 120);

            select.SelectRange(new[] { select.Items[0], select.Items[2] });

            var value = ((IElWinFormControl)select).GetFormValue();
            Assert.IsAssignableFrom<IReadOnlyList<object?>>(value);
        });
    }

    [Fact]
    public void ClearIcon_ShouldFallBackWhenEmpty()
    {
        WinFormsTestHost.Run(() =>
        {
            var select = CreateSelect();
            Assert.Equal("×", select.ClearIcon);

            select.ClearIcon = string.Empty;
            Assert.Equal("×", select.ClearIcon);

            select.ClearIcon = "⨯";
            Assert.Equal("⨯", select.ClearIcon);
        });
    }

    [Fact]
    public void HasSelection_ShouldTrackSingleAndMultiple()
    {
        WinFormsTestHost.Run(() =>
        {
            var select = CreateSelect();
            Assert.False(select.HasSelection);

            select.SelectedIndex = 0;
            Assert.True(select.HasSelection);

            select.Multiple = true;
            Assert.True(select.HasSelection);

            select.Clear();
            Assert.False(select.HasSelection);
        });
    }

    [Fact]
    public void IsDropDownOpen_ShouldBeSettable()
    {
        WinFormsTestHost.Run(() =>
        {
            // AutomaticDropdown 默认 true，控件获得焦点会自动展开，这里关掉以隔离赋值语义。
            var select = CreateSelect();
            select.AutomaticDropdown = false;
            using var form = WinFormsTestHost.ShowOffscreen(select, 320, 120);

            Assert.False(select.IsDropDownOpen);
            select.IsDropDownOpen = true;
            Assert.True(select.IsDropDownOpen);

            select.IsDropDownOpen = false;
            Assert.False(select.IsDropDownOpen);
        });
    }

    [Fact]
    public void VisibleChange_ShouldFireOnOpenAndClose()
    {
        WinFormsTestHost.Run(() =>
        {
            var select = CreateSelect();
            select.AutomaticDropdown = false;
            using var form = WinFormsTestHost.ShowOffscreen(select, 320, 120);
            var states = new List<bool>();
            select.VisibleChange += (_, open) => states.Add(open);

            select.IsDropDownOpen = true;
            select.IsDropDownOpen = false;

            Assert.Equal(new[] { true, false }, states.ToArray());
        });
    }

    [Fact]
    public void AutomaticDropdown_ShouldOpenOnFocus()
    {
        WinFormsTestHost.Run(() =>
        {
            // 默认 true：获得焦点即展开（ShowOffscreen 会把焦点给控件）。
            var select = CreateSelect();
            var states = new List<bool>();
            select.VisibleChange += (_, open) => states.Add(open);
            using var form = WinFormsTestHost.ShowOffscreen(select, 320, 120);

            Assert.True(select.IsDropDownOpen);

            select.CloseDropdown();
            Assert.False(select.IsDropDownOpen);
            Assert.Equal(new[] { true, false }, states.ToArray());
        });
    }

    [Fact]
    public void AutomaticDropdown_FalseShouldStayClosedOnFocus()
    {
        WinFormsTestHost.Run(() =>
        {
            var select = CreateSelect();
            select.AutomaticDropdown = false;
            using var form = WinFormsTestHost.ShowOffscreen(select, 320, 120);

            Assert.True(select.Focused);
            Assert.False(select.IsDropDownOpen);
        });
    }

    [Fact]
    public void ItemsSource_ShouldReplaceItemsAndPruneSelection()
    {
        WinFormsTestHost.Run(() =>
        {
            var select = CreateSelect();
            select.Multiple = true;
            select.Select(select.Items[0]);
            select.Select(select.Items[2]);

            select.ItemsSource = new[] { new ElOption("Only") };

            Assert.Single(select.Items);
            Assert.Empty(select.SelectedOptions);
            Assert.Equal(-1, select.SelectedIndex);
        });
    }

    [Fact]
    public void Value_ShouldAliasSelectedValue()
    {
        WinFormsTestHost.Run(() =>
        {
            var select = CreateSelect();
            select.Value = "b";
            Assert.Equal("b", select.SelectedValue);
            Assert.Equal(1, select.SelectedIndex);

            select.Value = "zzz";
            Assert.Null(select.SelectedValue);
            Assert.Equal(-1, select.SelectedIndex);
        });
    }

    [Fact]
    public void SelectedLabels_ShouldTrackSelection()
    {
        WinFormsTestHost.Run(() =>
        {
            var select = CreateSelect();
            select.Multiple = true;
            select.SelectRange(new[] { select.Items[0], select.Items[1] });

            Assert.Equal(new[] { "Apple", "Banana" }, select.SelectedLabels.ToArray());
        });
    }

    [Fact]
    public void VisibleLabels_ShouldRespectFilter()
    {
        WinFormsTestHost.Run(() =>
        {
            var select = CreateSelect();
            select.Filterable = true;

            Assert.Equal(3, select.VisibleLabels.Count);
            select.FilterText = "an";
            Assert.Equal(new[] { "Banana" }, select.VisibleLabels.ToArray());
        });
    }

    [Fact]
    public void ReserveKeywordAndValueKey_ShouldRoundTrip()
    {
        WinFormsTestHost.Run(() =>
        {
            var select = CreateSelect();
            Assert.False(select.ReserveKeyword);
            select.ReserveKeyword = true;
            Assert.True(select.ReserveKeyword);

            Assert.Null(select.ValueKey);
            select.ValueKey = option => option.Label.Length;
            Assert.NotNull(select.ValueKey);
            Assert.Equal(5, select.ValueKey!(select.Items[0]));
        });
    }
}
