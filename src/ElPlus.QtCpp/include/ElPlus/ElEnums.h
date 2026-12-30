#pragma once

#include <QString>

namespace ElPlus {

enum class ElButtonType { Default, Primary, Success, Warning, Danger, Info };
enum class ElTagType { Primary, Success, Info, Warning, Danger };
enum class ElTagEffect { Light, Dark, Plain };
enum class ElBadgeType { Primary, Success, Warning, Danger, Info };
enum class ElAlertType { Success, Warning, Info, Error };
enum class ElAlertEffect { Light, Dark };
enum class ElProgressType { Line, Circle, Dashboard };
enum class ElProgressStatus { None, Success, Warning, Exception };
enum class ElCardShadow { Always, Hover, Never };
enum class ElAvatarShape { Circle, Square };
enum class ElDirection { Horizontal, Vertical };
enum class ElContentPosition { Left, Center, Right };
enum class ElLinkType { Default, Primary, Success, Warning, Danger, Info };
enum class ElTextType { Primary, Success, Info, Warning, Danger };
enum class ElMessageType { Success, Warning, Info, Error };
enum class ElOverlayTrigger { Hover, Click, Focus, ContextMenu };
enum class ElOverlayPlacement {
    TopStart, Top, TopEnd, RightStart, Right, RightEnd,
    BottomStart, Bottom, BottomEnd, LeftStart, Left, LeftEnd,
    ViewportCenter, ViewportTop, ViewportTopStart, ViewportTopEnd,
    ViewportBottom, ViewportBottomStart, ViewportBottomEnd,
    ViewportLeftEdge, ViewportRightEdge, ViewportTopEdge, ViewportBottomEdge
};
enum class ElDrawerDirection { Left, Right, Top, Bottom };
enum class ElNotificationPosition { TopRight, TopLeft, BottomRight, BottomLeft };
enum class ElImageFit { Fill, Contain, Cover, None, ScaleDown };
enum class ElInputType { Text, Password, TextArea };

/** @brief 语义类型名转颜色令牌前缀（Default 返回空字符串）。 */
inline QString semanticToken(ElButtonType type) {
    switch (type) {
    case ElButtonType::Primary: return QStringLiteral("Primary");
    case ElButtonType::Success: return QStringLiteral("Success");
    case ElButtonType::Warning: return QStringLiteral("Warning");
    case ElButtonType::Danger: return QStringLiteral("Danger");
    case ElButtonType::Info: return QStringLiteral("Info");
    case ElButtonType::Default:
    default: return QString();
    }
}

inline QString semanticToken(ElTagType type) {
    switch (type) {
    case ElTagType::Primary: return QStringLiteral("Primary");
    case ElTagType::Success: return QStringLiteral("Success");
    case ElTagType::Info: return QStringLiteral("Info");
    case ElTagType::Warning: return QStringLiteral("Warning");
    case ElTagType::Danger: return QStringLiteral("Danger");
    }
    return QStringLiteral("Primary");
}

inline QString semanticToken(ElBadgeType type) {
    switch (type) {
    case ElBadgeType::Primary: return QStringLiteral("Primary");
    case ElBadgeType::Success: return QStringLiteral("Success");
    case ElBadgeType::Warning: return QStringLiteral("Warning");
    case ElBadgeType::Danger: return QStringLiteral("Danger");
    case ElBadgeType::Info: return QStringLiteral("Info");
    }
    return QStringLiteral("Danger");
}

inline QString semanticToken(ElAlertType type) {
    switch (type) {
    case ElAlertType::Success: return QStringLiteral("Success");
    case ElAlertType::Warning: return QStringLiteral("Warning");
    case ElAlertType::Info: return QStringLiteral("Info");
    case ElAlertType::Error: return QStringLiteral("Danger");
    }
    return QStringLiteral("Info");
}

inline QString semanticToken(ElLinkType type) {
    switch (type) {
    case ElLinkType::Primary: return QStringLiteral("Primary");
    case ElLinkType::Success: return QStringLiteral("Success");
    case ElLinkType::Warning: return QStringLiteral("Warning");
    case ElLinkType::Danger: return QStringLiteral("Danger");
    case ElLinkType::Info: return QStringLiteral("Info");
    case ElLinkType::Default: return QString();
    }
    return QString();
}

inline QString semanticToken(ElTextType type) {
    switch (type) {
    case ElTextType::Primary: return QStringLiteral("Primary");
    case ElTextType::Success: return QStringLiteral("Success");
    case ElTextType::Info: return QStringLiteral("Info");
    case ElTextType::Warning: return QStringLiteral("Warning");
    case ElTextType::Danger: return QStringLiteral("Danger");
    }
    return QString();
}

} // namespace ElPlus
