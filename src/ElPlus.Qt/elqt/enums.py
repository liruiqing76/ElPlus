"""ElQT 公共枚举（命名与 ElPlus 的 C# 枚举对齐，值用 C# 名称）。"""

from __future__ import annotations

from enum import Enum


def coerce_enum(value, enum_cls, default=None):
    """把字符串 / 枚举值归一化为枚举实例（大小写不敏感，忽略 - 与 _）。"""
    if value is None:
        return default
    if isinstance(value, enum_cls):
        return value
    if isinstance(value, Enum):
        value = value.value
    key = str(value).strip().replace("-", "").replace("_", "").lower()
    for member in enum_cls:
        if member.name.replace("_", "").lower() == key or str(member.value).replace("-", "").replace("_", "").lower() == key:
            return member
    names = ", ".join(m.name for m in enum_cls)
    raise ValueError(f"未知的 {enum_cls.__name__} 取值: {value}（可选: {names}）")


class ElButtonType(str, Enum):
    """按钮类型（默认 / 主要 / 成功 / 警告 / 危险 / 信息）。"""

    DEFAULT = "Default"
    PRIMARY = "Primary"
    SUCCESS = "Success"
    WARNING = "Warning"
    DANGER = "Danger"
    INFO = "Info"


class ElTagType(str, Enum):
    """标签类型（主要 / 成功 / 信息 / 警告 / 危险）。"""

    PRIMARY = "Primary"
    SUCCESS = "Success"
    INFO = "Info"
    WARNING = "Warning"
    DANGER = "Danger"


class ElTagEffect(str, Enum):
    """标签主题效果（浅色 / 深色 / 朴素）。"""

    LIGHT = "Light"
    DARK = "Dark"
    PLAIN = "Plain"


class ElBadgeType(str, Enum):
    """徽标类型（主要 / 成功 / 警告 / 危险 / 信息）。"""

    PRIMARY = "Primary"
    SUCCESS = "Success"
    WARNING = "Warning"
    DANGER = "Danger"
    INFO = "Info"


class ElShape(str, Enum):
    """形状（圆形 / 方形）。"""

    CIRCLE = "Circle"
    SQUARE = "Square"


class ElTextType(str, Enum):
    """文本语义类型（默认 / 主要 / 成功 / 信息 / 警告 / 危险）。"""

    PRIMARY = "Primary"
    SUCCESS = "Success"
    INFO = "Info"
    WARNING = "Warning"
    DANGER = "Danger"


class ElAlertType(str, Enum):
    """警告提示类型（成功 / 警告 / 信息 / 错误）。"""

    SUCCESS = "Success"
    WARNING = "Warning"
    INFO = "Info"
    ERROR = "Error"


class ElAlertEffect(str, Enum):
    """警告提示主题效果（浅色 / 深色）。"""

    LIGHT = "Light"
    DARK = "Dark"


class ElProgressType(str, Enum):
    """进度条形态（线形 / 环形 / 仪表盘）。"""

    LINE = "Line"
    CIRCLE = "Circle"
    DASHBOARD = "Dashboard"


class ElProgressStatus(str, Enum):
    """进度条状态（无 / 成功 / 警告 / 异常）。"""

    NONE = "None"
    SUCCESS = "Success"
    WARNING = "Warning"
    EXCEPTION = "Exception"


class ElSkeletonVariant(str, Enum):
    """骨架屏占位形态（段落 / 文本 / 标题 / 按钮 / 图片 / 圆形 / 矩形）。"""

    P = "P"
    TEXT = "Text"
    H1 = "H1"
    H3 = "H3"
    H5 = "H5"
    CAPTION = "Caption"
    BUTTON = "Button"
    IMAGE = "Image"
    CIRCLE = "Circle"
    RECT = "Rect"


class ElDirection(str, Enum):
    """排列方向（水平 / 垂直）。"""

    HORIZONTAL = "Horizontal"
    VERTICAL = "Vertical"


class ElDividerDirection(str, Enum):
    """分割线方向（水平 / 垂直）。"""

    HORIZONTAL = "Horizontal"
    VERTICAL = "Vertical"


class ElContentPosition(str, Enum):
    """内容对齐位置（左 / 中 / 右）。"""

    LEFT = "Left"
    CENTER = "Center"
    RIGHT = "Right"


class ElBorderStyle(str, Enum):
    """边框线型（实线 / 虚线 / 点线）。"""

    SOLID = "Solid"
    DASHED = "Dashed"
    DOTTED = "Dotted"


class ElLinkType(str, Enum):
    """链接语义类型（默认 / 主要 / 成功 / 警告 / 危险 / 信息）。"""

    DEFAULT = "Default"
    PRIMARY = "Primary"
    SUCCESS = "Success"
    WARNING = "Warning"
    DANGER = "Danger"
    INFO = "Info"


class ElOverlayPlacement(str, Enum):
    """浮层定位方位（12 方位 + 视口居中 / 视口边缘定位）。"""

    TOP_START = "TopStart"
    TOP = "Top"
    TOP_END = "TopEnd"
    RIGHT_START = "RightStart"
    RIGHT = "Right"
    RIGHT_END = "RightEnd"
    BOTTOM_START = "BottomStart"
    BOTTOM = "Bottom"
    BOTTOM_END = "BottomEnd"
    LEFT_START = "LeftStart"
    LEFT = "Left"
    LEFT_END = "LeftEnd"
    VIEWPORT_CENTER = "ViewportCenter"
    VIEWPORT_TOP = "ViewportTop"
    VIEWPORT_TOP_START = "ViewportTopStart"
    VIEWPORT_TOP_END = "ViewportTopEnd"
    VIEWPORT_BOTTOM = "ViewportBottom"
    VIEWPORT_BOTTOM_START = "ViewportBottomStart"
    VIEWPORT_BOTTOM_END = "ViewportBottomEnd"
    VIEWPORT_LEFT_EDGE = "ViewportLeftEdge"
    VIEWPORT_RIGHT_EDGE = "ViewportRightEdge"
    VIEWPORT_TOP_EDGE = "ViewportTopEdge"
    VIEWPORT_BOTTOM_EDGE = "ViewportBottomEdge"


class ElOverlayTrigger(str, Enum):
    """浮层触发方式（悬浮 / 点击 / 聚焦 / 右键菜单）。"""

    HOVER = "Hover"
    CLICK = "Click"
    FOCUS = "Focus"
    CONTEXT_MENU = "ContextMenu"


class ElDrawerDirection(str, Enum):
    """抽屉展开方向（左 / 右 / 上 / 下）。"""

    LEFT = "Left"
    RIGHT = "Right"
    TOP = "Top"
    BOTTOM = "Bottom"


class ElNotificationPosition(str, Enum):
    """通知显示位置（屏幕四角）。"""

    TOP_RIGHT = "TopRight"
    TOP_LEFT = "TopLeft"
    BOTTOM_RIGHT = "BottomRight"
    BOTTOM_LEFT = "BottomLeft"


class ElMessageType(str, Enum):
    """消息类型（成功 / 警告 / 信息 / 错误）。"""

    SUCCESS = "Success"
    WARNING = "Warning"
    INFO = "Info"
    ERROR = "Error"


class ElCardShadow(str, Enum):
    """卡片阴影显示时机（始终 / 悬浮 / 从不）。"""

    ALWAYS = "Always"
    HOVER = "Hover"
    NEVER = "Never"


class ElAvatarShape(str, Enum):
    """头像形状（圆形 / 方形）。"""

    CIRCLE = "Circle"
    SQUARE = "Square"


class ElInputType(str, Enum):
    """输入框类型（单行文本 / 密码 / 多行文本）。"""

    TEXT = "Text"
    PASSWORD = "Password"
    TEXT_AREA = "TextArea"


class ElRadioGroupDirection(str, Enum):
    """单选组排列方向（水平 / 垂直）。"""

    HORIZONTAL = "Horizontal"
    VERTICAL = "Vertical"


class ElFormLabelPosition(str, Enum):
    """表单标签位置（左 / 右 / 上）。"""

    LEFT = "Left"
    RIGHT = "Right"
    TOP = "Top"


class ElImageFit(str, Enum):
    """图片适配模式（填充 / 包含 / 覆盖 / 原始 / 缩小）。"""

    FILL = "Fill"
    CONTAIN = "Contain"
    COVER = "Cover"
    NONE = "None"
    SCALE_DOWN = "ScaleDown"
