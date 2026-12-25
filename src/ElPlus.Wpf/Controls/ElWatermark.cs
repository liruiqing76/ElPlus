using System.Windows;
using System.Windows.Controls;

namespace ElPlus;

/// <summary>
/// 水印，对应 Element Plus 的 <c>el-watermark</c>。
/// 用法：<c>&lt;el:ElWatermark Text="ElPlus"&gt;&lt;Border ... /&gt;&lt;/el:ElWatermark&gt;</c>。
/// <para>
/// 继承 <see cref="ContentControl"/>：<see cref="ContentControl.Content"/> 承载业务内容，模板在其上叠加
/// 不可命中测试的重复文字层；文字颜色 / 字号 / 透明度引用令牌，<see cref="Text"/> 为空时自动隐藏水印层。
/// </para>
/// </summary>
public class ElWatermark : ContentControl
{
    /// <summary>水印文字，默认空字符串（不显示水印）。</summary>
    public static readonly DependencyProperty TextProperty = DependencyProperty.Register(
        nameof(Text),
        typeof(string),
        typeof(ElWatermark),
        new FrameworkPropertyMetadata(string.Empty));

    static ElWatermark()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(ElWatermark), new FrameworkPropertyMetadata(typeof(ElWatermark)));
    }

    /// <summary>水印文字，默认空字符串。</summary>
    public string Text
    {
        get => (string)GetValue(TextProperty);
        set => SetValue(TextProperty, value);
    }
}
