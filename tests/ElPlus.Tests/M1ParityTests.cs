using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;

namespace ElPlus.Tests;

public class M1ParityTests
{
    [Fact]
    public void Link_Target_ShouldDefaultNullAndRoundTrip()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var link = new ElLink { Href = "https://example.com", Target = "_blank" };
            Assert.Equal("_blank", link.Target);
            Assert.Equal("https://example.com", link.Href);

            var defaultLink = new ElLink();
            Assert.Null(defaultLink.Target);
        });
    }

    [Fact]
    public void Badge_Offset_ShouldDefaultZeroAndRoundTrip()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var badge = new ElBadge();
            Assert.Equal(new Point(0, 0), badge.Offset);
            badge.Offset = new Point(6, -3);
            Assert.Equal(new Point(6, -3), badge.Offset);
        });
    }

    [Fact]
    public void Avatar_FitAndAlt_ShouldApplyToTemplate()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var avatar = new ElAvatar { Fit = ElImageFit.Contain, Alt = "用户头像" };
            var window = Wpf.ShowOffscreen(avatar, 80, 80);
            try
            {
                var image = avatar.Template.FindName(ElAvatar.PartImage, avatar) as Border;
                Assert.NotNull(image);
                var brush = Assert.IsType<ImageBrush>(image!.Background);
                Assert.Equal(Stretch.Uniform, brush.Stretch);
                Assert.Equal("用户头像", AutomationProperties.GetName(avatar));

                avatar.Fit = ElImageFit.Fill;
                Assert.Equal(Stretch.Fill, brush.Stretch);
                Assert.Equal(ElImageFit.Cover, new ElAvatar().Fit);
            }
            finally
            {
                window.Close();
            }
        });
    }

    [Fact]
    public void Progress_Format_ShouldCustomizeDisplayText()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var progress = new ElProgress { Format = p => $"进度 {p:0}%" };
            progress.Percentage = 42.5;
            Assert.Equal("进度 43%", progress.DisplayText);

            progress.Format = null;
            Assert.Equal("42.5%", progress.DisplayText);
        });
    }

    [Fact]
    public void Divider_BorderStyle_ShouldApplyDashArray()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var divider = new ElDivider { BorderStyle = ElDividerBorderStyle.Dashed };
            var window = Wpf.ShowOffscreen(divider, 200, 60);
            try
            {
                var line = divider.Template.FindName(ElDivider.PartLine, divider) as System.Windows.Shapes.Rectangle;
                Assert.NotNull(line);
                Assert.NotNull(line!.StrokeDashArray);
                Assert.Equal(2, line.StrokeDashArray.Count);
                Assert.Equal(ElDividerBorderStyle.Solid, new ElDivider().BorderStyle);

                divider.BorderStyle = ElDividerBorderStyle.Solid;
                Assert.True(line.StrokeDashArray is null || line.StrokeDashArray.Count == 0);
            }
            finally
            {
                window.Close();
            }
        });
    }

    [Fact]
    public void Alert_CloseText_ShouldShowTextAndClose()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var alert = new ElAlert { Content = "提示", Closable = true, CloseText = "知道了" };
            var window = Wpf.ShowOffscreen(alert, 320, 80);
            try
            {
                var close = alert.Template.FindName(ElAlert.PartClose, alert) as Button;
                Assert.NotNull(close);
                Assert.Equal("知道了", close!.Content);
                Assert.Equal(Visibility.Visible, close.Visibility);

                var closed = false;
                alert.Close += (_, _) => closed = true;
                close.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent));
                Assert.True(closed);
                Assert.Equal(Visibility.Collapsed, alert.Visibility);
            }
            finally
            {
                window.Close();
            }
        });
    }

    [Fact]
    public void Button_AutoInsertSpace_ShouldInsertSpaceForTwoCjkChars()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var button = new ElButton { Content = "确定" };
            Assert.Equal("确 定", button.DisplayContent);
            Assert.True(button.AutoInsertSpace);

            button.Content = "确认一下";
            Assert.Equal("确认一下", button.DisplayContent);

            button.Content = "确定";
            button.AutoInsertSpace = false;
            Assert.Equal("确定", button.DisplayContent);

            var textButton = new ElButton { Text = true };
            Assert.True(textButton.Text);
            Assert.False(new ElButton().Text);
        });
    }

    [Fact]
    public void Alert_Icon_ShouldOverrideTypeIcon()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var custom = Geometry.Parse("M0,0 L10,0 L10,10 Z");
            var alert = new ElAlert { Content = "提示", ShowIcon = true, Icon = custom };
            var window = Wpf.ShowOffscreen(alert, 320, 80);
            try
            {
                var icon = alert.Template.FindName(ElAlert.PartIcon, alert) as ElIcon;
                Assert.NotNull(icon);
                Assert.Same(custom, icon!.Data);

                alert.Icon = null;
                alert.Type = ElAlertType.Success;
                Assert.NotNull(icon.Data);
                Assert.NotSame(custom, icon.Data);
            }
            finally
            {
                window.Close();
            }
        });
    }

    [Fact]
    public void Result_CustomIcon_ShouldOverrideEnumIcon()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var custom = Geometry.Parse("M0,0 L10,0 L10,10 Z");
            var result = new ElResult { Icon = ElResultIcon.Error, CustomIcon = custom };
            var window = Wpf.ShowOffscreen(result, 300, 200);
            try
            {
                var icon = result.Template.FindName(ElResult.PartIcon, result) as ElIcon;
                Assert.NotNull(icon);
                Assert.Same(custom, icon!.Data);

                result.CustomIcon = null;
                Assert.NotNull(icon.Data);
                Assert.NotSame(custom, icon.Data);
            }
            finally
            {
                window.Close();
            }
        });
    }

    [Fact]
    public void Empty_ImageStretch_ShouldApplyToTemplateImage()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var empty = new ElEmpty { ImageStretch = Stretch.Fill };
            var window = Wpf.ShowOffscreen(empty, 200, 200);
            try
            {
                var image = empty.Template.FindName(ElEmpty.PartCustomImage, empty) as Image;
                Assert.NotNull(image);
                Assert.Equal(Stretch.Fill, image!.Stretch);
                Assert.Equal(Stretch.Uniform, new ElEmpty().ImageStretch);
            }
            finally
            {
                window.Close();
            }
        });
    }

    [Fact]
    public void Segmented_Options_ShouldBindItemsAndDisabledMember()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var segmented = new ElSegmented
            {
                DisplayMemberPath = nameof(SegmentOption.Label),
                DisabledMemberPath = nameof(SegmentOption.Disabled),
                Options = new[]
                {
                    new SegmentOption("日报", false),
                    new SegmentOption("周报", true),
                },
            };
            var window = Wpf.ShowOffscreen(segmented, 240, 60);
            try
            {
                Assert.Equal(2, segmented.Items.Count);
                var disabled = segmented.ItemContainerGenerator.ContainerFromIndex(1) as ElSegmentedItem;
                Assert.NotNull(disabled);
                Assert.False(disabled!.IsEnabled);
                var enabled = segmented.ItemContainerGenerator.ContainerFromIndex(0) as ElSegmentedItem;
                Assert.NotNull(enabled);
                Assert.True(enabled!.IsEnabled);
            }
            finally
            {
                window.Close();
            }
        });
    }

    private sealed class SegmentOption
    {
        public SegmentOption(string label, bool disabled)
        {
            Label = label;
            Disabled = disabled;
        }

        public string Label { get; }

        public bool Disabled { get; }
    }

    [Fact]
    public void Progress_IndeterminateAndStriped_ShouldApplyToTemplate()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var progress = new ElProgress { Percentage = 10, Indeterminate = true, Striped = true };
            var window = Wpf.ShowOffscreen(progress, 240, 40);
            try
            {
                var fill = progress.Template.FindName(ElProgress.PartFill, progress) as Border;
                var stripes = progress.Template.FindName(ElProgress.PartStripes, progress) as Border;
                Assert.NotNull(fill);
                Assert.NotNull(stripes);
                Assert.Equal(Visibility.Visible, stripes!.Visibility);
                Assert.True(fill!.Width > 100);
            }
            finally
            {
                window.Close();
            }
        });
    }

    [Fact]
    public void Empty_ImageSize_ShouldOverrideTemplateHost()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var empty = new ElEmpty();
            var window = Wpf.ShowOffscreen(empty, 200, 200);
            try
            {
                var host = empty.Template.FindName(ElEmpty.PartImageHost, empty) as FrameworkElement;
                Assert.NotNull(host);
                Assert.True(double.IsNaN(new ElEmpty().ImageSize));

                empty.ImageSize = 160;
                Assert.Equal(160, host!.Width);
                Assert.Equal(160, host.Height);
            }
            finally
            {
                window.Close();
            }
        });
    }
}
