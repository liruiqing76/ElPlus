using System;

namespace ElPlus;

/// <summary>树节点拖拽放置位置类型。</summary>
public enum ElTreeDropType
{
    /// <summary>放置到目标节点之前（同级）。</summary>
    Before,

    /// <summary>放置到目标节点内部（成为其子节点）。</summary>
    Inner,

    /// <summary>放置到目标节点之后（同级）。</summary>
    After,
}

/// <summary>树节点拖拽事件参数（拖拽开始 / 经过 / 放置 / 结束）。</summary>
public sealed class ElTreeNodeDragEventArgs : EventArgs
{
    /// <summary>初始化拖拽事件参数。</summary>
    /// <param name="node">被拖拽的源节点。</param>
    /// <param name="target">目标节点；拖拽开始或结束且未命中目标时为 null。</param>
    /// <param name="dropType">相对目标节点的放置位置。</param>
    public ElTreeNodeDragEventArgs(ElTreeNode node, ElTreeNode? target, ElTreeDropType dropType)
    {
        Node = node;
        Target = target;
        DropType = dropType;
    }

    /// <summary>被拖拽的源节点。</summary>
    public ElTreeNode Node { get; }

    /// <summary>目标节点；无目标时为 null。</summary>
    public ElTreeNode? Target { get; }

    /// <summary>相对目标节点的放置位置。</summary>
    public ElTreeDropType DropType { get; }

    /// <summary>是否取消本次拖拽（仅 <c>NodeDragStart</c> 与 <c>NodeDrop</c> 会检查该标记），默认 false。</summary>
    public bool Cancel { get; set; }
}
