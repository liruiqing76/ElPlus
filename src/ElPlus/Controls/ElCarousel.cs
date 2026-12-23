using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Threading;

namespace ElPlus;

/// <summary>轮播指示器位置，对应 Element Plus <c>el-carousel</c> 的 <c>indicator-position</c>。</summary>
public enum ElCarouselIndicatorPosition
{
    /// <summary>不显示指示器。</summary>
    None,

    /// <summary>叠加在内容底部（默认）。</summary>
    Inside,

    /// <summary>显示在内容下方。</summary>
    Outside,
}

/// <summary>轮播切换箭头显示策略，对应 Element Plus <c>el-carousel</c> 的 <c>arrow</c>。</summary>
public enum ElCarouselArrow
{
    /// <summary>始终显示（默认）。</summary>
    Always,

    /// <summary>悬停时显示（当前实现与始终显示一致）。</summary>
    Hover,

    /// <summary>不显示。</summary>
    Never,
}

/// <summary>
/// Element Plus 风格轮播图。用法：
/// <c>&lt;el:ElCarousel Height="260"&gt;&lt;el:ElCarouselItem&gt;内容&lt;/el:ElCarouselItem&gt;…&lt;/el:ElCarousel&gt;</c>。
/// <para>
/// 对应 Element Plus <c>el-carousel</c>：自动播放（<see cref="Autoplay"/> + <see cref="Interval"/>）、循环（<see cref="Loop"/>）、
/// 指示器（<see cref="IndicatorPosition"/>）与箭头（<see cref="Arrow"/>）、受控当前项（<see cref="ActiveIndex"/>）。
/// </para>
/// </summary>
[ContentProperty(nameof(Items))]
[TemplatePart(Name = PartContent, Type = typeof(ContentPresenter))]
[TemplatePart(Name = PartIndicators, Type = typeof(ItemsControl))]
[TemplatePart(Name = PartPrev, Type = typeof(Button))]
[TemplatePart(Name = PartNext, Type = typeof(Button))]
public class ElCarousel : Control
{
    /// <summary>内容展示部件名。</summary>
    public const string PartContent = "PART_Content";

    /// <summary>指示器列表部件名。</summary>
    public const string PartIndicators = "PART_Indicators";

    /// <summary>上一张按钮部件名。</summary>
    public const string PartPrev = "PART_Prev";

    /// <summary>下一张按钮部件名。</summary>
    public const string PartNext = "PART_Next";

    private readonly DispatcherTimer _timer;
    private ContentPresenter? _content;
    private ItemsControl? _indicators;
    private Button? _prevButton;
    private Button? _nextButton;
    private bool _syncingIndex;

    static ElCarousel()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(ElCarousel), new FrameworkPropertyMetadata(typeof(ElCarousel)));
    }

    /// <summary>初始化轮播图并创建自动播放计时器。</summary>
    public ElCarousel()
    {
        Items = new ObservableCollection<ElCarouselItem>();
        Items.CollectionChanged += OnItemsChanged;
        _timer = new DispatcherTimer();
        _timer.Tick += OnTimerTick;
        Loaded += (_, _) => UpdateTimer();
        Unloaded += (_, _) => _timer.Stop();
    }

    /// <summary>轮播条目集合。</summary>
    public ObservableCollection<ElCarouselItem> Items { get; }

    /// <summary>当前激活项索引（双向绑定默认开启，从 0 开始），默认 0。</summary>
    public static readonly DependencyProperty ActiveIndexProperty = DependencyProperty.Register(
        nameof(ActiveIndex), typeof(int), typeof(ElCarousel),
        new FrameworkPropertyMetadata(0, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnActiveIndexChanged));

    /// <summary>自动播放间隔（毫秒），默认 3000。</summary>
    public static readonly DependencyProperty IntervalProperty = DependencyProperty.Register(
        nameof(Interval), typeof(int), typeof(ElCarousel),
        new FrameworkPropertyMetadata(3000, OnTimerOptionChanged));

    /// <summary>是否自动播放，默认 true。</summary>
    public static readonly DependencyProperty AutoplayProperty = DependencyProperty.Register(
        nameof(Autoplay), typeof(bool), typeof(ElCarousel),
        new FrameworkPropertyMetadata(true, OnTimerOptionChanged));

    /// <summary>是否循环播放，默认 true。</summary>
    public static readonly DependencyProperty LoopProperty = DependencyProperty.Register(
        nameof(Loop), typeof(bool), typeof(ElCarousel), new FrameworkPropertyMetadata(true));

    /// <summary>指示器位置，默认 <see cref="ElCarouselIndicatorPosition.Inside"/>。</summary>
    public static readonly DependencyProperty IndicatorPositionProperty = DependencyProperty.Register(
        nameof(IndicatorPosition), typeof(ElCarouselIndicatorPosition), typeof(ElCarousel),
        new FrameworkPropertyMetadata(ElCarouselIndicatorPosition.Inside));

    /// <summary>箭头显示策略，默认 <see cref="ElCarouselArrow.Always"/>。</summary>
    public static readonly DependencyProperty ArrowProperty = DependencyProperty.Register(
        nameof(Arrow), typeof(ElCarouselArrow), typeof(ElCarousel),
        new FrameworkPropertyMetadata(ElCarouselArrow.Always, OnArrowChanged));

    /// <summary>当前激活项索引（从 0 开始），默认 0。</summary>
    public int ActiveIndex
    {
        get => (int)GetValue(ActiveIndexProperty);
        set => SetValue(ActiveIndexProperty, value);
    }

    /// <summary>自动播放间隔（毫秒），默认 3000。</summary>
    public int Interval
    {
        get => (int)GetValue(IntervalProperty);
        set => SetValue(IntervalProperty, value);
    }

    /// <summary>是否自动播放，默认 true。</summary>
    public bool Autoplay
    {
        get => (bool)GetValue(AutoplayProperty);
        set => SetValue(AutoplayProperty, value);
    }

    /// <summary>是否循环播放，默认 true。</summary>
    public bool Loop
    {
        get => (bool)GetValue(LoopProperty);
        set => SetValue(LoopProperty, value);
    }

    /// <summary>指示器位置，默认 <see cref="ElCarouselIndicatorPosition.Inside"/>。</summary>
    public ElCarouselIndicatorPosition IndicatorPosition
    {
        get => (ElCarouselIndicatorPosition)GetValue(IndicatorPositionProperty);
        set => SetValue(IndicatorPositionProperty, value);
    }

    /// <summary>箭头显示策略，默认 <see cref="ElCarouselArrow.Always"/>。</summary>
    public ElCarouselArrow Arrow
    {
        get => (ElCarouselArrow)GetValue(ArrowProperty);
        set => SetValue(ArrowProperty, value);
    }

    /// <summary>切换到下一张（非循环模式到达末项时不切换）。</summary>
    public void Next()
    {
        if (Items.Count == 0)
        {
            return;
        }

        var next = ActiveIndex + 1;
        if (next >= Items.Count)
        {
            if (!Loop)
            {
                return;
            }

            next = 0;
        }

        ActiveIndex = next;
    }

    /// <summary>切换到上一张（非循环模式到达首项时不切换）。</summary>
    public void Prev()
    {
        if (Items.Count == 0)
        {
            return;
        }

        var prev = ActiveIndex - 1;
        if (prev < 0)
        {
            if (!Loop)
            {
                return;
            }

            prev = Items.Count - 1;
        }

        ActiveIndex = prev;
    }

    /// <summary>切换到指定索引（会被夹取到有效范围）。</summary>
    /// <param name="index">目标索引。</param>
    public void GoTo(int index)
    {
        if (Items.Count == 0)
        {
            return;
        }

        ActiveIndex = Math.Clamp(index, 0, Items.Count - 1);
    }

    /// <inheritdoc />
    public override void OnApplyTemplate()
    {
        if (_prevButton is not null)
        {
            _prevButton.Click -= OnPrevClick;
        }

        if (_nextButton is not null)
        {
            _nextButton.Click -= OnNextClick;
        }

        if (_indicators is not null)
        {
            _indicators.PreviewMouseLeftButtonDown -= OnIndicatorMouseDown;
        }

        base.OnApplyTemplate();

        _content = GetTemplateChild(PartContent) as ContentPresenter;
        _indicators = GetTemplateChild(PartIndicators) as ItemsControl;
        _prevButton = GetTemplateChild(PartPrev) as Button;
        _nextButton = GetTemplateChild(PartNext) as Button;

        if (_indicators is not null)
        {
            _indicators.ItemsSource = Items;
            _indicators.PreviewMouseLeftButtonDown += OnIndicatorMouseDown;
        }

        if (_prevButton is not null)
        {
            _prevButton.Click += OnPrevClick;
        }

        if (_nextButton is not null)
        {
            _nextButton.Click += OnNextClick;
        }

        ApplyActiveState();
        UpdateTimer();
    }

    private void OnTimerTick(object? sender, EventArgs e) => Next();

    private void UpdateTimer()
    {
        _timer.Stop();
        if (!Autoplay || Items.Count <= 1 || !IsLoaded)
        {
            return;
        }

        _timer.Interval = TimeSpan.FromMilliseconds(Math.Max(100, Interval));
        _timer.Start();
    }

    private void ApplyActiveState()
    {
        if (Items.Count == 0)
        {
            if (_content is not null)
            {
                _content.Content = null;
            }

            UpdateArrows();
            return;
        }

        var index = Math.Clamp(ActiveIndex, 0, Items.Count - 1);
        if (index != ActiveIndex)
        {
            _syncingIndex = true;
            try
            {
                SetCurrentValue(ActiveIndexProperty, index);
            }
            finally
            {
                _syncingIndex = false;
            }
        }

        for (var i = 0; i < Items.Count; i++)
        {
            Items[i].IsActive = i == index;
        }

        if (_content is not null)
        {
            _content.Content = Items[index].Content;
        }

        UpdateArrows();
    }

    private void UpdateArrows()
    {
        var visible = Arrow != ElCarouselArrow.Never && Items.Count > 1 ? Visibility.Visible : Visibility.Collapsed;
        if (_prevButton is not null)
        {
            _prevButton.Visibility = visible;
        }

        if (_nextButton is not null)
        {
            _nextButton.Visibility = visible;
        }
    }

    private void OnIndicatorMouseDown(object sender, MouseButtonEventArgs e)
    {
        var node = e.OriginalSource as DependencyObject;
        while (node is not null)
        {
            if (node is FrameworkElement { DataContext: ElCarouselItem item })
            {
                var index = Items.IndexOf(item);
                if (index >= 0)
                {
                    GoTo(index);
                    e.Handled = true;
                }

                return;
            }

            node = VisualTreeHelper.GetParent(node);
        }
    }

    private void OnPrevClick(object sender, RoutedEventArgs e) => Prev();

    private void OnNextClick(object sender, RoutedEventArgs e) => Next();

    private void OnItemsChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        ApplyActiveState();
        UpdateTimer();
    }

    private static void OnActiveIndexChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var carousel = (ElCarousel)d;
        if (!carousel._syncingIndex)
        {
            carousel.ApplyActiveState();
        }
    }

    private static void OnTimerOptionChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
        ((ElCarousel)d).UpdateTimer();

    private static void OnArrowChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
        ((ElCarousel)d).UpdateArrows();
}
