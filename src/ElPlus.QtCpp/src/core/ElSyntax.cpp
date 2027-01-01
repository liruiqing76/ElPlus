#include "ElPlus/ElSyntax.h"

#include <QSet>

namespace ElPlus {
namespace {

bool isIdentStart(QChar ch) {
    return ch.isLetter() || ch == QLatin1Char('_') || ch == QLatin1Char('$');
}

bool isIdentChar(QChar ch) {
    return ch.isLetterOrNumber() || ch == QLatin1Char('_') || ch == QLatin1Char('$');
}

QSet<QString> wordSet(const char* text) {
    QSet<QString> result;
    for (const QString& word : QString::fromLatin1(text).split(QLatin1Char(' '), Qt::SkipEmptyParts)) {
        result.insert(word);
    }
    return result;
}

const QSet<QString>& keywordsFor(const QString& language) {
    static const QSet<QString> cpp = wordSet(
        "alignas alignof and and_eq asm auto bitand bitor bool break case catch char char8_t char16_t "
        "char32_t class compl concept const consteval constexpr constinit const_cast continue co_await "
        "co_return co_yield decltype default delete do double dynamic_cast else enum explicit export extern "
        "false float for friend goto if inline int long mutable namespace new noexcept not not_eq nullptr "
        "operator or or_eq private protected public register reinterpret_cast requires return short signed "
        "sizeof static static_assert static_cast struct switch template this thread_local throw true try "
        "typedef typeid typename union unsigned using virtual void volatile wchar_t while xor xor_eq");
    static const QSet<QString> csharp = wordSet(
        "abstract as base bool break byte case catch char checked class const continue decimal default "
        "delegate do double else enum event explicit extern false finally fixed float for foreach goto if "
        "implicit in int interface internal is lock long namespace new null object operator out override "
        "params private protected public readonly ref return sbyte sealed short sizeof stackalloc static "
        "string struct switch this throw true try typeof uint ulong unchecked unsafe ushort using virtual "
        "void volatile while var async await record init get set yield nameof");
    static const QSet<QString> java = wordSet(
        "abstract assert boolean break byte case catch char class const continue default do double else enum "
        "extends final finally float for goto if implements import instanceof int interface long native new "
        "package private protected public return short static strictfp super switch synchronized this throw "
        "throws transient try void volatile while true false null var record");
    static const QSet<QString> javascript = wordSet(
        "async await break case catch class const continue debugger default delete do else enum export extends "
        "false finally for from function get if implements import in instanceof interface let new null of "
        "private protected public readonly return set static super switch this throw true try type typeof "
        "undefined var void while with yield as namespace declare abstract any boolean number string never "
        "unknown keyof infer is");
    static const QSet<QString> typescript = javascript;
    static const QSet<QString> python = wordSet(
        "False None True and as assert async await break class continue def del elif else except finally for "
        "from global if import in is lambda nonlocal not or pass raise return try while with yield match case");
    static const QSet<QString> rust = wordSet(
        "as async await break const continue crate dyn else enum extern false fn for if impl in let loop match "
        "mod move mut pub ref return self Self static struct super trait true type unsafe use where while");
    static const QSet<QString> go = wordSet(
        "break case chan const continue default defer else fallthrough for func go goto if import interface map "
        "package range return select struct switch type var true false nil iota");
    static const QSet<QString> sql = wordSet(
        "select from where insert update delete create drop alter table index view join left right inner outer "
        "full on as and or not null is in like between group by order having limit offset union all distinct "
        "into values set primary key foreign references default unique check constraint case when then else end "
        "exists count sum avg min max desc asc if begin commit rollback transaction trigger procedure function "
        "integer int varchar char text date datetime timestamp decimal numeric boolean");
    static const QSet<QString> bash = wordSet(
        "if then else elif fi for while until do done case esac function in select time coproc return exit "
        "export local readonly declare typeset unset shift source alias unalias echo cd pwd test true false "
        "set trap break continue");
    static const QSet<QString> html = wordSet(
        "html head body div span p a img script style link meta title h1 h2 h3 h4 h5 h6 ul ol li table tr td "
        "th thead tbody tfoot form input button select option textarea label section article header footer nav "
        "main aside pre code blockquote br hr strong em b i u small class id src href alt type value name "
        "placeholder disabled checked readonly onclick onchange style template canvas svg xml doctype");
    static const QSet<QString> css = wordSet(
        "color background background-color margin padding border font font-size font-family font-weight display "
        "position top left right bottom width height max-width min-width flex flex-direction justify-content "
        "align-items grid gap overflow z-index opacity transform transition cursor content line-height "
        "text-align white-space box-shadow border-radius");
    static const QSet<QString> json = wordSet("true false null");
    static const QSet<QString> generic = wordSet(
        "if else for while return function class const let var def import from public private static void int "
        "string bool true false null");

    if (language == QLatin1String("cpp")) return cpp;
    if (language == QLatin1String("csharp")) return csharp;
    if (language == QLatin1String("java")) return java;
    if (language == QLatin1String("javascript")) return javascript;
    if (language == QLatin1String("typescript")) return typescript;
    if (language == QLatin1String("python")) return python;
    if (language == QLatin1String("rust")) return rust;
    if (language == QLatin1String("go")) return go;
    if (language == QLatin1String("sql")) return sql;
    if (language == QLatin1String("bash")) return bash;
    if (language == QLatin1String("html")) return html;
    if (language == QLatin1String("css")) return css;
    if (language == QLatin1String("json")) return json;
    return generic;
}

const QSet<QString>& typesFor(const QString& language) {
    static const QSet<QString> cpp = wordSet(
        "std string wstring QString QByteArray QStringList QVector QList QMap QSet QHash QPair QSize QRect "
        "QPoint QColor QFont QImage QDate QTime QDateTime QObject QWidget QVariant size_t ptrdiff_t int8_t "
        "int16_t int32_t int64_t uint8_t uint16_t uint32_t uint64_t vector map set list array deque pair tuple");
    static const QSet<QString> csharp = wordSet(
        "string bool byte sbyte short ushort int uint long ulong float double decimal char object void var dynamic");
    static const QSet<QString> java = wordSet(
        "boolean byte short int long float double char void String Object Integer List Map Set ArrayList HashMap");
    static const QSet<QString> javascript = wordSet(
        "string number boolean any void unknown never object Array Promise Map Set Date RegExp console JSON Math");
    static const QSet<QString> python = wordSet(
        "int float str bool list dict set tuple bytes object range len print type None");
    static const QSet<QString> rust = wordSet(
        "i8 i16 i32 i64 i128 u8 u16 u32 u64 u128 f32 f64 usize isize bool char str String Vec Option Result Box");
    static const QSet<QString> go = wordSet(
        "bool byte complex64 complex128 error float32 float64 int int8 int16 int32 int64 rune string uint uint8 "
        "uint16 uint32 uint64 uintptr");
    static const QSet<QString> sql = wordSet(
        "int integer varchar char text date datetime timestamp decimal numeric boolean float double");
    static const QSet<QString> generic = wordSet("int float double char bool string void");

    if (language == QLatin1String("cpp")) return cpp;
    if (language == QLatin1String("csharp")) return csharp;
    if (language == QLatin1String("java")) return java;
    if (language == QLatin1String("javascript") || language == QLatin1String("typescript")) return javascript;
    if (language == QLatin1String("python")) return python;
    if (language == QLatin1String("rust")) return rust;
    if (language == QLatin1String("go")) return go;
    if (language == QLatin1String("sql")) return sql;
    return generic;
}

bool isCStyle(const QString& lang) {
    return lang == QLatin1String("cpp") || lang == QLatin1String("csharp") || lang == QLatin1String("java")
        || lang == QLatin1String("javascript") || lang == QLatin1String("typescript")
        || lang == QLatin1String("rust") || lang == QLatin1String("go") || lang == QLatin1String("css")
        || lang == QLatin1String("generic");
}

bool isHashComment(const QString& lang) {
    return lang == QLatin1String("python") || lang == QLatin1String("bash");
}

QString scanQuoted(const QString& line, int start, QChar quote, bool doubledEscape) {
    int i = start + 1;
    while (i < line.size()) {
        const QChar ch = line.at(i);
        if (ch == QLatin1Char('\\') && i + 1 < line.size()) {
            i += 2;
            continue;
        }
        if (doubledEscape && ch == quote && i + 1 < line.size() && line.at(i + 1) == quote) {
            i += 2;
            continue;
        }
        if (ch == quote) {
            ++i;
            break;
        }
        ++i;
    }
    return line.mid(start, i - start);
}

int findUnescaped(const QString& line, int from, const QString& delimiter) {
    if (delimiter.isEmpty()) return -1;
    int i = from;
    while (i + delimiter.size() <= line.size()) {
        if (line.at(i) == QLatin1Char('\\') && delimiter != QLatin1String("*/")
            && delimiter != QLatin1String("-->")) {
            i += 2;
            continue;
        }
        if (line.mid(i, delimiter.size()) == delimiter) return i;
        ++i;
    }
    return -1;
}

void addToken(QList<ElSyntaxToken>& tokens, int start, int length, ElSyntaxKind kind) {
    if (length <= 0) return;
    tokens.append(ElSyntaxToken{start, length, kind});
}

} // namespace

QString elSyntaxNormalizeLanguage(const QString& language) {
    const QString lang = language.trimmed().toLower();
    if (lang.isEmpty()) return QString();
    if (lang == QLatin1String("generic") || lang == QLatin1String("plain") || lang == QLatin1String("text")) {
        return QStringLiteral("generic");
    }
    if (lang == QLatin1String("c") || lang == QLatin1String("cpp") || lang == QLatin1String("c++")
        || lang == QLatin1String("cc") || lang == QLatin1String("cxx") || lang == QLatin1String("h")
        || lang == QLatin1String("hpp") || lang == QLatin1String("hxx") || lang == QLatin1String("objc")) {
        return QStringLiteral("cpp");
    }
    if (lang == QLatin1String("cs") || lang == QLatin1String("c#") || lang == QLatin1String("csharp")) {
        return QStringLiteral("csharp");
    }
    if (lang == QLatin1String("java") || lang == QLatin1String("kt") || lang == QLatin1String("kotlin")) {
        return QStringLiteral("java");
    }
    if (lang == QLatin1String("js") || lang == QLatin1String("jsx") || lang == QLatin1String("mjs")
        || lang == QLatin1String("javascript")) {
        return QStringLiteral("javascript");
    }
    if (lang == QLatin1String("ts") || lang == QLatin1String("tsx") || lang == QLatin1String("typescript")) {
        return QStringLiteral("typescript");
    }
    if (lang == QLatin1String("py") || lang == QLatin1String("python") || lang == QLatin1String("python3")) {
        return QStringLiteral("python");
    }
    if (lang == QLatin1String("rs") || lang == QLatin1String("rust")) return QStringLiteral("rust");
    if (lang == QLatin1String("go") || lang == QLatin1String("golang")) return QStringLiteral("go");
    if (lang == QLatin1String("sql") || lang == QLatin1String("mysql") || lang == QLatin1String("sqlite")
        || lang == QLatin1String("postgres") || lang == QLatin1String("postgresql")) {
        return QStringLiteral("sql");
    }
    if (lang == QLatin1String("sh") || lang == QLatin1String("bash") || lang == QLatin1String("shell")
        || lang == QLatin1String("zsh")) {
        return QStringLiteral("bash");
    }
    if (lang == QLatin1String("html") || lang == QLatin1String("htm") || lang == QLatin1String("xml")
        || lang == QLatin1String("svg") || lang == QLatin1String("vue")) {
        return QStringLiteral("html");
    }
    if (lang == QLatin1String("css") || lang == QLatin1String("scss") || lang == QLatin1String("less")) {
        return QStringLiteral("css");
    }
    if (lang == QLatin1String("json") || lang == QLatin1String("jsonc")) return QStringLiteral("json");
    return QString();
}

QStringList elSyntaxLanguages() {
    return {QStringLiteral("generic"), QStringLiteral("cpp"), QStringLiteral("csharp"), QStringLiteral("java"),
            QStringLiteral("javascript"), QStringLiteral("typescript"), QStringLiteral("python"),
            QStringLiteral("rust"), QStringLiteral("go"), QStringLiteral("sql"), QStringLiteral("bash"),
            QStringLiteral("html"), QStringLiteral("css"), QStringLiteral("json")};
}

QString elSyntaxDetectLanguage(const QString& code) {
    const QStringList lines = code.split(QLatin1Char('\n'));
    for (const QString& raw : lines) {
        const QString line = raw.trimmed();
        if (line.isEmpty()) continue;
        const QString lower = line.toLower();
        if (line.startsWith(QStringLiteral("#!"))) {
            if (lower.contains(QStringLiteral("python"))) return QStringLiteral("python");
            if (lower.contains(QStringLiteral("bash")) || lower.contains(QStringLiteral("sh"))) return QStringLiteral("bash");
            continue;
        }
        if (line.startsWith(QStringLiteral("#include")) || line.startsWith(QStringLiteral("#pragma"))
            || line.startsWith(QStringLiteral("#define"))) return QStringLiteral("cpp");
        if (line.startsWith(QStringLiteral("<?xml")) || line.startsWith(QStringLiteral("<!DOCTYPE"))
            || line.startsWith(QStringLiteral("<html")) || line.startsWith(QStringLiteral("<div"))
            || line.startsWith(QStringLiteral("<span")) || line.startsWith(QStringLiteral("<template"))) {
            return QStringLiteral("html");
        }
        static const QStringList sqlStart = {QStringLiteral("select "), QStringLiteral("insert "),
            QStringLiteral("update "), QStringLiteral("delete "), QStringLiteral("create "),
            QStringLiteral("alter "), QStringLiteral("drop ")};
        for (const QString& start : sqlStart) {
            if (lower.startsWith(start)) return QStringLiteral("sql");
        }
        if (line.startsWith(QStringLiteral("def ")) || line.startsWith(QStringLiteral("async def "))
            || (line.startsWith(QStringLiteral("class ")) && line.endsWith(QLatin1Char(':')))
            || (line.startsWith(QStringLiteral("from ")) && lower.contains(QStringLiteral(" import ")))
            || (line.startsWith(QStringLiteral("import ")) && !line.contains(QLatin1Char(';')))
            || lower.contains(QStringLiteral("print(")) || line.startsWith(QStringLiteral("if __name__"))) {
            return QStringLiteral("python");
        }
        if (line.startsWith(QStringLiteral("package ")) || line.startsWith(QStringLiteral("func "))
            || lower.contains(QStringLiteral("fmt.")) || lower.contains(QStringLiteral(":="))) {
            return QStringLiteral("go");
        }
        if (line.startsWith(QStringLiteral("fn ")) || line.startsWith(QStringLiteral("pub fn "))
            || line.startsWith(QStringLiteral("impl ")) || line.startsWith(QStringLiteral("use std::"))
            || lower.contains(QStringLiteral("let mut ")) || lower.contains(QStringLiteral("println!"))) {
            return QStringLiteral("rust");
        }
        if (lower.contains(QStringLiteral("using system")) || lower.contains(QStringLiteral("console.writeline"))
            || (lower.contains(QStringLiteral("namespace ")) && line.contains(QLatin1Char('{')))) {
            return QStringLiteral("csharp");
        }
        if (lower.contains(QStringLiteral("system.out")) || line.startsWith(QStringLiteral("public class "))
            || line.startsWith(QStringLiteral("public static void main"))) {
            return QStringLiteral("java");
        }
        if (line.startsWith(QStringLiteral("function ")) || lower.contains(QStringLiteral("console.log"))
            || lower.contains(QStringLiteral("=>")) || lower.contains(QStringLiteral("require("))
            || line.startsWith(QStringLiteral("export ")) || lower.contains(QStringLiteral("document."))
            || lower.contains(QStringLiteral("window."))) {
            return QStringLiteral("javascript");
        }
        if (lower.contains(QStringLiteral("std::")) || lower.contains(QStringLiteral("cout <<"))
            || lower.contains(QStringLiteral("print") + QLatin1Char('f')) || lower.contains(QStringLiteral("int main("))) {
            return QStringLiteral("cpp");
        }
        if (line.startsWith(QStringLiteral("echo ")) || line.startsWith(QStringLiteral("export "))
            || lower.startsWith(QStringLiteral("if [")) || line == QLatin1String("fi")
            || lower.contains(QStringLiteral("; do"))) {
            return QStringLiteral("bash");
        }
        if ((line.startsWith(QLatin1Char('{')) || line.startsWith(QLatin1Char('[')))
            && line.contains(QLatin1Char(':')) && line.contains(QLatin1Char('"'))) {
            return QStringLiteral("json");
        }
        if (line.contains(QLatin1Char('{')) && line.contains(QLatin1Char(':'))
            && (lower.contains(QStringLiteral("color:")) || lower.contains(QStringLiteral("margin:"))
                || lower.contains(QStringLiteral("display:")) || lower.contains(QStringLiteral("background:")))) {
            return QStringLiteral("css");
        }
        break;
    }
    return QString();
}

QList<ElSyntaxToken> elSyntaxTokenizeLine(const QString& line, const QString& language,
                                          ElSyntaxState* state) {
    QList<ElSyntaxToken> tokens;
    const QString normalized = elSyntaxNormalizeLanguage(language);
    const QString lang = normalized.isEmpty() ? QStringLiteral("generic") : normalized;
    int i = 0;
    if (state != nullptr && !state->blockCommentEnd.isEmpty()) {
        const int end = line.indexOf(state->blockCommentEnd);
        if (end < 0) {
            addToken(tokens, 0, line.size(), ElSyntaxKind::Comment);
            return tokens;
        }
        const int finish = end + state->blockCommentEnd.size();
        addToken(tokens, 0, finish, ElSyntaxKind::Comment);
        state->blockCommentEnd.clear();
        i = finish;
    }
    if (state != nullptr && !state->blockStringDelimiter.isEmpty()) {
        const int end = findUnescaped(line, 0, state->blockStringDelimiter);
        if (end < 0) {
            addToken(tokens, 0, line.size(), ElSyntaxKind::String);
            return tokens;
        }
        const int finish = end + state->blockStringDelimiter.size();
        addToken(tokens, 0, finish, ElSyntaxKind::String);
        state->blockStringDelimiter.clear();
        i = finish;
    }

    if (lang == QLatin1String("cpp") || lang == QLatin1String("csharp")) {
        int first = 0;
        while (first < line.size() && line.at(first).isSpace()) ++first;
        if (first < line.size() && line.at(first) == QLatin1Char('#')) {
            addToken(tokens, first, line.size() - first, ElSyntaxKind::Preprocessor);
            return tokens;
        }
    }

    const QSet<QString>& keywords = keywordsFor(lang);
    const QSet<QString>& types = typesFor(lang);
    const bool cs = isCStyle(lang);
    const bool hashComment = isHashComment(lang);
    const bool sql = lang == QLatin1String("sql");

    while (i < line.size()) {
        const QChar ch = line.at(i);
        if (ch.isSpace()) {
            ++i;
            continue;
        }
        if (cs && i + 1 < line.size() && ch == QLatin1Char('/') && line.at(i + 1) == QLatin1Char('*')) {
            const int end = line.indexOf(QStringLiteral("*/"), i + 2);
            if (end < 0) {
                addToken(tokens, i, line.size() - i, ElSyntaxKind::Comment);
                if (state != nullptr) state->blockCommentEnd = QStringLiteral("*/");
                return tokens;
            }
            addToken(tokens, i, end + 2 - i, ElSyntaxKind::Comment);
            i = end + 2;
            continue;
        }
        if (lang == QLatin1String("html") && line.mid(i, 4) == QLatin1String("<!--")) {
            const int end = line.indexOf(QStringLiteral("-->"), i + 4);
            if (end < 0) {
                addToken(tokens, i, line.size() - i, ElSyntaxKind::Comment);
                if (state != nullptr) state->blockCommentEnd = QStringLiteral("-->");
                return tokens;
            }
            addToken(tokens, i, end + 3 - i, ElSyntaxKind::Comment);
            i = end + 3;
            continue;
        }
        if (sql && i + 1 < line.size() && ch == QLatin1Char('-') && line.at(i + 1) == QLatin1Char('-')) {
            addToken(tokens, i, line.size() - i, ElSyntaxKind::Comment);
            return tokens;
        }
        if (cs && i + 1 < line.size() && ch == QLatin1Char('/') && line.at(i + 1) == QLatin1Char('/')) {
            addToken(tokens, i, line.size() - i, ElSyntaxKind::Comment);
            return tokens;
        }
        if (hashComment && ch == QLatin1Char('#')) {
            addToken(tokens, i, line.size() - i, ElSyntaxKind::Comment);
            return tokens;
        }
        if (lang == QLatin1String("python") && (line.mid(i, 3) == QLatin1String("\"\"\"")
                                                || line.mid(i, 3) == QLatin1String("'''"))) {
            const QString delimiter = line.mid(i, 3);
            const int end = findUnescaped(line, i + 3, delimiter);
            if (end < 0) {
                addToken(tokens, i, line.size() - i, ElSyntaxKind::String);
                if (state != nullptr) state->blockStringDelimiter = delimiter;
                return tokens;
            }
            addToken(tokens, i, end + 3 - i, ElSyntaxKind::String);
            i = end + 3;
            continue;
        }
        if (ch == QLatin1Char('"') || ch == QLatin1Char('\'')
            || (ch == QLatin1Char('`') && (lang == QLatin1String("javascript")
                                           || lang == QLatin1String("typescript")
                                           || lang == QLatin1String("bash")
                                           || lang == QLatin1String("sql")))) {
            const QString literal = scanQuoted(line, i, ch, sql && ch == QLatin1Char('\''));
            addToken(tokens, i, literal.size(), ElSyntaxKind::String);
            i += qMax(1, literal.size());
            continue;
        }
        if (ch.isDigit() && (i == 0 || (!isIdentChar(line.at(i - 1)) && line.at(i - 1) != QLatin1Char('.')))) {
            int j = i;
            if (line.mid(j, 2).toLower() == QLatin1String("0x")) {
                j += 2;
                while (j < line.size() && (line.at(j).isDigit()
                       || (line.at(j).toLower() >= QLatin1Char('a') && line.at(j).toLower() <= QLatin1Char('f'))
                       || line.at(j) == QLatin1Char('_'))) ++j;
            } else if (line.mid(j, 2).toLower() == QLatin1String("0b")) {
                j += 2;
                while (j < line.size() && (line.at(j) == QLatin1Char('0') || line.at(j) == QLatin1Char('1')
                       || line.at(j) == QLatin1Char('_'))) ++j;
            } else {
                while (j < line.size() && (line.at(j).isDigit() || line.at(j) == QLatin1Char('_')
                       || line.at(j) == QLatin1Char('.'))) ++j;
                if (j < line.size() && (line.at(j) == QLatin1Char('e') || line.at(j) == QLatin1Char('E'))) {
                    ++j;
                    if (j < line.size() && (line.at(j) == QLatin1Char('+') || line.at(j) == QLatin1Char('-'))) ++j;
                    while (j < line.size() && line.at(j).isDigit()) ++j;
                }
                while (j < line.size() && (line.at(j).toLower() == QLatin1Char('f')
                       || line.at(j).toLower() == QLatin1Char('l')
                       || line.at(j).toLower() == QLatin1Char('u'))) ++j;
            }
            addToken(tokens, i, j - i, ElSyntaxKind::Number);
            i = j;
            continue;
        }
        if (isIdentStart(ch)) {
            int j = i + 1;
            while (j < line.size() && isIdentChar(line.at(j))) ++j;
            const QString word = line.mid(i, j - i);
            const QString lookup = sql ? word.toLower() : word;
            if (keywords.contains(lookup)) {
                addToken(tokens, i, j - i, ElSyntaxKind::Keyword);
            } else if (types.contains(lookup)) {
                addToken(tokens, i, j - i, ElSyntaxKind::Type);
            }
            i = j;
            continue;
        }
        ++i;
    }
    return tokens;
}

QString elSyntaxToHtml(const QString& code, const QString& language, const ElSyntaxColors& colors) {
    QString canonical = elSyntaxNormalizeLanguage(language);
    if (canonical.isEmpty()) {
        const QString detected = elSyntaxDetectLanguage(code);
        canonical = detected.isEmpty() ? QStringLiteral("generic") : detected;
    }
    auto escape = [](const QString& text) {
        QString out;
        out.reserve(text.size() + 16);
        for (const QChar ch : text) {
            if (ch == QLatin1Char('&')) out += QStringLiteral("&amp;");
            else if (ch == QLatin1Char('<')) out += QStringLiteral("&lt;");
            else if (ch == QLatin1Char('>')) out += QStringLiteral("&gt;");
            else if (ch == QLatin1Char('"')) out += QStringLiteral("&quot;");
            else out += ch;
        }
        return out;
    };
    auto colorFor = [&colors](ElSyntaxKind kind) -> QString {
        switch (kind) {
        case ElSyntaxKind::Keyword: return colors.keyword;
        case ElSyntaxKind::Type: return colors.type;
        case ElSyntaxKind::String: return colors.string;
        case ElSyntaxKind::Comment: return colors.comment;
        case ElSyntaxKind::Number: return colors.number;
        case ElSyntaxKind::Preprocessor: return colors.preprocessor;
        }
        return QString();
    };
    QString html;
    ElSyntaxState state;
    const QStringList lines = code.split(QLatin1Char('\n'));
    for (int li = 0; li < lines.size(); ++li) {
        const QString& line = lines.at(li);
        const QList<ElSyntaxToken> tokens = elSyntaxTokenizeLine(line, canonical, &state);
        int pos = 0;
        for (const ElSyntaxToken& token : tokens) {
            if (token.start < pos || token.length <= 0 || token.start + token.length > line.size()) continue;
            if (token.start > pos) html += escape(line.mid(pos, token.start - pos));
            const QString color = colorFor(token.kind);
            QString style;
            if (!color.isEmpty()) style += QStringLiteral("color:%1;").arg(color);
            if (token.kind == ElSyntaxKind::Keyword || token.kind == ElSyntaxKind::Preprocessor) {
                style += QStringLiteral("font-weight:600;");
            } else if (token.kind == ElSyntaxKind::Comment) {
                style += QStringLiteral("font-style:italic;");
            }
            const QString piece = escape(line.mid(token.start, token.length));
            if (style.isEmpty()) html += piece;
            else html += QStringLiteral("<span style=\"%1\">%2</span>").arg(style, piece);
            pos = token.start + token.length;
        }
        if (pos < line.size()) html += escape(line.mid(pos));
        if (li + 1 < lines.size()) html += QLatin1Char('\n');
    }
    return html;
}

} // namespace ElPlus
