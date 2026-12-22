using System.Windows;

namespace ElPlus;

/// <summary>
/// 按钮样式的复选框，对应 Element Plus 的 <c>el-checkbox-button</c>：用于 <see cref="ElCheckboxGroup"/> 内，
/// 与 <see cref="ElCheckbox"/> 共享 <see cref="ElCheckbox.Value"/> / <see cref="ElCheckbox.Size"/> 与校验行为，仅视觉为按钮组。
/// </summary>
public class ElCheckboxButton : ElCheckbox
{
    static ElCheckboxButton()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(ElCheckboxButton), new FrameworkPropertyMetadata(typeof(ElCheckboxButton)));
    }
}
