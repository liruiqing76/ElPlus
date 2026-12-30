using System.Collections;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;

namespace ElPlus;

/// <summary>
/// 简易向导容器：步骤标题 + 内容 + 上一步/下一步。
/// Items 每项可为 string（标题）或 FrameworkElement（内容，标题取 Tag/Name）。
/// </summary>
[TemplatePart(Name = PartPrev, Type = typeof(Button))]
[TemplatePart(Name = PartNext, Type = typeof(Button))]
[TemplatePart(Name = PartHeader, Type = typeof(TextBlock))]
public class ElWizard : Selector
{
    /// <summary>上一步按钮部件。</summary>
    public const string PartPrev = "PART_Prev";
    /// <summary>下一步按钮部件。</summary>
    public const string PartNext = "PART_Next";
    /// <summary>头部步骤标题部件。</summary>
    public const string PartHeader = "PART_Header";
    private Button? _prev;
    private Button? _next;
    private TextBlock? _header;

    static ElWizard()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(ElWizard), new FrameworkPropertyMetadata(typeof(ElWizard)));
    }

    /// <summary>是否可点击上一步。</summary>
    public static readonly DependencyProperty CanGoPreviousProperty = DependencyProperty.Register(
        nameof(CanGoPrevious), typeof(bool), typeof(ElWizard), new FrameworkPropertyMetadata(false));
    /// <summary>是否可点击下一步/完成（默认 true；由调用方控制，不在切换步骤时被覆盖）。</summary>
    public static readonly DependencyProperty CanGoNextProperty = DependencyProperty.Register(
        nameof(CanGoNext), typeof(bool), typeof(ElWizard), new FrameworkPropertyMetadata(true));
    /// <summary>上一步按钮文本；默认取 <see cref="ElLocale"/> 文案（中文为“上一步”）。</summary>
    public static readonly DependencyProperty PrevTextProperty = DependencyProperty.Register(
        nameof(PrevText), typeof(string), typeof(ElWizard), new FrameworkPropertyMetadata(string.Empty));
    /// <summary>下一步按钮文本；默认取 <see cref="ElLocale"/> 文案（中文为“下一步”）。</summary>
    public static readonly DependencyProperty NextTextProperty = DependencyProperty.Register(
        nameof(NextText), typeof(string), typeof(ElWizard), new FrameworkPropertyMetadata("下一步"));
    /// <summary>完成按钮文本；默认取 <see cref="ElLocale"/> 文案（中文为“完成”）。</summary>
    public static readonly DependencyProperty FinishTextProperty = DependencyProperty.Register(
        nameof(FinishText), typeof(string), typeof(ElWizard), new FrameworkPropertyMetadata("完成"));

    /// <summary>是否可上一步。</summary>
    public bool CanGoPrevious { get => (bool)GetValue(CanGoPreviousProperty); private set => SetValue(CanGoPreviousProperty, value); }
    /// <summary>是否可下一步/完成（默认 true）。</summary>
    public bool CanGoNext { get => (bool)GetValue(CanGoNextProperty); set => SetValue(CanGoNextProperty, value); }
    /// <summary>上一步按钮文本，默认取 <see cref="ElLocale"/> 文案（中文为“上一步”）。</summary>
    public string PrevText
    {
        get => ElLocale.ReadDefaultText(this, PrevTextProperty, "el.step.prev");
        set => SetValue(PrevTextProperty, value);
    }
    /// <summary>下一步按钮文本，默认取 <see cref="ElLocale"/> 文案（中文为“下一步”）。</summary>
    public string NextText
    {
        get => ElLocale.ReadDefaultText(this, NextTextProperty, "el.step.next");
        set => SetValue(NextTextProperty, value);
    }
    /// <summary>完成按钮文本，默认取 <see cref="ElLocale"/> 文案（中文为“完成”）。</summary>
    public string FinishText
    {
        get => ElLocale.ReadDefaultText(this, FinishTextProperty, "el.step.finish");
        set => SetValue(FinishTextProperty, value);
    }

    /// <summary>完成事件。</summary>
    public event RoutedEventHandler? Finished;

    /// <inheritdoc />
    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        if (_prev != null)
        {
            _prev.Click -= OnPrev;
        }

        if (_next != null)
        {
            _next.Click -= OnNext;
        }

        _prev = GetTemplateChild(PartPrev) as Button;
        _next = GetTemplateChild(PartNext) as Button;
        _header = GetTemplateChild(PartHeader) as TextBlock;
        if (_prev != null)
        {
            _prev.Click += OnPrev;
        }

        if (_next != null)
        {
            _next.Click += OnNext;
        }

        ElLocale.ApplyDefaultText(this, PrevTextProperty, "el.step.prev");
        ElLocale.ApplyDefaultText(this, NextTextProperty, "el.step.next");
        ElLocale.ApplyDefaultText(this, FinishTextProperty, "el.step.finish");
        UpdateState();
    }

    /// <inheritdoc />
    protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e)
    {
        base.OnPropertyChanged(e);
        if (e.Property == PrevTextProperty || e.Property == NextTextProperty || e.Property == FinishTextProperty)
        {
            UpdateState();
        }
    }

    /// <inheritdoc />
    protected override void OnSelectionChanged(SelectionChangedEventArgs e)
    {
        base.OnSelectionChanged(e);
        UpdateState();
    }

    /// <inheritdoc />
    protected override void OnItemsChanged(System.Collections.Specialized.NotifyCollectionChangedEventArgs e)
    {
        base.OnItemsChanged(e);
        if (SelectedIndex < 0 && Items.Count > 0)
        {
            SelectedIndex = 0;
        }

        UpdateState();
    }

    private void UpdateState()
    {
        CanGoPrevious = SelectedIndex > 0;
        if (_prev != null)
        {
            _prev.Content = PrevText;
        }

        if (_next != null)
        {
            _next.Content = SelectedIndex >= Items.Count - 1 ? FinishText : NextText;
        }

        if (_header != null)
        {
            var total = Items.Count;
            var current = SelectedIndex >= 0 ? SelectedIndex + 1 : 0;
            _header.Text = ElLocale.For(this).Format("el.step.format", current, total);
        }
    }

    private void OnPrev(object sender, RoutedEventArgs e)
    {
        if (SelectedIndex > 0)
        {
            SelectedIndex--;
        }
    }

    private void OnNext(object sender, RoutedEventArgs e)
    {
        if (SelectedIndex < Items.Count - 1)
        {
            SelectedIndex++;
            return;
        }

        Finished?.Invoke(this, e);
    }
}
