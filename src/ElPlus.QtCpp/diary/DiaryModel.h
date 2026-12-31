#pragma once

#include <QDate>
#include <QDateTime>
#include <QList>
#include <QString>
#include <QStringList>

/**
 * @brief 单篇日记 / 文档条目。
 *
 * 数据模型与 eDiary 的“每个日记本一个数据文件、以时间为主线”保持一致：
 * 每篇条目包含创建时间、标题、富文本 HTML、标签、删除 / 收藏状态。
 */
struct DiaryEntry {
    QString id;
    QString title;
    QDateTime created;
    QDateTime updated;
    QString html;
    QStringList tags;
    bool deleted = false;
    bool starred = false;
    bool document = false;

    /** @brief 条目所属日期（按创建时间）。 */
    QDate date() const { return created.date(); }
};

/**
 * @brief 日记本数据与业务规则（与界面无关，便于单元测试）。
 *
 * 负责条目的增删改查、按年 / 月 / 日分组、标签统计、关键词搜索（支持空格多词与 `|` 或匹配）、
 * 以及 `.edf` 本地数据文件的读写（文件头 `ELDIARY-EDF 1` + UTF-8 JSON）。
 */
class DiaryNotebook {
public:
    QString name = QStringLiteral("我的日记本");
    QString filePath;
    QList<DiaryEntry> entries;
    QStringList tagDefinitions = {QStringLiteral("工作笔记"), QStringLiteral("生活杂记"), QStringLiteral("心情随笔")};

    /** @brief 创建与 eDiary 欢迎页一致的示例日记本（32 篇：2023=19、2024=4、2025=7、2026=2）。 */
    static DiaryNotebook createSample();

    /** @brief 从 `.edf` 文件加载；失败返回 false 并写入 error。 */
    static bool loadFromFile(const QString& path, DiaryNotebook* out, QString* error = nullptr);
    /** @brief 保存到 `.edf` 文件；失败返回 false 并写入 error。 */
    bool saveToFile(const QString& path, QString* error = nullptr) const;

    /** @brief 序列化为 `.edf` 文本（文件头 + 格式化 JSON）。 */
    static QString serialize(const DiaryNotebook& notebook);
    /** @brief 从 `.edf` 文本反序列化；兼容无文件头的纯 JSON。 */
    static bool deserialize(const QString& text, DiaryNotebook* out, QString* error = nullptr);

    /** @brief 查找条目（含回收站）。 */
    DiaryEntry* findEntry(const QString& id);
    const DiaryEntry* findEntry(const QString& id) const;

    /** @brief 新建日记（返回新条目 id）。 */
    QString addEntry(const QDate& date, const QString& title, const QString& html = QString());
    /** @brief 更新条目标题 / 正文 / 标签 / 收藏状态。 */
    bool updateEntry(const QString& id, const QString& title, const QString& html,
                     const QStringList& tags, bool starred);
    /** @brief 移入回收站（软删除）。 */
    bool removeEntry(const QString& id);
    /** @brief 从回收站恢复。 */
    bool restoreEntry(const QString& id);
    /** @brief 彻底删除。 */
    bool purgeEntry(const QString& id);
    /** @brief 克隆文章并返回新条目 id。 */
    QString cloneEntry(const QString& id);
    /** @brief 切换收藏状态。 */
    bool toggleStar(const QString& id);
    /** @brief 为条目添加标签（去重）。 */
    bool addTag(const QString& id, const QString& tag);

    /** @brief 有效日记（未删除且不是文档）。 */
    QList<const DiaryEntry*> diaryEntries() const;
    /** @brief 有效文档（未删除且标记为文档）。 */
    QList<const DiaryEntry*> documentEntries() const;
    /** @brief 回收站条目。 */
    QList<const DiaryEntry*> deletedEntries() const;

    int totalCount() const;
    int deletedCount() const;
    int countForDate(const QDate& date) const;
    int countForMonth(int year, int month) const;
    int countForYear(int year) const;
    int tagCount(const QString& tag) const;

    /** @brief 有日记的年份（降序）。 */
    QList<int> years() const;
    /** @brief 指定年份有日记的月份（降序）。 */
    QList<int> months(int year) const;
    /** @brief 指定日期的日记（按时间升序）。 */
    QList<const DiaryEntry*> entriesForDate(const QDate& date) const;
    /** @brief 指定月份的日记（按时间升序）。 */
    QList<const DiaryEntry*> entriesForMonth(int year, int month) const;
    /** @brief 指定年份的日记（按时间升序）。 */
    QList<const DiaryEntry*> entriesForYear(int year) const;
    /** @brief 指定标签的日记（按时间降序）。 */
    QList<const DiaryEntry*> entriesForTag(const QString& tag) const;
    /** @brief 收藏的日记（按时间降序）。 */
    QList<const DiaryEntry*> starredEntries() const;
    /** @brief 搜索标题 / 纯文本 / 标签；空格分词为 AND，`|` 分隔为 OR。 */
    QList<const DiaryEntry*> search(const QString& keyword) const;
    /** @brief 按日期倒序排列全部有效日记。 */
    QList<const DiaryEntry*> sortedDiaryEntries() const;

    /** @brief HTML 转纯文本。 */
    static QString plainText(const QString& html);
    /** @brief 字数统计：中文按字、英文按词，忽略空白与标点。 */
    static int wordCount(const QString& html);
    /** @brief 导出整本日记为 HTML。 */
    QString exportHtml() const;
    /** @brief 导出整本日记为纯文本。 */
    QString exportTxt() const;
    /** @brief 导出单篇条目为 HTML 文件。 */
    bool exportEntryHtml(const QString& id, const QString& path, QString* error = nullptr) const;

private:
    static QString normalizeTag(const QString& tag);
    void ensureTagDefinition(const QString& tag);
};
