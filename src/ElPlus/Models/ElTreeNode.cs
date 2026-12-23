using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Windows;

namespace ElPlus;

/// <summary>
/// 树节点模型（<see cref="ElTree"/> 与 <see cref="ElTreeSelect"/> 共享）。
/// 支持层级 <see cref="Children"/>、懒加载（<see cref="IsLeaf"/> = false 且子节点为空时触发加载）、
/// 禁用、展开 / 选中 / 勾选（含半选）状态；属性变化会通知界面刷新。
/// </summary>
public sealed class ElTreeNode : INotifyPropertyChanged
{
    private string _label = string.Empty;
    private object? _value;
    private bool _isDisabled;
    private bool? _isLeaf;
    private bool _isExpanded;
    private bool _isSelected;
    private bool _isLoading;
    private bool _isChecked;
    private bool _isIndeterminate;
    private object? _data;
    private int _depth;
    private double _indent;

    /// <summary>初始化节点并监听子节点集合变化。</summary>
    public ElTreeNode()
    {
        Children.CollectionChanged += OnChildrenChanged;
    }

    /// <summary>属性变化事件。</summary>
    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>显示文本。</summary>
    public string Label
    {
        get => _label;
        set => SetField(ref _label, value);
    }

    /// <summary>节点值（未设置时回退为 <see cref="Label"/>）。</summary>
    public object? Value
    {
        get => _value;
        set
        {
            if (SetField(ref _value, value))
            {
                OnPropertyChanged(nameof(EffectiveValue));
            }
        }
    }

    /// <summary>子节点集合。</summary>
    public ObservableCollection<ElTreeNode> Children { get; } = new();

    /// <summary>是否禁用（禁用节点不可选中 / 勾选）。</summary>
    public bool IsDisabled
    {
        get => _isDisabled;
        set => SetField(ref _isDisabled, value);
    }

    /// <summary>是否为叶子节点；null 表示按 <see cref="Children"/> 是否为空自动判断，false 表示需要懒加载子节点。</summary>
    public bool? IsLeaf
    {
        get => _isLeaf;
        set
        {
            if (SetField(ref _isLeaf, value))
            {
                OnPropertyChanged(nameof(HasChildren));
            }
        }
    }

    /// <summary>是否展开。</summary>
    public bool IsExpanded
    {
        get => _isExpanded;
        set => SetField(ref _isExpanded, value);
    }

    /// <summary>是否选中。</summary>
    public bool IsSelected
    {
        get => _isSelected;
        set => SetField(ref _isSelected, value);
    }

    /// <summary>是否正在加载子节点。</summary>
    public bool IsLoading
    {
        get => _isLoading;
        set => SetField(ref _isLoading, value);
    }

    /// <summary>是否勾选（级联模式下父节点在所有子节点勾选时为 true）。</summary>
    public bool IsChecked
    {
        get => _isChecked;
        set => SetField(ref _isChecked, value);
    }

    /// <summary>是否为半选状态（部分子节点勾选）。</summary>
    public bool IsIndeterminate
    {
        get => _isIndeterminate;
        set => SetField(ref _isIndeterminate, value);
    }

    /// <summary>节点携带的业务数据。</summary>
    public object? Data
    {
        get => _data;
        set => SetField(ref _data, value);
    }

    /// <summary>节点在扁平化列表中的深度（由 <see cref="ElTreeData.Flatten"/> 写入，根节点为 0）。</summary>
    public int Depth
    {
        get => _depth;
        set => SetField(ref _depth, value);
    }

    /// <summary>节点左侧缩进（DIP），由 <see cref="ElTreeData.Flatten"/> 按缩进步长写入。</summary>
    public double Indent
    {
        get => _indent;
        set
        {
            if (SetField(ref _indent, value))
            {
                OnPropertyChanged(nameof(IndentMargin));
            }
        }
    }

    /// <summary>供列表项模板绑定的左侧缩进边距。</summary>
    public Thickness IndentMargin => new(Indent, 0, 0, 0);

    /// <summary>实际生效的节点值（<see cref="Value"/> 为 null 时回退为 <see cref="Label"/>）。</summary>
    public object EffectiveValue => Value ?? Label;

    /// <summary>是否拥有子节点或声明为非叶子（可展开 / 可懒加载）。</summary>
    public bool HasChildren => Children.Count > 0 || IsLeaf == false;

    private void OnChildrenChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        OnPropertyChanged(nameof(HasChildren));
    }

    private bool SetField<T>(ref T field, T value, [System.Runtime.CompilerServices.CallerMemberName] string? propertyName = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value))
        {
            return false;
        }

        field = value;
        OnPropertyChanged(propertyName);
        return true;
    }

    private void OnPropertyChanged(string? propertyName) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
}
