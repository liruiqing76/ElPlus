using System.Windows;

namespace ElPlus;

/// <summary>
/// 按钮样式的单选框，对应 Element Plus 的 <c>el-radio-button</c>：用于 <see cref="ElRadioGroup"/> 内，
/// 与 <see cref="ElRadio"/> 共享 <see cref="ElRadio.Value"/> / <see cref="ElRadio.Size"/> 与校验行为，仅视觉为按钮组。
/// </summary>
public class ElRadioButton : ElRadio
{
    static ElRadioButton()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(ElRadioButton), new FrameworkPropertyMetadata(typeof(ElRadioButton)));
    }
}
