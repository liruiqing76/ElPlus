namespace ElPlus;

/// <summary>提及选择事件参数。</summary>
public sealed class ElMentionSelectEventArgs : EventArgs
{
    /// <summary>初始化提及选择事件参数。</summary>
    /// <param name="value">被选中的候选项文本。</param>
    /// <param name="index">候选项在过滤结果中的索引（从 0 开始）。</param>
    public ElMentionSelectEventArgs(string value, int index)
    {
        Value = value;
        Index = index;
    }

    /// <summary>被选中的候选项文本。</summary>
    public string Value { get; }

    /// <summary>候选项在过滤结果中的索引（从 0 开始）。</summary>
    public int Index { get; }
}
