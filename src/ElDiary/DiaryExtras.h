#pragma once

#include "DiaryModel.h"

#include <QColor>
#include <QDate>
#include <QDateTime>
#include <QList>
#include <QPixmap>
#include <QPair>
#include <QString>
#include <QStringList>

namespace DiaryUi {

/** @brief 日记模板（内置 10 个 + 用户自定义，保存在 eldiary-config.json）。 */
struct DiaryTemplateDef {
    QString name;
    QString description;
    QString content;
    bool builtIn = false;
};

/** @brief 纸张 / 纸纹定义：plain（纯色）/ lines（横线）/ grid（方格）/ dots（点阵）/ letter（信纸）。 */
struct DiaryPaperDef {
    QString name;
    QString kind = QStringLiteral("plain");
    QString baseColor = QStringLiteral("#FFFFFF");
    QString lineColor = QStringLiteral("#D9E2EC");
    int spacing = 28;
    bool builtIn = false;

    /** @brief 中文说明（用于纸张列表与预览）。 */
    QString description() const;
};

/** @brief 段落样式定义（样式下拉框与样式管理器使用）。 */
struct DiaryStyleDef {
    QString name;
    int headingLevel = 0;   ///< 0 正文，1–4 标题级别
    double fontScale = 1.0; ///< 相对正文字号 14px 的倍率
    bool bold = false;
    bool italic = false;
    bool underline = false;
    bool strikeOut = false;
    int alignment = 0;      ///< 0 左对齐，1 居中，2 右对齐
    QString color;          ///< 空字符串表示跟随正文颜色
    double lineHeight = 135.0; ///< 行高百分比
    bool quote = false;
    bool code = false;
    bool builtIn = false;
};

/** @brief 模板宏展开上下文。 */
struct DiaryTemplateContext {
    QString notebookName;
    QString title;
    QString tags;
    QString weather = QStringLiteral("晴");
    QDate date;
    QDateTime now;
};

/** @brief 10 个内置模板（与 eDiary 模板列表一致，内容支持 {{宏}}）。 */
QList<DiaryTemplateDef> defaultTemplates();
/** @brief 内置纸纹（白色 / 护眼暖纸 / 横线纸 / 方格纸 / 点阵纸 / 信纸）。 */
QList<DiaryPaperDef> defaultPapers();
/** @brief 内置段落样式（正文 / 标题 1–4 / 引用 / 代码块）。 */
QList<DiaryStyleDef> defaultStyles();

/** @brief 默认编辑器工具栏按钮命令列表。 */
QStringList defaultToolbarCommands();
/** @brief 全部可加入工具栏的命令与标签（command, label）。 */
QList<QPair<QString, QString>> allToolbarCommands();
/** @brief 命令对应的工具栏标签；未知命令返回命令本身。 */
QString toolbarCommandLabel(const QString& command);

/** @brief 字体下拉预设（常见中文 / 英文字体显示名）。 */
QStringList fontFamilyPresets();
/** @brief 把 Windows / Qt 字体族名归一化为下拉显示名（如 Microsoft YaHei UI -> 微软雅黑）。 */
QString fontFamilyDisplayName(const QString& family);
/** @brief 下拉显示名展开为实际可写入 QTextCharFormat 的字体族候选列表。 */
QStringList fontFamilyResolve(const QString& displayName);
/** @brief 字号下拉预设（初号 / 小初 / 一号 ... 小四 / 五号 ... 八号）。 */
QStringList fontSizePresetNames();
/** @brief 字号预设对应的磅值（pt）；未知名称返回 0。 */
double fontSizePresetPoints(const QString& presetName);
/** @brief 按磅值找最接近的字号预设名称（用于同步工具栏显示）。 */
QString fontSizePresetNameForPoints(double points);

/** @brief 从样式列表取全部名称（用于样式下拉框）。 */
QStringList styleNames(const QList<DiaryStyleDef>& styles);
/** @brief 按名称查找样式；找不到返回 nullptr。 */
const DiaryStyleDef* findStyle(const QList<DiaryStyleDef>& styles, const QString& name);
/** @brief 按名称查找模板；找不到返回 nullptr。 */
const DiaryTemplateDef* findTemplate(const QList<DiaryTemplateDef>& templates, const QString& name);
/** @brief 按名称查找纸张；找不到返回 nullptr。 */
const DiaryPaperDef* findPaper(const QList<DiaryPaperDef>& papers, const QString& name);

/** @brief 每日一句（按日期确定性选取，离线可用）。 */
QString quoteForDate(const QDate& date);
/** @brief 展开模板宏 {{date}} / {{time}} / {{lunar}} / {{notebook}} / {{title}} / {{tags}} / {{weather}} / {{quote}} 等。 */
QString expandTemplateMacros(const QString& text, const DiaryTemplateContext& context);

/** @brief 纸张底色。 */
QColor paperBaseColor(const DiaryPaperDef& paper);
/** @brief 生成可平铺的纸张图案（纯色 / 横线 / 方格 / 点阵 / 信纸）。 */
QPixmap renderPaperTile(const DiaryPaperDef& paper, int tileSize = 0);

} // namespace DiaryUi
