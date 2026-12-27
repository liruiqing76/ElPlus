using System.ComponentModel;
using System.Drawing;

namespace ElPlus.WinForms;

/// <summary>
/// WinForms 模态对话框入口：不直接 `new Form()` 弹窗，而是经 <see cref="ElWinOverlayManager"/> 统一创建与展示。
/// </summary>
public static class ElDialog
{
    /// <summary>显示模态对话框。</summary>
    /// <param name="owner">父窗口，不能为 null。</param>
    /// <param name="options">对话框配置。</param>
    /// <returns>点击确定返回 true，取消 / 关闭 / Esc 返回 false。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="owner"/> 或 <paramref name="options"/> 为 null。</exception>
    public static bool ShowDialog(Form owner, ElDialogOptions options) =>
        ElWinOverlayManager.ShowDialog(owner, options);
}

/// <summary>Dialog 浮层宿主 Form。</summary>
internal sealed class DialogForm : Form
{
    private readonly ElDialogOptions _options;
    private readonly ElWinTheme _theme;
    private readonly float _scale;
    private RectangleF _closeRect;
    private bool _confirmed;
    private static bool _lastCloseWasDismiss;

    public DialogForm(ElDialogOptions options)
    {
        _options = options;
        _theme = ElWinThemeManager.Current;
        _scale = DeviceDpi <= 0 ? 1f : DeviceDpi / 96f;

        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.Manual;
        ShowInTaskbar = false;
        KeyPreview = true;
        BackColor = _theme.Color("BgOverlay");
        Size = new Size(Scale(options.Width), Scale(options.Height));

        var content = options.ContentFactory?.Invoke() ?? new Panel();
        content.Dock = DockStyle.Fill;
        content.BackColor = _theme.Color("BgOverlay");

        var footerHeight = options.ShowFooter ? Scale(52) : 0;
        var bodyPanel = new Panel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(Scale(20), Scale(56), Scale(20), Scale(12)),
            BackColor = _theme.Color("BgOverlay"),
        };
        bodyPanel.Controls.Add(content);
        Controls.Add(bodyPanel);

        if (options.ShowFooter)
        {
            var footer = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = footerHeight,
                BackColor = _theme.Color("BgOverlay"),
            };

            var confirm = new ElButton
            {
                Text = string.IsNullOrEmpty(options.ConfirmText) ? ElWinLocale.Current.ConfirmText : options.ConfirmText,
                Type = ElButtonType.Primary,
                Width = Scale(76),
            };
            confirm.Click += (_, _) => CloseWith(true);

            footer.Controls.Add(confirm);
            ElButton? cancel = null;
            if (options.ShowCancelButton)
            {
                cancel = new ElButton
                {
                    Text = string.IsNullOrEmpty(options.CancelText) ? ElWinLocale.Current.CancelText : options.CancelText,
                    Type = ElButtonType.Default,
                    Width = Scale(76),
                };
                cancel.Click += (_, _) => CloseWith(false);
                footer.Controls.Add(cancel);
            }

            footer.Resize += (_, _) =>
            {
                confirm.Location = new Point(Math.Max(0, footer.Width - Scale(20) - Scale(76)), Scale(10));
                if (cancel is not null)
                {
                    cancel.Location = new Point(Math.Max(0, confirm.Left - Scale(8) - Scale(76)), Scale(10));
                }
            };
            Controls.Add(footer);
        }
    }

    /// <summary>是否为模态显示（由管理器在 ShowDialog 前设置）。</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool IsModal { get; set; }

    public void CloseWith(bool result)
    {
        _lastCloseWasDismiss = false;
        _confirmed = result;
        if (IsModal)
        {
            DialogResult = result ? DialogResult.OK : DialogResult.Cancel;
        }
        else
        {
            Close();
        }
    }

    internal bool Confirmed => _confirmed;

    /// <summary>最近一次关闭是否由关闭按钮 / Esc 等「dismiss」路径触发（而非取消按钮）。</summary>
    internal static bool LastCloseWasDismiss => _lastCloseWasDismiss;

    /// <summary>按「关闭」语义收起：区分取消与关闭时用于返回 Close 结果。</summary>
    internal void CloseAsDismiss()
    {
        _lastCloseWasDismiss = true;
        _confirmed = false;
        if (IsModal)
        {
            DialogResult = DialogResult.Cancel;
        }
        else
        {
            Close();
        }
    }

    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        if (Owner is not null)
        {
            Location = new Point(
                Owner.Left + (Owner.Width - Width) / 2,
                Owner.Top + (Owner.Height - Height) / 2);
        }
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.KeyCode == Keys.Escape && _options.CloseOnEsc)
        {
            CloseAsDismiss();
            e.Handled = true;
        }
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (_options.ShowClose && _closeRect.Contains(e.Location))
        {
            CloseAsDismiss();
        }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var g = e.Graphics;
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;

        var bounds = new RectangleF(0, 0, Width, Height);
        ElPainter.FillRounded(g, bounds, 4f * _scale, _theme.Color("BgOverlay"));
        ElPainter.DrawRounded(g, bounds, 4f * _scale, _theme.Color("BorderLight"), 1f);

        using var titleFont = _theme.CreateFont((float)_theme.Scalar(ElTokenKeys.FontSizeMedium), FontStyle.Bold, _scale);
        ElPainter.DrawText(
            g,
            _options.Title,
            new Rectangle(Scale(20), Scale(16), Math.Max(0, Width - Scale(80)), Scale(28)),
            titleFont,
            _theme.Color("TextPrimary"),
            TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine);

        if (_options.ShowClose)
        {
            var closeSize = Scale(24);
            _closeRect = new RectangleF(Width - closeSize - Scale(12), Scale(14), closeSize, closeSize);
            using var closeFont = _theme.CreateFont((float)_theme.Scalar(ElTokenKeys.FontSizeLarge), FontStyle.Regular, _scale);
            ElPainter.DrawText(
                g,
                "×",
                Rectangle.Round(_closeRect),
                closeFont,
                _theme.Color("TextSecondary"),
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
        }
    }

    private int Scale(int dip) => Math.Max(1, (int)Math.Round(dip * _scale));
}
