using System.ComponentModel;

namespace ElPlus;

/// <summary>
/// 选择器选项模型，对应 Element Plus 的 <c>el-option</c>（label / value / disabled）与 <c>el-option-group</c>（group）。
/// <para>
/// 既可以作为 <see cref="ElSelect.Options"/> 直接写在 XAML 中，也可以由 <see cref="ElSelect.ItemsSource"/> 的普通对象自动包装；
/// 自定义选项模板（<see cref="ElSelect.OptionTemplate"/>）的 DataContext 即为本类型。
/// </para>
/// </summary>
public sealed class ElSelectOption : INotifyPropertyChanged
{
    private bool _isSelected;

    /// <summary>选项显示文本；为 null 时使用 <see cref="Value"/> 的字符串形式。</summary>
    public string? Label { get; set; }

    /// <summary>选项值；为 null 时回退到 <see cref="Label"/>。</summary>
    public object? Value { get; set; }

    /// <summary>是否禁用该选项，默认 false。</summary>
    public bool Disabled { get; set; }

    /// <summary>分组名；非空时相同分组的选项归在一组，并在组首显示分组标题。</summary>
    public string? Group { get; set; }

    /// <summary>是否为分组标题项（由选择器内部生成，不可选中）。</summary>
    public bool IsGroupHeader { get; internal set; }

    /// <summary>是否为“无数据”占位项（由选择器内部生成，不可选中）。</summary>
    public bool IsPlaceholder { get; internal set; }

    /// <summary>当前是否被选中（由选择器同步，供自定义模板绑定）。</summary>
    public bool IsSelected
    {
        get => _isSelected;
        internal set
        {
            if (_isSelected == value)
            {
                return;
            }

            _isSelected = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsSelected)));
        }
    }

    /// <inheritdoc />
    public event PropertyChangedEventHandler? PropertyChanged;
}
