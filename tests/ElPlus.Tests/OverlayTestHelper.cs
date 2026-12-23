using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;

namespace ElPlus.Tests;

/// <summary>M3 浮层 / 反馈组件测试共用的窗口宿主与交互模拟工具。</summary>
internal sealed class OverlayTestHost : IDisposable
{
    public OverlayTestHost(double width = 800, double height = 600, double targetLeft = 350, double targetTop = 280)
    {
        Root = new Canvas
        {
            Width = width,
            Height = height,
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Top,
        };

        Target = new Button { Width = 100, Height = 32, Content = "target" };
        Canvas.SetLeft(Target, targetLeft);
        Canvas.SetTop(Target, targetTop);
        Root.Children.Add(Target);

        Window = new Window
        {
            Width = width,
            Height = height,
            Content = Root,
            WindowStyle = WindowStyle.None,
            ResizeMode = ResizeMode.NoResize,
            ShowInTaskbar = false,
            ShowActivated = false,
            Left = -3000,
            Top = -3000,
            WindowStartupLocation = WindowStartupLocation.Manual,
        };
        Window.Show();
        Window.UpdateLayout();
        Wpf.DoEvents();
    }

    public Window Window { get; }

    public Canvas Root { get; }

    public Button Target { get; }

    public AdornerDecorator Decorator
    {
        get
        {
            DependencyObject? node = Root;
            while (node is not null && node is not AdornerDecorator)
            {
                node = VisualTreeHelper.GetParent(node);
            }

            return Assert.IsType<AdornerDecorator>(node);
        }
    }

    private OverlayAdorner? FindAdorner() =>
        AdornerLayer.GetAdornerLayer(Root)?.GetAdorners(Root)?.OfType<OverlayAdorner>().FirstOrDefault();

    public Panel PopupPanel => (Panel?)FindAdorner()?.PopupPanel ?? new Canvas();

    public Canvas MaskCanvas => FindAdorner()?.MaskCanvas ?? new Canvas();

    public IEnumerable<FrameworkElement> OverlayContents => PopupPanel.Children.OfType<FrameworkElement>();

    public Rect BoundsInRoot(FrameworkElement element) =>
        element.TransformToAncestor(Decorator).TransformBounds(new Rect(0, 0, element.ActualWidth, element.ActualHeight));

    public void Pump()
    {
        Window.UpdateLayout();
        Wpf.DoEvents();
    }

    public void RaiseEscape() => OverlayTestUtil.RaiseKey(Window, Key.Escape);

    public void RaiseTab() => OverlayTestUtil.RaiseKey(Window, Key.Tab);

    public void Dispose()
    {
        if (Window.IsLoaded)
        {
            OverlayManager.CloseAll(Window);
            Window.Close();
        }

        Wpf.DoEvents();
    }
}

internal static class OverlayTestUtil
{
    public static IEnumerable<T> Descendants<T>(DependencyObject root)
        where T : DependencyObject
    {
        var count = VisualTreeHelper.GetChildrenCount(root);
        for (var i = 0; i < count; i++)
        {
            var child = VisualTreeHelper.GetChild(root, i);
            if (child is T match)
            {
                yield return match;
            }

            foreach (var nested in Descendants<T>(child))
            {
                yield return nested;
            }
        }
    }

    public static T? FindByName<T>(DependencyObject root, string name)
        where T : FrameworkElement =>
        Descendants<T>(root).FirstOrDefault(element => element.Name == name);

    public static void Click(ButtonBase button) =>
        button.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent, button));

    public static void RaiseKey(UIElement target, Key key)
    {
        var source = PresentationSource.FromVisual(target)
                     ?? throw new InvalidOperationException("目标没有 PresentationSource。");
        target.RaiseEvent(new KeyEventArgs(Keyboard.PrimaryDevice, source, 0, key)
        {
            RoutedEvent = Keyboard.PreviewKeyDownEvent,
        });
    }

    public static void RaiseMouseDown(UIElement target) =>
        target.RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice, 0, MouseButton.Left)
        {
            RoutedEvent = UIElement.PreviewMouseDownEvent,
        });

    public static void PumpUntil(Func<bool> condition, int timeoutMs = 2000)
    {
        var deadline = Environment.TickCount64 + timeoutMs;
        while (!condition() && Environment.TickCount64 < deadline)
        {
            Wpf.DoEvents();
            Thread.Sleep(10);
        }
    }
}
