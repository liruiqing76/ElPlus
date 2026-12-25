namespace ElPlus.WinForms;

/// <summary>抽屉展开方向，对应 Element Plus 的 <c>el-drawer</c> 的 <c>direction</c>。</summary>
public enum ElDrawerDirection
{
    /// <summary>从左侧展开。</summary>
    Left,

    /// <summary>从右侧展开（默认）。</summary>
    Right,

    /// <summary>从顶部展开。</summary>
    Top,

    /// <summary>从底部展开。</summary>
    Bottom,
}

/// <summary><see cref="ElDrawer"/> 的配置。</summary>
public sealed class ElDrawerOptions
{
    /// <summary>抽屉标题，默认空字符串。</summary>
    public string Title { get; set; } = string.Empty;

    /// <summary>内容控件工厂；每次创建抽屉时调用，默认创建空面板。</summary>
    public Func<Control>? ContentFactory { get; set; }

    /// <summary>展开方向，默认 <see cref="ElDrawerDirection.Right"/>。</summary>
    public ElDrawerDirection Direction { get; set; } = ElDrawerDirection.Right;

    /// <summary>抽屉宽度或高度（DIP），默认 360。</summary>
    public int Size { get; set; } = 360;

    /// <summary>是否显示右上角关闭按钮，默认 true。</summary>
    public bool ShowClose { get; set; } = true;

    /// <summary>是否允许 Esc 关闭，默认 true。等价于 <see cref="CloseOnPressEscape"/>。</summary>
    public bool CloseOnEsc { get; set; } = true;

    /// <summary>是否允许按 Esc 关闭（Element Plus <c>close-on-press-escape</c>），默认 true。</summary>
    public bool CloseOnPressEscape
    {
        get => CloseOnEsc;
        set => CloseOnEsc = value;
    }

    /// <summary>点击遮罩是否关闭抽屉，默认 true。</summary>
    public bool CloseOnClickModal { get; set; } = true;

    /// <summary>自定义标题内容（等价 Element Plus header 插槽），设置后替代 <see cref="Title"/>，默认 null。</summary>
    public Control? Header { get; set; }

    /// <summary>是否渲染标题栏，默认 true。</summary>
    public bool WithHeader { get; set; } = true;

    /// <summary>底部内容区，默认 null（不渲染）。</summary>
    public Control? Footer { get; set; }

    /// <summary>关闭按钮字形，默认 “×”。</summary>
    public string CloseIcon { get; set; } = "×";

    /// <summary>是否显示模态遮罩，默认 true。</summary>
    public bool Modal { get; set; } = true;

    /// <summary>关闭前的异步确认；返回 false 时取消关闭，默认 null。</summary>
    public Func<Task<bool>>? BeforeClose { get; set; }

    /// <summary>关闭后是否销毁内容控件，默认 false。</summary>
    public bool DestroyOnClose { get; set; }

    /// <summary>打开延迟（毫秒），默认 0。</summary>
    public double OpenDelay { get; set; }

    /// <summary>关闭延迟（毫秒），默认 0。</summary>
    public double CloseDelay { get; set; }

    /// <summary>是否允许拖拽贴边调整尺寸，默认 false。</summary>
    public bool Resizable { get; set; }

    /// <summary>内容是否锁定滚动（WinForms 模态下恒为 true），默认 true。</summary>
    public bool LockScroll { get; set; } = true;

    /// <summary>挂载到所属窗口（WinForms 抽屉始终相对所属窗口定位），默认 false。</summary>
    public bool AppendToBody { get; set; }

    /// <summary>遮罩层样式类名（对齐 Element Plus <c>modal-class</c>），默认 null。</summary>
    public string? ModalClass { get; set; }

    /// <summary>标题栏样式类名，默认 null。</summary>
    public string? HeaderClass { get; set; }

    /// <summary>内容区样式类名，默认 null。</summary>
    public string? BodyClass { get; set; }

    /// <summary>底部区样式类名，默认 null。</summary>
    public string? FooterClass { get; set; }

    /// <summary>抽屉完全打开后的回调，默认 null。</summary>
    public Action? Opened { get; set; }

    /// <summary>抽屉关闭后的回调，默认 null。</summary>
    public Action? Closed { get; set; }
}

/// <summary>引导步骤，用于 <see cref="ElTour.Steps"/>。</summary>
public sealed class ElTourStep
{
    /// <summary>初始化引导步骤。</summary>
    public ElTourStep()
    {
    }

    /// <summary>初始化引导步骤。</summary>
    /// <param name="title">步骤标题。</param>
    /// <param name="description">步骤说明。</param>
    public ElTourStep(string title, string description = "")
    {
        Title = title;
        Description = description;
    }

    /// <summary>步骤标题，默认空字符串。</summary>
    public string Title { get; set; } = string.Empty;

    /// <summary>步骤说明，默认空字符串。</summary>
    public string Description { get; set; } = string.Empty;

    /// <summary>本步骤关联的目标控件；设置后引导卡片会尝试贴近目标显示，默认 null。</summary>
    public Control? Target { get; set; }
}
