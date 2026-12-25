namespace ElPlus.WinForms;

/// <summary>链接类型，对应 Element Plus <c>el-link</c> 的 <c>type</c>。</summary>
public enum ElLinkType
{
    /// <summary>默认链接。</summary>
    Default,

    /// <summary>主色链接。</summary>
    Primary,

    /// <summary>成功链接。</summary>
    Success,

    /// <summary>警告链接。</summary>
    Warning,

    /// <summary>危险链接。</summary>
    Danger,

    /// <summary>信息链接。</summary>
    Info,
}

/// <summary>文本类型，对应 Element Plus <c>el-text</c> 的 <c>type</c>。</summary>
public enum ElTextType
{
    /// <summary>默认正文色。</summary>
    Default,

    /// <summary>主色文本。</summary>
    Primary,

    /// <summary>成功色文本。</summary>
    Success,

    /// <summary>警告色文本。</summary>
    Warning,

    /// <summary>危险色文本。</summary>
    Danger,

    /// <summary>信息色文本。</summary>
    Info,
}

/// <summary>徽标类型，对应 Element Plus <c>el-badge</c> 的 <c>type</c>。</summary>
public enum ElBadgeType
{
    /// <summary>主色。</summary>
    Primary,

    /// <summary>成功色。</summary>
    Success,

    /// <summary>警告色。</summary>
    Warning,

    /// <summary>危险色（默认）。</summary>
    Danger,

    /// <summary>信息色。</summary>
    Info,
}

/// <summary>头像形状，对应 Element Plus <c>el-avatar</c> 的 <c>shape</c>。</summary>
public enum ElAvatarShape
{
    /// <summary>圆形（默认）。</summary>
    Circle,

    /// <summary>方形圆角。</summary>
    Square,
}

/// <summary>警告提示类型，对应 Element Plus <c>el-alert</c> 的 <c>type</c>。</summary>
public enum ElAlertType
{
    /// <summary>成功。</summary>
    Success,

    /// <summary>警告。</summary>
    Warning,

    /// <summary>信息（默认）。</summary>
    Info,

    /// <summary>错误。</summary>
    Error,
}

/// <summary>结果页状态，对应 Element Plus <c>el-result</c> 的 <c>status</c>。</summary>
public enum ElResultStatus
{
    /// <summary>成功。</summary>
    Success,

    /// <summary>警告。</summary>
    Warning,

    /// <summary>信息（默认）。</summary>
    Info,

    /// <summary>错误。</summary>
    Error,
}

/// <summary>进度条类型，对应 Element Plus <c>el-progress</c> 的 <c>type</c>。</summary>
public enum ElProgressType
{
    /// <summary>线形（默认）。</summary>
    Line,

    /// <summary>环形。</summary>
    Circle,

    /// <summary>仪表盘形。</summary>
    Dashboard,
}

/// <summary>进度条状态，对应 Element Plus <c>el-progress</c> 的 <c>status</c>。</summary>
public enum ElProgressStatus
{
    /// <summary>不指定，按主色显示。</summary>
    Default,

    /// <summary>成功。</summary>
    Success,

    /// <summary>警告。</summary>
    Warning,

    /// <summary>异常。</summary>
    Exception,
}

/// <summary>分割线方向，对应 Element Plus <c>el-divider</c> 的 <c>direction</c>。</summary>
public enum ElDividerDirection
{
    /// <summary>水平（默认）。</summary>
    Horizontal,

    /// <summary>垂直。</summary>
    Vertical,
}

/// <summary>分割线文字位置，对应 Element Plus <c>el-divider</c> 的 <c>content-position</c>。</summary>
public enum ElDividerContentPosition
{
    /// <summary>靠左。</summary>
    Left,

    /// <summary>居中（默认）。</summary>
    Center,

    /// <summary>靠右。</summary>
    Right,
}

/// <summary>图片填充方式，对应 Element Plus <c>el-image</c> 的 <c>fit</c>。</summary>
public enum ElImageFit
{
    /// <summary>拉伸填满。</summary>
    Fill,

    /// <summary>完整显示并留白（默认）。</summary>
    Contain,

    /// <summary>等比裁剪填满。</summary>
    Cover,

    /// <summary>原始尺寸居中。</summary>
    None,

    /// <summary>不放大，仅在超出时等比缩小。</summary>
    ScaleDown,
}

/// <summary>卡片阴影显示策略，对应 Element Plus <c>el-card</c> 的 <c>shadow</c>。</summary>
public enum ElCardShadow
{
    /// <summary>始终显示阴影。</summary>
    Always,

    /// <summary>悬停时显示阴影（默认）。</summary>
    Hover,

    /// <summary>从不显示阴影。</summary>
    Never,
}

/// <summary>标签配色方案，对应 Element Plus <c>el-tag</c> 的 <c>effect</c>。</summary>
public enum ElTagEffect
{
    /// <summary>浅色底 + 深色字（默认）。</summary>
    Light,

    /// <summary>深色底 + 浅色字。</summary>
    Dark,

    /// <summary>无背景，仅描边。</summary>
    Plain,
}

/// <summary>警告提示主题效果，对应 Element Plus <c>el-alert</c> 的 <c>effect</c>。</summary>
public enum ElAlertEffect
{
    /// <summary>浅色底（默认）。</summary>
    Light,

    /// <summary>深色底。</summary>
    Dark,
}

/// <summary>结果页图标类型，对应 Element Plus <c>el-result</c> 的 <c>icon</c>。</summary>
public enum ElResultIcon
{
    /// <summary>成功（对勾）。</summary>
    Success,

    /// <summary>警告（感叹号）。</summary>
    Warning,

    /// <summary>信息（默认）。</summary>
    Info,

    /// <summary>错误（叉号）。</summary>
    Error,
}

/// <summary>间距容器交叉轴对齐方式，对应 Element Plus <c>el-space</c> 的 <c>alignment</c>。</summary>
public enum ElSpaceAlignment
{
    /// <summary>交叉轴居中（默认）。</summary>
    Center,

    /// <summary>交叉轴起始对齐。</summary>
    Start,

    /// <summary>交叉轴末尾对齐。</summary>
    End,

    /// <summary>拉伸填满交叉轴。</summary>
    Stretch,

    /// <summary>按基线对齐。</summary>
    Baseline,
}

/// <summary>分段控制器排列方向，对应 Element Plus <c>el-segmented</c> 的 <c>direction</c>。</summary>
public enum ElSegmentedDirection
{
    /// <summary>水平排列（默认）。</summary>
    Horizontal,

    /// <summary>垂直排列。</summary>
    Vertical,
}

/// <summary>分割线线型，对应 Element Plus <c>el-divider</c> 的 <c>border-style</c>。</summary>
public enum ElDividerBorderStyle
{
    /// <summary>实线（默认）。</summary>
    Solid,

    /// <summary>虚线。</summary>
    Dashed,

    /// <summary>点线。</summary>
    Dotted,
}

/// <summary>描述列表排列方向，对应 Element Plus <c>el-descriptions</c> 的 <c>direction</c>。</summary>
public enum ElDescriptionsDirection
{
    /// <summary>标签在左、值在右（默认）。</summary>
    Horizontal,

    /// <summary>标签在上、值在下。</summary>
    Vertical,
}

/// <summary>表格 / 描述列表单元格的水平对齐方式（替代 WPF 的 <c>HorizontalAlignment</c>）。</summary>
public enum ElContentAlignment
{
    /// <summary>靠左（默认）。</summary>
    Left,

    /// <summary>居中。</summary>
    Center,

    /// <summary>靠右。</summary>
    Right,
}

/// <summary>
/// 图片拉伸方式，对应 WPF 的 <c>System.Windows.Media.Stretch</c>（WinForms 无该类型，故在此定义等价枚举）。
/// </summary>
public enum ElStretch
{
    /// <summary>按原始尺寸居中显示。</summary>
    None,

    /// <summary>拉伸填满，忽略宽高比。</summary>
    Fill,

    /// <summary>等比缩放到完整可见并居中留白（默认）。</summary>
    Uniform,

    /// <summary>等比缩放到填满并裁剪溢出部分。</summary>
    UniformToFill,
}

/// <summary>折叠面板展开图标的位置，对应 Element Plus <c>el-collapse</c> 的 <c>expand-icon-position</c>。</summary>
public enum ElCollapseIconPosition
{
    /// <summary>图标在右、标题在左（默认，与 WPF 一致）。</summary>
    Right,

    /// <summary>图标在左、标题紧随其后。</summary>
    Left,
}
