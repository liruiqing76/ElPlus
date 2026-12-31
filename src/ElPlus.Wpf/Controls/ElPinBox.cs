using System.Collections.ObjectModel;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace ElPlus;

/// <summary>
/// <see cref="ElPinBox"/> 的单元格状态模型（只读，供模板绑定使用，由控件内部更新）。
/// 不继承自控件基类，不计入控件数量。
/// </summary>
public sealed class ElPinBoxCell
{
    internal ElPinBoxCell(int index, string displayText, bool isFilled, bool isActive)
    {
        Index = index;
        DisplayText = displayText;
        IsFilled = isFilled;
        IsActive = isActive;
    }

    /// <summary>单元格索引（从 0 开始）。</summary>
    public int Index { get; }

    /// <summary>当前显示文本：已填充时为数字字符或掩码圆点，未填充时为空字符串。</summary>
    public string DisplayText { get; }

    /// <summary>该单元格是否已填充字符。</summary>
    public bool IsFilled { get; }

    /// <summary>该单元格是否为当前活动输入位。</summary>
    public bool IsActive { get; }
}

/// <summary>
/// Element Plus 风格 PIN / 验证码分格输入框。用法：<c>&lt;el:ElPinBox Length="6" Mask="True" /&gt;</c>。
/// <para>
/// 仅接受数字字符，<see cref="Value"/> 会被规范化（去除非数字并截断到 <see cref="Length"/>）；
/// 支持键盘数字输入、退格 / 删除、左右 / Home / End 移动活动格与多字符粘贴（<see cref="InputText"/>）；
/// 输入满 <see cref="Length"/> 位时触发 <see cref="Completed"/>，任意值变化触发 <see cref="ValueChanged"/>。
/// 单元格通过 <see cref="ElPinBoxCell"/> 集合暴露给模板，活动格 / 已填充 / 掩码状态全部由 XAML 数据触发器完成。
/// </para>
/// </summary>
[TemplatePart(Name = PartCells, Type = typeof(ItemsControl))]
public class ElPinBox : Control
{
    /// <summary>模板分格容器部件名。</summary>
    public const string PartCells = "PART_Cells";

    /// <summary>允许的最小长度。</summary>
    public const int MinLength = 1;

    /// <summary>允许的最大长度。</summary>
    public const int MaxLength = 12;

    /// <summary>分格数量（1–12），默认 6。</summary>
    public static readonly DependencyProperty LengthProperty = DependencyProperty.Register(
        nameof(Length),
        typeof(int),
        typeof(ElPinBox),
        new FrameworkPropertyMetadata(6, OnLengthChanged),
        value => value is int length && length >= MinLength && length <= MaxLength);

    /// <summary>当前输入值（仅数字，长度不超过 <see cref="Length"/>），默认空字符串，支持双向绑定。</summary>
    public static readonly DependencyProperty ValueProperty = DependencyProperty.Register(
        nameof(Value),
        typeof(string),
        typeof(ElPinBox),
        new FrameworkPropertyMetadata(string.Empty, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnValueChanged, CoerceValue));

    /// <summary>是否以圆点掩码显示已输入字符，默认 false。</summary>
    public static readonly DependencyProperty MaskProperty = DependencyProperty.Register(
        nameof(Mask),
        typeof(bool),
        typeof(ElPinBox),
        new FrameworkPropertyMetadata(false, OnAppearanceChanged));

    /// <summary>控件尺寸；null 表示继承 <see cref="ElSizeScope"/> 作用域，默认 null。</summary>
    public static readonly DependencyProperty SizeProperty = ElSizeScope.AddOwner(typeof(ElPinBox));

    private readonly ObservableCollection<ElPinBoxCell> _cells = new();
    private bool _updatingValue;
    private int _activeIndex;

    static ElPinBox()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(ElPinBox), new FrameworkPropertyMetadata(typeof(ElPinBox)));
    }

    /// <summary>初始化 PIN 输入框（默认 6 位、空值）。</summary>
    public ElPinBox()
    {
        Cells = new ReadOnlyObservableCollection<ElPinBoxCell>(_cells);
        BuildCells();
    }

    /// <summary>分格数量（1–12），默认 6。</summary>
    public int Length
    {
        get => (int)GetValue(LengthProperty);
        set => SetValue(LengthProperty, value);
    }

    /// <summary>当前输入值（仅数字，长度不超过 <see cref="Length"/>），默认空字符串。</summary>
    public string Value
    {
        get => (string)GetValue(ValueProperty);
        set => SetValue(ValueProperty, value);
    }

    /// <summary>是否以圆点掩码显示已输入字符，默认 false。</summary>
    public bool Mask
    {
        get => (bool)GetValue(MaskProperty);
        set => SetValue(MaskProperty, value);
    }

    /// <summary>控件尺寸；null 表示继承 <see cref="ElSizeScope"/> 作用域，默认 null。</summary>
    public ElSize? Size
    {
        get => (ElSize?)GetValue(SizeProperty);
        set => SetValue(SizeProperty, value);
    }

    /// <summary>只读单元格集合（长度随 <see cref="Length"/> 变化），供模板绑定。</summary>
    public ReadOnlyObservableCollection<ElPinBoxCell> Cells { get; }

    /// <summary>输入值发生变化时触发。</summary>
    public event EventHandler? ValueChanged;

    /// <summary>输入值达到 <see cref="Length"/> 位时触发（仅在长度首次达到满位时触发一次）。</summary>
    public event EventHandler? Completed;

    /// <summary>
    /// 输入一段文本（仅保留数字字符，非数字忽略）。用于输入法、粘贴以及自定义按键转发；
    /// 从当前活动格开始覆盖或追加，达到 <see cref="Length"/> 位后停止并触发 <see cref="Completed"/>。
    /// </summary>
    /// <param name="text">待输入的文本；为 null、空字符串或不含数字时不做任何修改。</param>
    public void InputText(string? text)
    {
        if (!IsEnabled || string.IsNullOrEmpty(text))
        {
            return;
        }

        var digits = new StringBuilder(text.Length);
        foreach (var ch in text)
        {
            if (char.IsDigit(ch))
            {
                digits.Append(ch);
            }
        }

        if (digits.Length == 0)
        {
            return;
        }

        var current = Value;
        var chars = new List<char>(current.Length + digits.Length);
        chars.AddRange(current);
        var position = Math.Min(_activeIndex, chars.Count);
        foreach (var ch in digits.ToString())
        {
            if (position >= Length)
            {
                break;
            }

            if (position < chars.Count)
            {
                chars[position] = ch;
            }
            else
            {
                chars.Add(ch);
            }

            position++;
        }

        _updatingValue = true;
        try
        {
            Value = new string(chars.ToArray());
        }
        finally
        {
            _updatingValue = false;
        }

        _activeIndex = Math.Clamp(position, 0, Length - 1);
        UpdateCells();
    }

    /// <inheritdoc />
    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        _ = GetTemplateChild(PartCells);
    }

    /// <inheritdoc />
    protected override void OnTextInput(TextCompositionEventArgs e)
    {
        if (IsEnabled && ContainsDigit(e.Text))
        {
            InputText(e.Text);
            e.Handled = true;
            return;
        }

        base.OnTextInput(e);
    }

    /// <summary>
    /// 从系统剪贴板读取文本并按 <see cref="InputText"/> 规则输入（仅保留数字字符）。
    /// 供 Ctrl+V 快捷键与内部测试调用。
    /// </summary>
    internal bool PasteFromClipboard()
    {
        if (!IsEnabled)
        {
            return false;
        }

        string text;
        try
        {
            if (!Clipboard.ContainsText())
            {
                return false;
            }

            text = Clipboard.GetText();
        }
        catch (ExternalException)
        {
            return false;
        }

        if (string.IsNullOrEmpty(text))
        {
            return false;
        }

        var before = Value;
        InputText(text);
        return !string.Equals(before, Value, StringComparison.Ordinal);
    }

    /// <inheritdoc />
    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (!IsEnabled)
        {
            base.OnKeyDown(e);
            return;
        }

        if (e.Key == Key.V && (Keyboard.Modifiers & ModifierKeys.Control) != 0)
        {
            if (PasteFromClipboard())
            {
                e.Handled = true;
                return;
            }
        }

        switch (e.Key)
        {
            case Key.Back:
                Backspace();
                e.Handled = true;
                break;
            case Key.Delete:
                DeleteAtActive();
                e.Handled = true;
                break;
            case Key.Left:
                MoveActive(-1);
                e.Handled = true;
                break;
            case Key.Right:
                MoveActive(1);
                e.Handled = true;
                break;
            case Key.Home:
                _activeIndex = 0;
                UpdateCells();
                e.Handled = true;
                break;
            case Key.End:
                _activeIndex = Math.Min(Value.Length, Length - 1);
                UpdateCells();
                e.Handled = true;
                break;
            default:
                base.OnKeyDown(e);
                break;
        }
    }

    /// <inheritdoc />
    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
    {
        base.OnMouseLeftButtonDown(e);
        if (!IsEnabled)
        {
            return;
        }

        Focus();
        _activeIndex = Math.Min(Value.Length, Length - 1);
        UpdateCells();
        e.Handled = true;
    }

    private static bool ContainsDigit(string? text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return false;
        }

        foreach (var ch in text)
        {
            if (char.IsDigit(ch))
            {
                return true;
            }
        }

        return false;
    }

    private static object CoerceValue(DependencyObject d, object baseValue)
    {
        var box = (ElPinBox)d;
        var raw = baseValue as string ?? string.Empty;
        var builder = new StringBuilder(Math.Min(raw.Length, box.Length));
        foreach (var ch in raw)
        {
            if (char.IsDigit(ch))
            {
                builder.Append(ch);
                if (builder.Length >= box.Length)
                {
                    break;
                }
            }
        }

        return builder.ToString();
    }

    private static void OnValueChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var box = (ElPinBox)d;
        var oldValue = e.OldValue as string ?? string.Empty;
        var newValue = e.NewValue as string ?? string.Empty;
        if (!box._updatingValue)
        {
            box._activeIndex = Math.Min(newValue.Length, box.Length - 1);
        }

        box.UpdateCells();
        box.ValueChanged?.Invoke(box, EventArgs.Empty);
        if (newValue.Length == box.Length && oldValue.Length != box.Length)
        {
            box.Completed?.Invoke(box, EventArgs.Empty);
        }
    }

    private static void OnLengthChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var box = (ElPinBox)d;
        var current = box.Value;
        if (current.Length > box.Length)
        {
            box.Value = current[..box.Length];
        }

        box._activeIndex = Math.Clamp(box._activeIndex, 0, box.Length - 1);
        box.BuildCells();
    }

    private static void OnAppearanceChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
        ((ElPinBox)d).UpdateCells();

    private void BuildCells()
    {
        while (_cells.Count > Length)
        {
            _cells.RemoveAt(_cells.Count - 1);
        }

        while (_cells.Count < Length)
        {
            _cells.Add(new ElPinBoxCell(_cells.Count, string.Empty, false, _cells.Count == _activeIndex));
        }

        UpdateCells();
    }

    private void UpdateCells()
    {
        var value = Value;
        for (var i = 0; i < _cells.Count; i++)
        {
            var filled = i < value.Length;
            var display = filled ? (Mask ? "●" : value[i].ToString()) : string.Empty;
            var active = i == _activeIndex;
            var cell = _cells[i];
            if (cell.DisplayText != display || cell.IsFilled != filled || cell.IsActive != active)
            {
                _cells[i] = new ElPinBoxCell(i, display, filled, active);
            }
        }
    }

    private void Backspace()
    {
        var current = Value;
        if (current.Length == 0)
        {
            return;
        }

        var index = Math.Min(_activeIndex, current.Length - 1);
        _updatingValue = true;
        try
        {
            Value = current.Remove(index, 1);
        }
        finally
        {
            _updatingValue = false;
        }

        _activeIndex = Math.Clamp(index, 0, Length - 1);
        UpdateCells();
    }

    private void DeleteAtActive()
    {
        var current = Value;
        if (current.Length == 0)
        {
            return;
        }

        var index = Math.Min(_activeIndex, current.Length - 1);
        _updatingValue = true;
        try
        {
            Value = current.Remove(index, 1);
        }
        finally
        {
            _updatingValue = false;
        }

        _activeIndex = Math.Clamp(index, 0, Length - 1);
        UpdateCells();
    }

    private void MoveActive(int delta)
    {
        _activeIndex = Math.Clamp(_activeIndex + delta, 0, Length - 1);
        UpdateCells();
    }
}
