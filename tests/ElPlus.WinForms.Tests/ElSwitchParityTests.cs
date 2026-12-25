namespace ElPlus.WinForms.Tests;

/// <summary>
/// <see cref="ElSwitch"/> 与 WPF 版对齐的属性 / 行为测试：
/// 值映射（ActiveValue / InactiveValue）、轨道内文字、加载态、切换前回调与图标字形。
/// </summary>
public class ElSwitchParityTests
{
    [Fact]
    public void Value_ShouldMapToChecked()
    {
        WinFormsTestHost.Run(() =>
        {
            var toggle = new ElSwitch();
            Assert.False(toggle.Checked);
            Assert.Equal(false, toggle.Value);

            toggle.Value = true;
            Assert.True(toggle.Checked);
            Assert.Equal(true, toggle.Value);

            toggle.Value = false;
            Assert.False(toggle.Checked);
        });
    }

    [Fact]
    public void CustomValueMapping_ShouldRoundTrip()
    {
        WinFormsTestHost.Run(() =>
        {
            var toggle = new ElSwitch { ActiveValue = "on", InactiveValue = "off" };

            toggle.Value = "on";
            Assert.True(toggle.Checked);

            toggle.Value = "off";
            Assert.False(toggle.Checked);

            toggle.Checked = true;
            Assert.Equal("on", toggle.Value);
        });
    }

    [Fact]
    public void CheckedChange_ShouldRefreshValue()
    {
        WinFormsTestHost.Run(() =>
        {
            var toggle = new ElSwitch { ActiveValue = 1, InactiveValue = 0 };
            var seen = new List<object?>();
            toggle.CheckedChanged += (_, _) => seen.Add(toggle.Value);

            toggle.Checked = true;
            toggle.Checked = false;

            Assert.Equal(new object?[] { 1, 0 }, seen.ToArray());
        });
    }

    [Fact]
    public void Loading_ShouldBlockToggle()
    {
        WinFormsTestHost.Run(() =>
        {
            var toggle = new ElSwitch { Loading = true };
            toggle.Toggle();
            Assert.False(toggle.Checked);

            toggle.Loading = false;
            toggle.Toggle();
            Assert.True(toggle.Checked);
        });
    }

    [Fact]
    public void BeforeChange_AllowsToggle()
    {
        WinFormsTestHost.Run(() =>
        {
            var toggle = new ElSwitch { BeforeChange = _ => Task.FromResult(true) };
            toggle.Toggle();
            Assert.True(toggle.Checked);
        });
    }

    [Fact]
    public void BeforeChange_BlocksToggle()
    {
        WinFormsTestHost.Run(() =>
        {
            var toggle = new ElSwitch { BeforeChange = _ => Task.FromResult(false) };
            toggle.Toggle();
            Assert.False(toggle.Checked);
        });
    }

    [Fact]
    public void InlinePrompt_And_Icons_ShouldRoundTrip()
    {
        WinFormsTestHost.Run(() =>
        {
            var toggle = new ElSwitch { ActiveText = "开", InactiveText = "关" };
            Assert.False(toggle.InlinePrompt);
            Assert.Equal(string.Empty, toggle.ActiveIcon);
            Assert.Equal(string.Empty, toggle.InactiveIcon);

            toggle.InlinePrompt = true;
            toggle.ActiveIcon = "✓";
            toggle.InactiveIcon = "✕";

            Assert.True(toggle.InlinePrompt);
            Assert.Equal("✓", toggle.ActiveIcon);
            Assert.Equal("✕", toggle.InactiveIcon);

            toggle.ActiveIcon = null!;
            Assert.Equal(string.Empty, toggle.ActiveIcon);
        });
    }

    [Fact]
    public void Size_ShouldFollowScope()
    {
        WinFormsTestHost.Run(() =>
        {
            var toggle = new ElSwitch();
            using var form = WinFormsTestHost.ShowOffscreen(toggle, 320, 120);

            Assert.Equal(ElSize.Default, toggle.EffectiveSize);
            var defaultHeight = toggle.Height;
            Assert.Equal(20, defaultHeight);

            // 作用域只影响解析结果；InvalidateSubtree 的重排是异步的，这里不断言高度。
            ElWinSizeScope.SetSize(toggle, ElSize.Large);
            Assert.Equal(ElSize.Large, toggle.EffectiveSize);

            // 控件自身档位是同步生效的，可断言实际高度。
            toggle.ControlSize = ElSize.Small;
            Assert.Equal(ElSize.Small, toggle.EffectiveSize);
            Assert.Equal(16, toggle.Height);

            toggle.ControlSize = ElSize.Large;
            Assert.Equal(24, toggle.Height);
        });
    }
}
