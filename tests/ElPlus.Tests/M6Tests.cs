using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Effects;

namespace ElPlus.Tests;

public class M6Tests
{
    [Fact]
    public void Locale_BuiltInTexts_AndCustomOverride()
    {
        Assert.Equal("暂无数据", ElLocale.ZhCN.EmptyText);
        Assert.Equal("No Data", ElLocale.EnUS.EmptyText);
        Assert.Equal("Total 12", ElLocale.EnUS.PaginationTotal(12));
        Assert.Equal("共 12 条", ElLocale.ZhCN.PaginationTotal(12));
        Assert.Equal(7, ElLocale.EnUS.WeekDayNames.Length);
        Assert.Same(ElLocale.EnUS, ElLocale.FromName("en-GB"));
        Assert.Same(ElLocale.ZhCN, ElLocale.FromName("zh-CN"));
        Assert.Same(ElLocale.ZhTW, ElLocale.FromName("zh-TW"));
        Assert.Same(ElLocale.FrFR, ElLocale.FromName("fr-FR"));
        Assert.Null(ElLocale.FromName("xx-XX"));

        var custom = ElLocale.EnUS.With(("el.common.empty", "Nothing here"));
        Assert.Equal("Nothing here", custom.EmptyText);
        Assert.Equal("No data", custom.NoDataText);
        Assert.Equal("missing.key", custom.Get("missing.key"));
    }

    [Fact]
    public void ConfigScope_Locale_InheritsAndLocalizesControlDefaults()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            try
            {
                var panel = new StackPanel();
                var select = new ElSelect();
                var empty = new ElEmpty();
                var table = new ElTable();
                var tree = new ElTree();
                panel.Children.Add(select);
                panel.Children.Add(empty);
                panel.Children.Add(table);
                panel.Children.Add(tree);

                ElConfigScope.SetLocale(panel, ElLocale.EnUS);
                var window = Wpf.ShowOffscreen(panel, 360, 320);
                try
                {
                    Wpf.DoEvents();
                    Assert.Same(ElLocale.EnUS, ElLocale.For(select));
                    Assert.Equal("No data", select.EmptyText);
                    Assert.Equal("Loading", select.LoadingText);
                    Assert.Equal("No Data", empty.Description);
                    Assert.Equal("No Data", table.EmptyText);
                    Assert.Equal("No Data", tree.EmptyText);

                    var description = Assert.IsType<TextBlock>(empty.Template!.FindName(ElEmpty.PartDescription, empty));
                    Assert.Equal("No Data", description.Text);

                    // 显式设置优先于语言包
                    select.EmptyText = "自定义";
                    Assert.Equal("自定义", select.EmptyText);

                    // 清除局部语言后回落到全局
                    ElConfigScope.ClearLocale(panel);
                    Assert.Same(ElLocale.ZhCN, ElLocale.For(select));
                    Assert.Equal("暂无数据", table.EmptyText);
                }
                finally
                {
                    window.Close();
                    Wpf.DoEvents();
                }
            }
            finally
            {
                ElConfig.DefaultLocale = null;
            }
        });
    }

    [Fact]
    public void Config_DefaultLocale_AppliesGlobally_AndScopeOverridesIt()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            try
            {
                ElConfig.DefaultLocale = ElLocale.EnUS;
                var select = new ElSelect();
                Assert.Equal("No data", select.EmptyText);
                Assert.Equal("Loading", select.LoadingText);

                var scoped = new ElSelect();
                ElConfigScope.SetLocale(scoped, ElLocale.ZhCN);
                Assert.Equal("无数据", scoped.EmptyText);

                ElConfig.DefaultLocale = null;
                Assert.Equal("无数据", select.EmptyText);
            }
            finally
            {
                ElConfig.DefaultLocale = null;
            }
        });
    }

    [Fact]
    public void ConfigScope_Locale_MessageBoxAndPaginationAndDatePicker_UseLocalizedTexts()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var panel = new StackPanel();
            ElConfigScope.SetLocale(panel, ElLocale.EnUS);
            var pagination = new ElPagination { Total = 50, Layout = "total, prev, pager, next, jumper" };
            var picker = new ElDatePicker { Type = ElDatePickerType.Date };
            panel.Children.Add(pagination);
            panel.Children.Add(picker);
            var window = Wpf.ShowOffscreen(panel, 480, 260);
            try
            {
                Wpf.DoEvents();
                var total = Assert.IsType<TextBlock>(pagination.Template!.FindName(ElPagination.PartTotal, pagination));
                Assert.Equal("Total 50", total.Text);
                var pre = Assert.IsType<TextBlock>(pagination.Template.FindName("PART_JumperPre", pagination));
                var post = Assert.IsType<TextBlock>(pagination.Template.FindName("PART_JumperPost", pagination));
                Assert.Equal("Go to", pre.Text);
                Assert.Equal("page", post.Text);

                picker.IsDropDownOpen = true;
                Wpf.DoEvents();
                var confirm = M4TestUtil.FindDescendants<Button>(window).FirstOrDefault(b => Equals(b.Content, "OK"));
                Assert.NotNull(confirm);
                Assert.Contains(M4TestUtil.FindDescendants<Button>(window), b => Equals(b.Content, "Today"));
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void ConfigScope_Theme_AppliesTokensLocally_AndClears()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            try
            {
                var border = new Border();
                var button = new ElButton { Content = "ok" };
                border.Child = button;

                ElConfigScope.SetTheme(border, ElThemes.Compact);
                Assert.Same(ElThemes.Compact, ElConfigScope.GetTheme(border));
                Assert.Same(ElThemes.Compact, ElConfigScope.GetTheme(button));
                Assert.Contains(border.Resources.MergedDictionaries, d => Equals(d["ElCornerRadiusBase"], new CornerRadius(2)));
                Assert.True(border.Resources.Contains("ElBrushPrimary"));

                ElConfigScope.ClearTheme(border);
                Assert.Null(ElConfigScope.GetTheme(border));
                Assert.DoesNotContain(border.Resources.MergedDictionaries, d => Equals(d["ElCornerRadiusBase"], new CornerRadius(2)));
            }
            finally
            {
                ElTheme.Apply(ElThemes.Light);
            }
        });
    }

    [Fact]
    public void ThemeSerializer_RoundTripsBuiltInThemes()
    {
        foreach (var theme in ElThemes.BuiltIn)
        {
            var json = ElThemeSerializer.Serialize(theme);
            var restored = ElThemeSerializer.Deserialize(json);
            Assert.Equal(theme.Name, restored.Name);
            Assert.Equal(theme.Mode, restored.Mode);
            Assert.Equal(theme.Primary, restored.Primary);
            Assert.Equal(theme.Description, restored.Description);
            Assert.Equal(theme.Success, restored.Success);
            Assert.Equal(theme.Warning, restored.Warning);
            Assert.Equal(theme.Danger, restored.Danger);
            Assert.Equal(theme.Info, restored.Info);
            Assert.Equal(theme.ColorOverrides.OrderBy(p => p.Key), restored.ColorOverrides.OrderBy(p => p.Key));
            Assert.Equal(theme.TokenOverrides.Count, restored.TokenOverrides.Count);
            Assert.Equal(ElThemeSerializer.Serialize(restored), json);
        }

        var rounded = ElThemeSerializer.Deserialize(ElThemeSerializer.Serialize(ElThemes.Rounded));
        var shadow = Assert.IsType<DropShadowEffect>(rounded.TokenOverrides["ElShadowBase"]);
        Assert.Equal(24d, shadow.BlurRadius);
        Assert.Equal(4d, shadow.ShadowDepth);
    }

    [Fact]
    public void ThemeSerializer_RoundTripsCustomTheme_AndApplies()
    {
        Wpf.EnsureTheme();
        var custom = ElThemeDefinition
            .Create("CustomBrand", ElThemeMode.Dark, ElPalette.FromHex("#123456"))
            .WithDescription("自定义品牌")
            .WithSemanticColors(ElPalette.FromHex("#11AA22"), ElPalette.FromHex("#DDA500"), ElPalette.FromHex("#CC2233"), ElPalette.FromHex("#556677"))
            .WithColor("Border", ElPalette.FromHex("#334455"))
            .WithColor("BgBase", ElPalette.FromHex("#101010"), ElThemeMode.Dark)
            .WithToken("ElCornerRadiusBase", 9d)
            .WithToken("ElButtonPaddingDefault", new Thickness(12, 0, 12, 0))
            .WithToken("ElCardPadding", new Thickness(18, 16, 18, 16));

        var json = ElThemeSerializer.Serialize(custom);
        var restored = ElThemeSerializer.Deserialize(json);
        Assert.Equal("CustomBrand", restored.Name);
        Assert.Equal(ElThemeMode.Dark, restored.Mode);
        Assert.Equal(ElPalette.FromHex("#123456"), restored.Primary);
        Assert.Equal(ElPalette.FromHex("#334455"), restored.ColorOverrides["Border"]);
        Assert.Equal(ElPalette.FromHex("#101010"), restored.ModeColorOverrides[ElThemeMode.Dark]["BgBase"]);
        Assert.Equal(9d, restored.TokenOverrides["ElCornerRadiusBase"]);
        Assert.Equal(new Thickness(12, 0, 12, 0), restored.TokenOverrides["ElButtonPaddingDefault"]);
        Assert.Equal(new Thickness(18, 16, 18, 16), restored.TokenOverrides["ElCardPadding"]);

        Wpf.Run(() =>
        {
            try
            {
                ElTheme.Apply(restored);
                Assert.Equal("CustomBrand", ElTheme.CurrentTheme.Name);
                var app = Application.Current!;
                Assert.Equal(new CornerRadius(9), app.TryFindResource("ElCornerRadiusBase"));
                Assert.Equal(new Thickness(12, 0, 12, 0), app.TryFindResource("ElButtonPaddingDefault"));
            }
            finally
            {
                ElTheme.Apply(ElThemes.Light);
            }
        });
    }

    [Fact]
    public void ThemeSerializer_RejectsInvalidJson()
    {
        Assert.Throws<ArgumentException>(() => ElThemeSerializer.Deserialize(" "));
        Assert.Throws<FormatException>(() => ElThemeSerializer.Deserialize("{ not json"));
        Assert.Throws<FormatException>(() => ElThemeSerializer.Deserialize("{}"));
        Assert.Throws<FormatException>(() => ElThemeSerializer.Deserialize("{\"name\":\"x\",\"mode\":\"Unknown\"}"));
        Assert.Throws<FormatException>(() => ElThemeSerializer.Deserialize("{\"name\":\"x\",\"primary\":\"zzz\"}"));
        Assert.Throws<FormatException>(() => ElThemeSerializer.Deserialize("{\"name\":\"x\",\"tokens\":{\"ElCornerRadiusBase\":{\"$type\":\"Thickness\",\"value\":[1]}}}"));
    }

    [Fact]
    public void ThemeSerializer_RejectsWrongTypesAndUnsafeStyleUris()
    {
        Assert.Throws<FormatException>(() => ElThemeSerializer.Deserialize("{\"name\":123}"));
        Assert.Throws<FormatException>(() => ElThemeSerializer.Deserialize("{\"name\":\"x\",\"primary\":42}"));
        Assert.Throws<FormatException>(() => ElThemeSerializer.Deserialize("{\"name\":\"x\",\"mode\":true,\"primary\":\"#112233\"}"));
        Assert.Throws<FormatException>(() => ElThemeSerializer.Deserialize("{\"name\":\"x\",\"primary\":\"#112233\",\"colors\":[]}"));
        Assert.Throws<FormatException>(() => ElThemeSerializer.Deserialize("{\"name\":\"x\",\"primary\":\"#112233\",\"colors\":{\"Border\":5}}"));
        Assert.Throws<FormatException>(() => ElThemeSerializer.Deserialize("{\"name\":\"x\",\"primary\":\"#112233\",\"modeColors\":{\"Light\":[]}}"));
        Assert.Throws<FormatException>(() => ElThemeSerializer.Deserialize("{\"name\":\"x\",\"primary\":\"#112233\",\"modeColors\":{\"Light\":{\"BgBase\":5}}}"));
        Assert.Throws<FormatException>(() => ElThemeSerializer.Deserialize("{\"name\":\"x\",\"primary\":\"#112233\",\"tokens\":[]}"));
        Assert.Throws<FormatException>(() => ElThemeSerializer.Deserialize("{\"name\":\"x\",\"primary\":\"#112233\",\"tokens\":{\"ElCornerRadiusBase\":{\"$type\":\"Thickness\",\"value\":[1,2,\"x\",4]}}}"));
        Assert.Throws<FormatException>(() => ElThemeSerializer.Deserialize("{\"name\":\"x\",\"primary\":\"#112233\",\"tokens\":{\"ElA\":{\"$type\":\"Shadow\",\"blur\":{},\"depth\":1,\"direction\":0,\"opacity\":1,\"color\":\"#000000\"}}}"));
        Assert.Throws<FormatException>(() => ElThemeSerializer.Deserialize("{\"name\":\"x\",\"primary\":\"#112233\",\"tokens\":{\"ElA\":{\"$type\":123,\"value\":1}}}"));
        Assert.Throws<FormatException>(() => ElThemeSerializer.Deserialize("{\"name\":\"x\",\"primary\":\"#112233\",\"tokens\":{\"ElA\":{\"$type\":\"FontFamily\",\"value\":1}}}"));
        Assert.Throws<FormatException>(() => ElThemeSerializer.Deserialize("{\"name\":\"x\",\"primary\":\"#112233\",\"styles\":\"a.xaml\"}"));
        Assert.Throws<FormatException>(() => ElThemeSerializer.Deserialize("{\"name\":\"x\",\"primary\":\"#112233\",\"styles\":[123]}"));
        Assert.Throws<FormatException>(() => ElThemeSerializer.Deserialize("{\"name\":\"x\",\"primary\":\"#112233\",\"styles\":[\"https://example.com/a.xaml\"]}"));
        Assert.Throws<FormatException>(() => ElThemeSerializer.Deserialize("{\"name\":\"x\",\"primary\":\"#112233\",\"styles\":[\"file:///C:/a.xaml\"]}"));
        Assert.Throws<FormatException>(() => ElThemeSerializer.Deserialize("{\"name\":\"x\",\"primary\":\"#112233\",\"styles\":[\"//example.com/a.xaml\"]}"));

        var allowed = ElThemeSerializer.Deserialize("{\"name\":\"x\",\"primary\":\"#112233\",\"styles\":[\"Themes/Brand.xaml\",\"pack://application:,,,/ElPlus.Wpf;component/Themes/Foundation.xaml\"]}");
        Assert.Equal(2, allowed.StyleDictionaries.Count);
    }

    [Fact]
    public void AutomationPeers_ExposePatternsAndControlTypes()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var panel = new StackPanel();
            var select = new ElSelect { Placeholder = "请选择" };
            var picker = new ElDatePicker { Placeholder = "请选择日期" };
            var treeSelect = new ElTreeSelect { Placeholder = "选择节点" };
            var cascader = new ElCascader { Placeholder = "选择地区" };
            var dialog = new ElDialog { Title = "详情", IsOpen = false };
            var table = new ElTable();
            var tabs = new ElTabs();
            var menu = new ElMenu();
            var tree = new ElTree();
            var pagination = new ElPagination { Total = 20 };
            panel.Children.Add(select);
            panel.Children.Add(picker);
            panel.Children.Add(treeSelect);
            panel.Children.Add(cascader);
            panel.Children.Add(dialog);
            panel.Children.Add(table);
            panel.Children.Add(tabs);
            panel.Children.Add(menu);
            panel.Children.Add(tree);
            panel.Children.Add(pagination);
            var window = Wpf.ShowOffscreen(panel, 420, 420);
            try
            {
                Wpf.DoEvents();
                var selectPeer = Assert.IsType<ElSelectAutomationPeer>(UIElementAutomationPeer.CreatePeerForElement(select));
                Assert.Equal(AutomationControlType.ComboBox, selectPeer.GetAutomationControlType());
                Assert.Equal("请选择", selectPeer.GetName());
                var expand = Assert.IsAssignableFrom<IExpandCollapseProvider>(selectPeer.GetPattern(PatternInterface.ExpandCollapse));
                Assert.Equal(ExpandCollapseState.Collapsed, expand.ExpandCollapseState);
                expand.Expand();
                Assert.True(select.IsDropDownOpen);
                Assert.Equal(ExpandCollapseState.Expanded, expand.ExpandCollapseState);
                expand.Collapse();
                Assert.False(select.IsDropDownOpen);
                var value = Assert.IsAssignableFrom<IValueProvider>(selectPeer.GetPattern(PatternInterface.Value));
                Assert.True(value.IsReadOnly);
                Assert.Throws<InvalidOperationException>(() => value.SetValue("x"));

                var pickerPeer = Assert.IsType<ElDatePickerAutomationPeer>(UIElementAutomationPeer.CreatePeerForElement(picker));
                Assert.Equal(AutomationControlType.ComboBox, pickerPeer.GetAutomationControlType());
                Assert.Equal("请选择日期", pickerPeer.GetName());
                var pickerExpand = Assert.IsAssignableFrom<IExpandCollapseProvider>(pickerPeer.GetPattern(PatternInterface.ExpandCollapse));
                pickerExpand.Expand();
                Assert.True(picker.IsDropDownOpen);
                pickerExpand.Collapse();
                Assert.False(picker.IsDropDownOpen);

                var treeSelectPeer = Assert.IsType<ElTreeSelectAutomationPeer>(UIElementAutomationPeer.CreatePeerForElement(treeSelect));
                Assert.Equal(AutomationControlType.ComboBox, treeSelectPeer.GetAutomationControlType());
                Assert.Equal("选择节点", treeSelectPeer.GetName());

                var cascaderPeer = Assert.IsType<ElCascaderAutomationPeer>(UIElementAutomationPeer.CreatePeerForElement(cascader));
                Assert.Equal(AutomationControlType.ComboBox, cascaderPeer.GetAutomationControlType());
                Assert.Equal("选择地区", cascaderPeer.GetName());

                var dialogPeer = Assert.IsType<ElDialogAutomationPeer>(UIElementAutomationPeer.CreatePeerForElement(dialog));
                Assert.Equal(AutomationControlType.Window, dialogPeer.GetAutomationControlType());
                Assert.Equal("详情", dialogPeer.GetName());
                var windowProvider = Assert.IsAssignableFrom<IWindowProvider>(dialogPeer.GetPattern(PatternInterface.Window));
                Assert.True(windowProvider.IsModal);
                Assert.Equal(WindowVisualState.Minimized, windowProvider.VisualState);
                Assert.Throws<InvalidOperationException>(() => windowProvider.SetVisualState(WindowVisualState.Maximized));
                windowProvider.Close();
                Assert.False(dialog.IsOpen);

                Assert.Equal(AutomationControlType.Table, UIElementAutomationPeer.CreatePeerForElement(table).GetAutomationControlType());
                Assert.Equal(AutomationControlType.Tab, UIElementAutomationPeer.CreatePeerForElement(tabs).GetAutomationControlType());
                Assert.Equal(AutomationControlType.Menu, UIElementAutomationPeer.CreatePeerForElement(menu).GetAutomationControlType());
                Assert.Equal(AutomationControlType.Tree, UIElementAutomationPeer.CreatePeerForElement(tree).GetAutomationControlType());
                Assert.Equal(AutomationControlType.Group, UIElementAutomationPeer.CreatePeerForElement(pagination).GetAutomationControlType());
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }
}
