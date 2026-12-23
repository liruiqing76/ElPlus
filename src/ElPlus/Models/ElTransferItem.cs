using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace ElPlus;

/// <summary>
/// 穿梭框条目模型（<see cref="ElTransfer"/> 的左右列表项）。支持勾选状态通知。
/// </summary>
public sealed class ElTransferItem : INotifyPropertyChanged
{
    private bool _isChecked;

    /// <summary>条目的唯一键（用于与 <see cref="ElTransfer.TargetValues"/> 比对）。</summary>
    public object? Key { get; set; }

    /// <summary>显示文本。</summary>
    public string Label { get; set; } = string.Empty;

    /// <summary>是否禁用（禁用项不可勾选、不可移动）。</summary>
    public bool Disabled { get; set; }

    /// <summary>是否勾选，默认 false。</summary>
    public bool IsChecked
    {
        get => _isChecked;
        set
        {
            if (_isChecked == value)
            {
                return;
            }

            _isChecked = value;
            OnPropertyChanged();
        }
    }

    /// <summary>条目携带的业务数据。</summary>
    public object? Data { get; set; }

    /// <summary>是否可勾选（<see cref="Disabled"/> 取反，供模板绑定 <c>IsEnabled</c>）。</summary>
    public bool CanSelect => !Disabled;

    /// <inheritdoc />
    public event PropertyChangedEventHandler? PropertyChanged;

    private void OnPropertyChanged([CallerMemberName] string? propertyName = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
}
