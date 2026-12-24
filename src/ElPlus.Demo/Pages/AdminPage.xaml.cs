using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;

namespace ElPlus.Demo.Pages;

/// <summary>后台管理样例：登录表单、员工表格、筛选分页、弹窗新增、删除确认、主题与语言切换。</summary>
public partial class AdminPage : UserControl
{
    private const int PageSize = 8;
    private static readonly string[] Depts = { "研发", "产品", "设计", "运营", "测试" };
    private static readonly string[] Statuses = { "在职", "试用", "休假" };

    private readonly ObservableCollection<AdminRow> _all = new();
    private List<AdminRow> _filtered = new();
    private int _page = 1;
    private int _nextId = 1;
    private bool _syncingPager;

    public AdminPage()
    {
        InitializeComponent();
        BuildSeedRows();
        _filtered = _all.ToList();
        RefreshTable();
    }

    private void BuildSeedRows()
    {
        for (var i = 0; i < 42; i++)
        {
            _all.Add(new AdminRow
            {
                Id = _nextId++,
                Name = $"员工{i + 1:00}",
                Dept = Depts[i % Depts.Length],
                Status = Statuses[i % Statuses.Length],
                Salary = 10000 + (i % 13) * 1500,
            });
        }
    }

    private void OnThemeClick(object sender, RoutedEventArgs e)
    {
        if (sender is ElButton { Tag: string name })
        {
            ElTheme.ApplyTheme(name);
            ElMessage.Success($"已切换主题：{name}");
        }
    }

    private void OnLocaleClick(object sender, RoutedEventArgs e)
    {
        if (sender is ElButton { Tag: string tag })
        {
            ElConfig.DefaultLocale = ElLocale.FromName(tag);
            ElMessage.Success(tag == "en-US" ? "Locale: en-US" : "语言：中文");
        }
    }

    private async void OnLoginSubmit(object sender, RoutedEventArgs e)
    {
        var result = await LoginForm.Validate();
        if (!result.IsValid)
        {
            LoginStatusText.Text = string.Join("；", result.Errors.Values);
            return;
        }

        LoginStatusText.Text = $"欢迎回来，{LoginUserInput.Text.Trim()}！";
        ElMessage.Success("登录成功");
    }

    private void OnLoginReset(object sender, RoutedEventArgs e)
    {
        LoginForm.ResetFields();
        LoginUserInput.Text = string.Empty;
        LoginPasswordInput.Text = string.Empty;
        LoginStatusText.Text = "已重置表单";
    }

    private void OnFilterChanged(object? sender, EventArgs e)
    {
        if (!IsLoaded)
        {
            return;
        }

        ApplyFilter();
    }

    private void ApplyFilter()
    {
        var keyword = SearchBox.Text?.Trim() ?? string.Empty;
        var status = StatusFilter.SelectedValue as string ?? "all";
        _filtered = _all.Where(row =>
                (keyword.Length == 0
                 || row.Name.Contains(keyword, StringComparison.OrdinalIgnoreCase)
                 || row.Dept.Contains(keyword, StringComparison.OrdinalIgnoreCase))
                && (status == "all" || row.Status == status))
            .ToList();
        _page = 1;
        RefreshTable();
    }

    private void RefreshTable()
    {
        var total = _filtered.Count;
        var pageCount = Math.Max(1, (int)Math.Ceiling(total / (double)PageSize));
        _page = Math.Clamp(_page, 1, pageCount);
        var slice = _filtered.Skip((_page - 1) * PageSize).Take(PageSize).ToList();
        AdminTable.ItemsSource = slice;

        _syncingPager = true;
        try
        {
            AdminPager.Total = total;
            AdminPager.CurrentPage = _page;
        }
        finally
        {
            _syncingPager = false;
        }
    }

    private void OnPageChanged(object? sender, int page)
    {
        if (_syncingPager || !IsLoaded)
        {
            return;
        }

        _page = page;
        RefreshTable();
    }

    private void OnTableSelectionChanged(object? sender, EventArgs e)
    {
        var count = AdminTable.SelectedItems?.Count ?? 0;
        if (count > 0)
        {
            ElMessage.Info($"已选择 {count} 行");
        }
    }

    private void OnAddClick(object sender, RoutedEventArgs e)
    {
        NewNameInput.Text = string.Empty;
        NewDeptInput.Text = string.Empty;
        NewStatusSelect.SelectedValue = "在职";
        NewSalaryInput.Value = 12000;
        EditForm.ClearValidate();
        EditDialog.IsOpen = true;
    }

    private void OnEditCancel(object sender, RoutedEventArgs e) => EditDialog.IsOpen = false;

    private async void OnEditSave(object sender, RoutedEventArgs e)
    {
        var result = await EditForm.Validate();
        if (!result.IsValid)
        {
            return;
        }

        _all.Add(new AdminRow
        {
            Id = _nextId++,
            Name = NewNameInput.Text.Trim(),
            Dept = NewDeptInput.Text.Trim(),
            Status = NewStatusSelect.SelectedValue as string ?? "在职",
            Salary = (int)(NewSalaryInput.Value ?? 0),
        });
        EditDialog.IsOpen = false;
        ElMessage.Success("已新增员工");
        ApplyFilter();
    }

    private async void OnDeleteClick(object sender, RoutedEventArgs e)
    {
        var selected = AdminTable.SelectedItems?.Cast<AdminRow>().ToList() ?? new List<AdminRow>();
        if (selected.Count == 0)
        {
            ElMessage.Warning("请先选择要删除的行");
            return;
        }

        var confirmed = await ElMessageBox.ConfirmAsync($"确定删除选中的 {selected.Count} 名员工吗？", "删除确认");
        if (!confirmed)
        {
            return;
        }

        foreach (var row in selected)
        {
            _all.Remove(row);
        }

        ElMessage.Success($"已删除 {selected.Count} 条记录");
        ApplyFilter();
    }
}

/// <summary>后台管理样例的员工行模型。</summary>
public sealed class AdminRow
{
    /// <summary>编号。</summary>
    public int Id { get; set; }

    /// <summary>姓名。</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>部门。</summary>
    public string Dept { get; set; } = string.Empty;

    /// <summary>在职状态。</summary>
    public string Status { get; set; } = string.Empty;

    /// <summary>薪资。</summary>
    public int Salary { get; set; }
}
