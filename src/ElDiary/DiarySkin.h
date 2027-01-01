#pragma once

#include <QColor>
#include <QString>
#include <QStringList>

/**
 * @brief eDiary 皮肤配色数据（与控件实现解耦，切换皮肤只替换本结构）。
 *
 * 6 套皮肤对应 eDiary 安装目录下的 Default / Dark / Warm / NeoStyle / Win10 / Win98；
 * 每套皮肤同时映射到一套 ElPlus 内置主题，保证 ElPlus 组件与自绘面板外观一致。
 */
struct DiarySkinColors {
    QColor titleTop;
    QColor titleBottom;
    QColor titleText;
    QColor titleButtonHover;
    QColor titleCloseHover;

    QColor menuBg;
    QColor menuText;
    QColor menuHoverBg;
    QColor menuTextHover;

    QColor railBg;
    QColor railText;
    QColor railSelectedBg;
    QColor railSelectedText;

    QColor panelBg;
    QColor panelAltBg;
    QColor panelBorder;
    QColor panelText;
    QColor panelMuted;

    QColor searchBg;
    QColor searchBorder;
    QColor searchText;
    QColor searchPlaceholder;

    QColor calendarHeaderBg;
    QColor calendarHeaderText;
    QColor calendarWeekBg;
    QColor calendarWeekText;
    QColor calendarDayBg;
    QColor calendarOtherBg;
    QColor calendarDayText;
    QColor calendarOtherText;
    QColor calendarMarkedText;
    QColor calendarSelectedBg;
    QColor calendarSelectedText;

    QColor tagsHeaderBg;
    QColor tagsBg;
    QColor tagText;
    QColor tagSelectedBg;

    QColor quickBarBg;
    QColor quickBarText;
    QColor accent;

    QColor treeBg;
    QColor treeText;
    QColor treeMuted;
    QColor treeSelectedBg;
    QColor treeSelectedText;
    QColor treeLine;
    QColor treeHoverBg;

    QColor tabBarBg;
    QColor tabActiveBg;
    QColor tabText;
    QColor tabIcon;
    QColor editorBackdrop;
    QColor pageBg;
    QColor pageBorder;
    QColor rulerBg;
    QColor rulerText;
    QColor rulerMark;

    QColor attachBg;
    QColor attachText;
    QColor attachMuted;
    QColor attachHoverBg;

    QColor statusBg;
    QColor statusBgBottom;
    QColor statusText;

    QColor scrollTrack;
    QColor scrollThumb;

    QColor editorText;
    QColor editorSelectionBg;
    QColor editorSelectionText;
    QColor linkColor;

    QColor dialogBg;
    QColor dialogBorder;
    QColor cardBg;
    QColor cardBorder;
};

/** @brief 皮肤注册表：按名称取配色并应用到全局 ElPlus 主题。 */
class DiarySkin {
public:
    /** @brief 全部皮肤名称（按 eDiary 皮肤顺序）。 */
    static QStringList names();
    /** @brief 皮肤显示名（含中文说明）。 */
    static QString displayName(const QString& name);
    /** @brief 取皮肤配色；未知名称回退 Default。 */
    static DiarySkinColors colors(const QString& name);
    /** @brief 当前皮肤名称。 */
    static QString currentName();
    /** @brief 当前皮肤配色。 */
    static DiarySkinColors current();
    /** @brief 应用皮肤（更新当前皮肤并切换对应的 ElPlus 主题，触发全局重绘）。 */
    static void apply(const QString& name);
    /** @brief 皮肤映射的 ElPlus 主题名。 */
    static QString mappedTheme(const QString& name);
};
