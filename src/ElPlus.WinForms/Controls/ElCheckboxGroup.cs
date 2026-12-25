using System.ComponentModel;

namespace ElPlus.WinForms;

/// <summary>
/// 复选框组，对应 Element Plus 的 <c>el-checkbox-group</c>。
/// 作为容器管理多个 <see cref="ElCheckbox"/> 子控件，汇总选中值并参与表单校验。
/// </summary>
public class ElCheckboxGroup : FlowLayoutPanel, IElWinFormControl
{
    private bool _invalid;
    private bool _initialCaptured;
    private List<object?> _initialValues = new();
    private bool _syncing;
    private int _min;
    private int _max;

    /// <summary>初始化复选框组。</summary>
    public ElCheckboxGroup()
    {
        AutoSize = true;
        AutoSizeMode = AutoSizeMode.GrowAndShrink;
        WrapContents = true;
        BackColor = Color.Transparent;
    }

    /// <summary>当前选中值集合（按子控件顺序）；赋值会同步各子控件选中态。</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    [Browsable(false)]
    public IList<object?> SelectedValues
    {
        get
        {
            var result = new List<object?>();
            foreach (var checkbox in Children())
            {
                if (checkbox.Checked)
                {
                    result.Add(checkbox.Value ?? checkbox.Text);
                }
            }

            return result;
        }
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            _syncing = true;
            try
            {
                foreach (var checkbox in Children())
                {
                    var key = checkbox.Value ?? checkbox.Text;
                    checkbox.Checked = value.Any(item => Equals(item, key));
                }
            }
            finally
            {
                _syncing = false;
            }

            Invalidate(true);
            RaiseChanged();
        }
    }

    /// <summary>选中值集合变化时触发。</summary>
    public event EventHandler? SelectedValuesChanged;

    /// <summary>
    /// 选中值集合变化时触发，对齐 WPF ElCheckboxGroup.SelectionChanged；
    /// 与 <see cref="SelectedValuesChanged"/> 同时触发，二者可互换使用。
    /// </summary>
    public event EventHandler? SelectionChanged;

    /// <summary>是否显示校验错误态（由 <see cref="ElFormItem"/> 驱动），默认 false。</summary>
    [DefaultValue(false)]
    public bool IsInvalid
    {
        get => _invalid;
        set
        {
            _invalid = value;
            foreach (var checkbox in Children())
            {
                checkbox.IsInvalid = value;
            }

            Invalidate(true);
        }
    }

    /// <summary>最少勾选数量，0 表示不限制，默认 0；对齐 WPF ElCheckboxGroup.Min。</summary>
    [DefaultValue(0)]
    public int Min
    {
        get => _min;
        set => _min = value < 0 ? throw new ArgumentOutOfRangeException(nameof(value), "最少勾选数量不能为负数。") : value;
    }

    /// <summary>最多勾选数量，0 表示不限制，默认 0；对齐 WPF ElCheckboxGroup.Max。</summary>
    [DefaultValue(0)]
    public int Max
    {
        get => _max;
        set => _max = value < 0 ? throw new ArgumentOutOfRangeException(nameof(value), "最多勾选数量不能为负数。") : value;
    }

    object? IElWinFormControl.GetFormValue()
    {
        CaptureInitial();
        return SelectedValues.ToArray();
    }

    void IElWinFormControl.ResetFormValue()
    {
        CaptureInitial();
        SelectedValues = _initialValues.ToList();
    }

    /// <inheritdoc />
    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        CaptureInitial();
    }

    /// <inheritdoc />
    protected override void OnControlAdded(ControlEventArgs e)
    {
        base.OnControlAdded(e);
        if (e.Control is ElCheckbox checkbox)
        {
            checkbox.CheckedChanged += OnChildCheckedChanged;
            checkbox.IsInvalid = _invalid;
        }
    }

    /// <inheritdoc />
    protected override void OnControlRemoved(ControlEventArgs e)
    {
        base.OnControlRemoved(e);
        if (e.Control is ElCheckbox checkbox)
        {
            checkbox.CheckedChanged -= OnChildCheckedChanged;
        }
    }

    /// <summary>将全部子复选框勾选或取消勾选。</summary>
    /// <param name="selectAll">true 全选，false 全不选。</param>
    public void SelectAll(bool selectAll = true)
    {
        _syncing = true;
        try
        {
            foreach (var checkbox in Children())
            {
                if (checkbox.Enabled)
                {
                    checkbox.Checked = selectAll;
                }
            }
        }
        finally
        {
            _syncing = false;
        }

        RaiseChanged();
    }

    private List<ElCheckbox> Children() => Controls.OfType<ElCheckbox>().ToList();

    private void OnChildCheckedChanged(object? sender, EventArgs e)
    {
        if (_syncing)
        {
            return;
        }

        if (sender is ElCheckbox checkbox)
        {
            var count = SelectedValues.Count;
            if (Max > 0 && count > Max && checkbox.Checked)
            {
                _syncing = true;
                try
                {
                    checkbox.Checked = false;
                }
                finally
                {
                    _syncing = false;
                }

                return;
            }

            if (Min > 0 && count < Min && !checkbox.Checked)
            {
                _syncing = true;
                try
                {
                    checkbox.Checked = true;
                }
                finally
                {
                    _syncing = false;
                }

                return;
            }
        }

        RaiseChanged();
    }

    private void RaiseChanged()
    {
        SelectedValuesChanged?.Invoke(this, EventArgs.Empty);
        SelectionChanged?.Invoke(this, EventArgs.Empty);
    }

    private void CaptureInitial()
    {
        if (_initialCaptured)
        {
            return;
        }

        _initialCaptured = true;
        _initialValues = SelectedValues.Cast<object?>().ToList();
    }
}
