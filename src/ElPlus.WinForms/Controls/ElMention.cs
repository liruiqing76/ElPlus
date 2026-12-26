using System.ComponentModel;
using System.Drawing;

namespace ElPlus.WinForms;

/// <summary>
/// WinForms 提及输入框，对应 Element Plus 的 <c>el-mention</c>。
/// 复用 <see cref="ElInput"/> 的文本编辑能力，输入前缀（默认 <c>@</c>）后经
/// <see cref="ElWinOverlayManager"/> 展示候选浮层，选择后插入候选文本。
/// </summary>
public class ElMention : ElInput
{
    private readonly List<ElOption> _options = new();
    private AutoCompleteList? _activeList;
    private bool _popupOpen;
    private bool _suppress;
    private string _prefix = "@";
    private int _maxSuggestions = 8;
    private string _separator = " ";

    /// <summary>初始化提及输入框并挂接编辑器按键事件。</summary>
    public ElMention()
    {
        Editor.PreviewKeyDown += OnEditorPreviewKeyDown;
        Editor.KeyDown += OnEditorKeyDown;
        Editor.TextChanged += OnEditorTextChanged;
    }

    /// <summary>候选列表。</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public IList<ElOption> Options => _options;

    /// <summary>触发前缀，默认 <c>@</c>。</summary>
    [DefaultValue("@")]
    public string Prefix
    {
        get => _prefix;
        set
        {
            _prefix = string.IsNullOrEmpty(value) ? "@" : value;
            ClosePopup();
        }
    }

    /// <summary>占位文案；转发基类 <see cref="ElInput.Placeholder"/>，对齐 WPF ElMention.Placeholder。</summary>
    [DefaultValue("")]
#pragma warning disable CS0108 // 显式重声明以与 WPF API 对齐，语义完全等同基类属性。
    public new string Placeholder
    {
        get => base.Placeholder;
        set => base.Placeholder = value;
    }
#pragma warning restore CS0108

    /// <summary>最多展示的候选项数量；0 表示不限制，默认 8；对齐 WPF ElMention.MaxSuggestions。</summary>
    [DefaultValue(8)]
    public int MaxSuggestions
    {
        get => _maxSuggestions;
        set => _maxSuggestions = value < 0 ? throw new ArgumentOutOfRangeException(nameof(value), "最多候选项数不能为负数。") : value;
    }

    /// <summary>插入候选项后追加的分隔符，默认空格；对齐 WPF ElMention.Separator。</summary>
    [DefaultValue(" ")]
    public string Separator
    {
        get => _separator;
        set => _separator = value ?? string.Empty;
    }

    /// <summary>候选浮层是否处于打开状态。</summary>
    [Browsable(false)]
    public bool IsPopupOpen => _popupOpen;

    /// <summary>候选浮层是否处于打开状态，对齐 WPF ElMention.IsDropDownOpen。</summary>
    [Browsable(false)]
    public bool IsDropDownOpen => _popupOpen;

    /// <summary>候选浮层展开后触发，对齐 WPF ElMention.Opened。</summary>
    public event EventHandler? Opened;

    /// <summary>候选浮层关闭后触发，对齐 WPF ElMention.Closed。</summary>
    public event EventHandler? Closed;

    /// <summary>确认候选后触发，参数为被选中的候选项。</summary>
    public event EventHandler<ElOption>? OptionSelected;

    /// <summary>从候选列表选中一项并插入输入框后触发；对齐 WPF ElMention.Select。</summary>
#pragma warning disable CS0108 // 有意隐藏 Control.Select：对齐 WPF ElMention.Select 选中事件。
    public event EventHandler<ElMentionSelectEventArgs>? Select;
#pragma warning restore CS0108

    /// <summary>按当前文本重新计算候选并刷新浮层，对齐 WPF ElMention.RefreshSuggestions。</summary>
    public void RefreshSuggestions() => RefreshPopup();

    /// <summary>关闭候选浮层（若当前已打开）。</summary>
    public void ClosePopup()
    {
        if (_popupOpen)
        {
            ElWinOverlayManager.HideDropdown();
        }
    }

    /// <inheritdoc />
    protected override void OnEnabledChanged(EventArgs e)
    {
        base.OnEnabledChanged(e);
        if (!Enabled)
        {
            ClosePopup();
        }
    }

    /// <inheritdoc />
    protected override void Dispose(bool disposing)
    {
        if (disposing && _popupOpen)
        {
            ClosePopup();
        }

        base.Dispose(disposing);
    }

    private void OnEditorTextChanged(object? sender, EventArgs e)
    {
        if (_suppress)
        {
            return;
        }

        RefreshPopup();
    }

    private void RefreshPopup()
    {
        if (!Enabled || !IsHandleCreated || FindForm() is null)
        {
            return;
        }

        var text = Editor.Text;
        var caret = ElMath.Clamp(Editor.SelectionStart, 0, text.Length);
        var start = text.LastIndexOf(_prefix, Math.Max(0, caret - 1), StringComparison.Ordinal);
        if (start < 0)
        {
            ClosePopup();
            return;
        }

        var queryStart = start + _prefix.Length;
        var query = text[queryStart..caret];
        if (query.Contains(' ') || query.Contains('\n'))
        {
            ClosePopup();
            return;
        }

        var items = _options
            .Where(option => option.Label.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0)
            .Take(_maxSuggestions > 0 ? _maxSuggestions : int.MaxValue)
            .ToList();
        if (items.Count == 0)
        {
            ClosePopup();
            return;
        }

        ClosePopup();
        var list = new AutoCompleteList(items, Theme, DpiScale);
        list.Commit += OnListCommit;
        _activeList = list;
        _popupOpen = true;
        ElWinOverlayManager.ShowDropdown(this, list, Width, OnDropdownClosed);
        Opened?.Invoke(this, EventArgs.Empty);
    }

    private void OnListCommit(ElOption option)
    {
        ElWinOverlayManager.HideDropdown();
        CommitOption(option);
    }

    private void CommitOption(ElOption option)
    {
        var text = Editor.Text;
        var caret = ElMath.Clamp(Editor.SelectionStart, 0, text.Length);
        var start = text.LastIndexOf(_prefix, Math.Max(0, caret - 1), StringComparison.Ordinal);
        if (start < 0)
        {
            return;
        }

        _suppress = true;
        try
        {
            var insert = _prefix + option.Label + _separator;
            var next = text[..start] + insert + text[caret..];
            Text = next;
            if (IsHandleCreated && !Editor.IsDisposed)
            {
                Editor.SelectionStart = start + insert.Length;
                Editor.SelectionLength = 0;
            }
        }
        finally
        {
            _suppress = false;
        }

        Invalidate();
        OptionSelected?.Invoke(this, option);
        var index = _options
            .Where(item => item.Label.StartsWith(option.Label, StringComparison.OrdinalIgnoreCase))
            .Select(item => item.Label)
            .ToList()
            .IndexOf(option.Label);
        Select?.Invoke(this, new ElMentionSelectEventArgs(option.Label ?? string.Empty, Math.Max(0, index)));
    }

    private void OnDropdownClosed()
    {
        if (_activeList is not null)
        {
            _activeList.Commit -= OnListCommit;
            _activeList = null;
        }

        _popupOpen = false;
        Closed?.Invoke(this, EventArgs.Empty);
    }

    private void OnEditorPreviewKeyDown(object? sender, PreviewKeyDownEventArgs e)
    {
        if (e.KeyCode is Keys.Down or Keys.Up or Keys.Enter or Keys.Escape)
        {
            e.IsInputKey = true;
        }
    }

    private void OnEditorKeyDown(object? sender, KeyEventArgs e)
    {
        if (!Enabled)
        {
            return;
        }

        switch (e.KeyCode)
        {
            case Keys.Down:
                if (_popupOpen)
                {
                    _activeList?.MoveHover(1);
                    e.Handled = true;
                    e.SuppressKeyPress = true;
                }

                break;
            case Keys.Up:
                if (_popupOpen)
                {
                    _activeList?.MoveHover(-1);
                    e.Handled = true;
                    e.SuppressKeyPress = true;
                }

                break;
            case Keys.Enter:
                if (_popupOpen && _activeList is not null)
                {
                    _activeList.CommitHovered();
                    e.Handled = true;
                    e.SuppressKeyPress = true;
                }

                break;
            case Keys.Escape:
                if (_popupOpen)
                {
                    ClosePopup();
                    e.Handled = true;
                }

                break;
        }
    }
}
