namespace ElPlus;

/// <summary>
/// 令牌别名：把某个令牌指向另一个令牌（<c>ElButtonRadius → ElCornerRadiusBase</c>）。
/// 主题解析时会被展开成目标令牌的最终值，因此「改全局圆角，组件跟着变」；
/// 主题若直接覆盖了被指向的令牌，也能沿着别名链一起生效。
/// </summary>
public sealed class ElTokenRef
{
    /// <summary>指向的目标令牌键（如 <c>ElCornerRadiusBase</c>）。</summary>
    public string Key { get; }

    /// <summary>创建指向 <paramref name="key"/> 的别名。</summary>
    public ElTokenRef(string key)
    {
        if (string.IsNullOrWhiteSpace(key))
        {
            throw new ArgumentException("令牌引用不能为空。", nameof(key));
        }

        Key = key;
    }

    /// <summary>创建指向 <paramref name="key"/> 的别名。</summary>
    public static ElTokenRef To(string key) => new(key);

    /// <summary>调试显示用：<c>→ElCornerRadiusBase</c>。</summary>
    public override string ToString() => "→" + Key;
}
