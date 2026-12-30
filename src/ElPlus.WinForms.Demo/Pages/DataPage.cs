using System.Drawing;

namespace ElPlus.WinForms.Demo.Pages;

internal sealed class DataPage : PageBase
{
    private readonly DemoStatusBanner _resultLabel;

    public DataPage()
        : base("数据展示 · 第四阶段", "ElTable / ElPagination / ElTree / ElSteps / ElTimeline / ElDescriptions")
    {
        _resultLabel = CreateStatusBanner("交互结果将显示在这里。");
        Body.Controls.Add(_resultLabel);

        BuildTableCard();
        BuildTreeCard();
        BuildStepsCard();
        BuildTimelineAndDescriptionsCard();
    }

    private void BuildTableCard()
    {
        var content = CreateCard("表格与分页", "ElTable 支持自适应列宽、斑马纹、边框、行选中、单元格 / 行事件、点击表头排序与滚轮滚动；ElPagination 支持页码省略与总数。");
        var table = new ElTable
        {
            Width = 850,
            Height = 290,
            Stripe = true,
            Border = true,
            Margin = new Padding(0, 0, 0, 10),
        };
        // NativeAOT 下用 TextSelector / SortSelector 直读强类型属性，避免 ILC 裁剪仅经字符串反射读取的 POCO getter
        table.Columns.Add(new ElTableColumn("姓名", "Name", 110)
        {
            Sortable = true,
            TextSelector = x => ((DemoEmployee)x).Name,
            SortSelector = x => ((DemoEmployee)x).Name,
        });
        table.Columns.Add(new ElTableColumn("部门", "Department", 0)
        {
            TextSelector = x => ((DemoEmployee)x).Department,
        });
        table.Columns.Add(new ElTableColumn("年龄", "Age", 90)
        {
            Align = ElTableColumnAlign.Center,
            Sortable = true,
            TextSelector = x => ((DemoEmployee)x).Age.ToString(),
            SortSelector = x => ((DemoEmployee)x).Age,
        });
        table.Columns.Add(new ElTableColumn("城市", "City", 110)
        {
            TextSelector = x => ((DemoEmployee)x).City,
        });
        table.Columns.Add(new ElTableColumn("状态", "IsActive", 96)
        {
            Align = ElTableColumnAlign.Center,
            TextSelector = x => ((DemoEmployee)x).IsActive ? "在职" : "离职",
            SortSelector = x => ((DemoEmployee)x).IsActive,
        });
        table.Columns.Add(new ElTableColumn("邮箱", "Email", 0)
        {
            TextSelector = x => ((DemoEmployee)x).Email,
        });

        table.Items.Add(new DemoEmployee("林晓", "产品设计", 29, "上海", true, "lin@example.com"));
        table.Items.Add(new DemoEmployee("陈默", "前端研发", 26, "杭州", true, "chen@example.com"));
        table.Items.Add(new DemoEmployee("赵岚", "后端研发", 34, "北京", true, "zhao@example.com"));
        table.Items.Add(new DemoEmployee("周野", "测试验证", 31, "深圳", false, "zhou@example.com"));
        table.Items.Add(new DemoEmployee("苏禾", "数据运营", 24, "成都", true, "su@example.com"));
        table.Items.Add(new DemoEmployee("顾川", "安全合规", 38, "广州", true, "gu@example.com"));

        table.RowClick += (_, e) => SetResult($"ElTable 行点击：第 {e.RowIndex + 1} 行");
        table.CellClick += (_, e) => SetResult($"ElTable 单元格点击：{e.Column.Header} = {e.Value}");
        table.SortChanged += (_, e) => SetResult($"ElTable 排序：{e.Column?.Header} {(e.Ascending ? "升序" : "降序")}");
        content.Controls.Add(table);
        content.SetFlowBreak(table, true);

        var pagination = new ElPagination
        {
            Total = 86,
            PageSize = 10,
            CurrentPage = 1,
            Layout = "total, sizes, prev, pager, next, jumper",
            PageSizes = new[] { 5, 10, 20, 50 },
            Background = true,
            Width = 430,
            Margin = new Padding(0, 0, 12, 8),
        };
        pagination.CurrentChanged += (_, _) => SetResult($"ElPagination 当前页：{pagination.CurrentPage} / {pagination.PageCount}");
        content.Controls.Add(pagination);

        var pageSize = new ElButton { Text = "每页 5 条", Width = 100, Margin = new Padding(0, 0, 8, 8) };
        pageSize.Click += (_, _) =>
        {
            pagination.PageSize = 5;
            SetResult($"ElPagination 每页条数：{pagination.PageSize}，当前页：{pagination.CurrentPage}");
        };
        content.Controls.Add(pageSize);

        var nextPage = new ElButton { Text = "下一页", Width = 80, Margin = new Padding(0, 0, 8, 8) };
        nextPage.Click += (_, _) => pagination.Next();
        content.Controls.Add(nextPage);
    }

    private void BuildTreeCard()
    {
        var content = CreateCard(
            "树形控件",
            "ElTree 支持展开 / 收起、点击选中、禁用节点、勾选级联、关键字过滤、懒加载子节点与节点拖拽排序；ElTreeSelect 复用同一节点模型做下拉选择。");
        var tree = new ElTree
        {
            Width = 360,
            Height = 250,
            ShowLine = true,
            Checkable = true,
            Draggable = true,
            HighlightCurrent = true,
            Filterable = true,
            Margin = new Padding(0, 0, 16, 8),
        };

        var frontend = new ElTreeNode("前端") { IsExpanded = true, Value = "frontend" };
        frontend.Children.Add(new ElTreeNode("HTML / CSS") { Value = "html" });
        var js = new ElTreeNode("JavaScript") { IsExpanded = true, Value = "js" };
        js.Children.Add(new ElTreeNode("Vue") { Value = "vue" });
        js.Children.Add(new ElTreeNode("React") { Value = "react" });
        frontend.Children.Add(js);
        var backend = new ElTreeNode("后端") { Value = "backend" };
        backend.Children.Add(new ElTreeNode("Java") { Value = "java" });
        backend.Children.Add(new ElTreeNode(".NET") { Value = "dotnet" });
        backend.Children.Add(new ElTreeNode("Go") { Value = "go" });
        var disabled = new ElTreeNode("已禁用节点") { Disabled = true };
        tree.Nodes.Add(frontend);
        tree.Nodes.Add(backend);
        tree.Nodes.Add(disabled);
        tree.NodeSelected += (_, e) => SetResult($"ElTree 选中：{e.Node.Text}");
        tree.NodeExpanded += (_, e) => SetResult($"ElTree 展开：{e.Node.Text}");
        tree.NodeCollapsed += (_, e) => SetResult($"ElTree 收起：{e.Node.Text}");
        tree.CheckedChanged += (_, _) => SetResult($"ElTree 勾选：{string.Join("、", tree.CheckedValues)}");
        tree.LoadChildren = node =>
        {
            SetResult($"ElTree 懒加载：{node.Text}");
            return Task.FromResult<IEnumerable<ElTreeNode>>(new[]
            {
                new ElTreeNode($"{node.Text} · 子项 1") { Value = $"{node.Value}-1" },
                new ElTreeNode($"{node.Text} · 子项 2") { Value = $"{node.Value}-2" },
            });
        };
        tree.NodeDragStart += (_, e) => SetResult($"ElTree 开始拖拽：{e.Node.Text}");
        tree.NodeDrop += (_, e) =>
        {
            if (e.Cancel)
            {
                SetResult($"ElTree 拒绝放置：{e.Node.Text} → {e.Target?.Text}");
                return;
            }

            SetResult($"ElTree 放置：{e.Node.Text} → {e.Target?.Text}（{e.DropType}）");
        };
        tree.NodeDragEnd += (_, _) => SetResult("ElTree 拖拽结束");
        content.Controls.Add(tree);

        var actions = new FlowLayoutPanel
        {
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            AutoSize = true,
            Margin = new Padding(0, 0, 0, 8),
        };
        var expandAll = new ElButton { Text = "全部展开", Width = 110, Margin = new Padding(0, 0, 0, 8) };
        expandAll.Click += (_, _) => tree.ExpandAll();
        var collapseAll = new ElButton { Text = "全部收起", Width = 110, Margin = new Padding(0, 0, 0, 8) };
        collapseAll.Click += (_, _) => tree.CollapseAll();
        var selectVue = new ElButton { Text = "选中 Vue", Width = 110, Margin = new Padding(0, 0, 0, 8) };
        selectVue.Click += (_, _) => tree.SelectedNode = js.Children[0];
        var checkVue = new ElButton { Text = "勾选 Vue", Width = 110, Margin = new Padding(0, 0, 0, 8) };
        checkVue.Click += (_, _) => tree.SetChecked(js.Children[0], true);
        var clearChecked = new ElButton { Text = "清空勾选", Width = 110, Margin = new Padding(0, 0, 0, 8) };
        clearChecked.Click += (_, _) => tree.SetCheckedKeys(Array.Empty<object?>());
        var lazyNode = new ElTreeNode("懒加载节点") { Value = "lazy", IsLeaf = false };
        var addLazy = new ElButton { Text = "加懒加载节点", Width = 110, Margin = new Padding(0, 0, 0, 8) };
        addLazy.Click += (_, _) =>
        {
            if (tree.Nodes.Contains(lazyNode))
            {
                SetResult("懒加载节点已存在，点击其箭头展开。");
                return;
            }

            tree.Nodes.Add(lazyNode);
            SetResult("已添加懒加载节点，点击箭头触发展开加载。");
        };
        actions.Controls.Add(expandAll);
        actions.Controls.Add(collapseAll);
        actions.Controls.Add(selectVue);
        actions.Controls.Add(checkVue);
        actions.Controls.Add(clearChecked);
        actions.Controls.Add(addLazy);
        content.Controls.Add(actions);
        content.SetFlowBreak(actions, true);

        var filterBox = new ElInput
        {
            Width = 240,
            Placeholder = "过滤节点关键字",
            Margin = new Padding(0, 0, 8, 8),
        };
        filterBox.TextChanged += (_, _) => tree.FilterText = filterBox.Text;
        content.Controls.Add(filterBox);

        var treeSelect = new ElTreeSelect
        {
            Width = 220,
            Multiple = true,
            ShowCheckbox = true,
            CollapseTags = true,
            Clearable = true,
            Filterable = true,
            Placeholder = "请选择技术栈",
            Margin = new Padding(0, 0, 0, 8),
        };
        foreach (var node in new[] { "前端", "后端", "测试", "运维" })
        {
            treeSelect.Nodes.Add(new ElTreeNode(node) { Value = node });
        }

        treeSelect.SelectionChanged += (_, _) =>
            SetResult($"ElTreeSelect 已选：{treeSelect.DisplayText}");
        content.Controls.Add(treeSelect);
        content.SetFlowBreak(treeSelect, true);
    }

    private void BuildStepsCard()
    {
        var content = CreateCard("步骤条", "ElSteps 支持激活步骤、状态自动推导（完成 / 进行 / 等待）、错误与成功状态及描述文本。");
        var steps = new ElSteps { Width = 850, Margin = new Padding(0, 0, 12, 8) };
        steps.Items.Add(new ElStep("创建账号", "填写基础信息"));
        steps.Items.Add(new ElStep("选择套餐", "按需选择服务版本"));
        steps.Items.Add(new ElStep("完成支付", "支持多种支付方式"));
        steps.Items.Add(new ElStep("开始使用", "进入控制台"));
        steps.Active = 1;
        steps.ActiveChanged += (_, _) => SetResult($"ElSteps 当前步骤：{steps.Active + 1} / {steps.Items.Count}");
        content.Controls.Add(steps);
        content.SetFlowBreak(steps, true);

        var prev = new ElButton { Text = "上一步", Width = 90, Margin = new Padding(0, 0, 8, 8) };
        prev.Click += (_, _) => steps.SetActive(steps.Active - 1);
        content.Controls.Add(prev);
        var next = new ElButton { Text = "下一步", Type = ElButtonType.Primary, Width = 90, Margin = new Padding(0, 0, 8, 8) };
        next.Click += (_, _) => steps.SetActive(steps.Active + 1);
        content.Controls.Add(next);
        var error = new ElButton { Text = "标记错误", Width = 90, Margin = new Padding(0, 0, 8, 8) };
        error.Click += (_, _) =>
        {
            steps.Items[1].Status = ElStepStatus.Error;
            steps.Invalidate();
            SetResult("ElSteps 第 2 步标记为 Error");
        };
        content.Controls.Add(error);
    }

    private void BuildTimelineAndDescriptionsCard()
    {
        var content = CreateCard("时间线与描述列表", "ElTimeline 支持节点类型、空心圆点与时间戳；ElDescriptions 支持列数、跨列与带边框表格风格。");

        var timeline = new ElTimeline { Width = 360, Margin = new Padding(0, 0, 20, 8) };
        timeline.Items.Add(new ElTimelineItem("创建 ElPlus.WinForms 工程", "2026-12-20 09:00"));
        timeline.Items.Add(new ElTimelineItem("完成核心工具链与主题服务", "2026-12-21 14:30") { Type = ElTimelineItemType.Success });
        timeline.Items.Add(new ElTimelineItem("对齐基础展示与表单控件", "2026-12-22 18:10") { Type = ElTimelineItemType.Info, Hollow = true });
        timeline.Items.Add(new ElTimelineItem("补齐浮层与容器组件", "2026-12-23 20:45"));
        timeline.Items.Add(new ElTimelineItem("数据展示控件收口", "2026-12-24 21:30") { Type = ElTimelineItemType.Success });
        content.Controls.Add(timeline);

        var descriptions = new ElDescriptions
        {
            Width = 440,
            Column = 2,
            Border = true,
            LabelWidth = 86,
            Margin = new Padding(0, 0, 0, 8),
        };
        descriptions.Items.Add(new ElDescriptionsItem("用户名", "ElPlus"));
        descriptions.Items.Add(new ElDescriptionsItem("状态", "启用中"));
        descriptions.Items.Add(new ElDescriptionsItem("手机号", "138****6688"));
        descriptions.Items.Add(new ElDescriptionsItem("邮箱", "dev@elplus.local"));
        descriptions.Items.Add(new ElDescriptionsItem("备注", "跨两列显示的描述信息", 2));
        content.Controls.Add(descriptions);
        content.SetFlowBreak(descriptions, true);
    }

    private void SetResult(string text) => _resultLabel.Text = text;

    private sealed class DemoEmployee
    {
        public DemoEmployee(string name, string department, int age, string city, bool isActive, string email)
        {
            Name = name;
            Department = department;
            Age = age;
            City = city;
            IsActive = isActive;
            Email = email;
        }

        public string Name { get; }

        public string Department { get; }

        public int Age { get; }

        public string City { get; }

        public bool IsActive { get; }

        public string Email { get; }
    }
}
