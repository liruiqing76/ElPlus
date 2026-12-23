using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

namespace ElPlus.Tests;

public class ElTabsTests
{
    private static ElTabs CreateTabs()
    {
        var tabs = new ElTabs();
        tabs.Items.Add(new ElTabPane { Name = "a", Header = "A", Content = "内容A" });
        tabs.Items.Add(new ElTabPane { Name = "b", Header = "B", Content = "内容B" });
        tabs.Items.Add(new ElTabPane { Name = "c", Header = "C", Content = "内容C", IsDisabled = true });
        return tabs;
    }

    [Fact]
    public void Defaults_ShouldBeExpected()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var tabs = new ElTabs();
            Assert.Null(tabs.SelectedName);
            Assert.Equal(ElTabsType.Default, tabs.Type);
            Assert.Equal(ElTabsPosition.Top, tabs.TabPosition);
            Assert.Equal(40, tabs.ItemHeight);
        });
    }

    [Fact]
    public void Items_ShouldSelectFirstEnabledPane()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var tabs = CreateTabs();
            var events = 0;
            tabs.SelectionChanged += (_, _) => events++;
            var window = Wpf.ShowOffscreen(tabs, 400, 200);
            try
            {
                Wpf.DoEvents();
                Assert.NotNull(tabs.SelectedPane);
                Assert.Equal("a", tabs.SelectedPane!.Name);
                Assert.Equal("a", tabs.SelectedName);
                Assert.True(tabs.Items[0].IsSelected);
                var content = Assert.IsType<ContentPresenter>(tabs.Template.FindName(ElTabs.PartContent, tabs));
                Assert.Equal("内容A", content.Content);

                tabs.SelectPane(tabs.Items[1]);
                Assert.Equal("b", tabs.SelectedName);
                Assert.Equal("内容B", content.Content);
                Assert.False(tabs.Items[0].IsSelected);
                Assert.True(tabs.Items[1].IsSelected);
                Assert.True(events >= 1);

                tabs.SelectPane(tabs.Items[2]);
                Assert.Equal("b", tabs.SelectedName);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void SelectedName_ShouldSelectPane()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var tabs = CreateTabs();
            tabs.SelectedName = "b";
            var window = Wpf.ShowOffscreen(tabs, 400, 200);
            try
            {
                Wpf.DoEvents();
                Assert.Equal("b", tabs.SelectedPane?.Name);
                tabs.SelectedName = "a";
                Assert.Equal("a", tabs.SelectedPane?.Name);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void RemoveSelectedPane_ShouldSelectAnother()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var tabs = CreateTabs();
            var window = Wpf.ShowOffscreen(tabs, 400, 200);
            try
            {
                Wpf.DoEvents();
                tabs.Items.RemoveAt(0);
                Wpf.DoEvents();
                Assert.Equal("b", tabs.SelectedPane?.Name);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void Size_ShouldUpdateItemHeightAndPadding()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var tabs = new ElTabs { Size = ElSize.Small };
            var window = Wpf.ShowOffscreen(tabs, 400, 200);
            try
            {
                Assert.Equal(32, tabs.ItemHeight);
                Assert.Equal(10, tabs.ItemPadding.Left);
                tabs.Size = ElSize.Large;
                Assert.Equal(48, tabs.ItemHeight);
                Assert.Equal(20, tabs.ItemPadding.Left);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }
}

public class ElBreadcrumbTests
{
    [Fact]
    public void Items_ShouldMarkLastAndApplySeparator()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var breadcrumb = new ElBreadcrumb { Separator = ">" };
            var a = new ElBreadcrumbItem { Content = "首页", To = "/home" };
            var b = new ElBreadcrumbItem { Content = "列表", Separator = "|" };
            var c = new ElBreadcrumbItem { Content = "详情" };
            breadcrumb.Items.Add(a);
            breadcrumb.Items.Add(b);
            breadcrumb.Items.Add(c);
            var window = Wpf.ShowOffscreen(breadcrumb, 400, 100);
            try
            {
                Wpf.DoEvents();
                Assert.False(a.IsLast);
                Assert.True(c.IsLast);
                Assert.Equal(">", a.EffectiveSeparator);
                Assert.Equal("|", b.EffectiveSeparator);
                Assert.Equal(">", c.EffectiveSeparator);

                breadcrumb.Separator = "/";
                Assert.Equal("/", a.EffectiveSeparator);
                Assert.Equal("|", b.EffectiveSeparator);

                var clicked = new List<ElBreadcrumbItem>();
                breadcrumb.ItemClick += (_, item) => clicked.Add(item);
                var itemElement = M4TestUtil.FindDescendants<FrameworkElement>(breadcrumb)
                    .First(e => e.Name == "BreadcrumbItem" && e.DataContext == a);
                itemElement.RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice, 0, MouseButton.Left)
                {
                    RoutedEvent = Mouse.MouseUpEvent,
                });
                Wpf.DoEvents();
                Assert.Single(clicked);
                Assert.Same(a, clicked[0]);
                Assert.Equal("/home", clicked[0].To);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }
}

public class ElStepsTests
{
    [Fact]
    public void Items_ShouldComputeStatusByActive()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var steps = new ElSteps { Active = 1 };
            var s1 = new ElStep { Title = "一" };
            var s2 = new ElStep { Title = "二" };
            var s3 = new ElStep { Title = "三" };
            steps.Items.Add(s1);
            steps.Items.Add(s2);
            steps.Items.Add(s3);
            var window = Wpf.ShowOffscreen(steps, 500, 200);
            try
            {
                Wpf.DoEvents();
                Assert.Equal(ElStepStatus.Finish, s1.Status);
                Assert.Equal(ElStepStatus.Process, s2.Status);
                Assert.Equal(ElStepStatus.Wait, s3.Status);
                Assert.True(s1.IsFirst);
                Assert.True(s3.IsLast);
                Assert.Equal(new[] { 1, 2, 3 }, new[] { s1.Number, s2.Number, s3.Number });

                steps.Active = 2;
                Assert.Equal(ElStepStatus.Finish, s2.Status);
                Assert.Equal(ElStepStatus.Process, s3.Status);

                steps.FinishStatus = ElStepStatus.Success;
                Assert.Equal(ElStepStatus.Success, s1.Status);
                Assert.Equal(ElStepStatus.Success, s2.Status);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void Direction_ShouldSwitchItemTemplate()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var steps = new ElSteps();
            steps.Items.Add(new ElStep { Title = "一", Description = "说明" });
            var window = Wpf.ShowOffscreen(steps, 500, 200);
            try
            {
                Wpf.DoEvents();
                var horizontal = steps.ItemTemplate;
                Assert.NotNull(horizontal);
                steps.Direction = ElStepsDirection.Vertical;
                Wpf.DoEvents();
                Assert.NotNull(steps.ItemTemplate);
                Assert.NotSame(horizontal, steps.ItemTemplate);
                var text = M4TestUtil.FindDescendants<TextBlock>(steps).FirstOrDefault(t => t.Text == "说明");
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

public class ElMenuTests
{
    private static ElMenu CreateMenu()
    {
        var menu = new ElMenu();
        menu.Items.Add(new ElMenuItem { Name = "home", Title = "首页" });
        var sub = new ElSubMenu { Name = "system", Title = "系统管理" };
        sub.Children.Add(new ElMenuItem { Name = "users", Title = "用户管理" });
        sub.Children.Add(new ElMenuItem { Name = "roles", Title = "角色管理" });
        menu.Items.Add(sub);
        return menu;
    }

    [Fact]
    public void Defaults_ShouldBeExpected()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var menu = new ElMenu();
            Assert.Equal(ElMenuMode.Vertical, menu.Mode);
            Assert.False(menu.Collapse);
            Assert.False(menu.UniqueOpened);
            Assert.Null(menu.SelectedName);
            Assert.Equal(44, menu.ItemHeight);
        });
    }

    [Fact]
    public void SelectItem_ShouldUpdateSelectionAndRaiseEvent()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var menu = CreateMenu();
            var events = 0;
            menu.SelectionChanged += (_, _) => events++;
            var window = Wpf.ShowOffscreen(menu, 240, 300);
            try
            {
                var home = Assert.IsType<ElMenuItem>(menu.Items[0]);
                var sub = Assert.IsType<ElSubMenu>(menu.Items[1]);
                var users = (ElMenuItem)sub.Children[0];
                menu.SelectItem(home);
                Assert.True(home.IsSelected);
                Assert.Equal("home", menu.SelectedName);
                Assert.Equal(1, events);

                menu.SelectItem(users);
                Assert.False(home.IsSelected);
                Assert.True(users.IsSelected);
                Assert.Equal("users", menu.SelectedName);
                Assert.Equal(2, events);

                menu.SelectedName = "home";
                Assert.True(home.IsSelected);
                Assert.False(users.IsSelected);
                Assert.Same(home, menu.FindItem("home"));
                Assert.Same(users, menu.FindItem("users"));
                Assert.Null(menu.FindItem("missing"));
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void DisabledItem_ShouldIgnoreSelect()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var menu = new ElMenu();
            var disabled = new ElMenuItem { Name = "x", Title = "禁用", IsDisabled = true };
            menu.Items.Add(disabled);
            menu.SelectItem(disabled);
            Assert.False(disabled.IsSelected);
            Assert.Null(menu.SelectedName);
        });
    }

    [Fact]
    public void SubMenu_ShouldToggleInline_AndRespectUniqueOpened()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var menu = CreateMenu();
            menu.UniqueOpened = true;
            var sub2 = new ElSubMenu { Name = "other", Title = "其它" };
            sub2.Children.Add(new ElMenuItem { Name = "x", Title = "X" });
            menu.Items.Add(sub2);
            var window = Wpf.ShowOffscreen(menu, 240, 300);
            try
            {
                var sub = (ElSubMenu)menu.Items[1];
                menu.ToggleSubMenu(sub);
                Assert.True(sub.IsExpanded);
                menu.ToggleSubMenu(sub2);
                Assert.False(sub.IsExpanded);
                Assert.True(sub2.IsExpanded);
                menu.ToggleSubMenu(sub2);
                Assert.False(sub2.IsExpanded);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void PopupSubMenu_ShouldOpenOverlay()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var menu = CreateMenu();
            menu.Mode = ElMenuMode.Horizontal;
            var window = Wpf.ShowOffscreen(menu, 400, 200);
            try
            {
                Wpf.DoEvents();
                var sub = (ElSubMenu)menu.Items[1];
                menu.OpenPopup(sub, menu);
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
    public void Size_ShouldUpdateMetrics()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var menu = new ElMenu { Size = ElSize.Small };
            var window = Wpf.ShowOffscreen(menu, 240, 300);
            try
            {
                Assert.Equal(36, menu.ItemHeight);
                Assert.Equal(10, menu.ItemPadding.Left);
                menu.Size = ElSize.Large;
                Assert.Equal(52, menu.ItemHeight);
                Assert.Equal(20, menu.ItemPadding.Left);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }
}

public class ElBacktopTests
{
    [Fact]
    public void Scroll_ShouldToggleVisibility_AndClickScrollsToTop()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var content = new StackPanel();
            content.Children.Add(new Border { Height = 1000 });
            var scroller = new ScrollViewer { Height = 200, Content = content };
            var backtop = new ElBacktop { Target = scroller, VisibilityHeight = 100 };
            var clicks = 0;
            backtop.Click += (_, _) => clicks++;
            var host = new Grid();
            host.Children.Add(scroller);
            host.Children.Add(backtop);
            var window = Wpf.ShowOffscreen(host, 400, 200);
            try
            {
                Wpf.DoEvents();
                Assert.Equal(Visibility.Collapsed, backtop.Visibility);

                scroller.ScrollToVerticalOffset(300);
                Wpf.DoEvents();
                Assert.Equal(Visibility.Visible, backtop.Visibility);

                var root = Assert.IsAssignableFrom<FrameworkElement>(backtop.Template.FindName(ElBacktop.PartRoot, backtop));
                root.RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice, 0, MouseButton.Left)
                {
                    RoutedEvent = UIElement.MouseLeftButtonUpEvent,
                });
                Wpf.DoEvents();
                Assert.Equal(0, scroller.VerticalOffset);
                Assert.Equal(1, clicks);
                Assert.Equal(Visibility.Collapsed, backtop.Visibility);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }
}

public class ElAffixTests
{
    [Fact]
    public void Scroll_ShouldTranslateContent_WhenPastOffset()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var panel = new StackPanel();
            panel.Children.Add(new Border { Height = 100 });
            var affix = new ElAffix { Offset = 10, Content = new Border { Width = 120, Height = 40 } };
            panel.Children.Add(affix);
            panel.Children.Add(new Border { Height = 800 });
            var scroller = new ScrollViewer { Height = 200, Content = panel };
            var window = Wpf.ShowOffscreen(scroller, 400, 200);
            try
            {
                Wpf.DoEvents();
                var content = Assert.IsType<ContentPresenter>(affix.Template.FindName(ElAffix.PartContent, affix));
                var transform = Assert.IsType<TranslateTransform>(content.RenderTransform);
                Assert.Equal(0, transform.Y);

                scroller.ScrollToVerticalOffset(150);
                Wpf.DoEvents();
                Assert.True(transform.Y > 0, $"滚动后应平移固定，实际 Y={transform.Y}");

                scroller.ScrollToVerticalOffset(0);
                Wpf.DoEvents();
                Assert.Equal(0, transform.Y);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }
}

public class ElCarouselTests
{
    private static ElCarousel CreateCarousel(bool autoplay = false)
    {
        var carousel = new ElCarousel { Autoplay = autoplay };
        carousel.Items.Add(new ElCarouselItem { Content = "第一张" });
        carousel.Items.Add(new ElCarouselItem { Content = "第二张" });
        carousel.Items.Add(new ElCarouselItem { Content = "第三张" });
        return carousel;
    }

    [Fact]
    public void Defaults_ShouldBeExpected()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var carousel = new ElCarousel();
            Assert.Equal(0, carousel.ActiveIndex);
            Assert.Equal(3000, carousel.Interval);
            Assert.True(carousel.Autoplay);
            Assert.True(carousel.Loop);
            Assert.Equal(ElCarouselIndicatorPosition.Inside, carousel.IndicatorPosition);
            Assert.Equal(ElCarouselArrow.Always, carousel.Arrow);
        });
    }

    [Fact]
    public void NextPrev_ShouldLoopOrStop()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var carousel = CreateCarousel();
            var window = Wpf.ShowOffscreen(carousel, 400, 300);
            try
            {
                Wpf.DoEvents();
                Assert.Equal("第一张", ((ContentPresenter)carousel.Template.FindName(ElCarousel.PartContent, carousel)).Content);

                carousel.Next();
                Assert.Equal(1, carousel.ActiveIndex);
                carousel.Next();
                carousel.Next();
                Assert.Equal(0, carousel.ActiveIndex);
                carousel.Prev();
                Assert.Equal(2, carousel.ActiveIndex);
                Assert.True(carousel.Items[2].IsActive);
                Assert.False(carousel.Items[0].IsActive);

                carousel.Loop = false;
                carousel.ActiveIndex = 2;
                carousel.Next();
                Assert.Equal(2, carousel.ActiveIndex);
                carousel.ActiveIndex = 0;
                carousel.Prev();
                Assert.Equal(0, carousel.ActiveIndex);

                carousel.GoTo(99);
                Assert.Equal(2, carousel.ActiveIndex);
                carousel.GoTo(-5);
                Assert.Equal(0, carousel.ActiveIndex);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void IndicatorPositionAndArrow_ShouldControlVisibility()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var carousel = CreateCarousel();
            var window = Wpf.ShowOffscreen(carousel, 400, 300);
            try
            {
                Wpf.DoEvents();
                var indicators = Assert.IsType<ItemsControl>(carousel.Template.FindName(ElCarousel.PartIndicators, carousel));
                var prev = Assert.IsType<Button>(carousel.Template.FindName(ElCarousel.PartPrev, carousel));
                Assert.Equal(Visibility.Visible, indicators.Visibility);
                Assert.Equal(Visibility.Visible, prev.Visibility);

                carousel.IndicatorPosition = ElCarouselIndicatorPosition.None;
                carousel.Arrow = ElCarouselArrow.Never;
                Wpf.DoEvents();
                Assert.Equal(Visibility.Collapsed, indicators.Visibility);
                Assert.Equal(Visibility.Collapsed, prev.Visibility);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void Autoplay_ShouldAdvanceWithTimer()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var carousel = CreateCarousel(autoplay: true);
            carousel.Interval = 100;
            var window = Wpf.ShowOffscreen(carousel, 400, 300);
            try
            {
                M4TestUtil.WaitFor(() => carousel.ActiveIndex == 1, 3000);
                Assert.Equal(1, carousel.ActiveIndex);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }
}
