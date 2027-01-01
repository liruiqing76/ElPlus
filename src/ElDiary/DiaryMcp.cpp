#include "DiaryModel.h"

#include <QByteArray>
#include <QCoreApplication>
#include <QDate>
#include <QDateTime>
#include <QFile>
#include <QFileInfo>
#include <QJsonArray>
#include <QJsonDocument>
#include <QJsonObject>
#include <QJsonValue>
#include <QStringList>

#include <cstdio>
#include <cstring>

#ifdef Q_OS_WIN
#include <fcntl.h>
#include <io.h>
#endif

namespace {

QString defaultPath() {
    return qEnvironmentVariable("ELDIARY_MCP_FILE");
}

QString argString(const QJsonObject& args, const QString& key, const QString& fallback = QString()) {
    const QJsonValue value = args.value(key);
    if (value.isString()) return value.toString();
    if (value.isDouble()) return QString::number(value.toDouble(), 'g', 12);
    return fallback;
}

QString resolvePath(const QJsonObject& args) {
    const QString path = argString(args, QStringLiteral("path"));
    return path.isEmpty() ? defaultPath() : path;
}

bool loadBook(const QJsonObject& args, const QString& path, DiaryNotebook* notebook, QString* error) {
    const QString password = argString(args, QStringLiteral("password"));
    if (path.isEmpty()) {
        if (error) *error = QStringLiteral("缺少 path 参数（或设置 ELDIARY_MCP_FILE 环境变量）");
        return false;
    }
    if (!QFile::exists(path)) {
        if (error) *error = QStringLiteral("日记本文件不存在：%1").arg(path);
        return false;
    }
    return DiaryNotebook::loadFromFile(path, notebook, error, password);
}

bool saveBook(const QJsonObject& args, const QString& path, const DiaryNotebook& notebook, QString* error) {
    const QString password = argString(args, QStringLiteral("password"));
    if (QFile::exists(path)) DiaryNotebook::createBackup(path);
    return notebook.saveToFile(path, error, password);
}

QJsonObject entrySummary(const DiaryEntry& entry) {
    QJsonObject object;
    object.insert(QStringLiteral("id"), entry.id);
    object.insert(QStringLiteral("title"), entry.title);
    object.insert(QStringLiteral("created"), entry.created.toString(Qt::ISODate));
    object.insert(QStringLiteral("updated"), entry.updated.toString(Qt::ISODate));
    object.insert(QStringLiteral("date"), entry.date().toString(QStringLiteral("yyyy-MM-dd")));
    object.insert(QStringLiteral("words"), DiaryNotebook::entryWordCount(entry));
    object.insert(QStringLiteral("markdown"), entry.markdown);
    object.insert(QStringLiteral("document"), entry.document);
    object.insert(QStringLiteral("starred"), entry.starred);
    object.insert(QStringLiteral("deleted"), entry.deleted);
    object.insert(QStringLiteral("tags"), QJsonArray::fromStringList(entry.tags));
    return object;
}

QJsonObject entryFull(const DiaryEntry& entry) {
    QJsonObject object = entrySummary(entry);
    object.insert(QStringLiteral("content"), entry.html);
    QJsonArray attachments;
    for (const DiaryAttachment& attachment : entry.attachments) {
        QJsonObject item;
        item.insert(QStringLiteral("id"), attachment.id);
        item.insert(QStringLiteral("kind"), attachment.kind);
        item.insert(QStringLiteral("name"), attachment.name);
        item.insert(QStringLiteral("target"), attachment.target);
        attachments.append(item);
    }
    object.insert(QStringLiteral("attachments"), attachments);
    return object;
}

QJsonObject makeSchema(const QJsonObject& properties, const QStringList& required = QStringList()) {
    QJsonObject schema;
    schema.insert(QStringLiteral("type"), QStringLiteral("object"));
    schema.insert(QStringLiteral("properties"), properties);
    if (!required.isEmpty()) schema.insert(QStringLiteral("required"), QJsonArray::fromStringList(required));
    return schema;
}

QJsonObject prop(const QString& type, const QString& description) {
    QJsonObject object;
    object.insert(QStringLiteral("type"), type);
    object.insert(QStringLiteral("description"), description);
    return object;
}

QJsonArray toolDefinitions() {
    const QJsonObject pathProp = prop(QStringLiteral("string"), QStringLiteral("日记本 SQLite 文件（.db）路径；省略时使用 ELDIARY_MCP_FILE 环境变量"));
    const QJsonObject passwordProp = prop(QStringLiteral("string"), QStringLiteral("加密日记本的密码（可选）"));
    auto withBase = [&](const QJsonObject& extra = QJsonObject()) {
        QJsonObject props;
        props.insert(QStringLiteral("path"), pathProp);
        props.insert(QStringLiteral("password"), passwordProp);
        for (auto it = extra.constBegin(); it != extra.constEnd(); ++it) props.insert(it.key(), it.value());
        return props;
    };
    auto tool = [](const QString& name, const QString& description, const QJsonObject& schema) {
        QJsonObject object;
        object.insert(QStringLiteral("name"), name);
        object.insert(QStringLiteral("description"), description);
        object.insert(QStringLiteral("inputSchema"), schema);
        return object;
    };
    QJsonArray tools;
    tools.append(tool(QStringLiteral("list_entries"), QStringLiteral("列出一个 SQLite 日记本（.db）的条目（不含正文全文）"),
                      makeSchema(withBase({{QStringLiteral("includeDeleted"), prop(QStringLiteral("boolean"), QStringLiteral("是否包含回收站条目"))}}))));
    tools.append(tool(QStringLiteral("read_entry"), QStringLiteral("读取单篇日记的完整内容（HTML / Markdown、标签、附件）"),
                      makeSchema(withBase({{QStringLiteral("id"), prop(QStringLiteral("string"), QStringLiteral("条目 id"))}}),
                                 {QStringLiteral("id")})));
    tools.append(tool(QStringLiteral("create_entry"), QStringLiteral("新建一篇日记并保存到 SQLite 数据库（.db）"),
                      makeSchema(withBase({{QStringLiteral("title"), prop(QStringLiteral("string"), QStringLiteral("标题"))},
                                           {QStringLiteral("content"), prop(QStringLiteral("string"), QStringLiteral("正文（HTML 或 Markdown 源码）"))},
                                           {QStringLiteral("date"), prop(QStringLiteral("string"), QStringLiteral("日期 yyyy-MM-dd；省略为今天"))},
                                           {QStringLiteral("markdown"), prop(QStringLiteral("boolean"), QStringLiteral("是否 Markdown 模式"))}}),
                                 {QStringLiteral("title")})));
    tools.append(tool(QStringLiteral("update_entry"), QStringLiteral("更新条目（标题 / 正文 / 标签 / 收藏，缺省字段保留原值）"),
                      makeSchema(withBase({{QStringLiteral("id"), prop(QStringLiteral("string"), QStringLiteral("条目 id"))},
                                           {QStringLiteral("title"), prop(QStringLiteral("string"), QStringLiteral("新标题"))},
                                           {QStringLiteral("content"), prop(QStringLiteral("string"), QStringLiteral("新正文"))},
                                           {QStringLiteral("tags"), prop(QStringLiteral("array"), QStringLiteral("标签数组"))},
                                           {QStringLiteral("starred"), prop(QStringLiteral("boolean"), QStringLiteral("是否收藏"))}}),
                                 {QStringLiteral("id")})));
    tools.append(tool(QStringLiteral("delete_entry"), QStringLiteral("将条目移入回收站"),
                      makeSchema(withBase({{QStringLiteral("id"), prop(QStringLiteral("string"), QStringLiteral("条目 id"))}}),
                                 {QStringLiteral("id")})));
    tools.append(tool(QStringLiteral("search_entries"), QStringLiteral("搜索标题 / 正文 / 标签（空格 AND，| 分隔 OR）"),
                      makeSchema(withBase({{QStringLiteral("keyword"), prop(QStringLiteral("string"), QStringLiteral("关键词"))}}),
                                 {QStringLiteral("keyword")})));
    tools.append(tool(QStringLiteral("list_tags"), QStringLiteral("列出标签及条目数"),
                      makeSchema(withBase())));
    tools.append(tool(QStringLiteral("list_todos"), QStringLiteral("汇总全部条目中的待办（☐/☑ 与 Markdown 任务）"),
                      makeSchema(withBase())));
    tools.append(tool(QStringLiteral("stats"), QStringLiteral("日记本统计（条目数 / 字数 / 写作天数 / 连续天数）"),
                      makeSchema(withBase())));
    tools.append(tool(QStringLiteral("list_memos"), QStringLiteral("列出日历备忘"),
                      makeSchema(withBase())));
    tools.append(tool(QStringLiteral("create_memo"), QStringLiteral("新建日历备忘并保存"),
                      makeSchema(withBase({{QStringLiteral("title"), prop(QStringLiteral("string"), QStringLiteral("标题"))},
                                           {QStringLiteral("content"), prop(QStringLiteral("string"), QStringLiteral("内容"))},
                                           {QStringLiteral("when"), prop(QStringLiteral("string"), QStringLiteral("时间 yyyy-MM-dd HH:mm；省略为现在"))},
                                           {QStringLiteral("repeat"), prop(QStringLiteral("number"), QStringLiteral("0 不重复 / 1 每天 / 2 每周 / 3 每月 / 4 每年"))},
                                           {QStringLiteral("remindMinutes"), prop(QStringLiteral("number"), QStringLiteral("提前提醒分钟"))}}),
                                 {QStringLiteral("title")})));
    return tools;
}

QJsonValue handleTool(const QString& name, const QJsonObject& args, bool* isError) {
    *isError = false;
    const QString path = resolvePath(args);
    QString error;

    if (name == QLatin1String("list_entries")) {
        DiaryNotebook notebook;
        if (!loadBook(args, path, &notebook, &error)) { *isError = true; return error; }
        const bool includeDeleted = args.value(QStringLiteral("includeDeleted")).toBool(false);
        QJsonArray entries;
        for (const DiaryEntry& entry : notebook.entries) {
            if (!includeDeleted && entry.deleted) continue;
            entries.append(entrySummary(entry));
        }
        QJsonObject result;
        result.insert(QStringLiteral("path"), path);
        result.insert(QStringLiteral("count"), entries.size());
        result.insert(QStringLiteral("entries"), entries);
        return result;
    }
    if (name == QLatin1String("read_entry")) {
        DiaryNotebook notebook;
        if (!loadBook(args, path, &notebook, &error)) { *isError = true; return error; }
        const DiaryEntry* entry = notebook.findEntry(argString(args, QStringLiteral("id")));
        if (entry == nullptr) { *isError = true; return QStringLiteral("未找到条目"); }
        return entryFull(*entry);
    }
    if (name == QLatin1String("create_entry")) {
        DiaryNotebook notebook;
        if (!loadBook(args, path, &notebook, &error)) { *isError = true; return error; }
        QDate date = QDate::fromString(argString(args, QStringLiteral("date")), QStringLiteral("yyyy-MM-dd"));
        if (!date.isValid()) date = QDate::currentDate();
        const bool markdown = args.value(QStringLiteral("markdown")).toBool(false);
        const QString content = argString(args, QStringLiteral("content"));
        const QString id = notebook.addEntry(date, argString(args, QStringLiteral("title")),
                                             markdown ? content : DiaryNotebook::plainTextToHtml(content));
        notebook.setEntryMarkdown(id, markdown);
        if (!saveBook(args, path, notebook, &error)) { *isError = true; return error; }
        QJsonObject result;
        result.insert(QStringLiteral("id"), id);
        result.insert(QStringLiteral("path"), path);
        return result;
    }
    if (name == QLatin1String("update_entry")) {
        DiaryNotebook notebook;
        if (!loadBook(args, path, &notebook, &error)) { *isError = true; return error; }
        const QString id = argString(args, QStringLiteral("id"));
        DiaryEntry* entry = notebook.findEntry(id);
        if (entry == nullptr) { *isError = true; return QStringLiteral("未找到条目"); }
        const QString title = args.contains(QStringLiteral("title")) ? argString(args, QStringLiteral("title")) : entry->title;
        const QString content = args.contains(QStringLiteral("content")) ? argString(args, QStringLiteral("content")) : entry->html;
        QStringList tags = entry->tags;
        if (args.value(QStringLiteral("tags")).isArray()) {
            tags.clear();
            for (const QJsonValue& value : args.value(QStringLiteral("tags")).toArray()) {
                if (value.isString() && !value.toString().trimmed().isEmpty()) tags.append(value.toString().trimmed());
            }
        }
        const bool starred = args.contains(QStringLiteral("starred")) ? args.value(QStringLiteral("starred")).toBool() : entry->starred;
        if (!notebook.updateEntry(id, title, content, tags, starred)) { *isError = true; return QStringLiteral("更新条目失败"); }
        if (!saveBook(args, path, notebook, &error)) { *isError = true; return error; }
        return entryFull(*notebook.findEntry(id));
    }
    if (name == QLatin1String("delete_entry")) {
        DiaryNotebook notebook;
        if (!loadBook(args, path, &notebook, &error)) { *isError = true; return error; }
        if (!notebook.removeEntry(argString(args, QStringLiteral("id")))) { *isError = true; return QStringLiteral("删除条目失败"); }
        if (!saveBook(args, path, notebook, &error)) { *isError = true; return error; }
        QJsonObject result;
        result.insert(QStringLiteral("ok"), true);
        return result;
    }
    if (name == QLatin1String("search_entries")) {
        DiaryNotebook notebook;
        if (!loadBook(args, path, &notebook, &error)) { *isError = true; return error; }
        const QList<DiarySearchHit> hits = notebook.searchWithSnippets(argString(args, QStringLiteral("keyword")));
        QJsonArray array;
        for (const DiarySearchHit& hit : hits) {
            QJsonObject item;
            item.insert(QStringLiteral("id"), hit.id);
            item.insert(QStringLiteral("title"), hit.title);
            item.insert(QStringLiteral("snippet"), hit.snippet);
            item.insert(QStringLiteral("created"), hit.created.toString(Qt::ISODate));
            array.append(item);
        }
        QJsonObject result;
        result.insert(QStringLiteral("count"), array.size());
        result.insert(QStringLiteral("hits"), array);
        return result;
    }
    if (name == QLatin1String("list_tags")) {
        DiaryNotebook notebook;
        if (!loadBook(args, path, &notebook, &error)) { *isError = true; return error; }
        QJsonArray tags;
        for (const QString& tag : notebook.tagDefinitions) {
            QJsonObject item;
            item.insert(QStringLiteral("name"), tag);
            item.insert(QStringLiteral("count"), notebook.tagCount(tag));
            tags.append(item);
        }
        for (const DiaryEntry* entry : notebook.diaryEntries()) {
            for (const QString& tag : entry->tags) {
                if (notebook.tagDefinitions.contains(tag)) continue;
                bool exists = false;
                for (const QJsonValue& value : tags) {
                    if (value.toObject().value(QStringLiteral("name")).toString() == tag) { exists = true; break; }
                }
                if (exists) continue;
                QJsonObject item;
                item.insert(QStringLiteral("name"), tag);
                item.insert(QStringLiteral("count"), notebook.tagCount(tag));
                tags.append(item);
            }
        }
        QJsonObject result;
        result.insert(QStringLiteral("tags"), tags);
        return result;
    }
    if (name == QLatin1String("list_todos")) {
        DiaryNotebook notebook;
        if (!loadBook(args, path, &notebook, &error)) { *isError = true; return error; }
        QJsonArray todos;
        for (const DiaryTodoItem& todo : notebook.todos()) {
            QJsonObject item;
            item.insert(QStringLiteral("entryId"), todo.entryId);
            item.insert(QStringLiteral("entryTitle"), todo.entryTitle);
            item.insert(QStringLiteral("text"), todo.text);
            item.insert(QStringLiteral("done"), todo.done);
            item.insert(QStringLiteral("date"), todo.date.toString(QStringLiteral("yyyy-MM-dd")));
            todos.append(item);
        }
        QJsonObject result;
        result.insert(QStringLiteral("count"), todos.size());
        result.insert(QStringLiteral("todos"), todos);
        return result;
    }
    if (name == QLatin1String("stats")) {
        DiaryNotebook notebook;
        if (!loadBook(args, path, &notebook, &error)) { *isError = true; return error; }
        QJsonObject result;
        result.insert(QStringLiteral("entries"), notebook.diaryEntries().size());
        result.insert(QStringLiteral("documents"), notebook.documentEntries().size());
        result.insert(QStringLiteral("starred"), notebook.starredEntries().size());
        result.insert(QStringLiteral("deleted"), notebook.deletedCount());
        result.insert(QStringLiteral("words"), notebook.totalWordCount());
        result.insert(QStringLiteral("writingDays"), notebook.writingDays());
        result.insert(QStringLiteral("longestStreak"), notebook.longestStreak());
        return result;
    }
    if (name == QLatin1String("list_memos")) {
        DiaryNotebook notebook;
        if (!loadBook(args, path, &notebook, &error)) { *isError = true; return error; }
        QJsonArray memos;
        for (const DiaryMemo& memo : notebook.memos) {
            QJsonObject item;
            item.insert(QStringLiteral("id"), memo.id);
            item.insert(QStringLiteral("title"), memo.title);
            item.insert(QStringLiteral("content"), memo.content);
            item.insert(QStringLiteral("when"), memo.when.toString(QStringLiteral("yyyy-MM-dd HH:mm")));
            item.insert(QStringLiteral("repeat"), memo.repeat);
            item.insert(QStringLiteral("remindMinutes"), memo.remindMinutes);
            item.insert(QStringLiteral("enabled"), memo.enabled);
            item.insert(QStringLiteral("done"), memo.done);
            memos.append(item);
        }
        QJsonObject result;
        result.insert(QStringLiteral("count"), memos.size());
        result.insert(QStringLiteral("memos"), memos);
        return result;
    }
    if (name == QLatin1String("create_memo")) {
        DiaryNotebook notebook;
        if (!loadBook(args, path, &notebook, &error)) { *isError = true; return error; }
        QDateTime when = QDateTime::fromString(argString(args, QStringLiteral("when")), QStringLiteral("yyyy-MM-dd HH:mm"));
        if (!when.isValid()) when = QDateTime::currentDateTime();
        const int repeat = args.value(QStringLiteral("repeat")).toInt(0);
        const int remind = args.value(QStringLiteral("remindMinutes")).toInt(0);
        const QString id = notebook.addMemo(argString(args, QStringLiteral("title")),
                                            argString(args, QStringLiteral("content")), when, repeat, remind);
        if (!saveBook(args, path, notebook, &error)) { *isError = true; return error; }
        QJsonObject result;
        result.insert(QStringLiteral("id"), id);
        return result;
    }
    *isError = true;
    return QStringLiteral("未知工具：%1").arg(name);
}

QJsonObject makeResponse(const QJsonValue& id, const QJsonValue& result) {
    QJsonObject response;
    response.insert(QStringLiteral("jsonrpc"), QStringLiteral("2.0"));
    response.insert(QStringLiteral("id"), id);
    response.insert(QStringLiteral("result"), result);
    return response;
}

QJsonObject makeError(const QJsonValue& id, int code, const QString& message) {
    QJsonObject error;
    error.insert(QStringLiteral("code"), code);
    error.insert(QStringLiteral("message"), message);
    QJsonObject response;
    response.insert(QStringLiteral("jsonrpc"), QStringLiteral("2.0"));
    response.insert(QStringLiteral("id"), id);
    response.insert(QStringLiteral("error"), error);
    return response;
}

QJsonObject resourceContent() {
    const QString path = defaultPath();
    if (path.isEmpty()) return QJsonObject();
    DiaryNotebook notebook;
    QString error;
    if (!DiaryNotebook::loadFromFile(path, &notebook, &error)) return QJsonObject();
    QJsonObject result;
    result.insert(QStringLiteral("path"), path);
    result.insert(QStringLiteral("name"), notebook.name);
    QJsonArray entries;
    for (const DiaryEntry* entry : notebook.sortedDiaryEntries()) entries.append(entrySummary(*entry));
    result.insert(QStringLiteral("entries"), entries);
    return result;
}

QJsonObject handleRequest(const QJsonObject& request, bool* hasResponse) {
    *hasResponse = true;
    const QJsonValue id = request.value(QStringLiteral("id"));
    const QString method = request.value(QStringLiteral("method")).toString();
    const QJsonObject params = request.value(QStringLiteral("params")).toObject();
    if (request.value(QStringLiteral("jsonrpc")).toString() != QLatin1String("2.0") || method.isEmpty()) {
        return makeError(id, -32600, QStringLiteral("Invalid Request"));
    }
    if (!request.contains(QStringLiteral("id"))) {
        *hasResponse = false;
        return QJsonObject();
    }
    if (method == QLatin1String("initialize")) {
        QJsonObject result;
        result.insert(QStringLiteral("protocolVersion"),
                      params.value(QStringLiteral("protocolVersion")).toString(QStringLiteral("2024-11-05")));
        QJsonObject tools;
        tools.insert(QStringLiteral("listChanged"), false);
        QJsonObject resources;
        resources.insert(QStringLiteral("subscribe"), false);
        resources.insert(QStringLiteral("listChanged"), false);
        QJsonObject capabilities;
        capabilities.insert(QStringLiteral("tools"), tools);
        capabilities.insert(QStringLiteral("resources"), resources);
        QJsonObject serverInfo;
        serverInfo.insert(QStringLiteral("name"), QStringLiteral("eldiary-mcp"));
        serverInfo.insert(QStringLiteral("version"), QStringLiteral("1.1.0"));
        result.insert(QStringLiteral("capabilities"), capabilities);
        result.insert(QStringLiteral("serverInfo"), serverInfo);
        return makeResponse(id, result);
    }
    if (method == QLatin1String("ping")) return makeResponse(id, QJsonObject());
    if (method == QLatin1String("tools/list")) {
        QJsonObject result;
        result.insert(QStringLiteral("tools"), toolDefinitions());
        return makeResponse(id, result);
    }
    if (method == QLatin1String("tools/call")) {
        const QString name = params.value(QStringLiteral("name")).toString();
        const QJsonObject args = params.value(QStringLiteral("arguments")).toObject();
        bool isError = false;
        const QJsonValue value = handleTool(name, args, &isError);
        QJsonObject content;
        content.insert(QStringLiteral("type"), QStringLiteral("text"));
        if (value.isString()) {
            content.insert(QStringLiteral("text"), value.toString());
        } else {
            content.insert(QStringLiteral("text"),
                           QString::fromUtf8(QJsonDocument(value.toObject()).toJson(QJsonDocument::Compact)));
        }
        QJsonObject result;
        result.insert(QStringLiteral("content"), QJsonArray{content});
        result.insert(QStringLiteral("isError"), isError);
        return makeResponse(id, result);
    }
    if (method == QLatin1String("resources/list")) {
        QJsonObject result;
        QJsonArray resources;
        if (!defaultPath().isEmpty()) {
            QJsonObject resource;
            resource.insert(QStringLiteral("uri"), QStringLiteral("edf://local"));
            resource.insert(QStringLiteral("name"), QFileInfo(defaultPath()).fileName());
            resource.insert(QStringLiteral("mimeType"), QStringLiteral("application/json"));
            resources.append(resource);
        }
        result.insert(QStringLiteral("resources"), resources);
        return makeResponse(id, result);
    }
    if (method == QLatin1String("resources/read")) {
        const QString uri = params.value(QStringLiteral("uri")).toString();
        if (uri == QLatin1String("edf://local") && !defaultPath().isEmpty()) {
            const QJsonObject content = resourceContent();
            if (!content.isEmpty()) {
                QJsonObject item;
                item.insert(QStringLiteral("uri"), uri);
                item.insert(QStringLiteral("mimeType"), QStringLiteral("application/json"));
                item.insert(QStringLiteral("text"),
                            QString::fromUtf8(QJsonDocument(content).toJson(QJsonDocument::Compact)));
                QJsonObject result;
                result.insert(QStringLiteral("contents"), QJsonArray{item});
                return makeResponse(id, result);
            }
        }
        return makeError(id, -32002, QStringLiteral("Resource not found"));
    }
    return makeError(id, -32601, QStringLiteral("Method not found"));
}

void writeLine(const QJsonObject& object) {
    QByteArray data = QJsonDocument(object).toJson(QJsonDocument::Compact);
    data.append('\n');
    fwrite(data.constData(), 1, size_t(data.size()), stdout);
    fflush(stdout);
}

void processLine(const QByteArray& raw) {
    QByteArray line = raw;
    if (line.endsWith('\r')) line.chop(1);
    if (line.trimmed().isEmpty()) return;
    QJsonParseError parseError{};
    const QJsonDocument document = QJsonDocument::fromJson(line, &parseError);
    if (parseError.error != QJsonParseError::NoError || !document.isObject()) {
        writeLine(makeError(QJsonValue::Null, -32700, QStringLiteral("Parse error")));
        return;
    }
    bool hasResponse = true;
    const QJsonObject response = handleRequest(document.object(), &hasResponse);
    if (hasResponse) writeLine(response);
}

} // namespace

int main(int argc, char** argv) {
    QCoreApplication app(argc, argv);
#ifdef Q_OS_WIN
    _setmode(_fileno(stdin), _O_BINARY);
    _setmode(_fileno(stdout), _O_BINARY);
#endif
    QByteArray buffer;
    char ch = 0;
    while (true) {
        const size_t read = fread(&ch, 1, 1, stdin);
        if (read == 0) {
            if (!buffer.isEmpty()) processLine(buffer);
            break;
        }
        if (ch == '\n') {
            processLine(buffer);
            buffer.clear();
        } else if (buffer.size() < 8 * 1024 * 1024) {
            buffer.append(ch);
        }
    }
    return 0;
}
