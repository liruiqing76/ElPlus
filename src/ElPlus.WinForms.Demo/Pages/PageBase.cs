using System.Drawing;
using System.Drawing.Drawing2D;

namespace ElPlus.WinForms.Demo.Pages;

/// <summary>Demo 页面基类：统一主题应用、滚动与卡片 / 文本样式。</summary>
internal abstract class PageBase : UserControl
{
    private const int ShadowGapDip = 5;
    private const int DefaultCardWidth = 920;
    private readonly List<Action<ElWinTheme>> _themeHandlers = new();
    private readonly List<DemoCard> _cards = new();
    private readonly Label _descriptionLabel;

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
        Body.Resize += (_, _) => UpdateCardWidths();

        var titleLabel = new Label
        {
            Text = title,
            AutoSize = true,
            Font = new Font("Microsoft YaHei UI", 19f, FontStyle.Bold),
            Margin = new Padding(0, 0, 0, 6),
        };
        _descriptionLabel = new Label
        {
            Text = description,
            AutoSize = true,
            MaximumSize = new Size(860, 0),
            Font = new Font("Microsoft YaHei UI", 10f),
            Margin = new Padding(0, 0, 0, 16),
        };
        OnTheme(theme =>
        {
            BackColor = theme.Color("BgPage");
            titleLabel.ForeColor = theme.Color("TextPrimary");
            _descriptionLabel.ForeColor = theme.Color("TextSecondary");
        });

        Body.Controls.Add(titleLabel);
        Body.Controls.Add(_descriptionLabel);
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
        var card = new DemoCard(heading, description);
        _cards.Add(card);
        OnTheme(card.ApplyTheme);

        Body.Controls.Add(card);
        UpdateCardWidths();
        return card.Content;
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

    /// <inheritdoc />
    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        UpdateCardWidths();
    }

    private void UpdateCardWidths()
    {
        var width = Body.ClientSize.Width > 0
            ? Body.ClientSize.Width - Body.Padding.Horizontal - 4
            : DefaultCardWidth;
        width = Math.Max(520, width);
        if (_descriptionLabel.MaximumSize.Width != width)
        {
            _descriptionLabel.MaximumSize = new Size(width, 0);
        }

        foreach (var card in _cards)
        {
            card.SetCardWidth(width);
        }
    }

    /// <summary>带圆角、分层柔和投影与顶部高光的 Demo 卡片容器。</summary>
    private sealed class DemoCard : FlowLayoutPanel
    {
        private readonly Label _heading;
        private readonly Label? _descriptionLabel;
        private readonly FlowLayoutPanel _content;
        private readonly Font _headingFont;
        private readonly Font? _descriptionFont;
        private ElWinTheme _theme = ElWinThemeManager.Current;

        public DemoCard(string heading, string? description)
        {
            SetStyle(
                ControlStyles.UserPaint |
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw,
                true);
            DoubleBuffered = true;
            AutoSize = true;
            AutoSizeMode = AutoSizeMode.GrowAndShrink;
            FlowDirection = FlowDirection.TopDown;
            WrapContents = false;
            Padding = new Padding(22, 20, 22 + ShadowGapDip, 20 + ShadowGapDip);
            Margin = new Padding(0, 0, 0, 16);

            _headingFont = new Font("Microsoft YaHei UI", 12f, FontStyle.Bold);
            _heading = new Label
            {
                Text = heading,
                AutoSize = true,
                Font = _headingFont,
                Margin = new Padding(0, 0, 0, 4),
            };
            Controls.Add(_heading);

            if (!string.IsNullOrEmpty(description))
            {
                _descriptionFont = new Font("Microsoft YaHei UI", 9.5f);
                _descriptionLabel = new Label
                {
                    Text = description,
                    AutoSize = true,
                    Font = _descriptionFont,
                    Margin = new Padding(0, 0, 0, 12),
                };
                Controls.Add(_descriptionLabel);
            }

            _content = new FlowLayoutPanel
            {
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = true,
                Margin = new Padding(0),
            };
            Controls.Add(_content);
        }

        public FlowLayoutPanel Content => _content;

        public void SetCardWidth(int width)
        {
            if (MinimumSize.Width == width && MaximumSize.Width == width)
            {
                return;
            }

            MinimumSize = new Size(width, 0);
            MaximumSize = new Size(width, 0);
            var contentWidth = Math.Max(240, width - Padding.Horizontal);
            _content.MinimumSize = new Size(contentWidth, 0);
            _content.MaximumSize = new Size(contentWidth, 0);
            if (_descriptionLabel is not null)
            {
                _descriptionLabel.MaximumSize = new Size(contentWidth, 0);
            }
        }

        public void ApplyTheme(ElWinTheme theme)
        {
            _theme = theme;
            BackColor = theme.Color("BgPage");
            _heading.ForeColor = theme.Color("TextPrimary");
            _heading.BackColor = theme.Color("BgBase");
            if (_descriptionLabel is not null)
            {
                _descriptionLabel.ForeColor = theme.Color("TextSecondary");
                _descriptionLabel.BackColor = theme.Color("BgBase");
            }

            _content.BackColor = theme.Color("BgBase");
            Invalidate();
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            var theme = _theme;
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(theme.Color("BgPage"));

            var scale = DeviceDpi <= 0 ? 1f : DeviceDpi / 96f;
            var gap = (float)Math.Round(ShadowGapDip * scale);
            var surface = new RectangleF(0, 0, Math.Max(0, Width - gap), Math.Max(0, Height - gap));
            var radius = (float)theme.Scalar(ElTokenKeys.CornerRadiusLarge) * scale;
            if (surface.Width <= 1 || surface.Height <= 1)
            {
                return;
            }

            // 用多层低透明度圆角填充近似柔和投影（对应 WPF 的分级 DropShadowEffect）。
            var shadow = theme.Color("Black");
            var alphas = new[] { 0, 5, 8, 13, 20 };
            for (var i = 4; i >= 1; i--)
            {
                var spread = i * 1.15f * scale;
                var shadowRect = new RectangleF(surface.X + 0.5f, surface.Y + gap - 1f, surface.Width - 1f, surface.Height);
                shadowRect.Inflate(spread, spread);
                ElPainter.FillRounded(g, shadowRect, radius + spread, ElPainter.WithAlpha(shadow, alphas[i]));
            }

            ElPainter.FillRounded(g, surface, radius, theme.Color("BgBase"));

            var highlightAlpha = theme.Mode == ElThemeMode.Dark ? 24 : 150;
            using var highlight = new Pen(ElPainter.WithAlpha(theme.Color("White"), highlightAlpha), 1f);
            g.DrawLine(highlight, surface.Left + radius, surface.Top + 0.5f, surface.Right - radius, surface.Top + 0.5f);
            ElPainter.DrawRounded(g, surface, radius, theme.Color("BorderLight"), 1f);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _headingFont.Dispose();
                _descriptionFont?.Dispose();
            }

            base.Dispose(disposing);
        }
    }
}
