using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace ElPlus.Tests;

/// <summary>BACKLOG 补齐项测试：P1 新组件与 i18n 收口。</summary>
public class BacklogComponentsTests
{
    private sealed class TestCommand : ICommand
    {
        private readonly Action<object?> _execute;

        public TestCommand(Action<object?> execute) => _execute = execute;

        public event EventHandler? CanExecuteChanged
        {
            add { }
            remove { }
        }

        public bool CanExecute(object? parameter) => true;

        public void Execute(object? parameter) => _execute(parameter);
    }

    [Fact]
    public void Popconfirm_ConfirmCommand_ShouldRaiseConfirmAndClose()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var confirmCount = 0;
            var cancelCount = 0;
            var popconfirm = new ElPopconfirm { Title = "删除？" };
            popconfirm.Confirm += (_, _) => confirmCount++;
            popconfirm.Cancel += (_, _) => cancelCount++;

            Assert.NotNull(popconfirm.ConfirmCommand);
            Assert.NotNull(popconfirm.CancelCommand);
            Assert.True(popconfirm.ShowCancelButton);

            popconfirm.ConfirmCommand.Execute(null);
            Assert.Equal(1, confirmCount);
            popconfirm.CancelCommand.Execute(null);
            Assert.Equal(1, cancelCount);
            Assert.False(popconfirm.IsOpen);

            popconfirm.ShowCancelButton = false;
            Assert.False(popconfirm.ShowCancelButton);

            var window = Wpf.ShowOffscreen(popconfirm, 240, 120);
            try
            {
                Wpf.DoEvents();
                Assert.NotNull(popconfirm.Template);
                Assert.Equal("确定", popconfirm.ConfirmButtonText);
                Assert.Equal("取消", popconfirm.CancelButtonText);
            }
            finally
            {
                window.Close();
            }
        });
    }

    [Fact]
    public void ButtonGroup_ShouldArrangeChildrenHorizontallyAndVertically()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var group = new ElButtonGroup();
            var first = new Border { Width = 40, Height = 20 };
            var second = new Border { Width = 40, Height = 20 };
            group.Children.Add(first);
            group.Children.Add(second);

            group.Measure(new Size(500, 500));
            Assert.Equal(80, group.DesiredSize.Width);
            Assert.Equal(20, group.DesiredSize.Height);
            group.Arrange(new Rect(0, 0, 80, 20));
            Assert.Equal(0, first.TranslatePoint(new Point(0, 0), group).X);
            Assert.Equal(40, second.TranslatePoint(new Point(0, 0), group).X);

            group.Direction = ElGroupDirection.Vertical;
            group.Measure(new Size(500, 500));
            Assert.Equal(40, group.DesiredSize.Width);
            Assert.Equal(40, group.DesiredSize.Height);
            group.Arrange(new Rect(0, 0, 40, 40));
            Assert.Equal(20, second.TranslatePoint(new Point(0, 0), group).Y);
        });
    }

    [Fact]
    public void InfiniteScroll_ShouldExecuteCommandAtBottomAndRespectLoading()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var executed = 0;
            var scrollViewer = new ScrollViewer
            {
                Width = 200,
                Height = 100,
                Content = new Border { Height = 500, Width = 180 },
            };
            ElInfiniteScroll.SetIsEnabled(scrollViewer, true);
            ElInfiniteScroll.SetDistance(scrollViewer, 20);
            ElInfiniteScroll.SetCommand(scrollViewer, new TestCommand(_ => executed++));

            var window = Wpf.ShowOffscreen(scrollViewer, 220, 140);
            try
            {
                Wpf.DoEvents();
                scrollViewer.UpdateLayout();
                scrollViewer.ScrollToVerticalOffset(scrollViewer.ScrollableHeight);
                Wpf.DoEvents();
                Assert.Equal(1, executed);

                scrollViewer.ScrollToVerticalOffset(0);
                Wpf.DoEvents();
                scrollViewer.ScrollToVerticalOffset(scrollViewer.ScrollableHeight);
                Wpf.DoEvents();
                Assert.Equal(2, executed);

                ElInfiniteScroll.SetIsLoading(scrollViewer, true);
                scrollViewer.ScrollToVerticalOffset(0);
                Wpf.DoEvents();
                scrollViewer.ScrollToVerticalOffset(scrollViewer.ScrollableHeight);
                Wpf.DoEvents();
                Assert.Equal(2, executed);
            }
            finally
            {
                window.Close();
            }
        });
    }

    [Fact]
    public void InputTag_ShouldAddRemoveAndRespectMaxCount()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var added = new List<string>();
            var removed = new List<string>();
            var inputTag = new ElInputTag { MaxCount = 2, Delimiter = "," };
            inputTag.TagAdded += (_, e) => added.Add(e.Value);
            inputTag.TagRemoved += (_, e) => removed.Add(e.Value);

            Assert.True(inputTag.AddTag(" a "));
            Assert.True(inputTag.AddTag("b"));
            Assert.False(inputTag.AddTag("c"));
            Assert.Equal(new[] { "a", "b" }, inputTag.Tags);
            Assert.Equal(new[] { "a", "b" }, added);

            Assert.True(inputTag.RemoveAt(0));
            Assert.False(inputTag.RemoveAt(5));
            Assert.Equal(new[] { "b" }, inputTag.Tags);
            Assert.Equal(new[] { "a" }, removed);

            var window = Wpf.ShowOffscreen(inputTag, 300, 120);
            try
            {
                Wpf.DoEvents();
                Assert.NotNull(inputTag.Template);
                Assert.NotNull(inputTag.Template!.FindName(ElInputTag.PartInput, inputTag));
                Assert.NotNull(inputTag.Template!.FindName(ElInputTag.PartTags, inputTag));
                Assert.Equal("请输入后按回车添加", inputTag.Placeholder);
            }
            finally
            {
                window.Close();
            }
        });
    }

    [Fact]
    public void Watermark_ShouldShowLayerOnlyWhenTextIsNotEmpty()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var watermark = new ElWatermark { Text = "ElPlus", Content = new Border { Width = 120, Height = 60 } };
            var window = Wpf.ShowOffscreen(watermark, 200, 120);
            try
            {
                Wpf.DoEvents();
                var layer = Assert.IsType<Border>(watermark.Template!.FindName("PART_Layer", watermark));
                Assert.Equal(Visibility.Visible, layer.Visibility);

                watermark.Text = string.Empty;
                Wpf.DoEvents();
                Assert.Equal(Visibility.Collapsed, layer.Visibility);
            }
            finally
            {
                window.Close();
            }
        });
    }

    [Fact]
    public void Anchor_ShouldNavigateAndScrollToTarget()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var scrollViewer = new ScrollViewer { Height = 150, Width = 200 };
            var stack = new StackPanel();
            stack.Children.Add(new Border { Height = 300, Width = 180 });
            var target = new Border { Name = "secB", Height = 200, Width = 180 };
            stack.Children.Add(target);
            scrollViewer.Content = stack;

            var anchor = new ElAnchor { Offset = 0 };
            anchor.Items.Add(new ElAnchorItem("a", "A", "secA"));
            anchor.Items.Add(new ElAnchorItem("b", "B", "secB"));

            var root = new Grid();
            root.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(180) });
            root.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            Grid.SetColumn(anchor, 0);
            Grid.SetColumn(scrollViewer, 1);
            root.Children.Add(anchor);
            root.Children.Add(scrollViewer);

            var window = Wpf.ShowOffscreen(root, 420, 180);
            try
            {
                Wpf.DoEvents();
                scrollViewer.UpdateLayout();
                Assert.NotNull(anchor.Template);
                Assert.True(anchor.NavigateTo("b"));
                Wpf.DoEvents();
                Assert.Equal("b", anchor.SelectedKey);
                Assert.True(scrollViewer.VerticalOffset > 0);
                Assert.False(anchor.NavigateTo("missing"));
            }
            finally
            {
                window.Close();
            }
        });
    }

    [Fact]
    public void Tour_ShouldAdvanceStepsAndFinish()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var finished = 0;
            var changed = 0;
            var tour = new ElTour();
            tour.Steps.Add(new ElTourStep("第一步", "说明一", "tourTarget"));
            tour.Steps.Add(new ElTourStep("第二步", "说明二", "tourTarget"));
            tour.Finished += (_, _) => finished++;
            tour.Changed += (_, _) => changed++;

            var root = new Grid();
            var target = new Border { Name = "tourTarget", Width = 80, Height = 30 };
            root.Children.Add(target);
            root.Children.Add(tour);
            var window = Wpf.ShowOffscreen(root, 320, 200);
            try
            {
                Wpf.DoEvents();
                Assert.False(tour.IsOpen);
                tour.Open();
                Wpf.DoEvents();
                Assert.True(tour.IsOpen);
                Assert.Equal(0, tour.CurrentIndex);
                Assert.Equal("第一步", tour.CurrentStep?.Title);
                Assert.Equal("下一步", tour.NextText);

                tour.Next();
                Wpf.DoEvents();
                Assert.Equal(1, tour.CurrentIndex);
                Assert.Equal("第二步", tour.CurrentStep?.Title);
                Assert.Equal("完成", tour.NextText);
                Assert.True(tour.IsLastStep);
                Assert.True(changed > 0);

                tour.Next();
                Wpf.DoEvents();
                Assert.False(tour.IsOpen);
                Assert.Equal(1, finished);

                tour.Open();
                Wpf.DoEvents();
                tour.Skip();
                Wpf.DoEvents();
                Assert.False(tour.IsOpen);
            }
            finally
            {
                window.Close();
            }
        });
    }

    [Fact]
    public void Locale_ShouldLocalizeFormImageTransferAndA11y()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var input = new ElInput { Text = string.Empty };
            var item = new ElFormItem { Prop = "Name", Label = "Name", Content = input };
            item.Rules.Add(new ElFormRule { Required = true });
            var form = new ElForm { Content = item };

            var image = new ElImage();
            var transfer = new ElTransfer();
            var tag = new ElTag { Content = "x", Closable = true };
            var root = new StackPanel();
            ElConfigScope.SetLocale(root, ElLocale.EnUS);
            root.Children.Add(form);
            root.Children.Add(image);
            root.Children.Add(transfer);
            root.Children.Add(tag);
            var window = Wpf.ShowOffscreen(root, 400, 300);
            try
            {
                Wpf.DoEvents();
                var result = form.Validate().GetAwaiter().GetResult();
                Assert.False(result.IsValid);
                Assert.Equal("Name is required", result.GetError("Name"));
                Assert.Equal("Failed to load", image.ErrorText);
                Assert.Equal("List 1", transfer.LeftTitle);
                Assert.Equal("List 2", transfer.RightTitle);
                Assert.Equal("Search", transfer.FilterPlaceholder);

                var close = Assert.IsType<Button>(tag.Template!.FindName(ElTag.PartClose, tag));
                Assert.Equal("Remove tag", AutomationProperties.GetName(close));
            }
            finally
            {
                window.Close();
            }
        });
    }
}
