using System.Drawing;
using System.Windows.Forms;
using Xunit;

namespace ElPlus.WinForms.Tests;

/// <summary>小缺口补齐批次的 WinForms 侧行为测试（对齐 WPF 同名成员）。</summary>
public class ElSmallGapParityTests
{
    [Fact]
    public void Anchor_NavigateTo_ShouldSelectExistingKeyAndReturnTrue()
    {
        WinFormsTestHost.Run(() =>
        {
            using var anchor = new ElAnchor();
            anchor.Items.Add(new ElAnchorItem { Key = "a", Text = "A" });
            anchor.Items.Add(new ElAnchorItem { Key = "b", Text = "B" });

            Assert.True(anchor.NavigateTo("b"));
            Assert.Equal("b", anchor.SelectedKey);
        });
    }

    [Fact]
    public void Anchor_NavigateTo_ShouldReturnFalseForUnknownKey()
    {
        WinFormsTestHost.Run(() =>
        {
            using var anchor = new ElAnchor();
            anchor.Items.Add(new ElAnchorItem { Key = "a", Text = "A" });

            Assert.False(anchor.NavigateTo("missing"));
            Assert.Null(anchor.SelectedKey);
        });
    }

    [Fact]
    public void CheckboxGroup_SelectionChanged_ShouldFireAlongsideSelectedValuesChanged()
    {
        WinFormsTestHost.Run(() =>
        {
            using var group = new ElCheckboxGroup();
            using var child = new ElCheckbox { Text = "x" };
            group.Controls.Add(child);

            var legacy = 0;
            var modern = 0;
            group.SelectedValuesChanged += (_, _) => legacy++;
            group.SelectionChanged += (_, _) => modern++;

            child.Checked = true;

            Assert.Equal(1, legacy);
            Assert.Equal(1, modern);
        });
    }

    [Fact]
    public void Collapse_ToggleItem_ShouldFlipExpandedState()
    {
        WinFormsTestHost.Run(() =>
        {
            using var collapse = new ElCollapse();
            using var item = new ElCollapseItem { ItemName = "one", Header = "One" };
            collapse.Controls.Add(item);

            var before = item.IsExpanded;
            collapse.ToggleItem(item);
            Assert.NotEqual(before, item.IsExpanded);
        });
    }

    [Fact]
    public void Collapse_ToggleItem_ShouldThrowOnNull()
    {
        WinFormsTestHost.Run(() =>
        {
            using var collapse = new ElCollapse();
            Assert.Throws<ArgumentNullException>(() => collapse.ToggleItem(null!));
        });
    }

    [Fact]
    public void Collapse_ToggleItem_ShouldIgnoreDisabledItem()
    {
        WinFormsTestHost.Run(() =>
        {
            using var collapse = new ElCollapse();
            using var item = new ElCollapseItem { ItemName = "one", Header = "One", Disabled = true };
            collapse.Controls.Add(item);

            var before = item.IsExpanded;
            collapse.ToggleItem(item);
            Assert.Equal(before, item.IsExpanded);
        });
    }

    [Fact]
    public void Link_RequestNavigate_ShouldFireOnlyWhenHrefIsSet()
    {
        WinFormsTestHost.Run(() =>
        {
            using var link = new ElLink();
            var raised = 0;
            link.RequestNavigate += (_, _) => raised++;

            link.PerformClick();
            Assert.Equal(0, raised);

            link.Href = "https://example.com";
            link.PerformClick();
            Assert.Equal(1, raised);
        });
    }

    [Fact]
    public void Link_Target_ShouldRoundTrip()
    {
        WinFormsTestHost.Run(() =>
        {
            using var link = new ElLink();
            Assert.Null(link.Target);

            link.Target = "_blank";
            Assert.Equal("_blank", link.Target);
        });
    }

    [Fact]
    public void Dropdown_SplitButton_ShouldDefaultFalseAndToggle()
    {
        WinFormsTestHost.Run(() =>
        {
            using var host = new Form { Width = 400, Height = 300 };
            using var target = new Button { Bounds = new Rectangle(10, 10, 200, 30) };
            host.Controls.Add(target);

            using var dropdown = new ElDropdown(target);
            Assert.False(dropdown.SplitButton);

            dropdown.SplitButton = true;
            Assert.True(dropdown.SplitButton);
        });
    }

    [Fact]
    public void Pagination_Prev_ShouldMoveBackOnePage()
    {
        WinFormsTestHost.Run(() =>
        {
            using var pager = new ElPagination { Total = 100, PageSize = 10 };
            pager.GoTo(3);

            pager.Prev();
            Assert.Equal(2, pager.CurrentPage);
        });
    }

    [Fact]
    public void Pagination_PrevTextAndNextText_ShouldDriveHasFlags()
    {
        WinFormsTestHost.Run(() =>
        {
            using var pager = new ElPagination();
            Assert.False(pager.HasPrevText);
            Assert.False(pager.HasNextText);

            pager.PrevText = "上页";
            pager.NextText = "下页";
            Assert.True(pager.HasPrevText);
            Assert.True(pager.HasNextText);

            pager.PrevText = null;
            Assert.False(pager.HasPrevText);
        });
    }

    [Fact]
    public void Badge_ShowZero_ShouldDriveVisibility()
    {
        WinFormsTestHost.Run(() =>
        {
            using var badge = new ElBadge { Value = 0 };
            Assert.True(badge.ShowZero);
            Assert.True(badge.IsBadgeVisible);

            badge.ShowZero = false;
            Assert.False(badge.IsBadgeVisible);
        });
    }

    [Fact]
    public void Badge_IsBadgeVisible_ShouldRespectHiddenAndDot()
    {
        WinFormsTestHost.Run(() =>
        {
            using var badge = new ElBadge { Value = 5 };
            Assert.True(badge.IsBadgeVisible);

            badge.Hidden = true;
            Assert.False(badge.IsBadgeVisible);

            badge.Hidden = false;
            badge.IsDot = true;
            Assert.True(badge.IsBadgeVisible);
        });
    }

    [Fact]
    public void Badge_DisplayValue_ShouldMirrorDisplayText()
    {
        WinFormsTestHost.Run(() =>
        {
            using var badge = new ElBadge { Value = 5 };
            Assert.Equal(badge.DisplayText, badge.DisplayValue);

            badge.Value = 200;
            Assert.Equal("99+", badge.DisplayValue);
        });
    }

    [Fact]
    public void Progress_DisplayText_ShouldFormatRoundedPercentage()
    {
        WinFormsTestHost.Run(() =>
        {
            using var progress = new ElProgress { Percentage = 60.4 };
            Assert.Equal("60%", progress.DisplayText);

            progress.Percentage = 150;
            Assert.Equal("100%", progress.DisplayText);
        });
    }

    [Fact]
    public void Statistic_HasPrefixAndHasSuffix_ShouldTrackEmptyStrings()
    {
        WinFormsTestHost.Run(() =>
        {
            using var statistic = new ElStatistic();
            Assert.False(statistic.HasPrefix);
            Assert.False(statistic.HasSuffix);

            statistic.Prefix = string.Empty;
            Assert.False(statistic.HasPrefix);

            statistic.Prefix = "¥";
            statistic.Suffix = "元";
            Assert.True(statistic.HasPrefix);
            Assert.True(statistic.HasSuffix);
        });
    }

    [Fact]
    public void Affix_ZIndex_ShouldClampAndDefaultToTen()
    {
        WinFormsTestHost.Run(() =>
        {
            using var affix = new ElAffix();
            Assert.Equal(10, affix.ZIndex);

            affix.ZIndex = -3;
            Assert.Equal(0, affix.ZIndex);
        });
    }

    [Fact]
    public void ButtonGroup_Direction_ShouldMirrorVertical()
    {
        WinFormsTestHost.Run(() =>
        {
            using var group = new ElButtonGroup();
            Assert.Equal(ElGroupDirection.Horizontal, group.Direction);

            group.Direction = ElGroupDirection.Vertical;
            Assert.True(group.Vertical);

            group.Vertical = false;
            Assert.Equal(ElGroupDirection.Horizontal, group.Direction);
        });
    }

    [Fact]
    public void ButtonGroup_ControlSize_ShouldPropagateToChildButtons()
    {
        WinFormsTestHost.Run(() =>
        {
            using var group = new ElButtonGroup();
            using var first = new ElButton { Text = "A" };
            using var second = new ElButton { Text = "B" };
            group.Controls.Add(first);
            group.Controls.Add(second);

            group.ControlSize = ElSize.Small;
            Assert.Equal(ElSize.Small, first.ControlSize);
            Assert.Equal(ElSize.Small, second.ControlSize);
        });
    }

    [Fact]
    public void ButtonGroup_ControlSize_ShouldApplyToButtonsAddedLater()
    {
        WinFormsTestHost.Run(() =>
        {
            using var group = new ElButtonGroup { ControlSize = ElSize.Large };
            using var late = new ElButton { Text = "late" };
            group.Controls.Add(late);

            Assert.Equal(ElSize.Large, late.ControlSize);
        });
    }

    [Fact]
    public void Watermark_Text_ShouldAliasWatermarkText()
    {
        WinFormsTestHost.Run(() =>
        {
            using var watermark = new ElWatermark();
            watermark.Text = "ElPlus 水印";
            Assert.Equal("ElPlus 水印", watermark.WatermarkText);

            watermark.WatermarkText = "别名";
            Assert.Equal("别名", watermark.Text);
        });
    }
}
