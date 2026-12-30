using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace ElPlus.Demo.Pages;

public partial class ModernPage : UserControl
{
    public sealed class DemoRow
    {
        public string Name { get; init; } = string.Empty;

        public string City { get; init; } = string.Empty;

        public int Score { get; init; }
    }

    public sealed class DemoOption
    {
        public string Label { get; init; } = string.Empty;

        public string Value { get; init; } = string.Empty;
    }

    public ModernPage()
    {
        InitializeComponent();
        for (var i = 1; i <= 24; i++)
        {
            ScrollbarContent.Children.Add(new TextBlock
            {
                Text = $"可滚动内容第 {i} 行",
                Margin = new Thickness(0, 4, 0, 4),
            });
        }

        ScrollbarDemo.ScrollChanged += (_, _) =>
            ScrollStatus.Text = $"垂直偏移：{ScrollbarDemo.VerticalOffset:F0} / {ScrollbarDemo.ScrollableHeight:F0}";

        TableV2Demo.Data = new[]
        {
            new DemoRow { Name = "张三", City = "上海", Score = 92 },
            new DemoRow { Name = "李四", City = "北京", Score = 85 },
            new DemoRow { Name = "王五", City = "深圳", Score = 78 },
            new DemoRow { Name = "赵六", City = "杭州", Score = 88 },
        };

        var root = new ElTreeNode { Label = "前端" };
        root.Children.Add(new ElTreeNode { Label = "WPF" });
        root.Children.Add(new ElTreeNode { Label = "XAML" });
        var backend = new ElTreeNode { Label = "后端" };
        backend.Children.Add(new ElTreeNode { Label = "C#" });
        TreeV2Demo.Data = new[] { root, backend };

        SelectV2Demo.Data = new[]
        {
            new DemoOption { Label = "选项 A", Value = "a" },
            new DemoOption { Label = "选项 B", Value = "b" },
            new DemoOption { Label = "选项 C", Value = "c" },
        };

        var colors = new List<Brush>();
        if (TryFindResource("ElBrushDanger") is Brush danger)
        {
            colors.Add(danger);
        }

        if (TryFindResource("ElBrushWarning") is Brush warning)
        {
            colors.Add(warning);
        }

        if (TryFindResource("ElBrushSuccess") is Brush success)
        {
            colors.Add(success);
        }

        if (colors.Count > 0)
        {
            RateDemo.Colors = colors;
        }

        if (TryFindResource("ElBrushTextDisabled") is Brush voidBrush)
        {
            RateDemo.VoidColor = voidBrush;
        }

        RichTextDemo.Text = "ElPlus 富文本编辑器：选中文字后使用工具栏切换格式、字号与颜色，也可以插入链接与图片，支持 RTF / XAML 往返。";
        MarkdownDemo.Mode = ElMarkdownMode.Split;
        MarkdownDemo.Source = """
            # ElPlus Markdown

            支持 **粗体**、*斜体*、~~删除线~~、`行内代码` 与 [链接](https://element-plus.org)。

            - 标题与段落
            - 无序 / 有序 / 任务列表
            - 引用与代码块
            - 表格与分隔线

            | 能力 | 状态 |
            | --- | --- |
            | 编辑 / 预览 / 分屏 | **已支持** |
            """;
    }

    /// <summary>滚动到页面底部（供截图脚本捕获富文本与 Markdown 区块）。</summary>
    public void ScrollToEnd() => RootScroll.ScrollToEnd();

    private void OnFluentClick(object sender, RoutedEventArgs e)
    {
        ElThemeStore.Apply("Fluent");
        LocaleStatus.Text = "当前主题：Fluent（Segoe UI Variable）";
    }

    private void OnJapaneseClick(object sender, RoutedEventArgs e)
    {
        ElConfig.DefaultLocale = ElLocale.JaJP;
        LocaleStatus.Text = $"当前语言：{ElLocale.JaJP.Name}（{ElLocale.JaJP.InputTagPlaceholder}）";
    }
}
