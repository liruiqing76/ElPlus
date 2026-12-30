using System.ComponentModel;
using System.Drawing;

namespace ElPlus.WinForms;

/// <summary>
/// 搜索框：在输入框基础上提供搜索图标、清空与回车搜索事件。
/// </summary>
public class ElSearchBox : ElControlBase
{
    private readonly ElInput _input;
    private readonly System.Windows.Forms.Timer _debounceTimer = new();
    private string _placeholder = string.Empty;

    /// <summary>初始化搜索框。</summary>
    public ElSearchBox()
    {
        Size = new Size(220, 32);
        _input = new ElInput
        {
            Dock = DockStyle.Fill,
            Placeholder = ElWinLocale.Current.Get("el.common.search"),
            Clearable = true,
        };
        _input.TextChanged += (_, _) =>
        {
            OnTextChanged(EventArgs.Empty);
            if (!SearchOnTextChanged)
            {
                return;
            }

            var delay = Math.Max(0, DebounceMilliseconds);
            if (delay <= 0)
            {
                RaiseSearch();
                return;
            }

            _debounceTimer.Stop();
            _debounceTimer.Interval = delay;
            _debounceTimer.Start();
        };
        _input.KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Enter && SearchOnEnter)
            {
                e.Handled = true;
                e.SuppressKeyPress = true;
                RaiseSearch();
            }
        };
        _debounceTimer.Tick += (_, _) =>
        {
            _debounceTimer.Stop();
            RaiseSearch();
        };
        Controls.Add(_input);
    }

    /// <summary>搜索文本。</summary>
    [Browsable(true)]
    [DefaultValue("")]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    [System.Diagnostics.CodeAnalysis.AllowNull]
    public override string Text
    {
        get => _input.Text;
        set => _input.Text = value ?? string.Empty;
    }

    /// <summary>占位文本，默认取 <see cref="ElWinLocale"/> 文案（中文为“搜索”）。</summary>
    [DefaultValue("")]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string Placeholder
    {
        get => _placeholder.Length > 0 ? _placeholder : ElWinLocale.Current.Get("el.common.search");
        set
        {
            _placeholder = value ?? string.Empty;
            _input.Placeholder = Placeholder;
        }
    }

    /// <summary>是否可清空。</summary>
    [DefaultValue(true)]
    public bool Clearable
    {
        get => _input.Clearable;
        set => _input.Clearable = value;
    }

    /// <summary>回车触发搜索。</summary>
    [DefaultValue(true)]
    public bool SearchOnEnter { get; set; } = true;

    /// <summary>文本变化触发搜索。</summary>
    [DefaultValue(false)]
    public bool SearchOnTextChanged { get; set; }

    /// <summary>防抖毫秒数。</summary>
    [DefaultValue(0)]
    public int DebounceMilliseconds { get; set; }

    /// <summary>触发搜索时发生。</summary>
    public event EventHandler<string>? Search;

    /// <summary>主动触发搜索。</summary>
    public void RaiseSearch()
    {
        Search?.Invoke(this, Text ?? string.Empty);
    }

    /// <inheritdoc />
    protected override void OnLocaleChanged()
    {
        base.OnLocaleChanged();
        _input.Placeholder = Placeholder;
    }

    /// <inheritdoc />
    protected override void Render(Graphics g, ElWinTheme theme, RectangleF bounds)
    {
        // 容器由内部 ElInput 自绘
    }

    /// <inheritdoc />
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _debounceTimer.Dispose();
        }

        base.Dispose(disposing);
    }
}
