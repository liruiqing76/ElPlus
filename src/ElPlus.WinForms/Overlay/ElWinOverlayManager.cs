using System.Drawing;

namespace ElPlus.WinForms;

/// <summary>
/// WinForms 浮层统一出口：Tooltip / Popover / Select 下拉 / Dialog 等浮层都通过本管理器创建与定位，
/// 业务控件不得自行 `new Form()` 弹层。
/// </summary>
public static class ElWinOverlayManager
{
    private static TooltipForm? _tooltip;
    private static Form? _tooltipOwner;
    private static DropdownForm? _dropdown;
    private static Control? _dropdownTarget;
    private static Form? _dropdownOwner;
    private static Action? _dropdownClosed;
    private static PopoverForm? _popover;
    private static Control? _popoverTarget;
    private static Form? _popoverOwner;
    private static Action? _popoverClosed;
    private static bool _popoverCloseOnOutsideClick = true;
    private static readonly List<DialogForm> Dialogs = new();
    private static readonly List<DrawerForm> Drawers = new();
    private static readonly List<ImagePreviewForm> Previews = new();
    private static readonly List<MessageEntry> Messages = new();
    private static readonly List<NotificationEntry> Notifications = new();
    private static readonly DropdownMessageFilter MouseFilter = new();
    private static bool _filterAttached;

    private sealed class MessageEntry
    {
        public MessageEntry(MessageForm form, Form owner, Action? onClose)
        {
            Form = form;
            Owner = owner;
            OnClose = onClose;
        }

        public MessageForm Form { get; }

        public Form Owner { get; }

        public Action? OnClose { get; }

        public bool Closed { get; set; }

        public EventHandler? OwnerMoved { get; set; }

        public FormClosedEventHandler? OwnerClosed { get; set; }
    }

    private sealed class NotificationEntry
    {
        public NotificationEntry(NotificationForm form, Form owner, Action? onClose)
        {
            Form = form;
            Owner = owner;
            OnClose = onClose;
        }

        public NotificationForm Form { get; }

        public Form Owner { get; }

        public Action? OnClose { get; }

        public bool Closed { get; set; }

        public EventHandler? OwnerMoved { get; set; }

        public FormClosedEventHandler? OwnerClosed { get; set; }
    }

    /// <summary>当前是否有可见的 Tooltip。</summary>
    public static bool IsTooltipVisible => _tooltip is { Visible: true };

    /// <summary>当前是否有可见的下拉浮层。</summary>
    public static bool IsDropdownVisible => _dropdown is { Visible: true };

    /// <summary>当前是否有可见的 Popover 浮层。</summary>
    public static bool IsPopoverVisible => _popover is { Visible: true };

    internal static Form? ActivePopover => _popover;

    internal static Form? ActiveDropdown => _dropdown;

    /// <summary>当前可见的 Message 数量。</summary>
    public static int VisibleMessageCount => Messages.Count(m => !m.Closed && !m.Form.IsDisposed);

    /// <summary>当前可见的 Notification 数量。</summary>
    public static int VisibleNotificationCount => Notifications.Count(n => !n.Closed && !n.Form.IsDisposed);

    /// <summary>当前打开的 Dialog 数量。</summary>
    public static int ActiveDialogCount => Dialogs.Count;

    /// <summary>当前打开的 Drawer 数量。</summary>
    public static int ActiveDrawerCount => Drawers.Count;

    /// <summary>当前打开的图片预览层数量。</summary>
    public static int ActivePreviewCount => Previews.Count;

    /// <summary>当前是否有图片预览层处于打开状态。</summary>
    public static bool IsImagePreviewVisible => Previews.Exists(p => !p.IsDisposed && p.Visible);

    internal static ElMessageHandle ShowMessage(
        Control? ownerContext,
        string text,
        ElMessageType type,
        double duration,
        bool showClose,
        Action? onClose)
    {
        var owner = ResolveOwner(ownerContext);
        if (owner is null || !owner.IsHandleCreated || string.IsNullOrWhiteSpace(text))
        {
            return new ElMessageHandle(null);
        }

        var contextControl = ownerContext as Control ?? owner;
        var theme = ElWinThemeManager.ResolveFor(contextControl);
        var form = new MessageForm(theme, text, type, duration, showClose, owner.DeviceDpi);
        var entry = new MessageEntry(form, owner, onClose);
        entry.OwnerMoved = (_, _) => ReflowMessages(owner);
        entry.OwnerClosed = (_, _) => CloseMessage(entry);
        Messages.Add(entry);
        form.CloseRequested += (_, _) => CloseMessage(entry);
        owner.LocationChanged += entry.OwnerMoved;
        owner.Resize += entry.OwnerMoved;
        owner.FormClosed += entry.OwnerClosed;
        ReflowMessages(owner);
        form.Show(owner);
        ReflowMessages(owner);
        var handle = new ElMessageHandle(() => CloseMessage(entry));
        return handle;
    }

    internal static void CloseMessages(Form? owner = null)
    {
        for (var i = Messages.Count - 1; i >= 0; i--)
        {
            var entry = Messages[i];
            if (owner is not null && !ReferenceEquals(entry.Owner, owner))
            {
                continue;
            }

            CloseMessage(entry);
        }
    }

    private static void CloseMessage(MessageEntry entry)
    {
        if (entry.Closed)
        {
            return;
        }

        entry.Closed = true;
        Messages.Remove(entry);
        if (!entry.Owner.IsDisposed)
        {
            if (entry.OwnerMoved is not null)
            {
                entry.Owner.LocationChanged -= entry.OwnerMoved;
                entry.Owner.Resize -= entry.OwnerMoved;
            }

            if (entry.OwnerClosed is not null)
            {
                entry.Owner.FormClosed -= entry.OwnerClosed;
            }
        }

        if (!entry.Form.IsDisposed)
        {
            entry.Form.Hide();
            entry.Form.Dispose();
        }

        if (!entry.Owner.IsDisposed)
        {
            ReflowMessages(entry.Owner);
        }

        entry.OnClose?.Invoke();
    }

    private static void ReflowMessages(Form owner)
    {
        if (owner.IsDisposed)
        {
            return;
        }

        var ownerScreen = owner.RectangleToScreen(owner.ClientRectangle);
        var scale = owner.DeviceDpi <= 0 ? 1f : owner.DeviceDpi / 96f;
        var top = ownerScreen.Top + (int)Math.Round(20 * scale);
        foreach (var entry in Messages.Where(m => !m.Closed && ReferenceEquals(m.Owner, owner) && !m.Form.IsDisposed))
        {
            var x = ownerScreen.Left + (ownerScreen.Width - entry.Form.Width) / 2;
            entry.Form.Location = new Point(x, top);
            top += entry.Form.Height + (int)Math.Round(12 * scale);
        }
    }

    internal static ElNotificationHandle ShowNotification(
        Control? ownerContext,
        string title,
        string message,
        ElMessageType type,
        double duration,
        bool showClose,
        Action? onClose)
    {
        var owner = ResolveOwner(ownerContext);
        if (owner is null || !owner.IsHandleCreated || (string.IsNullOrWhiteSpace(title) && string.IsNullOrWhiteSpace(message)))
        {
            return new ElNotificationHandle(null);
        }

        var contextControl = ownerContext as Control ?? owner;
        var theme = ElWinThemeManager.ResolveFor(contextControl);
        var form = new NotificationForm(theme, title ?? string.Empty, message ?? string.Empty, type, duration, showClose, owner.DeviceDpi);
        var entry = new NotificationEntry(form, owner, onClose);
        entry.OwnerMoved = (_, _) => ReflowNotifications(owner);
        entry.OwnerClosed = (_, _) => CloseNotification(entry);
        Notifications.Add(entry);
        form.CloseRequested += (_, _) => CloseNotification(entry);
        owner.LocationChanged += entry.OwnerMoved;
        owner.Resize += entry.OwnerMoved;
        owner.FormClosed += entry.OwnerClosed;
        ReflowNotifications(owner);
        form.Show(owner);
        ReflowNotifications(owner);
        return new ElNotificationHandle(() => CloseNotification(entry));
    }

    internal static void CloseNotifications(Form? owner = null)
    {
        for (var i = Notifications.Count - 1; i >= 0; i--)
        {
            var entry = Notifications[i];
            if (owner is not null && !ReferenceEquals(entry.Owner, owner))
            {
                continue;
            }

            CloseNotification(entry);
        }
    }

    private static void CloseNotification(NotificationEntry entry)
    {
        if (entry.Closed)
        {
            return;
        }

        entry.Closed = true;
        Notifications.Remove(entry);
        if (!entry.Owner.IsDisposed)
        {
            if (entry.OwnerMoved is not null)
            {
                entry.Owner.LocationChanged -= entry.OwnerMoved;
                entry.Owner.Resize -= entry.OwnerMoved;
            }

            if (entry.OwnerClosed is not null)
            {
                entry.Owner.FormClosed -= entry.OwnerClosed;
            }
        }

        if (!entry.Form.IsDisposed)
        {
            entry.Form.Hide();
            entry.Form.Dispose();
        }

        if (!entry.Owner.IsDisposed)
        {
            ReflowNotifications(entry.Owner);
        }

        entry.OnClose?.Invoke();
    }

    private static void ReflowNotifications(Form owner)
    {
        if (owner.IsDisposed)
        {
            return;
        }

        var ownerScreen = owner.RectangleToScreen(owner.ClientRectangle);
        var scale = owner.DeviceDpi <= 0 ? 1f : owner.DeviceDpi / 96f;
        var top = ownerScreen.Top + (int)Math.Round(16 * scale);
        var right = ownerScreen.Right - (int)Math.Round(16 * scale);
        foreach (var entry in Notifications.Where(n => !n.Closed && ReferenceEquals(n.Owner, owner) && !n.Form.IsDisposed))
        {
            entry.Form.Location = new Point(right - entry.Form.Width, top);
            top += entry.Form.Height + (int)Math.Round(12 * scale);
        }
    }

    private static Form? ResolveOwner(Control? context)
    {
        if (context is Form form)
        {
            return form;
        }

        return context?.FindForm() ?? Form.ActiveForm;
    }

    /// <summary>在目标控件旁显示 Popover / Popconfirm 浮层；由 ElPopover 等组件调用。</summary>
    /// <param name="target">锚定目标控件。</param>
    /// <param name="content">浮层内容控件。</param>
    /// <param name="title">可选标题。</param>
    /// <param name="placement">首选方位，默认 <see cref="OverlayPlacement.Bottom"/>。</param>
    /// <param name="closed">浮层关闭（点击外部 / 目标窗口移动 / 程序关闭）时的回调。</param>
    /// <param name="closeOnOutsideClick">点击浮层与锚点之外是否自动关闭，默认 true。</param>
    /// <param name="effect">浮层外观主题，默认 <see cref="ElPopupEffect.Light"/>。</param>
    public static void ShowPopover(Control target, Control content, string? title = null, OverlayPlacement placement = OverlayPlacement.Bottom, Action? closed = null, bool closeOnOutsideClick = true, ElPopupEffect effect = ElPopupEffect.Light)
    {
        ElGuard.ThrowIfNull(target);
        ElGuard.ThrowIfNull(content);
        HidePopover();

        var owner = target.FindForm();
        if (owner is null || !owner.IsHandleCreated)
        {
            return;
        }

        var theme = ElWinThemeManager.ResolveFor(target);
        var form = new PopoverForm(theme, content, title, target.DeviceDpi, effect);
        form.Location = ComputePosition(target, form.Size, placement);

        _popover = form;
        _popoverTarget = target;
        _popoverOwner = owner;
        _popoverClosed = closed;
        _popoverCloseOnOutsideClick = closeOnOutsideClick;
        owner.Deactivate += OnOwnerDeactivated;
        owner.LocationChanged += OnOwnerMoved;
        owner.Resize += OnOwnerMoved;
        owner.FormClosed += OnPopoverOwnerClosed;
        UpdateMouseFilter();
        form.Show(owner);
    }

    internal static bool IsPointerInsidePopover(Point screenPoint) =>
        _popover is { Visible: true } && _popover.Bounds.Contains(screenPoint);

    /// <summary>隐藏当前 Popover 浮层并触发关闭回调。</summary>
    public static void HidePopover()
    {
        var form = _popover;
        var closed = _popoverClosed;
        var owner = _popoverOwner;
        if (owner is not null && !owner.IsDisposed)
        {
            owner.Deactivate -= OnOwnerDeactivated;
            owner.LocationChanged -= OnOwnerMoved;
            owner.Resize -= OnOwnerMoved;
            owner.FormClosed -= OnPopoverOwnerClosed;
        }

        _popover = null;
        _popoverTarget = null;
        _popoverOwner = null;
        _popoverClosed = null;
        _popoverCloseOnOutsideClick = true;
        UpdateMouseFilter();

        if (form is not null)
        {
            form.DetachContent();
            form.Hide();
            form.Dispose();
        }

        closed?.Invoke();
    }

    private static void UpdateMouseFilter()
    {
        var needed = (_dropdown is { Visible: true }) || (_popover is { Visible: true });
        if (needed && !_filterAttached)
        {
            Application.AddMessageFilter(MouseFilter);
            _filterAttached = true;
        }
        else if (!needed && _filterAttached)
        {
            Application.RemoveMessageFilter(MouseFilter);
            _filterAttached = false;
        }
    }

    /// <summary>在目标控件下方显示下拉浮层；由 <see cref="ElSelect"/> 等控件调用，业务控件不得自行创建 Form。</summary>
    /// <param name="target">锚定目标控件。</param>
    /// <param name="content">浮层内容控件，自动填满浮层。</param>
    /// <param name="width">浮层宽度（像素）；小于等于 0 时与目标同宽。</param>
    /// <param name="closed">浮层关闭（含点击外部 / Esc / 选中 / 程序关闭）时的回调。</param>
    public static void ShowDropdown(Control target, Control content, int width = 0, Action? closed = null)
    {
        ElGuard.ThrowIfNull(target);
        ElGuard.ThrowIfNull(content);
        HideDropdown();

        var owner = target.FindForm();
        if (owner is null || !owner.IsHandleCreated)
        {
            return;
        }

        var theme = ElWinThemeManager.ResolveFor(target);
        var actualWidth = width > 0 ? width : target.Width;
        var scale = target.DeviceDpi <= 0 ? 1f : target.DeviceDpi / 96f;
        var maxHeight = Math.Max(1, (int)Math.Round(320 * scale));
        var height = ElMath.Clamp(content.PreferredSize.Height, 1, maxHeight);
        var form = new DropdownForm(theme)
        {
            Size = new Size(Math.Max(1, actualWidth), height),
        };
        content.Dock = DockStyle.Fill;
        form.Controls.Add(content);
        form.Location = ComputePosition(target, form.Size, OverlayPlacement.BottomStart);

        _dropdown = form;
        _dropdownTarget = target;
        _dropdownOwner = owner;
        _dropdownClosed = closed;
        owner.Deactivate += OnOwnerDeactivated;
        owner.LocationChanged += OnOwnerMoved;
        owner.Resize += OnOwnerMoved;
        owner.FormClosed += OnDropdownOwnerClosed;
        UpdateMouseFilter();
        form.Show(owner);
    }

    /// <summary>隐藏当前下拉浮层并触发关闭回调。</summary>
    public static void HideDropdown()
    {
        var form = _dropdown;
        var closed = _dropdownClosed;
        var owner = _dropdownOwner;
        if (owner is not null && !owner.IsDisposed)
        {
            owner.Deactivate -= OnOwnerDeactivated;
            owner.LocationChanged -= OnOwnerMoved;
            owner.Resize -= OnOwnerMoved;
            owner.FormClosed -= OnDropdownOwnerClosed;
        }

        _dropdown = null;
        _dropdownTarget = null;
        _dropdownOwner = null;
        _dropdownClosed = null;
        UpdateMouseFilter();

        if (form is not null)
        {
            var content = form.Controls.Count > 0 ? form.Controls[0] : null;
            form.Hide();
            if (content is not null)
            {
                form.Controls.Remove(content);
            }

            form.Dispose();
        }

        closed?.Invoke();
    }

    private static void OnOwnerDeactivated(object? sender, EventArgs e)
    {
        HideDropdown();
        HidePopover();
    }

    private static void OnOwnerMoved(object? sender, EventArgs e)
    {
        HideDropdown();
        HidePopover();
    }

    private static void OnDropdownOwnerClosed(object? sender, FormClosedEventArgs e) => HideDropdown();

    private static void OnPopoverOwnerClosed(object? sender, FormClosedEventArgs e) => HidePopover();

    private static void OnTooltipOwnerClosed(object? sender, FormClosedEventArgs e)
    {
        if (sender is Form owner)
        {
            owner.FormClosed -= OnTooltipOwnerClosed;
        }

        _tooltipOwner = null;
        var tooltip = _tooltip;
        _tooltip = null;
        if (tooltip is not null && !tooltip.IsDisposed)
        {
            tooltip.Hide();
            tooltip.Dispose();
        }
    }

    private static bool IsInsideTarget(Control target, Point screenPoint)
    {
        if (target.IsDisposed || !target.IsHandleCreated)
        {
            return false;
        }

        return target.RectangleToScreen(target.ClientRectangle).Contains(screenPoint);
    }

    private sealed class DropdownMessageFilter : IMessageFilter
    {
        private const int WmNonClientLButtonDown = 0x00A1;
        private const int WmLButtonDown = 0x0201;
        private const int WmRButtonDown = 0x0204;

        [System.Runtime.InteropServices.DllImport("user32.dll", SetLastError = true)]
        private static extern bool GetCursorPos(out Point point);

        public bool PreFilterMessage(ref Message m)
        {
            if (m.Msg is not (WmLButtonDown or WmRButtonDown or WmNonClientLButtonDown))
            {
                return false;
            }

            if (!GetCursorPos(out var cursor))
            {
                return false;
            }

            if (_dropdown is { Visible: true } &&
                !_dropdown.Bounds.Contains(cursor) &&
                !(_dropdownTarget is not null && IsInsideTarget(_dropdownTarget, cursor)))
            {
                HideDropdown();
            }

            if (_popover is { Visible: true } && _popoverCloseOnOutsideClick &&
                !_popover.Bounds.Contains(cursor) &&
                !(_popoverTarget is not null && IsInsideTarget(_popoverTarget, cursor)))
            {
                HidePopover();
            }

            return false;
        }
    }

    /// <summary>在目标控件旁显示 Tooltip；已显示时复用同一宿主并更新文本与位置。</summary>
    /// <param name="target">目标控件。</param>
    /// <param name="text">提示文本。</param>
    /// <param name="placement">首选方位，默认 <see cref="OverlayPlacement.Top"/>。</param>
    /// <param name="effect">浮层外观主题，默认 <see cref="ElPopupEffect.Dark"/>。</param>
    public static void ShowTooltip(Control target, string text, OverlayPlacement placement = OverlayPlacement.Top, ElPopupEffect effect = ElPopupEffect.Dark)
    {
        ElGuard.ThrowIfNull(target);
        if (string.IsNullOrWhiteSpace(text))
        {
            HideTooltip();
            return;
        }

        var owner = target.FindForm();
        if (owner is null || !owner.IsHandleCreated)
        {
            return;
        }

        var theme = ElWinThemeManager.ResolveFor(target);
        var size = TooltipForm.Measure(text, theme, target.DeviceDpi);
        if (_tooltip is null || _tooltip.IsDisposed)
        {
            _tooltip = new TooltipForm();
        }

        if (!ReferenceEquals(_tooltipOwner, owner))
        {
            if (_tooltipOwner is not null && !_tooltipOwner.IsDisposed)
            {
                _tooltipOwner.FormClosed -= OnTooltipOwnerClosed;
            }

            _tooltipOwner = owner;
            owner.FormClosed += OnTooltipOwnerClosed;
        }

        _tooltip.Apply(text, theme, target.DeviceDpi, effect);
        _tooltip.Location = ComputePosition(target, size, placement);
        if (!_tooltip.Visible)
        {
            _tooltip.Show(owner);
        }
        else
        {
            _tooltip.Location = ComputePosition(target, size, placement);
            _tooltip.Invalidate();
        }
    }

    /// <summary>隐藏当前 Tooltip。</summary>
    public static void HideTooltip()
    {
        if (_tooltipOwner is not null && !_tooltipOwner.IsDisposed)
        {
            _tooltipOwner.FormClosed -= OnTooltipOwnerClosed;
        }

        _tooltipOwner = null;
        if (_tooltip is { Visible: true } && !_tooltip.IsDisposed)
        {
            _tooltip.Hide();
        }
    }

    /// <summary>显示模态 Dialog，阻塞直到关闭并返回结果。</summary>
    /// <param name="owner">父窗口。</param>
    /// <param name="options">Dialog 配置。</param>
    /// <returns>点击确定返回 true，取消 / 关闭 / Esc 返回 false。</returns>
    public static bool ShowDialog(Form owner, ElDialogOptions options)
    {
        ElGuard.ThrowIfNull(owner);
        ElGuard.ThrowIfNull(options);

        var form = new DialogForm(options) { IsModal = true };
        Dialogs.Add(form);
        try
        {
            var result = form.ShowDialog(owner);
            return result == DialogResult.OK;
        }
        finally
        {
            Dialogs.Remove(form);
            form.Dispose();
        }
    }

    /// <summary>显示模态 Drawer，阻塞直到关闭并返回结果。</summary>
    /// <param name="owner">父窗口。</param>
    /// <param name="options">Drawer 配置。</param>
    /// <returns>确认返回 true，关闭 / Esc / 取消返回 false。</returns>
    public static bool ShowDrawer(Form owner, ElDrawerOptions options)
    {
        ElGuard.ThrowIfNull(owner);
        ElGuard.ThrowIfNull(options);

        var form = new DrawerForm(options) { IsModal = true };
        Drawers.Add(form);
        try
        {
            var result = form.ShowDialog(owner);
            return result == DialogResult.OK;
        }
        finally
        {
            Drawers.Remove(form);
            form.Dispose();
        }
    }

    /// <summary>在所属窗口内打开图片预览层；由 <see cref="ElImage.Preview"/> 调用。</summary>
    /// <param name="context">用于解析所属窗口的控件（通常是 <see cref="ElImage"/> 自身）。</param>
    /// <param name="source">当前图片路径。</param>
    /// <param name="sources">多图预览集合；为空时只预览 <paramref name="source"/>。</param>
    /// <param name="initialIndex">初始索引。</param>
    /// <param name="infinite">是否循环翻页。</param>
    /// <param name="zoomRate">每次缩放倍率。</param>
    /// <param name="minScale">最小缩放比例。</param>
    /// <param name="maxScale">最大缩放比例。</param>
    /// <param name="hideOnClickModal">点击遮罩是否关闭。</param>
    /// <returns>预览层是否成功打开。</returns>
    internal static bool ShowImagePreview(
        Control context,
        string source,
        IList<string>? sources,
        int initialIndex,
        bool infinite,
        double zoomRate,
        double minScale,
        double maxScale,
        bool hideOnClickModal)
    {
        if (string.IsNullOrWhiteSpace(source))
        {
            return false;
        }

        var owner = ResolveOwner(context);
        if (owner is null || !owner.IsHandleCreated)
        {
            return false;
        }

        var form = new ImagePreviewForm(source, sources, initialIndex, infinite, zoomRate, minScale, maxScale, hideOnClickModal, owner.DeviceDpi);
        Previews.Add(form);
        form.CloseRequested += (_, _) => ClosePreview(form);
        form.FormClosed += OnPreviewFormClosed;
        try
        {
            form.Show(owner);
            return true;
        }
        catch (Exception)
        {
            ClosePreview(form);
            return false;
        }
    }

    /// <summary>关闭当前最上层的图片预览层。</summary>
    /// <returns>是否确实关闭了一层。</returns>
    public static bool HideImagePreview()
    {
        if (Previews.Count == 0)
        {
            return false;
        }

        ClosePreview(Previews[^1]);
        return true;
    }

    private static void OnPreviewFormClosed(object? sender, FormClosedEventArgs e)
    {
        if (sender is ImagePreviewForm form)
        {
            Previews.Remove(form);
        }
    }

    private static void ClosePreview(ImagePreviewForm form)
    {
        if (Previews.Remove(form) && !form.IsDisposed)
        {
            form.Close();
        }

        if (!form.IsDisposed)
        {
            form.Dispose();
        }
    }

    internal static bool CloseTopDrawer(bool result)    {
        if (Drawers.Count == 0)
        {
            return false;
        }

        var form = Drawers[^1];
        if (form.IsDisposed)
        {
            Drawers.RemoveAt(Drawers.Count - 1);
            return false;
        }

        form.CloseWith(result);
        return true;
    }

    internal static bool CloseTopDialog(bool result)
    {
        if (Dialogs.Count == 0)
        {
            return false;
        }

        var form = Dialogs[^1];
        if (form.IsDisposed)
        {
            Dialogs.RemoveAt(Dialogs.Count - 1);
            return false;
        }

        form.CloseWith(result);
        return true;
    }

    /// <summary>关闭全部浮层（用于窗口关闭或测试清理）。</summary>
    public static void CloseAll()
    {
        HideTooltip();
        HideDropdown();
        HidePopover();
        CloseMessages();
        CloseNotifications();
        for (var i = Previews.Count - 1; i >= 0; i--)
        {
            ClosePreview(Previews[i]);
        }
        for (var i = Dialogs.Count - 1; i >= 0; i--)
        {
            var form = Dialogs[i];
            if (!form.IsDisposed)
            {
                form.CloseWith(false);
            }
        }

        for (var i = Drawers.Count - 1; i >= 0; i--)
        {
            var form = Drawers[i];
            if (!form.IsDisposed)
            {
                form.CloseWith(false);
            }
        }
    }

    internal static Point ComputePosition(Control target, Size size, OverlayPlacement placement)
    {
        var targetScreen = target.RectangleToScreen(target.ClientRectangle);
        var screen = Screen.FromControl(target).WorkingArea;
        const int gap = 8;

        var x = targetScreen.Left + (targetScreen.Width - size.Width) / 2;
        var y = targetScreen.Top - size.Height - gap;
        var preferBottom = false;

        switch (placement)
        {
            case OverlayPlacement.Bottom:
                y = targetScreen.Bottom + gap;
                preferBottom = true;
                break;
            case OverlayPlacement.BottomStart:
                x = targetScreen.Left;
                y = targetScreen.Bottom + gap;
                preferBottom = true;
                break;
            case OverlayPlacement.BottomEnd:
                x = targetScreen.Right - size.Width;
                y = targetScreen.Bottom + gap;
                preferBottom = true;
                break;
            case OverlayPlacement.TopStart:
                x = targetScreen.Left;
                y = targetScreen.Top - size.Height - gap;
                break;
            case OverlayPlacement.TopEnd:
                x = targetScreen.Right - size.Width;
                y = targetScreen.Top - size.Height - gap;
                break;
            case OverlayPlacement.Left:
            case OverlayPlacement.LeftStart:
            case OverlayPlacement.LeftEnd:
                x = targetScreen.Left - size.Width - gap;
                y = placement == OverlayPlacement.LeftStart
                    ? targetScreen.Top
                    : placement == OverlayPlacement.LeftEnd
                        ? targetScreen.Bottom - size.Height
                        : targetScreen.Top + (targetScreen.Height - size.Height) / 2;
                break;
            case OverlayPlacement.Right:
            case OverlayPlacement.RightStart:
            case OverlayPlacement.RightEnd:
                x = targetScreen.Right + gap;
                y = placement == OverlayPlacement.RightStart
                    ? targetScreen.Top
                    : placement == OverlayPlacement.RightEnd
                        ? targetScreen.Bottom - size.Height
                        : targetScreen.Top + (targetScreen.Height - size.Height) / 2;
                break;
        }

        if (placement is OverlayPlacement.Top or OverlayPlacement.TopStart or OverlayPlacement.TopEnd)
        {
            if (y < screen.Top)
            {
                y = targetScreen.Bottom + gap;
                preferBottom = true;
            }
        }
        else if (preferBottom && y + size.Height > screen.Bottom)
        {
            y = targetScreen.Top - size.Height - gap;
        }

        x = ElMath.Clamp(x, screen.Left, Math.Max(screen.Left, screen.Right - size.Width));
        y = ElMath.Clamp(y, screen.Top, Math.Max(screen.Top, screen.Bottom - size.Height));
        return new Point(x, y);
    }
}
