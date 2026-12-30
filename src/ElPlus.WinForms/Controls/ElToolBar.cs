using System.ComponentModel;
using System.Drawing;

namespace ElPlus.WinForms;

/// <summary>工具栏容器。</summary>
public class ElToolBar : FlowLayoutPanel
{
    private bool _themeHooked;

    /// <summary>初始化工具栏。</summary>
    public ElToolBar()
    {
        Dock = DockStyle.Top;
        FlowDirection = FlowDirection.LeftToRight;
        WrapContents = false;
    }

    /// <inheritdoc />
    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        if (!_themeHooked)
        {
            ElWinThemeManager.ThemeChanged += HandleThemeChanged;
            _themeHooked = true;
        }

        ApplyMetrics();
    }

    /// <inheritdoc />
    protected override void OnHandleDestroyed(EventArgs e)
    {
        UnhookTheme();
        base.OnHandleDestroyed(e);
    }

    /// <inheritdoc />
    protected override void OnDpiChangedAfterParent(EventArgs e)
    {
        base.OnDpiChangedAfterParent(e);
        ApplyMetrics();
    }

    /// <inheritdoc />
    protected override void OnPaintBackground(PaintEventArgs e)
    {
        ApplyColors(ElWinThemeManager.ResolveFor(this));
        base.OnPaintBackground(e);
    }

    /// <inheritdoc />
    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var theme = ElWinThemeManager.ResolveFor(this);
        using var pen = new Pen(theme.Color("BorderLight"));
        e.Graphics.DrawLine(pen, 0, Height - 1, Width, Height - 1);
    }

    /// <inheritdoc />
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            UnhookTheme();
        }

        base.Dispose(disposing);
    }

    private void HandleThemeChanged(object? sender, EventArgs e)
    {
        if (IsDisposed)
        {
            return;
        }

        ApplyMetrics();
        Invalidate(true);
    }

    private void UnhookTheme()
    {
        if (_themeHooked)
        {
            ElWinThemeManager.ThemeChanged -= HandleThemeChanged;
            _themeHooked = false;
        }
    }

    private void ApplyMetrics()
    {
        var theme = ElWinThemeManager.ResolveFor(this);
        var scale = DeviceDpi <= 0 ? 1f : DeviceDpi / 96f;
        var padH = (int)Math.Round(theme.Scalar(ElTokenKeys.SpacingSm) * scale);
        var padV = (int)Math.Round(theme.Scalar(ElTokenKeys.SpacingXs) * scale);
        Height = (int)Math.Round(theme.Scalar(ElTokenKeys.ControlHeightLarge) * scale);
        Padding = new Padding(padH, padV, padH, padV);
        Font = theme.GetFont((float)theme.Scalar(ElTokenKeys.FontSizeBase), FontStyle.Regular, scale);
        ApplyColors(theme);
    }

    private void ApplyColors(ElWinTheme theme)
    {
        var next = theme.Color("BgBase");
        if (BackColor != next)
        {
            BackColor = next;
        }
    }
}

/// <summary>状态栏容器。</summary>
public class ElStatusBar : FlowLayoutPanel
{
    private bool _themeHooked;

    /// <summary>初始化状态栏。</summary>
    public ElStatusBar()
    {
        Dock = DockStyle.Bottom;
        FlowDirection = FlowDirection.LeftToRight;
        WrapContents = false;
    }

    /// <inheritdoc />
    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        if (!_themeHooked)
        {
            ElWinThemeManager.ThemeChanged += HandleThemeChanged;
            _themeHooked = true;
        }

        ApplyMetrics();
    }

    /// <inheritdoc />
    protected override void OnHandleDestroyed(EventArgs e)
    {
        UnhookTheme();
        base.OnHandleDestroyed(e);
    }

    /// <inheritdoc />
    protected override void OnDpiChangedAfterParent(EventArgs e)
    {
        base.OnDpiChangedAfterParent(e);
        ApplyMetrics();
    }

    /// <inheritdoc />
    protected override void OnPaintBackground(PaintEventArgs e)
    {
        ApplyColors(ElWinThemeManager.ResolveFor(this));
        base.OnPaintBackground(e);
    }

    /// <inheritdoc />
    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var theme = ElWinThemeManager.ResolveFor(this);
        using var pen = new Pen(theme.Color("BorderLight"));
        e.Graphics.DrawLine(pen, 0, 0, Width, 0);
    }

    /// <inheritdoc />
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            UnhookTheme();
        }

        base.Dispose(disposing);
    }

    private void HandleThemeChanged(object? sender, EventArgs e)
    {
        if (IsDisposed)
        {
            return;
        }

        ApplyMetrics();
        Invalidate(true);
    }

    private void UnhookTheme()
    {
        if (_themeHooked)
        {
            ElWinThemeManager.ThemeChanged -= HandleThemeChanged;
            _themeHooked = false;
        }
    }

    private void ApplyMetrics()
    {
        var theme = ElWinThemeManager.ResolveFor(this);
        var scale = DeviceDpi <= 0 ? 1f : DeviceDpi / 96f;
        var padH = (int)Math.Round(theme.Scalar(ElTokenKeys.SpacingSm) * scale);
        var padV = Math.Max(1, (int)Math.Round(theme.Scalar(ElTokenKeys.SpacingXs) / 2f * scale));
        Height = (int)Math.Round(theme.Scalar(ElTokenKeys.ControlHeightSmall) * scale);
        Padding = new Padding(padH, padV, padH, padV);
        Font = theme.GetFont((float)theme.Scalar(ElTokenKeys.FontSizeSmall), FontStyle.Regular, scale);
        ApplyColors(theme);
    }

    private void ApplyColors(ElWinTheme theme)
    {
        var next = theme.Color("FillLight");
        if (BackColor != next)
        {
            BackColor = next;
        }
    }
}
