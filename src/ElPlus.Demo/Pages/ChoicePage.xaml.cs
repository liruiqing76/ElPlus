using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;

namespace ElPlus.Demo.Pages;

public partial class ChoicePage : UserControl
{
    public ChoicePage()
    {
        InitializeComponent();
        HobbyGroup.SelectedValues = new List<object?> { "read", "code" };
        StackGroup.SelectedValues = new List<object?> { "wpf" };

        GenderGroup.SelectedValue = "female";
        GenderGroup.AddHandler(ToggleButton.CheckedEvent, new RoutedEventHandler((_, _) =>
            GenderText.Text = GenderGroup.SelectedValue?.ToString() ?? "未选择"));
        ModeGroup.SelectedValue = "standard";
        ModeGroup.AddHandler(ToggleButton.CheckedEvent, new RoutedEventHandler((_, _) =>
            ModeText.Text = ModeGroup.SelectedValue?.ToString() ?? "未选择"));
    }

    private void OnHobbyChanged(object? sender, EventArgs e)
    {
        var values = HobbyGroup.SelectedValues?.Cast<object?>().Select(v => v?.ToString()) ?? Array.Empty<string?>();
        var list = values.ToList();
        HobbyText.Text = list.Count == 0 ? "已选：无" : $"已选：{string.Join(", ", list)}";
    }

    private void OnSwitchChanged(object sender, RoutedEventArgs e)
    {
        if (SwitchText is not null)
        {
            SwitchText.Text = NotifySwitch.IsChecked == true ? "通知：已开启" : "通知：已关闭";
        }
    }
}
