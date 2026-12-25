using System.Drawing;

namespace ElPlus.WinForms.Demo.Pages;

/// <summary>Demo 页面基类：统一主题应用、滚动与卡片 / 文本样式。</summary>
internal abstract class PageBase : UserControl
{
    private readonly List<Action<ElWinTheme>> _themeHandlers = new();

    protected PageBase(string title, string description)
    {
        Dock = DockStyle.Fill;
        AutoScroll = true;
        BackColor = ElWinThemeManager.Current.Color("BgPage");

        Body = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            Padding = new Padding(24, 20, 24, 24),
            BackColor = Color.Transparent,
        };

        var titleLabel = new Label
        {
            Text = title,
            AutoSize = true,
            Font = new Font("Microsoft YaHei UI", 19f, FontStyle.Bold),
            Margin = new Padding(0, 0, 0, 6),
        };
        var descLabel = new Label
        {
            Text = description,
            AutoSize = true,
            MaximumSize = new Size(900, 0),
            Font = new Font("Microsoft YaHei UI", 10f),
            Margin = new Padding(0, 0, 0, 16),
        };
        OnTheme(theme =>
        {
            BackColor = theme.Color("BgPage");
            titleLabel.ForeColor = theme.Color("TextPrimary");
            descLabel.ForeColor = theme.Color("TextSecondary");
        });

        Body.Controls.Add(titleLabel);
        Body.Controls.Add(descLabel);
        Controls.Add(Body);
    }

    /// <summary>正文垂直流式容器。</summary>
    protected FlowLayoutPanel Body { get; }

    /// <summary>注册在主题切换时执行的更新逻辑（立即以当前主题执行一次）。</summary>
    protected void OnTheme(Action<ElWinTheme> handler)
    {
        _themeHandlers.Add(handler);
        handler(ElWinThemeManager.Current);
    }

    /// <summary>创建统一外观的卡片容器，返回卡片内部内容面板。</summary>
    protected FlowLayoutPanel CreateCard(string heading, string? description = null)
    {
        var card = new FlowLayoutPanel
        {
            Width = 920,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            Padding = new Padding(20, 18, 20, 20),
            Margin = new Padding(0, 0, 0, 16),
            BackColor = ElWinThemeManager.Current.Color("BgBase"),
        };

        var headingLabel = new Label
        {
            Text = heading,
            AutoSize = true,
            Font = new Font("Microsoft YaHei UI", 12f, FontStyle.Bold),
            Margin = new Padding(0, 0, 0, 4),
        };
        card.Controls.Add(headingLabel);

        if (!string.IsNullOrEmpty(description))
        {
            var descLabel = new Label
            {
                Text = description,
                AutoSize = true,
                MaximumSize = new Size(860, 0),
                Font = new Font("Microsoft YaHei UI", 9.5f),
                Margin = new Padding(0, 0, 0, 12),
            };
            card.Controls.Add(descLabel);
            OnTheme(theme => descLabel.ForeColor = theme.Color("TextSecondary"));
        }

        var content = new FlowLayoutPanel
        {
            Width = 870,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = true,
            BackColor = Color.Transparent,
            Margin = new Padding(0),
        };
        card.Controls.Add(content);

        OnTheme(theme =>
        {
            card.BackColor = theme.Color("BgBase");
            headingLabel.ForeColor = theme.Color("TextPrimary");
            card.Invalidate();
        });
        card.Paint += (_, e) =>
        {
            var theme = ElWinThemeManager.ResolveFor(card);
            using var pen = new Pen(theme.Color("BorderLight"));
            e.Graphics.DrawRectangle(pen, 0, 0, card.Width - 1, card.Height - 1);
        };

        Body.Controls.Add(card);
        return content;
    }

    /// <summary>创建普通说明文本。</summary>
    protected Label CreateLabel(string text, bool strong = false)
    {
        var label = new Label
        {
            Text = text,
            AutoSize = true,
            MaximumSize = new Size(860, 0),
            Font = new Font("Microsoft YaHei UI", strong ? 10f : 9.5f, strong ? FontStyle.Bold : FontStyle.Regular),
            Margin = new Padding(0, 4, 0, 4),
        };
        OnTheme(theme => label.ForeColor = theme.Color(strong ? "TextPrimary" : "TextSecondary"));
        return label;
    }

    /// <summary>主题切换后刷新本页。</summary>
    public void ApplyTheme(ElWinTheme theme)
    {
        foreach (var handler in _themeHandlers)
        {
            handler(theme);
        }

        Invalidate(true);
    }
}
