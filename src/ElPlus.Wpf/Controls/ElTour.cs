using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace ElPlus;

/// <summary>
/// 漫游式引导，对应 Element Plus 的 <c>el-tour</c>。
/// 用法：<c>&lt;el:ElTour x:Name="Tour" IsOpen="{Binding ...}"&gt;&lt;el:ElTourStep Title="..." Description="..." Target="btn" /&gt;&lt;/el:ElTour&gt;</c>。
/// <para>
/// 打开后经 <see cref="OverlayManager"/> 在目标元素旁显示引导卡片（卡片视觉定义在 <c>Themes/Controls/ElTour.xaml</c> 的
/// <c>ElTourCardTemplate</c>）；支持 <see cref="Next"/> / <see cref="Prev"/> / <see cref="Skip"/> 与对应命令，
/// 最后一步点击下一步会关闭并触发 <see cref="Finished"/>；用户按 Esc 或点击外部关闭时触发 <see cref="Closed"/>。
/// </para>
/// </summary>
public class ElTour : Control
{
    /// <summary>是否打开引导，默认 false；也可调用 <see cref="Open"/> / <see cref="Close"/>。</summary>
    public static readonly DependencyProperty IsOpenProperty = DependencyProperty.Register(
        nameof(IsOpen),
        typeof(bool),
        typeof(ElTour),
        new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnIsOpenChanged));

    /// <summary>当前步骤下标，默认 0。</summary>
    public static readonly DependencyProperty CurrentIndexProperty = DependencyProperty.Register(
        nameof(CurrentIndex),
        typeof(int),
        typeof(ElTour),
        new FrameworkPropertyMetadata(0, OnCurrentIndexChanged));

    private static readonly DependencyPropertyKey CurrentStepPropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(CurrentStep),
        typeof(ElTourStep),
        typeof(ElTour),
        new PropertyMetadata(null));

    /// <summary>当前步骤（只读，随 <see cref="CurrentIndex"/> 更新），默认 null。</summary>
    public static readonly DependencyProperty CurrentStepProperty = CurrentStepPropertyKey.DependencyProperty;

    private readonly ICommand _prevCommand;
    private readonly ICommand _nextCommand;
    private readonly ICommand _skipCommand;
    private OverlayHandle? _handle;
    private Window? _hostWindow;
    private bool _closing;

    static ElTour()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(ElTour), new FrameworkPropertyMetadata(typeof(ElTour)));
    }

    /// <summary>初始化引导控件。</summary>
    public ElTour()
    {
        _prevCommand = new RelayCommand(Prev);
        _nextCommand = new RelayCommand(Next);
        _skipCommand = new RelayCommand(Skip);
        Steps.CollectionChanged += OnStepsChanged;
    }

    /// <summary>引导步骤集合。</summary>
    public ObservableCollection<ElTourStep> Steps { get; } = new();

    /// <summary>是否打开引导，默认 false。</summary>
    public bool IsOpen
    {
        get => (bool)GetValue(IsOpenProperty);
        set => SetValue(IsOpenProperty, value);
    }

    /// <summary>当前步骤下标，默认 0；越界时按步骤数收敛。</summary>
    public int CurrentIndex
    {
        get => (int)GetValue(CurrentIndexProperty);
        set => SetValue(CurrentIndexProperty, value);
    }

    /// <summary>当前步骤（只读）。</summary>
    public ElTourStep? CurrentStep => (ElTourStep?)GetValue(CurrentStepProperty);

    /// <summary>上一步按钮文案（取当前语言包）。</summary>
    public string PrevText => ElLocale.For(this).TourPrevText;

    /// <summary>下一步 / 完成按钮文案（最后一步返回「完成」）。</summary>
    public string NextText => IsLastStep ? ElLocale.For(this).TourFinishText : ElLocale.For(this).TourNextText;

    /// <summary>跳过按钮文案（取当前语言包）。</summary>
    public string SkipText => ElLocale.For(this).TourSkipText;

    /// <summary>当前是否为最后一步。</summary>
    public bool IsLastStep => Steps.Count == 0 || CurrentIndex >= Steps.Count - 1;

    /// <summary>上一步命令。</summary>
    public ICommand PrevCommand => _prevCommand;

    /// <summary>下一步 / 完成命令。</summary>
    public ICommand NextCommand => _nextCommand;

    /// <summary>跳过命令（关闭引导）。</summary>
    public ICommand SkipCommand => _skipCommand;

    /// <summary>当前步骤变化后触发。</summary>
    public event EventHandler? Changed;

    /// <summary>最后一步点击完成、引导正常结束时触发。</summary>
    public event EventHandler? Finished;

    /// <summary>引导关闭后触发（包括 Esc / 点击外部 / 跳过 / 完成）。</summary>
    public event EventHandler? Closed;

    /// <summary>打开引导并显示当前步骤卡片；步骤为空时不打开。</summary>
    public void Open()
    {
        if (Steps.Count == 0)
        {
            return;
        }

        CurrentIndex = Math.Clamp(CurrentIndex, 0, Steps.Count - 1);
        UpdateCurrentStep();
        IsOpen = true;
    }

    /// <summary>关闭引导。</summary>
    public void Close() => IsOpen = false;

    /// <summary>进入下一步；已是最后一步时结束引导并触发 <see cref="Finished"/>。</summary>
    public void Next()
    {
        if (CurrentIndex < Steps.Count - 1)
        {
            CurrentIndex++;
            return;
        }

        Close();
        Finished?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>返回上一步；已是第一步时不做任何事。</summary>
    public void Prev()
    {
        if (CurrentIndex > 0)
        {
            CurrentIndex--;
        }
    }

    /// <summary>跳过并关闭引导（不触发 <see cref="Finished"/>）。</summary>
    public void Skip() => Close();

    /// <inheritdoc />
    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        UpdateCurrentStep();
    }

    private static void OnIsOpenChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is ElTour tour)
        {
            if ((bool)e.NewValue)
            {
                tour.ShowOverlay();
            }
            else
            {
                tour.CloseOverlay();
            }
        }
    }

    private static void OnCurrentIndexChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not ElTour tour)
        {
            return;
        }

        tour.UpdateCurrentStep();
        if (tour.IsOpen)
        {
            tour.ShowOverlay();
        }

        tour.Changed?.Invoke(tour, EventArgs.Empty);
    }

    private void OnStepsChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        UpdateCurrentStep();
        if (IsOpen)
        {
            if (Steps.Count == 0)
            {
                Close();
            }
            else
            {
                CurrentIndex = Math.Clamp(CurrentIndex, 0, Steps.Count - 1);
                ShowOverlay();
            }
        }
    }

    private void UpdateCurrentStep()
    {
        if (Steps.Count == 0)
        {
            SetValue(CurrentStepPropertyKey, null);
            return;
        }

        var index = Math.Clamp(CurrentIndex, 0, Steps.Count - 1);
        SetValue(CurrentStepPropertyKey, Steps[index]);
    }

    private void ShowOverlay()
    {
        if (_closing)
        {
            return;
        }

        // 首次打开后引导卡片会把本控件移入浮层内容树，后续切换步骤时 Window.GetWindow(this) 可能为 null，
        // 因此缓存宿主窗口，避免回退到其他（可能未加载 / 已关闭）窗口导致 OverlayManager 抛错。
        var window = Window.GetWindow(this) ?? _hostWindow;
        if (window is null || !window.IsLoaded)
        {
            window = Application.Current?.Windows.OfType<Window>().FirstOrDefault(w => w.IsLoaded && w.IsActive)
                ?? Application.Current?.Windows.OfType<Window>().FirstOrDefault(w => w.IsLoaded);
        }

        if (window is not null)
        {
            _hostWindow = window;
        }

        CloseOverlay();
        if (Steps.Count == 0)
        {
            return;
        }

        UpdateCurrentStep();
        var step = Steps[Math.Clamp(CurrentIndex, 0, Steps.Count - 1)];
        var target = FindNamedElement(window, step.Target)
            ?? window?.Content as FrameworkElement;
        if (target is null || TryFindResource("ElTourCardTemplate") is not DataTemplate dataTemplate)
        {
            return;
        }

        var card = new ContentControl
        {
            Content = this,
            ContentTemplate = dataTemplate,
            Focusable = false,
            IsTabStop = false,
        };
        var options = new OverlayOptions
        {
            Placement = step.Placement,
            Offset = 12,
            DismissOnClickOutside = true,
            DismissOnEscape = true,
        };
        _handle = OverlayManager.Show(target, card, options);
        _handle.Closed += OnHandleClosed;
    }

    private void CloseOverlay()
    {
        if (_handle is null)
        {
            return;
        }

        var handle = _handle;
        _handle = null;
        handle.Closed -= OnHandleClosed;
        handle.Close();
    }

    private void OnHandleClosed(object? sender, EventArgs e)
    {
        if (_handle is not null)
        {
            _handle.Closed -= OnHandleClosed;
            _handle = null;
        }

        if (!IsOpen)
        {
            return;
        }

        _closing = true;
        try
        {
            IsOpen = false;
        }
        finally
        {
            _closing = false;
        }

        Closed?.Invoke(this, EventArgs.Empty);
    }

    private static FrameworkElement? FindNamedElement(DependencyObject? root, string? name)
    {
        if (root is null || string.IsNullOrEmpty(name))
        {
            return null;
        }

        if (root is FrameworkElement { Name: var elementName } element && elementName == name)
        {
            return element;
        }

        if (root is Window window && window.FindName(name) is FrameworkElement named)
        {
            return named;
        }

        if (root is Visual or System.Windows.Media.Media3D.Visual3D)
        {
            var childCount = VisualTreeHelper.GetChildrenCount(root);
            for (var i = 0; i < childCount; i++)
            {
                if (FindNamedElement(VisualTreeHelper.GetChild(root, i), name) is { } found)
                {
                    return found;
                }
            }
        }

        foreach (var child in LogicalTreeHelper.GetChildren(root))
        {
            if (child is DependencyObject dependency && FindNamedElement(dependency, name) is { } found)
            {
                return found;
            }
        }

        return null;
    }

    private sealed class RelayCommand : ICommand
    {
        private readonly Action _execute;

        public RelayCommand(Action execute) => _execute = execute;

        public event EventHandler? CanExecuteChanged
        {
            add { }
            remove { }
        }

        public bool CanExecute(object? parameter) => true;

        public void Execute(object? parameter) => _execute();
    }
}
