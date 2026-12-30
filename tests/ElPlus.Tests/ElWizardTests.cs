using System.Windows;
using System.Windows.Controls;

namespace ElPlus.Tests;

public class ElWizardTests
{
    [Fact]
    public void Defaults_ShouldBeExpected()
    {
        Wpf.Run(() =>
        {
            var c = new ElWizard();
            Assert.False(c.CanGoPrevious);
            Assert.True(c.CanGoNext);
            Assert.Equal("下一步", c.NextText);
            Assert.Equal("上一步", c.PrevText);
            Assert.Equal("完成", c.FinishText);
        });
    }

    [Fact]
    public void TemplateAndNavigation_ShouldBindButtonsAndRefreshTexts()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var wizard = new ElWizard();
            wizard.Items.Add(new TextBlock { Text = "步骤一" });
            wizard.Items.Add(new TextBlock { Text = "步骤二" });
            wizard.Items.Add(new TextBlock { Text = "步骤三" });
            var window = Wpf.ShowOffscreen(wizard, 420, 260);
            try
            {
                wizard.ApplyTemplate();
                Wpf.DoEvents();
                var prev = Assert.IsAssignableFrom<Button>(wizard.Template!.FindName(ElWizard.PartPrev, wizard));
                var next = Assert.IsAssignableFrom<Button>(wizard.Template!.FindName(ElWizard.PartNext, wizard));
                var header = Assert.IsType<TextBlock>(wizard.Template!.FindName(ElWizard.PartHeader, wizard));
                Assert.Equal("步骤 1/3", header.Text);
                Assert.Equal("上一步", prev.Content);
                Assert.Equal("下一步", next.Content);
                Assert.False(prev.IsEnabled);
                Assert.True(next.IsEnabled);

                // CanGoNext 由调用方控制，切换步骤不得覆盖
                wizard.CanGoNext = false;
                Wpf.DoEvents();
                Assert.False(next.IsEnabled);
                wizard.SelectedIndex = 1;
                Wpf.DoEvents();
                Assert.False(wizard.CanGoNext);
                Assert.False(next.IsEnabled);
                Assert.True(prev.IsEnabled);
                Assert.Equal("步骤 2/3", header.Text);

                wizard.CanGoNext = true;
                next.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent));
                Wpf.DoEvents();
                Assert.Equal(2, wizard.SelectedIndex);
                Assert.Equal("完成", next.Content);

                // 文案后改立即刷新
                wizard.FinishText = "提交";
                wizard.PrevText = "返回";
                Wpf.DoEvents();
                Assert.Equal("提交", next.Content);
                Assert.Equal("返回", prev.Content);

                var finished = 0;
                wizard.Finished += (_, _) => finished++;
                next.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent));
                Assert.Equal(1, finished);
            }
            finally
            {
                window.Close();
                Wpf.DoEvents();
            }
        });
    }

    [Fact]
    public void Texts_ShouldFollowLocale()
    {
        Wpf.EnsureTheme();
        Wpf.Run(() =>
        {
            var previous = ElConfig.DefaultLocale;
            try
            {
                ElConfig.DefaultLocale = ElLocale.EnUS;
                var wizard = new ElWizard();
                wizard.Items.Add("Step A");
                var window = Wpf.ShowOffscreen(wizard, 360, 220);
                try
                {
                    wizard.ApplyTemplate();
                    Wpf.DoEvents();
                    var prev = Assert.IsAssignableFrom<Button>(wizard.Template!.FindName(ElWizard.PartPrev, wizard));
                    var next = Assert.IsAssignableFrom<Button>(wizard.Template!.FindName(ElWizard.PartNext, wizard));
                    var header = Assert.IsType<TextBlock>(wizard.Template!.FindName(ElWizard.PartHeader, wizard));
                    Assert.Equal("Previous", prev.Content);
                    Assert.Equal("Finish", next.Content);
                    Assert.Equal("Step 1/1", header.Text);
                }
                finally
                {
                    window.Close();
                    Wpf.DoEvents();
                }
            }
            finally
            {
                ElConfig.DefaultLocale = previous;
            }
        });
    }
}
