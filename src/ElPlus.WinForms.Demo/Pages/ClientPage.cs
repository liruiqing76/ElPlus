using System.Drawing;

namespace ElPlus.WinForms.Demo.Pages;

internal sealed class ClientPage : PageBase
{
    private readonly DemoStatusBanner _result;

    public ClientPage() : base("客户端提效组件", "SearchBox / PathPicker / ListBox / ToolBar / StatusBar / SidePanel")
    {
        _result = CreateStatusBanner("结果：-");
        Body.Controls.Add(_result);

        var search = new ElSearchBox { Width = 320, Placeholder = "搜索..." };
        search.Search += (_, t) => _result.Text = "搜索：" + t;
        Body.Controls.Add(search);
        Body.SetFlowBreak(search, true);

        var path = new ElPathPicker { Width = 520, DialogTitle = "选择文件" };
        Body.Controls.Add(path);
        Body.SetFlowBreak(path, true);

        var list = new ElListBox { Width = 260, Height = 140 };
        list.Items.Add("会话：产品设计群");
        list.Items.Add("会话：文件传输助手");
        list.Items.Add("会话：前端小组");
        list.SelectedIndexChanged += (_, _) => _result.Text = "列表：" + (list.SelectedItem?.ToString() ?? "-");
        Body.Controls.Add(list);
        Body.SetFlowBreak(list, true);

        var panel = new ElSidePanel { Width = 320, Height = 140, Title = "侧栏信息" };
        panel.ContentHost.Controls.Add(new Label { Text = "这里是侧栏内容", AutoSize = true, Location = new Point(8, 8) });
        panel.Closed += (_, _) => _result.Text = "侧栏已关闭";
        Body.Controls.Add(panel);
        Body.SetFlowBreak(panel, true);

        var toolbar = new ElToolBar { Width = 520 };
        toolbar.Controls.Add(new ElButton { Text = "新建", Width = 72 });
        toolbar.Controls.Add(new ElButton { Text = "保存", Width = 72 });
        var status = new ElStatusBar { Width = 520 };
        status.Controls.Add(new Label { Text = "Ready", AutoSize = true });
        Body.Controls.Add(toolbar);
        Body.SetFlowBreak(toolbar, true);
        Body.Controls.Add(status);
        Body.SetFlowBreak(status, true);

        var notice = new ElNotificationCenter { Width = 300, Height = 180 };
        notice.Add(new ElNotificationItem { Title = "构建完成", Message = "WinForms Demo 已更新", Time = "刚刚" });
        var wizard = new ElWizard { Width = 520, Height = 180 };
        wizard.AddPage(new Label { Text = "步骤1：选择", AutoSize = true });
        wizard.AddPage(new Label { Text = "步骤2：完成", AutoSize = true });
        using var bmp = new Bitmap(100, 80);
        var cropper = new ElImageCropper { Width = 240, Height = 140, Source = (Bitmap)bmp.Clone(), CropRect = new Rectangle(10, 10, 40, 30) };
        var palette = new ElCommandPalette { Width = 520, Height = 220 };
        palette.Items.Add(new ElCommandPaletteItem { Title = "打开设置", Group = "应用", Shortcut = "Ctrl+," });
        palette.Items.Add(new ElCommandPaletteItem { Title = "新建会话", Group = "会话", Shortcut = "Ctrl+N", Description = "创建一个新的会话" });
        palette.Items.Add(new ElCommandPaletteItem { Title = "搜索文件", Group = "会话", Shortcut = "Ctrl+P" });
        Body.Controls.Add(notice);
        Body.Controls.Add(wizard);
        Body.SetFlowBreak(wizard, true);
        Body.Controls.Add(cropper);
        Body.Controls.Add(palette);
    }
}
