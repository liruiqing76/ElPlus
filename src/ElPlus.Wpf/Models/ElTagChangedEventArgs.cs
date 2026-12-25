namespace ElPlus;

/// <summary>标签增删事件参数（用于 <see cref="ElInputTag.TagAdded"/> / <see cref="ElInputTag.TagRemoved"/>）。</summary>
public sealed class ElTagChangedEventArgs : EventArgs
{
    /// <summary>创建事件参数。</summary>
    /// <param name="value">发生变化的标签文本。</param>
    /// <param name="index">标签在集合中的位置；添加时为添加后的下标。</param>
    public ElTagChangedEventArgs(string value, int index)
    {
        Value = value;
        Index = index;
    }

    /// <summary>发生变化的标签文本。</summary>
    public string Value { get; }

    /// <summary>标签在集合中的位置；添加时为添加后的下标，移除时为移除前的下标。</summary>
    public int Index { get; }
}
