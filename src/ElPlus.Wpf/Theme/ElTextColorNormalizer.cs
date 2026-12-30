using System.Windows;
using System.Windows.Documents;
using System.Windows.Media;

namespace ElPlus;

/// <summary>
/// 富文本载入后的前景色归一化工具：
/// RTF / XAML 反序列化时，WPF 会把默认正文写成显式黑色（如 RTF 的 <c>\cf2</c>），
/// 导致切换深色主题后文字仍是黑色。这里把显式黑色的前景本地值清掉，使其继承控件 Foreground 并跟随主题。
/// </summary>
internal static class ElTextColorNormalizer
{
    /// <summary>清掉文档中显式黑色的前景本地值，保留其它显式颜色（如蓝色链接）。</summary>
    /// <param name="document">刚完成反序列化的 FlowDocument。</param>
    public static void ClearDefaultBlack(FlowDocument document)
    {
        if (document is null)
        {
            return;
        }

        var pending = new Stack<TextElement>();
        foreach (var block in document.Blocks)
        {
            pending.Push(block);
        }

        while (pending.Count > 0)
        {
            var element = pending.Pop();
            var local = element.ReadLocalValue(TextElement.ForegroundProperty);
            if (local is SolidColorBrush { Color: var color } && color == Colors.Black)
            {
                element.ClearValue(TextElement.ForegroundProperty);
            }

            foreach (var child in LogicalTreeHelper.GetChildren(element).OfType<TextElement>())
            {
                pending.Push(child);
            }
        }
    }
}
