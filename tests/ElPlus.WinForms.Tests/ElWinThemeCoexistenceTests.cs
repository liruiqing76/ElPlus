using System.Drawing;
using System.Windows.Forms;

namespace ElPlus.WinForms.Tests;

/// <summary>
/// WinForms 主题共存验证（P3-2）：确保 ElWinThemeManager 与 ElWinConfigScope 切换主题时，
/// 原生 WinForms 控件与第三方自定义控件的外观属性不被改写，且局部主题作用域互不串扰。
/// </summary>
public class ElWinThemeCoexistenceTests
{
    [Fact]
    public void NativeAndThirdPartyControls_ShouldNotBeMutatedByThemeSwitches()
    {
        WinFormsTestHost.Run(() =>
        {
            try
            {
                ElWinThemeManager.Reset();

                using var form = new Form { Size = new Size(420, 240) };
                var customBg = Color.FromArgb(255, 18, 52, 86);
                var customFg = Color.FromArgb(255, 240, 240, 240);
                using var customFont = new Font("Segoe UI", 10f, FontStyle.Italic);

                var nativeButton = new Button
                {
                    Text = "Native",
                    BackColor = customBg,
                    ForeColor = customFg,
                    Font = customFont,
                };
                var nativeTextBox = new TextBox
                {
                    Text = "NativeInput",
                    BackColor = customBg,
                    ForeColor = customFg,
                };
                var thirdPartyPanel = new Panel
                {
                    BackColor = Color.CadetBlue,
                };
                var elButton = new ElButton { Text = "ElPlus" };
                var elInput = new ElInput { Placeholder = "ElPlus Input" };

                form.Controls.AddRange([nativeButton, nativeTextBox, thirdPartyPanel, elButton, elInput]);

                ElWinThemeManager.Apply("Dark");
                ElWinThemeManager.SetPrimaryColor(ElColor.FromHex("#722ED1"));
                ElWinThemeManager.Apply("Ocean");
                ElWinThemeManager.ToggleMode();

                // 原生与第三方控件外观属性纹丝不动
                Assert.Equal(customBg, nativeButton.BackColor);
                Assert.Equal(customFg, nativeButton.ForeColor);
                Assert.Equal(10f, nativeButton.Font.Size);
                Assert.Equal(FontStyle.Italic, nativeButton.Font.Style);
                Assert.Equal(customBg, nativeTextBox.BackColor);
                Assert.Equal(Color.CadetBlue, thirdPartyPanel.BackColor);

                // ElPlus 控件准确解析最新全局主题
                var resolved = ElWinThemeManager.ResolveFor(elButton);
                Assert.Equal(ElWinThemeManager.Current.Mode, resolved.Mode);
                Assert.Equal(ElWinThemeManager.Current.Color("Primary"), resolved.Color("Primary"));
            }
            finally
            {
                ElWinThemeManager.Reset();
            }
        });
    }

    [Fact]
    public void LocalScopeTheme_ShouldNotAffectSiblingsOrNativeControls()
    {
        WinFormsTestHost.Run(() =>
        {
            try
            {
                ElWinThemeManager.Reset();

                using var root = new Panel();
                var darkContainer = new Panel();
                var darkElButton = new ElButton();
                var darkNativeLabel = new Label { BackColor = Color.Moccasin };
                darkContainer.Controls.AddRange([darkElButton, darkNativeLabel]);

                var lightContainer = new Panel();
                var lightElButton = new ElButton();
                lightContainer.Controls.Add(lightElButton);

                root.Controls.AddRange([darkContainer, lightContainer]);

                ElWinConfigScope.SetTheme(darkContainer, ElBuiltInThemes.Dark);

                var darkTheme = ElWinThemeManager.ResolveFor(darkElButton);
                var lightTheme = ElWinThemeManager.ResolveFor(lightElButton);

                Assert.Equal(ElThemeMode.Dark, darkTheme.Mode);
                Assert.Equal(ElThemeMode.Light, lightTheme.Mode);
                Assert.Equal(Color.Moccasin, darkNativeLabel.BackColor);
            }
            finally
            {
                ElWinThemeManager.Reset();
            }
        });
    }
}
