using System.Drawing;

namespace ElPlus.WinForms.Demo.Pages;

internal sealed class Phase7Page : PageBase
{
    private readonly DemoStatusBanner _resultLabel;

    public Phase7Page()
        : base(
            "补充交互与编辑器 · 第七阶段",
            "ElRichText / ElMarkdown / ElMention / ElTreeSelect / ElCarousel / ElSplitter / ElAnchor / ElButtonGroup / ElBacktop")
    {
        _resultLabel = CreateStatusBanner("交互结果将显示在这里。");
        Body.Controls.Add(_resultLabel);

        BuildEditorsCard();
        BuildCarouselAndSplitterCard();
        BuildNavigationCard();
    }

    private void BuildEditorsCard()
    {
        var content = CreateCard(
            "富文本与 Markdown",
            "ElRichText：自绘工具栏 + 原生 RichTextBox，支持标题 / 粗体 / 斜体 / 下划线 / 删除线 / 列表 / 对齐 / 撤销重做 / 清除格式与 RTF 往返。ElMarkdown：预览 / 编辑 / 分屏三模式与实时渲染。");

        var rich = new ElRichText
        {
            Width = 850,
            Height = 170,
            Margin = new Padding(0, 0, 0, 12),
        };
        rich.Text = "ElPlus WinForms 富文本编辑器：选中文字后点击工具栏按钮切换格式，支持 RTF 导入导出。";
        content.Controls.Add(rich);
        content.SetFlowBreak(rich, true);

        var markdown = new ElMarkdown
        {
            Width = 850,
            Height = 210,
            Mode = ElMarkdownMode.Split,
            Source = """
                # ElPlus Markdown

                支持 **粗体**、*斜体*、~~删除线~~、`行内代码` 与 [链接](https://element-plus.org)。

                - [x] 标题、段落与引用
                - [ ] 任务列表与代码块

                > 基于原生 RichTextBox 渲染。
                """,
        };
        content.Controls.Add(markdown);
        content.SetFlowBreak(markdown, true);
    }

    private void BuildCarouselAndSplitterCard()
    {
        var content = CreateCard(
            "轮播与分栏",
            "ElCarousel：条目切换、指示器点击与键盘左右键；ElSplitter：两栏之间拖拽分隔条实时调整比例。");

        var carousel = new ElCarousel
        {
            Width = 400,
            Height = 150,
            Margin = new Padding(0, 0, 20, 8),
        };
        carousel.Items.Add("ElPlus 组件库 · 第一页");
        carousel.Items.Add("Element Plus 风格 · 第二页");
        carousel.Items.Add("WinForms 原生自绘 · 第三页");
        carousel.IndexChanged += (_, _) => SetResult($"ElCarousel：第 {carousel.SelectedIndex + 1} / {carousel.Items.Count} 页");
        content.Controls.Add(carousel);

        var splitter = new ElSplitter
        {
            Width = 430,
            Height = 150,
            Margin = new Padding(0, 0, 0, 8),
        };
        var left = new Panel();
        var right = new Panel();
        var leftLabel = new Label { Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleCenter, Text = "第一栏" };
        var rightLabel = new Label { Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleCenter, Text = "第二栏" };
        left.Controls.Add(leftLabel);
        right.Controls.Add(rightLabel);
        OnTheme(theme =>
        {
            left.BackColor = theme.Color("FillLight");
            right.BackColor = theme.Color("PrimaryLight9");
            leftLabel.ForeColor = theme.Color("TextRegular");
            rightLabel.ForeColor = theme.Color("Primary");
        });
        splitter.First = left;
        splitter.Second = right;
        splitter.RatioChanged += (_, _) => SetResult($"ElSplitter：第一栏占比 {splitter.Ratio:P0}");
        content.Controls.Add(splitter);
    }

    private void BuildNavigationCard()
    {
        var content = CreateCard(
            "按钮组、锚点、提及、树形选择与回到顶部",
            "ElButtonGroup 紧密排列子按钮；ElAnchor 纵向锚点导航；ElMention 输入 @ 弹出候选；ElTreeSelect 展开树形下拉；ElBacktop 触发回到顶部。");

        var group = new ElButtonGroup
        {
            Width = 252,
            Height = 32,
            Spacing = 4,
            Margin = new Padding(0, 0, 20, 10),
        };
        for (var i = 1; i <= 3; i++)
        {
            var index = i;
            var button = new ElButton
            {
                Text = $"按钮 {index}",
                Width = 80,
                Height = 32,
                Type = index == 1 ? ElButtonType.Primary : ElButtonType.Default,
            };
            button.Click += (_, _) => SetResult($"ElButtonGroup：点击按钮 {index}");
            group.Controls.Add(button);
        }

        var anchor = new ElAnchor
        {
            Width = 170,
            Height = 108,
            Margin = new Padding(0, 0, 20, 10),
        };
        anchor.Items.Add(new ElAnchorItem("基础", "basic"));
        anchor.Items.Add(new ElAnchorItem("表单", "form"));
        anchor.Items.Add(new ElAnchorItem("数据", "data"));
        anchor.SelectedKey = "basic";
        anchor.ItemClick += (_, item) => SetResult($"ElAnchor：{item.Text}");
        content.Controls.Add(anchor);

        var mention = new ElMention
        {
            Width = 240,
            Height = 32,
            Placeholder = "输入 @ 提及成员",
            Margin = new Padding(0, 0, 20, 10),
        };
        mention.Options.Add(new ElOption("Alice", "alice"));
        mention.Options.Add(new ElOption("Bob", "bob"));
        mention.Options.Add(new ElOption("Charlie", "charlie"));
        mention.OptionSelected += (_, option) => SetResult($"ElMention：{option.Label}");
        content.Controls.Add(mention);

        var treeSelect = new ElTreeSelect
        {
            Width = 240,
            Height = 32,
            Placeholder = "选择团队",
            Margin = new Padding(0, 0, 20, 10),
        };
        var dev = new ElTreeNode("研发部") { Value = "dev" };
        dev.Children.Add(new ElTreeNode("前端组") { Value = "fe" });
        dev.Children.Add(new ElTreeNode("后端组") { Value = "be" });
        var design = new ElTreeNode("设计部") { Value = "design" };
        design.Children.Add(new ElTreeNode("交互组") { Value = "ux" });
        treeSelect.Nodes.Add(dev);
        treeSelect.Nodes.Add(design);
        treeSelect.SelectedNodeChanged += (_, _) => SetResult($"ElTreeSelect：{treeSelect.SelectedNode?.Text ?? "未选择"}");
        content.Controls.Add(treeSelect);

        var backtop = new ElBacktop
        {
            Target = this,
            Right = 24,
            Bottom = 24,
            VisibilityHeight = 120,
            Margin = new Padding(0, 0, 0, 10),
        };
        backtop.Click += (_, _) => SetResult("ElBacktop：回到顶部");
        content.Controls.Add(backtop);
        content.Controls.Add(group);
    }

    private void SetResult(string text) => _resultLabel.Text = text;
}
