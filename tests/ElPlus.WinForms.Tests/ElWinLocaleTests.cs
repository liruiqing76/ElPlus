using System.Drawing;
using System.Windows.Forms;

namespace ElPlus.WinForms.Tests;

/// <summary>
/// WinForms 本地化验证（P1-1）：默认语言包、8 套语言键集合一致性、语言切换后的控件文案、
/// 显式赋值优先级以及 <see cref="ElControlBase"/> 的语言切换通知。
/// </summary>
public class ElWinLocaleTests
{
    [Fact]
    public void Default_ShouldBeZhCN()
    {
        WinFormsTestHost.Run(() =>
        {
            Assert.Equal("zh-CN", ElWinLocale.Current.Name);
            Assert.Equal("暂无数据", ElWinLocale.Current.EmptyText);
            Assert.Equal(ElLocaleData.ZhCN["el.common.empty"], ElWinLocale.Current.EmptyText);
        });
    }

    [Fact]
    public void AllLanguages_ShouldExposeSameKeys()
    {
        var expected = ElLocaleData.ZhCN.Keys.OrderBy(key => key, StringComparer.Ordinal).ToArray();
        Assert.NotEmpty(expected);
        foreach (var name in ElLocaleData.Names)
        {
            var pack = ElLocaleData.Get(name);
            Assert.NotNull(pack);
            Assert.Equal(expected.Length, pack!.Count);
            foreach (var key in expected)
            {
                Assert.True(pack.ContainsKey(key), $"{name} 缺少键 {key}");
                Assert.False(string.IsNullOrWhiteSpace(pack[key]), $"{name} 的 {key} 为空");
            }
        }
    }

    [Fact]
    public void Apply_EnUS_ShouldSwitchControlDefaults()
    {
        WinFormsTestHost.Run(() =>
        {
            try
            {
                ElWinLocale.Apply("en-US");

                using var empty = new ElEmpty();
                using var select = new ElSelect();
                using var popconfirm = new ElPopconfirm();
                using var transfer = new ElTransfer();
                using var markdown = new ElMarkdown();
                using var calendar = new ElCalendar { Value = new DateTime(2026, 12, 1) };

                Assert.Equal(ElWinLocale.EnUS.EmptyText, empty.Description);
                Assert.Equal(ElWinLocale.EnUS.SelectPlaceholderText, select.Placeholder);
                Assert.Equal(ElWinLocale.EnUS.PopconfirmText, popconfirm.Title);
                Assert.Equal(ElWinLocale.EnUS.TransferLeftTitleText, transfer.LeftTitle);
                Assert.Equal(ElWinLocale.EnUS.TransferRightTitleText, transfer.RightTitle);
                Assert.Equal(ElWinLocale.EnUS.MarkdownPreviewText, markdown.PreviewText);
                Assert.Equal(ElWinLocale.EnUS.CalendarYearMonth(2026, 12), calendar.HeaderText);
            }
            finally
            {
                ElWinLocale.Reset();
            }
        });
    }

    [Fact]
    public void ExplicitValues_ShouldWinOverLocale()
    {
        WinFormsTestHost.Run(() =>
        {
            try
            {
                ElWinLocale.Apply("ja-JP");
                using var empty = new ElEmpty { Description = "自定义文案" };
                using var select = new ElSelect { Placeholder = "自定义占位" };

                Assert.Equal("自定义文案", empty.Description);
                Assert.Equal("自定义占位", select.Placeholder);

                ElWinLocale.Apply("en-US");
                Assert.Equal("自定义文案", empty.Description);
                Assert.Equal("自定义占位", select.Placeholder);
            }
            finally
            {
                ElWinLocale.Reset();
            }
        });
    }

    [Fact]
    public void LocaleChanged_ShouldNotifyAndRedrawControls()
    {
        WinFormsTestHost.Run(() =>
        {
            try
            {
                using var probe = new LocaleProbe();

                ElWinLocale.Apply("en-US");
                Assert.Equal(1, probe.LocaleChanges);

                ElWinLocale.Apply("en-US");
                Assert.Equal(1, probe.LocaleChanges);

                ElWinLocale.Reset();
                Assert.Equal(2, probe.LocaleChanges);
            }
            finally
            {
                ElWinLocale.Reset();
            }
        });
    }

    [Fact]
    public void Apply_UnknownName_ShouldFallBackToZhCN()
    {
        WinFormsTestHost.Run(() =>
        {
            try
            {
                ElWinLocale.Apply("xx-YY");
                Assert.Same(ElWinLocale.ZhCN, ElWinLocale.Current);
                ElWinLocale.Apply((string?)null);
                Assert.Same(ElWinLocale.ZhCN, ElWinLocale.Current);
                Assert.Null(ElWinLocale.FromName("  "));
            }
            finally
            {
                ElWinLocale.Reset();
            }
        });
    }

    [Fact]
    public void With_ShouldOverrideSingleKey()
    {
        var locale = ElWinLocale.ZhCN.With(("el.common.empty", "空空如也"));
        Assert.Equal("空空如也", locale.EmptyText);
        Assert.Equal(ElWinLocale.ZhCN.NoDataText, locale.NoDataText);
        Assert.NotEqual(ElWinLocale.ZhCN.EmptyText, locale.EmptyText);
    }

    [Fact]
    public void MessageAndDialogDefaults_ShouldFollowLocale()
    {
        WinFormsTestHost.Run(() =>
        {
            try
            {
                ElWinLocale.Apply("en-US");
                var options = new ElDialogOptions();
                Assert.Equal(string.Empty, options.ConfirmText);
                Assert.Equal(string.Empty, options.CancelText);
                Assert.Equal("OK", ElWinLocale.Current.ConfirmText);
                Assert.Equal("Cancel", ElWinLocale.Current.CancelText);
                Assert.Equal("Alert", ElWinLocale.Current.AlertTitleText);
            }
            finally
            {
                ElWinLocale.Reset();
            }
        });
    }

    private sealed class LocaleProbe : ElControlBase
    {
        public int LocaleChanges { get; private set; }

        protected override void OnLocaleChanged()
        {
            LocaleChanges++;
            base.OnLocaleChanged();
        }

        protected override void Render(Graphics g, ElWinTheme theme, RectangleF bounds)
        {
        }
    }
}
