using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace ElPlus.Demo.Pages;

public partial class ExtrasPage : UserControl
{
    private int _loadCount;

    public ExtrasPage()
    {
        InitializeComponent();

        AnchorDemo.Items.Add(new ElAnchorItem("sec1", "概述", "AnchorSec1"));
        AnchorDemo.Items.Add(new ElAnchorItem("sec2", "配置", "AnchorSec2"));
        AnchorDemo.Items.Add(new ElAnchorItem("sec3", "附录", "AnchorSec3"));

        TourDemo.Steps.Add(new ElTourStep("第一步", "点击这里的「开始引导」启动漫游。", "TourTarget1", OverlayPlacement.Bottom));
        TourDemo.Steps.Add(new ElTourStep("第二步", "这是第二个引导目标，点击完成结束。", "TourTarget2", OverlayPlacement.Bottom));
        TourDemo.Finished += (_, _) => TourStatus.Text = "引导完成";
        TourDemo.Closed += (_, _) => TourStatus.Text = "引导已关闭";

        TagInput.TagAdded += (_, _) => UpdateTagSummary();
        TagInput.TagRemoved += (_, _) => UpdateTagSummary();
        MentionDemo.Options.Add("张三");
        MentionDemo.Options.Add("李四");
        MentionDemo.Options.Add("王五");
        MentionDemo.Options.Add("赵六");
        SplitterDemo.Ratio = 0.4;
        ElInfiniteScroll.SetCommand(InfiniteScroller, new DemoCommand(_ =>
        {
            _loadCount++;
            InfiniteStatus.Text = $"触底次数：{_loadCount}";
        }));
    }

    private void OnPopconfirmConfirm(object? sender, EventArgs e) => PopconfirmResult.Text = "已确认删除";

    private void OnPopconfirmCancel(object? sender, EventArgs e) => PopconfirmResult.Text = "已取消";

    private void UpdateTagSummary() => TagSummary.Text = $"标签数量：{TagInput.Tags.Count}";

    private void OnMentionSelect(object? sender, ElMentionSelectEventArgs e) =>
        MentionStatus.Text = $"已提及：{e.Value}";

    private void OnStartTour(object sender, RoutedEventArgs e) => TourDemo.Open();

    private sealed class DemoCommand : ICommand
    {
        private readonly Action<object?> _execute;

        public DemoCommand(Action<object?> execute) => _execute = execute;

        public event EventHandler? CanExecuteChanged
        {
            add { }
            remove { }
        }

        public bool CanExecute(object? parameter) => true;

        public void Execute(object? parameter) => _execute(parameter);
    }
}
