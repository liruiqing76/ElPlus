using System;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;

namespace ElPlus;

/// <summary>
/// <see cref="ElInput"/> 的 UI 自动化对等体：向辅助技术暴露为编辑框，并支持 <see cref="IValueProvider"/> 读写文本。
/// </summary>
public sealed class ElInputAutomationPeer : FrameworkElementAutomationPeer, IValueProvider
{
    /// <summary>初始化输入框自动化对等体。</summary>
    /// <param name="owner">所属输入框控件。</param>
    public ElInputAutomationPeer(ElInput owner)
        : base(owner)
    {
    }

    /// <summary>获取文本值；只读或禁用时设置会抛出 <see cref="InvalidOperationException"/>。</summary>
    public string Value => Input.Text ?? string.Empty;

    /// <summary>当前是否只读（<see cref="ElInput.Readonly"/> 为 true 或控件被禁用）。</summary>
    public bool IsReadOnly => Input.Readonly || !Input.IsEnabled;

    /// <summary>设置输入框文本。</summary>
    /// <param name="value">新的文本值；null 按空字符串处理。</param>
    /// <exception cref="InvalidOperationException">输入框处于只读或禁用状态。</exception>
    public void SetValue(string value)
    {
        if (IsReadOnly)
        {
            throw new InvalidOperationException("输入框处于只读或禁用状态，无法设置文本。");
        }

        Input.Text = value ?? string.Empty;
    }

    private ElInput Input => (ElInput)Owner;

    /// <inheritdoc />
    protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Edit;

    /// <inheritdoc />
    protected override string GetClassNameCore() => nameof(ElInput);

    /// <inheritdoc />
    protected override string GetNameCore()
    {
        var name = base.GetNameCore();
        if (!string.IsNullOrEmpty(name))
        {
            return name;
        }

        return Input.Placeholder ?? string.Empty;
    }

    /// <inheritdoc />
    public override object? GetPattern(PatternInterface patternInterface) =>
        patternInterface == PatternInterface.Value ? this : base.GetPattern(patternInterface);
}
