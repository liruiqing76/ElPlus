using System.Windows;
using ElPlus;

namespace ElPlus.WeChatDemo;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        // SDD 实现要点：先装载 ElPlus 令牌与默认控件样式，再叠加微信配色主题。
        ElTheme.Apply(this);
        ElTheme.SetPrimaryColor(ElPalette.FromHex("#07C160"));

        var window = new MainWindow();
        MainWindow = window;
        window.Show();
    }
}
