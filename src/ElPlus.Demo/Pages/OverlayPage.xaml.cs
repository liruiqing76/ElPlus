using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using ElPlus;
using ElPlus.Icons;

namespace ElPlus.Demo.Pages;

public partial class OverlayPage : UserControl
{
    private readonly Dictionary<OverlayPlacement, Button> _buttons = new();
    private readonly HashSet<OverlayHandle> _openHandles = new();

    public OverlayPage()
    {
        InitializeComponent();
        BuildPlacementGrid();
        Loaded += (_, _) => UpdateCount();
        Unloaded += (_, _) =>
        {
            // 离开页面时关闭本页打开的浮层，避免浮层挂在已不在可视树的按钮上
            foreach (var handle in _openHandles.ToArray())
            {
                handle.Close();
            }
        };
    }

    private void BuildPlacementGrid()
    {
        for (var i = 0; i < 5; i++)
        {
            PlacementGrid.RowDefinitions.Add(new RowDefinition
            {
                Height = i is 0 or 4 ? new GridLength(48) : new GridLength(1, GridUnitType.Star),
            });
            PlacementGrid.ColumnDefinitions.Add(new ColumnDefinition
            {
                Width = i is 0 or 4 ? new GridLength(94) : new GridLength(1, GridUnitType.Star),
            });
        }

        var layout = new (OverlayPlacement Placement, int Row, int Column)[]
        {
            (OverlayPlacement.TopStart, 0, 1), (OverlayPlacement.Top, 0, 2), (OverlayPlacement.TopEnd, 0, 3),
            (OverlayPlacement.LeftStart, 1, 0), (OverlayPlacement.Left, 2, 0), (OverlayPlacement.LeftEnd, 3, 0),
            (OverlayPlacement.RightStart, 1, 4), (OverlayPlacement.Right, 2, 4), (OverlayPlacement.RightEnd, 3, 4),
            (OverlayPlacement.BottomStart, 4, 1), (OverlayPlacement.Bottom, 4, 2), (OverlayPlacement.BottomEnd, 4, 3),
        };

        var buttonStyle = (Style)FindResource("DemoButtonStyle");
        var mono = (FontFamily)FindResource("ElFontFamilyMono");
        foreach (var (placement, row, column) in layout)
        {
            var button = new Button
            {
                Style = buttonStyle,
                Content = ToKebab(placement),
                FontFamily = mono,
                FontSize = 12,
                Padding = new Thickness(8, 5, 8, 5),
                MinWidth = 78,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                ToolTip = $"placement: {ToKebab(placement)}",
            };
            button.Click += (_, _) => OpenFor(placement, button);
            Grid.SetRow(button, row);
            Grid.SetColumn(button, column);
            _buttons[placement] = button;
            PlacementGrid.Children.Add(button);
        }

        // 中央锚点
        var anchor = new Border
        {
            CornerRadius = new CornerRadius(12),
            BorderThickness = new Thickness(1),
            Padding = new Thickness(28, 16, 28, 16),
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
        };
        anchor.SetResourceReference(Border.BackgroundProperty, "ElBrushPrimaryLight9");
        anchor.SetResourceReference(Border.BorderBrushProperty, "ElBrushPrimaryLight7");

        var icon = new ElIcon { Data = ElIcons.Aim, IconSize = 22, HorizontalAlignment = HorizontalAlignment.Center };
        icon.SetResourceReference(Control.ForegroundProperty, "ElBrushPrimary");

        var title = new TextBlock
        {
            Text = "锚点元素 Anchor",
            FontSize = 13,
            FontWeight = FontWeights.SemiBold,
            Margin = new Thickness(0, 8, 0, 0),
            HorizontalAlignment = HorizontalAlignment.Center,
        };
        title.SetResourceReference(TextBlock.ForegroundProperty, "ElBrushPrimary");

        var hint = new TextBlock
        {
            Text = "OverlayManager.Show(target, content, options)",
            FontFamily = mono,
            FontSize = 11,
            Margin = new Thickness(0, 5, 0, 0),
            HorizontalAlignment = HorizontalAlignment.Center,
        };
        hint.SetResourceReference(TextBlock.ForegroundProperty, "ElBrushTextSecondary");

        var anchorStack = new StackPanel();
        anchorStack.Children.Add(icon);
        anchorStack.Children.Add(title);
        anchorStack.Children.Add(hint);
        anchor.Child = anchorStack;

        Grid.SetRow(anchor, 1);
        Grid.SetColumn(anchor, 1);
        Grid.SetRowSpan(anchor, 3);
        Grid.SetColumnSpan(anchor, 3);
        PlacementGrid.Children.Add(anchor);
    }

    /// <summary>供截图脚本调用：按方位名（如 "top-start"）打开对应演示浮层。</summary>
    public void ShowPlacementDemo(string kebab)
    {
        foreach (var (placement, button) in _buttons)
        {
            if (ToKebab(placement) == kebab)
            {
                OpenFor(placement, button);
                return;
            }
        }
    }

    private void OpenFor(OverlayPlacement placement, Button target)
    {
        var options = new OverlayOptions
        {
            Placement = placement,
            Offset = 10,
            Flip = FlipCheck.IsChecked == true,
            DismissOnClickOutside = ClickOutsideCheck.IsChecked == true,
            DismissOnEscape = EscapeCheck.IsChecked == true,
        };

        var preferred = ToKebab(placement);

        var title = new TextBlock { Text = "ElPlus 浮层", FontSize = 13, FontWeight = FontWeights.SemiBold };
        title.SetResourceReference(TextBlock.ForegroundProperty, "ElBrushTextPrimary");

        var body = new TextBlock { Text = $"首选 {preferred}", FontSize = 12, Margin = new Thickness(0, 4, 0, 0) };
        body.SetResourceReference(TextBlock.ForegroundProperty, "ElBrushTextSecondary");

        var stack = new StackPanel();
        stack.Children.Add(title);
        stack.Children.Add(body);

        // 最小宽度 270：让最左侧按钮的 left-start 在视口内放不下而触发翻转，便于在演示页直观看到效果
        var surface = new Border { MinWidth = 270, Child = stack };
        surface.Style = Application.Current?.TryFindResource("ElPopupSurface") as Style;

        // 布局完成后回读真实落点，直观验证「翻转」是否发生
        surface.LayoutUpdated += (_, _) =>
        {
            if (surface.ActualWidth <= 0)
            {
                return;
            }

            // 浮层在 AdornerLayer 里，是页面内容的兄弟节点；公共坐标根取 AdornerDecorator
            var root = FindDecorator(surface);
            if (root is null)
            {
                return;
            }

            try
            {
                var popupRect = surface.TransformToAncestor(root).TransformBounds(new Rect(0, 0, surface.ActualWidth, surface.ActualHeight));
                var anchorRect = target.TransformToAncestor(root).TransformBounds(new Rect(0, 0, target.ActualWidth, target.ActualHeight));
                var side = DescribeSide(popupRect, anchorRect);
                if (side is null)
                {
                    return;
                }

                var flipped = !preferred.StartsWith(side, StringComparison.Ordinal);
                var text = $"首选 {preferred} · 实际 {side}{(flipped ? "（已翻转）" : string.Empty)}";
                if (body.Text != text)
                {
                    body.Text = text;
                }
            }
            catch (InvalidOperationException)
            {
                // 浮层正在关闭，目标已脱离可视树
            }
        };

        var handle = OverlayManager.Show(target, surface, options);
        Track(handle);
    }

    private void OnModalClick(object sender, RoutedEventArgs e) => OpenModal();

    /// <summary>打开模态浮层演示（供截图脚本调用）。</summary>
    public void OpenModal()
    {
        var title = new TextBlock { Text = "确认删除这条记录？", FontSize = 14, FontWeight = FontWeights.SemiBold };
        title.SetResourceReference(TextBlock.ForegroundProperty, "ElBrushTextPrimary");

        var desc = new TextBlock
        {
            Text = "Modal = true：遮罩铺满窗口并阻断下层点击；点击遮罩、按 Esc 或下方按钮都会关闭。",
            FontSize = 12.5,
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(0, 8, 0, 0),
        };
        desc.SetResourceReference(TextBlock.ForegroundProperty, "ElBrushTextSecondary");

        var cancel = new Button
        {
            Content = "取消",
            Style = (Style)FindResource("DemoButtonStyle"),
            Margin = new Thickness(0, 0, 8, 0),
            MinWidth = 64,
        };
        var confirm = new Button
        {
            Content = "确定",
            Style = (Style)FindResource("PrimaryButtonStyle"),
            MinWidth = 64,
        };
        var buttons = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Right,
            Margin = new Thickness(0, 16, 0, 0),
        };
        buttons.Children.Add(cancel);
        buttons.Children.Add(confirm);

        var stack = new StackPanel { Width = 320 };
        stack.Children.Add(title);
        stack.Children.Add(desc);
        stack.Children.Add(buttons);

        var surface = new Border { Child = stack, Padding = new Thickness(20, 18, 20, 16) };
        surface.Style = Application.Current?.TryFindResource("ElPopupSurface") as Style;

        OverlayHandle? handle = null;
        cancel.Click += (_, _) => handle?.Close();
        confirm.Click += (_, _) => handle?.Close();

        handle = OverlayManager.Show(ModalButton, surface, new OverlayOptions
        {
            Placement = OverlayPlacement.Bottom,
            Offset = 12,
            Modal = true,
            Flip = true,
        });
        Track(handle);
    }

    private void Track(OverlayHandle handle)
    {
        _openHandles.Add(handle);
        handle.Closed += (_, _) =>
        {
            _openHandles.Remove(handle);
            UpdateCount();
        };
        UpdateCount();
    }

    private void UpdateCount()
    {
        var window = Window.GetWindow(this);
        var count = window is null ? _openHandles.Count : OverlayManager.GetOpenCount(window);
        OpenCountText.Text = $"当前打开 {count} 个浮层";
    }

    private static System.Windows.Documents.AdornerDecorator? FindDecorator(DependencyObject node)
    {
        var current = node;
        while (current is not null)
        {
            if (current is System.Windows.Documents.AdornerDecorator decorator)
            {
                return decorator;
            }

            current = VisualTreeHelper.GetParent(current);
        }

        return null;
    }

    private static string? DescribeSide(Rect popup, Rect anchor)
    {
        if (popup.Bottom <= anchor.Top + 2)
        {
            return "top";
        }

        if (popup.Top >= anchor.Bottom - 2)
        {
            return "bottom";
        }

        if (popup.Right <= anchor.Left + 2)
        {
            return "left";
        }

        if (popup.Left >= anchor.Right - 2)
        {
            return "right";
        }

        return null;
    }

    private static string ToKebab(OverlayPlacement placement)
    {
        var name = placement.ToString();
        var builder = new System.Text.StringBuilder(name.Length + 3);
        for (var i = 0; i < name.Length; i++)
        {
            var c = name[i];
            if (char.IsUpper(c) && i > 0)
            {
                builder.Append('-');
            }

            builder.Append(char.ToLowerInvariant(c));
        }

        return builder.ToString();
    }
}
