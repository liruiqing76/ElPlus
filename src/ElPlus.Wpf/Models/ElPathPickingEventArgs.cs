namespace ElPlus;

/// <summary>路径选择事件参数：可取消本次选择，或直接提供结果路径跳过系统对话框。</summary>
public sealed class ElPathPickingEventArgs : EventArgs
{
    /// <summary>创建路径选择事件参数。</summary>
    /// <param name="mode">当前选择模式。</param>
    /// <param name="title">对话框标题。</param>
    /// <param name="filter">文件过滤串。</param>
    internal ElPathPickingEventArgs(ElPathPickerMode mode, string title, string filter)
    {
        Mode = mode;
        Title = title;
        Filter = filter;
    }

    /// <summary>当前选择模式。</summary>
    public ElPathPickerMode Mode { get; }
    /// <summary>对话框标题。</summary>
    public string Title { get; }
    /// <summary>文件过滤串。</summary>
    public string Filter { get; }
    /// <summary>调用方提供的路径；非 null 时跳过系统对话框并使用该值。</summary>
    public string? SelectedPath { get; set; }
    /// <summary>是否取消本次选择（设为 true 时不打开对话框、不修改 <c>ElPathPicker.Path</c>）。</summary>
    public bool Cancel { get; set; }
}
