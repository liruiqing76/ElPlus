using System.Drawing;

namespace ElPlus.WinForms;

/// <summary>
/// 编辑器字体跟踪器：按（字体族、DIP 字号、样式、DPI 缩放）四元组复用字体实例。
/// WinForms 的 <see cref="Control.Font"/> setter 对「<see cref="Font.Equals"/> 相等」的字体赋值是空操作
/// （不替换引用也不触发 <c>FontChanged</c>）；若沿用「先赋新字体再释放旧字体」的写法，参数未变时
/// 旧字体仍被编辑器引用却被释放，控件绘制（如 TextBox 占位符）时抛出
/// <see cref="ArgumentException"/>（Parameter is not valid）。
/// 因此参数未变化时必须直接复用当前实例；参数变化时新旧字体必然不相等、赋值必然生效，
/// 此时释放旧字体才安全。
/// </summary>
internal sealed class ElTrackedFont : IDisposable
{
    private Font? _font;
    private (string Family, float Dip, FontStyle Style, float Dpi)? _key;

    /// <summary>取编辑器字体；参数未变时返回既有实例，任一参数变化时重建字体并释放旧实例。</summary>
    /// <param name="theme">当前主题快照，提供字体族。</param>
    /// <param name="dipSize">DIP 字号（随主题令牌解析）。</param>
    /// <param name="style">字体样式。</param>
    /// <param name="dpiScale">DPI 缩放比例（96 DPI = 1）。</param>
    /// <returns>可安全赋给编辑器控件的字体实例。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="theme"/> 为 null。</exception>
    public Font Get(ElWinTheme theme, float dipSize, FontStyle style, float dpiScale)
    {
        ArgumentNullException.ThrowIfNull(theme);
        var key = (theme.DefaultFontFamily, dipSize, style, dpiScale);
        if (_font is not null && _key == key)
        {
            return _font;
        }

        // 先建新再放旧：CreateFont 抛异常时保持原有状态不变（失败原子）。
        var newFont = theme.CreateFont(dipSize, style, dpiScale);
        var old = _font;
        _font = newFont;
        _key = key;
        old?.Dispose();
        return newFont;
    }

    /// <inheritdoc />
    public void Dispose()
    {
        _font?.Dispose();
        _font = null;
        _key = null;
    }
}
