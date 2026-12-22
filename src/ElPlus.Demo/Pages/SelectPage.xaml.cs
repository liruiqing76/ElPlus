using System.Windows;
using System.Windows.Controls;

namespace ElPlus.Demo.Pages;

public partial class SelectPage : UserControl
{
    private static readonly (string Label, string Value)[] RemoteCities =
    {
        ("北京", "bj"), ("上海", "sh"), ("广州", "gz"), ("深圳", "sz"),
        ("成都", "cd"), ("杭州", "hz"), ("武汉", "wh"), ("西安", "xa"),
    };

    public SelectPage()
    {
        InitializeComponent();
        MultiSelect.SelectedValues = new List<object?> { "bj", "sh" };

        RemoteSelect.RemoteMethod = async keyword =>
        {
            await Task.Delay(250);
            return RemoteCities
                .Where(c => c.Label.Contains(keyword, StringComparison.OrdinalIgnoreCase))
                .Select(c => new ElSelectOption { Label = c.Label, Value = c.Value })
                .ToList();
        };

        for (var i = 1; i <= 500; i++)
        {
            LargeSelect.Options.Add(new ElSelectOption { Label = $"选项 {i:000}", Value = i });
        }
    }

    private void OnCityChanged(object? sender, EventArgs e)
    {
        if (CityStatusText is null)
        {
            return;
        }

        CityStatusText.Text = CitySelect.SelectedValue is null
            ? "尚未选择城市"
            : $"当前选中：{CitySelect.DisplayText}（{CitySelect.SelectedValue}）";
    }

    /// <summary>供截图脚本打开一个下拉面板，便于回归浮层定位与样式。</summary>
    public void OpenDemoDropDown()
    {
        CitySelect.IsDropDownOpen = true;
    }
}
