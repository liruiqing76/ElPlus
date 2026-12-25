using System.Windows.Controls;

namespace ElPlus.Demo.Pages;

public partial class DocsPage : UserControl
{
    private sealed class ApiRow
    {
        public string Control { get; init; } = string.Empty;

        public string Member { get; init; } = string.Empty;

        public string Description { get; init; } = string.Empty;
    }

    private sealed class MappingRow
    {
        public string Vue { get; init; } = string.Empty;

        public string ElPlus { get; init; } = string.Empty;
    }

    public DocsPage()
    {
        InitializeComponent();

        ApiTable.ItemsSource = new[]
        {
            new ApiRow { Control = "ElButton", Member = "Type / Plain / Round / Loading / Size", Description = "类型、朴素按钮、圆角、加载态与三档尺寸" },
            new ApiRow { Control = "ElButton", Member = "Click / Command", Description = "点击事件与命令透传" },
            new ApiRow { Control = "ElInput", Member = "Text / Placeholder / Clearable / ShowPassword", Description = "双向文本、占位、可清空与密码显隐" },
            new ApiRow { Control = "ElInput", Member = "MaxLength / ShowWordLimit / Size", Description = "最大长度、字数统计与三档尺寸" },
            new ApiRow { Control = "ElDialog", Member = "IsOpen / Title / Draggable / BeforeClose", Description = "受控开关、标题、拖拽（带边界钳制）与异步关闭拦截" },
            new ApiRow { Control = "ElDialog", Member = "Opened / Closed", Description = "打开与关闭完成事件" },
        };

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

    private void OnCodeCopied(object? sender, EventArgs e) => CopyStatus.Text = "已复制到剪贴板";
}
