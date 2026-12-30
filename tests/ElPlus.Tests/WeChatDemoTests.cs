using System.ComponentModel;
using System.IO;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Xml.Linq;
using ElPlus.WeChatDemo;
using ElPlus.WeChatDemo.Models;
using ElPlus.WeChatDemo.ViewModels;

namespace ElPlus.Tests;

/// <summary>微信风格示例项目的基础测试：ViewModel 行为、XAML 规范守卫与真实窗口模板装载。</summary>
public class WeChatDemoTests
{
    private static readonly string Root = FindRoot();

    private static readonly Regex HexColor = new("#[0-9a-fA-F]{8}|#[0-9a-fA-F]{6}", RegexOptions.Compiled);

    [Fact]
    public void SearchText_ShouldFilterSessionsView()
    {
        var vm = new MainViewModel();
        var all = vm.SessionsView.Cast<ChatSession>().ToList();
        Assert.True(all.Count >= 5);

        vm.SearchText = "设计";
        var filtered = vm.SessionsView.Cast<ChatSession>().ToList();
        var hit = Assert.Single(filtered);
        Assert.Equal("产品设计群", hit.Name);

        vm.SearchText = "zzz-not-found";
        Assert.Empty(vm.SessionsView.Cast<ChatSession>().ToList());

        vm.SearchText = string.Empty;
        Assert.Equal(all.Count, vm.SessionsView.Cast<ChatSession>().Count());
    }

    [Fact]
    public void SendMessage_ShouldAppendTrimmedMessageMoveSessionToTopAndUpdateUnread()
    {
        var vm = new MainViewModel();
        var target = vm.Sessions[1];
        vm.SelectedSession = target;
        Assert.Equal(0, target.UnreadCount);

        vm.Draft = "  你好 ElPlus  ";
        Assert.True(vm.CanSend);
        vm.SendMessage();

        Assert.Equal(string.Empty, vm.Draft);
        Assert.Same(target, vm.Sessions[0]);
        Assert.Equal("你好 ElPlus", target.LastMessage);
        var sent = Assert.IsType<ChatMessage>(target.Messages[^1]);
        Assert.Equal("你好 ElPlus", sent.Text);
        Assert.Equal("我", sent.SenderName);
        Assert.Equal(MessageDirection.Outgoing, sent.Direction);
    }

    [Fact]
    public void XamlAndCodeBehind_ShouldNotHardcodeColorsOrUseStaticBrushResources()
    {
        var xaml = File.ReadAllText(Path.Combine(Root, "src", "ElPlus.WeChatDemo", "MainWindow.xaml"));
        var codeBehind = File.ReadAllText(Path.Combine(Root, "src", "ElPlus.WeChatDemo", "MainWindow.xaml.cs"));
        var viewModel = File.ReadAllText(Path.Combine(Root, "src", "ElPlus.WeChatDemo", "ViewModels", "MainViewModel.cs"));
        var models = File.ReadAllText(Path.Combine(Root, "src", "ElPlus.WeChatDemo", "Models", "ChatModels.cs"));

        Assert.False(HexColor.IsMatch(xaml), "MainWindow.xaml 不应出现颜色字面量。");
        Assert.False(HexColor.IsMatch(codeBehind), "MainWindow.xaml.cs 不应出现颜色字面量。");
        Assert.False(HexColor.IsMatch(viewModel), "MainViewModel.cs 不应出现颜色字面量。");
        Assert.DoesNotContain("Brushes.Gray", models);

        Assert.DoesNotMatch(new Regex(@"\{StaticResource\s+Wc\w+Brush\s*\}"), xaml);
        Assert.DoesNotContain("WcSessionListStyle", xaml);
        Assert.DoesNotContain("FallbackValue=#", xaml);
        Assert.Contains("{DynamicResource WcRailBrush}", xaml);
        Assert.Contains("ItemsSource=\"{Binding SessionsView}\"", xaml);
        Assert.Contains("EmptyText=\"暂无会话\"", xaml);

        var doc = XDocument.Parse(xaml);
        XNamespace el = "https://elplus.dev/wpf";
        foreach (var icon in doc.Descendants(el + "ElIcon"))
        {
            Assert.Null(icon.Attribute("Style"));
        }

        var listBoxes = doc.Descendants(el + "ElListBox").ToList();
        Assert.Equal(2, listBoxes.Count);
        Assert.All(listBoxes, box => Assert.Null(box.Attribute("Style")));
    }

    [Fact]
    public void MainWindow_ShouldLoadWithDefaultListBoxTemplateAndEmptyPart()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var app = Application.Current!;
            var wechatResources = new ResourceDictionary
            {
                Source = new Uri("pack://application:,,,/ElPlus.WeChatDemo;component/Styles/WeChat.xaml"),
            };
            app.Resources.MergedDictionaries.Add(wechatResources);
            MainWindow? window = null;
            try
            {
                window = new MainWindow
                {
                    Width = 1120,
                    Height = 720,
                    WindowStartupLocation = WindowStartupLocation.Manual,
                    Left = -3000,
                    Top = -3000,
                    ShowInTaskbar = false,
                    ShowActivated = false,
                };
                window.Show();
                Wpf.DoEvents();

                var sessionList = Assert.IsType<ElListBox>(window.FindName("SessionList"));
                var contactList = Assert.IsType<ElListBox>(window.FindName("ContactList"));
                sessionList.ApplyTemplate();
                contactList.ApplyTemplate();

                Assert.NotNull(sessionList.Template);
                Assert.NotNull(sessionList.Template!.FindName(ElListBox.PartEmpty, sessionList));
                Assert.NotNull(contactList.Template);
                Assert.NotNull(contactList.Template!.FindName(ElListBox.PartEmpty, contactList));
                Assert.True(VirtualizingPanel.GetIsVirtualizing(sessionList));
                Assert.True(ScrollViewer.GetCanContentScroll(sessionList));
                Assert.IsAssignableFrom<ICollectionView>(sessionList.ItemsSource);
                Assert.NotNull(sessionList.ItemContainerStyle);
                Assert.NotNull(sessionList.ItemContainerStyle!.BasedOn);
                Assert.Same(app.TryFindResource("ElListBoxItemStyle"), sessionList.ItemContainerStyle.BasedOn);
            }
            finally
            {
                window?.Close();
                Wpf.DoEvents();
                app.Resources.MergedDictionaries.Remove(wechatResources);
            }
        });
    }

    private static string FindRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null)
        {
            if (File.Exists(Path.Combine(dir.FullName, "ElPlus.sln")))
            {
                return dir.FullName;
            }

            dir = dir.Parent;
        }

        throw new InvalidOperationException("找不到 ElPlus.sln，无法定位仓库根目录。");
    }
}
