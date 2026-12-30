using System.Drawing;

namespace ElPlus.WinForms.Demo.Pages;

internal sealed class AdvancedPage : PageBase
{
    private readonly DemoStatusBanner _resultLabel;

    public AdvancedPage()
        : base("高级输入 · 第五阶段", "ElDatePicker / ElDateTimePicker / ElTimePicker / ElColorPicker / ElCascader / ElUpload / ElTransfer")
    {
        _resultLabel = CreateStatusBanner("交互结果将显示在这里。");
        Body.Controls.Add(_resultLabel);

        BuildDateTimeCard();
        BuildColorCard();
        BuildCascaderCard();
        BuildUploadCard();
        BuildTransferCard();
    }

    private void BuildDateTimeCard()
    {
        var content = CreateCard("日期与时间", "ElDatePicker（日 / 月 / 年 + 禁用日期）、ElDateTimePicker（日历 + 时间列 + 此刻 / 确定）、ElTimePicker（时 / 分 / 秒滚动列），浮层全部经 ElWinOverlayManager 管理。");

        var datePicker = new ElDatePicker
        {
            Value = new DateTime(2026, 12, 24),
            Width = 190,
            Margin = new Padding(0, 0, 12, 10),
            DisabledDate = date => date.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday,
        };
        datePicker.ValueChanged += (_, _) => SetResult($"ElDatePicker：{datePicker.DisplayText}");
        content.Controls.Add(datePicker);

        var monthPicker = new ElDatePicker
        {
            PickerType = ElDatePickerType.Month,
            Value = new DateTime(2026, 12, 1),
            Width = 150,
            Margin = new Padding(0, 0, 12, 10),
        };
        monthPicker.ValueChanged += (_, _) => SetResult($"ElDatePicker(Month)：{monthPicker.DisplayText}");
        content.Controls.Add(monthPicker);

        var yearPicker = new ElDatePicker
        {
            PickerType = ElDatePickerType.Year,
            Value = new DateTime(2026, 1, 1),
            Width = 130,
            Margin = new Padding(0, 0, 12, 10),
        };
        yearPicker.ValueChanged += (_, _) => SetResult($"ElDatePicker(Year)：{yearPicker.DisplayText}");
        content.Controls.Add(yearPicker);

        content.Controls.Add(new ElDatePicker
        {
            Placeholder = "禁用状态",
            Enabled = false,
            Width = 150,
            Margin = new Padding(0, 0, 12, 10),
        });

        var dateTimePicker = new ElDateTimePicker
        {
            Value = new DateTime(2026, 12, 24, 9, 30, 0),
            Width = 230,
            Margin = new Padding(0, 0, 12, 10),
        };
        dateTimePicker.ValueChanged += (_, _) => SetResult($"ElDateTimePicker：{dateTimePicker.DisplayText}");
        content.Controls.Add(dateTimePicker);

        var timePicker = new ElTimePicker
        {
            Value = new TimeSpan(9, 30, 0),
            Format = "HH:mm",
            Width = 150,
            Margin = new Padding(0, 0, 12, 10),
        };
        timePicker.ValueChanged += (_, _) => SetResult($"ElTimePicker：{timePicker.DisplayText}");
        content.Controls.Add(timePicker);

        var secondPicker = new ElTimePicker
        {
            Placeholder = "时:分:秒",
            Width = 170,
            Margin = new Padding(0, 0, 12, 10),
        };
        secondPicker.ValueChanged += (_, _) => SetResult($"ElTimePicker(秒)：{secondPicker.DisplayText}");
        content.Controls.Add(secondPicker);
    }

    private void BuildColorCard()
    {
        var content = CreateCard("颜色选择", "ElColorPicker：点击弹出预置色板，支持悬停清除与十六进制写入。");

        var picker = new ElColorPicker { Width = 180, Margin = new Padding(0, 0, 12, 8) };
        picker.TrySetHex("#409EFF");
        picker.ValueChanged += (_, _) => SetResult($"ElColorPicker：{picker.DisplayText}");
        content.Controls.Add(picker);
        content.Controls.Add(new ElColorPicker { Placeholder = "未选择颜色", Width = 180, Margin = new Padding(0, 0, 12, 8) });
        content.Controls.Add(new ElColorPicker { Enabled = false, Width = 160, Margin = new Padding(0, 0, 12, 8) });
        content.Controls.Add(new ElColorPicker { ShowAlpha = true, ColorFormat = ElColorFormat.Rgb, ShowEyedropper = true, Width = 180, Margin = new Padding(0, 0, 12, 8) });
    }

    private void BuildCascaderCard()
    {
        var content = CreateCard("级联选择", "ElCascader：悬停展开下一列，点击叶子节点提交完整路径，显示为“根 / 子 / 叶”。");

        var cascader = new ElCascader
        {
            Width = 300,
            Margin = new Padding(0, 0, 12, 8),
            Placeholder = "请选择省 / 市 / 区",
        };
        var zhejiang = new ElCascaderOption("浙江", "zj",
            new ElCascaderOption("杭州", "hz",
                new ElCascaderOption("西湖区", "xh"),
                new ElCascaderOption("余杭区", "yh"),
                new ElCascaderOption("滨江区", "bj")),
            new ElCascaderOption("宁波", "nb",
                new ElCascaderOption("鄞州区", "yz"),
                new ElCascaderOption("海曙区", "hs")));
        var jiangsu = new ElCascaderOption("江苏", "js",
            new ElCascaderOption("南京", "nj",
                new ElCascaderOption("玄武区", "xw"),
                new ElCascaderOption("秦淮区", "qh")),
            new ElCascaderOption("苏州", "sz",
                new ElCascaderOption("姑苏区", "gs")));
        var overseas = new ElCascaderOption("海外（禁用）", "disabled") { Disabled = true,
            Children = { new ElCascaderOption("不可选", "none") } };
        cascader.Options.Add(zhejiang);
        cascader.Options.Add(jiangsu);
        cascader.Options.Add(overseas);
        cascader.SelectPath(new object?[] { "zj", "hz", "xh" });
        cascader.ValueChanged += (_, _) => SetResult($"ElCascader：{cascader.DisplayText}");
        content.Controls.Add(cascader);
        content.Controls.Add(new ElCascader { Width = 260, Margin = new Padding(0, 0, 12, 8), Placeholder = "禁用状态", Enabled = false });
    }

    private void BuildUploadCard()
    {
        var content = CreateCard("文件上传", "ElUpload：点击“选择文件”打开系统文件选择框并加入列表，展示名称 / 大小 / 状态与移除操作（仅本地选择，不发起网络上传）。");

        var upload = new ElUpload
        {
            Width = 840,
            ButtonText = "选择文件",
            MaxSizeMb = 10,
            Margin = new Padding(0, 0, 12, 8),
        };
        upload.AddFile("界面设计稿.fig", 2_457_600);
        var readme = upload.AddFile("使用说明.pdf", 356_000);
        if (readme is not null)
        {
            readme.Status = ElUploadStatus.Success;
        }

        var failed = upload.AddFile("损坏的压缩包.zip", 1_048_576);
        if (failed is not null)
        {
            failed.Status = ElUploadStatus.Fail;
        }

        upload.FilesChanged += (_, _) => SetResult($"ElUpload：{upload.Files.Count} 个文件");
        content.Controls.Add(upload);

        var addButton = new ElButton { Text = "模拟添加文件", Width = 130, Margin = new Padding(0, 0, 10, 8) };
        var counter = 1;
        addButton.Click += (_, _) =>
        {
            var file = upload.AddFile($"示例文档 {counter++}.txt", 12_800);
            SetResult(file is null ? "已超过单文件大小限制" : $"ElUpload 添加：{file.FileName}（{file.SizeText}）");
        };
        content.Controls.Add(addButton);
    }

    private void BuildTransferCard()
    {
        var content = CreateCard("穿梭框", "ElTransfer：点击行勾选，中间箭头按钮左右移动，支持禁用项与 TargetKeysChanged 通知。");

        var transfer = new ElTransfer
        {
            Width = 840,
            Height = 250,
            TitleLeft = "待选城市",
            TitleRight = "已选城市",
            Margin = new Padding(0, 0, 12, 8),
        };
        transfer.Items.Add(new ElOption("北京", "beijing"));
        transfer.Items.Add(new ElOption("上海", "shanghai"));
        transfer.Items.Add(new ElOption("广州", "guangzhou"));
        transfer.Items.Add(new ElOption("深圳", "shenzhen"));
        transfer.Items.Add(new ElOption("杭州", "hangzhou"));
        transfer.Items.Add(new ElOption("成都", "chengdu"));
        transfer.Items.Add(new ElOption("重庆（暂不可选）", "chongqing") { Disabled = true });
        transfer.TargetKeys.Add("shanghai");
        transfer.TargetKeysChanged += (_, _) => SetResult($"ElTransfer：右侧 {transfer.TargetKeys.Count} 项（{string.Join("、", transfer.TargetKeys)}）");
        content.Controls.Add(transfer);
    }

    private void SetResult(string text) => _resultLabel.Text = text;
}
