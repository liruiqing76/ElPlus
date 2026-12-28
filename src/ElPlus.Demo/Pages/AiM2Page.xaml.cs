using System.Windows;
using System.Windows.Controls;
using ElPlus;

namespace ElPlus.Demo.Pages;

public partial class AiM2Page : UserControl
{
    private int _citationIndex = 3;
    private int _chatIndex;

    public AiM2Page()
    {
        InitializeComponent();
        SeedChat();
        SeedToolCalls();
        SeedDiff();
        SeedCitations();
    }

    private void SeedChat()
    {
        ChatDemo.Messages.Add(new ElChatStreamMessage("帮我把 M2 新增的组件令牌整理成一张对照表。", isUser: true, author: "你"));
        ChatDemo.Messages.Add(new ElChatStreamMessage(
            "已整理：ElChatStream / ElToolCallCard / ElDiffView / ElCitationList 共 4 组令牌，双端保持一致。",
            author: "ElPlus-AI"));
        var failed = new ElChatStreamMessage(
            "调用模型网关超时，本次响应未返回。",
            author: "ElPlus-AI")
        {
            IsError = true,
            ErrorText = "错误 504 · 网关超时，可点击重试重新请求。",
        };
        ChatDemo.Messages.Add(failed);
    }

    private void SeedToolCalls()
    {
        ToolDemo.Items.Add(new ElToolCall(
            "search_code",
            "{\"query\": \"ElToolCallCard\", \"limit\": 5}",
            ElToolCallStatus.Success,
            "0.6 秒",
            "检索组件令牌定义")
        {
            Result = "找到 8 条匹配：ElComponentTokens.cs / ElToolCallCard.xaml",
            IsExpanded = true,
        });
        ToolDemo.Items.Add(new ElToolCall(
            "run_build",
            "{\"command\": \"dotnet test\"}",
            ElToolCallStatus.Running,
            "2.1 秒",
            "执行全量构建与守卫测试"));
    }

    private void SeedDiff()
    {
        var block = new ElDiffBlock("ElComponentTokens.cs", new[]
        {
            new ElDiffLine(ElDiffLineKind.Context, "// M2 AI 场景组件令牌"),
            new ElDiffLine(ElDiffLineKind.Removed, "ElDiffViewPadding = Ref(\"SpacingSm\"),"),
            new ElDiffLine(ElDiffLineKind.Added, "ElDiffViewPadding = new Thickness(0),"),
            new ElDiffLine(ElDiffLineKind.Added, "ElDiffViewBlockRadius = Ref(\"CornerRadiusBase\"),"),
        });
        DiffDemo.Blocks.Add(block);
        var accepted = new ElDiffBlock("ElCitationList.xaml", new[]
        {
            new ElDiffLine(ElDiffLineKind.Added, "ElCitationBadgeRadius = Ref(\"CornerRadiusCircle\"),"),
        });
        DiffDemo.Blocks.Add(accepted);
        DiffDemo.Accept(accepted);
        DiffEventText.Text = "块 2 已预置为已接受";
    }

    private void SeedCitations()
    {
        CitationDemo.Items.Add(new ElCitationItem(
            1,
            "Element Plus · Component Tokens",
            "element-plus.org",
            "组件令牌的三级结构与命名约定，ElPlus 对其做了双端统一。",
            "https://element-plus.org/"));
        CitationDemo.Items.Add(new ElCitationItem(
            2,
            "W3C · ARIA Authoring Practices",
            "w3.org",
            "可访问性角色与键盘交互建议：重试按钮、折叠头与列表项。"));
        CitationDemo.Items.Add(new ElCitationItem(
            3,
            "ElPlus 文档 · AI 场景组件路线图",
            "docs",
            "M2 交付 ChatStream / ToolCallCard / DiffView / CitationList 四个组件。"));
    }

    private void OnChatRetry(object sender, ElChatRetryEventArgs e)
    {
        e.Message.IsError = false;
        e.Message.ErrorText = null;
        e.Message.Text = "已重新连接模型，正在生成回答…";
        e.Message.IsStreaming = true;
        ChatEventText.Text = $"RetryRequested：{e.Message.Author}";
    }

    private void OnAddMessage(object sender, RoutedEventArgs e)
    {
        _chatIndex++;
        ChatDemo.Messages.Add(new ElChatStreamMessage(
            $"正在补充第 {_chatIndex} 段流式说明…",
            author: "ElPlus-AI")
        {
            IsStreaming = true,
        });
        ChatEventText.Text = $"Messages={ChatDemo.Messages.Count} · IsStreaming=True";
    }

    private void OnFinishStreaming(object sender, RoutedEventArgs e)
    {
        foreach (var message in ChatDemo.Messages)
        {
            message.IsStreaming = false;
        }

        ChatEventText.Text = "全部消息已完成流式输出";
    }

    private void OnCitationClicked(object sender, ElCitationEventArgs e)
    {
        CitationEventText.Text = $"ItemClicked：#{e.Citation.Index} {e.Citation.Domain ?? e.Citation.Title}";
    }

    private void OnAddCitation(object sender, RoutedEventArgs e)
    {
        _citationIndex++;
        CitationDemo.Items.Add(new ElCitationItem(
            _citationIndex,
            $"补充来源 #{_citationIndex}",
            "example.com",
            "动态追加的引用条目，用于验证列表与高度自适应。"));
        CitationEventText.Text = $"Items={CitationDemo.Items.Count}";
    }

    private void OnCompleteTool(object sender, RoutedEventArgs e)
    {
        if (ToolDemo.Items.Count < 2)
        {
            return;
        }

        var call = ToolDemo.Items[1];
        call.Status = ElToolCallStatus.Success;
        call.DurationText = "2.4 秒";
        call.Result = "Build succeeded · 0 warning · 0 error";
        ToolEventText.Text = $"Status=Success · {call.Name}";
    }

    private void OnFailTool(object sender, RoutedEventArgs e)
    {
        if (ToolDemo.Items.Count < 2)
        {
            return;
        }

        var call = ToolDemo.Items[1];
        call.Status = ElToolCallStatus.Error;
        call.DurationText = "1.7 秒";
        call.Result = "Command failed with exit code 1";
        call.IsExpanded = true;
        ToolEventText.Text = $"Status=Error · {call.Name}";
    }

    private void OnDiffDecision(object sender, ElDiffDecisionEventArgs e)
    {
        var label = e.Decision == ElDiffDecision.Accepted ? "已接受" : "已拒绝";
        DiffEventText.Text = $"DecisionChanged：{e.Block.Title} → {label}";
    }

    private void OnAcceptAll(object sender, RoutedEventArgs e)
    {
        foreach (var block in DiffDemo.Blocks)
        {
            DiffDemo.Accept(block);
        }

        DiffEventText.Text = "全部块已接受";
    }

    private void OnResetDiff(object sender, RoutedEventArgs e)
    {
        foreach (var block in DiffDemo.Blocks)
        {
            block.Decision = ElDiffDecision.Pending;
        }

        DiffEventText.Text = "已重置为待审核";
    }
}
