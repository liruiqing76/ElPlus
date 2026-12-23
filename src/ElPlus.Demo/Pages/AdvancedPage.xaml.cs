using System.Windows;
using System.Windows.Controls;

namespace ElPlus.Demo.Pages;

public partial class AdvancedPage : UserControl
{
    public AdvancedPage()
    {
        InitializeComponent();
        SetupCascader();
        SetupTreeSelect();
        SetupAutoComplete();
        SetupUpload();
        SetupTransfer();
        SetupColorPicker();
    }

    // ── 截图脚本驱动 ─────────────────────────────────────────────

    /// <summary>展开级联选择面板（截图脚本使用）。</summary>
    public void OpenCascaderDemo() => DemoCascader.IsDropDownOpen = true;

    /// <summary>展开级联多选面板（截图脚本使用）。</summary>
    public void OpenCascaderMultiDemo() => DemoCascaderMulti.IsDropDownOpen = true;

    /// <summary>展开树形选择面板（截图脚本使用）。</summary>
    public void OpenTreeSelectDemo() => DemoTreeSelect.IsDropDownOpen = true;

    /// <summary>触发自动补全下拉（截图脚本使用，模拟键入「北」）。</summary>
    public void OpenAutoCompleteDemo()
    {
        if (DemoAuto.Template?.FindName(ElAutoComplete.PartTextBox, DemoAuto) is TextBox box)
        {
            box.Text = "北";
        }
    }

    /// <summary>展开颜色选择面板（截图脚本使用）。</summary>
    public void OpenColorPickerDemo() => DemoColor.IsDropDownOpen = true;

    /// <summary>关闭所有下拉面板并重置状态（截图脚本在每步之间调用）。</summary>
    public void ResetDemos()
    {
        DemoCascader.IsDropDownOpen = false;
        DemoCascaderMulti.IsDropDownOpen = false;
        DemoCascaderLazy.IsDropDownOpen = false;
        DemoTreeSelect.IsDropDownOpen = false;
        DemoTreeSelectMulti.IsDropDownOpen = false;
        DemoTreeSelectLazy.IsDropDownOpen = false;
        DemoAuto.IsDropDownOpen = false;
        DemoAutoAsync.IsDropDownOpen = false;
        DemoColor.IsDropDownOpen = false;
        DemoColorAlpha.IsDropDownOpen = false;
        DemoColorPredefine.IsDropDownOpen = false;
        if (Window.GetWindow(this) is { } window)
        {
            OverlayManager.CloseAll(window);
        }
    }

    // ── 级联 ─────────────────────────────────────────────────────

    private void SetupCascader()
    {
        foreach (var option in BuildRegions())
        {
            DemoCascader.Options.Add(option);
        }

        foreach (var option in BuildRegions())
        {
            DemoCascaderMulti.Options.Add(option);
        }

        DemoCascader.SelectionChanged += (_, _) =>
            CascaderStatusText.Text = DemoCascader.HasSelection ? $"已选择：{DemoCascader.DisplayText}" : "未选择地区";
        DemoCascaderMulti.SelectionChanged += (_, _) =>
            CascaderStatusText.Text = DemoCascaderMulti.HasSelection
                ? $"多选：{string.Join("、", DemoCascaderMulti.SelectedLabels)}"
                : "未选择地区";

        var lazyRoot = new ElCascaderOption { Label = "在线加载", Value = "online", IsLeaf = false };
        DemoCascaderLazy.Options.Add(lazyRoot);
        DemoCascaderLazy.LazyLoad = async option =>
        {
            await Task.Delay(300);
            return new[]
            {
                new ElCascaderOption { Label = "子节点 A", Value = "a" },
                new ElCascaderOption { Label = "子节点 B", Value = "b" },
            };
        };
    }

    private static List<ElCascaderOption> BuildRegions()
    {
        var huadong = new ElCascaderOption { Label = "华东", Value = "huadong" };
        var jiangsu = new ElCascaderOption { Label = "江苏", Value = "jiangsu" };
        jiangsu.Children.Add(new ElCascaderOption { Label = "南京", Value = "nanjing" });
        jiangsu.Children.Add(new ElCascaderOption { Label = "苏州", Value = "suzhou" });
        var zhejiang = new ElCascaderOption { Label = "浙江", Value = "zhejiang" };
        zhejiang.Children.Add(new ElCascaderOption { Label = "杭州", Value = "hangzhou" });
        zhejiang.Children.Add(new ElCascaderOption { Label = "宁波", Value = "ningbo" });
        huadong.Children.Add(jiangsu);
        huadong.Children.Add(zhejiang);

        var huabei = new ElCascaderOption { Label = "华北", Value = "huabei" };
        var beijing = new ElCascaderOption { Label = "北京", Value = "beijing" };
        beijing.Children.Add(new ElCascaderOption { Label = "朝阳", Value = "chaoyang" });
        beijing.Children.Add(new ElCascaderOption { Label = "海淀", Value = "haidian" });
        var hebei = new ElCascaderOption { Label = "河北", Value = "hebei" };
        hebei.Children.Add(new ElCascaderOption { Label = "石家庄", Value = "shijiazhuang" });
        huabei.Children.Add(beijing);
        huabei.Children.Add(hebei);

        var huanan = new ElCascaderOption { Label = "华南", Value = "huanan" };
        var guangdong = new ElCascaderOption { Label = "广东", Value = "guangdong" };
        guangdong.Children.Add(new ElCascaderOption { Label = "广州", Value = "guangzhou" });
        guangdong.Children.Add(new ElCascaderOption { Label = "深圳", Value = "shenzhen" });
        var fujian = new ElCascaderOption { Label = "福建（暂未开放）", Value = "fujian", Disabled = true };
        fujian.Children.Add(new ElCascaderOption { Label = "厦门", Value = "xiamen" });
        huanan.Children.Add(guangdong);
        huanan.Children.Add(fujian);

        return new List<ElCascaderOption> { huadong, huabei, huanan };
    }

    // ── 树选 ─────────────────────────────────────────────────────

    private void SetupTreeSelect()
    {
        foreach (var node in BuildDepartments())
        {
            DemoTreeSelect.Nodes.Add(node);
        }

        foreach (var node in BuildDepartments())
        {
            DemoTreeSelectMulti.Nodes.Add(node);
        }

        DemoTreeSelect.SelectionChanged += (_, _) =>
            TreeSelectStatusText.Text = DemoTreeSelect.HasSelection ? $"已选择：{DemoTreeSelect.DisplayText}" : "未选择部门";
        DemoTreeSelectMulti.SelectionChanged += (_, _) =>
            TreeSelectStatusText.Text = DemoTreeSelectMulti.HasSelection
                ? $"多选：{string.Join("、", DemoTreeSelectMulti.SelectedLabels)}"
                : "未选择部门";

        var lazyRoot = new ElTreeNode { Label = "未加载部门", Value = "lazy", IsLeaf = false };
        DemoTreeSelectLazy.Nodes.Add(lazyRoot);
        DemoTreeSelectLazy.LoadChildren = async node =>
        {
            await Task.Delay(300);
            return new[]
            {
                new ElTreeNode { Label = "前端组", Value = "fe" },
                new ElTreeNode { Label = "后端组", Value = "be" },
            };
        };
    }

    private static List<ElTreeNode> BuildDepartments()
    {
        var tech = new ElTreeNode { Label = "技术部", Value = "tech" };
        tech.Children.Add(new ElTreeNode { Label = "前端组", Value = "fe" });
        tech.Children.Add(new ElTreeNode { Label = "后端组", Value = "be" });
        tech.Children.Add(new ElTreeNode { Label = "测试组", Value = "qa" });
        var product = new ElTreeNode { Label = "产品部", Value = "product" };
        product.Children.Add(new ElTreeNode { Label = "设计组", Value = "design" });
        product.Children.Add(new ElTreeNode { Label = "产品组", Value = "pm" });
        var operation = new ElTreeNode { Label = "运营部", Value = "operation" };
        operation.Children.Add(new ElTreeNode { Label = "市场组", Value = "market" });
        operation.Children.Add(new ElTreeNode { Label = "客服组", Value = "cs", IsDisabled = true });
        return new List<ElTreeNode> { tech, product, operation };
    }

    // ── 自动补全 ─────────────────────────────────────────────────

    private void SetupAutoComplete()
    {
        DemoAuto.Suggestions = new[] { "北京", "北京朝阳", "北京海淀", "上海", "深圳", "广州", "杭州", "成都" };
        DemoAuto.SuggestionSelected += (_, _) =>
            AutoCompleteStatusText.Text = $"已选建议：{DemoAuto.Text}";

        DemoAutoAsync.FetchSuggestions = async query =>
        {
            await Task.Delay(350);
            return new[] { query + " 东城区", query + " 西城区", query + " 朝阳区" };
        };
        DemoAutoAsync.SuggestionSelected += (_, _) =>
            AutoCompleteStatusText.Text = $"异步建议：{DemoAutoAsync.Text}";
    }

    // ── 上传 ─────────────────────────────────────────────────────

    private void SetupUpload()
    {
        var transport = new MemoryUploadTransport();
        DemoUpload.Transport = transport;
        DemoUploadManual.Transport = transport;

        DemoUpload.UploadSuccess += (_, e) => UploadStatusText.Text = $"自动上传成功：{e.File.Name}";
        DemoUpload.UploadError += (_, e) => UploadStatusText.Text = $"自动上传失败：{e.File.Name}（{e.File.Error}）";
        DemoUpload.FileRejected += (_, e) => UploadStatusText.Text = $"已拒绝 {e.File.Name}：{e.Reason}";
        DemoUpload.Exceed += (_, _) => UploadStatusText.Text = "超出文件数量上限";
        DemoUploadManual.UploadSuccess += (_, e) => UploadStatusText.Text = $"手动上传成功：{e.File.Name}";
        DemoUploadManual.UploadError += (_, e) => UploadStatusText.Text = $"手动上传失败：{e.File.Name}（{e.File.Error}）";
    }

    private async void OnSubmitUpload(object sender, RoutedEventArgs e)
    {
        UploadStatusText.Text = $"开始上传 {DemoUploadManual.Files.Count} 个文件…";
        await DemoUploadManual.SubmitAsync();
        UploadStatusText.Text = $"手动上传完成：共 {DemoUploadManual.Files.Count} 个文件";
    }

    private void OnClearUpload(object sender, RoutedEventArgs e)
    {
        DemoUploadManual.ClearFiles();
        UploadStatusText.Text = "已清空上传列表";
    }

    /// <summary>Demo 用内存传输器：模拟 10 步进度与延迟，不产生任何网络请求。</summary>
    private sealed class MemoryUploadTransport : IUploadTransport
    {
        public async Task<ElUploadResult> UploadAsync(ElUploadFile file, IProgress<double>? progress, CancellationToken cancellationToken)
        {
            for (var step = 1; step <= 10; step++)
            {
                cancellationToken.ThrowIfCancellationRequested();
                await Task.Delay(60, cancellationToken);
                progress?.Report(step * 10);
            }

            return new ElUploadResult
            {
                Success = true,
                Url = "memory://" + file.Name,
                Data = "内存传输完成",
            };
        }
    }

    // ── 穿梭框 ───────────────────────────────────────────────────

    private void SetupTransfer()
    {
        DemoTransfer.ItemsSource = new[]
        {
            new Staff { Id = 1, Name = "张三" },
            new Staff { Id = 2, Name = "李四" },
            new Staff { Id = 3, Name = "王五" },
            new Staff { Id = 4, Name = "赵六" },
            new Staff { Id = 5, Name = "钱七" },
        };
        DemoTransfer.DisplayMemberPath = "Name";
        DemoTransfer.ValueMemberPath = "Id";
        DemoTransfer.TargetValues = new List<object?> { 2, 4 };
        DemoTransfer.Change += (_, _) =>
            TransferStatusText.Text = DemoTransfer.TargetValues is { } values && values.Count > 0
                ? $"右侧值：{string.Join(", ", values.Cast<object?>())}"
                : "右侧值：无";
    }

    // ── 颜色选择 ─────────────────────────────────────────────────

    private void SetupColorPicker()
    {
        DemoColor.Value = "#409EFF";
        DemoColorAlpha.Value = "#80409EFF";
        foreach (var hex in new[] { "#409EFF", "#67C23A", "#E6A23C", "#F56C6C", "#909399", "#722ED1" })
        {
            DemoColorPredefine.Predefine.Add(hex);
        }

        DemoColor.ValueChanged += (_, _) => UpdateColorStatus();
        DemoColorAlpha.ValueChanged += (_, _) => UpdateColorStatus();
        DemoColorPredefine.ValueChanged += (_, _) => UpdateColorStatus();
        UpdateColorStatus();
    }

    private void UpdateColorStatus()
    {
        var parts = new List<string>();
        if (DemoColor.HasSelection)
        {
            parts.Add($"基础 {DemoColor.Value}");
        }

        if (DemoColorAlpha.HasSelection)
        {
            parts.Add($"透明 {DemoColorAlpha.Value}");
        }

        if (DemoColorPredefine.HasSelection)
        {
            parts.Add($"预设 {DemoColorPredefine.Value}");
        }

        ColorStatusText.Text = parts.Count > 0 ? "当前颜色：" + string.Join(" · ", parts) : "当前颜色：未选择";
    }

    private sealed class Staff
    {
        public int Id { get; set; }

        public string Name { get; set; } = string.Empty;
    }
}
