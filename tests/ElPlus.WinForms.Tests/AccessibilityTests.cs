using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace ElPlus.WinForms.Tests;

/// <summary>P2-6：关键 WinForms 控件的 AccessibleObject 名称、角色、值与选择 / 展开状态。</summary>
public class AccessibilityTests
{
    [Fact]
    public void ElSelect_ShouldExposeOptionsSelectionStateAndValue()
    {
        WinFormsTestHost.Run(() =>
        {
            using var select = new ElSelect { AccessibleName = "城市" };
            select.Items.Add(new ElOption("北京", "bj"));
            select.Items.Add(new ElOption("上海", "sh"));
            select.Items.Add(new ElOption("禁用", "x") { Disabled = true });
            _ = select.Handle;

            var accessible = select.AccessibilityObject;
            Assert.Equal("城市", accessible.Name);
            Assert.Equal(AccessibleRole.ComboBox, accessible.Role);
            Assert.True((accessible.State & AccessibleStates.Collapsed) != 0);
            Assert.Equal(3, accessible.GetChildCount());

            var first = accessible.GetChild(0);
            Assert.NotNull(first);
            Assert.Equal("北京", first!.Name);
            Assert.Equal(AccessibleRole.ListItem, first.Role);

            var disabled = accessible.GetChild(2);
            Assert.NotNull(disabled);
            Assert.True((disabled!.State & AccessibleStates.Unavailable) != 0);

            select.SelectedIndex = 1;
            Assert.Equal("上海", accessible.Value);
            var second = accessible.GetChild(1);
            Assert.NotNull(second);
            Assert.True((second!.State & AccessibleStates.Selected) != 0);

            select.Multiple = true;
            Assert.Equal(AccessibleRole.List, accessible.Role);
            select.Select(select.Items[0]);
            Assert.True((accessible.GetChild(0)!.State & AccessibleStates.Selected) != 0);
            Assert.True((accessible.GetChild(1)!.State & AccessibleStates.Selected) != 0);
            Assert.Contains("北京", accessible.Value);
            Assert.Contains("上海", accessible.Value);

            select.ClearSelection();
            Assert.Equal(string.Empty, accessible.Value);
            Assert.True((accessible.GetChild(0)!.State & AccessibleStates.Selected) == 0);

            accessible.GetChild(0)!.DoDefaultAction();
            Assert.True((accessible.GetChild(0)!.State & AccessibleStates.Selected) != 0);
        });
    }

    [Fact]
    public void ElTable_ShouldExposeRowsCellsAndSelectionState()
    {
        WinFormsTestHost.Run(() =>
        {
            using var table = new ElTable { AccessibleName = "员工表", Width = 420, Height = 200 };
            table.Columns.Add(new ElTableColumn("姓名", "Name", 120));
            table.Columns.Add(new ElTableColumn("城市", "City", 120));
            var alice = new Dictionary<string, object?> { ["Name"] = "Alice", ["City"] = "北京" };
            var bob = new Dictionary<string, object?> { ["Name"] = "Bob", ["City"] = "上海" };
            table.Items.Add(alice);
            table.Items.Add(bob);
            _ = table.Handle;

            var accessible = table.AccessibilityObject;
            Assert.Equal(AccessibleRole.Table, accessible.Role);
            Assert.Equal("员工表", accessible.Name);
            Assert.Equal("共 2 行", accessible.Description);
            Assert.Equal(2, accessible.GetChildCount());

            var firstRow = accessible.GetChild(0);
            Assert.NotNull(firstRow);
            Assert.Equal(AccessibleRole.Row, firstRow!.Role);
            Assert.Contains("Alice", firstRow.Name);
            Assert.Contains("北京", firstRow.Name);
            Assert.Equal(2, firstRow.GetChildCount());

            var firstCell = firstRow.GetChild(0);
            Assert.NotNull(firstCell);
            Assert.Equal(AccessibleRole.Cell, firstCell!.Role);
            Assert.Equal("Alice", firstCell.Name);
            Assert.Equal("姓名", firstCell.Description);

            table.SetRowSelected(alice, true);
            Assert.True((accessible.GetChild(0)!.State & AccessibleStates.Selected) != 0);
            Assert.True((accessible.GetChild(0)!.GetChild(0)!.State & AccessibleStates.Selected) != 0);

            table.SelectedIndex = 1;
            Assert.True((accessible.GetChild(1)!.State & AccessibleStates.Focused) != 0);

            table.ClearSelection();
            Assert.True((accessible.GetChild(0)!.State & AccessibleStates.Selected) == 0);
            Assert.True((accessible.GetChild(0)!.GetChild(0)!.State & AccessibleStates.Selected) == 0);

            table.SetCurrentRow(null);
            Assert.True((accessible.GetChild(1)!.State & AccessibleStates.Focused) == 0);
        });
    }

    [Fact]
    public void ElTree_ShouldExposeHierarchyExpandCheckAndDisabledStates()
    {
        WinFormsTestHost.Run(() =>
        {
            using var tree = new ElTree { AccessibleName = "组织架构", Checkable = true };
            var root = new ElTreeNode("总部") { Value = "hq" };
            var research = new ElTreeNode("研发") { Value = "rd" };
            var market = new ElTreeNode("市场") { Value = "mk", Disabled = true };
            root.Children.Add(research);
            root.Children.Add(market);
            tree.Nodes.Add(root);
            _ = tree.Handle;

            var accessible = tree.AccessibilityObject;
            Assert.Equal("组织架构", accessible.Name);
            Assert.Equal(AccessibleRole.Outline, accessible.Role);
            Assert.Equal(1, accessible.GetChildCount());

            var rootNode = accessible.GetChild(0);
            Assert.NotNull(rootNode);
            Assert.Equal("总部", rootNode!.Name);
            Assert.Equal(AccessibleRole.OutlineItem, rootNode.Role);
            Assert.True((rootNode.State & AccessibleStates.Collapsed) != 0);
            Assert.Equal(2, rootNode.GetChildCount());

            tree.ExpandNode(root);
            Assert.True((accessible.GetChild(0)!.State & AccessibleStates.Expanded) != 0);

            tree.SelectNode(research);
            var researchNode = accessible.GetChild(0)!.GetChild(0);
            Assert.NotNull(researchNode);
            Assert.Equal("研发", researchNode!.Name);
            Assert.True((researchNode.State & AccessibleStates.Selected) != 0);
            Assert.Equal("研发", accessible.Value);

            tree.SetChecked(research, true);
            Assert.True((accessible.GetChild(0)!.GetChild(0)!.State & AccessibleStates.Checked) != 0);
            Assert.True((accessible.GetChild(0)!.State & AccessibleStates.Indeterminate) != 0);

            var marketNode = accessible.GetChild(0)!.GetChild(1);
            Assert.NotNull(marketNode);
            Assert.Equal("市场", marketNode!.Name);
            Assert.True((marketNode.State & AccessibleStates.Unavailable) != 0);

            tree.Filterable = true;
            tree.FilterText = "研发";
            Assert.Contains(research, tree.VisibleNodes);
        });
    }

    [Fact]
    public void ElDatePicker_ShouldExposeNameValueAndPopupState()
    {
        WinFormsTestHost.Run(() =>
        {
            try
            {
                var picker = new ElDatePicker
                {
                    AccessibleName = "出生日期",
                    Value = new DateTime(2026, 12, 24),
                    Width = 220,
                    Height = 32,
                };
                using var form = WinFormsTestHost.ShowOffscreen(picker, 320, 120);

                var accessible = picker.AccessibilityObject;
                Assert.Equal("出生日期", accessible.Name);
                Assert.Equal(AccessibleRole.ComboBox, accessible.Role);
                Assert.Equal("2026-12-24", accessible.Value);
                Assert.True((accessible.State & AccessibleStates.Collapsed) != 0);

                picker.Value = new DateTime(2026, 12, 25);
                Assert.Equal("2026-12-25", accessible.Value);

                picker.OpenPanel();
                WinFormsTestHost.DoEvents();
                Assert.True((accessible.State & AccessibleStates.Expanded) != 0);
                Assert.Equal("关闭日历", accessible.DefaultAction);

                accessible.DoDefaultAction();
                WinFormsTestHost.DoEvents();
                Assert.True((accessible.State & AccessibleStates.Collapsed) != 0);

                picker.Enabled = false;
                Assert.True((accessible.State & AccessibleStates.Unavailable) != 0);

                picker.Enabled = true;
                picker.ClearSelection();
                Assert.Equal(string.Empty, accessible.Value);
            }
            finally
            {
                ElWinOverlayManager.CloseAll();
                ElWinThemeManager.Reset();
            }
        });
    }
}
