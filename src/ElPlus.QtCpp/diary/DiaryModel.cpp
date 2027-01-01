#include "DiaryModel.h"

#include <QCryptographicHash>
#include <QDir>
#include <QFile>
#include <QFileInfo>
#include <QFont>
#include <QImage>
#include <QJsonArray>
#include <QJsonDocument>
#include <QJsonObject>
#include <QPageLayout>
#include <QPageSize>
#include <QPainter>
#include <QPdfWriter>
#include <QRegularExpression>
#include <QSaveFile>
#include <QSqlDatabase>
#include <QSqlError>
#include <QSqlQuery>
#include <QTextBlock>
#include <QTextDocument>
#include <QTextFragment>
#include <QTextList>
#include <QTextTable>
#include <ElPlus/ElSyntax.h>

#include <QUrl>
#include <QUuid>

#include <algorithm>
#include <functional>

namespace {

const QString kFileHeader = QStringLiteral("ELDIARY-EDF 1");
const QString kEncryptedHeader = QStringLiteral("ELDIARY-EDF 2");
const int kKeyIterations = 4096;

QString welcomeHtml() {
    return QString::fromUtf8(R"HTML(<h1 style="font-size:18px; font-weight:700;">欢迎使用 eDiary！</h1>
<p style="font-size:14px; margin-top:10px;">eDiary是一款日记软件，您也可以用它来记录流水帐、写工作日志，记录学习心得，或者用它来管理您的日常文档。eDiary以时间为主线，以文字为载体，记录您的心路历程。</p>
<p><br/></p>
<p style="font-size:14px;"><b>软件特点：</b></p>
<ul>
<li>严格的数据加密机制，充分保护用户隐私；</li>
<li>出色的编辑功能，编辑器体验和 Word 一致；</li>
<li>支持日记模板功能，并内置常用模板；</li>
<li>支持 Markdown、双链、代码块；</li>
<li>支持多端数据云同步；</li>
<li>AI 写作助手，提供写作建议，节省写作时间；</li>
<li>简洁合理的文档管理功能，为您梳理日常信息；</li>
<li>每个日记本对应一个单独的数据文件，干净简单。</li>
</ul>
<p><br/></p>
<p style="font-size:14px;"><b>eDiary 4.x 的主要新特性：</b></p>
<ul>
<li>支持云同步。</li>
<li>支持高分辨率屏幕。</li>
<li>支持 Markdown。<a href="ediary://markdown">详见示例&gt;&gt;</a></li>
<li>支持双链。<a href="ediary://backlink">详见示例&gt;&gt;</a></li>
<li>支持简单代码块。<a href="ediary://code">详见示例&gt;&gt;</a></li>
</ul>
<p><br/></p>
<p style="font-size:14px;"><b>更多实用功能：</b></p>
<ul>
<li>日记时光轴与往年今日，按时间回望每一段记录；</li>
<li>待办汇总与日历备忘，让计划与提醒不再遗漏；</li>
<li>内置模板管理器与纸纹管理器，快速开始每一篇日记；</li>
<li>支持导出为 HTML / 纯文本 / 图片，方便分享与备份；</li>
<li>自定义编辑器工具栏与快捷键，打造顺手的写作环境；</li>
<li>支持自定义皮肤与夜间模式，打造专属的写作空间。</li>
</ul>
<p style="font-size:14px;">从今天开始，在左侧目录树中写下一篇新的日记吧。</p>)HTML");
}

QString sampleHtml(const QString& paragraph, const QString& second = QString()) {
    QString html = QStringLiteral("<p style=\"font-size:14px;\">%1</p>").arg(paragraph.toHtmlEscaped());
    if (!second.isEmpty()) {
        html += QStringLiteral("<p style=\"font-size:14px;\">%1</p>").arg(second.toHtmlEscaped());
    }
    return html;
}

QString entryId() {
    return QUuid::createUuid().toString(QUuid::WithoutBraces);
}

bool isCjk(QChar ch) {
    const ushort u = ch.unicode();
    return (u >= 0x3400 && u <= 0x4DBF) || (u >= 0x4E00 && u <= 0x9FFF)
        || (u >= 0xF900 && u <= 0xFAFF) || (u >= 0x20000 && u <= 0x2FA1F);
}

int countWords(const QString& text) {
    int count = 0;
    bool inWord = false;
    for (const QChar ch : text) {
        if (isCjk(ch)) {
            if (inWord) inWord = false;
            ++count;
        } else if (ch.isLetterOrNumber()) {
            if (!inWord) {
                inWord = true;
                ++count;
            }
        } else {
            inWord = false;
        }
    }
    return count;
}

QByteArray deriveKey(const QString& password, const QByteArray& salt) {
    QByteArray hash = QCryptographicHash::hash(salt + password.toUtf8(), QCryptographicHash::Sha256);
    for (int i = 0; i < kKeyIterations; ++i) {
        hash = QCryptographicHash::hash(hash + salt, QCryptographicHash::Sha256);
    }
    return hash;
}

QByteArray xorStream(const QByteArray& data, const QByteArray& key) {
    QByteArray out = data;
    for (int offset = 0, counter = 0; offset < data.size(); offset += 32, ++counter) {
        const QByteArray block = QCryptographicHash::hash(key + QByteArray::number(counter),
                                                          QCryptographicHash::Sha256);
        const int limit = qMin(32, data.size() - offset);
        for (int i = 0; i < limit; ++i) {
            out[offset + i] = static_cast<char>(data.at(offset + i) ^ block.at(i));
        }
    }
    return out;
}

QString escapeHtml(const QString& text) {
    return text.toHtmlEscaped();
}

QString formatInlineMarkdown(const QString& raw) {
    QString text = raw;
    QList<QString> tokens;
    auto stash = [&tokens](const QString& html) {
        tokens.append(html);
        return QStringLiteral("\x01%1\x02").arg(tokens.size() - 1);
    };

    // 行内代码
    static const QRegularExpression codeRe(QStringLiteral("`([^`]+)`"));
    {
        QRegularExpressionMatchIterator it = codeRe.globalMatch(text);
        QString result;
        int last = 0;
        while (it.hasNext()) {
            const QRegularExpressionMatch m = it.next();
            result += text.mid(last, m.capturedStart() - last);
            result += stash(QStringLiteral("<code>%1</code>").arg(escapeHtml(m.captured(1))));
            last = m.capturedEnd();
        }
        result += text.mid(last);
        text = result;
    }
    // 图片
    static const QRegularExpression imageRe(QStringLiteral("!\\[([^\\]]*)\\]\\(([^)\\s]+)\\)"));
    {
        QRegularExpressionMatchIterator it = imageRe.globalMatch(text);
        QString result;
        int last = 0;
        while (it.hasNext()) {
            const QRegularExpressionMatch m = it.next();
            result += text.mid(last, m.capturedStart() - last);
            result += stash(QStringLiteral("<img src=\"%1\" alt=\"%2\" />")
                                .arg(escapeHtml(m.captured(2)), escapeHtml(m.captured(1))));
            last = m.capturedEnd();
        }
        result += text.mid(last);
        text = result;
    }
    // 双链 [[标题]]
    static const QRegularExpression linkRe(QStringLiteral("\\[\\[([^\\]|]+)(?:\\|([^\\]]+))?\\]\\]"));
    {
        QRegularExpressionMatchIterator it = linkRe.globalMatch(text);
        QString result;
        int last = 0;
        while (it.hasNext()) {
            const QRegularExpressionMatch m = it.next();
            result += text.mid(last, m.capturedStart() - last);
            const QString target = m.captured(1).trimmed();
            const QString label = m.captured(2).isEmpty() ? target : m.captured(2);
            result += stash(QStringLiteral("<a href=\"diary://link/%1\">%2</a>")
                                .arg(QString::fromLatin1(QUrl::toPercentEncoding(target)),
                                     escapeHtml(label)));
            last = m.capturedEnd();
        }
        result += text.mid(last);
        text = result;
    }
    // 普通链接 [文字](地址)
    static const QRegularExpression mdLinkRe(QStringLiteral("\\[([^\\]]+)\\]\\(([^)\\s]+)\\)"));
    {
        QRegularExpressionMatchIterator it = mdLinkRe.globalMatch(text);
        QString result;
        int last = 0;
        while (it.hasNext()) {
            const QRegularExpressionMatch m = it.next();
            result += text.mid(last, m.capturedStart() - last);
            result += stash(QStringLiteral("<a href=\"%1\">%2</a>")
                                .arg(escapeHtml(m.captured(2)), escapeHtml(m.captured(1))));
            last = m.capturedEnd();
        }
        result += text.mid(last);
        text = result;
    }

    text = escapeHtml(text);
    static const QRegularExpression boldRe(QStringLiteral("\\*\\*([^*]+)\\*\\*|__([^_]+)__"));
    text.replace(boldRe, QStringLiteral("<b>\\1\\2</b>"));
    static const QRegularExpression strikeRe(QStringLiteral("~~([^~]+)~~"));
    text.replace(strikeRe, QStringLiteral("<s>\\1</s>"));
    static const QRegularExpression italicRe(QStringLiteral("\\*([^*\\s][^*]*)\\*|_([^_\\s][^_]*)_"));
    text.replace(italicRe, QStringLiteral("<i>\\1\\2</i>"));

    for (int i = 0; i < tokens.size(); ++i) {
        text.replace(QStringLiteral("\x01%1\x02").arg(i), tokens.at(i));
    }
    return text;
}

bool isTableDivider(const QString& line) {
    static const QRegularExpression re(QStringLiteral("^\\s*\\|?\\s*:?-{2,}:?\\s*(\\|\\s*:?-{2,}:?\\s*)*\\|?\\s*$"));
    return re.match(line).hasMatch();
}

QString stripBom(const QByteArray& data) {
    QByteArray bytes = data;
    if (bytes.startsWith("\xEF\xBB\xBF")) bytes.remove(0, 3);
    return QString::fromUtf8(bytes);
}

QString sqliteConnectionName() {
    return QStringLiteral("eldiary-sqlite-") + QUuid::createUuid().toString(QUuid::WithoutBraces);
}

QByteArray encodeSqliteText(const QString& text, const QByteArray& key) {
    if (key.isEmpty()) return text.toUtf8();
    return QByteArrayLiteral("E1:") + xorStream(text.toUtf8(), key).toBase64();
}

QString decodeSqliteText(const QByteArray& raw, const QByteArray& key) {
    if (key.isEmpty()) return QString::fromUtf8(raw);
    if (raw.startsWith("E1:")) return QString::fromUtf8(xorStream(QByteArray::fromBase64(raw.mid(3)), key));
    return QString::fromUtf8(raw);
}

QString tagsToJsonText(const QStringList& tags) {
    QJsonArray array;
    for (const QString& tag : tags) array.append(tag);
    return QString::fromUtf8(QJsonDocument(array).toJson(QJsonDocument::Compact));
}

QStringList tagsFromJsonText(const QString& text) {
    QStringList result;
    const QJsonDocument document = QJsonDocument::fromJson(text.toUtf8());
    if (document.isArray()) {
        for (const QJsonValue& value : document.array()) {
            const QString tag = value.toString().trimmed();
            if (!tag.isEmpty() && !result.contains(tag)) result.append(tag);
        }
    } else if (!text.trimmed().isEmpty()) {
        result.append(text.trimmed());
    }
    return result;
}

QDateTime parseStoredDateTime(const QString& text) {
    QDateTime value = QDateTime::fromString(text, Qt::ISODateWithMs);
    if (!value.isValid()) value = QDateTime::fromString(text, Qt::ISODate);
    return value;
}

QString localImagePathForName(const QString& name, const QString& baseDirectory) {
    if (name.trimmed().isEmpty()) return QString();
    if (name.startsWith(QStringLiteral("data:"), Qt::CaseInsensitive)) return QString();
    const QUrl url(name);
    if (url.isLocalFile()) return QDir::cleanPath(url.toLocalFile());
    if (name.startsWith(QStringLiteral("http:"), Qt::CaseInsensitive)
        || name.startsWith(QStringLiteral("https:"), Qt::CaseInsensitive)) {
        return QString();
    }
    const QString normalized = QDir::fromNativeSeparators(name);
    if (QDir::isAbsolutePath(normalized)) return QDir::cleanPath(normalized);
    if (baseDirectory.isEmpty()) return QString();
    return QDir(baseDirectory).filePath(normalized);
}

QString imageMimeType(const QString& path) {
    const QString suffix = QFileInfo(path).suffix().toLower();
    if (suffix == QLatin1String("jpg") || suffix == QLatin1String("jpeg")) return QStringLiteral("image/jpeg");
    if (suffix == QLatin1String("gif")) return QStringLiteral("image/gif");
    if (suffix == QLatin1String("bmp")) return QStringLiteral("image/bmp");
    if (suffix == QLatin1String("webp")) return QStringLiteral("image/webp");
    return QStringLiteral("image/png");
}

void loadDocumentImageResources(QTextDocument& document, const QString& baseDirectory) {
    for (QTextBlock block = document.begin(); block.isValid(); block = block.next()) {
        for (QTextBlock::iterator it = block.begin(); !it.atEnd(); ++it) {
            const QTextFragment fragment = it.fragment();
            if (!fragment.isValid()) continue;
            const QTextCharFormat format = fragment.charFormat();
            if (!format.isImageFormat()) continue;
            const QString name = format.toImageFormat().name();
            const QString path = localImagePathForName(name, baseDirectory);
            if (path.isEmpty() || !QFileInfo::exists(path)) continue;
            const QImage image(path);
            if (!image.isNull()) {
                document.addResource(QTextDocument::ImageResource, QUrl(name), image);
            }
        }
    }
}

bool saveSqliteFile(const QString& path, const DiaryNotebook& notebook, const QString& password,
                    QString* error) {
    const QString connectionName = sqliteConnectionName();
    bool ok = true;
    QString message;
    {
        QSqlDatabase db = QSqlDatabase::addDatabase(QStringLiteral("QSQLITE"), connectionName);
        db.setDatabaseName(path);
        if (!db.open()) {
            ok = false;
            message = QStringLiteral("无法打开 SQLite 数据库：%1").arg(db.lastError().text());
        } else {
            QSqlQuery query(db);
            query.exec(QStringLiteral("PRAGMA journal_mode=MEMORY"));
            query.exec(QStringLiteral("PRAGMA synchronous=FULL"));
            if (!db.transaction()) {
                ok = false;
                message = QStringLiteral("无法开始数据库事务：%1").arg(db.lastError().text());
            } else {
                const QStringList schemaStatements = {
                    QStringLiteral("DROP TABLE IF EXISTS attachments"),
                    QStringLiteral("DROP TABLE IF EXISTS entries"),
                    QStringLiteral("DROP TABLE IF EXISTS memos"),
                    QStringLiteral("DROP TABLE IF EXISTS tags"),
                    QStringLiteral("DROP TABLE IF EXISTS meta"),
                    QStringLiteral("CREATE TABLE meta (key TEXT PRIMARY KEY, value TEXT NOT NULL)"),
                    QStringLiteral("CREATE TABLE entries (id TEXT PRIMARY KEY, ord INTEGER, title TEXT, created TEXT, updated TEXT, html TEXT, markdown INTEGER, tags TEXT, deleted INTEGER, starred INTEGER, document INTEGER, paper TEXT)"),
                    QStringLiteral("CREATE TABLE attachments (id TEXT PRIMARY KEY, entry_id TEXT NOT NULL, ord INTEGER, kind TEXT, name TEXT, target TEXT, created TEXT, size INTEGER)"),
                    QStringLiteral("CREATE TABLE memos (id TEXT PRIMARY KEY, ord INTEGER, title TEXT, content TEXT, when_text TEXT, repeat INTEGER, remind_minutes INTEGER, enabled INTEGER, done INTEGER)"),
                    QStringLiteral("CREATE TABLE tags (name TEXT PRIMARY KEY, ord INTEGER)"),
                    QStringLiteral("CREATE INDEX idx_attachments_entry ON attachments(entry_id)"),
                };
                for (const QString& statement : schemaStatements) {
                    if (!query.exec(statement)) {
                        ok = false;
                        message = QStringLiteral("创建数据库表失败：%1").arg(query.lastError().text());
                        break;
                    }
                }
                QByteArray salt;
                QByteArray key;
                QString verifier;
                if (ok && !password.isEmpty()) {
                    salt = QUuid::createUuid().toRfc4122();
                    key = deriveKey(password, salt);
                    verifier = QString::fromLatin1(
                        QCryptographicHash::hash(key + QByteArrayLiteral("eldiary-sqlite-verifier"),
                                                 QCryptographicHash::Sha256).toBase64());
                }
                auto insertMeta = [&](const QString& name, const QString& value) {
                    if (!ok) return;
                    query.prepare(QStringLiteral("INSERT INTO meta(key,value) VALUES(?,?)"));
                    query.addBindValue(name);
                    query.addBindValue(value.isNull() ? QStringLiteral("") : value);
                    if (!query.exec()) {
                        ok = false;
                        message = QStringLiteral("写入元数据失败：%1").arg(query.lastError().text());
                    }
                };
                if (ok) {
                    insertMeta(QStringLiteral("schema"), QStringLiteral("1"));
                    insertMeta(QStringLiteral("app"), QStringLiteral("ElDiary"));
                    insertMeta(QStringLiteral("name"),
                               QString::fromUtf8(encodeSqliteText(notebook.name.isEmpty() ? QStringLiteral("我的日记本") : notebook.name, key)));
                    insertMeta(QStringLiteral("encrypted"), password.isEmpty() ? QStringLiteral("0") : QStringLiteral("1"));
                    insertMeta(QStringLiteral("salt"), QString::fromLatin1(salt.toBase64()));
                    insertMeta(QStringLiteral("verifier"), verifier);
                }
                if (ok) {
                    QSqlQuery tagInsert(db);
                    tagInsert.prepare(QStringLiteral("INSERT INTO tags(name,ord) VALUES(?,?)"));
                    for (int i = 0; i < notebook.tagDefinitions.size(); ++i) {
                        tagInsert.addBindValue(QString::fromUtf8(encodeSqliteText(notebook.tagDefinitions.at(i), key)));
                        tagInsert.addBindValue(i);
                        if (!tagInsert.exec()) {
                            ok = false;
                            message = QStringLiteral("写入标签失败：%1").arg(tagInsert.lastError().text());
                            break;
                        }
                    }
                }
                if (ok) {
                    QSqlQuery entryInsert(db);
                    QSqlQuery attachmentInsert(db);
                    entryInsert.prepare(QStringLiteral(
                        "INSERT INTO entries(id,ord,title,created,updated,html,markdown,tags,deleted,starred,document,paper) "
                        "VALUES(?,?,?,?,?,?,?,?,?,?,?,?)"));
                    attachmentInsert.prepare(QStringLiteral(
                        "INSERT INTO attachments(id,entry_id,ord,kind,name,target,created,size) VALUES(?,?,?,?,?,?,?,?)"));
                    for (int i = 0; i < notebook.entries.size() && ok; ++i) {
                        const DiaryEntry& entry = notebook.entries.at(i);
                        entryInsert.addBindValue(entry.id);
                        entryInsert.addBindValue(i);
                        entryInsert.addBindValue(QString::fromUtf8(encodeSqliteText(entry.title, key)));
                        entryInsert.addBindValue(entry.created.toString(Qt::ISODateWithMs));
                        entryInsert.addBindValue(entry.updated.toString(Qt::ISODateWithMs));
                        entryInsert.addBindValue(QString::fromUtf8(encodeSqliteText(entry.html, key)));
                        entryInsert.addBindValue(entry.markdown ? 1 : 0);
                        entryInsert.addBindValue(QString::fromUtf8(encodeSqliteText(tagsToJsonText(entry.tags), key)));
                        entryInsert.addBindValue(entry.deleted ? 1 : 0);
                        entryInsert.addBindValue(entry.starred ? 1 : 0);
                        entryInsert.addBindValue(entry.document ? 1 : 0);
                        entryInsert.addBindValue(QString::fromUtf8(encodeSqliteText(entry.paper, key)));
                        if (!entryInsert.exec()) {
                            ok = false;
                            message = QStringLiteral("写入日记条目失败：%1").arg(entryInsert.lastError().text());
                            break;
                        }
                        for (int j = 0; j < entry.attachments.size(); ++j) {
                            const DiaryAttachment& attachment = entry.attachments.at(j);
                            attachmentInsert.addBindValue(attachment.id);
                            attachmentInsert.addBindValue(entry.id);
                            attachmentInsert.addBindValue(j);
                            attachmentInsert.addBindValue(attachment.kind);
                            attachmentInsert.addBindValue(QString::fromUtf8(encodeSqliteText(attachment.name, key)));
                            attachmentInsert.addBindValue(QString::fromUtf8(encodeSqliteText(attachment.target, key)));
                            attachmentInsert.addBindValue(attachment.created.toString(Qt::ISODateWithMs));
                            attachmentInsert.addBindValue(attachment.size);
                            if (!attachmentInsert.exec()) {
                                ok = false;
                                message = QStringLiteral("写入附件失败：%1").arg(attachmentInsert.lastError().text());
                                break;
                            }
                        }
                    }
                }
                if (ok) {
                    QSqlQuery memoInsert(db);
                    memoInsert.prepare(QStringLiteral(
                        "INSERT INTO memos(id,ord,title,content,when_text,repeat,remind_minutes,enabled,done) "
                        "VALUES(?,?,?,?,?,?,?,?,?)"));
                    for (int i = 0; i < notebook.memos.size() && ok; ++i) {
                        const DiaryMemo& memo = notebook.memos.at(i);
                        memoInsert.addBindValue(memo.id);
                        memoInsert.addBindValue(i);
                        memoInsert.addBindValue(QString::fromUtf8(encodeSqliteText(memo.title, key)));
                        memoInsert.addBindValue(QString::fromUtf8(encodeSqliteText(memo.content, key)));
                        memoInsert.addBindValue(memo.when.toString(Qt::ISODateWithMs));
                        memoInsert.addBindValue(memo.repeat);
                        memoInsert.addBindValue(memo.remindMinutes);
                        memoInsert.addBindValue(memo.enabled ? 1 : 0);
                        memoInsert.addBindValue(memo.done ? 1 : 0);
                        if (!memoInsert.exec()) {
                            ok = false;
                            message = QStringLiteral("写入备忘失败：%1").arg(memoInsert.lastError().text());
                        }
                    }
                }
                if (ok) {
                    if (!db.commit()) {
                        ok = false;
                        message = QStringLiteral("提交数据库事务失败：%1").arg(db.lastError().text());
                    }
                } else {
                    db.rollback();
                }
            }
            db.close();
        }
    }
    QSqlDatabase::removeDatabase(connectionName);
    if (!ok && error) *error = message;
    return ok;
}

bool loadSqliteFile(const QString& path, DiaryNotebook* out, QString* error, const QString& password) {
    const QString connectionName = sqliteConnectionName();
    bool ok = true;
    QString message;
    DiaryNotebook notebook;
    {
        QSqlDatabase db = QSqlDatabase::addDatabase(QStringLiteral("QSQLITE"), connectionName);
        db.setDatabaseName(path);
        if (!db.open()) {
            ok = false;
            message = QStringLiteral("无法打开 SQLite 数据库：%1").arg(db.lastError().text());
        } else {
            QHash<QString, QString> meta;
            QSqlQuery query(db);
            if (query.exec(QStringLiteral("SELECT key,value FROM meta"))) {
                while (query.next()) meta.insert(query.value(0).toString(), query.value(1).toString());
            } else {
                ok = false;
                message = QStringLiteral("日记本数据库格式错误：%1").arg(query.lastError().text());
            }
            QByteArray key;
            if (ok && meta.value(QStringLiteral("encrypted")) == QLatin1String("1")) {
                if (password.isEmpty()) {
                    ok = false;
                    message = QStringLiteral("日记本已加密，需要密码");
                } else {
                    const QByteArray salt = QByteArray::fromBase64(meta.value(QStringLiteral("salt")).toLatin1());
                    key = deriveKey(password, salt);
                    const QString verifier = QString::fromLatin1(
                        QCryptographicHash::hash(key + QByteArrayLiteral("eldiary-sqlite-verifier"),
                                                 QCryptographicHash::Sha256).toBase64());
                    if (verifier != meta.value(QStringLiteral("verifier"))) {
                        ok = false;
                        key.clear();
                        message = QStringLiteral("密码错误或日记本已损坏");
                    }
                }
            }
            if (ok) {
                notebook.name = decodeSqliteText(meta.value(QStringLiteral("name")).toUtf8(), key);
                if (notebook.name.trimmed().isEmpty()) notebook.name = QStringLiteral("我的日记本");
                notebook.tagDefinitions.clear();
                if (query.exec(QStringLiteral("SELECT name FROM tags ORDER BY ord"))) {
                    while (query.next()) {
                        const QString tag = decodeSqliteText(query.value(0).toByteArray(), key).trimmed();
                        if (!tag.isEmpty() && !notebook.tagDefinitions.contains(tag)) notebook.tagDefinitions.append(tag);
                    }
                }
                QHash<QString, int> indexById;
                bool hasPaperColumn = false;
                if (query.exec(QStringLiteral("PRAGMA table_info(entries)"))) {
                    while (query.next()) {
                        if (query.value(1).toString() == QLatin1String("paper")) hasPaperColumn = true;
                    }
                }
                const QString entriesSql = hasPaperColumn
                    ? QStringLiteral("SELECT id,title,created,updated,html,markdown,tags,deleted,starred,document,paper FROM entries ORDER BY ord")
                    : QStringLiteral("SELECT id,title,created,updated,html,markdown,tags,deleted,starred,document,'' FROM entries ORDER BY ord");
                if (query.exec(entriesSql)) {
                    while (query.next()) {
                        DiaryEntry entry;
                        entry.id = query.value(0).toString();
                        if (entry.id.isEmpty()) entry.id = entryId();
                        entry.title = decodeSqliteText(query.value(1).toByteArray(), key);
                        entry.created = parseStoredDateTime(query.value(2).toString());
                        entry.updated = parseStoredDateTime(query.value(3).toString());
                        if (!entry.created.isValid()) entry.created = QDateTime::currentDateTime();
                        if (!entry.updated.isValid()) entry.updated = entry.created;
                        entry.html = decodeSqliteText(query.value(4).toByteArray(), key);
                        entry.markdown = query.value(5).toInt() != 0;
                        entry.tags = tagsFromJsonText(decodeSqliteText(query.value(6).toByteArray(), key));
                        for (const QString& tag : entry.tags) {
                            if (!notebook.tagDefinitions.contains(tag)) notebook.tagDefinitions.append(tag);
                        }
                        entry.deleted = query.value(7).toInt() != 0;
                        entry.starred = query.value(8).toInt() != 0;
                        entry.document = query.value(9).toInt() != 0;
                        entry.paper = decodeSqliteText(query.value(10).toByteArray(), key);
                        indexById.insert(entry.id, notebook.entries.size());
                        notebook.entries.append(entry);
                    }
                }
                if (query.exec(QStringLiteral(
                        "SELECT entry_id,id,kind,name,target,created,size FROM attachments ORDER BY entry_id, ord"))) {
                    while (query.next()) {
                        const auto found = indexById.constFind(query.value(0).toString());
                        if (found == indexById.constEnd()) continue;
                        DiaryAttachment attachment;
                        attachment.id = query.value(1).toString();
                        if (attachment.id.isEmpty()) attachment.id = entryId();
                        attachment.kind = query.value(2).toString();
                        attachment.name = decodeSqliteText(query.value(3).toByteArray(), key);
                        attachment.target = decodeSqliteText(query.value(4).toByteArray(), key);
                        attachment.created = parseStoredDateTime(query.value(5).toString());
                        attachment.size = query.value(6).toLongLong();
                        notebook.entries[found.value()].attachments.append(attachment);
                    }
                }
                if (query.exec(QStringLiteral(
                        "SELECT id,title,content,when_text,repeat,remind_minutes,enabled,done FROM memos ORDER BY ord"))) {
                    while (query.next()) {
                        DiaryMemo memo;
                        memo.id = query.value(0).toString();
                        if (memo.id.isEmpty()) memo.id = entryId();
                        memo.title = decodeSqliteText(query.value(1).toByteArray(), key);
                        memo.content = decodeSqliteText(query.value(2).toByteArray(), key);
                        memo.when = parseStoredDateTime(query.value(3).toString());
                        memo.repeat = query.value(4).toInt();
                        memo.remindMinutes = query.value(5).toInt();
                        memo.enabled = query.value(6).toInt() != 0;
                        memo.done = query.value(7).toInt() != 0;
                        if (memo.when.isValid()) notebook.memos.append(memo);
                    }
                }
            }
            db.close();
        }
    }
    QSqlDatabase::removeDatabase(connectionName);
    if (!ok) {
        if (error) *error = message;
        return false;
    }
    if (out == nullptr) return false;
    *out = notebook;
    return true;
}

bool isSqliteDatabase(const QString& path) {
    QFile file(path);
    if (!file.open(QIODevice::ReadOnly)) return false;
    const QByteArray head = file.read(16);
    file.close();
    return head.startsWith("SQLite format 3");
}

} // namespace

bool DiaryMemo::occursOn(const QDate& date) const {
    if (!enabled || !when.isValid() || !date.isValid()) return false;
    const QDate start = when.date();
    if (date < start) return false;
    switch (repeat) {
    case 1:
        return true;
    case 2:
        return date.dayOfWeek() == start.dayOfWeek();
    case 3: {
        const int day = qMin(start.day(), date.daysInMonth());
        return date.day() == day;
    }
    case 4: {
        const int day = qMin(start.day(), date.daysInMonth());
        return date.month() == start.month() && date.day() == day;
    }
    default:
        return date == start;
    }
}

QString DiaryNotebook::normalizeTag(const QString& tag) {
    return tag.trimmed();
}

void DiaryNotebook::ensureTagDefinition(const QString& tag) {
    const QString normalized = normalizeTag(tag);
    if (!normalized.isEmpty() && !tagDefinitions.contains(normalized)) {
        tagDefinitions.append(normalized);
    }
}

DiaryNotebook DiaryNotebook::createSample() {
    DiaryNotebook notebook;
    notebook.name = QStringLiteral("我的日记本");

    auto add = [&](const QDateTime& when, const QString& title, const QString& html,
                   const QStringList& tags = {}, bool starred = false) {
        DiaryEntry entry;
        entry.id = entryId();
        entry.title = title;
        entry.created = when;
        entry.updated = when;
        entry.html = html;
        entry.tags = tags;
        entry.starred = starred;
        notebook.entries.append(entry);
        for (const QString& tag : tags) notebook.ensureTagDefinition(tag);
    };

    add(QDateTime(QDate(2023, 1, 1), QTime(0, 0)), QStringLiteral("欢迎使用 eDiary！"),
        welcomeHtml(), {}, true);

    // 2023 年：7 月 4 篇、8 月 4 篇、9 月 5 篇、10 月 5 篇，加上 1 月欢迎页共 19 篇。
    add(QDateTime(QDate(2023, 7, 2), QTime(20, 15)), QStringLiteral("七月的开始"),
        sampleHtml(QStringLiteral("盛夏的风从窗边吹进来，把桌面上的纸页吹得沙沙作响。今天把上半年的照片整理了一遍。")));
    add(QDateTime(QDate(2023, 7, 9), QTime(21, 40)), QStringLiteral("雨后散步"),
        sampleHtml(QStringLiteral("傍晚下了一场急雨，空气里都是泥土和树叶的味道，沿着河边走了很久。")));
    add(QDateTime(QDate(2023, 7, 16), QTime(10, 30)), QStringLiteral("周末的小确幸"),
        sampleHtml(QStringLiteral("早上去菜市场买了新鲜的桃子，午后在阳台读完了半本书。"),
                   QStringLiteral("平凡的日子里，也有值得认真记下来的小事。")),
        {QStringLiteral("生活杂记")});
    add(QDateTime(QDate(2023, 7, 23), QTime(22, 5)), QStringLiteral("夏夜"),
        sampleHtml(QStringLiteral("楼下有人在弹吉他，远处的蝉鸣渐渐低了下去。")));

    add(QDateTime(QDate(2023, 8, 3), QTime(9, 20)), QStringLiteral("八月的第一天"),
        sampleHtml(QStringLiteral("新的月份，给这个月列了三件想完成的事：早睡、读书、把项目文档补齐。")));
    add(QDateTime(QDate(2023, 8, 12), QTime(16, 45)), QStringLiteral("项目复盘"),
        sampleHtml(QStringLiteral("把最近一个阶段的开发记录重新梳理了一遍，发现很多问题其实在需求阶段就有迹可循。")));
    add(QDateTime(QDate(2023, 8, 18), QTime(19, 30)), QStringLiteral("晚霞"),
        sampleHtml(QStringLiteral("今天的云层很低，天边烧成一片橘红色，路过天桥时忍不住停下来看了很久。")));
    add(QDateTime(QDate(2023, 8, 26), QTime(23, 10)), QStringLiteral("夜读"),
        sampleHtml(QStringLiteral("读完了《人类简史》的最后一章，合上书时已经过了零点。")));

    add(QDateTime(QDate(2023, 9, 1), QTime(8, 10)), QStringLiteral("开学季"),
        sampleHtml(QStringLiteral("九月的早晨已经有了凉意，路上的学生背着书包匆匆走过。")));
    add(QDateTime(QDate(2023, 9, 8), QTime(14, 0)), QStringLiteral("技术笔记：Qt 自绘"),
        sampleHtml(QStringLiteral("整理了一下自绘控件的几个要点：尺寸只引用令牌、颜色只引用语义色、绘制前开启抗锯齿。")));
    add(QDateTime(QDate(2023, 9, 15), QTime(20, 25)), QStringLiteral("中秋前夜"),
        sampleHtml(QStringLiteral("提前买了月饼，给家里打了个电话，母亲说院子里的桂花已经开了。")));
    add(QDateTime(QDate(2023, 9, 22), QTime(18, 50)), QStringLiteral("下班路上"),
        sampleHtml(QStringLiteral("地铁晚高峰依旧拥挤，但今天恰好有座位，把没听完的播客听完了。")));
    add(QDateTime(QDate(2023, 9, 28), QTime(22, 0)), QStringLiteral("月末总结"),
        sampleHtml(QStringLiteral("这个月读了三本书，写完了十二篇笔记，算是没有辜负时间。")));

    add(QDateTime(QDate(2023, 10, 2), QTime(11, 20)), QStringLiteral("假期第一天"),
        sampleHtml(QStringLiteral("睡到自然醒，煮了一壶茶，把房间彻底收拾了一遍。")));
    add(QDateTime(QDate(2023, 10, 9), QTime(9, 5)), QStringLiteral("节后上班"),
        sampleHtml(QStringLiteral("假期结束，重新回到工作节奏，先把本周要做的事情列了出来。")));
    add(QDateTime(QDate(2023, 10, 16), QTime(21, 35)), QStringLiteral("学习记录"),
        sampleHtml(QStringLiteral("晚上系统学习了 Qt 的布局与事件机制，对控件生命周期的理解又清晰了一些。")));
    add(QDateTime(QDate(2023, 10, 23), QTime(19, 45)), QStringLiteral("重阳"),
        sampleHtml(QStringLiteral("天气转凉，给家里寄了一箱水果，电话里父亲叮嘱我注意保暖。")));
    add(QDateTime(QDate(2023, 10, 30), QTime(23, 30)), QStringLiteral("十月的最后一篇"),
        sampleHtml(QStringLiteral("翻看这个月的日记，发现记录本身就是一种整理，让忙乱的日子有了清晰的轮廓。")));

    // 2024 年 4 篇。
    add(QDateTime(QDate(2024, 3, 5), QTime(10, 0)), QStringLiteral("春天的计划"),
        sampleHtml(QStringLiteral("惊蛰过后，楼下的玉兰开了。今年想把运动变成习惯，每周至少三次。")));
    add(QDateTime(QDate(2024, 3, 20), QTime(20, 10)), QStringLiteral("春分"),
        sampleHtml(QStringLiteral("昼夜平分，傍晚的天空很通透，沿着湖边跑了五公里。")));
    add(QDateTime(QDate(2024, 12, 8), QTime(15, 30)), QStringLiteral("冬日午后"),
        sampleHtml(QStringLiteral("阳光照进书房，泡了一杯热茶，整理这一年的读书笔记。")));
    add(QDateTime(QDate(2024, 12, 24), QTime(21, 0)), QStringLiteral("平安夜"),
        sampleHtml(QStringLiteral("没有出门，给自己做了一顿简单的晚饭，写完了年度总结的初稿。")));

    // 2025 年 7 篇。
    add(QDateTime(QDate(2025, 1, 6), QTime(9, 0)), QStringLiteral("新年开工"),
        sampleHtml(QStringLiteral("新年的第一个工作日，把年度目标拆成了季度计划。")));
    add(QDateTime(QDate(2025, 1, 18), QTime(22, 15)), QStringLiteral("冬夜读书"),
        sampleHtml(QStringLiteral("外面很冷，屋里很暖，读完了一本一直想读的小说。")));
    add(QDateTime(QDate(2025, 5, 4), QTime(16, 0)), QStringLiteral("立夏"),
        sampleHtml(QStringLiteral("天气忽然热了起来，傍晚去公园走了走，树荫下已经有人在下棋。")));
    add(QDateTime(QDate(2025, 5, 19), QTime(20, 40)), QStringLiteral("项目上线"),
        sampleHtml(QStringLiteral("经过几轮测试，项目终于顺利上线。记录下这次踩过的坑，留待以后复盘。")));
    add(QDateTime(QDate(2025, 9, 10), QTime(8, 30)), QStringLiteral("教师节"),
        sampleHtml(QStringLiteral("给大学时的导师发了一条问候消息，想起很多在图书馆的日子。")));
    add(QDateTime(QDate(2025, 9, 25), QTime(21, 20)), QStringLiteral("秋分之后"),
        sampleHtml(QStringLiteral("早晚温差变大，把夏天的衣服收了起来，换上了薄外套。")));
    add(QDateTime(QDate(2025, 12, 15), QTime(19, 10)), QStringLiteral("年末整理"),
        sampleHtml(QStringLiteral("开始整理这一年的照片和文档，删掉了很多不再需要的东西。")));

    // 2026 年 2 篇。
    add(QDateTime(QDate(2026, 3, 12), QTime(10, 30)), QStringLiteral("植树节"),
        sampleHtml(QStringLiteral("小区里组织种树，带着工具去种了一棵小树苗，希望它慢慢长大。")));
    add(QDateTime(QDate(2026, 12, 20), QTime(18, 0)), QStringLiteral("冬至"),
        sampleHtml(QStringLiteral("冬至吃饺子，窗外的天色很早就暗了下来，一年又快过去了。")));

    notebook.memos.append({entryId(), QStringLiteral("整理年度相册"),
                           QStringLiteral("把这几年旅行和生活的照片归档到移动硬盘。"),
                           QDateTime(QDate(2023, 1, 1), QTime(9, 0)), 4, 0, true, false});

    return notebook;
}

bool DiaryNotebook::isEncryptedFile(const QString& path) {
    QFile file(path);
    if (!file.open(QIODevice::ReadOnly)) return false;
    const QByteArray head = file.read(64);
    file.close();
    if (head.startsWith("SQLite format 3")) {
        const QString connectionName = sqliteConnectionName();
        bool encrypted = false;
        {
            QSqlDatabase db = QSqlDatabase::addDatabase(QStringLiteral("QSQLITE"), connectionName);
            db.setDatabaseName(path);
            if (db.open()) {
                QSqlQuery query(db);
                if (query.exec(QStringLiteral("SELECT value FROM meta WHERE key='encrypted'")) && query.next()) {
                    encrypted = query.value(0).toString() == QLatin1String("1");
                }
                db.close();
            }
        }
        QSqlDatabase::removeDatabase(connectionName);
        return encrypted;
    }
    return head.startsWith(kEncryptedHeader.toUtf8());
}

bool DiaryNotebook::loadFromFile(const QString& path, DiaryNotebook* out, QString* error,
                                 const QString& password) {
    if (isSqliteDatabase(path)) return loadSqliteFile(path, out, error, password);
    QFile file(path);
    if (!file.open(QIODevice::ReadOnly)) {
        if (error) *error = QStringLiteral("无法读取日记本文件：%1").arg(file.errorString());
        return false;
    }
    const QByteArray data = file.readAll();
    file.close();
    return deserialize(QString::fromUtf8(data), out, error, password);
}

bool DiaryNotebook::saveToFile(const QString& path, QString* error, const QString& password) const {
    QFileInfo info(path);
    if (!info.absolutePath().isEmpty() && !QDir().mkpath(info.absolutePath())) {
        if (error) *error = QStringLiteral("无法创建目录：%1").arg(info.absolutePath());
        return false;
    }
    // 先写入同目录临时数据库，再用 QSaveFile 原子替换目标文件，避免写入中途损坏日记本。
    const QString tempPath = path + QStringLiteral(".saving-")
        + QUuid::createUuid().toString(QUuid::WithoutBraces) + QStringLiteral(".tmp");
    QString sqlError;
    if (!saveSqliteFile(tempPath, *this, password, &sqlError)) {
        QFile::remove(tempPath);
        if (error) *error = sqlError;
        return false;
    }
    QFile source(tempPath);
    if (!source.open(QIODevice::ReadOnly)) {
        const QString reason = source.errorString();
        source.close();
        QFile::remove(tempPath);
        if (error) *error = QStringLiteral("无法读取临时数据库：%1").arg(reason);
        return false;
    }
    const QByteArray bytes = source.readAll();
    source.close();
    QFile::remove(tempPath);
    QSaveFile target(path);
    if (!target.open(QIODevice::WriteOnly)) {
        if (error) *error = QStringLiteral("无法写入文件：%1").arg(target.errorString());
        return false;
    }
    if (target.write(bytes) != bytes.size()) {
        if (error) *error = QStringLiteral("写入文件失败：%1").arg(target.errorString());
        target.cancelWriting();
        return false;
    }
    if (!target.commit()) {
        if (error) *error = QStringLiteral("提交文件失败：%1").arg(target.errorString());
        return false;
    }
    return true;
}

QString DiaryNotebook::serialize(const DiaryNotebook& notebook, const QString& password) {
    QJsonObject root;
    root.insert(QStringLiteral("version"), 2);
    root.insert(QStringLiteral("name"), notebook.name);
    QJsonArray tags;
    for (const QString& tag : notebook.tagDefinitions) tags.append(tag);
    root.insert(QStringLiteral("tags"), tags);
    QJsonArray entriesArray;
    for (const DiaryEntry& entry : notebook.entries) {
        QJsonObject item;
        item.insert(QStringLiteral("id"), entry.id);
        item.insert(QStringLiteral("title"), entry.title);
        item.insert(QStringLiteral("created"), entry.created.toString(Qt::ISODateWithMs));
        item.insert(QStringLiteral("updated"), entry.updated.toString(Qt::ISODateWithMs));
        item.insert(QStringLiteral("html"), entry.html);
        item.insert(QStringLiteral("markdown"), entry.markdown);
        QJsonArray entryTags;
        for (const QString& tag : entry.tags) entryTags.append(tag);
        item.insert(QStringLiteral("tags"), entryTags);
        item.insert(QStringLiteral("deleted"), entry.deleted);
        item.insert(QStringLiteral("starred"), entry.starred);
        item.insert(QStringLiteral("document"), entry.document);
        item.insert(QStringLiteral("paper"), entry.paper);
        QJsonArray attachments;
        for (const DiaryAttachment& attachment : entry.attachments) {
            QJsonObject a;
            a.insert(QStringLiteral("id"), attachment.id);
            a.insert(QStringLiteral("kind"), attachment.kind);
            a.insert(QStringLiteral("name"), attachment.name);
            a.insert(QStringLiteral("target"), attachment.target);
            a.insert(QStringLiteral("created"), attachment.created.toString(Qt::ISODateWithMs));
            a.insert(QStringLiteral("size"), static_cast<double>(attachment.size));
            attachments.append(a);
        }
        item.insert(QStringLiteral("attachments"), attachments);
        entriesArray.append(item);
    }
    root.insert(QStringLiteral("entries"), entriesArray);
    QJsonArray memosArray;
    for (const DiaryMemo& memo : notebook.memos) {
        QJsonObject m;
        m.insert(QStringLiteral("id"), memo.id);
        m.insert(QStringLiteral("title"), memo.title);
        m.insert(QStringLiteral("content"), memo.content);
        m.insert(QStringLiteral("when"), memo.when.toString(Qt::ISODateWithMs));
        m.insert(QStringLiteral("repeat"), memo.repeat);
        m.insert(QStringLiteral("remindMinutes"), memo.remindMinutes);
        m.insert(QStringLiteral("enabled"), memo.enabled);
        m.insert(QStringLiteral("done"), memo.done);
        memosArray.append(m);
    }
    root.insert(QStringLiteral("memos"), memosArray);

    const QByteArray json = QJsonDocument(root).toJson(QJsonDocument::Indented);
    if (password.isEmpty()) {
        return kFileHeader + QStringLiteral("\n") + QString::fromUtf8(json);
    }
    const QByteArray salt = QUuid::createUuid().toRfc4122();
    const QByteArray key = deriveKey(password, salt);
    const QByteArray cipher = xorStream(json, key);
    const QByteArray mac = QCryptographicHash::hash(key + cipher, QCryptographicHash::Sha256).left(16);
    const QByteArray blob = salt + mac + cipher;
    return kEncryptedHeader + QStringLiteral("\n") + QString::fromLatin1(blob.toBase64()) + QStringLiteral("\n");
}

bool DiaryNotebook::deserialize(const QString& text, DiaryNotebook* out, QString* error,
                                const QString& password) {
    if (out == nullptr) return false;
    QString payload = text;
    if (payload.startsWith(kEncryptedHeader)) {
        if (password.isEmpty()) {
            if (error) *error = QStringLiteral("日记本已加密，需要密码");
            return false;
        }
        const int firstNewline = payload.indexOf(QLatin1Char('\n'));
        const QString b64 = firstNewline >= 0 ? payload.mid(firstNewline + 1).trimmed() : QString();
        const QByteArray blob = QByteArray::fromBase64(b64.toLatin1());
        if (blob.size() < 33) {
            if (error) *error = QStringLiteral("加密日记本文件已损坏");
            return false;
        }
        const QByteArray salt = blob.left(16);
        const QByteArray mac = blob.mid(16, 16);
        const QByteArray cipher = blob.mid(32);
        const QByteArray key = deriveKey(password, salt);
        const QByteArray expected = QCryptographicHash::hash(key + cipher, QCryptographicHash::Sha256).left(16);
        if (mac != expected) {
            if (error) *error = QStringLiteral("密码错误或日记本文件已损坏");
            return false;
        }
        payload = QString::fromUtf8(xorStream(cipher, key));
    } else if (payload.startsWith(kFileHeader)) {
        const int newline = payload.indexOf(QLatin1Char('\n'));
        payload = newline >= 0 ? payload.mid(newline + 1) : QString();
    }
    QJsonParseError parseError;
    const QJsonDocument document = QJsonDocument::fromJson(payload.toUtf8(), &parseError);
    if (parseError.error != QJsonParseError::NoError || !document.isObject()) {
        if (error) *error = QStringLiteral("日记本文件格式错误：%1").arg(parseError.errorString());
        return false;
    }
    const QJsonObject root = document.object();
    DiaryNotebook notebook;
    notebook.name = root.value(QStringLiteral("name")).toString(QStringLiteral("我的日记本"));
    notebook.tagDefinitions.clear();
    for (const QJsonValue& tag : root.value(QStringLiteral("tags")).toArray()) {
        const QString normalized = normalizeTag(tag.toString());
        if (!normalized.isEmpty() && !notebook.tagDefinitions.contains(normalized)) {
            notebook.tagDefinitions.append(normalized);
        }
    }
    for (const QJsonValue& value : root.value(QStringLiteral("entries")).toArray()) {
        const QJsonObject item = value.toObject();
        DiaryEntry entry;
        entry.id = item.value(QStringLiteral("id")).toString();
        if (entry.id.isEmpty()) entry.id = entryId();
        entry.title = item.value(QStringLiteral("title")).toString();
        entry.created = QDateTime::fromString(item.value(QStringLiteral("created")).toString(), Qt::ISODateWithMs);
        entry.updated = QDateTime::fromString(item.value(QStringLiteral("updated")).toString(), Qt::ISODateWithMs);
        if (!entry.created.isValid()) entry.created = QDateTime::currentDateTime();
        if (!entry.updated.isValid()) entry.updated = entry.created;
        entry.html = item.value(QStringLiteral("html")).toString();
        entry.markdown = item.value(QStringLiteral("markdown")).toBool(false);
        for (const QJsonValue& tag : item.value(QStringLiteral("tags")).toArray()) {
            const QString normalized = normalizeTag(tag.toString());
            if (!normalized.isEmpty() && !entry.tags.contains(normalized)) entry.tags.append(normalized);
        }
        entry.deleted = item.value(QStringLiteral("deleted")).toBool(false);
        entry.starred = item.value(QStringLiteral("starred")).toBool(false);
        entry.document = item.value(QStringLiteral("document")).toBool(false);
        entry.paper = item.value(QStringLiteral("paper")).toString();
        for (const QJsonValue& aValue : item.value(QStringLiteral("attachments")).toArray()) {
            const QJsonObject a = aValue.toObject();
            DiaryAttachment attachment;
            attachment.id = a.value(QStringLiteral("id")).toString();
            if (attachment.id.isEmpty()) attachment.id = entryId();
            attachment.kind = a.value(QStringLiteral("kind")).toString(QStringLiteral("file"));
            attachment.name = a.value(QStringLiteral("name")).toString();
            attachment.target = a.value(QStringLiteral("target")).toString();
            attachment.created = QDateTime::fromString(a.value(QStringLiteral("created")).toString(), Qt::ISODateWithMs);
            attachment.size = static_cast<qint64>(a.value(QStringLiteral("size")).toDouble(0));
            entry.attachments.append(attachment);
        }
        notebook.entries.append(entry);
    }
    for (const QJsonValue& value : root.value(QStringLiteral("memos")).toArray()) {
        const QJsonObject m = value.toObject();
        DiaryMemo memo;
        memo.id = m.value(QStringLiteral("id")).toString();
        if (memo.id.isEmpty()) memo.id = entryId();
        memo.title = m.value(QStringLiteral("title")).toString();
        memo.content = m.value(QStringLiteral("content")).toString();
        memo.when = QDateTime::fromString(m.value(QStringLiteral("when")).toString(), Qt::ISODateWithMs);
        memo.repeat = m.value(QStringLiteral("repeat")).toInt(0);
        memo.remindMinutes = m.value(QStringLiteral("remindMinutes")).toInt(0);
        memo.enabled = m.value(QStringLiteral("enabled")).toBool(true);
        memo.done = m.value(QStringLiteral("done")).toBool(false);
        if (memo.when.isValid()) notebook.memos.append(memo);
    }
    *out = notebook;
    return true;
}

DiaryEntry* DiaryNotebook::findEntry(const QString& id) {
    for (DiaryEntry& entry : entries) {
        if (entry.id == id) return &entry;
    }
    return nullptr;
}

const DiaryEntry* DiaryNotebook::findEntry(const QString& id) const {
    for (const DiaryEntry& entry : entries) {
        if (entry.id == id) return &entry;
    }
    return nullptr;
}

QString DiaryNotebook::addEntry(const QDate& date, const QString& title, const QString& html) {
    DiaryEntry entry;
    entry.id = entryId();
    entry.title = title.trimmed().isEmpty() ? QStringLiteral("无标题") : title.trimmed();
    entry.created = QDateTime(date.isValid() ? date : QDate::currentDate(), QTime::currentTime());
    entry.updated = entry.created;
    entry.html = html;
    entries.append(entry);
    return entry.id;
}

bool DiaryNotebook::updateEntry(const QString& id, const QString& title, const QString& html,
                                const QStringList& tags, bool starred) {
    DiaryEntry* entry = findEntry(id);
    if (entry == nullptr) return false;
    entry->title = title.trimmed().isEmpty() ? QStringLiteral("无标题") : title.trimmed();
    entry->html = html;
    entry->tags.clear();
    for (const QString& tag : tags) {
        const QString normalized = normalizeTag(tag);
        if (!normalized.isEmpty() && !entry->tags.contains(normalized)) {
            entry->tags.append(normalized);
            ensureTagDefinition(normalized);
        }
    }
    entry->starred = starred;
    entry->updated = QDateTime::currentDateTime();
    return true;
}

bool DiaryNotebook::updateEntryContent(const QString& id, const QString& html) {
    DiaryEntry* entry = findEntry(id);
    if (entry == nullptr) return false;
    entry->html = html;
    entry->updated = QDateTime::currentDateTime();
    return true;
}

bool DiaryNotebook::toggleDocument(const QString& id) {
    DiaryEntry* entry = findEntry(id);
    if (entry == nullptr) return false;
    entry->document = !entry->document;
    entry->updated = QDateTime::currentDateTime();
    return true;
}

bool DiaryNotebook::removeEntry(const QString& id) {
    DiaryEntry* entry = findEntry(id);
    if (entry == nullptr || entry->deleted) return false;
    entry->deleted = true;
    entry->updated = QDateTime::currentDateTime();
    return true;
}

bool DiaryNotebook::restoreEntry(const QString& id) {
    DiaryEntry* entry = findEntry(id);
    if (entry == nullptr || !entry->deleted) return false;
    entry->deleted = false;
    entry->updated = QDateTime::currentDateTime();
    return true;
}

bool DiaryNotebook::purgeEntry(const QString& id) {
    for (int i = 0; i < entries.size(); ++i) {
        if (entries.at(i).id == id) {
            entries.removeAt(i);
            return true;
        }
    }
    return false;
}

QString DiaryNotebook::cloneEntry(const QString& id) {
    const DiaryEntry* source = findEntry(id);
    if (source == nullptr) return QString();
    DiaryEntry copy = *source;
    copy.id = entryId();
    copy.title = source->title + QStringLiteral(" - 副本");
    copy.created = QDateTime::currentDateTime();
    copy.updated = copy.created;
    copy.deleted = false;
    copy.starred = false;
    for (DiaryAttachment& attachment : copy.attachments) attachment.id = entryId();
    entries.append(copy);
    return copy.id;
}

bool DiaryNotebook::toggleStar(const QString& id) {
    DiaryEntry* entry = findEntry(id);
    if (entry == nullptr) return false;
    entry->starred = !entry->starred;
    entry->updated = QDateTime::currentDateTime();
    return true;
}

bool DiaryNotebook::addTag(const QString& id, const QString& tag) {
    DiaryEntry* entry = findEntry(id);
    const QString normalized = normalizeTag(tag);
    if (entry == nullptr || normalized.isEmpty()) return false;
    ensureTagDefinition(normalized);
    if (!entry->tags.contains(normalized)) entry->tags.append(normalized);
    entry->updated = QDateTime::currentDateTime();
    return true;
}

bool DiaryNotebook::removeTag(const QString& id, const QString& tag) {
    DiaryEntry* entry = findEntry(id);
    if (entry == nullptr) return false;
    const QString normalized = normalizeTag(tag);
    if (!entry->tags.removeOne(normalized)) return false;
    entry->updated = QDateTime::currentDateTime();
    return true;
}

bool DiaryNotebook::setEntryMarkdown(const QString& id, bool markdown) {
    DiaryEntry* entry = findEntry(id);
    if (entry == nullptr) return false;
    entry->markdown = markdown;
    entry->updated = QDateTime::currentDateTime();
    return true;
}

QString DiaryNotebook::addAttachment(const QString& entryId, const QString& kind, const QString& name,
                                     const QString& target, qint64 size) {
    DiaryEntry* entry = findEntry(entryId);
    if (entry == nullptr) return QString();
    DiaryAttachment attachment;
    attachment.id = QUuid::createUuid().toString(QUuid::WithoutBraces);
    attachment.kind = kind;
    attachment.name = name.trimmed();
    attachment.target = target;
    attachment.created = QDateTime::currentDateTime();
    attachment.size = size;
    if (attachment.name.isEmpty()) attachment.name = attachment.target;
    entry->attachments.append(attachment);
    entry->updated = attachment.created;
    return attachment.id;
}

bool DiaryNotebook::removeAttachment(const QString& entryId, const QString& attachmentId) {
    DiaryEntry* entry = findEntry(entryId);
    if (entry == nullptr) return false;
    for (int i = 0; i < entry->attachments.size(); ++i) {
        if (entry->attachments.at(i).id == attachmentId) {
            entry->attachments.removeAt(i);
            entry->updated = QDateTime::currentDateTime();
            return true;
        }
    }
    return false;
}

bool DiaryNotebook::hasAttachment(const QString& entryId, const QString& attachmentId) const {
    const DiaryEntry* entry = findEntry(entryId);
    if (entry == nullptr) return false;
    for (const DiaryAttachment& attachment : entry->attachments) {
        if (attachment.id == attachmentId) return true;
    }
    return false;
}

QString DiaryNotebook::addMemo(const QString& title, const QString& content, const QDateTime& when,
                               int repeat, int remindMinutes) {
    DiaryMemo memo;
    memo.id = QUuid::createUuid().toString(QUuid::WithoutBraces);
    memo.title = title.trimmed().isEmpty() ? QStringLiteral("备忘") : title.trimmed();
    memo.content = content;
    memo.when = when.isValid() ? when : QDateTime::currentDateTime();
    memo.repeat = qBound(0, repeat, 4);
    memo.remindMinutes = qMax(0, remindMinutes);
    memos.append(memo);
    return memo.id;
}

bool DiaryNotebook::updateMemo(const QString& id, const QString& title, const QString& content,
                               const QDateTime& when, int repeat, int remindMinutes, bool enabled) {
    DiaryMemo* memo = findMemo(id);
    if (memo == nullptr) return false;
    memo->title = title.trimmed().isEmpty() ? QStringLiteral("备忘") : title.trimmed();
    memo->content = content;
    if (when.isValid()) memo->when = when;
    memo->repeat = qBound(0, repeat, 4);
    memo->remindMinutes = qMax(0, remindMinutes);
    memo->enabled = enabled;
    return true;
}

bool DiaryNotebook::removeMemo(const QString& id) {
    for (int i = 0; i < memos.size(); ++i) {
        if (memos.at(i).id == id) {
            memos.removeAt(i);
            return true;
        }
    }
    return false;
}

DiaryMemo* DiaryNotebook::findMemo(const QString& id) {
    for (DiaryMemo& memo : memos) {
        if (memo.id == id) return &memo;
    }
    return nullptr;
}

const DiaryMemo* DiaryNotebook::findMemo(const QString& id) const {
    for (const DiaryMemo& memo : memos) {
        if (memo.id == id) return &memo;
    }
    return nullptr;
}

QList<const DiaryMemo*> DiaryNotebook::memosForDate(const QDate& date) const {
    QList<const DiaryMemo*> result;
    for (const DiaryMemo& memo : memos) {
        if (memo.occursOn(date)) result.append(&memo);
    }
    std::sort(result.begin(), result.end(), [](const DiaryMemo* a, const DiaryMemo* b) {
        return a->when.time() < b->when.time();
    });
    return result;
}

QList<const DiaryMemo*> DiaryNotebook::memosForMonth(int year, int month) const {
    QList<const DiaryMemo*> result;
    const QDate first(year, month, 1);
    const int days = first.daysInMonth();
    for (int day = 1; day <= days; ++day) {
        const QDate date(year, month, day);
        for (const DiaryMemo* memo : memosForDate(date)) {
            if (!result.contains(memo)) result.append(memo);
        }
    }
    std::sort(result.begin(), result.end(), [](const DiaryMemo* a, const DiaryMemo* b) {
        return a->when < b->when;
    });
    return result;
}

QList<const DiaryMemo*> DiaryNotebook::searchMemos(const QString& keyword) const {
    const QString trimmed = keyword.trimmed();
    QList<const DiaryMemo*> result;
    for (const DiaryMemo& memo : memos) {
        if (trimmed.isEmpty() || memo.title.contains(trimmed, Qt::CaseInsensitive)
            || memo.content.contains(trimmed, Qt::CaseInsensitive)) {
            result.append(&memo);
        }
    }
    return result;
}

QList<const DiaryEntry*> DiaryNotebook::diaryEntries() const {
    QList<const DiaryEntry*> result;
    for (const DiaryEntry& entry : entries) {
        if (!entry.deleted && !entry.document) result.append(&entry);
    }
    return result;
}

QList<const DiaryEntry*> DiaryNotebook::documentEntries() const {
    QList<const DiaryEntry*> result;
    for (const DiaryEntry& entry : entries) {
        if (!entry.deleted && entry.document) result.append(&entry);
    }
    return result;
}

QList<const DiaryEntry*> DiaryNotebook::deletedEntries() const {
    QList<const DiaryEntry*> result;
    for (const DiaryEntry& entry : entries) {
        if (entry.deleted) result.append(&entry);
    }
    return result;
}

int DiaryNotebook::totalCount() const {
    return diaryEntries().size();
}

int DiaryNotebook::deletedCount() const {
    return deletedEntries().size();
}

int DiaryNotebook::countForDate(const QDate& date) const {
    int count = 0;
    for (const DiaryEntry& entry : entries) {
        if (!entry.deleted && !entry.document && entry.date() == date) ++count;
    }
    return count;
}

int DiaryNotebook::countForMonth(int year, int month) const {
    int count = 0;
    for (const DiaryEntry& entry : entries) {
        if (!entry.deleted && !entry.document && entry.date().year() == year
            && entry.date().month() == month) {
            ++count;
        }
    }
    return count;
}

int DiaryNotebook::countForYear(int year) const {
    int count = 0;
    for (const DiaryEntry& entry : entries) {
        if (!entry.deleted && !entry.document && entry.date().year() == year) ++count;
    }
    return count;
}

int DiaryNotebook::tagCount(const QString& tag) const {
    const QString normalized = normalizeTag(tag);
    int count = 0;
    for (const DiaryEntry& entry : entries) {
        if (!entry.deleted && !entry.document && entry.tags.contains(normalized)) ++count;
    }
    return count;
}

QList<int> DiaryNotebook::years() const {
    QList<int> result;
    for (const DiaryEntry& entry : entries) {
        if (entry.deleted || entry.document) continue;
        const int year = entry.date().year();
        if (!result.contains(year)) result.append(year);
    }
    std::sort(result.begin(), result.end());
    return result;
}

QList<int> DiaryNotebook::months(int year) const {
    QList<int> result;
    for (const DiaryEntry& entry : entries) {
        if (entry.deleted || entry.document || entry.date().year() != year) continue;
        const int month = entry.date().month();
        if (!result.contains(month)) result.append(month);
    }
    std::sort(result.begin(), result.end());
    return result;
}

QList<const DiaryEntry*> DiaryNotebook::entriesForDate(const QDate& date) const {
    QList<const DiaryEntry*> result;
    for (const DiaryEntry& entry : entries) {
        if (!entry.deleted && !entry.document && entry.date() == date) result.append(&entry);
    }
    std::sort(result.begin(), result.end(), [](const DiaryEntry* a, const DiaryEntry* b) {
        return a->created < b->created;
    });
    return result;
}

QList<const DiaryEntry*> DiaryNotebook::entriesForMonth(int year, int month) const {
    QList<const DiaryEntry*> result;
    for (const DiaryEntry& entry : entries) {
        if (!entry.deleted && !entry.document && entry.date().year() == year
            && entry.date().month() == month) {
            result.append(&entry);
        }
    }
    std::sort(result.begin(), result.end(), [](const DiaryEntry* a, const DiaryEntry* b) {
        return a->created < b->created;
    });
    return result;
}

QList<const DiaryEntry*> DiaryNotebook::entriesForYear(int year) const {
    QList<const DiaryEntry*> result;
    for (const DiaryEntry& entry : entries) {
        if (!entry.deleted && !entry.document && entry.date().year() == year) result.append(&entry);
    }
    std::sort(result.begin(), result.end(), [](const DiaryEntry* a, const DiaryEntry* b) {
        return a->created < b->created;
    });
    return result;
}

QList<const DiaryEntry*> DiaryNotebook::entriesForTag(const QString& tag) const {
    const QString normalized = normalizeTag(tag);
    QList<const DiaryEntry*> result;
    for (const DiaryEntry& entry : entries) {
        if (!entry.deleted && !entry.document && entry.tags.contains(normalized)) result.append(&entry);
    }
    std::sort(result.begin(), result.end(), [](const DiaryEntry* a, const DiaryEntry* b) {
        return a->created > b->created;
    });
    return result;
}

QList<const DiaryEntry*> DiaryNotebook::starredEntries() const {
    QList<const DiaryEntry*> result;
    for (const DiaryEntry& entry : entries) {
        if (!entry.deleted && !entry.document && entry.starred) result.append(&entry);
    }
    std::sort(result.begin(), result.end(), [](const DiaryEntry* a, const DiaryEntry* b) {
        return a->created > b->created;
    });
    return result;
}

QList<const DiaryEntry*> DiaryNotebook::pastTodayEntries(const QDate& today) const {
    QList<const DiaryEntry*> result;
    for (const DiaryEntry& entry : entries) {
        if (entry.deleted || entry.document) continue;
        if (entry.date().month() == today.month() && entry.date().day() == today.day()
            && entry.date().year() < today.year()) {
            result.append(&entry);
        }
    }
    std::sort(result.begin(), result.end(), [](const DiaryEntry* a, const DiaryEntry* b) {
        return a->created < b->created;
    });
    return result;
}

QList<const DiaryEntry*> DiaryNotebook::search(const QString& keyword) const {
    const QString trimmed = keyword.trimmed();
    if (trimmed.isEmpty()) return sortedDiaryEntries();
    const QStringList orGroups = trimmed.split(QLatin1Char('|'), Qt::SkipEmptyParts);
    QList<const DiaryEntry*> result;
    for (const DiaryEntry* entry : sortedDiaryEntries()) {
        const QString haystack = entry->title + QLatin1Char('\n') + entryPlainText(*entry)
            + QLatin1Char('\n') + entry->tags.join(QLatin1Char(' '));
        bool matched = false;
        for (const QString& group : orGroups) {
            const QStringList terms = group.split(QRegularExpression(QStringLiteral("\\s+")), Qt::SkipEmptyParts);
            if (terms.isEmpty()) continue;
            bool all = true;
            for (const QString& term : terms) {
                if (!haystack.contains(term, Qt::CaseInsensitive)) {
                    all = false;
                    break;
                }
            }
            if (all) {
                matched = true;
                break;
            }
        }
        if (matched) result.append(entry);
    }
    return result;
}

QList<DiarySearchHit> DiaryNotebook::searchWithSnippets(const QString& keyword, int maxSnippet) const {
    QList<DiarySearchHit> hits;
    const QList<const DiaryEntry*> entriesList = search(keyword);
    QStringList terms;
    for (const QString& group : keyword.split(QLatin1Char('|'), Qt::SkipEmptyParts)) {
        for (const QString& term : group.split(QRegularExpression(QStringLiteral("\\s+")), Qt::SkipEmptyParts)) {
            if (!terms.contains(term)) terms.append(term);
        }
    }
    for (const DiaryEntry* entry : entriesList) {
        DiarySearchHit hit;
        hit.id = entry->id;
        hit.title = entry->title;
        hit.created = entry->created;
        QString text = entryPlainText(*entry);
        text.replace(QRegularExpression(QStringLiteral("\\s+")), QStringLiteral(" "));
        int pos = -1;
        int length = 0;
        for (const QString& term : terms) {
            const int index = text.indexOf(term, 0, Qt::CaseInsensitive);
            if (index >= 0 && (pos < 0 || index < pos)) {
                pos = index;
                length = term.size();
            }
        }
        if (pos < 0) {
            hit.snippet = text.left(maxSnippet);
        } else {
            const int start = qMax(0, pos - maxSnippet / 2);
            const int end = qMin(text.size(), pos + length + maxSnippet / 2);
            hit.snippet = (start > 0 ? QStringLiteral("…") : QString())
                + text.mid(start, end - start)
                + (end < text.size() ? QStringLiteral("…") : QString());
        }
        hits.append(hit);
    }
    return hits;
}

QList<DiaryTodoItem> DiaryNotebook::todos() const {
    QList<DiaryTodoItem> result;
    static const QRegularExpression taskRe(QStringLiteral("^\\s*(?:[-*]\\s+)?\\[([ xX])\\]\\s+(.*)$"));
    for (const DiaryEntry& entry : entries) {
        if (entry.deleted) continue;
        const QStringList lines = entryPlainText(entry).split(QLatin1Char('\n'));
        for (const QString& line : lines) {
            QString text = line.trimmed();
            bool done = false;
            bool matched = false;
            if (text.startsWith(QStringLiteral("☐")) || text.startsWith(QStringLiteral("□"))) {
                text = text.mid(1).trimmed();
                matched = true;
            } else if (text.startsWith(QStringLiteral("☑")) || text.startsWith(QStringLiteral("✓"))) {
                text = text.mid(1).trimmed();
                done = true;
                matched = true;
            } else {
                const QRegularExpressionMatch match = taskRe.match(text);
                if (match.hasMatch()) {
                    done = match.captured(1).trimmed().toLower() == QStringLiteral("x");
                    text = match.captured(2).trimmed();
                    matched = true;
                }
            }
            if (matched && !text.isEmpty()) {
                result.append({entry.id, entry.title, text, done, entry.date()});
            }
        }
    }
    return result;
}

QList<const DiaryEntry*> DiaryNotebook::sortedDiaryEntries() const {
    QList<const DiaryEntry*> result = diaryEntries();
    std::sort(result.begin(), result.end(), [](const DiaryEntry* a, const DiaryEntry* b) {
        return a->created > b->created;
    });
    return result;
}

QString DiaryNotebook::plainText(const QString& html) {
    QTextDocument document;
    document.setHtml(html);
    return document.toPlainText();
}

QString DiaryNotebook::markdownPlainText(const QString& markdown) {
    QString text = markdown;
    static const QRegularExpression multiLineCode(QStringLiteral("```[^\\n]*\\n([\\s\\S]*?)```"));
    text.replace(multiLineCode, QStringLiteral("\\1"));
    static const QRegularExpression imageRe(QStringLiteral("!\\[([^\\]]*)\\]\\([^)]*\\)"));
    text.replace(imageRe, QStringLiteral("\\1"));
    static const QRegularExpression linkRe(QStringLiteral("\\[([^\\]]+)\\]\\([^)]*\\)"));
    text.replace(linkRe, QStringLiteral("\\1"));
    static const QRegularExpression dualRe(QStringLiteral("\\[\\[([^\\]|]+)(\\|[^\\]]+)?\\]\\]"));
    text.replace(dualRe, QStringLiteral("\\1"));
    static const QRegularExpression inlineCode(QStringLiteral("`([^`]*)`"));
    text.replace(inlineCode, QStringLiteral("\\1"));
    text.replace(QStringLiteral("**"), QString());
    text.replace(QStringLiteral("__"), QString());
    text.replace(QStringLiteral("~~"), QString());
    static const QRegularExpression headingRe(QStringLiteral("^\\s{0,3}#{1,6}\\s+"), QRegularExpression::MultilineOption);
    text.remove(headingRe);
    static const QRegularExpression quoteRe(QStringLiteral("^\\s*>\\s?"), QRegularExpression::MultilineOption);
    text.remove(quoteRe);
    static const QRegularExpression listRe(QStringLiteral("^\\s*(?:[-*+]|\\d+[.)])\\s+(?:\\[[ xX]\\]\\s+)?"),
                                           QRegularExpression::MultilineOption);
    text.remove(listRe);
    text.replace(QStringLiteral("*"), QString());
    text.replace(QStringLiteral("_"), QString());
    text.replace(QStringLiteral("`"), QString());
    return text;
}

QString DiaryNotebook::entryPlainText(const DiaryEntry& entry) {
    return entry.markdown ? markdownPlainText(entry.html) : plainText(entry.html);
}

int DiaryNotebook::wordCount(const QString& html) {
    return countWords(plainText(html));
}

int DiaryNotebook::plainWordCount(const QString& text) {
    return countWords(text);
}

int DiaryNotebook::entryWordCount(const DiaryEntry& entry) {
    return countWords(entryPlainText(entry));
}

void DiaryNotebook::prepareDocumentImages(QTextDocument& document, const QString& baseDirectory) {
    if (!baseDirectory.isEmpty()) {
        document.setBaseUrl(QUrl::fromLocalFile(QDir(baseDirectory).absolutePath() + QLatin1Char('/')));
    }
    loadDocumentImageResources(document, baseDirectory);
}

QString DiaryNotebook::embedHtmlImages(const QString& html, const QString& baseDirectory) {
    static const QRegularExpression imgRe(QStringLiteral("(<img\\b[^>]*?\\bsrc=\")([^\"]+)(\")"),
                                          QRegularExpression::CaseInsensitiveOption);
    QString result;
    int last = 0;
    QRegularExpressionMatchIterator it = imgRe.globalMatch(html);
    while (it.hasNext()) {
        const QRegularExpressionMatch match = it.next();
        result += html.mid(last, match.capturedStart() - last);
        QString source = match.captured(2);
        source.replace(QStringLiteral("&amp;"), QStringLiteral("&"));
        const QString path = localImagePathForName(source, baseDirectory);
        QString embedded = match.captured(2);
        if (!path.isEmpty() && QFileInfo::exists(path) && QFileInfo(path).size() <= 24 * 1024 * 1024) {
            QFile file(path);
            if (file.open(QIODevice::ReadOnly)) {
                const QByteArray bytes = file.readAll();
                embedded = QStringLiteral("data:%1;base64,%2")
                               .arg(imageMimeType(path), QString::fromLatin1(bytes.toBase64()));
            }
        }
        result += match.captured(1) + embedded + match.captured(3);
        last = match.capturedEnd();
    }
    result += html.mid(last);
    return result;
}

QString DiaryNotebook::htmlToMarkdown(const QString& html) {
    QTextDocument document;
    document.setHtml(html);
    QStringList lines;
    bool inCode = false;
    QStringList codeLines;
    auto flushCode = [&]() {
        if (!inCode) return;
        const QString code = codeLines.join(QLatin1Char('\n'));
        const QString detected = ElPlus::elSyntaxDetectLanguage(code);
        lines.append(QStringLiteral("```") + detected);
        for (const QString& codeLine : codeLines) lines.append(codeLine);
        lines.append(QStringLiteral("```"));
        codeLines.clear();
        inCode = false;
    };
    for (QTextBlock block = document.begin(); block.isValid(); block = block.next()) {
        bool codeBlock = false;
        for (QTextBlock::iterator fit = block.begin(); !fit.atEnd(); ++fit) {
            const QTextFragment fragment = fit.fragment();
            if (!fragment.isValid() || fragment.charFormat().isImageFormat()) continue;
            const QStringList families = fragment.charFormat().fontFamilies().toStringList();
            if (families.contains(QStringLiteral("Consolas")) || families.contains(QStringLiteral("Courier New"))) {
                codeBlock = true;
            }
            break;
        }
        if (codeBlock) {
            inCode = true;
            codeLines.append(block.text());
            continue;
        }
        flushCode();
        QString line;
        const QTextBlockFormat blockFormat = block.blockFormat();
        const int heading = blockFormat.headingLevel();
        const QTextList* list = block.textList();
        if (list != nullptr) {
            const bool ordered = list->format().style() == QTextListFormat::ListDecimal
                || list->format().style() == QTextListFormat::ListLowerAlpha
                || list->format().style() == QTextListFormat::ListUpperAlpha;
            line += ordered ? QStringLiteral("%1. ").arg(list->itemNumber(block) + 1) : QStringLiteral("- ");
        }
        if (heading > 0) line = QString(heading, QLatin1Char('#')) + QLatin1Char(' ');

        QString content;
        for (QTextBlock::iterator it = block.begin(); !it.atEnd(); ++it) {
            const QTextFragment fragment = it.fragment();
            if (!fragment.isValid()) continue;
            const QTextCharFormat format = fragment.charFormat();
            if (format.isImageFormat()) {
                const QString name = format.toImageFormat().name();
                content += QStringLiteral("![图片](%1)").arg(name);
                continue;
            }
            QString piece = fragment.text();
            if (piece.isEmpty()) continue;
            const bool bold = format.fontWeight() >= QFont::Bold;
            const bool italic = format.fontItalic();
            const bool strike = format.fontStrikeOut();
            if (format.isAnchor()) {
                piece = QStringLiteral("[%1](%2)").arg(piece, format.anchorHref());
            } else {
                if (bold) piece = QStringLiteral("**%1**").arg(piece);
                if (italic) piece = QStringLiteral("*%1*").arg(piece);
                if (strike) piece = QStringLiteral("~~%1~~").arg(piece);
            }
            content += piece;
        }
        if (content.isEmpty()) {
            lines.append(QString());
        } else {
            lines.append(line + content);
        }
    }
    flushCode();
    QString result = lines.join(QLatin1Char('\n'));
    static const QRegularExpression trailing(QStringLiteral("\\n{3,}"));
    result.replace(trailing, QStringLiteral("\n\n"));
    return result.trimmed() + QStringLiteral("\n");
}

QString DiaryNotebook::markdownToHtml(const QString& markdown) {
    const QStringList lines = markdown.split(QLatin1Char('\n'));
    QString html;
    bool inCode = false;
    QString codeLang;
    QStringList codeLines;
    bool inUl = false;
    bool inOl = false;
    bool inQuote = false;
    bool inTable = false;
    bool tableHeaderDone = false;

    auto closeLists = [&]() {
        if (inUl) { html += QStringLiteral("</ul>\n"); inUl = false; }
        if (inOl) { html += QStringLiteral("</ol>\n"); inOl = false; }
    };
    auto closeQuote = [&]() {
        if (inQuote) { html += QStringLiteral("</blockquote>\n"); inQuote = false; }
    };
    auto closeTable = [&]() {
        if (inTable) { html += QStringLiteral("</table>\n"); inTable = false; tableHeaderDone = false; }
    };

    static const QRegularExpression headingRe(QStringLiteral("^(#{1,6})\\s+(.*)$"));
    static const QRegularExpression ulRe(QStringLiteral("^\\s*[-*+]\\s+(.*)$"));
    static const QRegularExpression olRe(QStringLiteral("^\\s*\\d+[.)]\\s+(.*)$"));
    static const QRegularExpression taskRe(QStringLiteral("^\\s*[-*+]\\s+\\[([ xX])\\]\\s+(.*)$"));
    static const QRegularExpression quoteRe(QStringLiteral("^\\s*>\\s?(.*)$"));
    static const QRegularExpression hrRe(QStringLiteral("^\\s*([-*_]\\s*){3,}$"));
    static const QRegularExpression fenceRe(QStringLiteral("^\\s*```\\s*([A-Za-z0-9_+-]*)\\s*$"));
    static const QRegularExpression tableCellRe(QStringLiteral("\\s*\\|\\s*"));

    for (int i = 0; i < lines.size(); ++i) {
        const QString line = lines.at(i);
        const QRegularExpressionMatch fence = fenceRe.match(line);
        if (fence.hasMatch()) {
            if (!inCode) {
                closeLists();
                closeQuote();
                closeTable();
                inCode = true;
                codeLang = fence.captured(1);
                codeLines.clear();
            } else {
                const QString code = escapeHtml(codeLines.join(QLatin1Char('\n')));
                const QString langLabel = codeLang.isEmpty() ? QString()
                    : QStringLiteral("<div style=\"font-size:11px; color:#777;\">%1</div>").arg(escapeHtml(codeLang));
                html += QStringLiteral("<pre style=\"background:#F3F4F6; padding:8px; margin:6px 0; font-family:'Consolas','Courier New',monospace;\">")
                    + langLabel + QStringLiteral("<code style=\"font-family:'Consolas','Courier New',monospace;\">") + code + QStringLiteral("</code></pre>\n");
                inCode = false;
                codeLang.clear();
            }
            continue;
        }
        if (inCode) {
            codeLines.append(line);
            continue;
        }

        // 表格：当前行含 | 且下一行是分隔行
        if (!inTable && line.contains(QLatin1Char('|')) && i + 1 < lines.size()
            && isTableDivider(lines.at(i + 1))) {
            closeLists();
            closeQuote();
            inTable = true;
            tableHeaderDone = false;
            html += QStringLiteral("<table border=\"1\" cellspacing=\"0\" cellpadding=\"4\" style=\"border-collapse:collapse;\">\n");
        }
        if (inTable) {
            if (line.trimmed().isEmpty()) {
                closeTable();
                continue;
            }
            if (isTableDivider(line)) continue;
            const QStringList cells = line.split(QLatin1Char('|'));
            QString rowHtml = QStringLiteral("<tr>");
            for (QString cell : cells) {
                cell = cell.trimmed();
                if (cell.isEmpty() && (&cell == &cells.first() || &cell == &cells.last())) continue;
                if (!tableHeaderDone) rowHtml += QStringLiteral("<th>%1</th>").arg(formatInlineMarkdown(cell));
                else rowHtml += QStringLiteral("<td>%1</td>").arg(formatInlineMarkdown(cell));
            }
            rowHtml += QStringLiteral("</tr>\n");
            html += rowHtml;
            tableHeaderDone = true;
            continue;
        }

        const QString trimmed = line.trimmed();
        if (trimmed.isEmpty()) {
            closeLists();
            closeQuote();
            continue;
        }
        const QRegularExpressionMatch heading = headingRe.match(trimmed);
        if (heading.hasMatch()) {
            closeLists();
            closeQuote();
            const int level = heading.captured(1).size();
            const int px = level == 1 ? 20 : (level == 2 ? 17 : (level == 3 ? 15 : 14));
            html += QStringLiteral("<h%1 style=\"font-size:%2px; font-weight:700;\">%3</h%1>\n")
                        .arg(level).arg(px).arg(formatInlineMarkdown(heading.captured(2)));
            continue;
        }
        if (hrRe.match(trimmed).hasMatch()) {
            closeLists();
            closeQuote();
            html += QStringLiteral("<hr />\n");
            continue;
        }
        const QRegularExpressionMatch quote = quoteRe.match(line);
        if (quote.hasMatch()) {
            closeLists();
            if (!inQuote) { html += QStringLiteral("<blockquote style=\"color:#666; margin-left:12px;\">\n"); inQuote = true; }
            html += QStringLiteral("<p>%1</p>\n").arg(formatInlineMarkdown(quote.captured(1)));
            continue;
        }
        closeQuote();
        const QRegularExpressionMatch task = taskRe.match(line);
        if (task.hasMatch()) {
            if (inOl) { html += QStringLiteral("</ol>\n"); inOl = false; }
            if (!inUl) { html += QStringLiteral("<ul style=\"list-style:none;\">\n"); inUl = true; }
            const bool done = task.captured(1).trimmed().toLower() == QStringLiteral("x");
            html += QStringLiteral("<li>%1 %2</li>\n").arg(done ? QStringLiteral("☑") : QStringLiteral("☐"),
                                                             formatInlineMarkdown(task.captured(2)));
            continue;
        }
        const QRegularExpressionMatch ul = ulRe.match(line);
        if (ul.hasMatch()) {
            if (inOl) { html += QStringLiteral("</ol>\n"); inOl = false; }
            if (!inUl) { html += QStringLiteral("<ul>\n"); inUl = true; }
            html += QStringLiteral("<li>%1</li>\n").arg(formatInlineMarkdown(ul.captured(1)));
            continue;
        }
        const QRegularExpressionMatch ol = olRe.match(line);
        if (ol.hasMatch()) {
            if (inUl) { html += QStringLiteral("</ul>\n"); inUl = false; }
            if (!inOl) { html += QStringLiteral("<ol>\n"); inOl = true; }
            html += QStringLiteral("<li>%1</li>\n").arg(formatInlineMarkdown(ol.captured(1)));
            continue;
        }
        closeLists();
        html += QStringLiteral("<p style=\"margin:4px 0;\">%1</p>\n").arg(formatInlineMarkdown(trimmed));
    }
    if (inCode) {
        html += QStringLiteral("<pre style=\"background:#F3F4F6; padding:8px;\"><code>%1</code></pre>\n")
                    .arg(escapeHtml(codeLines.join(QLatin1Char('\n'))));
    }
    closeLists();
    closeQuote();
    closeTable();
    return html;
}

QString DiaryNotebook::plainTextToHtml(const QString& text) {
    QString html;
    const QStringList lines = text.split(QLatin1Char('\n'));
    for (const QString& line : lines) {
        if (line.trimmed().isEmpty()) {
            html += QStringLiteral("<p><br/></p>");
        } else {
            html += QStringLiteral("<p>%1</p>").arg(escapeHtml(line));
        }
    }
    if (html.isEmpty()) html = QStringLiteral("<p><br/></p>");
    return html;
}

int DiaryNotebook::totalWordCount() const {
    int total = 0;
    for (const DiaryEntry* entry : diaryEntries()) total += entryWordCount(*entry);
    return total;
}

int DiaryNotebook::wordCountForYear(int year) const {
    int total = 0;
    for (const DiaryEntry* entry : entriesForYear(year)) total += entryWordCount(*entry);
    return total;
}

QList<int> DiaryNotebook::monthlyWordCounts(int year) const {
    QList<int> counts;
    for (int month = 1; month <= 12; ++month) counts.append(0);
    for (const DiaryEntry* entry : entriesForYear(year)) {
        counts[entry->date().month() - 1] += entryWordCount(*entry);
    }
    return counts;
}

int DiaryNotebook::writingDays() const {
    QList<QDate> dates;
    for (const DiaryEntry* entry : diaryEntries()) {
        if (!dates.contains(entry->date())) dates.append(entry->date());
    }
    return dates.size();
}

int DiaryNotebook::longestStreak() const {
    QList<QDate> dates;
    for (const DiaryEntry* entry : diaryEntries()) {
        if (!dates.contains(entry->date())) dates.append(entry->date());
    }
    std::sort(dates.begin(), dates.end());
    int best = 0;
    int current = 0;
    for (int i = 0; i < dates.size(); ++i) {
        if (i > 0 && dates.at(i - 1).daysTo(dates.at(i)) == 1) {
            ++current;
        } else {
            current = 1;
        }
        best = qMax(best, current);
    }
    return best;
}

int DiaryNotebook::currentStreak(const QDate& today) const {
    QList<QDate> dates;
    for (const DiaryEntry* entry : diaryEntries()) {
        if (!dates.contains(entry->date())) dates.append(entry->date());
    }
    int streak = 0;
    QDate cursor = today;
    while (dates.contains(cursor)) {
        ++streak;
        cursor = cursor.addDays(-1);
    }
    return streak;
}

QString DiaryNotebook::exportHtml() const {
    const QString baseDir = filePath.isEmpty() ? QString() : QFileInfo(filePath).absolutePath();
    QString html = QStringLiteral("<!DOCTYPE html><html><head><meta charset=\"utf-8\"><title>%1</title></head><body>")
                       .arg(name.toHtmlEscaped());
    const QList<const DiaryEntry*> list = sortedDiaryEntries();
    for (const DiaryEntry* entry : list) {
        html += QStringLiteral("<h2>%1</h2><p>%2</p>")
                    .arg(entry->created.toString(QStringLiteral("yyyy-MM-dd HH:mm")),
                         entry->title.toHtmlEscaped());
        const QString body = entry->markdown ? markdownToHtml(entry->html) : entry->html;
        html += embedHtmlImages(body, baseDir);
        html += QStringLiteral("<hr/>");
    }
    html += QStringLiteral("</body></html>");
    return html;
}

QString DiaryNotebook::exportTxt() const {
    QString text;
    const QList<const DiaryEntry*> list = sortedDiaryEntries();
    for (const DiaryEntry* entry : list) {
        text += QStringLiteral("%1  %2\n").arg(
            entry->created.toString(QStringLiteral("yyyy-MM-dd HH:mm")), entry->title);
        text += entryPlainText(*entry);
        text += QStringLiteral("\n\n");
    }
    return text;
}

QString DiaryNotebook::exportMarkdown() const {
    QString text = QStringLiteral("# %1\n\n").arg(name);
    const QList<const DiaryEntry*> list = sortedDiaryEntries();
    for (const DiaryEntry* entry : list) {
        text += QStringLiteral("## %1  %2\n\n")
                    .arg(entry->created.toString(QStringLiteral("yyyy-MM-dd HH:mm")), entry->title);
        text += entry->markdown ? entry->html : htmlToMarkdown(entry->html);
        if (!entry->tags.isEmpty()) text += QStringLiteral("\n标签：%1\n").arg(entry->tags.join(QStringLiteral("、")));
        text += QStringLiteral("\n---\n\n");
    }
    return text;
}

bool DiaryNotebook::exportEntryHtml(const QString& id, const QString& path, QString* error) const {
    const DiaryEntry* entry = findEntry(id);
    if (entry == nullptr) {
        if (error) *error = QStringLiteral("未找到日记条目");
        return false;
    }
    QSaveFile file(path);
    if (!file.open(QIODevice::WriteOnly)) {
        if (error) *error = QStringLiteral("无法写入文件：%1").arg(file.errorString());
        return false;
    }
    const QString baseDir = filePath.isEmpty() ? QString() : QFileInfo(filePath).absolutePath();
    const QString rawBody = entry->markdown ? markdownToHtml(entry->html) : entry->html;
    const QString body = embedHtmlImages(rawBody, baseDir);
    const QString html = QStringLiteral("<!DOCTYPE html><html><head><meta charset=\"utf-8\"><title>%1</title></head><body><h1>%1</h1><p>%2</p>%3</body></html>")
                             .arg(entry->title.toHtmlEscaped(),
                                  entry->created.toString(QStringLiteral("yyyy-MM-dd HH:mm")),
                                  body);
    file.write(html.toUtf8());
    if (!file.commit()) {
        if (error) *error = QStringLiteral("保存文件失败：%1").arg(file.errorString());
        return false;
    }
    return true;
}

bool DiaryNotebook::exportEntryImage(const QString& id, const QString& path, QString* error) const {
    const DiaryEntry* entry = findEntry(id);
    if (entry == nullptr) {
        if (error) *error = QStringLiteral("未找到日记条目");
        return false;
    }
    const QString body = entry->markdown ? markdownToHtml(entry->html) : entry->html;
    const QString html = QStringLiteral(
        "<div style=\"font-size:13px; line-height:160%;\">"
        "<h1 style=\"font-size:20px;\">%1</h1>"
        "<p style=\"font-size:11px; color:#666;\">%2</p>%3</div>")
        .arg(entry->title.toHtmlEscaped(),
             entry->created.toString(QStringLiteral("yyyy-MM-dd HH:mm")), body);
    QTextDocument document;
    document.setDocumentMargin(32);
    document.setTextWidth(720);
    prepareDocumentImages(document, filePath.isEmpty() ? QString() : QFileInfo(filePath).absolutePath());
    document.setHtml(html);
    loadDocumentImageResources(document, filePath.isEmpty() ? QString() : QFileInfo(filePath).absolutePath());
    const int width = 800;
    const int height = qMax(120, int(document.size().height()) + 64);
    QImage image(width, height, QImage::Format_ARGB32_Premultiplied);
    image.fill(Qt::white);
    QPainter painter(&image);
    painter.setRenderHint(QPainter::Antialiasing, true);
    painter.setRenderHint(QPainter::TextAntialiasing, true);
    painter.translate(40, 32);
    document.drawContents(&painter);
    painter.end();
    if (!image.save(path)) {
        if (error) *error = QStringLiteral("无法保存图片：%1").arg(path);
        return false;
    }
    return true;
}

bool DiaryNotebook::exportPdf(const QString& path, const QString& entryId, QString* error) const {
    QString html;
    QString title;
    if (!entryId.isEmpty()) {
        const DiaryEntry* entry = findEntry(entryId);
        if (entry == nullptr) {
            if (error) *error = QStringLiteral("未找到日记条目");
            return false;
        }
        title = entry->title;
        const QString body = entry->markdown ? markdownToHtml(entry->html) : entry->html;
        html = QStringLiteral("<h1 style=\"font-size:20px;\">%1</h1><p style=\"font-size:12px; color:#666;\">%2</p>%3")
                   .arg(entry->title.toHtmlEscaped(),
                        entry->created.toString(QStringLiteral("yyyy-MM-dd HH:mm")), body);
    } else {
        title = name;
        html = QStringLiteral("<h1 style=\"font-size:22px;\">%1</h1><p style=\"font-size:12px; color:#666;\">导出时间：%2</p>")
                   .arg(name.toHtmlEscaped(), QDateTime::currentDateTime().toString(QStringLiteral("yyyy-MM-dd HH:mm")));
        const QList<const DiaryEntry*> list = sortedDiaryEntries();
        int index = 1;
        for (const DiaryEntry* entry : list) {
            const QString body = entry->markdown ? markdownToHtml(entry->html) : entry->html;
            if (index > 1) html += QStringLiteral("<div style=\"page-break-before:always;\"></div>");
            html += QStringLiteral("<h2 style=\"font-size:17px;\">%1. %2</h2><p style=\"font-size:11px; color:#666;\">%3</p>%4")
                        .arg(index++)
                        .arg(entry->title.toHtmlEscaped(),
                             entry->created.toString(QStringLiteral("yyyy-MM-dd HH:mm")), body);
        }
    }

    QPdfWriter writer(path);
    writer.setPageSize(QPageSize(QPageSize::A4));
    writer.setResolution(96);
    writer.setTitle(title);
    writer.setCreator(QStringLiteral("ElDiary"));
    QTextDocument document;
    document.setDocumentMargin(48);
    const QString baseDir = filePath.isEmpty() ? QString() : QFileInfo(filePath).absolutePath();
    prepareDocumentImages(document, baseDir);
    document.setHtml(html);
    loadDocumentImageResources(document, baseDir);
    const double pageWidth = writer.width();
    const double pageHeight = writer.height();
    document.setTextWidth(pageWidth - 96);
    const int pageCount = qMax(1, document.pageCount());
    QPainter painter(&writer);
    if (!painter.isActive()) {
        if (error) *error = QStringLiteral("无法创建 PDF 文件：%1").arg(path);
        return false;
    }
    for (int page = 0; page < pageCount; ++page) {
        if (page > 0) writer.newPage();
        painter.save();
        painter.translate(0, -page * pageHeight);
        document.drawContents(&painter, QRectF(0, page * pageHeight, pageWidth, pageHeight));
        painter.restore();
    }
    painter.end();
    return QFile::exists(path);
}

int DiaryNotebook::mergeFrom(const DiaryNotebook& other) {
    int changed = 0;
    for (const DiaryEntry& source : other.entries) {
        DiaryEntry* existing = findEntry(source.id);
        if (existing == nullptr) {
            entries.append(source);
            ++changed;
        } else if (source.updated > existing->updated) {
            *existing = source;
            ++changed;
        }
        for (const QString& tag : source.tags) ensureTagDefinition(tag);
    }
    for (const DiaryMemo& memo : other.memos) {
        DiaryMemo* existing = findMemo(memo.id);
        if (existing == nullptr) {
            memos.append(memo);
            ++changed;
        } else {
            *existing = memo;
        }
    }
    for (const QString& tag : other.tagDefinitions) ensureTagDefinition(tag);
    return changed;
}

QStringList DiaryNotebook::splitByYear(const QString& directory, QString* error) const {
    QStringList paths;
    QDir dir(directory);
    if (!dir.exists() && !dir.mkpath(QStringLiteral("."))) {
        if (error) *error = QStringLiteral("无法创建目录：%1").arg(directory);
        return paths;
    }
    QList<int> yearList = years();
    for (const int year : yearList) {
        DiaryNotebook part;
        part.name = QStringLiteral("%1 - %2").arg(name).arg(year);
        part.tagDefinitions = tagDefinitions;
        for (const DiaryEntry& entry : entries) {
            if (entry.date().year() == year) part.entries.append(entry);
        }
        for (const DiaryMemo& memo : memos) {
            if (memo.when.date().year() == year) part.memos.append(memo);
        }
        const QString path = dir.filePath(QStringLiteral("%1-%2.db").arg(name).arg(year));
        QString saveError;
        if (!part.saveToFile(path, &saveError)) {
            if (error) *error = saveError;
            return paths;
        }
        paths.append(path);
    }
    return paths;
}

QString DiaryNotebook::createBackup(const QString& path, int keep) {
    if (!QFile::exists(path)) return QString();
    const QString base = path + QStringLiteral(".bak");
    for (int i = keep - 1; i >= 1; --i) {
        const QString from = i == 1 ? base : QStringLiteral("%1%2").arg(base).arg(i - 1);
        const QString to = QStringLiteral("%1%2").arg(base).arg(i);
        if (QFile::exists(to)) QFile::remove(to);
        if (QFile::exists(from)) QFile::rename(from, to);
    }
    if (QFile::exists(base)) QFile::remove(base);
    return QFile::copy(path, base) ? base : QString();
}

bool DiaryNotebook::restoreBackup(const QString& backupPath, const QString& targetPath, QString* error) {
    if (!QFile::exists(backupPath)) {
        if (error) *error = QStringLiteral("备份文件不存在：%1").arg(backupPath);
        return false;
    }
    if (QFile::exists(targetPath)) {
        const QString saved = targetPath + QStringLiteral(".before-restore");
        if (QFile::exists(saved)) QFile::remove(saved);
        QFile::copy(targetPath, saved);
    }
    if (QFile::exists(targetPath) && !QFile::remove(targetPath)) {
        if (error) *error = QStringLiteral("无法替换当前日记本文件");
        return false;
    }
    if (!QFile::copy(backupPath, targetPath)) {
        if (error) *error = QStringLiteral("无法从备份恢复日记本文件");
        return false;
    }
    return true;
}

int DiaryNotebook::importDayOne(const QByteArray& json, QString* error) {
    QJsonParseError parseError;
    const QJsonDocument document = QJsonDocument::fromJson(json, &parseError);
    if (parseError.error != QJsonParseError::NoError) {
        if (error) *error = QStringLiteral("DayOne JSON 解析失败：%1").arg(parseError.errorString());
        return 0;
    }
    QJsonArray array;
    if (document.isArray()) {
        array = document.array();
    } else if (document.isObject()) {
        array = document.object().value(QStringLiteral("entries")).toArray();
    }
    int imported = 0;
    for (const QJsonValue& value : array) {
        const QJsonObject object = value.toObject();
        const QString text = object.value(QStringLiteral("text")).toString();
        if (text.trimmed().isEmpty()) continue;
        QDateTime created;
        const QJsonValue creationDate = object.value(QStringLiteral("creationDate"));
        if (creationDate.isDouble()) {
            created = QDateTime::fromSecsSinceEpoch(static_cast<qint64>(creationDate.toDouble()));
        } else if (creationDate.isString()) {
            created = QDateTime::fromString(creationDate.toString(), Qt::ISODate);
        }
        if (!created.isValid()) created = QDateTime::currentDateTime();
        QString title = text.section(QLatin1Char('\n'), 0, 0).trimmed();
        if (title.size() > 24) title = title.left(24) + QStringLiteral("…");
        if (title.isEmpty()) title = QStringLiteral("DayOne 日记");
        QStringList tags;
        for (const QJsonValue& tag : object.value(QStringLiteral("tags")).toArray()) {
            const QString normalized = normalizeTag(tag.toString());
            if (!normalized.isEmpty() && !tags.contains(normalized)) tags.append(normalized);
        }
        DiaryEntry entry;
        entry.id = entryId();
        entry.title = title;
        entry.created = created;
        entry.updated = created;
        entry.html = plainTextToHtml(text);
        entry.tags = tags;
        entry.starred = object.value(QStringLiteral("starred")).toBool(false);
        for (const QString& tag : tags) ensureTagDefinition(tag);
        entries.append(entry);
        ++imported;
    }
    if (imported == 0 && error) *error = QStringLiteral("未在 DayOne 数据中找到可导入的日记");
    return imported;
}

QString DiaryNotebook::importTextContent(const QString& title, const QByteArray& data,
                                         const QString& suffix) {
    const QString text = stripBom(data);
    const QString ext = suffix.toLower();
    QDate date = QDate::currentDate();
    static const QRegularExpression dateRe(QStringLiteral("(\\d{4})[-_.年](\\d{1,2})[-_.月](\\d{1,2})"));
    const QRegularExpressionMatch match = dateRe.match(title);
    if (match.hasMatch()) {
        const QDate parsed(match.captured(1).toInt(), match.captured(2).toInt(), match.captured(3).toInt());
        if (parsed.isValid()) date = parsed;
    }
    QString entryTitle = title;
    entryTitle.remove(dateRe);
    entryTitle = entryTitle.trimmed();
    if (entryTitle.isEmpty()) entryTitle = text.section(QLatin1Char('\n'), 0, 0).trimmed().left(24);
    if (entryTitle.isEmpty()) entryTitle = QStringLiteral("导入日记");

    DiaryEntry entry;
    entry.id = entryId();
    entry.title = entryTitle;
    entry.created = QDateTime(date, QTime::currentTime());
    entry.updated = entry.created;
    if (ext == QLatin1String("md") || ext == QLatin1String("markdown")) {
        entry.markdown = true;
        entry.html = text;
    } else if (ext == QLatin1String("html") || ext == QLatin1String("htm")) {
        entry.html = text;
    } else {
        entry.html = plainTextToHtml(text);
    }
    entries.append(entry);
    return entry.id;
}

void DiaryNotebook::normalizeTags() {
    QStringList used;
    for (const DiaryEntry& entry : entries) {
        if (entry.deleted) continue;
        for (const QString& tag : entry.tags) {
            if (!used.contains(tag)) used.append(tag);
        }
    }
    for (const QString& tag : tagDefinitions) {
        if (!used.contains(tag)) used.append(tag);
    }
    tagDefinitions = used;
}
