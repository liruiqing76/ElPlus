using System.ComponentModel;
using System.Drawing;

namespace ElPlus.WinForms;

/// <summary>工具栏容器。</summary>
public class ElToolBar : FlowLayoutPanel
{
    /// <summary>初始化工具栏。</summary>
    public ElToolBar()
    {
        Dock = DockStyle.Top;
        Height = 40;
        FlowDirection = FlowDirection.LeftToRight;
        WrapContents = false;
        Padding = new Padding(8, 6, 8, 6);
        BackColor = ElWinThemeManager.Current.Color("BgBase");
    }

    /// <inheritdoc />
    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var theme = ElWinThemeManager.ResolveFor(this);
        BackColor = theme.Color("BgBase");
        using var pen = new Pen(theme.Color("BorderLight"));
        e.Graphics.DrawLine(pen, 0, Height - 1, Width, Height - 1);
    }
}

/// <summary>状态栏容器。</summary>
public class ElStatusBar : FlowLayoutPanel
{
    /// <summary>初始化状态栏。</summary>
    public ElStatusBar()
    {
        Dock = DockStyle.Bottom;
        Height = 28;
        FlowDirection = FlowDirection.LeftToRight;
        WrapContents = false;
        Padding = new Padding(8, 4, 8, 4);
        BackColor = ElWinThemeManager.Current.Color("FillLight");
    }

    /// <inheritdoc />
    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var theme = ElWinThemeManager.ResolveFor(this);
        BackColor = theme.Color("FillLight");
        using var pen = new Pen(theme.Color("BorderLight"));
        e.Graphics.DrawLine(pen, 0, 0, Width, 0);
    }
}
