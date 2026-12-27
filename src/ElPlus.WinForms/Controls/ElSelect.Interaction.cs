using System.ComponentModel;
using System.Drawing;

namespace ElPlus.WinForms;

public partial class ElSelect
{

    /// <summary>打开或关闭下拉浮层。</summary>
    public void ToggleDropdown()
    {
        if (!Enabled)
        {
            return;
        }

        if (_dropdownOpen)
        {
            ElWinOverlayManager.HideDropdown();
            return;
        }

        if (!IsHandleCreated || FindForm() is null)
        {
            return;
        }

        var visible = EnumerateVisibleItems().ToList();
        var list = new SelectDropdownList(
            visible,
            Theme,
            DpiScale,
            _selectedIndex,
            _multiple,
            _selectedOptions,
            EmptyText,
            HasFilterText ? NoMatchText : EmptyText,
            _loading ? LoadingText : null,
            _defaultFirstOption)
        {
            Width = FitInputWidth ? Width : Math.Max(Width, ScaleDip(180)),
        };
        list.Commit += OnListCommit;
        _activeList = list;
        _dropdownOpen = true;
        NotifyAccessibilityStateChanged();
        if (_filterable && _filterBox is not null)
        {
            _filterBox.Focus();
        }

        Invalidate();
        ElWinOverlayManager.ShowDropdown(this, list, list.Width, OnDropdownClosed);
        VisibleChange?.Invoke(this, true);
    }

    protected override void OnGotFocus(EventArgs e)
    {
        base.OnGotFocus(e);
        if (AutomaticDropdown && !_dropdownOpen && Enabled)
        {
            ToggleDropdown();
        }
    }

    /// <summary>关闭下拉浮层（若当前由本控件打开）。</summary>
    public void CloseDropdown()
    {
        if (_dropdownOpen)
        {
            ElWinOverlayManager.HideDropdown();
        }
    }

    object? IElWinFormControl.GetFormValue()
    {
        CaptureInitial();
        return _multiple ? SelectedValues : SelectedValue;
    }

    void IElWinFormControl.ResetFormValue()
    {
        CaptureInitial();
        _selectedOptions.Clear();
        _selectedOptions.AddRange(_initialSelectedOptions);
        SelectedIndex = _initialIndex;
        Invalidate();
        NotifyAccessibilitySelectionChanged(_selectedIndex);
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        CaptureInitial();
        ApplyTokenHeight();
    }

    protected override void OnControlSizeChanged()
    {
        ApplyTokenHeight();
        LayoutFilterBox();
    }

    protected override void OnThemeChanged()
    {
        ApplyTokenHeight();
        LayoutFilterBox();
        base.OnThemeChanged();
    }

    protected override void OnEnabledChanged(EventArgs e)
    {
        base.OnEnabledChanged(e);
        if (!Enabled)
        {
            CloseDropdown();
        }

        Invalidate();
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        LayoutFilterBox();
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (!Enabled || e.Button != MouseButtons.Left)
        {
            return;
        }

        if (Clearable && (_multiple ? _selectedOptions.Count > 0 : SelectedIndex >= 0) && _clearRect.Contains(e.Location))
        {
            Clear();
            return;
        }

        if (_multiple && _tagRects.Length > 0)
        {
            var tag = HitTag(e.Location);
            if (tag is not null)
            {
                RemoveTag(tag);
                return;
            }
        }

        ToggleDropdown();
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (!Enabled)
        {
            return;
        }

        // 筛选框持有焦点时由筛选框转发导航键；Home / End 保留给文本编辑。
        if (_filterBox is not null && _filterBox.Focused)
        {
            if (!_dropdownOpen)
            {
                if (e.KeyCode == Keys.Down && e.Alt)
                {
                    ToggleDropdown();
                    e.Handled = true;
                }

                return;
            }

            if (HandleFilterBoxNavigation(e))
            {
                e.Handled = true;
                e.SuppressKeyPress = true;
            }

            return;
        }

        if (e.KeyCode == Keys.Escape)
        {
            if (_dropdownOpen)
            {
                CloseDropdown();
                e.Handled = true;
            }

            return;
        }

        if (e.KeyCode == Keys.Down && e.Alt)
        {
            ToggleDropdown();
            e.Handled = true;
            return;
        }

        switch (e.KeyCode)
        {
            case Keys.Down:
                if (_dropdownOpen)
                {
                    _activeList?.MoveHover(1);
                }
                else
                {
                    SelectAdjacent(1);
                }

                e.Handled = true;
                break;
            case Keys.Up:
                if (_dropdownOpen)
                {
                    _activeList?.MoveHover(-1);
                }
                else
                {
                    SelectAdjacent(-1);
                }

                e.Handled = true;
                break;
            case Keys.Enter:
            case Keys.Space:
                if (_dropdownOpen)
                {
                    _activeList?.CommitHovered();
                }
                else
                {
                    ToggleDropdown();
                }

                e.Handled = true;
                break;
            case Keys.Home:
                if (_dropdownOpen)
                {
                    _activeList?.MoveHoverTo(0, 1);
                }
                else
                {
                    SelectBoundary(1);
                }

                e.Handled = true;
                break;
            case Keys.End:
                if (_dropdownOpen)
                {
                    _activeList?.MoveHoverTo(_activeList.Items.Count - 1, -1);
                }
                else
                {
                    SelectBoundary(-1);
                }

                e.Handled = true;
                break;
            case Keys.PageUp:
                if (_dropdownOpen)
                {
                    _activeList?.MoveHoverPage(-1);
                    e.Handled = true;
                }

                break;
            case Keys.PageDown:
                if (_dropdownOpen)
                {
                    _activeList?.MoveHoverPage(1);
                    e.Handled = true;
                }

                break;
        }
    }

    private void OnSelectMouseWheel(object? sender, MouseEventArgs e)
    {
        if (_dropdownOpen)
        {
            _activeList?.HandleWheel(e.Delta);
        }
    }

    protected override bool IsInputKey(Keys keyData) =>
        keyData is Keys.Down or Keys.Up or Keys.Enter or Keys.Space
            or Keys.Home or Keys.End or Keys.PageUp or Keys.PageDown
            || base.IsInputKey(keyData);

    /// <summary>处理筛选框持有焦点时的下拉导航键，返回是否消费该键。</summary>
    private bool HandleFilterBoxNavigation(KeyEventArgs e)
    {
        switch (e.KeyCode)
        {
            case Keys.Down:
                _activeList?.MoveHover(1);
                return true;
            case Keys.Up:
                _activeList?.MoveHover(-1);
                return true;
            case Keys.PageUp:
                _activeList?.MoveHoverPage(-1);
                return true;
            case Keys.PageDown:
                _activeList?.MoveHoverPage(1);
                return true;
            case Keys.Enter:
                CommitOrCreate();
                return true;
            case Keys.Escape:
                CloseDropdown();
                return true;
            default:
                return false;
        }
    }

    /// <summary>确认当前悬停项；无悬停且允许创建时按筛选关键字创建并提交。</summary>
    private void CommitOrCreate()
    {
        if (_activeList?.HoveredIndex is not >= 0 && AllowCreate)
        {
            var created = CreateOptionFromFilter();
            if (created is not null)
            {
                CommitSelection(created);
                return;
            }
        }

        _activeList?.CommitHovered();
    }
    private void SelectAdjacent(int delta)
    {
        if (_items.Count == 0)
        {
            return;
        }

        var index = _selectedIndex;
        for (var i = 0; i < _items.Count; i++)
        {
            index += delta;
            if (index < 0)
            {
                index = _items.Count - 1;
            }
            else if (index >= _items.Count)
            {
                index = 0;
            }

            if (!_items[index].Disabled)
            {
                SelectedIndex = index;
                return;
            }
        }
    }

    /// <summary>选中首个（<paramref name="direction"/>=1）或末个（-1）可用项（下拉关闭时的 Home / End 键）。</summary>
    private void SelectBoundary(int direction)
    {
        if (_items.Count == 0)
        {
            return;
        }

        var index = direction > 0 ? -1 : _items.Count;
        for (var i = 0; i < _items.Count; i++)
        {
            index += direction;
            if (index < 0)
            {
                index = _items.Count - 1;
            }
            else if (index >= _items.Count)
            {
                index = 0;
            }

            if (!_items[index].Disabled)
            {
                SelectedIndex = index;
                return;
            }
        }
    }

    /// <summary>清空所有已选（单选与多选）。</summary>
    public void Clear()
    {
        if (_multiple)
        {
            if (_selectedOptions.Count == 0)
            {
                return;
            }

            _selectedOptions.Clear();
            Invalidate();
            RaiseSelectionChanged();
            return;
        }

        SelectedIndex = -1;
    }

    /// <summary>多选模式下移除指定选项的选中状态。</summary>
    /// <param name="option">要取消选中的选项。</param>
    public void RemoveTag(ElOption option)
    {
        ElGuard.ThrowIfNull(option);
        if (!_multiple)
        {
            return;
        }

        if (_selectedOptions.Remove(option))
        {
            Invalidate();
            RaiseSelectionChanged();
        }
    }

    private ElOption? HitTag(Point location)
    {
        for (var i = 0; i < _tagRects.Length; i++)
        {
            if (!_tagRects[i].Contains(location))
            {
                continue;
            }

            // 仅右半侧（关闭符号区域）视为删除命中，避免误删整枚标签。
            if (location.X < _tagRects[i].Right - ScaleDip(18))
            {
                return null;
            }

            return i < _selectedOptions.Count ? _selectedOptions[i] : null;
        }

        return null;
    }

    private object? EffectiveValueOf(ElOption option) => ValueMemberPath?.Invoke(option) ?? option.EffectiveValue;

    private void EnsureFilterBox()
    {
        if (_filterBox is not null || !_filterable)
        {
            return;
        }

        _filterBox = new TextBox
        {
            BorderStyle = BorderStyle.None,
            AutoSize = false,
            TabStop = false,
        };
        _filterBox.TextChanged += (_, _) =>
        {
            if (!_suppressRefresh)
            {
                FilterText = _filterBox.Text;
            }
        };
        _filterBox.PreviewKeyDown += OnFilterBoxPreviewKeyDown;
        _filterBox.KeyDown += OnFilterBoxKeyDown;
        _filterBox.MouseWheel += OnFilterBoxMouseWheel;
        Controls.Add(_filterBox);
    }

    private void OnFilterBoxPreviewKeyDown(object? sender, PreviewKeyDownEventArgs e)
    {
        if (e.KeyCode is Keys.Down or Keys.Up or Keys.PageUp or Keys.PageDown or Keys.Enter or Keys.Escape)
        {
            e.IsInputKey = true;
        }
    }

    private void OnFilterBoxKeyDown(object? sender, KeyEventArgs e)
    {
        if (!Enabled)
        {
            return;
        }

        if (!_dropdownOpen)
        {
            if (e.KeyCode == Keys.Down && e.Alt)
            {
                ToggleDropdown();
                e.Handled = true;
            }

            return;
        }

        if (HandleFilterBoxNavigation(e))
        {
            e.Handled = true;
            e.SuppressKeyPress = true;
        }
    }

    private void OnFilterBoxMouseWheel(object? sender, MouseEventArgs e)
    {
        if (_dropdownOpen)
        {
            _activeList?.HandleWheel(e.Delta);
        }
    }

    private void LayoutFilterBox()
    {
        if (_filterBox is null || _filterBox.IsDisposed)
        {
            return;
        }

        if (!_filterable)
        {
            _filterBox.Visible = false;
            return;
        }

        var padding = Theme.InputPadding(EffectiveSize);
        var left = ScaleDip((float)padding.Left);
        _filterBox.Visible = true;
        _filterBox.Font = Theme.GetFont((float)Theme.Scalar(ElTokenKeys.FontSizeBase), FontStyle.Regular, DpiScale);
        _filterBox.Bounds = new Rectangle(left, Math.Max(0, (Height - _filterBox.PreferredHeight) / 2), Math.Max(1, Width - left - ScaleDip(28)), _filterBox.PreferredHeight);
    }

    private async Task FilterTextChangedAsync()
    {
        if (_remote && _remoteMethod is not null)
        {
            _remoteCts?.Cancel();
            _remoteCts?.Dispose();
            var cts = new CancellationTokenSource();
            _remoteCts = cts;
            try
            {
                var result = await _remoteMethod(_filterText, cts.Token).ConfigureAwait(true);
                if (cts.IsCancellationRequested)
                {
                    return;
                }

                _items.Clear();
                _items.AddRange(result);
            }
            catch (OperationCanceledException)
            {
                return;
            }
            finally
            {
                if (!cts.IsCancellationRequested && !IsDisposed)
                {
                    Invalidate();
                }
            }

            return;
        }

        if (!IsDisposed)
        {
            Invalidate();
        }
    }

    private IEnumerable<ElOption> EnumerateVisibleItems()
    {
        if (!HasFilterText)
        {
            return _items;
        }

        return FilterMethod is null
            ? _items.Where(o => LabelOf(o).IndexOf(_filterText, StringComparison.OrdinalIgnoreCase) >= 0)
            : _items.Where(o => FilterMethod(o, _filterText));
    }

    private void CommitSelection(ElOption option)
    {
        if (option.Disabled)
        {
            return;
        }

        if (!_multiple)
        {
            SelectedIndex = _items.IndexOf(option);
            ElWinOverlayManager.HideDropdown();
            if (!IsDisposed)
            {
                Focus();
                Invalidate();
            }

            return;
        }

        var existing = _selectedOptions.IndexOf(option);
        if (existing >= 0)
        {
            _selectedOptions.RemoveAt(existing);
        }
        else
        {
            if (MultipleLimit > 0 && _selectedOptions.Count >= MultipleLimit)
            {
                return;
            }

            _selectedOptions.Add(option);
        }

        Invalidate();
        RaiseSelectionChanged();
        if (!IsDisposed)
        {
            Focus();
        }
    }

    private ElOption? CreateOptionFromFilter()
    {
        if (!AllowCreate || string.IsNullOrWhiteSpace(_filterText))
        {
            return null;
        }

        var option = new ElOption(_filterText.Trim());
        _items.Add(option);
        return option;
    }

    private void OnListCommit(int index)
    {
        if (_activeList is not null && index >= 0 && index < _activeList.Items.Count)
        {
            CommitSelection(_activeList.Items[index]);
            if (_multiple)
            {
                return;
            }
        }

        ElWinOverlayManager.HideDropdown();
        if (!IsDisposed)
        {
            Focus();
            Invalidate();
        }
    }

    private void OnDropdownClosed()
    {
        if (_activeList is not null)
        {
            _activeList.Commit -= OnListCommit;
            _activeList = null;
        }

        _dropdownOpen = false;
        NotifyAccessibilityStateChanged();
        if (_filterBox is not null)
        {
            _filterText = string.Empty;
            _suppressRefresh = true;
            _filterBox.Text = string.Empty;
            _suppressRefresh = false;
        }

        VisibleChange?.Invoke(this, false);
        if (!IsDisposed)
        {
            Invalidate();
        }
    }

}
