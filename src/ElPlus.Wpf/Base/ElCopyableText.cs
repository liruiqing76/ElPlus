using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;

namespace ElPlus;

/// <summary>Typography 复制能力的公共实现：读取文本并写入剪贴板。</summary>
internal static class ElCopyableText
{
    /// <summary>读取文本块的文本（优先 <see cref="TextBlock.Text"/>，为空时从 Inlines 提取）。</summary>
    /// <param name="block">目标文本块。</param>
    public static string? ResolveText(TextBlock block)
    {
        if (!string.IsNullOrEmpty(block.Text))
        {
            return block.Text;
        }

        if (block.Inlines.Count == 0)
        {
            return null;
        }

        var text = new TextRange(block.ContentStart, block.ContentEnd).Text;
        return text.TrimEnd('\r', '\n');
    }

    /// <summary>把文本写入系统剪贴板；文本为空或剪贴板不可用时返回 false。</summary>
    /// <param name="text">要复制的文本。</param>
    public static bool TryCopy(string? text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return false;
        }

        for (var attempt = 0; attempt < 30; attempt++)
        {
            try
            {
                Clipboard.SetText(text);
                return true;
            }
            catch (Exception)
            {
                // 剪贴板可能被其他进程短暂占用，稍后重试
                Thread.Sleep(20);
            }
        }

        return false;
    }
}
