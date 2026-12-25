using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using Xunit.Abstractions;

namespace ElPlus.Tests;

/// <summary>性能与基准测试：主题切换、大表格 / 大树的虚拟化与创建耗时。结果写入 docs/PERFORMANCE.md。</summary>
public class PerformanceTests
{
    private readonly ITestOutputHelper _output;

    public PerformanceTests(ITestOutputHelper output)
    {
        _output = output;
    }

    [Fact]
    public void ThemeSwitch_DoesNotRebuildTemplates_AndStaysUnder100ms()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            try
            {
                var button = new ElButton { Content = "切换" };
                var window = Wpf.ShowOffscreen(button, 200, 80);
                try
                {
                    Wpf.DoEvents();
                    var rootBefore = M4TestUtil.FindDescendants<Border>(button).First();
                    Assert.NotNull(rootBefore);

                    // 预热一次，避免首次 JIT / 资源装载计入
                    ElTheme.SetMode(ElThemeMode.Dark);
                    Wpf.DoEvents();
                    ElTheme.SetMode(ElThemeMode.Light);
                    Wpf.DoEvents();
                    Assert.Same(rootBefore, M4TestUtil.FindDescendants<Border>(button).First());

                    const int rounds = 20;
                    var watch = Stopwatch.StartNew();
                    for (var i = 0; i < rounds; i++)
                    {
                        ElTheme.SetMode(i % 2 == 0 ? ElThemeMode.Dark : ElThemeMode.Light);
                    }

                    watch.Stop();
                    var average = watch.Elapsed.TotalMilliseconds / rounds;
                    _output.WriteLine($"Theme switch avg: {average:F2} ms ({rounds} rounds)");
                    Assert.Same(rootBefore, M4TestUtil.FindDescendants<Border>(button).First());
                    Assert.True(average <= 100, $"主题切换平均耗时 {average:F2} ms，超过 100 ms 预算。");
                }
                finally
                {
                    window.Close();
                    Wpf.DoEvents();
                }
            }
            finally
            {
                ElTheme.Apply(ElThemes.Light);
            }
        });
    }

    [Fact]
    public void ThemeResolve_ColdPath_RecordsTiming()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            // 触发一次解析，记录主题解析（令牌展开 + 校验）耗时
            var watch = Stopwatch.StartNew();
            for (var i = 0; i < 50; i++)
            {
                ElThemeEngine.Resolve(ElThemes.Compact);
            }

            watch.Stop();
            _output.WriteLine($"Theme resolve avg: {watch.Elapsed.TotalMilliseconds / 50:F2} ms");
            Assert.True(watch.Elapsed.TotalMilliseconds / 50 < 50);
        });
    }

    [Fact]
    public void Table_10kRows10Columns_VirtualizesAndScrolls()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var rows = Enumerable.Range(0, 10000)
                .Select(i => new
                {
                    Id = i,
                    C1 = $"列1-{i}",
                    C2 = $"列2-{i}",
                    C3 = $"列3-{i}",
                    C4 = $"列4-{i}",
                    C5 = $"列5-{i}",
                    C6 = $"列6-{i}",
                    C7 = $"列7-{i}",
                    C8 = $"列8-{i}",
                    C9 = $"列9-{i}",
                })
                .ToList();

            var table = new ElTable { ItemsSource = rows };
            foreach (var path in new[] { "Id", "C1", "C2", "C3", "C4", "C5", "C6", "C7", "C8", "C9" })
            {
                table.Columns.Add(new ElTableColumn { Header = path, BindingPath = path, Width = 90 });
            }

            var watch = Stopwatch.StartNew();
            var window = Wpf.ShowOffscreen(table, 900, 420);
            try
            {
                Wpf.DoEvents();
                watch.Stop();
                var realized = M4TestUtil.FindDescendants<ElTableRow>(table).Count;
                _output.WriteLine($"Table 10k x 10 create+layout: {watch.Elapsed.TotalMilliseconds:F1} ms, realized rows: {realized}");
                Assert.True(realized < 200, $"虚拟化失效：实例化了 {realized} 行。");
                Assert.True(watch.Elapsed.TotalMilliseconds < 5000);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void WindowStartup_WithCommonControls_RecordsTiming()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var panel = new StackPanel();
            for (var i = 0; i < 20; i++)
            {
                panel.Children.Add(new ElButton { Content = $"按钮 {i}" });
            }

            panel.Children.Add(new ElInput { Text = "启动" });
            panel.Children.Add(new ElMention { Width = 240 });
            panel.Children.Add(new ElSplitter { Height = 120, First = new Border(), Second = new Border() });

            var watch = Stopwatch.StartNew();
            var window = Wpf.ShowOffscreen(panel, 800, 600);
            try
            {
                Wpf.DoEvents();
                watch.Stop();
                _output.WriteLine($"Window startup (common controls): {watch.Elapsed.TotalMilliseconds:F1} ms");
                Assert.True(watch.Elapsed.TotalMilliseconds < 5000, $"启动耗时 {watch.Elapsed.TotalMilliseconds:F1} ms 超过 5000 ms 预算。");
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void Table_ScrollFrames_RecordsTiming()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var rows = Enumerable.Range(0, 2000)
                .Select(i => new { Id = i, Name = $"行 {i}", Value = i * 2 })
                .ToList();
            var table = new ElTable { ItemsSource = rows };
            foreach (var path in new[] { "Id", "Name", "Value" })
            {
                table.Columns.Add(new ElTableColumn { Header = path, BindingPath = path, Width = 120 });
            }

            var window = Wpf.ShowOffscreen(table, 600, 320);
            try
            {
                Wpf.DoEvents();
                var viewer = table.Template!.FindName("PART_ScrollViewer", table) as ScrollViewer;
                Assert.NotNull(viewer);
                const int frames = 30;
                var watch = Stopwatch.StartNew();
                for (var i = 0; i < frames; i++)
                {
                    viewer!.ScrollToVerticalOffset(i * 60);
                    Wpf.DoEvents();
                }

                watch.Stop();
                var average = watch.Elapsed.TotalMilliseconds / frames;
                _output.WriteLine($"Table scroll avg frame: {average:F2} ms ({frames} frames)");
                Assert.True(average < 100, $"滚动平均帧耗时 {average:F2} ms 超过 100 ms 预算。");
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void Memory_CreateAndReleaseControls_RecordsWorkingSet()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();
            var before = GC.GetTotalMemory(true);
            for (var i = 0; i < 1000; i++)
            {
                _ = new ElButton { Content = i };
                _ = new ElInput();
            }

            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();
            var after = GC.GetTotalMemory(true);
            var deltaMb = (after - before) / 1024d / 1024d;
            _output.WriteLine($"Managed memory delta (2000 controls): {deltaMb:F2} MB");
            Assert.True(deltaMb < 50, $"创建 2000 个控件后托管内存增量 {deltaMb:F2} MB 超过 50 MB 预算。");
        });
    }

    [Fact]
    public void Tree_5kNodes_Virtualizes()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var tree = new ElTree();
            var addWatch = Stopwatch.StartNew();
            tree.AddRange(Enumerable.Range(0, 5000).Select(i => new ElTreeNode { Label = $"节点 {i}", Value = i }));

            addWatch.Stop();
            var watch = Stopwatch.StartNew();
            var window = Wpf.ShowOffscreen(tree, 360, 420);
            try
            {
                Wpf.DoEvents();
                watch.Stop();
                var realized = M4TestUtil.FindDescendants<ContentPresenter>(tree)
                    .Count(p => p.Content is ElTreeNode);
                _output.WriteLine($"Tree 5k add: {addWatch.Elapsed.TotalMilliseconds:F1} ms, layout: {watch.Elapsed.TotalMilliseconds:F1} ms, realized items: {realized}");
                Assert.True(realized > 0 && realized < 500, $"虚拟化失效：实例化了 {realized} 个节点容器。");
                Assert.True(addWatch.Elapsed.TotalMilliseconds + watch.Elapsed.TotalMilliseconds < 8000);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }
}
