using System.Drawing;

namespace ElPlus.WinForms.Demo.Pages;

internal sealed class OverviewPage : PageBase
{
    private readonly DemoStatusBanner _themeLabel;

    public OverviewPage()
        : base("ElPlus.WinForms · 概览", "与 WPF 版共享 ElPlus.Core 的设计令牌、调色板推导与 13 套内置主题；控件使用 GDI+ 原生自绘，支持运行时换肤与 DPI 缩放。")
    {
        _themeLabel = CreateStatusBanner("正在读取主题…");
        Body.Controls.Add(_themeLabel);

        var themeContent = CreateCard("主题切换", "点击按钮应用内置主题；所有控件通过 ThemeChanged 事件立即重绘。");
        var themeButtons = new Dictionary<string, ElButton>(StringComparer.OrdinalIgnoreCase);
        foreach (var spec in ElBuiltInThemes.BuiltIn)
        {
            var name = spec.Name;
            var button = new ElButton { Text = name, Width = 112, Margin = new Padding(0, 0, 8, 8) };
            button.Click += (_, _) => ElWinThemeManager.Apply(name);
            themeButtons[name] = button;
            themeContent.Controls.Add(button);
        }

        OnTheme(theme =>
        {
            foreach (var (key, button) in themeButtons)
            {
                button.Type = string.Equals(key, theme.Name, StringComparison.OrdinalIgnoreCase)
                    ? ElButtonType.Primary
                    : ElButtonType.Default;
            }
        });

        var sizeContent = CreateCard("尺寸档位", "通过 ElWinSizeScope 设置局部尺寸作用域，子控件沿父链继承。");
        foreach (var size in new[] { ElSize.Small, ElSize.Default, ElSize.Large })
        {
            var button = new ElButton { Text = size.ToString(), Width = 96, Margin = new Padding(0, 0, 8, 8) };
            button.Click += (_, _) => ElWinSizeScope.SetSize(this, size);
            sizeContent.Controls.Add(button);
        }
        sizeContent.Controls.Add(new ElInput { Placeholder = "请输入内容…", Width = 220, Margin = new Padding(0, 0, 8, 8) });

        var tokenContent = CreateCard("语义色令牌", "调色板由 Core 的 ElTokenPalette 按主色与明暗模式推导，WinForms 层转成 GDI+ 颜色。");
        foreach (var token in new[] { "Primary", "Success", "Warning", "Danger", "Info", "BgPage", "BgBase", "Border" })
        {
            tokenContent.Controls.Add(CreateSwatch(token));
        }

        var textContent = CreateCard("字体与中性色", "默认字体栈 Microsoft YaHei UI / Segoe UI，字号与圆角来自令牌快照。");
        textContent.Controls.Add(CreateLabel("Primary 文本：Element Plus 风格 WinForms 控件", strong: true));
        textContent.Controls.Add(CreateLabel("Regular 文本：支持浅色 / 深色主题与高对比主题。"));
        textContent.Controls.Add(CreateLabel("Secondary 文本：令牌驱动的 GDI+ 自绘。"));
    }

    private Control CreateSwatch(string token)
    {
        var host = new Panel
        {
            Size = new Size(104, 68),
            Margin = new Padding(0, 0, 10, 10),
            BackColor = Color.Transparent,
        };
        var name = new Label
        {
            Text = token,
            AutoSize = false,
            TextAlign = ContentAlignment.BottomCenter,
            Dock = DockStyle.Bottom,
            Height = 20,
            Font = new Font("Microsoft YaHei UI", 8.5f),
        };
        host.Controls.Add(name);
        host.Paint += (_, e) =>
        {
            var theme = ElWinThemeManager.ResolveFor(host);
            var color = theme.Color(token);
            var rect = new RectangleF(0, 0, host.Width, host.Height - 24);
            ElPainter.FillRounded(e.Graphics, rect, 6, color);
            ElPainter.DrawRounded(e.Graphics, rect, 6, theme.Color("BorderLight"));
        };
        host.Resize += (_, _) => host.Invalidate();
        OnTheme(theme =>
        {
            name.ForeColor = theme.Color("TextSecondary");
            host.Invalidate();
        });
        return host;
    }

    public void RefreshThemeLabel()
    {
        var theme = ElWinThemeManager.Current;
        var primary = theme.Color("Primary");
        _themeLabel.Text = $"当前主题：{theme.Name} · {(theme.Mode == ElThemeMode.Light ? "浅色" : "深色")}模式 · 主色 #{primary.R:X2}{primary.G:X2}{primary.B:X2} · {ElBuiltInThemes.BuiltIn.Count} 套内置主题";
    }
}
