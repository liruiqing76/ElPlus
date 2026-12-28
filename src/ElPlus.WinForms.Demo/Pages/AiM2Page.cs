using System.Drawing;
using System.Windows.Forms;

namespace ElPlus.WinForms.Demo.Pages;

/// <summary>AI 场景展示页：ElChatStream / ElToolCallCard / ElDiffView / ElCitationList（M2）。</summary>
internal sealed class AiM2Page : PageBase
{
    private readonly ElChatStream _chat;
    private readonly ElToolCallCard _tool;
    private readonly ElDiffView _diff;
    private readonly ElCitationList _citation;
    private readonly Label _chatStatus;
    private readonly Label _toolStatus;
    private readonly Label _diffStatus;
    private readonly Label _citationStatus;
    private int _chatIndex;
    private int _citationIndex = 3;

    public AiM2Page()
        : base(
            "AI 场景 · 对话 / 工具 / 差异 / 引用",
            "ElChatStream（流式光标 / 失败重试 / 自动跟随）、ElToolCallCard（入参结果折叠 / 状态耗时）、ElDiffView（逐块接受拒绝）、ElCitationList（编号 / 域名 / 摘要 / 点击事件）。")
    {
        _chatStatus = CreateStatusLabel("自动跟随已开启");
        _chat = new ElChatStream
        {
            Size = new Size(378, 214),
            AutoFollow = true,
            Margin = new Padding(0, 0, 0, 8),
        };
        _chat.RetryRequested += (_, e) =>
        {
            e.Message.IsError = false;
            e.Message.ErrorText = null;
            e.Message.Text = "已重新连接模型，正在生成回答…";
            e.Message.IsStreaming = true;
            _chatStatus.Text = $"RetryRequested：{e.Message.Author}";
        };
        SeedChat();

        _citationStatus = CreateStatusLabel("点击条目查看 ItemClicked");
        _citation = new ElCitationList
        {
            Width = 378,
            Margin = new Padding(0, 0, 0, 8),
        };
        _citation.ItemClicked += (_, e) =>
        {
            _citationStatus.Text = $"ItemClicked：#{e.Citation.Index} {e.Citation.Domain ?? e.Citation.Title}";
        };
        SeedCitations();

        _toolStatus = CreateStatusLabel("点击头部切换展开");
        _tool = new ElToolCallCard
        {
            Width = 378,
            Margin = new Padding(0, 0, 0, 8),
        };
        SeedToolCalls();

        _diffStatus = CreateStatusLabel("待审核");
        _diff = new ElDiffView
        {
            Width = 378,
            Margin = new Padding(0, 0, 0, 8),
        };
        _diff.DecisionChanged += (_, e) =>
        {
            var label = e.Decision == ElDiffDecision.Accepted ? "已接受" : "已拒绝";
            _diffStatus.Text = $"DecisionChanged：{e.Block.Title} → {label}";
        };
        SeedDiff();

        BuildLayout();
    }

    private void SeedChat()
    {
        _chat.Messages.Add(new ElChatStreamMessage("帮我把 M2 新增的组件令牌整理成一张对照表。", isUser: true, author: "你"));
        _chat.Messages.Add(new ElChatStreamMessage(
            "已整理：ElChatStream / ElToolCallCard / ElDiffView / ElCitationList 共 4 组令牌。",
            author: "ElPlus-AI"));
        _chat.Messages.Add(new ElChatStreamMessage(
            "调用模型网关超时，本次响应未返回。",
            author: "ElPlus-AI")
        {
            IsError = true,
            ErrorText = "错误 504 · 网关超时，可点击重试。",
        });
        _chat.ScrollToEnd();
    }

    private void SeedToolCalls()
    {
        _tool.Items.Add(new ElToolCall(
            "search_code",
            "{\"query\":\"ElToolCallCard\"}",
            ElToolCallStatus.Success,
            "0.6 秒",
            "检索组件令牌定义")
        {
            Result = "找到 8 条匹配",
            IsExpanded = true,
        });
        _tool.Items.Add(new ElToolCall(
            "run_build",
            "{\"command\":\"dotnet test\"}",
            ElToolCallStatus.Running,
            "2.1 秒",
            "执行全量构建与守卫测试"));
    }

    private void SeedDiff()
    {
        _diff.Blocks.Add(new ElDiffBlock("ElComponentTokens.cs", new[]
        {
            new ElDiffLine(ElDiffLineKind.Context, "// M2 AI 场景组件令牌"),
            new ElDiffLine(ElDiffLineKind.Removed, "ElDiffViewPadding = Ref(\"SpacingSm\"),"),
            new ElDiffLine(ElDiffLineKind.Added, "ElDiffViewPadding = new Thickness(0),"),
            new ElDiffLine(ElDiffLineKind.Added, "ElDiffViewBlockRadius = Ref(\"CornerRadiusBase\"),"),
        }));
    }

    private void SeedCitations()
    {
        _citation.Items.Add(new ElCitationItem(
            1,
            "Element Plus · Component Tokens",
            "element-plus.org",
            "组件令牌三级结构与命名约定。",
            "https://element-plus.org/"));
        _citation.Items.Add(new ElCitationItem(
            2,
            "W3C · ARIA Authoring Practices",
            "w3.org",
            "可访问性角色与键盘交互建议。"));
        _citation.Items.Add(new ElCitationItem(
            3,
            "ElPlus 文档 · AI 场景组件路线图",
            "docs",
            "M2：ChatStream / ToolCallCard / DiffView / CitationList。"));
    }

    private void BuildLayout()
    {
        var row = new FlowLayoutPanel
        {
            Width = 852,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            BackColor = Color.Transparent,
            Margin = new Padding(0, 0, 0, 12),
        };
        var left = new FlowLayoutPanel
        {
            Width = 410,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            BackColor = Color.Transparent,
            Margin = new Padding(0, 0, 12, 0),
        };
        var right = new FlowLayoutPanel
        {
            Width = 410,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            BackColor = Color.Transparent,
            Margin = new Padding(0),
        };

        BuildChatCard(left);
        BuildCitationCard(left);
        BuildToolCard(right);
        BuildDiffCard(right);
        row.Controls.Add(left);
        row.Controls.Add(right);
        Body.Controls.Add(row);
        Body.SetFlowBreak(row, true);

        BuildUsageCard();
    }

    private void BuildChatCard(FlowLayoutPanel column)
    {
        var content = CreateNarrowCard(column, "ElChatStream · 流式消息列表", "气泡靠左 / 用户靠右；IsStreaming 光标、IsError 错误与重试。");
        content.Controls.Add(_chat);
        var actions = CreateToolbar();
        var addButton = new ElButton { Text = "追加消息", Width = 96, Margin = new Padding(0, 0, 6, 0) };
        addButton.Click += (_, _) =>
        {
            _chatIndex++;
            _chat.Messages.Add(new ElChatStreamMessage($"正在补充第 {_chatIndex} 段流式说明…", author: "ElPlus-AI")
            {
                IsStreaming = true,
            });
            _chatStatus.Text = $"Messages={_chat.Messages.Count} · Streaming=True";
        };
        var finishButton = new ElButton { Text = "完成生成", Width = 96, Margin = new Padding(0, 0, 6, 0) };
        finishButton.Click += (_, _) =>
        {
            foreach (var message in _chat.Messages)
            {
                message.IsStreaming = false;
            }

            _chatStatus.Text = "全部消息已完成流式输出";
        };
        actions.Controls.Add(addButton);
        actions.Controls.Add(finishButton);
        actions.Controls.Add(_chatStatus);
        content.Controls.Add(actions);
    }

    private void BuildCitationCard(FlowLayoutPanel column)
    {
        var content = CreateNarrowCard(column, "ElCitationList · 引用来源", "编号徽标、标题 / 域名、摘要与跳转指示；点击触发 ItemClicked。");
        content.Controls.Add(_citation);
        var actions = CreateToolbar();
        var addButton = new ElButton { Text = "添加引用", Width = 96, Margin = new Padding(0, 0, 6, 0) };
        addButton.Click += (_, _) =>
        {
            _citationIndex++;
            _citation.Items.Add(new ElCitationItem(
                _citationIndex,
                $"补充来源 #{_citationIndex}",
                "example.com",
                "动态追加的引用条目，验证高度自适应。"));
            _citationStatus.Text = $"Items={_citation.Items.Count}";
        };
        actions.Controls.Add(addButton);
        actions.Controls.Add(_citationStatus);
        content.Controls.Add(actions);
    }

    private void BuildToolCard(FlowLayoutPanel column)
    {
        var content = CreateNarrowCard(column, "ElToolCallCard · 工具调用卡片", "点击头部展开 / 折叠入参与结果；状态圆点与标签映射语义色。");
        content.Controls.Add(_tool);
        var actions = CreateToolbar();
        var doneButton = new ElButton { Text = "模拟完成", Width = 96, Margin = new Padding(0, 0, 6, 0) };
        doneButton.Click += (_, _) =>
        {
            if (_tool.Items.Count < 2)
            {
                return;
            }

            var call = _tool.Items[1];
            call.Status = ElToolCallStatus.Success;
            call.DurationText = "2.4 秒";
            call.Result = "Build succeeded · 0 warning";
            _toolStatus.Text = $"Status=Success · {call.Name}";
        };
        var failButton = new ElButton { Text = "模拟失败", Width = 96, Margin = new Padding(0, 0, 6, 0) };
        failButton.Click += (_, _) =>
        {
            if (_tool.Items.Count < 2)
            {
                return;
            }

            var call = _tool.Items[1];
            call.Status = ElToolCallStatus.Error;
            call.DurationText = "1.7 秒";
            call.Result = "Command failed with exit code 1";
            call.IsExpanded = true;
            _toolStatus.Text = $"Status=Error · {call.Name}";
        };
        actions.Controls.Add(doneButton);
        actions.Controls.Add(failButton);
        actions.Controls.Add(_toolStatus);
        content.Controls.Add(actions);
    }

    private void BuildDiffCard(FlowLayoutPanel column)
    {
        var content = CreateNarrowCard(column, "ElDiffView · 变更审核", "新增 / 删除行高亮；逐块接受或拒绝，决定状态实时刷新。");
        content.Controls.Add(_diff);
        var actions = CreateToolbar();
        var acceptButton = new ElButton { Text = "全部接受", Width = 96, Margin = new Padding(0, 0, 6, 0) };
        acceptButton.Click += (_, _) =>
        {
            foreach (var block in _diff.Blocks)
            {
                _diff.Accept(block);
            }

            _diffStatus.Text = "全部块已接受";
        };
        var rejectButton = new ElButton { Text = "全部拒绝", Width = 96, Margin = new Padding(0, 0, 6, 0) };
        rejectButton.Click += (_, _) =>
        {
            foreach (var block in _diff.Blocks)
            {
                _diff.Reject(block);
            }

            _diffStatus.Text = "全部块已拒绝";
        };
        var resetButton = new ElButton { Text = "重置", Width = 72, Margin = new Padding(0, 0, 6, 0) };
        resetButton.Click += (_, _) =>
        {
            foreach (var block in _diff.Blocks)
            {
                block.Decision = ElDiffDecision.Pending;
            }

            _diffStatus.Text = "已重置为待审核";
        };
        actions.Controls.Add(acceptButton);
        actions.Controls.Add(rejectButton);
        actions.Controls.Add(resetButton);
        content.Controls.Add(actions);
    }

    private void BuildUsageCard()
    {
        var card = new FlowLayoutPanel
        {
            Width = 836,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            Padding = new Padding(14, 12, 14, 14),
            Margin = new Padding(0),
            BackColor = ElWinThemeManager.Current.Color("BgBase"),
        };
        var heading = new Label
        {
            Text = "原生用法",
            AutoSize = true,
            Font = new Font("Microsoft YaHei UI", 11.5f, FontStyle.Bold),
            Margin = new Padding(0, 0, 0, 8),
        };
        card.Controls.Add(heading);
        OnTheme(theme =>
        {
            card.BackColor = theme.Color("BgBase");
            heading.ForeColor = theme.Color("TextPrimary");
            card.Invalidate();
        });
        card.Paint += (_, e) =>
        {
            var theme = ElWinThemeManager.ResolveFor(card);
            using var pen = new Pen(theme.Color("BorderLight"));
            e.Graphics.DrawRectangle(pen, 0, 0, card.Width - 1, card.Height - 1);
        };
        var code = new Label
        {
            AutoSize = true,
            Font = new Font("Consolas", 9f),
            Margin = new Padding(0),
            Text = "var chat = new ElChatStream { AutoFollow = true };\r\nchat.Messages.Add(new ElChatStreamMessage(\"文本…\", author: \"AI\") { IsStreaming = true });\r\nvar tool = new ElToolCallCard(); tool.Items.Add(new ElToolCall(\"search_code\", args, ElToolCallStatus.Success, \"0.6 秒\"));\r\nvar diff = new ElDiffView(); diff.Blocks.Add(block); diff.Accept(block);\r\nvar citations = new ElCitationList(); citations.Items.Add(new ElCitationItem(1, \"标题\", \"domain\", \"摘要\"));",
        };
        OnTheme(theme => code.ForeColor = theme.Color("TextRegular"));
        card.Controls.Add(code);
        Body.Controls.Add(card);
        Body.SetFlowBreak(card, true);
    }

    private FlowLayoutPanel CreateNarrowCard(FlowLayoutPanel column, string heading, string description)
    {
        var card = new FlowLayoutPanel
        {
            Width = 410,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            Padding = new Padding(14, 12, 14, 14),
            Margin = new Padding(0, 0, 0, 12),
            BackColor = ElWinThemeManager.Current.Color("BgBase"),
        };
        var headingLabel = new Label
        {
            Text = heading,
            AutoSize = true,
            Font = new Font("Microsoft YaHei UI", 11.5f, FontStyle.Bold),
            Margin = new Padding(0, 0, 0, 2),
        };
        var descLabel = new Label
        {
            Text = description,
            AutoSize = true,
            MaximumSize = new Size(370, 0),
            Font = new Font("Microsoft YaHei UI", 9f),
            Margin = new Padding(0, 0, 0, 8),
        };
        var content = new FlowLayoutPanel
        {
            Width = 378,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            BackColor = Color.Transparent,
            Margin = new Padding(0),
        };
        card.Controls.Add(headingLabel);
        card.Controls.Add(descLabel);
        card.Controls.Add(content);
        OnTheme(theme =>
        {
            card.BackColor = theme.Color("BgBase");
            headingLabel.ForeColor = theme.Color("TextPrimary");
            descLabel.ForeColor = theme.Color("TextSecondary");
            card.Invalidate();
        });
        card.Paint += (_, e) =>
        {
            var theme = ElWinThemeManager.ResolveFor(card);
            using var pen = new Pen(theme.Color("BorderLight"));
            e.Graphics.DrawRectangle(pen, 0, 0, card.Width - 1, card.Height - 1);
        };
        column.Controls.Add(card);
        return content;
    }

    private static FlowLayoutPanel CreateToolbar() => new()
    {
        AutoSize = true,
        AutoSizeMode = AutoSizeMode.GrowAndShrink,
        FlowDirection = FlowDirection.LeftToRight,
        WrapContents = false,
        BackColor = Color.Transparent,
        Margin = new Padding(0),
    };

    private Label CreateStatusLabel(string text)
    {
        var label = new Label
        {
            Text = text,
            AutoSize = true,
            MaximumSize = new Size(160, 0),
            Font = new Font("Microsoft YaHei UI", 9f),
            Margin = new Padding(4, 6, 0, 0),
        };
        OnTheme(theme => label.ForeColor = theme.Color("TextSecondary"));
        return label;
    }
}
