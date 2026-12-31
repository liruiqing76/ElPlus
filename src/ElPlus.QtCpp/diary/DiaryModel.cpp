#include "DiaryModel.h"

#include <QFile>
#include <QJsonArray>
#include <QJsonDocument>
#include <QJsonObject>
#include <QRegularExpression>
#include <QSaveFile>
#include <QTextDocument>
#include <QUuid>

#include <algorithm>
#include <functional>

namespace {

const QString kFileHeader = QStringLiteral("ELDIARY-EDF 1");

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

} // namespace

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

    return notebook;
}

bool DiaryNotebook::loadFromFile(const QString& path, DiaryNotebook* out, QString* error) {
    QFile file(path);
    if (!file.open(QIODevice::ReadOnly)) {
        if (error) *error = QStringLiteral("无法读取日记本文件：%1").arg(file.errorString());
        return false;
    }
    const QByteArray data = file.readAll();
    file.close();
    return deserialize(QString::fromUtf8(data), out, error);
}

bool DiaryNotebook::saveToFile(const QString& path, QString* error) const {
    QSaveFile file(path);
    if (!file.open(QIODevice::WriteOnly)) {
        if (error) *error = QStringLiteral("无法写入日记本文件：%1").arg(file.errorString());
        return false;
    }
    const QByteArray data = serialize(*this).toUtf8();
    if (file.write(data) != data.size()) {
        if (error) *error = QStringLiteral("写入日记本文件失败：%1").arg(file.errorString());
        file.cancelWriting();
        return false;
    }
    if (!file.commit()) {
        if (error) *error = QStringLiteral("保存日记本文件失败：%1").arg(file.errorString());
        return false;
    }
    return true;
}

QString DiaryNotebook::serialize(const DiaryNotebook& notebook) {
    QJsonObject root;
    root.insert(QStringLiteral("version"), 1);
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
        QJsonArray entryTags;
        for (const QString& tag : entry.tags) entryTags.append(tag);
        item.insert(QStringLiteral("tags"), entryTags);
        item.insert(QStringLiteral("deleted"), entry.deleted);
        item.insert(QStringLiteral("starred"), entry.starred);
        item.insert(QStringLiteral("document"), entry.document);
        entriesArray.append(item);
    }
    root.insert(QStringLiteral("entries"), entriesArray);
    const QByteArray json = QJsonDocument(root).toJson(QJsonDocument::Indented);
    return kFileHeader + QStringLiteral("\n") + QString::fromUtf8(json);
}

bool DiaryNotebook::deserialize(const QString& text, DiaryNotebook* out, QString* error) {
    if (out == nullptr) return false;
    QString payload = text;
    if (payload.startsWith(kFileHeader)) {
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
        for (const QJsonValue& tag : item.value(QStringLiteral("tags")).toArray()) {
            const QString normalized = normalizeTag(tag.toString());
            if (!normalized.isEmpty() && !entry.tags.contains(normalized)) entry.tags.append(normalized);
        }
        entry.deleted = item.value(QStringLiteral("deleted")).toBool(false);
        entry.starred = item.value(QStringLiteral("starred")).toBool(false);
        entry.document = item.value(QStringLiteral("document")).toBool(false);
        notebook.entries.append(entry);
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

QList<const DiaryEntry*> DiaryNotebook::search(const QString& keyword) const {
    const QString trimmed = keyword.trimmed();
    if (trimmed.isEmpty()) return sortedDiaryEntries();
    const QStringList orGroups = trimmed.split(QLatin1Char('|'), Qt::SkipEmptyParts);
    QList<const DiaryEntry*> result;
    for (const DiaryEntry* entry : sortedDiaryEntries()) {
        const QString haystack = entry->title + QLatin1Char('\n') + plainText(entry->html)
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

int DiaryNotebook::wordCount(const QString& html) {
    const QString text = plainText(html);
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

QString DiaryNotebook::exportHtml() const {
    QString html = QStringLiteral("<!DOCTYPE html><html><head><meta charset=\"utf-8\"><title>%1</title></head><body>")
                       .arg(name.toHtmlEscaped());
    const QList<const DiaryEntry*> list = sortedDiaryEntries();
    for (const DiaryEntry* entry : list) {
        html += QStringLiteral("<h2>%1</h2><p>%2</p><hr/>")
                    .arg(entry->created.toString(QStringLiteral("yyyy-MM-dd HH:mm")),
                         entry->title.toHtmlEscaped());
        html += entry->html;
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
        text += plainText(entry->html);
        text += QStringLiteral("\n\n");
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
    const QString html = QStringLiteral("<!DOCTYPE html><html><head><meta charset=\"utf-8\"><title>%1</title></head><body><h1>%1</h1><p>%2</p>%3</body></html>")
                             .arg(entry->title.toHtmlEscaped(),
                                  entry->created.toString(QStringLiteral("yyyy-MM-dd HH:mm")),
                                  entry->html);
    file.write(html.toUtf8());
    if (!file.commit()) {
        if (error) *error = QStringLiteral("保存文件失败：%1").arg(file.errorString());
        return false;
    }
    return true;
}
