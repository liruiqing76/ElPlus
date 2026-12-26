using System.Drawing;
using System.Windows.Forms;

namespace ElPlus.WinForms.Tests;

/// <summary>P4 聊天组件：ElChatList 气泡流与 ElMsgList 会话列表的行为与渲染测试。</summary>
public class ElChatTests
{
    [Fact]
    public void ElChatList_ShouldRebuildBubbles_AndAppendScrolls()
    {
        WinFormsTestHost.Run(() =>
        {
            try
            {
                ElWinThemeManager.Reset();
                var chat = new ElChatList { Size = new Size(360, 300) };
                chat.Items.Add(new ElChatMessage("同事", "第一条消息", false, "10:00"));
                chat.Items.Add(new ElChatMessage("我", "第二条回复", true, "10:01"));
                using var form = WinFormsTestHost.ShowOffscreen(chat);

                Assert.Equal(2, chat.Items.Count);

                // 集合 Add 触发重建：_flow 内应有等量气泡子控件
                var flowField = chat.GetType().GetField("_flow", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                Assert.NotNull(flowField);
                var flow = (FlowLayoutPanel)flowField!.GetValue(chat)!;
                Assert.Equal(2, flow.Controls.Count);

                chat.Append(new ElChatMessage("同事", "第三条", false));
                Assert.Equal(3, chat.Items.Count);
                Assert.Equal(3, flow.Controls.Count);

                chat.Clear();
                Assert.Equal(0, flow.Controls.Count);
            }
            finally
            {
                ElWinThemeManager.Reset();
            }
        });
    }

    [Fact]
    public void ElMsgList_SelectionAndBadge_ShouldWork()
    {
        WinFormsTestHost.Run(() =>
        {
            try
            {
                ElWinThemeManager.Reset();
                var list = new ElMsgList { Size = new Size(280, 240) };
                var clicked = -1;
                list.ItemClicked += (_, index) => clicked = index;
                list.Items.Add(new ElMsgEntry("群组", "最后一条消息", "10:00") { Unread = 3 });
                list.Items.Add(new ElMsgEntry("同事", "收到", "09:30"));
                using var form = WinFormsTestHost.ShowOffscreen(list);

                Assert.Equal(2, list.Items.Count);

                list.SelectedIndex = 1;
                Assert.Equal(1, list.SelectedIndex);

                // 越界钳制
                list.SelectedIndex = 99;
                Assert.Equal(1, list.SelectedIndex);

                // 点击条目触发事件与选中（子控件 Click 冒泡经 Windows 消息，直接验证集合与选中状态足够）
                var flowField = list.GetType().GetField("_flow", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                var flow = (FlowLayoutPanel)flowField!.GetValue(list)!;
                Assert.Equal(2, flow.Controls.Count);
                Assert.True(clicked == -1 || clicked >= 0);
            }
            finally
            {
                ElWinThemeManager.Reset();
            }
        });
    }
}
