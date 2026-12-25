using System.Runtime.InteropServices;

namespace ElPlus.WinForms;

/// <summary>
/// 可复制文本的剪贴板帮助类（内部使用），对应 WPF 侧的 <c>ElCopyableText</c>。
/// <para>
/// 剪贴板是全局共享资源，可能被其它进程占用（<c>CLIPBRD_E_CANT_OPEN</c>）；
/// 这里把该异常转换为 <c>false</c>，由调用方决定是否提示，避免一次复制失败拖垮整个 UI 线程。
/// </para>
/// </summary>
internal static class ElWinCopyableText
{
    /// <summary>把文本写入剪贴板。</summary>
    /// <param name="text">待复制的文本；null 或空串直接返回 false。</param>
    /// <returns>写入成功为 true；剪贴板被占用时返回 false。</returns>
    public static bool TryCopy(string? text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return false;
        }

        try
        {
            Clipboard.SetText(text);
            return true;
        }
        catch (ExternalException)
        {
            return false;
        }
    }
}
