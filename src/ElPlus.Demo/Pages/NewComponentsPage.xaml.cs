using System.Windows;
using System.Windows.Controls;

namespace ElPlus.Demo.Pages;

public partial class NewComponentsPage : UserControl
{
    public NewComponentsPage()
    {
        InitializeComponent();
        CodePin.InputText("12");
    }

    private void OnNoticeClosed(object sender, RoutedEventArgs e) =>
        NoticeStatus.Text = "公告条状态：已关闭（Visibility=Collapsed）";

    private void OnPinChanged(object? sender, EventArgs e) =>
        PinStatus.Text = $"验证码：{(string.IsNullOrEmpty(CodePin.Value) ? "未输入" : CodePin.Value)}";

    private void OnPinCompleted(object? sender, EventArgs e) =>
        PinStatus.Text = $"验证码输入完成：{CodePin.Value}";
}
