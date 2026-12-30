using System.Collections;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;

namespace ElPlus;

/// <summary>命令面板项。</summary>
public sealed class ElCommandPaletteItem
{
    /// <summary>标题。</summary>
    public string Title { get; set; } = string.Empty;
    /// <summary>描述。</summary>
    public string? Description { get; set; }
    /// <summary>分组。</summary>
    public string? Group { get; set; }
    /// <summary>快捷键文本。</summary>
    public string? Shortcut { get; set; }
    /// <summary>命令参数。</summary>
    public object? CommandParameter { get; set; }
    /// <summary>命令。</summary>
    public ICommand? Command { get; set; }
}

/// <summary>命令面板执行事件参数。</summary>
public sealed class ElCommandPaletteExecutedEventArgs : EventArgs
{
    /// <summary>创建事件参数。</summary>
    /// <param name="item">被执行的命令项。</param>
    public ElCommandPaletteExecutedEventArgs(ElCommandPaletteItem item) => Item = item;
    /// <summary>执行项。</summary>
    public ElCommandPaletteItem Item { get; }
}

/// <summary>命令面板列表中的展示条目（原始项 + 实际显示分组 + 是否最近使用）。</summary>
internal sealed class ElCommandPaletteEntry
{
    /// <summary>创建展示条目。</summary>
    public ElCommandPaletteEntry(ElCommandPaletteItem source, string? group, bool isRecent)
    {
        Source = source;
        Group = group;
        IsRecent = isRecent;
    }

    /// <summary>原始命令项。</summary>
    public ElCommandPaletteItem Source { get; }
    /// <summary>展示标题。</summary>
    public string Title => Source.Title;
    /// <summary>展示描述。</summary>
    public string? Description => Source.Description;
    /// <summary>展示快捷键文本。</summary>
    public string? Shortcut => Source.Shortcut;
    /// <summary>该条目展示时所属分组。</summary>
    public string? Group { get; }
    /// <summary>是否来自「最近使用」分组。</summary>
    public bool IsRecent { get; }
}

/// <summary>
/// 命令面板（Ctrl+K 风格）。用法：设置 <see cref="ItemsSource"/>，面板会自动在所属窗口监听
/// <see cref="HotKey"/>（默认 Ctrl+K），调用 <see cref="Open"/> 也可手动打开。
/// 支持分组展示、最近使用、搜索过滤以及键盘上下 / 翻页 / Enter / Esc 导航。
/// </summary>
[TemplatePart(Name = PartSearch, Type = typeof(ElInput))]
[TemplatePart(Name = PartList, Type = typeof(ListBox))]
[TemplatePart(Name = PartEmpty, Type = typeof(TextBlock))]
public class ElCommandPalette : Control
{
    /// <summary>搜索框部件名。</summary>
    public const string PartSearch = "PART_Search";
    /// <summary>列表部件名。</summary>
    public const string PartList = "PART_List";
    /// <summary>空状态部件名。</summary>
    public const string PartEmpty = "PART_Empty";

    private ElInput? _search;
    private ListBox? _list;
    private TextBlock? _empty;
    private OverlayHandle? _handle;
    private Window? _hotkeyWindow;
    private DependencyObject? _originalParent;
    private int _originalIndex = -1;
    private bool _detachedForOverlay;
    private bool _suppressUnloadedOnce;
    private List<ElCommandPaletteItem> _all = new();
    private readonly List<ElCommandPaletteItem> _recent = new();
    private IReadOnlyList<ElCommandPaletteEntry> _display = Array.Empty<ElCommandPaletteEntry>();

    static ElCommandPalette()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(ElCommandPalette), new FrameworkPropertyMetadata(typeof(ElCommandPalette)));
    }

    /// <summary>初始化命令面板，并在加载 / 卸载时管理所属窗口的全局快捷键监听。</summary>
    public ElCommandPalette()
    {
        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
    }

    /// <summary>是否打开。</summary>
    public static readonly DependencyProperty IsOpenProperty = DependencyProperty.Register(
        nameof(IsOpen), typeof(bool), typeof(ElCommandPalette),
        new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnIsOpenChanged));
    /// <summary>数据源。</summary>
    public static readonly DependencyProperty ItemsSourceProperty = DependencyProperty.Register(
        nameof(ItemsSource), typeof(IEnumerable), typeof(ElCommandPalette),
        new FrameworkPropertyMetadata(null, OnItemsSourceChanged));
    /// <summary>搜索文本。</summary>
    public static readonly DependencyProperty QueryProperty = DependencyProperty.Register(
        nameof(Query), typeof(string), typeof(ElCommandPalette),
        new FrameworkPropertyMetadata(string.Empty, OnQueryChanged));
    /// <summary>占位文本。</summary>
    public static readonly DependencyProperty PlaceholderProperty = DependencyProperty.Register(
        nameof(Placeholder), typeof(string), typeof(ElCommandPalette),
        new FrameworkPropertyMetadata("输入命令或关键词..."));
    /// <summary>全局打开 / 关闭快捷键，默认 Ctrl+K；设为 null 可关闭快捷键监听。</summary>
    public static readonly DependencyProperty HotKeyProperty = DependencyProperty.Register(
        nameof(HotKey), typeof(KeyGesture), typeof(ElCommandPalette),
        new FrameworkPropertyMetadata(new KeyGesture(Key.K, ModifierKeys.Control)));
    /// <summary>是否启用全局快捷键，默认 true。</summary>
    public static readonly DependencyProperty HotKeyEnabledProperty = DependencyProperty.Register(
        nameof(HotKeyEnabled), typeof(bool), typeof(ElCommandPalette),
        new FrameworkPropertyMetadata(true));
    /// <summary>最近使用列表最多保留的条目数（0 表示不记录），默认 5，范围 0–20。</summary>
    public static readonly DependencyProperty RecentLimitProperty = DependencyProperty.Register(
        nameof(RecentLimit), typeof(int), typeof(ElCommandPalette),
        new FrameworkPropertyMetadata(5, FrameworkPropertyMetadataOptions.None, OnRecentLimitChanged, CoerceRecentLimit));

    /// <summary>是否打开。</summary>
    public bool IsOpen { get => (bool)GetValue(IsOpenProperty); set => SetValue(IsOpenProperty, value); }
    /// <summary>数据源（元素类型应为 <see cref="ElCommandPaletteItem"/>）。</summary>
    public IEnumerable? ItemsSource { get => (IEnumerable?)GetValue(ItemsSourceProperty); set => SetValue(ItemsSourceProperty, value); }
    /// <summary>搜索文本。</summary>
    public string Query { get => (string)GetValue(QueryProperty); set => SetValue(QueryProperty, value); }
    /// <summary>占位文本。</summary>
    public string Placeholder { get => (string)GetValue(PlaceholderProperty); set => SetValue(PlaceholderProperty, value); }
    /// <summary>全局打开 / 关闭快捷键，默认 Ctrl+K。</summary>
    public KeyGesture? HotKey { get => (KeyGesture?)GetValue(HotKeyProperty); set => SetValue(HotKeyProperty, value); }
    /// <summary>是否启用全局快捷键。</summary>
    public bool HotKeyEnabled { get => (bool)GetValue(HotKeyEnabledProperty); set => SetValue(HotKeyEnabledProperty, value); }
    /// <summary>最近使用条目上限。</summary>
    public int RecentLimit { get => (int)GetValue(RecentLimitProperty); set => SetValue(RecentLimitProperty, value); }

    /// <summary>最近执行过的命令项（最新在前）。</summary>
    public IReadOnlyList<ElCommandPaletteItem> RecentItems => _recent;

    /// <summary>当前展示条目（供内部逻辑与测试复用）。</summary>
    internal IReadOnlyList<ElCommandPaletteEntry> DisplayEntries => _display;

    /// <summary>当前选中索引；未选中返回 -1。</summary>
    internal int SelectedIndex => _list?.SelectedIndex ?? -1;

    /// <summary>执行项事件。</summary>
    public event EventHandler<ElCommandPaletteExecutedEventArgs>? Executed;

    /// <inheritdoc />
    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        if (_search != null)
        {
            _search.PreviewKeyDown -= OnSearchPreviewKeyDown;
        }
        if (_list != null)
        {
            _list.MouseLeftButtonUp -= OnListClick;
            _list.KeyDown -= OnListKeyDown;
        }
        _search = GetTemplateChild(PartSearch) as ElInput;
        _list = GetTemplateChild(PartList) as ListBox;
        _empty = GetTemplateChild(PartEmpty) as TextBlock;
        if (_search != null)
        {
            _search.PreviewKeyDown += OnSearchPreviewKeyDown;
        }
        if (_list != null)
        {
            _list.MouseLeftButtonUp += OnListClick;
            _list.KeyDown += OnListKeyDown;
        }
        Refresh();
    }

    /// <summary>打开面板；面板位于窗口可视树内时先分离再挂到浮层宿主，关闭时恢复原父级与位置。</summary>
    /// <exception cref="InvalidOperationException">宿主窗口尚未加载、缺少浮层宿主或面板位于不支持的父级容器时抛出；失败时回滚打开状态与可见性并恢复原父级。</exception>
    public void Open()
    {
        if (IsOpen) return;
        IsOpen = true;
    }

    /// <summary>关闭面板。</summary>
    public void Close()
    {
        if (!IsOpen) return;
        IsOpen = false;
    }

    /// <summary>清空最近使用记录并刷新列表。</summary>
    public void ClearRecent()
    {
        if (_recent.Count == 0) return;
        _recent.Clear();
        Refresh();
    }

    /// <summary>处理快捷键（窗口监听与测试共用）：匹配且启用时切换面板开关并返回 true。</summary>
    internal bool HandleHotKey(Key key, ModifierKeys modifiers)
    {
        if (!HotKeyEnabled || HotKey is not { } gesture)
        {
            return false;
        }

        if (gesture.Key != key || gesture.Modifiers != modifiers)
        {
            return false;
        }

        if (IsOpen) Close(); else Open();
        return true;
    }

    /// <summary>按偏移移动当前选中项（供键盘导航与测试复用），自动钳制在列表范围内。</summary>
    internal void MoveSelection(int delta)
    {
        if (_list == null || _list.Items.Count == 0)
        {
            return;
        }

        var index = _list.SelectedIndex < 0 ? 0 : _list.SelectedIndex + delta;
        SetSelectedIndex(index);
    }

    /// <summary>跳到首项。</summary>
    internal void MoveSelectionToFirst()
    {
        if (_list != null && _list.Items.Count > 0)
        {
            SetSelectedIndex(0);
        }
    }

    /// <summary>跳到末项。</summary>
    internal void MoveSelectionToLast()
    {
        if (_list != null && _list.Items.Count > 0)
        {
            SetSelectedIndex(_list.Items.Count - 1);
        }
    }

    /// <summary>执行当前选中项（供键盘 Enter / 点击 / 测试复用）。</summary>
    internal void ExecuteSelected()
    {
        if (_list?.SelectedItem is ElCommandPaletteEntry entry)
        {
            ExecuteEntry(entry);
        }
    }

    private static void OnIsOpenChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var p = (ElCommandPalette)d;
        if ((bool)e.NewValue) p.OpenCore(); else p.CloseCore();
    }

    private static void OnItemsSourceChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((ElCommandPalette)d).RebuildItems();
    }

    private static void OnQueryChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((ElCommandPalette)d).Refresh();
    }

    private static object CoerceRecentLimit(DependencyObject d, object baseValue) =>
        Math.Clamp((int)baseValue, 0, 20);

    private static void OnRecentLimitChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var palette = (ElCommandPalette)d;
        var limit = palette.RecentLimit;
        while (palette._recent.Count > limit)
        {
            palette._recent.RemoveAt(palette._recent.Count - 1);
        }

        palette.Refresh();
    }

    private void RebuildItems()
    {
        _all = ItemsSource?.OfType<ElCommandPaletteItem>().ToList() ?? new List<ElCommandPaletteItem>();
        // 数据源替换后，旧最近项若已不在新数据源中则移除，避免展示过期对象
        _recent.RemoveAll(item => !_all.Contains(item));
        Refresh();
    }

    private void Refresh()
    {
        if (_list == null)
        {
            return;
        }

        var query = (Query ?? string.Empty).Trim();
        var matches = string.IsNullOrEmpty(query)
            ? _all
            : _all.Where(item => Contains(item.Title, query)
                              || Contains(item.Description, query)
                              || Contains(item.Group, query)).ToList();
        var showRecent = query.Length == 0 && RecentLimit > 0 && _recent.Count > 0;
        var recentLabel = ElLocale.For(this).Get("el.commandPalette.recent");
        var otherLabel = ElLocale.For(this).Get("el.commandPalette.other");
        var hasGroups = matches.Any(item => !string.IsNullOrEmpty(item.Group));
        var showGroups = hasGroups || showRecent;
        var entries = new List<ElCommandPaletteEntry>(matches.Count + (showRecent ? _recent.Count : 0));
        if (showRecent)
        {
            foreach (var item in _recent.Take(RecentLimit))
            {
                entries.Add(new ElCommandPaletteEntry(item, recentLabel, true));
            }
        }

        foreach (var item in matches)
        {
            var group = !string.IsNullOrEmpty(item.Group)
                ? item.Group
                : showGroups ? otherLabel : null;
            entries.Add(new ElCommandPaletteEntry(item, group, false));
        }

        _display = entries;
        if (entries.Count == 0)
        {
            _list.ItemsSource = null;
            _list.Visibility = Visibility.Collapsed;
            if (_empty != null)
            {
                _empty.Text = ElLocale.For(this).Get("el.commandPalette.empty");
                _empty.Visibility = Visibility.Visible;
            }
            return;
        }

        if (_empty != null)
        {
            _empty.Visibility = Visibility.Collapsed;
        }
        var view = new ListCollectionView(entries);
        if (showGroups)
        {
            view.GroupDescriptions.Add(new PropertyGroupDescription(nameof(ElCommandPaletteEntry.Group)));
        }
        _list.Visibility = Visibility.Visible;
        _list.ItemsSource = view;
        _list.SelectedIndex = 0;
    }

    private static bool Contains(string? text, string query) =>
        text != null && text.Contains(query, StringComparison.OrdinalIgnoreCase);

    private void OpenCore()
    {
        if (_handle != null) return;
        var window = Window.GetWindow(this);
        if (window == null)
        {
            this.Visibility = Visibility.Visible;
            Refresh();
            return;
        }
        this.Visibility = Visibility.Visible;
        var options = new OverlayOptions
        {
            Placement = OverlayPlacement.ViewportTop,
            Offset = 80,
            DismissOnClickOutside = true,
            DismissOnEscape = true,
            Modal = true,
        };
        try
        {
            DetachForOverlay();
            _handle = OverlayManager.ShowForWindow(window, this, options);
            _handle.Closed += OnOverlayClosed;
        }
        catch (InvalidOperationException)
        {
            RestoreOriginalParent();
            _handle = null;
            this.Visibility = Visibility.Collapsed;
            if (IsOpen)
            {
                IsOpen = false;
            }

            throw;
        }

        Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.Input, new Action(() =>
        {
            _search?.Focus();
            Refresh();
        }));
    }

    private void CloseCore()
    {
        _handle?.Close();
        _handle = null;
        RestoreOriginalParent();
        this.Visibility = Visibility.Collapsed;
    }

    private void OnOverlayClosed(object? sender, EventArgs e)
    {
        _handle = null;
        RestoreOriginalParent();
        this.Visibility = Visibility.Collapsed;
        if (IsOpen)
        {
            IsOpen = false;
        }
    }

    private void DetachForOverlay()
    {
        if (_detachedForOverlay)
        {
            return;
        }

        DependencyObject? parent = Parent ?? VisualTreeHelper.GetParent(this);
        _suppressUnloadedOnce = IsLoaded && parent is not null;
        if (parent is null)
        {
            return;
        }

        switch (parent)
        {
            case Panel panel:
            {
                var index = panel.Children.IndexOf(this);
                if (index < 0)
                {
                    return;
                }

                _originalParent = panel;
                _originalIndex = index;
                panel.Children.RemoveAt(index);
                break;
            }
            case Decorator decorator when ReferenceEquals(decorator.Child, this):
                _originalParent = decorator;
                decorator.Child = null;
                break;
            case ContentControl contentControl when ReferenceEquals(contentControl.Content, this):
                _originalParent = contentControl;
                contentControl.Content = null;
                break;
            default:
                throw new InvalidOperationException(
                    "ElCommandPalette 位于不支持的父级容器中，无法以浮层方式打开；请放在 Panel / Border / ContentControl 内或使用独立实例。");
        }

        _detachedForOverlay = true;
    }

    private void RestoreOriginalParent()
    {
        if (!_detachedForOverlay)
        {
            return;
        }

        var parent = _originalParent;
        _originalParent = null;
        _detachedForOverlay = false;
        switch (parent)
        {
            case Panel panel:
            {
                var index = Math.Clamp(_originalIndex, 0, panel.Children.Count);
                if (!panel.Children.Contains(this))
                {
                    panel.Children.Insert(index, this);
                }

                break;
            }
            case Decorator decorator:
                decorator.Child ??= this;
                break;
            case ContentControl contentControl:
                contentControl.Content ??= this;
                break;
        }

        _originalIndex = -1;
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        AttachHotKeyWindow();
        Refresh();
    }

    private void OnUnloaded(object sender, RoutedEventArgs e)
    {
        if (_suppressUnloadedOnce)
        {
            // 打开浮层时主动从原父级分离会触发一次 Unloaded；这次只忽略，不关闭刚打开的浮层。
            _suppressUnloadedOnce = false;
            return;
        }

        DetachHotKeyWindow();
        if (_handle != null)
        {
            Close();
        }
    }

    private void AttachHotKeyWindow()
    {
        var window = Window.GetWindow(this);
        if (ReferenceEquals(window, _hotkeyWindow))
        {
            return;
        }

        DetachHotKeyWindow();
        _hotkeyWindow = window;
        if (_hotkeyWindow != null)
        {
            _hotkeyWindow.PreviewKeyDown += OnWindowPreviewKeyDown;
        }
    }

    private void DetachHotKeyWindow()
    {
        if (_hotkeyWindow != null)
        {
            _hotkeyWindow.PreviewKeyDown -= OnWindowPreviewKeyDown;
            _hotkeyWindow = null;
        }
    }

    private void OnWindowPreviewKeyDown(object sender, KeyEventArgs e)
    {
        var key = e.Key == Key.System ? e.SystemKey : e.Key;
        if (HandleHotKey(key, Keyboard.Modifiers))
        {
            e.Handled = true;
        }
    }

    private void OnSearchPreviewKeyDown(object sender, KeyEventArgs e)
    {
        switch (e.Key)
        {
            case Key.Down:
                MoveSelection(1);
                e.Handled = true;
                break;
            case Key.Up:
                MoveSelection(-1);
                e.Handled = true;
                break;
            case Key.PageDown:
                MoveSelection(5);
                e.Handled = true;
                break;
            case Key.PageUp:
                MoveSelection(-5);
                e.Handled = true;
                break;
            case Key.Home:
                MoveSelectionToFirst();
                e.Handled = true;
                break;
            case Key.End:
                MoveSelectionToLast();
                e.Handled = true;
                break;
            case Key.Enter:
                ExecuteSelected();
                e.Handled = true;
                break;
            case Key.Escape:
                Close();
                e.Handled = true;
                break;
        }
    }

    private void OnListClick(object sender, MouseButtonEventArgs e)
    {
        if (_list == null)
        {
            return;
        }

        if (ItemsControl.ContainerFromElement(_list, e.OriginalSource as DependencyObject) is ListBoxItem
            {
                DataContext: ElCommandPaletteEntry entry,
            })
        {
            _list.SelectedItem = entry;
            ExecuteEntry(entry);
        }
    }

    private void OnListKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            e.Handled = true;
            ExecuteSelected();
        }
        else if (e.Key == Key.Escape)
        {
            e.Handled = true;
            Close();
        }
    }

    private void SetSelectedIndex(int index)
    {
        if (_list == null || _list.Items.Count == 0)
        {
            return;
        }

        var clamped = Math.Clamp(index, 0, _list.Items.Count - 1);
        _list.SelectedIndex = clamped;
        if (_list.SelectedItem is { } selected)
        {
            _list.ScrollIntoView(selected);
        }
    }

    private void ExecuteEntry(ElCommandPaletteEntry entry)
    {
        var item = entry.Source;
        Remember(item);
        Refresh();
        Close();
        Executed?.Invoke(this, new ElCommandPaletteExecutedEventArgs(item));
        var parameter = item.CommandParameter ?? item;
        if (item.Command?.CanExecute(parameter) == true)
        {
            item.Command.Execute(parameter);
        }
    }

    private void Remember(ElCommandPaletteItem item)
    {
        if (RecentLimit <= 0)
        {
            return;
        }

        _recent.Remove(item);
        _recent.Insert(0, item);
        while (_recent.Count > RecentLimit)
        {
            _recent.RemoveAt(_recent.Count - 1);
        }
    }
}
