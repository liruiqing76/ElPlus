using System.Windows;
using System.Windows.Controls;
using ElPlus.WeChatDemo.Models;

namespace ElPlus.WeChatDemo;

/// <summary>按消息类型选择聊天气泡模板。</summary>
public sealed class MessageTemplateSelector : DataTemplateSelector
{
    public DataTemplate? TimeTemplate { get; set; }
    public DataTemplate? IncomingTemplate { get; set; }
    public DataTemplate? OutgoingTemplate { get; set; }

    public override DataTemplate? SelectTemplate(object item, DependencyObject container)
    {
        if (item is not ChatMessage message)
        {
            return base.SelectTemplate(item, container);
        }

        if (message.IsTimeSeparator)
        {
            return TimeTemplate;
        }

        return message.IsOutgoing ? OutgoingTemplate : IncomingTemplate;
    }
}
