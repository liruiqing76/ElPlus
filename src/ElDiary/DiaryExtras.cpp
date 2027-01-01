#include "DiaryExtras.h"
#include "DiaryLunar.h"

#include <QFont>
#include <QHash>
#include <QPainter>
#include <QRegularExpression>

namespace DiaryUi {

namespace {

QString weekdayText(const QDate& date) {
    static const QStringList names = {QStringLiteral("星期一"), QStringLiteral("星期二"),
                                      QStringLiteral("星期三"), QStringLiteral("星期四"),
                                      QStringLiteral("星期五"), QStringLiteral("星期六"),
                                      QStringLiteral("星期日")};
    if (!date.isValid()) return QString();
    return names.at(date.dayOfWeek() - 1);
}

const QStringList& quoteList() {
    static const QStringList quotes = {
        QStringLiteral("生活的理想，就是为了理想的生活。"),
        QStringLiteral("路虽远，行则将至；事虽难，做则必成。"),
        QStringLiteral("把每一件简单的事做好就是不简单。"),
        QStringLiteral("种一棵树最好的时间是十年前，其次是现在。"),
        QStringLiteral("不必借光而行，你我亦是星辰。"),
        QStringLiteral("慢慢来，比较快。"),
        QStringLiteral("心之所向，素履以往。"),
        QStringLiteral("岁月不居，时节如流。"),
        QStringLiteral("保持热爱，奔赴山海。"),
        QStringLiteral("今天应做的事没有做，明天再早也是耽误了。"),
        QStringLiteral("星光不问赶路人，时光不负有心人。"),
        QStringLiteral("知不足而奋进，望远山而前行。"),
        QStringLiteral("生活不是等待风暴过去，而是学会在雨中起舞。"),
        QStringLiteral("所有的坚持，终将美好。"),
        QStringLiteral("认真做好当下的事，未来自有答案。"),
        QStringLiteral("读书不觉已春深，一寸光阴一寸金。"),
        QStringLiteral("往者不可谏，来者犹可追。"),
        QStringLiteral("山高路远，看世界，也找自己。"),
        QStringLiteral("不驰于空想，不骛于虚声。"),
        QStringLiteral("愿你历尽千帆，归来仍是少年。"),
    };
    return quotes;
}

QString builtInTemplateContent(int index) {
    switch (index) {
    case 1:
        return QStringLiteral("<h2>工作日志</h2><p><b>日期：</b>{{date}} {{weekday}} {{lunar}}</p>"
                              "<p><b>今日完成</b></p><ul><li> </li></ul>"
                              "<p><b>进行中</b></p><ul><li> </li></ul>"
                              "<p><b>明日计划</b></p><ul><li> </li></ul>");
    case 2:
        return QStringLiteral("<h2>旅行日记</h2><p><b>日期：</b>{{date}}</p><p><b>地点：</b></p>"
                              "<p><b>天气：</b>{{weather}}</p><p><b>同行：</b></p>"
                              "<p>今天的见闻：</p><p> </p>");
    case 3:
        return QStringLiteral("<h2>感恩日记</h2><p>{{date}} · {{quote}}</p>"
                              "<p>今天值得感谢的三件小事：</p><ol><li> </li><li> </li><li> </li></ol>");
    case 4:
        return QStringLiteral("<h2>学习笔记</h2><p><b>日期：</b>{{date}}</p><p><b>知识点</b></p><p> </p>"
                              "<p><b>疑问</b></p><p> </p><p><b>复盘</b></p><p> </p>");
    case 5:
        return QStringLiteral("<h2>周计划</h2><p><b>本周（{{date}} 起）目标</b></p>"
                              "<ul><li> </li><li> </li><li> </li></ul>"
                              "<p><b>每日安排</b></p><p>周一：</p><p>周二：</p><p>周三：</p>"
                              "<p>周四：</p><p>周五：</p><p>周末复盘：</p>");
    case 6:
        return QStringLiteral("<h2>读书笔记</h2><p><b>书名：</b></p><p><b>作者：</b></p>"
                              "<p><b>日期：</b>{{date}}</p><p><b>摘录</b></p><p> </p>"
                              "<p><b>读后感</b></p><p> </p>");
    case 7:
        return QStringLiteral("<h2>会议纪要</h2><p><b>日期：</b>{{date}}</p><p><b>参会人：</b></p>"
                              "<p><b>议题</b></p><p> </p><p><b>结论</b></p><p> </p>"
                              "<p><b>待办</b></p><ul><li> </li></ul>");
    case 8:
        return QStringLiteral("<h2>运动健身</h2><p><b>日期：</b>{{date}}</p>"
                              "<p><b>项目 / 时长</b></p><p> </p><p><b>身体感受</b></p><p> </p>");
    case 9:
        return QStringLiteral("<h2>心情记录</h2><p><b>日期：</b>{{date}} {{lunar}}</p>"
                              "<p><b>今日心情</b></p><p> </p><p><b>原因</b></p><p> </p>"
                              "<p><b>自我照顾</b></p><p> </p>");
    default:
        return QStringLiteral("<p>{{date}} {{weekday}}</p><p> </p>");
    }
}

} // namespace

QString DiaryPaperDef::description() const {
    if (kind == QLatin1String("lines")) return QStringLiteral("横线信笺纸，每 %1px 一条横线").arg(spacing);
    if (kind == QLatin1String("grid")) return QStringLiteral("方格稿纸，%1px 网格").arg(spacing);
    if (kind == QLatin1String("dots")) return QStringLiteral("点阵纸，%1px 点距").arg(spacing);
    if (kind == QLatin1String("letter")) return QStringLiteral("信纸，带横线与左侧装订线");
    return QStringLiteral("纯色纸张");
}

QList<DiaryTemplateDef> defaultTemplates() {
    static const QStringList names = {QStringLiteral("空白日记"), QStringLiteral("工作日志"),
                                      QStringLiteral("旅行日记"), QStringLiteral("感恩日记"),
                                      QStringLiteral("学习笔记"), QStringLiteral("周计划"),
                                      QStringLiteral("读书笔记"), QStringLiteral("会议纪要"),
                                      QStringLiteral("运动健身"), QStringLiteral("心情记录")};
    static const QStringList descs = {
        QStringLiteral("从一张白纸开始记录"), QStringLiteral("今日完成 / 进行中 / 明日计划"),
        QStringLiteral("地点、同行人与沿途见闻"), QStringLiteral("今天值得感谢的三件小事"),
        QStringLiteral("知识点、疑问与复盘"), QStringLiteral("本周目标 / 每日安排 / 周末复盘"),
        QStringLiteral("书名、作者、摘录与读后感"), QStringLiteral("参会人、议题、结论与待办"),
        QStringLiteral("运动项目、时长与身体感受"), QStringLiteral("今日心情、原因与自我照顾")};
    QList<DiaryTemplateDef> result;
    for (int i = 0; i < names.size(); ++i) {
        DiaryTemplateDef def;
        def.name = names.at(i);
        def.description = descs.at(i);
        def.content = builtInTemplateContent(i);
        def.builtIn = true;
        result.append(def);
    }
    return result;
}

QList<DiaryPaperDef> defaultPapers() {
    QList<DiaryPaperDef> result;
    auto add = [&](const QString& name, const QString& kind, const QString& base,
                   const QString& line, int spacing) {
        DiaryPaperDef paper;
        paper.name = name;
        paper.kind = kind;
        paper.baseColor = base;
        paper.lineColor = line;
        paper.spacing = spacing;
        paper.builtIn = true;
        result.append(paper);
    };
    add(QStringLiteral("白色"), QStringLiteral("plain"), QStringLiteral("#FFFFFF"),
        QStringLiteral("#E5E7EB"), 28);
    add(QStringLiteral("护眼暖纸"), QStringLiteral("plain"), QStringLiteral("#FDF6E3"),
        QStringLiteral("#E8D9B5"), 28);
    add(QStringLiteral("横线纸"), QStringLiteral("lines"), QStringLiteral("#FFFDF8"),
        QStringLiteral("#D6E0EA"), 30);
    add(QStringLiteral("方格纸"), QStringLiteral("grid"), QStringLiteral("#FFFFFF"),
        QStringLiteral("#DCE6F0"), 24);
    add(QStringLiteral("点阵纸"), QStringLiteral("dots"), QStringLiteral("#FCFCFA"),
        QStringLiteral("#C3CED9"), 24);
    add(QStringLiteral("信纸"), QStringLiteral("letter"), QStringLiteral("#FFFCF5"),
        QStringLiteral("#E2D9C8"), 30);
    return result;
}

QList<DiaryStyleDef> defaultStyles() {
    QList<DiaryStyleDef> result;
    auto add = [&](const QString& name, int level, double scale, bool bold, bool italic,
                   int alignment, bool quote, bool code) {
        DiaryStyleDef style;
        style.name = name;
        style.headingLevel = level;
        style.fontScale = scale;
        style.bold = bold;
        style.italic = italic;
        style.alignment = alignment;
        style.quote = quote;
        style.code = code;
        style.lineHeight = level > 0 ? 125.0 : 135.0;
        style.builtIn = true;
        result.append(style);
    };
    add(QStringLiteral("正文"), 0, 1.0, false, false, 0, false, false);
    add(QStringLiteral("标题 1"), 1, 1.6, true, false, 0, false, false);
    add(QStringLiteral("标题 2"), 2, 1.36, true, false, 0, false, false);
    add(QStringLiteral("标题 3"), 3, 1.2, true, false, 0, false, false);
    add(QStringLiteral("标题 4"), 4, 1.08, true, false, 0, false, false);
    add(QStringLiteral("引用"), 0, 1.0, false, true, 0, true, false);
    add(QStringLiteral("代码块"), 0, 0.94, false, false, 0, false, true);
    return result;
}

QStringList defaultToolbarCommands() {
    return {QStringLiteral("format.fontIncrease"), QStringLiteral("format.fontDecrease"),
            QStringLiteral("insert.image"), QStringLiteral("insert.symbol"),
            QStringLiteral("insert.todo"), QStringLiteral("edit.cut"),
            QStringLiteral("edit.copy"), QStringLiteral("edit.paste"),
            QStringLiteral("edit.undo"), QStringLiteral("edit.redo"),
            QStringLiteral("format.bold"), QStringLiteral("format.italic"),
            QStringLiteral("format.underline"), QStringLiteral("format.strike"),
            QStringLiteral("format.alignLeft"), QStringLiteral("format.alignCenter"),
            QStringLiteral("format.alignRight"), QStringLiteral("format.ul"),
            QStringLiteral("format.ol"), QStringLiteral("format.quote"),
            QStringLiteral("format.code"), QStringLiteral("format.color"),
            QStringLiteral("format.highlight"), QStringLiteral("format.painter"),
            QStringLiteral("format.toSimplified"), QStringLiteral("format.toTraditional"),
            QStringLiteral("format.clear")};
}

QList<QPair<QString, QString>> allToolbarCommands() {
    return {
        {QStringLiteral("edit.undo"), QStringLiteral("撤销")},
        {QStringLiteral("edit.redo"), QStringLiteral("重做")},
        {QStringLiteral("edit.cut"), QStringLiteral("剪切")},
        {QStringLiteral("edit.copy"), QStringLiteral("复制")},
        {QStringLiteral("edit.paste"), QStringLiteral("粘贴")},
        {QStringLiteral("edit.pastePlain"), QStringLiteral("纯文本")},
        {QStringLiteral("format.bold"), QStringLiteral("B")},
        {QStringLiteral("format.italic"), QStringLiteral("I")},
        {QStringLiteral("format.underline"), QStringLiteral("U")},
        {QStringLiteral("format.strike"), QStringLiteral("S")},
        {QStringLiteral("format.h1"), QStringLiteral("H1")},
        {QStringLiteral("format.h2"), QStringLiteral("H2")},
        {QStringLiteral("format.h3"), QStringLiteral("H3")},
        {QStringLiteral("format.h4"), QStringLiteral("H4")},
        {QStringLiteral("format.body"), QStringLiteral("正文")},
        {QStringLiteral("format.quote"), QStringLiteral("引用")},
        {QStringLiteral("format.code"), QStringLiteral("代码")},
        {QStringLiteral("format.alignLeft"), QStringLiteral("左")},
        {QStringLiteral("format.alignCenter"), QStringLiteral("中")},
        {QStringLiteral("format.alignRight"), QStringLiteral("右")},
        {QStringLiteral("format.ul"), QStringLiteral("• 列表")},
        {QStringLiteral("format.ol"), QStringLiteral("1. 列表")},
        {QStringLiteral("format.font"), QStringLiteral("字体")},
        {QStringLiteral("format.fontIncrease"), QStringLiteral("A+")},
        {QStringLiteral("format.fontDecrease"), QStringLiteral("A-")},
        {QStringLiteral("format.color"), QStringLiteral("颜色")},
        {QStringLiteral("format.highlight"), QStringLiteral("高亮")},
        {QStringLiteral("format.painter"), QStringLiteral("格式刷")},
        {QStringLiteral("format.toSimplified"), QStringLiteral("繁→简")},
        {QStringLiteral("format.toTraditional"), QStringLiteral("简→繁")},
        {QStringLiteral("format.clear"), QStringLiteral("清除")},
        {QStringLiteral("insert.link"), QStringLiteral("链接")},
        {QStringLiteral("insert.image"), QStringLiteral("图片")},
        {QStringLiteral("insert.symbol"), QStringLiteral("表情")},
        {QStringLiteral("insert.todo"), QStringLiteral("待办")},
        {QStringLiteral("insert.table"), QStringLiteral("表格")},
        {QStringLiteral("insert.date"), QStringLiteral("日期")},
        {QStringLiteral("insert.lunarDate"), QStringLiteral("农历")},
    };
}

QStringList fontFamilyPresets() {
    return {QStringLiteral("微软雅黑"), QStringLiteral("宋体"), QStringLiteral("黑体"),
            QStringLiteral("楷体"), QStringLiteral("仿宋"), QStringLiteral("等线"),
            QStringLiteral("Arial"), QStringLiteral("Times New Roman"),
            QStringLiteral("Consolas"), QStringLiteral("Courier New")};
}

QString fontFamilyDisplayName(const QString& family) {
    const QString trimmed = family.trimmed();
    const QString lower = trimmed.toLower();
    if (lower == QLatin1String("microsoft yahei ui") || lower == QLatin1String("microsoft yahei")
        || lower == QLatin1String("microsoft yahei ui light") || trimmed == QStringLiteral("微软雅黑")) {
        return QStringLiteral("微软雅黑");
    }
    if (lower == QLatin1String("simsun") || trimmed == QStringLiteral("宋体")) return QStringLiteral("宋体");
    if (lower == QLatin1String("simhei") || trimmed == QStringLiteral("黑体")) return QStringLiteral("黑体");
    if (lower == QLatin1String("kaiti") || lower == QLatin1String("kaiti_gb2312") || trimmed == QStringLiteral("楷体")) {
        return QStringLiteral("楷体");
    }
    if (lower == QLatin1String("fangsong") || trimmed == QStringLiteral("仿宋")) return QStringLiteral("仿宋");
    if (lower == QLatin1String("dengxian") || trimmed == QStringLiteral("等线")) return QStringLiteral("等线");
    return trimmed;
}

QStringList fontFamilyResolve(const QString& displayName) {
    const QString name = fontFamilyDisplayName(displayName);
    if (name == QStringLiteral("微软雅黑")) {
        return {QStringLiteral("Microsoft YaHei UI"), QStringLiteral("Microsoft YaHei"), QStringLiteral("微软雅黑")};
    }
    if (name == QStringLiteral("宋体")) return {QStringLiteral("SimSun"), QStringLiteral("宋体")};
    if (name == QStringLiteral("黑体")) return {QStringLiteral("SimHei"), QStringLiteral("黑体")};
    if (name == QStringLiteral("楷体")) return {QStringLiteral("KaiTi"), QStringLiteral("楷体")};
    if (name == QStringLiteral("仿宋")) return {QStringLiteral("FangSong"), QStringLiteral("仿宋")};
    if (name == QStringLiteral("等线")) return {QStringLiteral("DengXian"), QStringLiteral("等线")};
    return {displayName.trimmed()};
}

QStringList fontSizePresetNames() {
    return {QStringLiteral("初号"), QStringLiteral("小初"), QStringLiteral("一号"), QStringLiteral("小一"),
            QStringLiteral("二号"), QStringLiteral("小二"), QStringLiteral("三号"), QStringLiteral("小三"),
            QStringLiteral("四号"), QStringLiteral("小四"), QStringLiteral("五号"), QStringLiteral("小五"),
            QStringLiteral("六号"), QStringLiteral("小六"), QStringLiteral("七号"), QStringLiteral("八号")};
}

double fontSizePresetPoints(const QString& presetName) {
    static const QList<QPair<QString, double>> presets = {
        {QStringLiteral("初号"), 42.0}, {QStringLiteral("小初"), 36.0},
        {QStringLiteral("一号"), 26.0}, {QStringLiteral("小一"), 24.0},
        {QStringLiteral("二号"), 22.0}, {QStringLiteral("小二"), 18.0},
        {QStringLiteral("三号"), 16.0}, {QStringLiteral("小三"), 15.0},
        {QStringLiteral("四号"), 14.0}, {QStringLiteral("小四"), 12.0},
        {QStringLiteral("五号"), 10.5}, {QStringLiteral("小五"), 9.0},
        {QStringLiteral("六号"), 7.5}, {QStringLiteral("小六"), 6.5},
        {QStringLiteral("七号"), 5.5}, {QStringLiteral("八号"), 5.0},
    };
    for (const auto& item : presets) {
        if (item.first == presetName.trimmed()) return item.second;
    }
    return 0.0;
}

QString fontSizePresetNameForPoints(double points) {
    static const QList<QPair<QString, double>> presets = {
        {QStringLiteral("初号"), 42.0}, {QStringLiteral("小初"), 36.0},
        {QStringLiteral("一号"), 26.0}, {QStringLiteral("小一"), 24.0},
        {QStringLiteral("二号"), 22.0}, {QStringLiteral("小二"), 18.0},
        {QStringLiteral("三号"), 16.0}, {QStringLiteral("小三"), 15.0},
        {QStringLiteral("四号"), 14.0}, {QStringLiteral("小四"), 12.0},
        {QStringLiteral("五号"), 10.5}, {QStringLiteral("小五"), 9.0},
        {QStringLiteral("六号"), 7.5}, {QStringLiteral("小六"), 6.5},
        {QStringLiteral("七号"), 5.5}, {QStringLiteral("八号"), 5.0},
    };
    QString best = QStringLiteral("小四");
    double bestDiff = 1e9;
    for (const auto& item : presets) {
        const double diff = qAbs(item.second - points);
        if (diff < bestDiff) {
            bestDiff = diff;
            best = item.first;
        }
    }
    return best;
}

QString toolbarCommandLabel(const QString& command) {
    for (const auto& item : allToolbarCommands()) {
        if (item.first == command) return item.second;
    }
    return command;
}

QStringList styleNames(const QList<DiaryStyleDef>& styles) {
    QStringList names;
    for (const DiaryStyleDef& style : styles) names.append(style.name);
    return names;
}

const DiaryStyleDef* findStyle(const QList<DiaryStyleDef>& styles, const QString& name) {
    for (const DiaryStyleDef& style : styles) {
        if (style.name == name) return &style;
    }
    return nullptr;
}

const DiaryTemplateDef* findTemplate(const QList<DiaryTemplateDef>& templates, const QString& name) {
    for (const DiaryTemplateDef& def : templates) {
        if (def.name == name) return &def;
    }
    return nullptr;
}

const DiaryPaperDef* findPaper(const QList<DiaryPaperDef>& papers, const QString& name) {
    for (const DiaryPaperDef& paper : papers) {
        if (paper.name == name) return &paper;
    }
    return nullptr;
}

QString quoteForDate(const QDate& date) {
    const QDate use = date.isValid() ? date : QDate::currentDate();
    const int index = int(use.toJulianDay() % quoteList().size());
    return quoteList().at((index + quoteList().size()) % quoteList().size());
}

QString expandTemplateMacros(const QString& text, const DiaryTemplateContext& context) {
    const QDate date = context.date.isValid() ? context.date : QDate::currentDate();
    const QDateTime now = context.now.isValid() ? context.now : QDateTime(date, QTime::currentTime());
    const QDate lunarDate = date;
    const DiaryLunar::Date lunar = DiaryLunar::fromSolar(lunarDate);
    const QString weather = context.weather.isEmpty() ? QStringLiteral("晴") : context.weather;
    QHash<QString, QString> values;
    values.insert(QStringLiteral("date"), date.toString(QStringLiteral("yyyy-MM-dd")));
    values.insert(QStringLiteral("time"), now.time().toString(QStringLiteral("HH:mm")));
    values.insert(QStringLiteral("datetime"), now.toString(QStringLiteral("yyyy-MM-dd HH:mm")));
    values.insert(QStringLiteral("year"), QString::number(date.year()));
    values.insert(QStringLiteral("month"), date.toString(QStringLiteral("MM")));
    values.insert(QStringLiteral("day"), date.toString(QStringLiteral("dd")));
    values.insert(QStringLiteral("weekday"), weekdayText(date));
    values.insert(QStringLiteral("lunar"), DiaryLunar::fullText(lunarDate));
    values.insert(QStringLiteral("lunarDate"), DiaryLunar::dateText(lunarDate));
    values.insert(QStringLiteral("ganzhi"), lunar.year != 0 ? DiaryLunar::ganzhiYear(lunar.year) : QString());
    values.insert(QStringLiteral("zodiac"), lunar.year != 0 ? DiaryLunar::zodiac(lunar.year) : QString());
    values.insert(QStringLiteral("notebook"), context.notebookName);
    values.insert(QStringLiteral("title"), context.title);
    values.insert(QStringLiteral("tags"), context.tags);
    values.insert(QStringLiteral("weather"), weather);
    values.insert(QStringLiteral("quote"), quoteForDate(date));
    // 中文别名
    values.insert(QStringLiteral("日期"), values.value(QStringLiteral("date")));
    values.insert(QStringLiteral("时间"), values.value(QStringLiteral("time")));
    values.insert(QStringLiteral("星期"), values.value(QStringLiteral("weekday")));
    values.insert(QStringLiteral("农历"), values.value(QStringLiteral("lunar")));
    values.insert(QStringLiteral("日记本名称"), context.notebookName);
    values.insert(QStringLiteral("标题"), context.title);
    values.insert(QStringLiteral("标签名"), context.tags);
    values.insert(QStringLiteral("天气"), weather);
    values.insert(QStringLiteral("每日一句"), values.value(QStringLiteral("quote")));

    static const QRegularExpression macro(QStringLiteral("\\{\\{\\s*([A-Za-z0-9_\\x{4e00}-\\x{9fa5}]+)\\s*\\}\\}"));
    QString result;
    result.reserve(text.size());
    int last = 0;
    QRegularExpressionMatchIterator it = macro.globalMatch(text);
    while (it.hasNext()) {
        const QRegularExpressionMatch match = it.next();
        result += text.mid(last, match.capturedStart() - last);
        const QString key = match.captured(1);
        if (values.contains(key)) result += values.value(key);
        else result += match.captured(0);
        last = match.capturedEnd();
    }
    result += text.mid(last);
    return result;
}

QColor paperBaseColor(const DiaryPaperDef& paper) {
    const QColor color(paper.baseColor);
    return color.isValid() ? color : QColor(255, 255, 255);
}

QPixmap renderPaperTile(const DiaryPaperDef& paper, int tileSize) {
    const QColor base = paperBaseColor(paper);
    const QColor line(paper.lineColor);
    if (paper.kind == QLatin1String("plain")) {
        QPixmap pixmap(4, 4);
        pixmap.fill(base);
        return pixmap;
    }
    const int spacing = qBound(8, paper.spacing, 64);
    const int size = tileSize > 0 ? tileSize : spacing;
    QPixmap pixmap(size, size);
    pixmap.fill(base);
    QPainter painter(&pixmap);
    painter.setRenderHint(QPainter::Antialiasing, true);
    if (paper.kind == QLatin1String("dots")) {
        painter.setPen(Qt::NoPen);
        painter.setBrush(line.isValid() ? line : QColor(0xC3, 0xCE, 0xD9));
        painter.drawEllipse(QPointF(size / 2.0, size / 2.0), 1.1, 1.1);
    } else if (paper.kind == QLatin1String("grid")) {
        painter.setPen(QPen(line.isValid() ? line : QColor(0xDC, 0xE6, 0xF0), 1.0));
        painter.drawLine(QPointF(0, size - 0.5), QPointF(size, size - 0.5));
        painter.drawLine(QPointF(size - 0.5, 0), QPointF(size - 0.5, size));
    } else {
        painter.setPen(QPen(line.isValid() ? line : QColor(0xD6, 0xE0, 0xEA), 1.0));
        painter.drawLine(QPointF(0, size - 0.5), QPointF(size, size - 0.5));
        if (paper.kind == QLatin1String("letter")) {
            painter.setPen(QPen(QColor(0xD9, 0x8C, 0x8C), 1.0));
            painter.drawLine(QPointF(size - 0.5, 0), QPointF(size - 0.5, size));
        }
    }
    painter.end();
    return pixmap;
}

} // namespace DiaryUi
