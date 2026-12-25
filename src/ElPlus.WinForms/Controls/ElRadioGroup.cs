using System.ComponentModel;

namespace ElPlus.WinForms;

/// <summary>
/// 单选框组，对应 Element Plus 的 <c>el-radio-group</c>。
/// 作为容器管理多个 <see cref="ElRadio"/> / <see cref="ElRadioButton"/> 子控件并保证互斥。
/// </summary>
public class ElRadioGroup : FlowLayoutPanel, IElWinFormControl
{
    private bool _invalid;
    private bool _initialCaptured;
    private object? _initialValue;
    private bool _syncing;

    /// <summary>初始化单选框组。</summary>
    public ElRadioGroup()
    {
        AutoSize = true;
        AutoSizeMode = AutoSizeMode.GrowAndShrink;
        WrapContents = true;
        BackColor = Color.Transparent;
    }

    /// <summary>当前选中值；未选中时为 null。赋值会选中匹配的子单选框，匹配不到时全部取消。</summary>
    [DefaultValue(null)]
    public object? SelectedValue
    {
        get
        {
            var checkedRadio = Children().FirstOrDefault(r => r.Checked);
            return checkedRadio is null ? null : checkedRadio.Value ?? checkedRadio.Text;
        }
        set
        {
            _syncing = true;
            try
            {
                ElRadio? match = null;
                foreach (var radio in Children())
                {
                    var key = radio.Value ?? radio.Text;
                    if (Equals(key, value))
                    {
                        match = radio;
                    }

                    if (!Equals(key, value))
                    {
                        radio.Checked = false;
                    }
                }

                if (match is not null)
                {
                    match.Checked = true;
                }
            }
            finally
            {
                _syncing = false;
            }

            SelectedValueChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <summary>选中值变化时触发。</summary>
    public event EventHandler? SelectedValueChanged;

    /// <summary>是否显示校验错误态（由 <see cref="ElFormItem"/> 驱动），默认 false。</summary>
    [DefaultValue(false)]
    public bool IsInvalid
    {
        get => _invalid;
        set
        {
            _invalid = value;
            foreach (var radio in Children())
            {
                radio.IsInvalid = value;
            }

            Invalidate(true);
        }
    }

    object? IElWinFormControl.GetFormValue()
    {
        CaptureInitial();
        return SelectedValue;
    }

    void IElWinFormControl.ResetFormValue()
    {
        CaptureInitial();
        SelectedValue = _initialValue;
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
        if (e.Control is ElRadio radio)
        {
            radio.CheckedChanged += OnChildCheckedChanged;
            radio.IsInvalid = _invalid;
            if (radio.Checked)
            {
                CheckSingle(radio);
            }
        }
    }

    /// <inheritdoc />
    protected override void OnControlRemoved(ControlEventArgs e)
    {
        base.OnControlRemoved(e);
        if (e.Control is ElRadio radio)
        {
            radio.CheckedChanged -= OnChildCheckedChanged;
        }
    }

    private List<ElRadio> Children() => Controls.OfType<ElRadio>().ToList();

    private void OnChildCheckedChanged(object? sender, EventArgs e)
    {
        if (_syncing || sender is not ElRadio radio)
        {
            return;
        }

        if (radio.Checked)
        {
            _syncing = true;
            try
            {
                CheckSingle(radio);
            }
            finally
            {
                _syncing = false;
            }

            SelectedValueChanged?.Invoke(this, EventArgs.Empty);
        }
        else if (!Children().Any(r => r.Checked))
        {
            SelectedValueChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    private void CheckSingle(ElRadio target)
    {
        foreach (var radio in Children())
        {
            if (!ReferenceEquals(radio, target) && radio.Checked)
            {
                radio.Checked = false;
            }
        }

        if (!target.Checked)
        {
            target.Checked = true;
        }
    }

    private void CaptureInitial()
    {
        if (_initialCaptured)
        {
            return;
        }

        _initialCaptured = true;
        _initialValue = SelectedValue;
    }
}
