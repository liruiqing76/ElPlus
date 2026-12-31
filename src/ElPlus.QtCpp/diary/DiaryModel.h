#pragma once

#include <QByteArray>
#include <QDate>
#include <QDateTime>
#include <QList>
#include <QString>
#include <QStringList>

class QTextDocument;

/**
 * @brief 条目附件（链接 / 文件 / 图片 / 批注）。
 *
 * `kind` 取值：`link`（超链接）、`file`（本地文件）、`image`（图片）、`comment`（批注）。
 * `target` 对链接是 URL，对文件 / 图片是相对日记本目录的路径，对批注是批注正文。
 */
struct DiaryAttachment {
    QString id;
    QString kind;
    QString name;
    QString target;
    QDateTime created;
    qint64 size = 0;
};

/**
 * @brief 日历备忘（支持不重复 / 每天 / 每周 / 每月 / 每年）。
 */
struct DiaryMemo {
    QString id;
    QString title;
    QString content;
    QDateTime when;
    int repeat = 0;       ///< 0 不重复，1 每天，2 每周，3 每月，4 每年
    int remindMinutes = 0; ///< 提前提醒分钟数，0 表示不提醒
    bool enabled = true;
    bool done = false;

    /** @brief 该备忘在指定日期是否发生（按重复规则展开）。 */
    bool occursOn(const QDate& date) const;
};

/**
 * @brief 单篇日记 / 文档条目。
 *
 * 数据模型与 eDiary 的“每个日记本一个数据文件、以时间为主线”保持一致：
 * 每篇条目包含创建时间、标题、正文（HTML 或 Markdown）、标签、附件、删除 / 收藏状态。
 */
struct DiaryEntry {
    QString id;
    QString title;
    QDateTime created;
    QDateTime updated;
    QString html;
    QStringList tags;
    QList<DiaryAttachment> attachments;
    bool markdown = false;
    bool deleted = false;
    bool starred = false;
    bool document = false;
    QString paper;          ///< 条目的纸张 / 纸纹名称（空字符串表示跟随默认纸张）

    /** @brief 条目所属日期（按创建时间）。 */
    QDate date() const { return created.date(); }
};

/** @brief 搜索命中（带上下文片段）。 */
struct DiarySearchHit {
    QString id;
    QString title;
    QString snippet;
    QDateTime created;
};

/** @brief 待办汇总条目。 */
struct DiaryTodoItem {
    QString entryId;
    QString entryTitle;
    QString text;
    bool done = false;
    QDate date;
};

/**
 * @brief 日记本数据与业务规则（与界面无关，便于单元测试）。
 *
 * 负责条目的增删改查、按年 / 月 / 日分组、标签统计、关键词搜索（支持空格多词与 `|` 或匹配）、
 * 附件与日历备忘、Markdown 互转、SQLite 存储（`.db`，可选字段级加密，兼容读取旧版 `ELDIARY-EDF 1/2` 文本格式）、
 * 备份、合并 / 分卷、统计与导入导出。
 */
class DiaryNotebook {
public:
    QString name = QStringLiteral("我的日记本");
    QString filePath;
    QList<DiaryEntry> entries;
    QList<DiaryMemo> memos;
    QStringList tagDefinitions = {QStringLiteral("工作笔记"), QStringLiteral("生活杂记"), QStringLiteral("心情随笔")};

    /** @brief 创建与 eDiary 欢迎页一致的示例日记本（32 篇：2023=19、2024=4、2025=7、2026=2）。 */
    static DiaryNotebook createSample();

    /** @brief 从 SQLite `.db` 文件加载（兼容旧版 `.edf` 文本格式）；加密文件需提供 password。失败返回 false 并写入 error。 */
    static bool loadFromFile(const QString& path, DiaryNotebook* out, QString* error = nullptr,
                             const QString& password = QString());
    /** @brief 保存到 SQLite `.db` 文件；password 非空时对敏感字段加密后写入。失败返回 false 并写入 error。 */
    bool saveToFile(const QString& path, QString* error = nullptr,
                    const QString& password = QString()) const;
    /** @brief 判断文件是否需要密码（SQLite 加密标记或旧版 `ELDIARY-EDF 2`）。 */
    static bool isEncryptedFile(const QString& path);
    /** @brief 判断文件是否需要密码才能读取。 */
    static bool needsPassword(const QString& path) { return isEncryptedFile(path); }

    /** @brief 序列化为旧版 `ELDIARY-EDF` 文本快照（兼容 / 导入导出用）；password 非空时输出加密文本。 */
    static QString serialize(const DiaryNotebook& notebook, const QString& password = QString());
    /** @brief 从旧版文本快照反序列化；兼容无文件头的纯 JSON 与加密格式。 */
    static bool deserialize(const QString& text, DiaryNotebook* out, QString* error = nullptr,
                            const QString& password = QString());

    /** @brief 查找条目（含回收站）。 */
    DiaryEntry* findEntry(const QString& id);
    const DiaryEntry* findEntry(const QString& id) const;

    /** @brief 新建日记（返回新条目 id）。 */
    QString addEntry(const QDate& date, const QString& title, const QString& html = QString());
    /** @brief 更新条目标题 / 正文 / 标签 / 收藏状态（保留 Markdown / 附件 / 文档标记）。 */
    bool updateEntry(const QString& id, const QString& title, const QString& html,
                     const QStringList& tags, bool starred);
    /** @brief 更新条目正文（不改标题 / 标签 / 收藏）。 */
    bool updateEntryContent(const QString& id, const QString& html);
    /** @brief 切换文档 / 日记类型。 */
    bool toggleDocument(const QString& id);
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
    /** @brief 移除条目标签。 */
    bool removeTag(const QString& id, const QString& tag);
    /** @brief 设置条目的 Markdown 模式。 */
    bool setEntryMarkdown(const QString& id, bool markdown);

    /** @brief 为条目添加附件（返回附件 id）。 */
    QString addAttachment(const QString& entryId, const QString& kind, const QString& name,
                          const QString& target, qint64 size = 0);
    /** @brief 删除附件。 */
    bool removeAttachment(const QString& entryId, const QString& attachmentId);
    /** @brief 条目是否包含指定附件。 */
    bool hasAttachment(const QString& entryId, const QString& attachmentId) const;

    /** @brief 新增日历备忘（返回 id）。 */
    QString addMemo(const QString& title, const QString& content, const QDateTime& when,
                    int repeat = 0, int remindMinutes = 0);
    /** @brief 更新日历备忘。 */
    bool updateMemo(const QString& id, const QString& title, const QString& content,
                    const QDateTime& when, int repeat, int remindMinutes, bool enabled);
    /** @brief 删除日历备忘。 */
    bool removeMemo(const QString& id);
    /** @brief 查找日历备忘。 */
    DiaryMemo* findMemo(const QString& id);
    const DiaryMemo* findMemo(const QString& id) const;
    /** @brief 指定日期发生的备忘（按时间升序）。 */
    QList<const DiaryMemo*> memosForDate(const QDate& date) const;
    /** @brief 指定月份发生的备忘（按时间升序）。 */
    QList<const DiaryMemo*> memosForMonth(int year, int month) const;
    /** @brief 标题 / 内容搜索备忘。 */
    QList<const DiaryMemo*> searchMemos(const QString& keyword) const;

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

    /** @brief 有日记的年份（升序）。 */
    QList<int> years() const;
    /** @brief 指定年份有日记的月份（升序）。 */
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
    /** @brief 往年今日的日记（按年份升序）。 */
    QList<const DiaryEntry*> pastTodayEntries(const QDate& today = QDate::currentDate()) const;
    /** @brief 搜索标题 / 纯文本 / 标签；空格分词为 AND，`|` 分隔为 OR。 */
    QList<const DiaryEntry*> search(const QString& keyword) const;
    /** @brief 搜索并返回带上下文的高亮片段。 */
    QList<DiarySearchHit> searchWithSnippets(const QString& keyword, int maxSnippet = 48) const;
    /** @brief 汇总全部条目中的待办行。 */
    QList<DiaryTodoItem> todos() const;
    /** @brief 按日期倒序排列全部有效日记。 */
    QList<const DiaryEntry*> sortedDiaryEntries() const;

    /** @brief HTML 转纯文本。 */
    static QString plainText(const QString& html);
    /** @brief Markdown 转纯文本。 */
    static QString markdownPlainText(const QString& markdown);
    /** @brief 条目纯文本（自动区分 HTML / Markdown）。 */
    static QString entryPlainText(const DiaryEntry& entry);
    /** @brief 字数统计：中文按字、英文按词，忽略空白与标点。 */
    static int wordCount(const QString& html);
    /** @brief 纯文本字数统计：中文按字、英文按词，忽略空白与标点。 */
    static int plainWordCount(const QString& text);
    /** @brief 条目字数（自动区分 HTML / Markdown）。 */
    static int entryWordCount(const DiaryEntry& entry);
    /** @brief 把文档中引用的本地图片（相对路径按 baseDirectory 解析）载入为文档资源，供打印 / PDF / 图片导出使用。 */
    static void prepareDocumentImages(QTextDocument& document, const QString& baseDirectory);
    /** @brief 将 HTML 中可读取到的本地图片（相对路径按 baseDirectory 解析）内嵌为 data URI，得到不依赖外部文件的独立 HTML。 */
    static QString embedHtmlImages(const QString& html, const QString& baseDirectory);

    /** @brief HTML 转 Markdown（用于富文本切到 Markdown 模式）。 */
    static QString htmlToMarkdown(const QString& html);
    /** @brief Markdown 转 HTML 片段（用于预览、导出与切回富文本）。 */
    static QString markdownToHtml(const QString& markdown);
    /** @brief 纯文本转 HTML 段落。 */
    static QString plainTextToHtml(const QString& text);

    /** @brief 总字数（全部有效日记）。 */
    int totalWordCount() const;
    /** @brief 指定年份字数。 */
    int wordCountForYear(int year) const;
    /** @brief 指定年份 12 个月的字数。 */
    QList<int> monthlyWordCounts(int year) const;
    /** @brief 有写作的天数。 */
    int writingDays() const;
    /** @brief 最长连续写作天数。 */
    int longestStreak() const;
    /** @brief 当前连续写作天数（截至 today）。 */
    int currentStreak(const QDate& today = QDate::currentDate()) const;

    /** @brief 导出整本日记为 HTML（Markdown 条目自动转换）。 */
    QString exportHtml() const;
    /** @brief 导出整本日记为纯文本。 */
    QString exportTxt() const;
    /** @brief 导出整本日记为 Markdown。 */
    QString exportMarkdown() const;
    /** @brief 导出单篇条目为 HTML 文件。 */
    bool exportEntryHtml(const QString& id, const QString& path, QString* error = nullptr) const;
    /** @brief 导出单篇条目或整本日记为 PDF（entryId 为空时导出整本带目录的 PDF）。 */
    bool exportPdf(const QString& path, const QString& entryId, QString* error = nullptr) const;
    /** @brief 将单篇条目渲染为一张长图片（PNG/JPG，eDiary「导出为图片」对齐）。 */
    bool exportEntryImage(const QString& id, const QString& path, QString* error = nullptr) const;

    /** @brief 合并另一个日记本（按 id 去重，较新的 updated 覆盖；返回新增 / 更新条目数）。 */
    int mergeFrom(const DiaryNotebook& other);
    /** @brief 按年份导出分卷日记本到目录；返回生成的文件路径列表。 */
    QStringList splitByYear(const QString& directory, QString* error = nullptr) const;

    /** @brief 创建备份（`path` 为原文件；自动轮换 .bak / .bak1 / .bak2，返回备份路径）。 */
    static QString createBackup(const QString& path, int keep = 3);
    /** @brief 从备份恢复文件（先把当前文件另存为 .before-restore）。 */
    static bool restoreBackup(const QString& backupPath, const QString& targetPath,
                              QString* error = nullptr);

    /** @brief 导入 DayOne JSON 导出数据（支持数组或带 entries 字段的对象）。 */
    int importDayOne(const QByteArray& json, QString* error = nullptr);
    /** @brief 导入 txt / md / html 文本内容（文件名可带 yyyy-MM-dd 时间戳）；返回新条目 id。 */
    QString importTextContent(const QString& title, const QByteArray& data, const QString& suffix = QString());

    /** @brief 清理不再被任何条目引用的空标签定义。 */
    void normalizeTags();

private:
    static QString normalizeTag(const QString& tag);
    void ensureTagDefinition(const QString& tag);
};
