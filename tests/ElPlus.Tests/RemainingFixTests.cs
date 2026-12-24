using System.Windows;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Controls;
using System.Windows.Media;

namespace ElPlus.Tests;

/// <summary>M-51 ~ M-53 收尾项测试：树拖拽、进度条条纹流动、输入框自动化。</summary>
public class RemainingFixTests
{
    private static ElTreeNode Node(string label, params ElTreeNode[] children)
    {
        var node = new ElTreeNode { Label = label, Value = label };
        foreach (var child in children)
        {
            node.Children.Add(child);
        }

        return node;
    }

    [Fact]
    public void M51_Tree_MoveNode_ShouldReorderAndReparent()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var a1 = Node("A1");
            var a2 = Node("A2");
            var b1 = Node("B1");
            var rootA = Node("A", a1, a2);
            var rootB = Node("B", b1);
            var tree = new ElTree();
            tree.Nodes.Add(rootA);
            tree.Nodes.Add(rootB);

            Assert.False(tree.Draggable);
            Assert.True(tree.MoveNode(a1, rootB, ElTreeDropType.Inner));
            Assert.DoesNotContain(a1, rootA.Children);
            Assert.Contains(a1, rootB.Children);
            Assert.True(rootB.IsExpanded);

            Assert.True(tree.MoveNode(rootB, rootA, ElTreeDropType.Before));
            Assert.Same(rootB, tree.Nodes[0]);
            Assert.Same(rootA, tree.Nodes[1]);

            Assert.True(tree.MoveNode(b1, rootA, ElTreeDropType.After));
            Assert.Same(b1, tree.Nodes[^1]);

            Assert.False(tree.MoveNode(rootB, a1, ElTreeDropType.Inner));
            Assert.Contains(a1, rootB.Children);

            var blocked = 0;
            tree.AllowNodeDrop = (source, target, dropType) =>
            {
                blocked++;
                return false;
            };
            Assert.False(tree.MoveNode(a2, rootB, ElTreeDropType.Inner));
            Assert.True(blocked > 0);
            Assert.Contains(a2, rootA.Children);

            var events = new List<ElTreeDropType>();
            tree.AllowNodeDrop = (_, _, type) =>
            {
                events.Add(type);
                return true;
            };
            tree.Draggable = true;
            Assert.True(tree.AllowNodeDrop(a2, rootB, ElTreeDropType.After));
            Assert.Equal(new[] { ElTreeDropType.After }, events);
        });
    }

    [Fact]
    public void M52_Progress_StripedFlow_ShouldAnimateAndStop()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var progress = new ElProgress
            {
                Percentage = 50,
                Striped = true,
                StripedFlow = true,
                Duration = 1,
            };
            Assert.Equal(1d, progress.Duration);
            var window = Wpf.ShowOffscreen(progress, 320, 80);
            try
            {
                Wpf.DoEvents();
                var offset = FindStripeOffset(progress);
                Assert.NotNull(offset);
                Assert.True(offset!.HasAnimatedProperties);

                progress.StripedFlow = false;
                progress.Duration = 0;
                Wpf.DoEvents();
                Assert.False(offset.HasAnimatedProperties);

                progress.Duration = 2;
                Wpf.DoEvents();
                Assert.True(offset.HasAnimatedProperties);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    private static TranslateTransform? FindStripeOffset(ElProgress progress)
    {
        if (progress.Template.FindName(ElProgress.PartStripeOffset, progress) is TranslateTransform named)
        {
            return named;
        }

        var stripes = progress.Template.FindName(ElProgress.PartStripes, progress) as Border;
        return stripes?.Child is Border inner ? inner.RenderTransform as TranslateTransform : null;
    }

    [Fact]
    public void M53_AutomationPeers_ShouldExposeValueAndControlTypes()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var input = new ElInput { Text = "abc", Placeholder = "请输入" };
            var window = Wpf.ShowOffscreen(input, 240, 60);
            try
            {
                Wpf.DoEvents();
                var peer = UIElementAutomationPeer.CreatePeerForElement(input);
                var inputPeer = Assert.IsType<ElInputAutomationPeer>(peer);
                Assert.Equal(AutomationControlType.Edit, inputPeer.GetAutomationControlType());
                Assert.Equal("请输入", inputPeer.GetName());

                var provider = Assert.IsAssignableFrom<IValueProvider>(
                    inputPeer.GetPattern(PatternInterface.Value));
                Assert.Equal("abc", provider.Value);
                Assert.False(provider.IsReadOnly);
                provider.SetValue("xyz");
                Assert.Equal("xyz", input.Text);

                input.Readonly = true;
                Assert.True(provider.IsReadOnly);
                Assert.Throws<InvalidOperationException>(() => provider.SetValue("blocked"));

                Assert.NotNull(UIElementAutomationPeer.CreatePeerForElement(new ElButton { Content = "确定" }));
                Assert.NotNull(UIElementAutomationPeer.CreatePeerForElement(new ElCheckbox { Content = "勾选" }));
                Assert.NotNull(UIElementAutomationPeer.CreatePeerForElement(new ElRadio { Content = "单选" }));
                Assert.NotNull(UIElementAutomationPeer.CreatePeerForElement(new ElSwitch()));
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }
}
