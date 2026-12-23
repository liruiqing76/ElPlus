using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace ElPlus.Tests;

public class ElStatisticTests
{
    [Fact]
    public void FormatValue_Number_ShouldApplyPrecisionAndGroupSeparator()
    {
        Assert.Equal("1,234,567", ElStatistic.FormatValue(1234567, null, ","));
        Assert.Equal("1,234,567.00", ElStatistic.FormatValue(1234567, 2, ","));
        Assert.Equal("1234567", ElStatistic.FormatValue(1234567, null, ""));
        Assert.Equal("1 234.50", ElStatistic.FormatValue(1234.5, 2, " "));
        Assert.Equal("1,235", ElStatistic.FormatValue(1234.5, 0, ","));
        Assert.Equal("1,234.5", ElStatistic.FormatValue(1234.5, null, ","));
    }

    [Fact]
    public void FormatValue_StringAndNull_ShouldPassThrough()
    {
        Assert.Equal("", ElStatistic.FormatValue(null, 2, ","));
        Assert.Equal("N/A", ElStatistic.FormatValue("N/A", 2, ","));
    }

    [Fact]
    public void FormatValue_DateTime_ShouldUseFormat()
    {
        var date = new DateTime(2026, 3, 15, 8, 30, 0);
        Assert.Equal("2026-03-15", ElStatistic.FormatValue(date, null, null, "yyyy-MM-dd"));
        Assert.Equal("2026-03-15 08:30:00", ElStatistic.FormatValue(date, null, null));
    }

    [Fact]
    public void FormattedValue_ShouldUpdate_WhenInputsChange()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var statistic = new ElStatistic { Value = 1234.5, Precision = 1, GroupSeparator = "," };
            Assert.Equal("1,234.5", statistic.FormattedValue);
            statistic.Precision = 2;
            Assert.Equal("1,234.50", statistic.FormattedValue);
            statistic.Value = 9876;
            Assert.Equal("9,876.00", statistic.FormattedValue);
        });
    }

    [Fact]
    public void Template_ShouldLoad_AndShowTitleAndSuffix()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var statistic = new ElStatistic { Title = "用户数", Value = 1024, Prefix = "≈", Suffix = "人" };
            var window = Wpf.ShowOffscreen(statistic, 300, 120);
            try
            {
                Wpf.DoEvents();
                var texts = M4TestUtil.FindDescendants<TextBlock>(statistic);
                var title = texts.FirstOrDefault(t => t.Text == "用户数");
                var value = texts.FirstOrDefault(t => t.Text == "1,024");
                var prefix = texts.FirstOrDefault(t => t.Text == "≈");
                var suffix = texts.FirstOrDefault(t => t.Text == "人");
                Assert.NotNull(title);
                Assert.NotNull(value);
                Assert.NotNull(prefix);
                Assert.NotNull(suffix);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }
}

public class ElTimelineTests
{
    [Fact]
    public void Template_ShouldLoad_AndMarkLastItem()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var timeline = new ElTimeline();
            var first = new ElTimelineItem { Timestamp = "2026-03-01", Content = "第一步" };
            var second = new ElTimelineItem { Timestamp = "2026-03-02", Content = "第二步", Type = ElTimelineItemType.Success };
            timeline.Items.Add(first);
            timeline.Items.Add(second);
            var window = Wpf.ShowOffscreen(timeline, 500, 200);
            try
            {
                Wpf.DoEvents();
                Assert.False(first.IsLast);
                Assert.True(second.IsLast);

                var third = new ElTimelineItem { Content = "第三步", Hollow = true };
                timeline.Items.Add(third);
                Wpf.DoEvents();
                Assert.False(second.IsLast);
                Assert.True(third.IsLast);

                var text = M4TestUtil.FindDescendants<TextBlock>(timeline).FirstOrDefault(t => t.Text == "第一步");
                Assert.NotNull(text);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }
}

public class ElDescriptionsTests
{
    [Fact]
    public void Template_ShouldLoad_AndArrangeItemsByColumnAndSpan()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var descriptions = new ElDescriptions { Column = 2, Border = true };
            descriptions.Items.Add(new ElDescriptionsItem { Label = "姓名", Content = "张三" });
            descriptions.Items.Add(new ElDescriptionsItem { Label = "电话", Content = "13800000000" });
            descriptions.Items.Add(new ElDescriptionsItem { Label = "备注", Content = "跨两列", Span = 2 });
            var window = Wpf.ShowOffscreen(descriptions, 600, 240);
            try
            {
                Wpf.DoEvents();
                var panel = M4TestUtil.FindDescendant<ElDescriptionsPanel>(descriptions);
                Assert.NotNull(panel);
                Assert.Equal(3, panel!.Children.Count);
                var first = (FrameworkElement)panel.Children[0];
                var third = (FrameworkElement)panel.Children[2];
                Assert.Equal(panel.ActualWidth / 2, first.ActualWidth, 1);
                Assert.Equal(panel.ActualWidth, third.ActualWidth, 1);
                Assert.True(third.ActualHeight > 0);

                var label = M4TestUtil.FindDescendants<TextBlock>(descriptions).FirstOrDefault(t => t.Text == "姓名");
                Assert.NotNull(label);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void ColumnChange_ShouldRelayout()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var descriptions = new ElDescriptions { Column = 2 };
            for (var i = 0; i < 4; i++)
            {
                descriptions.Items.Add(new ElDescriptionsItem { Label = $"L{i}", Content = $"C{i}" });
            }

            var window = Wpf.ShowOffscreen(descriptions, 600, 240);
            try
            {
                Wpf.DoEvents();
                var panel = M4TestUtil.FindDescendant<ElDescriptionsPanel>(descriptions)!;
                Assert.Equal(panel.ActualWidth / 2, ((FrameworkElement)panel.Children[0]).ActualWidth, 1);

                descriptions.Column = 4;
                Wpf.DoEvents();
                Assert.Equal(panel.ActualWidth / 4, ((FrameworkElement)panel.Children[0]).ActualWidth, 1);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }
}

public class ElCollapseTests
{
    [Fact]
    public void ToggleItem_ShouldExpandAndCollapse_AndRaiseEvent()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var collapse = new ElCollapse();
            var a = new ElCollapseItem { Header = "A", Content = "内容A", Name = "a" };
            var b = new ElCollapseItem { Header = "B", Content = "内容B", Name = "b" };
            collapse.Items.Add(a);
            collapse.Items.Add(b);
            var events = new List<ElCollapseExpandedEventArgs>();
            collapse.ExpandedChanged += (_, e) => events.Add(e);
            var window = Wpf.ShowOffscreen(collapse, 400, 200);
            try
            {
                Wpf.DoEvents();
                collapse.ToggleItem(a);
                Assert.True(a.IsExpanded);
                Assert.Contains("a", collapse.ExpandedNames);
                Assert.Single(events);

                collapse.ToggleItem(b);
                Assert.True(b.IsExpanded);
                Assert.Equal(2, collapse.ExpandedNames.Count);

                collapse.ToggleItem(a);
                Assert.False(a.IsExpanded);
                Assert.Equal(new[] { "b" }, collapse.ExpandedNames);
                Assert.Equal(3, events.Count);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void Accordion_ShouldCollapseOthers()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var collapse = new ElCollapse { Accordion = true };
            var a = new ElCollapseItem { Header = "A", Name = "a" };
            var b = new ElCollapseItem { Header = "B", Name = "b" };
            collapse.Items.Add(a);
            collapse.Items.Add(b);
            var window = Wpf.ShowOffscreen(collapse, 400, 200);
            try
            {
                collapse.Expand("a");
                Assert.True(a.IsExpanded);
                collapse.Expand("b");
                Assert.False(a.IsExpanded);
                Assert.True(b.IsExpanded);
                Assert.Equal(new[] { "b" }, collapse.ExpandedNames);

                Assert.True(collapse.Collapse("b"));
                Assert.False(b.IsExpanded);
                Assert.Empty(collapse.ExpandedNames);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void DisabledItem_ShouldIgnoreToggle()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var collapse = new ElCollapse();
            var item = new ElCollapseItem { Header = "禁用", IsDisabled = true, Name = "x" };
            collapse.Items.Add(item);
            collapse.ToggleItem(item);
            Assert.False(item.IsExpanded);
        });
    }

    [Fact]
    public void Template_ShouldLoad_AndShowContentWhenExpanded()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var collapse = new ElCollapse();
            var item = new ElCollapseItem { Header = "标题", Content = "正文内容", Name = "1" };
            collapse.Items.Add(item);
            var window = Wpf.ShowOffscreen(collapse, 400, 200);
            try
            {
                Wpf.DoEvents();
                var elements = M4TestUtil.FindDescendants<FrameworkElement>(collapse);
                var header = elements.FirstOrDefault(e => e.Name == "CollapseHeader");
                Assert.NotNull(header);
                var content = elements.FirstOrDefault(e => e.Name == "CollapseContent");
                Assert.NotNull(content);
                Assert.Equal(Visibility.Collapsed, content!.Visibility);

                collapse.ToggleItem(item);
                Wpf.DoEvents();
                Assert.Equal(Visibility.Visible, content.Visibility);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }
}

public class ElImageTests
{
    private static ImageSource CreateSource()
    {
        var group = new DrawingGroup();
        group.Children.Add(new GeometryDrawing(Brushes.SteelBlue, null, new RectangleGeometry(new Rect(0, 0, 10, 10))));
        return new DrawingImage(group);
    }

    [Fact]
    public void Defaults_ShouldBeExpected()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var image = new ElImage();
            Assert.Null(image.Source);
            Assert.True(image.Previewable);
            Assert.Equal(ElImageFit.Fill, image.Fit);
            Assert.Equal("加载失败", image.ErrorText);
            Assert.False(image.HasError);
        });
    }

    [Fact]
    public void Template_ShouldShowPlaceholderWithoutSource_AndImageWithSource()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var control = new ElImage();
            var window = Wpf.ShowOffscreen(control, 200, 150);
            try
            {
                Wpf.DoEvents();
                var placeholder = Assert.IsAssignableFrom<FrameworkElement>(control.Template.FindName(ElImage.PartPlaceholder, control));
                var image = Assert.IsType<Image>(control.Template.FindName(ElImage.PartImage, control));
                Assert.Equal(Visibility.Visible, placeholder.Visibility);
                Assert.Equal(Visibility.Collapsed, image.Visibility);

                control.Source = CreateSource();
                Wpf.DoEvents();
                Assert.Equal(Visibility.Collapsed, placeholder.Visibility);
                Assert.Equal(Visibility.Visible, image.Visibility);
                Assert.Same(control.Source, image.Source);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void Fit_ShouldMapToStretch()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var control = new ElImage { Fit = ElImageFit.Cover };
            var window = Wpf.ShowOffscreen(control, 200, 150);
            try
            {
                Wpf.DoEvents();
                var image = Assert.IsType<Image>(control.Template.FindName(ElImage.PartImage, control));
                Assert.Equal(Stretch.UniformToFill, image.Stretch);
                control.Fit = ElImageFit.Contain;
                Assert.Equal(Stretch.Uniform, image.Stretch);
                control.Fit = ElImageFit.None;
                Assert.Equal(Stretch.None, image.Stretch);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void ClickPreview_ShouldOpenOverlay_AndCloseButtonClosesIt()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var control = new ElImage { Source = CreateSource() };
            var window = Wpf.ShowOffscreen(control, 200, 150);
            try
            {
                Wpf.DoEvents();
                var root = Assert.IsType<Border>(control.Template.FindName(ElImage.PartRoot, control));
                root.RaiseEvent(new System.Windows.Input.MouseButtonEventArgs(
                    System.Windows.Input.Mouse.PrimaryDevice, 0, System.Windows.Input.MouseButton.Left)
                {
                    RoutedEvent = UIElement.MouseLeftButtonUpEvent,
                });
                Wpf.DoEvents();
                Assert.Equal(1, OverlayManager.GetOpenCount(window));

                OverlayManager.CloseAll(window);
                Wpf.DoEvents();
                Assert.Equal(0, OverlayManager.GetOpenCount(window));
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void PreviewableFalse_ShouldNotOpenOverlay()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var control = new ElImage { Source = CreateSource(), Previewable = false };
            var window = Wpf.ShowOffscreen(control, 200, 150);
            try
            {
                Wpf.DoEvents();
                var root = Assert.IsType<Border>(control.Template.FindName(ElImage.PartRoot, control));
                root.RaiseEvent(new System.Windows.Input.MouseButtonEventArgs(
                    System.Windows.Input.Mouse.PrimaryDevice, 0, System.Windows.Input.MouseButton.Left)
                {
                    RoutedEvent = UIElement.MouseLeftButtonUpEvent,
                });
                Wpf.DoEvents();
                Assert.Equal(0, OverlayManager.GetOpenCount(window));
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }
}
