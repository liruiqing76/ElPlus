using System.Drawing;

namespace ElPlus.WinForms.Demo.Pages;

/// <summary>
/// 文档页：控件 API 目录（由 tools/ElPlus.ApiGen 从 XML 文档注释生成，见 ElWinApiCatalog.g.cs）与「示例页面」跳转。
/// 左侧表格列出全部 WinForms 控件，选中后展示类级说明、公共成员与演示该控件的 Demo 页链接。
/// </summary>
internal sealed class DocsPage : PageBase
{
    private readonly List<ElWinApiControl> _controls = ElWinApiCatalog.Controls.ToList();
    private readonly Label _summaryLabel;
    private readonly FlowLayoutPanel _demoLinks;
    private readonly ElTable _memberTable;

    public DocsPage()
        : base("文档 · 控件 API 目录", "API 表由 XML 文档注释生成（tools/ElPlus.ApiGen）；选中控件后点击「示例页面」跳转到对应 Demo 页。")
    {
        var catalog = CreateCard("控件目录", $"共 {_controls.Count} 个控件，按名称排序；只收录有中文 XML 文档的公共属性 / 事件 / 方法。");

        var controlTable = new ElTable { Width = 870, Height = 210 };
        controlTable.Columns.Add(new ElTableColumn("控件", "Name", 170)
        {
            TextSelector = x => ((ElWinApiControl)x).Name,
        });
        controlTable.Columns.Add(new ElTableColumn("何时使用", "Summary", 0)
        {
            TextSelector = x => ((ElWinApiControl)x).Summary,
        });
        foreach (var control in _controls)
        {
            controlTable.Items.Add(control);
        }

        controlTable.RowClick += (_, e) => ShowControl(e.RowIndex);
        catalog.Controls.Add(controlTable);
        catalog.SetFlowBreak(controlTable, true);

        var detail = CreateCard("选中控件", "类级说明、公共成员（属性 / 事件 / 方法）与演示页面。");
        _summaryLabel = CreateLabel("选择上方控件以查看 API。", strong: true);
        detail.Controls.Add(_summaryLabel);
        detail.SetFlowBreak(_summaryLabel, true);

        _demoLinks = new FlowLayoutPanel
        {
            Width = 870,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = true,
            BackColor = Color.Transparent,
            Margin = new Padding(0, 0, 0, 10),
        };
        detail.Controls.Add(_demoLinks);
        detail.SetFlowBreak(_demoLinks, true);

        _memberTable = new ElTable { Width = 870, Height = 300 };
        _memberTable.Columns.Add(new ElTableColumn("成员", "Name", 170)
        {
            TextSelector = x => ((ElWinApiMember)x).Name,
        });
        _memberTable.Columns.Add(new ElTableColumn("种类", "Kind", 76)
        {
            Align = ElTableColumnAlign.Center,
            TextSelector = x => ((ElWinApiMember)x).Kind,
        });
        _memberTable.Columns.Add(new ElTableColumn("说明", "Description", 0)
        {
            TextSelector = x => ((ElWinApiMember)x).Description,
        });
        detail.Controls.Add(_memberTable);

        if (_controls.Count > 0)
        {
            ShowControl(0);
        }
    }

    /// <summary>展示指定索引控件的说明、成员与示例页面链接。</summary>
    private void ShowControl(int index)
    {
        if (index < 0 || index >= _controls.Count)
        {
            return;
        }

        var control = _controls[index];
        _summaryLabel.Text = string.IsNullOrWhiteSpace(control.Summary)
            ? $"{control.Name}：暂无类级说明（XML 文档注释未覆盖）。"
            : $"{control.Name}：{control.Summary}";

        _memberTable.Items.Clear();
        foreach (var member in control.Members)
        {
            _memberTable.Items.Add(member);
        }

        ClearDemoLinks();
        if (control.DemoPages.Count == 0)
        {
            _demoLinks.Controls.Add(CreateLabel("示例页面：暂无"));
            return;
        }

        _demoLinks.Controls.Add(CreateLabel("示例页面："));
        foreach (var page in control.DemoPages)
        {
            var link = new ElLink
            {
                Text = page.Title,
                Width = TextRenderer.MeasureText(page.Title, Font).Width + 12,
                Margin = new Padding(0, 0, 12, 0),
            };
            link.RequestNavigate += (_, _) => (FindForm() as MainForm)?.NavigateTo(page.Key);
            _demoLinks.Controls.Add(link);
        }
    }

    /// <summary>清空示例页面链接并释放旧控件（避免换页时累积 GDI 句柄）。</summary>
    private void ClearDemoLinks()
    {
        while (_demoLinks.Controls.Count > 0)
        {
            var child = _demoLinks.Controls[0];
            _demoLinks.Controls.RemoveAt(0);
            child.Dispose();
        }
    }
}
