using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Animation;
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

/// <summary>轮播切换触发方式，对应 Element Plus <c>el-carousel</c> 的 <c>trigger</c>。</summary>
public enum ElCarouselTrigger
{
    /// <summary>悬停指示器切换（默认）。</summary>
    Hover,

    /// <summary>点击指示器切换。</summary>
    Click,
}

/// <summary>轮播方向，对应 Element Plus <c>el-carousel</c> 的 <c>direction</c>。</summary>
public enum ElCarouselDirection
{
    /// <summary>水平（默认）。</summary>
    Horizontal,

    /// <summary>垂直。</summary>
    Vertical,
}

/// <summary>轮播类型，对应 Element Plus <c>el-carousel</c> 的 <c>type</c>。</summary>
public enum ElCarouselType
{
    /// <summary>普通轮播（默认）。</summary>
    Default,

    /// <summary>卡片式轮播（当前项居中置顶，相邻卡片缩放并层叠在两侧）。</summary>
    Card,
}

/// <summary>
/// Element Plus 风格轮播图。用法：
/// <c>&lt;el:ElCarousel Height="260"&gt;&lt;el:ElCarouselItem&gt;内容&lt;/el:ElCarouselItem&gt;…&lt;/el:ElCarousel&gt;</c>。
/// <para>
/// 对应 Element Plus <c>el-carousel</c>：自动播放（<see cref="Autoplay"/> + <see cref="Interval"/>）、循环（<see cref="Loop"/>）、
/// 指示器（<see cref="IndicatorPosition"/>）与箭头（<see cref="Arrow"/>）、受控当前项（<see cref="ActiveIndex"/>）、
/// 指示器触发方式（<see cref="Trigger"/>）、方向（<see cref="Direction"/>）、卡片化（<see cref="Type"/> / <see cref="CardScale"/>）、
/// 悬停暂停（<see cref="PauseOnHover"/>）、初始索引（<see cref="InitialIndex"/>）与指示器 / 箭头自定义模板。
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
    private bool _isHovered;
    private bool _initialized;
    private object? _defaultPrevContent;
    private object? _defaultNextContent;
    private DataTemplate? _defaultIndicatorTemplate;
    private bool _hoverWired;
    private readonly List<ContentPresenter> _cardPresenters = new();
    private readonly List<(TranslateTransform Translate, int Direction)> _cardTranslates = new();
    private int _reportedIndex;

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
        Loaded += (_, _) =>
        {
            if (!_initialized)
            {
                _initialized = true;
                if (InitialIndex > 0 && ActiveIndex == 0)
                {
                    GoTo(InitialIndex);
                }
            }

            UpdateTimer();
        };
        Unloaded += (_, _) => _timer.Stop();
        MouseEnter += (_, _) =>
        {
            _isHovered = true;
            UpdateTimer();
        };
        MouseLeave += (_, _) =>
        {
            _isHovered = false;
            UpdateTimer();
        };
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

    /// <summary>指示器切换触发方式，默认 <see cref="ElCarouselTrigger.Hover"/>。</summary>
    public static readonly DependencyProperty TriggerProperty = DependencyProperty.Register(
        nameof(Trigger), typeof(ElCarouselTrigger), typeof(ElCarousel),
        new FrameworkPropertyMetadata(ElCarouselTrigger.Hover));

    /// <summary>轮播方向，默认 <see cref="ElCarouselDirection.Horizontal"/>。</summary>
    public static readonly DependencyProperty DirectionProperty = DependencyProperty.Register(
        nameof(Direction), typeof(ElCarouselDirection), typeof(ElCarousel),
        new FrameworkPropertyMetadata(ElCarouselDirection.Horizontal));

    /// <summary>轮播类型，默认 <see cref="ElCarouselType.Default"/>。</summary>
    public static readonly DependencyProperty TypeProperty = DependencyProperty.Register(
        nameof(Type), typeof(ElCarouselType), typeof(ElCarousel),
        new FrameworkPropertyMetadata(ElCarouselType.Default, OnVisualOptionChanged));

    /// <summary>卡片模式下非激活项的缩放比例，默认 0.83。</summary>
    public static readonly DependencyProperty CardScaleProperty = DependencyProperty.Register(
        nameof(CardScale), typeof(double), typeof(ElCarousel),
        new FrameworkPropertyMetadata(0.83d, OnVisualOptionChanged));

    /// <summary>鼠标悬停时是否暂停自动播放，默认 true。</summary>
    public static readonly DependencyProperty PauseOnHoverProperty = DependencyProperty.Register(
        nameof(PauseOnHover), typeof(bool), typeof(ElCarousel),
        new FrameworkPropertyMetadata(true, OnTimerOptionChanged));

    /// <summary>初始激活项索引（首次加载时生效），默认 0。</summary>
    public static readonly DependencyProperty InitialIndexProperty = DependencyProperty.Register(
        nameof(InitialIndex), typeof(int), typeof(ElCarousel), new FrameworkPropertyMetadata(0));

    /// <summary>指示器自定义模板，默认 null。</summary>
    public static readonly DependencyProperty IndicatorTemplateProperty = DependencyProperty.Register(
        nameof(IndicatorTemplate), typeof(DataTemplate), typeof(ElCarousel),
        new FrameworkPropertyMetadata(null, OnArrowTemplateChanged));

    /// <summary>上一张按钮内容模板，默认 null（内置左箭头）。</summary>
    public static readonly DependencyProperty PrevTemplateProperty = DependencyProperty.Register(
        nameof(PrevTemplate), typeof(DataTemplate), typeof(ElCarousel),
        new FrameworkPropertyMetadata(null, OnArrowTemplateChanged));

    /// <summary>下一张按钮内容模板，默认 null（内置右箭头）。</summary>
    public static readonly DependencyProperty NextTemplateProperty = DependencyProperty.Register(
        nameof(NextTemplate), typeof(DataTemplate), typeof(ElCarousel),
        new FrameworkPropertyMetadata(null, OnArrowTemplateChanged));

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

    /// <summary>指示器切换触发方式，默认 <see cref="ElCarouselTrigger.Hover"/>。</summary>
    public ElCarouselTrigger Trigger
    {
        get => (ElCarouselTrigger)GetValue(TriggerProperty);
        set => SetValue(TriggerProperty, value);
    }

    /// <summary>轮播方向，默认 <see cref="ElCarouselDirection.Horizontal"/>。</summary>
    public ElCarouselDirection Direction
    {
        get => (ElCarouselDirection)GetValue(DirectionProperty);
        set => SetValue(DirectionProperty, value);
    }

    /// <summary>轮播类型，默认 <see cref="ElCarouselType.Default"/>。</summary>
    public ElCarouselType Type
    {
        get => (ElCarouselType)GetValue(TypeProperty);
        set => SetValue(TypeProperty, value);
    }

    /// <summary>卡片模式下非激活项的缩放比例，默认 0.83。</summary>
    public double CardScale
    {
        get => (double)GetValue(CardScaleProperty);
        set => SetValue(CardScaleProperty, value);
    }

    /// <summary>鼠标悬停时是否暂停自动播放，默认 true。</summary>
    public bool PauseOnHover
    {
        get => (bool)GetValue(PauseOnHoverProperty);
        set => SetValue(PauseOnHoverProperty, value);
    }

    /// <summary>初始激活项索引，默认 0。</summary>
    public int InitialIndex
    {
        get => (int)GetValue(InitialIndexProperty);
        set => SetValue(InitialIndexProperty, value);
    }

    /// <summary>指示器自定义模板，默认 null。</summary>
    public DataTemplate? IndicatorTemplate
    {
        get => (DataTemplate?)GetValue(IndicatorTemplateProperty);
        set => SetValue(IndicatorTemplateProperty, value);
    }

    /// <summary>上一张按钮内容模板，默认 null。</summary>
    public DataTemplate? PrevTemplate
    {
        get => (DataTemplate?)GetValue(PrevTemplateProperty);
        set => SetValue(PrevTemplateProperty, value);
    }

    /// <summary>下一张按钮内容模板，默认 null。</summary>
    public DataTemplate? NextTemplate
    {
        get => (DataTemplate?)GetValue(NextTemplateProperty);
        set => SetValue(NextTemplateProperty, value);
    }

    /// <summary>当前激活项发生变化时触发，参数为新的激活项索引（从 0 开始）。</summary>
    public event EventHandler<int>? Change;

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

    /// <summary>切换到指定索引（<see cref="GoTo"/> 的 Element Plus 命名别名）。</summary>
    /// <param name="index">目标索引。</param>
    public void SetActiveItem(int index) => GoTo(index);

    /// <summary>切换到指定名称的条目；找不到名称时不切换。</summary>
    /// <param name="name">条目 <see cref="ElCarouselItem.Name"/>。</param>
    public void SetActiveItem(string name)
    {
        for (var i = 0; i < Items.Count; i++)
        {
            if (Items[i] is ElCarouselItem item && string.Equals(item.Name, name, StringComparison.Ordinal))
            {
                GoTo(i);
                return;
            }
        }
    }

    /// <summary>切换到指定条目实例。</summary>
    /// <param name="item">目标条目。</param>
    public void SetActiveItem(ElCarouselItem item)
    {
        ArgumentNullException.ThrowIfNull(item);
        var index = Items.IndexOf(item);
        if (index >= 0)
        {
            GoTo(index);
        }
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
            _indicators.PreviewMouseMove -= OnIndicatorsMouseMove;
        }

        if (_content is not null)
        {
            _content.SizeChanged -= OnContentSizeChanged;
        }

        base.OnApplyTemplate();

        _content = GetTemplateChild(PartContent) as ContentPresenter;
        if (_content is not null)
        {
            _content.SizeChanged += OnContentSizeChanged;
        }

        _indicators = GetTemplateChild(PartIndicators) as ItemsControl;
        _prevButton = GetTemplateChild(PartPrev) as Button;
        _nextButton = GetTemplateChild(PartNext) as Button;

        if (_indicators is not null)
        {
            _indicators.ItemsSource = Items;
            _indicators.PreviewMouseLeftButtonDown += OnIndicatorMouseDown;
            _indicators.PreviewMouseMove += OnIndicatorsMouseMove;
        }

        if (_prevButton is not null)
        {
            _defaultPrevContent ??= _prevButton.Content;
            _prevButton.Click += OnPrevClick;
        }

        if (_nextButton is not null)
        {
            _defaultNextContent ??= _nextButton.Content;
            _nextButton.Click += OnNextClick;
        }

        _defaultIndicatorTemplate ??= _indicators?.ItemTemplate;
        if (!_hoverWired)
        {
            _hoverWired = true;
            MouseEnter += (_, _) => UpdateArrows();
            MouseLeave += (_, _) => UpdateArrows();
        }

        ApplyIndicatorTemplate();
        ApplyArrowTemplates();
        ApplyActiveState();
        UpdateTimer();
    }

    private void ApplyIndicatorTemplate()
    {
        if (_indicators is not null)
        {
            _indicators.ItemTemplate = IndicatorTemplate ?? _defaultIndicatorTemplate;
        }
    }

    private void ApplyArrowTemplates()
    {
        if (_prevButton is not null)
        {
            _prevButton.Content = PrevTemplate is not null ? PrevTemplate.LoadContent() : _defaultPrevContent;
        }

        if (_nextButton is not null)
        {
            _nextButton.Content = NextTemplate is not null ? NextTemplate.LoadContent() : _defaultNextContent;
        }
    }

    private void OnTimerTick(object? sender, EventArgs e) => Next();

    private void UpdateTimer()
    {
        _timer.Stop();
        if (!Autoplay || Items.Count <= 1 || !IsLoaded || (PauseOnHover && _isHovered))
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
            if (Type == ElCarouselType.Card && Items.Count > 1)
            {
                _content.Content = BuildCardView(index);
            }
            else
            {
                ClearCardPresenters();
                _content.Content = Items[index].Content;
            }

            AnimateContentIn();
        }

        UpdateArrows();
        if (index != _reportedIndex)
        {
            _reportedIndex = index;
            Change?.Invoke(this, index);
        }
    }

    private void AnimateContentIn()
    {
        if (_content is null)
        {
            return;
        }

        var duration = TryFindResource("ElCarouselTransitionDuration") is double value ? value : 300d;
        _content.BeginAnimation(OpacityProperty, null);
        _content.Opacity = 1d;
        if (duration <= 0d)
        {
            return;
        }

        _content.BeginAnimation(
            OpacityProperty,
            new DoubleAnimation(0d, 1d, TimeSpan.FromMilliseconds(duration))
            {
                FillBehavior = FillBehavior.Stop,
            });
    }

    private FrameworkElement BuildCardView(int activeIndex)
    {
        ClearCardPresenters();
        if (_content is not null && _content.Content is FrameworkElement oldContent)
        {
            _content.Content = null;
            if (oldContent is Panel oldPanel)
            {
                oldPanel.Children.Clear();
            }
        }

        var grid = new Grid();
        var scale = double.IsNaN(CardScale) || CardScale <= 0d ? 0.83d : CardScale;
        var count = Items.Count;
        var neighbors = new List<(int Index, int Direction)>();
        var prev = activeIndex - 1;
        if (prev < 0)
        {
            prev = Loop ? count - 1 : -1;
        }

        var next = activeIndex + 1;
        if (next >= count)
        {
            next = Loop ? 0 : -1;
        }

        if (prev >= 0 && prev != activeIndex)
        {
            neighbors.Add((prev, -1));
        }

        if (next >= 0 && next != activeIndex && next != prev)
        {
            neighbors.Add((next, 1));
        }

        // 先加入相邻卡片（低层级、缩放并左右平移半宽层叠），再加入当前卡片置顶
        foreach (var (index, direction) in neighbors)
        {
            var translate = new TranslateTransform();
            var transform = new TransformGroup();
            transform.Children.Add(new ScaleTransform(scale, scale));
            transform.Children.Add(translate);
            var presenter = new ContentPresenter
            {
                Content = Items[index].Content,
                HorizontalAlignment = HorizontalAlignment.Stretch,
                VerticalAlignment = VerticalAlignment.Stretch,
                RenderTransformOrigin = new Point(0.5d, 0.5d),
                RenderTransform = transform,
                Opacity = 0.7d,
            };
            Panel.SetZIndex(presenter, 1);
            _cardPresenters.Add(presenter);
            _cardTranslates.Add((translate, direction));
            grid.Children.Add(presenter);
        }

        var activePresenter = new ContentPresenter
        {
            Content = Items[activeIndex].Content,
            HorizontalAlignment = HorizontalAlignment.Stretch,
            VerticalAlignment = VerticalAlignment.Stretch,
            RenderTransformOrigin = new Point(0.5d, 0.5d),
            RenderTransform = new ScaleTransform(1d, 1d),
            Opacity = 1d,
        };
        Panel.SetZIndex(activePresenter, 2);
        _cardPresenters.Add(activePresenter);
        grid.Children.Add(activePresenter);

        UpdateCardOffsets();
        return grid;
    }

    private void UpdateCardOffsets()
    {
        var width = _content?.ActualWidth ?? 0d;
        if (double.IsNaN(width) || width <= 0d)
        {
            return;
        }

        foreach (var (translate, direction) in _cardTranslates)
        {
            translate.X = direction * width * 0.5d;
        }
    }

    private void OnContentSizeChanged(object sender, SizeChangedEventArgs e) => UpdateCardOffsets();

    private void ClearCardPresenters()
    {
        foreach (var presenter in _cardPresenters)
        {
            presenter.Content = null;
        }

        _cardPresenters.Clear();
        _cardTranslates.Clear();
    }

    private void UpdateArrows()
    {
        var show = Arrow switch
        {
            ElCarouselArrow.Never => false,
            ElCarouselArrow.Hover => IsMouseOver,
            _ => true,
        };
        var visible = show && Items.Count > 1 ? Visibility.Visible : Visibility.Collapsed;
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
        if (Trigger != ElCarouselTrigger.Click)
        {
            return;
        }

        SelectIndicatorAt(e.OriginalSource as DependencyObject, e);
    }

    private void OnIndicatorsMouseMove(object sender, MouseEventArgs e)
    {
        if (Trigger != ElCarouselTrigger.Hover)
        {
            return;
        }

        SelectIndicatorAt(e.OriginalSource as DependencyObject, e);
    }

    private void SelectIndicatorAt(DependencyObject? source, MouseEventArgs e)
    {
        var node = source;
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

    private static void OnVisualOptionChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
        ((ElCarousel)d).ApplyActiveState();

    private static void OnArrowTemplateChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var carousel = (ElCarousel)d;
        carousel.ApplyIndicatorTemplate();
        carousel.ApplyArrowTemplates();
    }
}
