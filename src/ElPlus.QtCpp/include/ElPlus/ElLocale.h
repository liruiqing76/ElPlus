#pragma once

#include <QHash>
#include <QString>
#include <QStringList>

namespace ElPlus {

/**
 * @brief 一套文案表（对应 WPF / WinForms / ElQT Python 的 ElLocale）。
 *
 * 内置 8 套语言 × 102 个文案键，数据来自 `:/elplus/data/locales.json`。
 */
class ElLocale {
public:
    ElLocale() = default;
    ElLocale(const QString& name, const QHash<QString, QString>& data);

    QString name() const { return m_name; }
    /** @brief 取文案；未知键返回 key 本身（或 fallback）。 */
    QString text(const QString& key, const QString& fallback = QString()) const;
    /** @brief 键是否存在。 */
    bool contains(const QString& key) const { return m_data.contains(key); }
    QString operator[](const QString& key) const { return text(key, key); }
    /** @brief 基于当前语言包派生新语言包（合并覆盖）。 */
    ElLocale with(const QHash<QString, QString>& overrides,
                  const QString& name = QString()) const;
    const QHash<QString, QString>& items() const { return m_data; }

    /** @brief 内置语言标识列表（zh-CN, en-US, zh-TW, ja-JP, ko-KR, fr-FR, de-DE, es-ES）。 */
    static QStringList names();
    /** @brief 按语言标识获取内置语言包（前缀匹配，未知标识回落 zh-CN）。 */
    static ElLocale fromName(const QString& name = QString());
    /** @brief 按全局默认语言取语言包。 */
    static ElLocale current();

private:
    QString m_name = QStringLiteral("zh-CN");
    QHash<QString, QString> m_data;
};

} // namespace ElPlus
