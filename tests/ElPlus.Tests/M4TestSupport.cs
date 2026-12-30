using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;

namespace ElPlus.Tests;

/// <summary>M4 测试集合：串行执行，避免 ElClock 注入影响并行测试。</summary>
[CollectionDefinition("M4", DisableParallelization = true)]
public sealed class M4Collection
{
}

internal static class M4TestUtil
{
    public static void RaiseKey(UIElement target, Key key)
    {
        var source = PresentationSource.FromVisual(target) ?? PresentationSource.FromVisual(Application.Current!.MainWindow!);
        target.RaiseEvent(new KeyEventArgs(Keyboard.PrimaryDevice, source!, 0, key)
        {
            RoutedEvent = Keyboard.PreviewKeyDownEvent,
        });
        target.RaiseEvent(new KeyEventArgs(Keyboard.PrimaryDevice, source!, 0, key)
        {
            RoutedEvent = Keyboard.KeyDownEvent,
        });
    }

    public static void Click(ButtonBase button) => button.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));

    public static T? FindDescendant<T>(DependencyObject root) where T : DependencyObject
    {
        var count = VisualTreeHelper.GetChildrenCount(root);
        for (var i = 0; i < count; i++)
        {
            var child = VisualTreeHelper.GetChild(root, i);
            if (child is T match)
            {
                return match;
            }

            var nested = FindDescendant<T>(child);
            if (nested is not null)
            {
                return nested;
            }
        }

        return null;
    }

    public static List<T> FindDescendants<T>(DependencyObject root) where T : DependencyObject
    {
        var results = new List<T>();
        var count = VisualTreeHelper.GetChildrenCount(root);
        for (var i = 0; i < count; i++)
        {
            var child = VisualTreeHelper.GetChild(root, i);
            if (child is T match)
            {
                results.Add(match);
            }

            results.AddRange(FindDescendants<T>(child));
        }

        return results;
    }

    public static void WaitFor(Func<bool> condition, int timeoutMs = 4000)
    {
        var watch = Stopwatch.StartNew();
        while (!condition() && watch.ElapsedMilliseconds < timeoutMs)
        {
            Wpf.DoEvents();
            Thread.Sleep(5);
        }

        Assert.True(condition(), "条件未在超时时间内满足");
    }

    /// <summary>在指定时长内持续泵送 Dispatcher 队列（用于验证计时器已取消 / 不应触发）。</summary>
    public static void PumpFor(int durationMs)
    {
        var watch = Stopwatch.StartNew();
        while (watch.ElapsedMilliseconds < durationMs)
        {
            Wpf.DoEvents();
            Thread.Sleep(5);
        }
    }
}
