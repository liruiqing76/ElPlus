#pragma once

#include <QString>

/**
 * @brief 简体 / 繁体中文转换（字符级映射）。
 *
 * 映射表由 OpenCC 的 STCharacters / TSCharacters 字典整理（Apache-2.0），
 * 采用常见一对一首选结果；用于日记正文与标题的简繁转换。
 */
class DiaryChinese {
public:
    /** @brief 简体转繁体。 */
    static QString toTraditional(const QString& text);
    /** @brief 繁体转简体。 */
    static QString toSimplified(const QString& text);
    /** @brief 按 toTraditional 选择转换方向。 */
    static QString convert(const QString& text, bool toTraditional);
};
