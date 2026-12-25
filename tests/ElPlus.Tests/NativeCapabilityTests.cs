using System.Windows;

namespace ElPlus.Tests;

public class NativeCapabilityTests
{
    [Fact]
    public void SystemMessageOptions_ShouldHaveExpectedDefaults()
    {
        var options = new ElSystemMessageOptions();
        Assert.Equal(string.Empty, options.Message);
        Assert.Equal(string.Empty, options.Title);
        Assert.Equal(ElSystemMessageIcon.Information, options.Icon);
        Assert.Equal(ElSystemMessageButtons.Ok, options.Buttons);
        Assert.Equal(ElSystemMessageDefaultButton.First, options.DefaultButton);
        Assert.False(options.TopMost);
        Assert.Null(options.Owner);
    }

    [Fact]
    public void SystemMessage_ShouldMapButtonsIconsAndDefaultButtonToWin32Flags()
    {
        var ok = ElSystemMessage.BuildFlags(new ElSystemMessageOptions());
        Assert.Equal(0x40u, ok);

        var confirm = ElSystemMessage.BuildFlags(new ElSystemMessageOptions
        {
            Icon = ElSystemMessageIcon.Warning,
            Buttons = ElSystemMessageButtons.YesNoCancel,
            DefaultButton = ElSystemMessageDefaultButton.Second,
            TopMost = true,
        });
        Assert.Equal(0x30u | 0x03u | 0x100u | 0x40000u, confirm);

        var retry = ElSystemMessage.BuildFlags(new ElSystemMessageOptions
        {
            Icon = ElSystemMessageIcon.None,
            Buttons = ElSystemMessageButtons.RetryCancel,
            DefaultButton = ElSystemMessageDefaultButton.Third,
        });
        Assert.Equal(0x05u | 0x200u, retry);

        var error = ElSystemMessage.BuildFlags(new ElSystemMessageOptions
        {
            Icon = ElSystemMessageIcon.Error,
            Buttons = ElSystemMessageButtons.OkCancel,
        });
        Assert.Equal(0x10u | 0x01u, error);
    }

    [Theory]
    [InlineData(0, ElSystemMessageResult.None)]
    [InlineData(1, ElSystemMessageResult.Ok)]
    [InlineData(2, ElSystemMessageResult.Cancel)]
    [InlineData(4, ElSystemMessageResult.Retry)]
    [InlineData(6, ElSystemMessageResult.Yes)]
    [InlineData(7, ElSystemMessageResult.No)]
    public void SystemMessage_ShouldMapWin32Result(int value, ElSystemMessageResult expected)
    {
        Assert.Equal(expected, ElSystemMessage.MapResult(value));
    }

    [Fact]
    public void SystemMessage_ShouldValidateOptionsBeforeCallingNativeApi()
    {
        Assert.Throws<ArgumentNullException>(() => ElSystemMessage.Show((ElSystemMessageOptions)null!));
        Assert.Throws<ArgumentException>(() => ElSystemMessage.Show("   "));
        Assert.Throws<ArgumentException>(() => ElSystemMessage.Show(new ElSystemMessageOptions { Message = "" }));
    }

    [Fact]
    public void SystemNotification_ShouldHaveExpectedDefaultsAndValidateOptions()
    {
        var options = new ElSystemNotificationOptions();
        Assert.Equal(string.Empty, options.Title);
        Assert.Equal(string.Empty, options.Message);
        Assert.Equal(ElSystemNotificationIcon.Information, options.Icon);
        Assert.Equal(TimeSpan.FromSeconds(5), options.Timeout);
        Assert.Equal(ElSystemNotificationOptions.DefaultTimeout, options.Timeout);

        Assert.Throws<ArgumentNullException>(() => ElSystemNotification.Show((ElSystemNotificationOptions)null!));
        Assert.Throws<ArgumentException>(() => ElSystemNotification.Show(" "));
        Assert.Throws<ArgumentException>(() => ElSystemNotification.Show(new ElSystemNotificationOptions { Message = "" }));

        ElSystemNotification.Dismiss();
    }
}
