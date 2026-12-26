using System.Windows.Controls;

namespace ElPlus.Demo.Pages;

public partial class DocsPage : UserControl
{
    private sealed class MappingRow
    {
        public string Vue { get; init; } = string.Empty;

        public string ElPlus { get; init; } = string.Empty;
    }

    public DocsPage()
    {
        InitializeComponent();

        // 控件 API 目录：数据由 tools/ElPlus.ApiGen 从 XML 文档注释生成（ElApiCatalog.g.cs）
        ApiControlList.ItemsSource = ElApiCatalog.Controls;
        ApiControlList.SelectedIndex = 0;

        MappingTable.ItemsSource = new[]
        {
            new MappingRow { Vue = "<el-button type=\"primary\" @click=\"save\">保存</el-button>", ElPlus = "<el:ElButton Type=\"Primary\" Content=\"保存\" Click=\"OnSave\" />" },
            new MappingRow { Vue = "<el-input v-model=\"name\" clearable />", ElPlus = "<el:ElInput Text=\"{Binding Name, Mode=TwoWay}\" Clearable=\"True\" />" },
            new MappingRow { Vue = "<el-dialog v-model=\"visible\" title=\"编辑\" />", ElPlus = "<el:ElDialog IsOpen=\"{Binding Visible, Mode=TwoWay}\" Title=\"编辑\" />" },
            new MappingRow { Vue = "<el-table :data=\"rows\">...</el-table>", ElPlus = "<el:ElTable ItemsSource=\"{Binding Rows}\">…ElTableColumn…</el:ElTable>" },
            new MappingRow { Vue = "v-if / v-show", ElPlus = "Visibility 绑定或 BooleanToVisibilityConverter" },
            new MappingRow { Vue = "scoped slot / render-content", ElPlus = "CellTemplate / ItemTemplate / NodeTemplate 等 DataTemplate" },
        };
    }

    private void OnApiControlSelected(object sender, SelectionChangedEventArgs e)
    {
        if (ApiControlList.SelectedItem is not ElApiControl control)
        {
            return;
        }

        ApiControlName.Text = control.Name;
        ApiControlSummary.Text = string.IsNullOrWhiteSpace(control.Summary)
            ? "暂无类级说明（XML 文档注释未覆盖）。"
            : $"何时使用：{control.Summary}";
        ApiMemberTable.ItemsSource = control.Members;
    }

    private void OnCodeCopied(object? sender, EventArgs e) => CopyStatus.Text = "已复制到剪贴板";
}
