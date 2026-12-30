using System.Collections;
using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;

namespace ElPlus.WinForms;

/// <summary>命令面板项。</summary>
public sealed class ElCommandPaletteItem
{
    /// <summary>标题。</summary>
    public string Title { get; set; } = string.Empty;
    /// <summary>描述。</summary>
    public string? Description { get; set; }
    /// <summary>分组名；相同分组在列表中合并展示。</summary>
    public string? Group { get; set; }
    /// <summary>快捷键文本。</summary>
    public string? Shortcut { get; set; }
    /// <summary>命令参数。</summary>
    public object? CommandParameter { get; set; }
}

/// <summary>命令面板列表中实际渲染的行：分组头或命令项。</summary>
internal sealed class ElCommandPaletteRow
{
    /// <summary>创建分组头行。</summary>
    public ElCommandPaletteRow(string group) { Group = group; Item = null; }
    /// <summary>创建命令项行。</summary>
    public ElCommandPaletteRow(string? group, ElCommandPaletteItem item, bool isRecent = false)
    {
        Group = group;
        Item = item;
        IsRecent = isRecent;
    }

    /// <summary>所属分组。</summary>
    public string? Group { get; }
    /// <summary>命令项；分组头行为 null。</summary>
    public ElCommandPaletteItem? Item { get; }
    /// <summary>是否分组头行。</summary>
    public bool IsHeader => Item == null;
    /// <summary>是否来自「最近使用」分组。</summary>
    public bool IsRecent { get; }
}

/// <summary>
/// WinForms 命令面板：支持搜索过滤、分组展示、最近使用、键盘导航与全局快捷键（默认 Ctrl+K）。
/// </summary>
public class ElCommandPalette : ElControlBase
{
    private readonly ElInput _search;
    private readonly ListBox _list;
    private readonly List<ElCommandPaletteItem> _all = new();
    private readonly List<ElCommandPaletteItem> _recent = new();
    private readonly List<ElCommandPaletteRow> _rows = new();
    private Form? _hotkeyForm;
    private Keys _hotKey = Keys.Control | Keys.K;
    private bool _hotKeyEnabled = true;
    private int _recentLimit = 5;

    /// <summary>初始化命令面板。</summary>
    public ElCommandPalette()
    {
        Size = new Size(560, 320);
        _search = new ElInput { Dock = DockStyle.Top, Placeholder = ElWinLocale.Current.Get("el.ai.command.placeholder") };
        _list = new ListBox
        {
            Dock = DockStyle.Fill,
            BorderStyle = BorderStyle.None,
            IntegralHeight = false,
            DrawMode = DrawMode.OwnerDrawVariable,
        };
        _search.TextChanged += (_, _) => RefreshList();
        _search.Editor.KeyDown += OnSearchKeyDown;
        _list.DrawItem += OnDrawItem;
        _list.MeasureItem += OnMeasureItem;
        _list.DoubleClick += (_, _) => ExecuteSelected();
        _list.KeyDown += OnListKeyDown;
        Controls.Add(_list);
        Controls.Add(_search);
        Visible = false;
    }

    /// <summary>数据项。</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public IList<ElCommandPaletteItem> Items => _all;

    /// <summary>查询文本。</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string Query { get => _search.Text; set => _search.Text = value ?? string.Empty; }

    /// <summary>全局打开 / 关闭快捷键，默认 Ctrl+K。</summary>
    [DefaultValue(Keys.Control | Keys.K)]
    public Keys HotKey
    {
        get => _hotKey;
        set => _hotKey = value;
    }

    /// <summary>是否启用全局快捷键，默认 true。</summary>
    [DefaultValue(true)]
    public bool HotKeyEnabled
    {
        get => _hotKeyEnabled;
        set => _hotKeyEnabled = value;
    }

    /// <summary>最近使用列表最多保留的条目数（0 表示不记录），默认 5，范围 0–20。</summary>
    [DefaultValue(5)]
    public int RecentLimit
    {
        get => _recentLimit;
        set
        {
            _recentLimit = Math.Max(0, Math.Min(20, value));
            TrimRecent();
            RefreshList();
        }
    }

    /// <summary>最近执行过的命令项（最新在前）。</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public IReadOnlyList<ElCommandPaletteItem> RecentItems => _recent;

    /// <summary>当前展示行（分组头 + 命令项，供内部逻辑与测试复用）。</summary>
    internal IReadOnlyList<ElCommandPaletteRow> DisplayRows => _rows;

    /// <summary>当前选中行索引；未选中返回 -1。</summary>
    internal int SelectedIndex => _list.SelectedIndex;

    /// <summary>供测试与内部访问的内部搜索编辑器。</summary>
    internal TextBox SearchEditor => _search.Editor;

    /// <summary>执行事件。</summary>
    public event EventHandler<ElCommandPaletteItem>? Executed;

    /// <summary>打开面板。</summary>
    public void Open()
    {
        Visible = true;
        BringToFront();
        RefreshList();
        _search.Focus();
    }

    /// <summary>关闭面板。</summary>
    public void ClosePanel() => Visible = false;

    /// <summary>清空最近使用记录并刷新列表。</summary>
    public void ClearRecent()
    {
        if (_recent.Count == 0) return;
        _recent.Clear();
        RefreshList();
    }

    /// <summary>处理快捷键（表单监听与测试共用）：匹配且启用时切换面板开关并返回 true。</summary>
    internal bool HandleHotKey(Keys keys)
    {
        if (!HotKeyEnabled || HotKey == Keys.None || keys != HotKey)
        {
            return false;
        }

        if (Visible) ClosePanel(); else Open();
        return true;
    }

    /// <summary>按偏移移动当前选中项，自动跳过分组头并钳制在列表范围内。</summary>
    internal void MoveSelection(int delta)
    {
        if (_list.Items.Count == 0)
        {
            return;
        }

        var index = _list.SelectedIndex;
        var step = delta >= 0 ? 1 : -1;
        for (var i = 0; i < Math.Abs(delta); i++)
        {
            var next = FindSelectable(index, step);
            if (next < 0 || next == index)
            {
                break;
            }
            index = next;
        }
        if (index >= 0)
        {
            _list.SelectedIndex = index;
        }
    }

    /// <summary>跳到首个可选择项。</summary>
    internal void MoveSelectionToFirst()
    {
        var index = FindSelectable(-1, 1);
        if (index >= 0) _list.SelectedIndex = index;
    }

    /// <summary>跳到最后一个可选择项。</summary>
    internal void MoveSelectionToLast()
    {
        var index = FindSelectable(_list.Items.Count, -1);
        if (index >= 0) _list.SelectedIndex = index;
    }

    /// <summary>执行当前选中项。</summary>
    internal void ExecuteSelected()
    {
        if (_list.SelectedItem is not ElCommandPaletteRow { IsHeader: false, Item: { } item }) return;
        Remember(item);
        ClosePanel();
        Executed?.Invoke(this, item);
    }

    /// <inheritdoc />
    protected override void Render(Graphics g, ElWinTheme theme, RectangleF bounds)
    {
        g.Clear(theme.Color("BgBase"));
        using var pen = new Pen(theme.Color("BorderLight"));
        g.DrawRectangle(pen, 0, 0, Width - 1, Height - 1);
        _list.BackColor = theme.Color("BgBase");
        _list.ForeColor = theme.Color("TextRegular");
        if (_rows.Count == 0)
        {
            var top = _search.Bottom;
            var rect = new Rectangle(0, top, Width, Math.Max(0, Height - top));
            var font = theme.GetFont((float)theme.Scalar(ElTokenKeys.FontSizeSmall), FontStyle.Regular, DpiScale);
            ElPainter.DrawText(g, ElWinLocale.Current.Get("el.commandPalette.empty"), rect, font, theme.Color("TextSecondary"),
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
        }
    }

    /// <inheritdoc />
    protected override void OnThemeChanged()
    {
        base.OnThemeChanged();
        _list.Invalidate();
    }

    /// <inheritdoc />
    protected override void OnLocaleChanged()
    {
        base.OnLocaleChanged();
        RefreshList();
    }

    /// <inheritdoc />
    protected override void OnParentChanged(EventArgs e)
    {
        base.OnParentChanged(e);
        AttachHotKeyForm();
    }

    /// <inheritdoc />
    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        AttachHotKeyForm();
    }

    /// <inheritdoc />
    protected override void OnHandleDestroyed(EventArgs e)
    {
        DetachHotKeyForm();
        base.OnHandleDestroyed(e);
    }

    /// <inheritdoc />
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            DetachHotKeyForm();
        }
        base.Dispose(disposing);
    }

    private void AttachHotKeyForm()
    {
        var form = FindForm();
        if (ReferenceEquals(form, _hotkeyForm))
        {
            return;
        }

        DetachHotKeyForm();
        _hotkeyForm = form;
        if (_hotkeyForm != null)
        {
            _hotkeyForm.KeyPreview = true;
            _hotkeyForm.KeyDown += OnFormKeyDown;
        }
    }

    private void DetachHotKeyForm()
    {
        if (_hotkeyForm != null)
        {
            _hotkeyForm.KeyDown -= OnFormKeyDown;
            _hotkeyForm = null;
        }
    }

    private void OnFormKeyDown(object? sender, KeyEventArgs e)
    {
        if (HandleHotKey(e.KeyData))
        {
            e.Handled = true;
            e.SuppressKeyPress = true;
        }
    }

    private void RefreshList()
    {
        var q = (Query ?? string.Empty).Trim();
        IEnumerable<ElCommandPaletteItem> matches = _all;
        if (!string.IsNullOrEmpty(q))
        {
            matches = matches.Where(i => Contains(i.Title, q) || Contains(i.Description, q) || Contains(i.Group, q));
        }

        var matchList = matches.ToList();
        var showRecent = q.Length == 0 && RecentLimit > 0 && _recent.Count > 0;
        var recentLabel = ElWinLocale.Current.Get("el.commandPalette.recent");
        var otherLabel = ElWinLocale.Current.Get("el.commandPalette.other");
        var showGroups = matchList.Any(i => !string.IsNullOrEmpty(i.Group)) || showRecent;
        _rows.Clear();
        if (showRecent)
        {
            _rows.Add(new ElCommandPaletteRow(recentLabel));
            foreach (var item in _recent.Take(RecentLimit))
            {
                _rows.Add(new ElCommandPaletteRow(recentLabel, item, true));
            }
        }

        var sections = new List<(string? Group, List<ElCommandPaletteItem> Items)>();
        foreach (var item in matchList)
        {
            var group = !string.IsNullOrEmpty(item.Group) ? item.Group : (showGroups ? otherLabel : null);
            var sectionIndex = sections.FindIndex(s => s.Group == group);
            if (sectionIndex < 0)
            {
                sections.Add((group, new List<ElCommandPaletteItem> { item }));
            }
            else
            {
                sections[sectionIndex].Items.Add(item);
            }
        }

        foreach (var (group, items) in sections)
        {
            if (!string.IsNullOrEmpty(group))
            {
                _rows.Add(new ElCommandPaletteRow(group!));
            }
            foreach (var item in items)
            {
                _rows.Add(new ElCommandPaletteRow(group, item));
            }
        }

        _list.BeginUpdate();
        _list.Items.Clear();
        foreach (var row in _rows)
        {
            _list.Items.Add(row);
        }
        _list.EndUpdate();
        _list.Visible = _rows.Count > 0;
        if (_rows.Count > 0)
        {
            var first = FindSelectable(-1, 1);
            if (first >= 0)
            {
                _list.SelectedIndex = first;
            }
        }
        Invalidate();
    }

    private int FindSelectable(int start, int step)
    {
        for (var i = start + step; i >= 0 && i < _list.Items.Count; i += step)
        {
            if (_list.Items[i] is ElCommandPaletteRow { IsHeader: false })
            {
                return i;
            }
        }
        return -1;
    }

    private void OnSearchKeyDown(object? sender, KeyEventArgs e)
    {
        switch (e.KeyCode)
        {
            case Keys.Down:
                MoveSelection(1);
                e.Handled = true;
                e.SuppressKeyPress = true;
                break;
            case Keys.Up:
                MoveSelection(-1);
                e.Handled = true;
                e.SuppressKeyPress = true;
                break;
            case Keys.PageDown:
                MoveSelection(5);
                e.Handled = true;
                e.SuppressKeyPress = true;
                break;
            case Keys.PageUp:
                MoveSelection(-5);
                e.Handled = true;
                e.SuppressKeyPress = true;
                break;
            case Keys.Home:
                MoveSelectionToFirst();
                e.Handled = true;
                e.SuppressKeyPress = true;
                break;
            case Keys.End:
                MoveSelectionToLast();
                e.Handled = true;
                e.SuppressKeyPress = true;
                break;
            case Keys.Enter:
                ExecuteSelected();
                e.Handled = true;
                e.SuppressKeyPress = true;
                break;
            case Keys.Escape:
                ClosePanel();
                e.Handled = true;
                e.SuppressKeyPress = true;
                break;
        }
    }

    private void OnListKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.KeyCode == Keys.Enter)
        {
            e.Handled = true;
            e.SuppressKeyPress = true;
            ExecuteSelected();
        }
        else if (e.KeyCode == Keys.Escape)
        {
            e.Handled = true;
            e.SuppressKeyPress = true;
            ClosePanel();
        }
    }

    private void OnMeasureItem(object? sender, MeasureItemEventArgs e)
    {
        var isHeader = e.Index >= 0 && e.Index < _list.Items.Count && _list.Items[e.Index] is ElCommandPaletteRow { IsHeader: true };
        e.ItemHeight = ScaleDip(isHeader ? 26f : 46f);
    }

    private void OnDrawItem(object? sender, DrawItemEventArgs e)
    {
        if (e.Index < 0 || e.Index >= _list.Items.Count || _list.Items[e.Index] is not ElCommandPaletteRow row)
        {
            return;
        }

        var theme = Theme;
        var selected = (e.State & DrawItemState.Selected) == DrawItemState.Selected;
        var background = !row.IsHeader && selected ? theme.Color("PrimaryLight9") : theme.Color("BgBase");
        using (var brush = new SolidBrush(background))
        {
            e.Graphics.FillRectangle(brush, e.Bounds);
        }
        var pad = ScaleDip(10f);
        if (row.IsHeader)
        {
            var headerFont = theme.GetFont((float)theme.Scalar(ElTokenKeys.FontSizeSmall), FontStyle.Bold, DpiScale);
            var rect = new Rectangle(e.Bounds.X + pad, e.Bounds.Y, Math.Max(0, e.Bounds.Width - pad * 2), e.Bounds.Height);
            ElPainter.DrawText(e.Graphics, row.Group ?? string.Empty, rect, headerFont, theme.Color("TextSecondary"),
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
            return;
        }

        var item = row.Item!;
        var titleFont = theme.GetFont((float)theme.Scalar(ElTokenKeys.FontSizeBase), FontStyle.Regular, DpiScale);
        var smallFont = theme.GetFont((float)theme.Scalar(ElTokenKeys.FontSizeSmall), FontStyle.Regular, DpiScale);
        var foreground = selected ? theme.Color("Primary") : theme.Color("TextRegular");
        var content = Rectangle.Inflate(e.Bounds, -pad, 0);
        if (!string.IsNullOrEmpty(item.Shortcut))
        {
            var shortcutWidth = TextRenderer.MeasureText(item.Shortcut, smallFont).Width + pad;
            var shortcutRect = new Rectangle(content.Right - shortcutWidth, content.Y, shortcutWidth, content.Height);
            ElPainter.DrawText(e.Graphics, item.Shortcut, shortcutRect, smallFont, theme.Color("TextSecondary"),
                TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
            content.Width = Math.Max(0, content.Width - shortcutWidth - ScaleDip(8f));
        }
        if (string.IsNullOrEmpty(item.Description))
        {
            ElPainter.DrawText(e.Graphics, item.Title, content, titleFont, foreground,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
            return;
        }

        var titleHeight = Math.Max(1, content.Height / 2);
        var titleRect = new Rectangle(content.X, content.Y + ScaleDip(5f), content.Width, titleHeight);
        var descriptionRect = new Rectangle(content.X, titleRect.Bottom - ScaleDip(1f), content.Width, content.Bottom - titleRect.Bottom + ScaleDip(1f));
        ElPainter.DrawText(e.Graphics, item.Title, titleRect, titleFont, foreground,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
        ElPainter.DrawText(e.Graphics, item.Description ?? string.Empty, descriptionRect, smallFont, theme.Color("TextSecondary"),
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
    }

    private static bool Contains(string? text, string query) =>
        text != null && text.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0;

    private void Remember(ElCommandPaletteItem item)
    {
        if (RecentLimit <= 0)
        {
            return;
        }

        _recent.Remove(item);
        _recent.Insert(0, item);
        TrimRecent();
    }

    private void TrimRecent()
    {
        while (_recent.Count > RecentLimit)
        {
            _recent.RemoveAt(_recent.Count - 1);
        }
    }
}
