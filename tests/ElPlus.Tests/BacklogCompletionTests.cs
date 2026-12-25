using System.IO;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;

namespace ElPlus.Tests;

/// <summary>BACKLOG 收尾项测试：Mention / Splitter / Typography 复制 / Tree 批量添加 / 自动化模式 / API 审计。</summary>
public class BacklogCompletionTests
{
    private sealed class RowItem
    {
        public string Name { get; init; } = string.Empty;
    }

    [Fact]
    public void Mention_ShouldOpenSuggestionsAndCloseWhenTextCleared()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var mention = new ElMention { Width = 240 };
            mention.Options.Add("Alice");
            mention.Options.Add("Bob");
            mention.Options.Add("Alfred");

            var window = Wpf.ShowOffscreen(mention, 320, 180);
            try
            {
                Wpf.DoEvents();
                Assert.NotNull(mention.Template);
                Assert.NotNull(mention.Template!.FindName(ElMention.PartInput, mention));

                var input = Assert.IsType<TextBox>(mention.Template!.FindName(ElMention.PartInput, mention));
                input.Text = "@a";
                input.CaretIndex = input.Text.Length;
                mention.RefreshSuggestions();
                Wpf.DoEvents();
                Assert.True(mention.IsDropDownOpen, $"text={input.Text}, caret={input.CaretIndex}, count={OverlayManager.GetOpenCount(window)}, options={mention.Options.Count}, mentionText={mention.Text}");
                Assert.Equal(1, OverlayManager.GetOpenCount(window));

                input.Text = string.Empty;
                mention.RefreshSuggestions();
                Wpf.DoEvents();
                Assert.False(mention.IsDropDownOpen);
                Assert.Equal(0, OverlayManager.GetOpenCount(window));
            }
            finally
            {
                OverlayManager.CloseAll(window);
                window.Close();
            }
        });
    }

    [Fact]
    public void Splitter_ShouldClampRatioAndRespondToDrag()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var splitter = new ElSplitter
            {
                Width = 400,
                Height = 200,
                First = new Border(),
                Second = new Border(),
                Ratio = 0.5,
            };
            splitter.Ratio = 2;
            Assert.Equal(1, splitter.Ratio);
            splitter.Ratio = 0.5;

            var window = Wpf.ShowOffscreen(splitter, 420, 240);
            try
            {
                Wpf.DoEvents();
                splitter.UpdateLayout();
                var thumb = Assert.IsType<Thumb>(splitter.Template!.FindName(ElSplitter.PartDivider, splitter));
                var grid = Assert.IsType<Grid>(splitter.Template!.FindName(ElSplitter.PartGrid, splitter));
                Assert.NotNull(grid);
                Assert.True(splitter.Ratio > 0);

                thumb.RaiseEvent(new DragDeltaEventArgs(40, 0) { RoutedEvent = Thumb.DragDeltaEvent });
                Wpf.DoEvents();
                Assert.True(splitter.Ratio > 0.5);

                splitter.Orientation = ElSplitterOrientation.Vertical;
                Wpf.DoEvents();
                Assert.Equal(ElSplitterOrientation.Vertical, splitter.Orientation);
            }
            finally
            {
                window.Close();
            }
        });
    }

    [Fact]
    public void Typography_CopyableShouldCopyAndRaiseCopied()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var text = new ElText { Text = "ElPlus", Copyable = true };
            Assert.Equal(Cursors.Hand, text.Cursor);
            var copied = 0;
            text.Copied += (_, _) => copied++;
            Assert.True(text.Copy());
            Assert.Equal(1, copied);
            Assert.Equal("ElPlus", Clipboard.GetText());

            var empty = new ElParagraph();
            Assert.False(empty.Copy());

            var title = new ElTitle { Text = "标题", Copyable = true };
            Assert.Equal(Cursors.Hand, title.Cursor);
            Assert.True(title.Copy());
        });
    }

    [Fact]
    public void Tree_AddRangeShouldAppendAllNodesAndRebuildVisible()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var tree = new ElTree();
            var nodes = Enumerable.Range(0, 200).Select(i => new ElTreeNode { Label = $"节点 {i}" }).ToList();
            tree.AddRange(nodes);
            Assert.Equal(200, tree.Nodes.Count);
            Assert.Equal(200, tree.VisibleNodes.Count);
            Assert.Equal("节点 0", tree.VisibleNodes[0].Label);
        });
    }

    [Fact]
    public void TableAutomationPeer_ShouldExposeGridAndSelectionPatterns()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var table = new ElTable { ShowSelection = true };
            table.Columns.Add(new ElTableColumn { Header = "名称", BindingPath = nameof(RowItem.Name) });
            table.ItemsSource = new[] { new RowItem { Name = "A" }, new RowItem { Name = "B" } };
            var window = Wpf.ShowOffscreen(table, 400, 240);
            try
            {
                Wpf.DoEvents();
                var peer = new ElTableAutomationPeer(table);
                Assert.Equal(2, peer.RowCount);
                Assert.Equal(1, peer.ColumnCount);
                Assert.True(peer.CanSelectMultiple);
                Assert.Equal("A", peer.GetItem(0, 0).GetPropertyValue(AutomationElementIdentifiers.NameProperty.Id));
                Assert.Same(peer, peer.GetPattern(PatternInterface.Grid));
                Assert.Same(peer, peer.GetPattern(PatternInterface.Selection));
                var grid = Assert.IsAssignableFrom<IGridProvider>(peer);
                Assert.Equal(2, grid.RowCount);
                Assert.Equal(1, grid.ColumnCount);
                Assert.Empty(peer.GetSelection());
            }
            finally
            {
                window.Close();
            }
        });
    }

    [Fact]
    public void MenuAndTreePeers_ShouldExposeChildPeers()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var menu = new ElMenu();
            menu.Items.Add(new ElMenuItem { Name = "home", Title = "首页" });
            var sub = new ElSubMenu { Name = "system", Title = "系统" };
            sub.Children.Add(new ElMenuItem { Name = "user", Title = "用户管理" });
            menu.Items.Add(sub);

            var menuPeer = new ElMenuAutomationPeer(menu);
            var menuChildren = menuPeer.GetChildren();
            Assert.Equal(2, menuChildren.Count);
            Assert.Equal("首页", menuChildren[0].GetName());
            Assert.Equal("系统", menuChildren[1].GetName());
            var subChildren = menuChildren[1].GetChildren();
            Assert.Single(subChildren);
            Assert.Equal("用户管理", subChildren[0].GetName());

            var tree = new ElTree();
            var root = new ElTreeNode { Label = "根节点" };
            root.Children.Add(new ElTreeNode { Label = "子节点" });
            tree.AddRange(new[] { root });
            var treePeer = new ElTreeAutomationPeer(tree);
            var treeChildren = treePeer.GetChildren();
            Assert.Single(treeChildren);
            Assert.Equal("根节点", treeChildren[0].GetName());
            var expand = Assert.IsAssignableFrom<IExpandCollapseProvider>(treeChildren[0].GetPattern(PatternInterface.ExpandCollapse));
            Assert.Equal(ExpandCollapseState.Collapsed, expand.ExpandCollapseState);
            expand.Expand();
            Assert.True(root.IsExpanded);
            Assert.Equal(ExpandCollapseState.Expanded, expand.ExpandCollapseState);
        });
    }

    [Fact]
    public void OverlayOptions_OpeningDuration_ShouldDefaultToZero()
    {
        var options = new OverlayOptions();
        Assert.Equal(0, options.OpeningDuration);
        options.OpeningDuration = 120;
        Assert.Equal(120, options.OpeningDuration);
    }

    [Fact]
    public void PublicControls_ShouldAllCarryChineseXmlSummary()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "ElPlus.sln")))
        {
            dir = dir.Parent;
        }

        Assert.NotNull(dir);
        var controlsDir = Path.Combine(dir!.FullName, "src", "ElPlus.Wpf", "Controls");
        var violations = new List<string>();
        foreach (var file in Directory.GetFiles(controlsDir, "*.cs"))
        {
            var lines = File.ReadAllLines(file);
            for (var i = 0; i < lines.Length; i++)
            {
                if (!Regex.IsMatch(lines[i], @"^\s*public\s+(?:sealed\s+|abstract\s+|static\s+|partial\s+)*class\s+El\w+"))
                {
                    continue;
                }

                var block = new List<string>();
                for (var j = i - 1; j >= 0; j--)
                {
                    var line = lines[j].Trim();
                    if (line.StartsWith("///", StringComparison.Ordinal))
                    {
                        block.Add(line);
                        continue;
                    }

                    if (line.Length == 0 || line.StartsWith("[", StringComparison.Ordinal))
                    {
                        continue;
                    }

                    break;
                }

                var summary = string.Join("\n", block);
                if (!summary.Contains("<summary>", StringComparison.Ordinal) || !Regex.IsMatch(summary, "[\u4e00-\u9fff]"))
                {
                    violations.Add($"{Path.GetFileName(file)}:{i + 1} 缺少中文 XML 文档摘要");
                }
            }
        }

        Assert.True(violations.Count == 0, "公共控件缺少中文 XML 文档：\n" + string.Join("\n", violations));
    }
}
