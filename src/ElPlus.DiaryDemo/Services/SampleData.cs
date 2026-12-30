using System.Windows;
using System.Windows.Documents;
using ElPlus.DiaryDemo.Models;

namespace ElPlus.DiaryDemo.Services;

/// <summary>首次启动时写入的示例日记，覆盖富文本、Markdown、标签、回收站与跨月/跨年树结构。</summary>
public static class SampleData
{
    /// <summary>示例 Markdown 正文。</summary>
    public const string SampleMarkdown = """
        # Markdown 笔记示例

        这是 ElMarkdown 的**编辑 + 预览**示例：左侧写源码，右侧实时渲染。

        ## 待办清单
        - [x] 搭好日记本骨架
        - [ ] 实地测试 ElTree 节点模板
        - [ ] 实地测试 ElCalendar 单元格标记

        ## 代码片段

        ```csharp
        var note = new DiaryNote { Title = "你好，ElPlus" };
        ```

        > 写日记，是把时间留在纸上。

        | 组件 | 用途 |
        | --- | --- |
        | ElTree | 年 / 月 / 日记树 |
        | ElCalendar | 日期标记与跳转 |
        | ElRichText | 富文本编辑 |
        """;

    /// <summary>创建一份示例日记本。</summary>
    /// <param name="today">「今天」（通常取当前日期）。</param>
    public static DiaryNotebook Create(DateTime today)
    {
        var day = today.Date;
        var now = day.AddHours(21);
        var notes = new List<DiaryNote>
        {
            new()
            {
                Id = "welcome",
                Title = "欢迎使用 ElPlus 日记",
                Date = day,
                CreatedAt = now.AddMinutes(-50),
                UpdatedAt = now,
                Format = DiaryFormat.RichText,
                Tags = new List<string> { "生活杂记" },
                RichTextRtf = BuildWelcomeRtf(),
                PlainText = "欢迎使用 ElPlus 日记！这是一款用 ElPlus 组件搭建的本地日记工具。",
            },
            new()
            {
                Id = "markdown-sample",
                Title = "Markdown 笔记示例",
                Date = day,
                CreatedAt = now.AddMinutes(-30),
                UpdatedAt = now.AddMinutes(-20),
                Format = DiaryFormat.Markdown,
                Tags = new List<string> { "工作笔记" },
                Markdown = SampleMarkdown,
                PlainText = SampleMarkdown,
            },
            new()
            {
                Id = "weekly-meeting",
                Title = "项目周会纪要",
                Date = day.AddDays(-2),
                CreatedAt = now.AddDays(-2),
                UpdatedAt = now.AddDays(-2).AddMinutes(20),
                Format = DiaryFormat.RichText,
                Tags = new List<string> { "工作笔记" },
                RichTextRtf = BuildMeetingRtf(),
                PlainText = "项目周会纪要：梳理待办事项，确认本周目标。",
            },
            new()
            {
                Id = "weekend-walk",
                Title = "周末散步",
                Date = day.AddDays(-5),
                CreatedAt = now.AddDays(-5),
                UpdatedAt = now.AddDays(-5).AddMinutes(15),
                Format = DiaryFormat.RichText,
                Tags = new List<string> { "心情随笔" },
                RichTextRtf = BuildWalkRtf(),
                PlainText = "周末沿着河边走了一圈，风很轻，天色也很好。",
            },
            new()
            {
                Id = "reading-notes",
                Title = "读书摘录",
                Date = new DateTime(day.Year, day.Month, 1).AddMonths(-1).AddDays(11),
                CreatedAt = now.AddMonths(-1),
                UpdatedAt = now.AddMonths(-1),
                Format = DiaryFormat.Markdown,
                Tags = new List<string> { "生活杂记" },
                Markdown = "## 读书摘录\n\n- 慢下来，才能看清方向。\n- 每天进步一点点。",
                PlainText = "读书摘录 慢下来，才能看清方向。每天进步一点点。",
            },
            new()
            {
                Id = "year-review",
                Title = "年度复盘",
                Date = new DateTime(day.Year - 1, 12, 28),
                CreatedAt = now.AddYears(-1),
                UpdatedAt = now.AddYears(-1),
                Format = DiaryFormat.RichText,
                Tags = new List<string> { "工作笔记" },
                RichTextRtf = BuildReviewRtf(),
                PlainText = "年度复盘：保持记录，持续改进。",
            },
            new()
            {
                Id = "trash-note",
                Title = "已删除的草稿",
                Date = day.AddDays(-1),
                CreatedAt = now.AddDays(-1),
                UpdatedAt = now.AddDays(-1),
                IsDeleted = true,
                Format = DiaryFormat.RichText,
                Tags = new List<string> { "心情随笔" },
                RichTextRtf = BuildTrashRtf(),
                PlainText = "这是一篇放在回收站里的草稿。",
            },
        };

        return new DiaryNotebook { Notes = notes };
    }

    private static string BuildWelcomeRtf()
    {
        var doc = RichTextFactory.CreateDocument();
        RichTextFactory.AddParagraph(doc, "欢迎使用 ElPlus 日记！", 20, bold: true);
        RichTextFactory.AddParagraph(doc, "这是一款用 ElPlus 组件搭建的本地日记工具，界面与交互参照 eDiary，数据保存在本地。");
        RichTextFactory.AddParagraph(doc, "主要特性", 16, bold: true);
        RichTextFactory.AddBullets(
            doc,
            "本地 JSON 存储，不依赖云端与账号；",
            "富文本（ElRichText）与 Markdown（ElMarkdown）双格式；",
            "年 / 月 / 日记树（ElTree）、月历（ElCalendar）、标签与全文搜索；",
            "明暗主题切换、回收站与历史日记。");
        var linkParagraph = new Paragraph { Margin = new Thickness(0, 4, 0, 8) };
        linkParagraph.Inlines.Add(new Run("组件文档："));
        linkParagraph.Inlines.Add(new Hyperlink(new Run("Element Plus")) { NavigateUri = new Uri("https://element-plus.org") });
        doc.Blocks.Add(linkParagraph);
        RichTextFactory.AddParagraph(doc, "开始写今天的日记吧。", 14);
        return RichTextFactory.ToRtf(doc);
    }

    private static string BuildMeetingRtf()
    {
        var doc = RichTextFactory.CreateDocument();
        RichTextFactory.AddParagraph(doc, "项目周会纪要", 18, bold: true);
        RichTextFactory.AddParagraph(doc, "本周关注：日记本界面骨架、组件实地验证与缺陷修复。");
        RichTextFactory.AddBullets(
            doc,
            "整理年 / 月 / 日记树的数据结构；",
            "验证 ElCalendar 日期标记与双休日布局；",
            "补齐自动化测试并回归构建。");
        return RichTextFactory.ToRtf(doc);
    }

    private static string BuildWalkRtf()
    {
        var doc = RichTextFactory.CreateDocument();
        RichTextFactory.AddParagraph(doc, "周末散步", 18, bold: true);
        RichTextFactory.AddParagraph(doc, "周末沿着河边走了一圈，风很轻，天色也很好。");
        RichTextFactory.AddParagraph(doc, "回来的路上买了一束向日葵，放在书桌旁刚刚好。");
        return RichTextFactory.ToRtf(doc);
    }

    private static string BuildTrashRtf()
    {
        var doc = RichTextFactory.CreateDocument();
        RichTextFactory.AddParagraph(doc, "已删除的草稿", 18, bold: true);
        RichTextFactory.AddParagraph(doc, "这是一篇放在回收站里的草稿，可以还原，也可以彻底删除。");
        return RichTextFactory.ToRtf(doc);
    }

    private static string BuildReviewRtf()
    {
        var doc = RichTextFactory.CreateDocument();
        RichTextFactory.AddParagraph(doc, "年度复盘", 18, bold: true);
        RichTextFactory.AddParagraph(doc, "这一年完成了几个阶段性的目标，也留下了不少值得继续打磨的细节。");
        RichTextFactory.AddParagraph(doc, "明年关键词：记录、专注、持续改进。");
        return RichTextFactory.ToRtf(doc);
    }
}
