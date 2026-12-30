#pragma once

#include <QList>
#include <QStringList>

namespace ElPlus {
class ElWidget;
}

namespace DemoPages {

/** @brief 创建全部 Demo 页面（顺序与侧栏菜单一致）。 */
QList<ElPlus::ElWidget*> createPages();

/** @brief 页面名称（用于截图文件名）。 */
QStringList pageNames();

} // namespace DemoPages
