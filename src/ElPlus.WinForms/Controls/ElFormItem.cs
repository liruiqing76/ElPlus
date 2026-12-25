using System.ComponentModel;
using System.Drawing;
using System.Globalization;
using System.Reflection;
using System.Text.RegularExpressions;

namespace ElPlus.WinForms;

/// <summary>
/// 表单项容器，对应 Element Plus 的 <c>el-form-item</c>：负责标签、必填星号、内容区与校验错误提示。
/// 子控件放入 <see cref="Control.Controls"/>，布局时自动填入内容区。
/// </summary>
public class ElFormItem : Panel
{
    private string? _label;
    private string? _prop;
    private bool _required;
    private double _labelWidth = double.NaN;
    private object? _value;
    private bool _hasExplicitValue;
    private ElValidationState _validateState = ElValidationState.None;
    private string? _error;
    private bool _formDisabledApplied;
    private RectangleF _contentBounds;
    private ElFormLabelPosition? _labelPosition;
    private bool _inlineMessage;

    /// <summary>初始化表单项。</summary>
    public ElFormItem()
    {
        DoubleBuffered = true;
        Size = new Size(420, 58);
        Padding = new Padding(0, 4, 0, 0);
        ElWinThemeManager.ThemeChanged += OnGlobalThemeChanged;
    }

    /// <summary>字段名，对应 Element Plus 的 <c>prop</c>，默认 null。</summary>
    [DefaultValue(null)]
    public string? Prop
    {
        get => _prop;
        set
        {
            _prop = value;
            SyncFromForm();
        }
    }

    /// <summary>标签文本，默认 null。</summary>
    [DefaultValue(null)]
    public string? Label
    {
        get => _label;
        set
        {
            _label = value;
            Invalidate();
        }
    }

    /// <summary>标签宽度（DIP）；默认 <see cref="double.NaN"/> 表示继承表单设置，未设置时使用 80。</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public double LabelWidth
    {
        get => _labelWidth;
        set
        {
            _labelWidth = value;
            PerformLayout();
            Invalidate();
        }
    }

    /// <summary>是否强制显示必填星号，默认 false。</summary>
    [DefaultValue(false)]
    public bool Required
    {
        get => _required;
        set
        {
            _required = value;
            Invalidate();
        }
    }

    /// <summary>直接绑定的校验值；设置后优先于从模型或子控件读取，默认 null（未显式设置）。</summary>
    [DefaultValue(null)]
    public object? Value
    {
        get => _value;
        set
        {
            _value = value;
            _hasExplicitValue = true;
        }
    }

    /// <summary>本表单项的校验规则集合。</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public List<ElFormRule> Rules { get; } = new();

    /// <summary>是否显示错误文案；null 表示继承所属表单设置。</summary>
    [DefaultValue(null)]
    public bool? ShowMessage { get; set; }

    /// <summary>
    /// 标签位置；null（默认）表示继承所属 <see cref="ElForm.LabelPosition"/>。
    /// 对齐 Element Plus <c>el-form-item</c> 的 <c>label-position</c>。
    /// </summary>
    [DefaultValue(null)]
    public ElFormLabelPosition? LabelPosition
    {
        get => _labelPosition;
        set
        {
            if (_labelPosition == value)
            {
                return;
            }

            _labelPosition = value;
            PerformLayout();
            Invalidate();
        }
    }

    /// <summary>
    /// 错误文案是否以行内方式显示（紧跟在内容右侧、不额外占用下方一行），默认 false。
    /// 对齐 Element Plus <c>inline-message</c>；为 true 时内容区不再预留错误行高度。
    /// </summary>
    [DefaultValue(false)]
    public bool InlineMessage
    {
        get => _inlineMessage;
        set
        {
            if (_inlineMessage == value)
            {
                return;
            }

            _inlineMessage = value;
            PerformLayout();
            Invalidate();
        }
    }

    /// <summary>
    /// 生效的标签位置（只读）：优先 <see cref="LabelPosition"/>，否则继承所属表单，都未设置时为
    /// <see cref="ElFormLabelPosition.Right"/>。
    /// </summary>
    [Browsable(false)]
    public ElFormLabelPosition EffectiveLabelPosition =>
        _labelPosition ?? FindOwnerForm()?.LabelPosition ?? ElFormLabelPosition.Right;

    /// <summary>生效的标签后缀（只读）：取所属表单的 <see cref="ElForm.LabelSuffix"/>，无表单时为 null。</summary>
    [Browsable(false)]
    public string? EffectiveLabelSuffix => FindOwnerForm()?.LabelSuffix;

    /// <summary>生效的「隐藏必填星号」设置（只读）：取所属表单的 <see cref="ElForm.HideRequiredAsterisk"/>，无表单时为 false。</summary>
    [Browsable(false)]
    public bool EffectiveHideRequiredAsterisk => FindOwnerForm()?.HideRequiredAsterisk ?? false;

    /// <summary>生效的必填星号位置（只读）：取所属表单的 <see cref="ElForm.RequireAsteriskPosition"/>，无表单时为 <see cref="ElFormRequireAsteriskPosition.Left"/>。</summary>
    [Browsable(false)]
    public ElFormRequireAsteriskPosition EffectiveRequireAsteriskPosition =>
        FindOwnerForm()?.RequireAsteriskPosition ?? ElFormRequireAsteriskPosition.Left;

    /// <summary>生效的行内表单设置（只读）：取所属表单的 <see cref="ElForm.Inline"/>，无表单时为 false。</summary>
    [Browsable(false)]
    public bool EffectiveInline => FindOwnerForm()?.Inline ?? false;

    /// <summary>生效的校验状态图标开关（只读）：取所属表单的 <see cref="ElForm.StatusIcon"/>，无表单时为 false。</summary>
    [Browsable(false)]
    public bool EffectiveStatusIcon => FindOwnerForm()?.StatusIcon ?? false;

    /// <summary>
    /// 是否显示错误文案（只读）：<see cref="HasError"/> 与生效的 <see cref="ShowMessage"/> 同时为真时为 true。
    /// 对应 Element Plus <c>show-error</c>。
    /// </summary>
    [Browsable(false)]
    public bool ShowError
    {
        get
        {
            var showMessage = ShowMessage ?? FindOwnerForm()?.ShowMessage ?? true;
            return HasError && showMessage;
        }
    }

    /// <summary>当前错误消息（只读），无错误时为 null。</summary>
    [Browsable(false)]
    public string? Error => _error;

    /// <summary>是否存在校验错误。</summary>
    [Browsable(false)]
    public bool HasError => !string.IsNullOrEmpty(_error);

    /// <summary>当前校验状态。</summary>
    [Browsable(false)]
    public ElValidationState ValidateState => _validateState;

    /// <summary>是否显示必填星号（由 <see cref="Required"/> 与规则推导）。</summary>
    [Browsable(false)]
    public bool IsRequired => _required || GetAllRules().Any(r => r.Required);

    /// <summary>表单结果里该字段使用的键：优先 <see cref="Prop"/>，其次 <see cref="Control.Name"/>。</summary>
    internal string FieldKey =>
        !string.IsNullOrWhiteSpace(_prop) ? _prop! :
        !string.IsNullOrWhiteSpace(Name) ? Name :
        "field";

    /// <summary>按触发时机校验本项；提交时校验全部规则，Blur / Change 只校验匹配触发器的规则。</summary>
    /// <param name="trigger">触发时机，默认 <see cref="ElFormTrigger.Submit"/>。</param>
    public bool Validate(ElFormTrigger trigger = ElFormTrigger.Submit)
    {
        var rules = GetAllRules();
        var applicable = trigger == ElFormTrigger.Submit
            ? rules
            : rules.Where(r => r.Trigger == ElFormTrigger.All || r.Trigger == trigger).ToList();
        if (trigger != ElFormTrigger.Submit && applicable.Count == 0)
        {
            return true;
        }

        var value = ResolveValue();
        var label = string.IsNullOrWhiteSpace(_label) ? (_prop ?? string.Empty) : _label!;
        string? error = null;
        foreach (var rule in applicable)
        {
            error = EvaluateRule(rule, value, label);
            if (error is not null)
            {
                break;
            }
        }

        if (error is not null)
        {
            SetError(error);
            SetState(ElValidationState.Error);
            return false;
        }

        SetError(null);
        SetState(ElValidationState.Success);
        return true;
    }

    /// <summary>
    /// 按触发时机异步校验本项。对齐 Element Plus <c>validate</c> 的 Promise 形态；
    /// WinForms 侧校验是同步的，因此返回一个已完成的任务，结果与 <see cref="Validate"/> 一致。
    /// </summary>
    /// <param name="trigger">触发时机，默认 <see cref="ElFormTrigger.Submit"/>。</param>
    /// <returns>校验是否通过。</returns>
    public Task<bool> ValidateAsync(ElFormTrigger trigger = ElFormTrigger.Submit) =>
        Task.FromResult(Validate(trigger));

    /// <summary>清除本项校验状态与错误文案。</summary>
    public void ClearValidate()
    {
        SetError(null);
        SetState(ElValidationState.None);
    }

    /// <summary>重置本项内容控件到初始值，并清除校验状态。</summary>
    public void ResetField()
    {
        foreach (var control in Controls.OfType<IElWinFormControl>())
        {
            control.ResetFormValue();
        }

        ClearValidate();
    }

    /// <summary>同步所属表单设置（标签位置 / 宽度 / 禁用 / 校验消息开关）。</summary>
    internal void SyncFromForm()
    {
        PerformLayout();
        ApplyFormDisabled(FindOwnerForm()?.Disabled ?? false);
        Invalidate(true);
    }

    /// <summary>按所属表单的 Disabled 状态切换子控件可用性，不覆盖用户显式设置的禁用。</summary>
    internal void ApplyFormDisabled(bool disabled)
    {
        if (disabled)
        {
            if (_formDisabledApplied)
            {
                return;
            }

            _formDisabledApplied = true;
            foreach (Control child in Controls)
            {
                if (child.Enabled)
                {
                    child.Enabled = false;
                }
            }

            return;
        }

        if (!_formDisabledApplied)
        {
            return;
        }

        _formDisabledApplied = false;
        foreach (Control child in Controls)
        {
            if (!child.Enabled)
            {
                child.Enabled = true;
            }
        }
    }

    /// <inheritdoc />
    protected override void OnControlAdded(ControlEventArgs e)
    {
        base.OnControlAdded(e);
        if (e.Control is null)
        {
            return;
        }

        e.Control.Leave += OnChildLeave;
        e.Control.TextChanged += OnChildTextChanged;
        if (FindOwnerForm()?.Disabled == true)
        {
            _formDisabledApplied = true;
            e.Control.Enabled = false;
        }

        PerformLayout();
    }

    /// <inheritdoc />
    protected override void OnControlRemoved(ControlEventArgs e)
    {
        base.OnControlRemoved(e);
        if (e.Control is null)
        {
            return;
        }

        e.Control.Leave -= OnChildLeave;
        e.Control.TextChanged -= OnChildTextChanged;
    }

    /// <inheritdoc />
    protected override void OnLayout(LayoutEventArgs levent)
    {
        base.OnLayout(levent);
        var form = FindOwnerForm();
        var inner = new Rectangle(Padding.Left, Padding.Top, Math.Max(0, ClientSize.Width - Padding.Horizontal), Math.Max(0, ClientSize.Height - Padding.Vertical));

        var position = EffectiveLabelPosition;
        var labelWidthDip = !double.IsNaN(_labelWidth)
            ? _labelWidth
            : form is not null && !double.IsNaN(form.LabelWidth) ? form.LabelWidth : 80;
        var scale = DeviceDpi <= 0 ? 1f : DeviceDpi / 96f;
        var labelWidth = Math.Max(0, (int)Math.Round(labelWidthDip * scale));
        var labelHeight = position == ElFormLabelPosition.Top ? (int)Math.Round(22 * scale) : 0;
        var gap = (int)Math.Round(8 * scale);

        var contentX = position == ElFormLabelPosition.Top ? inner.X : inner.X + labelWidth + gap;
        var contentY = inner.Y + labelHeight;
        var contentWidth = Math.Max(0, inner.Right - contentX);
        // InlineMessage 为 true 时错误文案与内容同一行，不再预留下方错误行。
        var errorReserve = _inlineMessage ? 0 : (int)Math.Round(20 * scale);
        // StatusIcon 为 true 时内容区右侧让出图标槽位，避免输入框被状态图标压住。
        var statusReserve = EffectiveStatusIcon ? (int)Math.Round(18 * scale) : 0;
        contentWidth = Math.Max(0, contentWidth - statusReserve);
        var contentHeight = Math.Max(0, inner.Bottom - contentY - errorReserve);
        _contentBounds = new RectangleF(contentX, contentY, contentWidth, contentHeight);

        var y = contentY;
        foreach (Control child in Controls)
        {
            if (!child.Visible)
            {
                continue;
            }

            var available = Math.Max(0, contentY + contentHeight - y);
            if (available <= 0)
            {
                break;
            }

            var desiredHeight = child.Height > 0 ? Math.Min(child.Height, available) : available;
            child.SetBounds(contentX, y, contentWidth, desiredHeight);
            y += desiredHeight + (int)Math.Round(4 * scale);
        }
    }

    /// <inheritdoc />
    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var form = FindOwnerForm();
        var theme = ElWinThemeManager.ResolveFor(this);
        var g = e.Graphics;
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;

        var scale = DeviceDpi <= 0 ? 1f : DeviceDpi / 96f;
        var position = EffectiveLabelPosition;
        var labelWidthDip = !double.IsNaN(_labelWidth)
            ? _labelWidth
            : form is not null && !double.IsNaN(form.LabelWidth) ? form.LabelWidth : 80;
        var inner = new Rectangle(Padding.Left, Padding.Top, Math.Max(0, ClientSize.Width - Padding.Horizontal), Math.Max(0, ClientSize.Height - Padding.Vertical));
        var labelWidth = Math.Max(0, (int)Math.Round(labelWidthDip * scale));
        var gap = (int)Math.Round(8 * scale);
        using var labelFont = theme.CreateFont((float)theme.Scalar(ElTokenKeys.FontSizeBase), FontStyle.Regular, scale);
        using var asteriskFont = theme.CreateFont((float)theme.Scalar(ElTokenKeys.FontSizeBase), FontStyle.Regular, scale);

        if (!string.IsNullOrEmpty(_label))
        {
            var label = _label! + (EffectiveLabelSuffix ?? string.Empty);
            var showAsterisk = IsRequired && !EffectiveHideRequiredAsterisk;
            var asteriskRight = EffectiveRequireAsteriskPosition == ElFormRequireAsteriskPosition.Right;
            var textSize = TextRenderer.MeasureText(g, label, labelFont);
            int labelX;
            int labelY;
            int labelH;
            if (position == ElFormLabelPosition.Top)
            {
                labelX = asteriskRight ? inner.X + (int)Math.Round(9 * scale) : inner.X;
                labelY = inner.Y;
                labelH = Math.Max(textSize.Height, (int)Math.Round(20 * scale));
            }
            else
            {
                labelX = position == ElFormLabelPosition.Right ? inner.X + labelWidth - textSize.Width : inner.X;
                if (asteriskRight)
                {
                    labelX += (int)Math.Round(9 * scale);
                }

                labelY = _contentBounds.IsEmpty ? inner.Y : (int)_contentBounds.Y;
                labelH = _contentBounds.IsEmpty ? Math.Max(textSize.Height, (int)Math.Round(32 * scale)) : (int)_contentBounds.Height;
            }

            if (showAsterisk)
            {
                // 星号默认在标签左侧；RequireAsteriskPosition=Right 时贴到标签文字右侧。
                var starX = asteriskRight ? labelX + textSize.Width : labelX - (int)Math.Round(9 * scale);
                var starRect = new Rectangle(starX, labelY, (int)Math.Round(9 * scale), labelH);
                ElPainter.DrawText(
                    g,
                    "*",
                    starRect,
                    asteriskFont,
                    theme.Color("Danger"),
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
            }

            ElPainter.DrawText(
                g,
                label,
                new Rectangle(labelX, labelY, textSize.Width + 2, labelH),
                labelFont,
                theme.Color("TextRegular"),
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
        }

        // StatusIcon：在内容区右侧绘制校验状态图标（成功 ✓ / 失败 ✕）。
        if (EffectiveStatusIcon && !_contentBounds.IsEmpty && _validateState != ElValidationState.None)
        {
            var iconSize = (int)Math.Round(14 * scale);
            var iconRect = new Rectangle(
                (int)_contentBounds.Right + (int)Math.Round(2 * scale),
                (int)(_contentBounds.Y + (_contentBounds.Height - iconSize) / 2f),
                iconSize,
                iconSize);
            var success = _validateState == ElValidationState.Success;
            using var iconFont = theme.CreateFont((float)theme.Scalar(ElTokenKeys.FontSizeSmall), FontStyle.Bold, scale);
            ElPainter.DrawText(
                g,
                success ? "✓" : "✕",
                iconRect,
                iconFont,
                success ? theme.Color("Success") : theme.Color("Danger"),
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
        }

        if (ShowError && !_contentBounds.IsEmpty)
        {
            using var errorFont = theme.CreateFont((float)theme.Scalar(ElTokenKeys.FontSizeSmall), FontStyle.Regular, scale);
            Rectangle errorRect;
            if (_inlineMessage)
            {
                // 行内错误：紧贴内容右侧单行显示，不占下方空间。
                var errorX = (int)_contentBounds.Right + (int)Math.Round(8 * scale);
                errorRect = new Rectangle(errorX, (int)_contentBounds.Y, Math.Max(0, ClientSize.Width - errorX - Padding.Right), (int)_contentBounds.Height);
            }
            else
            {
                var errorTop = (int)Math.Round(_contentBounds.Bottom + 2 * scale);
                errorRect = new Rectangle((int)_contentBounds.X, errorTop, (int)_contentBounds.Width, Math.Max(0, ClientSize.Height - errorTop - Padding.Bottom));
            }

            ElPainter.DrawText(
                g,
                _error,
                errorRect,
                errorFont,
                theme.Color("Danger"),
                TextFormatFlags.Left | (_inlineMessage ? TextFormatFlags.VerticalCenter : TextFormatFlags.Top) | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
        }
    }

    private void OnChildLeave(object? sender, EventArgs e) => Validate(ElFormTrigger.Blur);

    private void OnChildTextChanged(object? sender, EventArgs e)
    {
        if (sender is Control control && control.Focused)
        {
            Validate(ElFormTrigger.Change);
        }
    }

    private List<ElFormRule> GetAllRules()
    {
        var rules = new List<ElFormRule>(Rules);
        var form = FindOwnerForm();
        if (form is not null && !string.IsNullOrWhiteSpace(_prop))
        {
            rules.AddRange(form.GetFormRules(_prop));
        }

        return rules;
    }

    private object? ResolveValue()
    {
        if (_hasExplicitValue)
        {
            return _value;
        }

        var form = FindOwnerForm();
        if (form?.Model is not null && !string.IsNullOrWhiteSpace(_prop))
        {
            if (TryResolvePath(form.Model, _prop!, out var resolved))
            {
                return resolved;
            }
        }

        var control = Controls.OfType<IElWinFormControl>().FirstOrDefault();
        return control is not null ? control.GetFormValue() : _value;
    }

    private static bool TryResolvePath(object model, string path, out object? result)
    {
        var current = model;
        foreach (var segment in path.Split('.'))
        {
            if (current is null)
            {
                result = null;
                return false;
            }

            if (current is System.Collections.IDictionary dictionary)
            {
                if (!dictionary.Contains(segment))
                {
                    result = null;
                    return false;
                }

                current = dictionary[segment];
                continue;
            }

            var type = current.GetType();
            var property = type.GetProperty(segment, BindingFlags.Public | BindingFlags.Instance | BindingFlags.IgnoreCase);
            if (property is not null)
            {
                current = property.GetValue(current);
                continue;
            }

            var field = type.GetField(segment, BindingFlags.Public | BindingFlags.Instance | BindingFlags.IgnoreCase);
            if (field is not null)
            {
                current = field.GetValue(current);
                continue;
            }

            result = null;
            return false;
        }

        result = current;
        return true;
    }

    private static string? EvaluateRule(ElFormRule rule, object? value, string label)
    {
        var isEmpty = IsEmpty(value);
        if (rule.Required && isEmpty)
        {
            return rule.Message ?? $"请输入{label}";
        }

        if (isEmpty)
        {
            return null;
        }

        if (rule.MinLength.HasValue || rule.MaxLength.HasValue)
        {
            var length = GetLength(value);
            if (length is null)
            {
                return rule.Message ?? $"{label}长度不符合要求";
            }

            if (rule.MinLength.HasValue && length.Value < rule.MinLength.Value)
            {
                return rule.Message ?? $"{label}长度不能少于 {rule.MinLength.Value}";
            }

            if (rule.MaxLength.HasValue && length.Value > rule.MaxLength.Value)
            {
                return rule.Message ?? $"{label}长度不能超过 {rule.MaxLength.Value}";
            }
        }

        if (!string.IsNullOrEmpty(rule.Pattern))
        {
            var text = value as string ?? Convert.ToString(value, CultureInfo.InvariantCulture) ?? string.Empty;
            if (!Regex.IsMatch(text, rule.Pattern))
            {
                return rule.Message ?? $"{label}格式不正确";
            }
        }

        if (rule.Min.HasValue || rule.Max.HasValue)
        {
            if (!TryGetNumber(value, out var number))
            {
                return rule.Message ?? $"{label}必须是数字";
            }

            if (rule.Min.HasValue && number < rule.Min.Value)
            {
                return rule.Message ?? $"{label}不能小于 {rule.Min.Value}";
            }

            if (rule.Max.HasValue && number > rule.Max.Value)
            {
                return rule.Message ?? $"{label}不能大于 {rule.Max.Value}";
            }
        }

        if (rule.Validator is not null)
        {
            var message = rule.Validator(value);
            if (!string.IsNullOrEmpty(message))
            {
                return message;
            }
        }

        return null;
    }

    private static bool IsEmpty(object? value)
    {
        if (value is null)
        {
            return true;
        }

        if (value is string text)
        {
            return text.Length == 0;
        }

        if (value is System.Collections.ICollection collection)
        {
            return collection.Count == 0;
        }

        if (value is System.Collections.IEnumerable enumerable)
        {
            var enumerator = enumerable.GetEnumerator();
            try
            {
                return !enumerator.MoveNext();
            }
            finally
            {
                (enumerator as IDisposable)?.Dispose();
            }
        }

        return false;
    }

    private static int? GetLength(object? value)
    {
        if (value is string text)
        {
            return text.Length;
        }

        if (value is System.Collections.ICollection collection)
        {
            return collection.Count;
        }

        if (value is System.Collections.IEnumerable enumerable)
        {
            var count = 0;
            foreach (var _ in enumerable)
            {
                count++;
            }

            return count;
        }

        return null;
    }

    private static bool TryGetNumber(object? value, out double number)
    {
        switch (value)
        {
            case double d:
                number = d;
                return true;
            case float f:
                number = f;
                return true;
            case int i:
                number = i;
                return true;
            case long l:
                number = l;
                return true;
            case decimal m:
                number = (double)m;
                return true;
            case string text:
                return double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out number) ||
                       double.TryParse(text, NumberStyles.Float, CultureInfo.CurrentCulture, out number);
            default:
                number = 0;
                return false;
        }
    }

    private void SetError(string? message)
    {
        _error = string.IsNullOrEmpty(message) ? null : message;
        var invalid = HasError;
        foreach (var child in Controls.OfType<IElWinFormControl>())
        {
            child.IsInvalid = invalid;
        }

        Invalidate(false);
    }

    private void SetState(ElValidationState state)
    {
        _validateState = state;
        Invalidate(false);
    }

    /// <inheritdoc />
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            ElWinThemeManager.ThemeChanged -= OnGlobalThemeChanged;
        }

        base.Dispose(disposing);
    }

    private void OnGlobalThemeChanged(object? sender, EventArgs e) => Invalidate(false);

    private ElForm? FindOwnerForm()
    {
        for (var current = Parent; current is not null; current = current.Parent)
        {
            if (current is ElForm form)
            {
                return form;
            }
        }

        return null;
    }
}
