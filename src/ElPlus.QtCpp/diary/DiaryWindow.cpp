#include "DiaryWindow.h"
#include "DiaryDialogs.h"
#include "DiaryChinese.h"
#include "DiaryExtras.h"
#include "DiaryLunar.h"
#include "DiaryTools.h"

#include <ElPlus/ElFeedback.h>
#include <ElPlus/ElOverlay.h>
#include <ElPlus/ElTheme.h>

#include <QApplication>
#include <QClipboard>
#include <QColorDialog>
#include <QDialog>
#include <QCloseEvent>
#include <QContextMenuEvent>
#include <QDesktopServices>
#include <QDir>
#include <QDirIterator>
#include <QDragEnterEvent>
#include <QDropEvent>
#include <QFile>
#include <QFileDialog>
#include <QFileInfo>
#include <QFontDialog>
#include <QHBoxLayout>
#include <QImage>
#include <QJsonArray>
#include <QJsonDocument>
#include <QJsonObject>
#include <QKeyEvent>
#include <QMimeData>
#include <QMouseEvent>
#include <QPlainTextEdit>
#include <QPrintDialog>
#include <QPrintPreviewDialog>
#include <QPrinter>
#include <QProcess>
#include <QRegularExpression>
#include <QResizeEvent>
#include <QSaveFile>
#include <QScrollBar>
#include <QSet>
#include <QSet>
#include <QSignalBlocker>
#include <QTextBlock>
#include <QTextBlockFormat>
#include <QTextCharFormat>
#include <QTextCursor>
#include <QTextDocument>
#include <QTextEdit>
#include <QTextFrameFormat>
#include <QTextImageFormat>
#include <QTextList>
#include <QTextListFormat>
#include <QTextTable>
#include <QTextTableFormat>
#include <QTimer>
#include <QUrl>
#include <QVBoxLayout>

#include <cmath>
#include <functional>

using namespace ElPlus;

namespace DiaryUi {

namespace {

QString escapeHtml(const QString& text) {
    return text.toHtmlEscaped();
}

QString readTextFile(const QString& path) {
    QFile file(path);
    if (!file.open(QIODevice::ReadOnly)) return QString();
    return QString::fromUtf8(file.readAll());
}

bool writeTextFile(const QString& path, const QString& text, QString* error) {
    QSaveFile file(path);
    if (!file.open(QIODevice::WriteOnly)) {
        if (error) *error = file.errorString();
        return false;
    }
    file.write(text.toUtf8());
    if (!file.commit()) {
        if (error) *error = file.errorString();
        return false;
    }
    return true;
}

bool isImagePath(const QString& path) {
    const QString suffix = QFileInfo(path).suffix().toLower();
    return suffix == QLatin1String("png") || suffix == QLatin1String("jpg")
        || suffix == QLatin1String("jpeg") || suffix == QLatin1String("bmp")
        || suffix == QLatin1String("gif") || suffix == QLatin1String("webp");
}

QString safeFileName(QString name) {
    name.replace(QRegularExpression(QStringLiteral("[\\\\/:*?\"<>|]")), QStringLiteral("_"));
    return name.trimmed().isEmpty() ? QStringLiteral("未命名") : name.trimmed();
}

QString formatSize(qint64 bytes) {
    if (bytes >= 1024 * 1024) return QStringLiteral("%1 MB").arg(bytes / (1024.0 * 1024.0), 0, 'f', 2);
    if (bytes >= 1024) return QStringLiteral("%1 KB").arg(bytes / 1024.0, 0, 'f', 1);
    return QStringLiteral("%1 B").arg(bytes);
}

bool parseTodoLine(const QString& raw, bool* done) {
    const QString text = raw.trimmed();
    if (text.startsWith(QStringLiteral("☐")) || text.startsWith(QStringLiteral("□"))) {
        *done = false;
        return true;
    }
    if (text.startsWith(QStringLiteral("☑")) || text.startsWith(QStringLiteral("✓"))) {
        *done = true;
        return true;
    }
    static const QRegularExpression taskRe(QStringLiteral("^[-*]\\s+\\[([ xX])\\]\\s+"));
    const QRegularExpressionMatch match = taskRe.match(text);
    if (match.hasMatch()) {
        *done = match.captured(1).trimmed().toLower() == QStringLiteral("x");
        return true;
    }
    return false;
}

QString todoTextOf(const QString& raw) {
    QString text = raw.trimmed();
    if (text.startsWith(QStringLiteral("☐")) || text.startsWith(QStringLiteral("□"))
        || text.startsWith(QStringLiteral("☑")) || text.startsWith(QStringLiteral("✓"))) {
        return text.mid(1).trimmed();
    }
    static const QRegularExpression taskRe(QStringLiteral("^[-*]\\s+\\[[ xX]\\]\\s+(.*)$"));
    const QRegularExpressionMatch match = taskRe.match(text);
    return match.hasMatch() ? match.captured(1).trimmed() : text;
}

bool toggleTodoInEntry(DiaryEntry* entry, const QString& todoText, bool done) {
    if (entry == nullptr) return false;
    if (entry->markdown) {
        QStringList lines = entry->html.split(QLatin1Char('\n'));
        bool changed = false;
        for (QString& line : lines) {
            bool lineDone = false;
            if (!parseTodoLine(line, &lineDone)) continue;
            if (todoTextOf(line) != todoText) continue;
            static const QRegularExpression taskRe(QStringLiteral("^(\\s*[-*]\\s+\\[)([ xX])(\\].*)$"));
            const QRegularExpressionMatch m = taskRe.match(line);
            if (m.hasMatch()) {
                line = m.captured(1) + (done ? QStringLiteral("x") : QStringLiteral(" ")) + m.captured(3);
                changed = true;
                break;
            }
            static const QRegularExpression bulletRe(QStringLiteral("^(\\s*)([☐□☑✓])(.*)$"));
            const QRegularExpressionMatch b = bulletRe.match(line);
            if (b.hasMatch()) {
                line = b.captured(1) + (done ? QStringLiteral("☑") : QStringLiteral("☐")) + b.captured(3);
                changed = true;
                break;
            }
        }
        if (changed) {
            entry->html = lines.join(QLatin1Char('\n'));
            entry->updated = QDateTime::currentDateTime();
        }
        return changed;
    }
    QTextDocument doc;
    doc.setHtml(entry->html);
    bool changed = false;
    for (QTextBlock block = doc.begin(); block.isValid(); block = block.next()) {
        const QString blockText = block.text().trimmed();
        bool lineDone = false;
        if (!parseTodoLine(blockText, &lineDone)) continue;
        if (todoTextOf(blockText) != todoText) continue;
        const int offset = block.text().indexOf(blockText.left(1));
        if (blockText.startsWith(QStringLiteral("- ["))) {
            QTextCursor cursor(&doc);
            const int pos = block.position() + qMax(0, offset) + 3;
            cursor.setPosition(pos);
            cursor.setPosition(pos + 1, QTextCursor::KeepAnchor);
            cursor.insertText(done ? QStringLiteral("x") : QStringLiteral(" "));
        } else {
            QTextCursor cursor(&doc);
            const int pos = block.position() + qMax(0, offset);
            cursor.setPosition(pos);
            cursor.setPosition(pos + 1, QTextCursor::KeepAnchor);
            cursor.insertText(done ? QStringLiteral("☑") : QStringLiteral("☐"));
        }
        changed = true;
        break;
    }
    if (changed) {
        entry->html = doc.toHtml();
        entry->updated = QDateTime::currentDateTime();
    }
    return changed;
}

void applyMarkdownFormat(QPlainTextEdit* source, const QString& command) {
    if (source == nullptr) return;
    QTextCursor cursor = source->textCursor();
    QString selected = cursor.selectedText();
    selected.replace(QChar::ParagraphSeparator, QLatin1Char('\n'));
    if (command == QLatin1String("format.bold") || command == QLatin1String("format.italic")
        || command == QLatin1String("format.strike") || command == QLatin1String("format.underline")) {
        const QString left = command == QLatin1String("format.bold") ? QStringLiteral("**")
            : (command == QLatin1String("format.italic") ? QStringLiteral("*")
               : (command == QLatin1String("format.strike") ? QStringLiteral("~~") : QStringLiteral("<u>")));
        const QString right = command == QLatin1String("format.underline") ? QStringLiteral("</u>") : left;
        if (selected.isEmpty()) {
            cursor.insertText(left + right);
            cursor.movePosition(QTextCursor::Left, QTextCursor::MoveAnchor, right.size());
            source->setTextCursor(cursor);
            return;
        }
        if (selected.size() > left.size() + right.size() && selected.startsWith(left) && selected.endsWith(right)) {
            cursor.insertText(selected.mid(left.size(), selected.size() - left.size() - right.size()));
        } else {
            cursor.insertText(left + selected + right);
        }
        source->setTextCursor(cursor);
        return;
    }

    const QTextBlock first = source->document()->findBlock(cursor.selectionStart());
    const QTextBlock last = source->document()->findBlock(cursor.selectionEnd());
    if (!first.isValid()) return;
    QList<QTextBlock> blocks;
    for (QTextBlock block = first; block.isValid(); block = block.next()) {
        blocks.append(block);
        if (block == last) break;
    }
    if (blocks.isEmpty()) return;

    static const QRegularExpression headingRe(QStringLiteral("^#{1,6}\\s+"));
    static const QRegularExpression quoteRe(QStringLiteral("^>\\s?"));
    static const QRegularExpression listRe(QStringLiteral("^\\s*(?:[-*+]\\s+\\[[ xX]\\]\\s+|[-*+]\\s+|\\d+[.)]\\s+)"));
    static const QRegularExpression ulRe(QStringLiteral("^\\s*[-*+]\\s+"));
    static const QRegularExpression olRe(QStringLiteral("^\\s*\\d+[.)]\\s+"));
    static const QRegularExpression exactHeadingRe(QStringLiteral("^(#{1,6})\\s+"));

    auto stripPrefixes = [&](QString line, bool stripList) {
        line.remove(headingRe);
        line.remove(quoteRe);
        if (stripList) line.remove(listRe);
        return line;
    };

    if (command == QLatin1String("format.code")) {
        const QString content = selected.isEmpty() ? blocks.first().text() : selected;
        const QString trimmed = content.trimmed();
        const bool already = trimmed.startsWith(QStringLiteral("```")) && trimmed.endsWith(QStringLiteral("```"))
            && trimmed.size() > 6;
        const QString replacement = already
            ? trimmed.mid(3, trimmed.size() - 6).trimmed()
            : QStringLiteral("```\n") + content + QStringLiteral("\n```");
        QTextCursor edit(source->document());
        const int startPos = first.position();
        const int endPos = last.position() + qMax(0, last.length() - 1);
        edit.setPosition(startPos);
        edit.setPosition(endPos, QTextCursor::KeepAnchor);
        edit.insertText(replacement);
        source->setTextCursor(edit);
        return;
    }

    int headingLevel = 0;
    if (command == QLatin1String("format.h1")) headingLevel = 1;
    else if (command == QLatin1String("format.h2")) headingLevel = 2;
    else if (command == QLatin1String("format.h3")) headingLevel = 3;
    else if (command == QLatin1String("format.h4")) headingLevel = 4;

    bool allQuote = true;
    bool allUl = true;
    bool allOl = true;
    bool allHeading = headingLevel > 0;
    for (const QTextBlock& block : blocks) {
        const QString text = block.text();
        const QString trimmed = text.trimmed();
        if (!trimmed.startsWith(QStringLiteral(">"))) allQuote = false;
        if (!ulRe.match(text).hasMatch()) allUl = false;
        if (!olRe.match(text).hasMatch()) allOl = false;
        if (headingLevel > 0) {
            const QRegularExpressionMatch m = exactHeadingRe.match(trimmed);
            if (!m.hasMatch() || m.captured(1).size() != headingLevel) allHeading = false;
        }
    }
    bool toggleOff = false;
    if (command == QLatin1String("format.quote")) toggleOff = allQuote;
    else if (command == QLatin1String("format.ul")) toggleOff = allUl;
    else if (command == QLatin1String("format.ol")) toggleOff = allOl;
    else if (headingLevel > 0) toggleOff = allHeading;

    QTextCursor edit(source->document());
    edit.beginEditBlock();
    for (int i = blocks.size() - 1; i >= 0; --i) {
        const QTextBlock& block = blocks.at(i);
        QString line = block.text();
        if (command == QLatin1String("format.clear")) {
            line = stripPrefixes(line, true);
            line.remove(QStringLiteral("**"));
            line.remove(QStringLiteral("~~"));
            line.remove(QStringLiteral("<u>"));
            line.remove(QStringLiteral("</u>"));
            line.remove(QLatin1Char('*'));
            line.remove(QLatin1Char('`'));
        } else if (command == QLatin1String("format.body")) {
            line = stripPrefixes(line, false);
        } else if (headingLevel > 0) {
            line = stripPrefixes(line, false);
            if (!toggleOff) line = QString(headingLevel, QLatin1Char('#')) + QLatin1Char(' ') + line.trimmed();
        } else if (command == QLatin1String("format.quote")) {
            line = stripPrefixes(line, false);
            if (!toggleOff) line = QStringLiteral("> ") + line.trimmed();
        } else if (command == QLatin1String("format.ul")) {
            line = stripPrefixes(line, true);
            if (!toggleOff) line = QStringLiteral("- ") + line.trimmed();
        } else if (command == QLatin1String("format.ol")) {
            line = stripPrefixes(line, true);
            if (!toggleOff) line = QStringLiteral("%1. ").arg(i + 1) + line.trimmed();
        }
        if (line != block.text()) {
            QTextCursor blockCursor(block);
            blockCursor.movePosition(QTextCursor::EndOfBlock, QTextCursor::KeepAnchor);
            blockCursor.insertText(line);
        }
    }
    edit.endEditBlock();
    source->setTextCursor(cursor);
    source->ensureCursorVisible();
}

QList<QTextBlock> selectedBlocks(QTextDocument* document, const QTextCursor& cursor) {
    QList<QTextBlock> blocks;
    if (document == nullptr) return blocks;
    QTextBlock first = document->findBlock(cursor.selectionStart());
    const QTextBlock last = document->findBlock(cursor.selectionEnd());
    if (!first.isValid()) return blocks;
    for (QTextBlock block = first; block.isValid(); block = block.next()) {
        blocks.append(block);
        if (block == last) break;
    }
    return blocks;
}

void mergeFormatOnTextFragments(const QTextBlock& block, const QTextCharFormat& format) {
    if (!block.isValid()) return;
    QTextDocument* document = const_cast<QTextDocument*>(block.document());
    if (document == nullptr) return;
    for (QTextBlock::iterator it = block.begin(); !it.atEnd(); ++it) {
        const QTextFragment fragment = it.fragment();
        if (!fragment.isValid() || fragment.charFormat().isImageFormat()) continue;
        const int start = fragment.position();
        QTextCursor cursor(document);
        cursor.setPosition(start);
        cursor.setPosition(start + fragment.length(), QTextCursor::KeepAnchor);
        cursor.mergeCharFormat(format);
    }
}

void clearTextFragments(const QTextBlock& block) {
    if (!block.isValid()) return;
    QTextDocument* document = const_cast<QTextDocument*>(block.document());
    if (document == nullptr) return;
    for (QTextBlock::iterator it = block.begin(); !it.atEnd(); ++it) {
        const QTextFragment fragment = it.fragment();
        if (!fragment.isValid() || fragment.charFormat().isImageFormat()) continue;
        const int start = fragment.position();
        QTextCursor cursor(document);
        cursor.setPosition(start);
        cursor.setPosition(start + fragment.length(), QTextCursor::KeepAnchor);
        cursor.setCharFormat(QTextCharFormat());
    }
}

bool isCodeBlock(const QTextBlock& block) {
    if (!block.isValid()) return false;
    const QTextBlock::iterator first = block.begin();
    if (first.atEnd()) return false;
    const QTextCharFormat format = first.fragment().charFormat();
    const QStringList families = format.fontFamilies().toStringList();
    return families.contains(QStringLiteral("Consolas")) || families.contains(QStringLiteral("Courier New"));
}

bool isQuoteBlock(const QTextBlock& block) {
    if (!block.isValid()) return false;
    if (block.blockFormat().leftMargin() < 20.0) return false;
    const QTextBlock::iterator first = block.begin();
    if (first.atEnd()) return block.blockFormat().leftMargin() >= 20.0;
    return first.fragment().charFormat().fontItalic();
}

void applyHeadingToBlocks(QTextEdit* editor, int level) {
    if (editor == nullptr) return;
    QTextDocument* document = editor->document();
    const QTextCursor saved = editor->textCursor();
    const QList<QTextBlock> blocks = selectedBlocks(document, saved);
    if (blocks.isEmpty()) return;
    bool allSame = level > 0;
    if (allSame) {
        for (const QTextBlock& block : blocks) {
            if (block.blockFormat().headingLevel() != level) {
                allSame = false;
                break;
            }
        }
    }
    const int target = allSame ? 0 : level;
    const double points = target == 1 ? 15.0 : (target == 2 ? 12.75 : (target == 3 ? 11.25 : (target == 4 ? 10.5 : 9.75)));
    QTextCursor edit(document);
    edit.beginEditBlock();
    for (const QTextBlock& block : blocks) {
        QTextCursor cursor(block);
        QTextBlockFormat blockFormat = block.blockFormat();
        blockFormat.setHeadingLevel(target);
        blockFormat.setTopMargin(target > 0 ? 8.0 : 0.0);
        blockFormat.setBottomMargin(target > 0 ? 4.0 : 0.0);
        cursor.mergeBlockFormat(blockFormat);
        QTextCharFormat charFormat;
        charFormat.setFontPointSize(points);
        charFormat.setFontWeight(target > 0 ? QFont::Bold : QFont::Normal);
        mergeFormatOnTextFragments(block, charFormat);
    }
    edit.endEditBlock();
    editor->setTextCursor(saved);
}

void toggleQuoteOnBlocks(QTextEdit* editor) {
    if (editor == nullptr) return;
    QTextDocument* document = editor->document();
    const QTextCursor saved = editor->textCursor();
    const QList<QTextBlock> blocks = selectedBlocks(document, saved);
    if (blocks.isEmpty()) return;
    bool allQuote = true;
    for (const QTextBlock& block : blocks) {
        if (!isQuoteBlock(block)) { allQuote = false; break; }
    }
    QTextCursor edit(document);
    edit.beginEditBlock();
    for (const QTextBlock& block : blocks) {
        QTextCursor cursor(block);
        QTextBlockFormat blockFormat = block.blockFormat();
        blockFormat.setLeftMargin(allQuote ? 0.0 : 24.0);
        blockFormat.setHeadingLevel(0);
        cursor.mergeBlockFormat(blockFormat);
        QTextCharFormat charFormat;
        charFormat.setFontItalic(!allQuote);
        mergeFormatOnTextFragments(block, charFormat);
    }
    edit.endEditBlock();
    editor->setTextCursor(saved);
}

void toggleCodeOnBlocks(QTextEdit* editor) {
    if (editor == nullptr) return;
    QTextDocument* document = editor->document();
    const QTextCursor saved = editor->textCursor();
    const QList<QTextBlock> blocks = selectedBlocks(document, saved);
    if (blocks.isEmpty()) return;
    bool allCode = true;
    for (const QTextBlock& block : blocks) {
        if (block.begin().atEnd() || !isCodeBlock(block)) { allCode = false; break; }
    }
    QTextCursor edit(document);
    edit.beginEditBlock();
    for (const QTextBlock& block : blocks) {
        QTextCursor cursor(block);
        QTextBlockFormat blockFormat = block.blockFormat();
        blockFormat.setLeftMargin(allCode ? 0.0 : 12.0);
        blockFormat.setHeadingLevel(0);
        cursor.mergeBlockFormat(blockFormat);
        if (!block.begin().atEnd()) {
            QTextCharFormat charFormat;
            if (allCode) {
                charFormat.clearProperty(QTextFormat::BackgroundBrush);
                charFormat.setFontFamilies({QStringLiteral("Consolas"), QStringLiteral("Courier New")});
            } else {
                charFormat.setFontFamilies({QStringLiteral("Consolas"), QStringLiteral("Courier New")});
                charFormat.setBackground(QColor(0, 0, 0, 16));
            }
            mergeFormatOnTextFragments(block, charFormat);
        }
    }
    edit.endEditBlock();
    editor->setTextCursor(saved);
    QTextCharFormat typing;
    if (allCode) typing.setFontFamilies({});
    else {
        typing.setFontFamilies({QStringLiteral("Consolas"), QStringLiteral("Courier New")});
        typing.setBackground(QColor(0, 0, 0, 16));
    }
    editor->mergeCurrentCharFormat(typing);
}

void toggleListOnBlocks(QTextEdit* editor, bool ordered) {
    if (editor == nullptr) return;
    QTextDocument* document = editor->document();
    const QTextCursor saved = editor->textCursor();
    const QList<QTextBlock> blocks = selectedBlocks(document, saved);
    if (blocks.isEmpty()) return;
    const QTextListFormat::Style style = ordered ? QTextListFormat::ListDecimal : QTextListFormat::ListDisc;
    bool allInList = true;
    for (const QTextBlock& block : blocks) {
        const QTextList* list = block.textList();
        if (list == nullptr || list->format().style() != style) { allInList = false; break; }
    }
    QTextCursor edit(document);
    edit.beginEditBlock();
    for (const QTextBlock& block : blocks) {
        QTextCursor cursor(block);
        if (allInList) {
            if (QTextList* list = block.textList()) list->remove(block);
            QTextBlockFormat blockFormat = block.blockFormat();
            blockFormat.setIndent(0);
            cursor.setBlockFormat(blockFormat);
        } else {
            QTextListFormat listFormat;
            listFormat.setStyle(style);
            listFormat.setIndent(1);
            cursor.createList(listFormat);
        }
    }
    edit.endEditBlock();
    editor->setTextCursor(saved);
}

void applyAlignmentToBlocks(QTextEdit* editor, Qt::Alignment alignment) {
    if (editor == nullptr) return;
    QTextDocument* document = editor->document();
    const QTextCursor saved = editor->textCursor();
    const QList<QTextBlock> blocks = selectedBlocks(document, saved);
    if (blocks.isEmpty()) return;
    QTextCursor edit(document);
    edit.beginEditBlock();
    for (const QTextBlock& block : blocks) {
        QTextCursor cursor(block);
        QTextBlockFormat blockFormat = block.blockFormat();
        blockFormat.setAlignment(alignment);
        cursor.mergeBlockFormat(blockFormat);
    }
    edit.endEditBlock();
    editor->setTextCursor(saved);
}

void clearFormattingOnBlocks(QTextEdit* editor) {
    if (editor == nullptr) return;
    QTextDocument* document = editor->document();
    const QTextCursor saved = editor->textCursor();
    const QList<QTextBlock> blocks = selectedBlocks(document, saved);
    if (blocks.isEmpty()) return;
    QTextCursor edit(document);
    edit.beginEditBlock();
    for (const QTextBlock& block : blocks) {
        if (QTextList* list = block.textList()) list->remove(block);
        clearTextFragments(block);
        QTextCursor cursor(block);
        QTextBlockFormat blockFormat;
        blockFormat.setHeadingLevel(0);
        blockFormat.setLeftMargin(0.0);
        blockFormat.setRightMargin(0.0);
        blockFormat.setTopMargin(0.0);
        blockFormat.setBottomMargin(0.0);
        blockFormat.setTextIndent(0.0);
        blockFormat.setIndent(0);
        blockFormat.setLineHeight(100.0, QTextBlockFormat::ProportionalHeight);
        blockFormat.setAlignment(Qt::AlignLeft);
        cursor.setBlockFormat(blockFormat);
    }
    edit.endEditBlock();
    editor->setTextCursor(saved);
    editor->setCurrentCharFormat(QTextCharFormat());
    editor->mergeCurrentCharFormat(QTextCharFormat());
}

QTextFragment imageFragmentAt(QTextDocument* document, int position, int* fragmentStart = nullptr) {
    if (document == nullptr) return QTextFragment();
    const QTextBlock block = document->findBlock(position);
    if (!block.isValid()) return QTextFragment();
    for (QTextBlock::iterator it = block.begin(); !it.atEnd(); ++it) {
        const QTextFragment fragment = it.fragment();
        if (!fragment.isValid() || !fragment.charFormat().isImageFormat()) continue;
        const int start = fragment.position();
        const int end = start + fragment.length();
        if (position >= start && position <= end) {
            if (fragmentStart != nullptr) *fragmentStart = start;
            return fragment;
        }
    }
    return QTextFragment();
}

QString uniqueFilePath(const QString& directory, const QString& baseName, const QString& suffix) {
    QString name = baseName + QLatin1Char('.') + suffix;
    int counter = 1;
    while (QFile::exists(QDir(directory).filePath(name))) {
        name = QStringLiteral("%1-%2.%3").arg(baseName).arg(counter++).arg(suffix);
    }
    return QDir(directory).filePath(name);
}

void copyDirectoryContents(const QString& sourceDir, const QString& targetDir) {
    if (sourceDir.isEmpty() || targetDir.isEmpty() || sourceDir == targetDir) return;
    if (!QDir(sourceDir).exists()) return;
    QDirIterator it(sourceDir, QDir::Files, QDirIterator::Subdirectories);
    while (it.hasNext()) {
        const QString sourcePath = it.next();
        const QString relative = QDir(sourceDir).relativeFilePath(sourcePath);
        const QString targetPath = QDir(targetDir).filePath(relative);
        if (QFile::exists(targetPath)) continue;
        QDir().mkpath(QFileInfo(targetPath).absolutePath());
        QFile::copy(sourcePath, targetPath);
    }
}

void mergeAttachmentDirectories(const QString& leftRoot, const QString& rightRoot) {
    if (leftRoot.isEmpty() || rightRoot.isEmpty() || leftRoot == rightRoot) return;
    copyDirectoryContents(leftRoot, rightRoot);
    copyDirectoryContents(rightRoot, leftRoot);
}

void rewriteAttachmentPrefix(DiaryNotebook& notebook, const QString& oldPrefix, const QString& newPrefix) {
    if (oldPrefix.isEmpty() || newPrefix.isEmpty() || oldPrefix == newPrefix) return;
    const QString oldToken = oldPrefix + QLatin1Char('/');
    const QString newToken = newPrefix + QLatin1Char('/');
    for (DiaryEntry& entry : notebook.entries) {
        if (entry.html.contains(oldToken)) entry.html.replace(oldToken, newToken);
        for (DiaryAttachment& attachment : entry.attachments) {
            if (attachment.target.startsWith(oldToken)) {
                attachment.target = newToken + attachment.target.mid(oldToken.size());
            }
        }
    }
}

QString aiResponse(const QString& action, const DiaryNotebook& notebook, const DiaryEntry* entry) {
    auto entryText = [&]() {
        if (entry != nullptr) return DiaryNotebook::entryPlainText(*entry);
        return QString();
    };
    auto collapse = [](QString text) {
        text.replace(QRegularExpression(QStringLiteral("\\s+")), QStringLiteral(" "));
        return text.trimmed();
    };
    if (action == QLatin1String("summary")) {
        const QString text = collapse(entryText());
        if (text.isEmpty()) return QStringLiteral("当前内容为空，先写几句再试试。");
        if (text.size() <= 160) return QStringLiteral("【本地摘要】\n%1").arg(text);
        QStringList sentences = text.split(QRegularExpression(QStringLiteral("(?<=[。！？.!?])")));
        QString summary;
        for (const QString& s : sentences) {
            if (summary.size() + s.size() > 180) break;
            summary += s;
        }
        if (summary.isEmpty()) summary = text.left(160) + QStringLiteral("…");
        return QStringLiteral("【本地摘要】\n%1").arg(summary.trimmed());
    }
    if (action == QLatin1String("keywords")) {
        const QString text = entryText();
        const QStringList parts = text.split(QRegularExpression(QStringLiteral("[\\s，。、；：！？,.;:!?()（）\\[\\]【】\"'“”‘’]+")),
                                             Qt::SkipEmptyParts);
        QHash<QString, int> counts;
        for (const QString& part : parts) {
            const QString word = part.trimmed();
            if (word.size() < 2 || word.size() > 12) continue;
            if (word.contains(QRegularExpression(QStringLiteral("^[0-9]+$")))) continue;
            counts[word] += 1;
        }
        QList<QPair<int, QString>> ranked;
        for (auto it = counts.constBegin(); it != counts.constEnd(); ++it) {
            ranked.append({it.value(), it.key()});
        }
        std::sort(ranked.begin(), ranked.end(), [](const auto& a, const auto& b) {
            return a.first != b.first ? a.first > b.first : a.second < b.second;
        });
        QStringList words;
        for (int i = 0; i < ranked.size() && i < 8; ++i) words.append(ranked.at(i).second);
        if (entry != nullptr && !entry->tags.isEmpty()) {
            for (const QString& tag : entry->tags) {
                if (!words.contains(tag)) words.append(tag);
            }
        }
        return words.isEmpty() ? QStringLiteral("内容较短，暂时无法提取关键词。")
                               : QStringLiteral("【关键词】\n%1").arg(words.join(QStringLiteral("、")));
    }
    if (action == QLatin1String("suggestions")) {
        const QString text = entryText();
        const int words = entry != nullptr ? DiaryNotebook::entryWordCount(*entry) : 0;
        const QStringList paras = text.split(QLatin1Char('\n'), Qt::SkipEmptyParts);
        const int todos = [&]() {
            int count = 0;
            for (const QString& line : text.split(QLatin1Char('\n'))) {
                bool done = false;
                if (parseTodoLine(line, &done) && !done) ++count;
            }
            return count;
        }();
        QStringList tips;
        if (words < 80) tips.append(QStringLiteral("1. 篇幅还比较短，可以补充当时的场景、对话或感受，让记录更完整。"));
        else tips.append(QStringLiteral("1. 篇幅充实，可以试着提炼一句“今天最重要的事”作为开头。"));
        tips.append(paras.size() < 3 ? QStringLiteral("2. 段落较少，按时间或事件分成几段会更容易阅读。")
                                     : QStringLiteral("2. 段落结构清晰，可以给重点段落添加标题或待办。"));
        if (entry != nullptr && entry->tags.isEmpty()) tips.append(QStringLiteral("3. 还没有添加标签，给这篇日记加 1~2 个标签方便以后检索。"));
        else tips.append(QStringLiteral("3. 标签已经很完整，可以在目录树中按标签回顾同类记录。"));
        if (todos > 0) tips.append(QStringLiteral("4. 文中有 %1 项未完成待办，可以在“工具 -> 待办汇总”里统一查看。").arg(todos));
        else tips.append(QStringLiteral("4. 可以把明天要做的事写成“☐ 待办”，工具里的待办汇总会自动收集。"));
        return QStringLiteral("【写作建议】\n%1").arg(tips.join(QLatin1Char('\n')));
    }
    // 周 / 月 / 年总结
    const QDate today = QDate::currentDate();
    QDate start;
    QString label;
    if (action == QLatin1String("weekly")) {
        start = today.addDays(1 - today.dayOfWeek());
        label = QStringLiteral("本周（%1 至 %2）").arg(start.toString(QStringLiteral("MM-dd")),
                                                      today.toString(QStringLiteral("MM-dd")));
    } else if (action == QLatin1String("monthly")) {
        start = QDate(today.year(), today.month(), 1);
        label = QStringLiteral("%1 年 %2 月").arg(today.year()).arg(today.month());
    } else {
        start = QDate(today.year(), 1, 1);
        label = QStringLiteral("%1 年").arg(today.year());
    }
    int count = 0;
    int words = 0;
    int todos = 0;
    QHash<QString, int> tags;
    QStringList titles;
    for (const DiaryEntry* item : notebook.diaryEntries()) {
        if (item->date() < start || item->date() > today) continue;
        ++count;
        words += DiaryNotebook::entryWordCount(*item);
        for (const QString& tag : item->tags) tags[tag] += 1;
        titles.append(QStringLiteral("• %1  %2").arg(item->date().toString(QStringLiteral("MM-dd")), item->title));
        for (const QString& line : DiaryNotebook::entryPlainText(*item).split(QLatin1Char('\n'))) {
            bool done = false;
            if (parseTodoLine(line, &done) && !done) ++todos;
        }
    }
    QStringList tagList;
    for (auto it = tags.constBegin(); it != tags.constEnd(); ++it) tagList.append(QStringLiteral("%1(%2)").arg(it.key()).arg(it.value()));
    QString text = QStringLiteral("【%1 本地总结】\n").arg(label);
    text += count == 0 ? QStringLiteral("这段时间还没有日记记录。\n")
                       : QStringLiteral("共记录 %1 篇，合计 %2 字，涉及标签：%3。\n")
                             .arg(count).arg(words).arg(tagList.isEmpty() ? QStringLiteral("无") : tagList.join(QStringLiteral("、")));
    if (!titles.isEmpty()) text += QStringLiteral("篇目：\n") + titles.mid(0, 12).join(QLatin1Char('\n')) + QStringLiteral("\n");
    if (todos > 0) text += QStringLiteral("尚未完成的待办：%1 项。\n").arg(todos);
    text += QStringLiteral("（以上内容由本地规则统计生成，未上传任何数据。）");
    return text;
}

} // namespace

DiaryWindow::DiaryWindow(QWidget* parent) : QWidget(parent) {
    setWindowFlags(Qt::Window | Qt::FramelessWindowHint);
    setMinimumSize(960, 640);
    resize(1090, 750);
    setWindowTitle(QStringLiteral("eDiary - 我的日记本.db"));
    setAttribute(Qt::WA_DeleteOnClose, false);
    setAcceptDrops(true);

    m_titleBar = new DiaryTitleBar(this);
    m_menuBar = new DiaryMenuBar(this);
    m_navRail = new DiaryNavRail(this);
    m_sidebar = new DiarySidebar(this);
    m_editorPane = new DiaryEditorPane(this);
    m_statusBar = new DiaryStatusBar(this);

    m_homePage = new DiaryHomePage(this);
    m_docsPage = new DiaryDocsPage(this);
    m_calendarPage = new DiaryCalendarPage(this);
    m_syncPage = new DiarySyncPage(this);
    m_settingsPage = new DiarySettingsPage(this);
    m_accountPage = new DiaryAccountPage(this);

    m_contextMenu = new ElDropdown(QStringList(), this);
    m_moreMenu = new ElDropdown(QStringList(), this);
    m_moreMenu->setItemList({
        ElDropdownItem(QStringLiteral("日记时光轴"), QStringLiteral("diary.timeline")),
        ElDropdownItem(QStringLiteral("往年今日"), QStringLiteral("diary.pastToday")),
        ElDropdownItem(QStringLiteral("查看收藏"), QStringLiteral("fav.list")),
        ElDropdownItem(QStringLiteral("待办汇总"), QStringLiteral("tools.todoSummary")),
        ElDropdownItem(QStringLiteral("本地写作助手"), QStringLiteral("tools.ai")),
        ElDropdownItem(QStringLiteral("模板管理"), QStringLiteral("tools.templates")),
        ElDropdownItem(QStringLiteral("皮肤与主题"), QStringLiteral("tools.skins")),
        ElDropdownItem(QStringLiteral("设置"), QStringLiteral("tools.settings")),
        ElDropdownItem(QStringLiteral("关于 eDiary"), QStringLiteral("help.about")),
    });
    m_editorMenu = new ElDropdown(QStringList(), this);
    connect(m_editorMenu, &ElDropdown::command, this, [this](const QString& command) {
        if (command == QLatin1String("editor.read")) {
            const DiaryEntry* entry = m_notebook.findEntry(m_currentId);
            if (entry != nullptr) readAloud(DiaryNotebook::entryPlainText(*entry));
        } else if (command == QLatin1String("editor.reader")) {
            if (!m_currentId.isEmpty()) showReaderWindow(m_currentId);
        } else if (command == QLatin1String("editor.pdf")) {
            if (!m_currentId.isEmpty()) exportEntryPdfDialog(m_currentId);
        } else if (command == QLatin1String("editor.image")) {
            if (!m_contextImagePath.isEmpty()) showImageViewer(m_contextImagePath);
        } else if (command == QLatin1String("editor.imageSize")) {
            showImageSizeDialog();
        } else if (command == QLatin1String("editor.imageEdit")) {
            if (!m_contextImagePath.isEmpty()) showImageEditor(m_contextImagePath);
        } else if (command == QLatin1String("editor.openLink")) {
            if (!m_contextLinkUrl.isEmpty()) QDesktopServices::openUrl(QUrl(m_contextLinkUrl));
        } else if (command == QLatin1String("editor.copyLink")) {
            if (!m_contextLinkUrl.isEmpty()) QApplication::clipboard()->setText(m_contextLinkUrl);
        } else if (command == QLatin1String("editor.png")) {
            handleCommand(QStringLiteral("file.exportPng"));
        } else {
            handleCommand(command);
        }
    });

    m_saveTimer = new QTimer(this);
    m_saveTimer->setSingleShot(true);
    m_saveTimer->setInterval(1200);
    connect(m_saveTimer, &QTimer::timeout, this, &DiaryWindow::onAutoSaveTimeout);

    m_forceSaveTimer = new QTimer(this);
    m_forceSaveTimer->setSingleShot(true);
    m_forceSaveTimer->setInterval(15000);
    connect(m_forceSaveTimer, &QTimer::timeout, this, &DiaryWindow::onAutoSaveTimeout);

    m_editorIdleTimer = new QTimer(this);
    m_editorIdleTimer->setSingleShot(true);
    m_editorIdleTimer->setInterval(160);
    connect(m_editorIdleTimer, &QTimer::timeout, this, &DiaryWindow::flushEditorUpdates);

    m_memoTimer = new QTimer(this);
    m_memoTimer->setInterval(30000);
    connect(m_memoTimer, &QTimer::timeout, this, &DiaryWindow::checkDueMemos);

    m_syncTimer = new QTimer(this);
    m_syncTimer->setInterval(10 * 60 * 1000);
    connect(m_syncTimer, &QTimer::timeout, this, [this]() {
        if (m_syncFolder.isEmpty() || m_dataPath.isEmpty()) return;
        if (m_dirty) saveNotebook(false);
        syncToFolder();
    });

    connect(m_titleBar, &DiaryTitleBar::minimizeRequested, this, &QWidget::showMinimized);
    connect(m_titleBar, &DiaryTitleBar::maximizeRequested, this, [this]() {
        if (isMaximized()) showNormal();
        else showMaximized();
    });
    connect(m_titleBar, &DiaryTitleBar::closeRequested, this, &QWidget::close);

    connect(m_menuBar, &DiaryMenuBar::commandTriggered, this, &DiaryWindow::handleCommand);
    connect(m_navRail, &DiaryNavRail::pageSelected, this, &DiaryWindow::onNavPageSelected);
    connect(m_navRail, &DiaryNavRail::moreRequested, this, &DiaryWindow::onMoreRequested);

    connect(m_sidebar, &DiarySidebar::searchTextChanged, this, &DiaryWindow::onSearchTextChanged);
    connect(m_sidebar, &DiarySidebar::searchSubmitted, this, &DiaryWindow::onSearchSubmitted);
    connect(m_sidebar, &DiarySidebar::dateSelected, this, &DiaryWindow::onDateSelected);
    connect(m_sidebar, &DiarySidebar::tagSelected, this, &DiaryWindow::onTagSelected);
    connect(m_sidebar, &DiarySidebar::entryActivated, this, &DiaryWindow::onEntryActivated);
    connect(m_sidebar, &DiarySidebar::entryContextMenu, this, &DiaryWindow::onEntryContextMenu);
    connect(m_sidebar, &DiarySidebar::prevDayRequested, this, [this]() { navigateDay(-1); });
    connect(m_sidebar, &DiarySidebar::nextDayRequested, this, [this]() { navigateDay(1); });
    connect(m_sidebar, &DiarySidebar::newTodayRequested, this, &DiaryWindow::newTodayEntry);
    connect(m_sidebar, &DiarySidebar::recycleRequested, this, [this]() { setFilterMode(DiaryTreeWidget::Mode::Recycle); });
    connect(m_sidebar, &DiarySidebar::filterResetRequested, this, [this]() { setFilterMode(DiaryTreeWidget::Mode::All); });
    connect(m_sidebar->tree(), &DiaryTreeWidget::entryDoubleClicked, this, [this](const QString& id) {
        if (m_doubleClickRename) renameEntryDialog(id);
    });

    connect(m_editorPane, &DiaryEditorPane::editRequested, this, &DiaryWindow::focusEditor);
    connect(m_editorPane, &DiaryEditorPane::addTagRequested, this, &DiaryWindow::addTagDialog);
    connect(m_editorPane, &DiaryEditorPane::paperRequested, this, &DiaryWindow::showPaperManager);
    connect(m_editorPane, &DiaryEditorPane::templateRequested, this, &DiaryWindow::showTemplateDialog);
    connect(m_editorPane, &DiaryEditorPane::linkRequested, this, &DiaryWindow::insertLinkDialog);
    connect(m_editorPane, &DiaryEditorPane::commentRequested, this, &DiaryWindow::addCommentDialog);
    connect(m_editorPane, &DiaryEditorPane::todoRequested, this, &DiaryWindow::insertTodo);
    connect(m_editorPane->formatBar(), &DiaryFormatBar::commandTriggered, this, &DiaryWindow::handleCommand);
    connect(m_editorPane->formatBar(), &DiaryFormatBar::styleSelected, this, &DiaryWindow::applyParagraphStyle);
    connect(m_editorPane->formatBar(), &DiaryFormatBar::fontFamilySelected, this,
            [this](const QString& family) { setEditorFontFamily(family); });
    connect(m_editorPane->formatBar(), &DiaryFormatBar::fontSizeSelected, this,
            [this](const QString& preset) { setEditorFontSizePreset(preset); });
    m_editorPane->formatBar()->setCommands(m_toolbarCommands);
    m_editorPane->formatBar()->setStyleNames(DiaryUi::styleNames(m_styles));
    m_editorPane->formatBar()->setCurrentStyle(m_currentStyle);
    connect(m_editorPane->pageView(), &DiaryPageView::editRequested, this, [this]() {
        setPageViewEnabled(false);
        focusEditor();
    });
    connect(m_editorPane->outline(), &DiaryOutlineWidget::headingActivated, this, &DiaryWindow::onOutlineHeadingActivated);

    DiaryRichText* rich = m_editorPane->richText();
    connect(rich, &ElRichText::textChanged, this, &DiaryWindow::onEditorTextChanged);
    connect(rich, &DiaryRichText::zoomChanged, this, &DiaryWindow::onZoomChanged);
    if (rich->editor() != nullptr) {
        connect(rich->editor(), &QTextEdit::cursorPositionChanged, this, &DiaryWindow::onCursorPositionChanged);
        rich->editor()->installEventFilter(this);
        rich->editor()->viewport()->installEventFilter(this);
    }
    DiaryMarkdownEditor* markdown = m_editorPane->markdownEditor();
    connect(markdown, &DiaryMarkdownEditor::textChanged, this, &DiaryWindow::onEditorTextChanged);
    connect(markdown, &DiaryMarkdownEditor::zoomChanged, this, &DiaryWindow::onZoomChanged);
    if (markdown->source() != nullptr) {
        markdown->source()->installEventFilter(this);
        markdown->source()->viewport()->installEventFilter(this);
        connect(markdown->source(), &QPlainTextEdit::cursorPositionChanged, this, &DiaryWindow::onCursorPositionChanged);
    }

    connect(m_homePage, &DiaryHomePage::newEntryRequested, this, &DiaryWindow::newTodayEntry);
    connect(m_homePage, &DiaryHomePage::entryActivated, this, [this](const QString& id) { openEntry(id, true); });
    connect(m_docsPage, &DiaryDocsPage::entryActivated, this, [this](const QString& id) { openEntry(id, true); });
    connect(m_calendarPage, &DiaryCalendarPage::entryActivated, this, [this](const QString& id) { openEntry(id, true); });
    connect(m_calendarPage, &DiaryCalendarPage::memoRequested, this, &DiaryWindow::onMemoRequested);
    connect(m_calendarPage, &DiaryCalendarPage::lifeCalendarRequested, this, &DiaryWindow::showLifeCalendarDialog);
    connect(m_syncPage, &DiarySyncPage::syncRequested, this, [this]() {
        const int merged = syncToFolder();
        if (merged >= 0) {
            ElMessage::success(merged > 0 ? QStringLiteral("同步完成，合并 %1 篇日记").arg(merged)
                                          : QStringLiteral("同步完成，没有新的变更"), 2000, this);
        }
    });
    connect(m_syncPage, &DiarySyncPage::chooseFolderRequested, this, &DiaryWindow::chooseSyncFolderDialog);
    connect(m_settingsPage, &DiarySettingsPage::skinSelected, this, &DiaryWindow::applySkin);
    connect(m_settingsPage, &DiarySettingsPage::autoSaveToggled, this, &DiaryWindow::setAutoSaveEnabled);
    connect(m_settingsPage, &DiarySettingsPage::toolbarToggled, this, &DiaryWindow::setEditorToolbarVisible);
    connect(m_settingsPage, &DiarySettingsPage::autoTitleToggled, this, [this](bool on) {
        m_autoTitle = on;
        saveConfig();
    });
    connect(m_settingsPage, &DiarySettingsPage::doubleClickRenameToggled, this, [this](bool on) {
        m_doubleClickRename = on;
        saveConfig();
    });
    connect(m_settingsPage, &DiarySettingsPage::rememberListStyleToggled, this, [this](bool on) {
        m_rememberListStyle = on;
        saveConfig();
    });
    connect(m_settingsPage, &DiarySettingsPage::markdownPreviewToggled, this, [this](bool on) {
        m_markdownPreview = on;
        m_editorPane->markdownEditor()->setPreviewVisible(on);
        saveConfig();
    });
    connect(m_settingsPage, &DiarySettingsPage::warmPaperToggled, this, [this](bool on) {
        applyPaper(on ? QStringLiteral("护眼暖纸") : QStringLiteral("白色"));
        m_warmPaper = on;
        m_settingsPage->setWarmPaper(on);
        saveConfig();
    });
    connect(m_settingsPage, &DiarySettingsPage::passwordRequested, this, &DiaryWindow::passwordDialog);
    connect(m_settingsPage, &DiarySettingsPage::syncFolderRequested, this, &DiaryWindow::chooseSyncFolderDialog);

    connect(m_contextMenu, &ElDropdown::command, this, &DiaryWindow::onEntryCommand);
    connect(m_moreMenu, &ElDropdown::command, this, &DiaryWindow::handleCommand);

    DiarySkin::apply(DiarySkin::currentName());
    m_settingsPage->setCurrentSkin(DiarySkin::currentName());
    m_settingsPage->setAutoSave(m_autoSave);
    m_settingsPage->setEditorToolbar(m_editorToolbar);
    m_editorPane->setPaper(currentPaperDef());
    setPage(QStringLiteral("diary"));
    layoutChildren();
}

DiaryWindow::~DiaryWindow() = default;

QString DiaryWindow::configPath() const {
    if (m_dataPath.isEmpty()) return QString();
    return QDir(QFileInfo(m_dataPath).absolutePath()).filePath(QStringLiteral("eldiary-config.json"));
}

QString DiaryWindow::attachmentsRoot() const {
    const QFileInfo info(m_dataPath);
    return QDir(info.absolutePath()).filePath(info.completeBaseName() + QStringLiteral(".attachments"));
}

void DiaryWindow::loadConfig() {
    const QString path = configPath();
    if (path.isEmpty() || !QFile::exists(path)) {
        m_editorPane->formatBar()->setCommands(m_toolbarCommands);
        m_editorPane->formatBar()->setStyleNames(DiaryUi::styleNames(m_styles));
        return;
    }
    QFile file(path);
    if (!file.open(QIODevice::ReadOnly)) return;
    const QJsonDocument document = QJsonDocument::fromJson(file.readAll());
    if (!document.isObject()) return;
    const QJsonObject root = document.object();
    const int configVersion = root.value(QStringLiteral("configVersion")).toInt(1);
    const QString skin = root.value(QStringLiteral("skin")).toString();
    if (!skin.isEmpty()) DiarySkin::apply(skin);
    m_autoSave = root.value(QStringLiteral("autoSave")).toBool(true);
    m_railVisible = root.value(QStringLiteral("railVisible")).toBool(true);
    m_showCalendar = root.value(QStringLiteral("showCalendar")).toBool(true);
    m_showTags = root.value(QStringLiteral("showTags")).toBool(true);
    m_showTree = root.value(QStringLiteral("showTree")).toBool(true);
    // v1 旧配置默认隐藏工具栏；升级到 v2 时改为默认显示，并忽略旧版默认命令列表。
    m_editorToolbar = configVersion >= 2 ? root.value(QStringLiteral("editorToolbar")).toBool(true) : true;
    m_autoTitle = root.value(QStringLiteral("autoTitle")).toBool(false);
    m_doubleClickRename = root.value(QStringLiteral("doubleClickRename")).toBool(false);
    m_rememberListStyle = root.value(QStringLiteral("rememberListStyle")).toBool(true);
    m_markdownPreview = root.value(QStringLiteral("markdownPreview")).toBool(true);
    m_warmPaper = root.value(QStringLiteral("warmPaper")).toBool(false);
    m_outlineVisible = root.value(QStringLiteral("outlineVisible")).toBool(false);
    m_zoom = qBound(50, root.value(QStringLiteral("zoom")).toInt(100), 200);
    m_syncFolder = root.value(QStringLiteral("syncFolder")).toString();
    m_lastSync = root.value(QStringLiteral("lastSync")).toString(QStringLiteral("尚未同步"));
    m_weatherText = root.value(QStringLiteral("weatherText")).toString(QStringLiteral("晴"));
    if (m_weatherText.trimmed().isEmpty()) m_weatherText = QStringLiteral("晴");
    const QByteArray geometry = QByteArray::fromBase64(root.value(QStringLiteral("geometry")).toString().toLatin1());
    if (!geometry.isEmpty()) restoreGeometry(geometry);

    // 自定义模板
    m_templates = defaultTemplates();
    for (const QJsonValue& value : root.value(QStringLiteral("templates")).toArray()) {
        const QJsonObject item = value.toObject();
        DiaryTemplateDef def;
        def.name = item.value(QStringLiteral("name")).toString().trimmed();
        def.description = item.value(QStringLiteral("description")).toString();
        def.content = item.value(QStringLiteral("content")).toString();
        def.builtIn = false;
        if (def.name.isEmpty()) continue;
        bool updated = false;
        for (DiaryTemplateDef& existing : m_templates) {
            if (existing.name == def.name && !existing.builtIn) { existing = def; updated = true; break; }
        }
        if (!updated && findTemplate(m_templates, def.name) == nullptr) m_templates.append(def);
    }
    m_defaultTemplate = root.value(QStringLiteral("defaultTemplate")).toString(QStringLiteral("空白日记"));
    if (findTemplate(m_templates, m_defaultTemplate) == nullptr && !m_templates.isEmpty()) {
        m_defaultTemplate = m_templates.first().name;
    }

    // 自定义纸张
    m_papers = defaultPapers();
    for (const QJsonValue& value : root.value(QStringLiteral("papers")).toArray()) {
        const QJsonObject item = value.toObject();
        DiaryPaperDef paper;
        paper.name = item.value(QStringLiteral("name")).toString().trimmed();
        paper.kind = item.value(QStringLiteral("kind")).toString(QStringLiteral("plain"));
        paper.baseColor = item.value(QStringLiteral("baseColor")).toString(QStringLiteral("#FFFFFF"));
        paper.lineColor = item.value(QStringLiteral("lineColor")).toString(QStringLiteral("#D9E2EC"));
        paper.spacing = qBound(8, item.value(QStringLiteral("spacing")).toInt(28), 64);
        paper.builtIn = false;
        if (paper.name.isEmpty()) continue;
        bool updated = false;
        for (DiaryPaperDef& existing : m_papers) {
            if (existing.name == paper.name && !existing.builtIn) { existing = paper; updated = true; break; }
        }
        if (!updated && findPaper(m_papers, paper.name) == nullptr) m_papers.append(paper);
    }
    m_defaultPaper = root.value(QStringLiteral("defaultPaper")).toString(
        m_warmPaper ? QStringLiteral("护眼暖纸") : QStringLiteral("白色"));
    if (findPaper(m_papers, m_defaultPaper) == nullptr && !m_papers.isEmpty()) m_defaultPaper = m_papers.first().name;

    // 自定义段落样式
    m_styles = defaultStyles();
    for (const QJsonValue& value : root.value(QStringLiteral("styles")).toArray()) {
        const QJsonObject item = value.toObject();
        DiaryStyleDef style;
        style.name = item.value(QStringLiteral("name")).toString().trimmed();
        style.headingLevel = qBound(0, item.value(QStringLiteral("headingLevel")).toInt(0), 4);
        style.fontScale = qBound(0.6, item.value(QStringLiteral("fontScale")).toDouble(1.0), 3.0);
        style.bold = item.value(QStringLiteral("bold")).toBool(false);
        style.italic = item.value(QStringLiteral("italic")).toBool(false);
        style.underline = item.value(QStringLiteral("underline")).toBool(false);
        style.strikeOut = item.value(QStringLiteral("strikeOut")).toBool(false);
        style.alignment = qBound(0, item.value(QStringLiteral("alignment")).toInt(0), 2);
        style.color = item.value(QStringLiteral("color")).toString();
        style.lineHeight = qBound(80.0, item.value(QStringLiteral("lineHeight")).toDouble(135.0), 300.0);
        style.quote = item.value(QStringLiteral("quote")).toBool(false);
        style.code = item.value(QStringLiteral("code")).toBool(false);
        style.builtIn = false;
        if (style.name.isEmpty()) continue;
        bool updated = false;
        for (DiaryStyleDef& existing : m_styles) {
            if (existing.name == style.name && !existing.builtIn) { existing = style; updated = true; break; }
        }
        if (!updated && findStyle(m_styles, style.name) == nullptr) m_styles.append(style);
    }

    // 自定义工具栏（v1 配置里的默认列表缺少字体字号 / 剪贴板 / 插入按钮，升级时重置为新默认）
    m_toolbarCommands = defaultToolbarCommands();
    if (configVersion >= 2) {
        const QJsonArray commandArray = root.value(QStringLiteral("toolbarCommands")).toArray();
        if (!commandArray.isEmpty()) {
            QSet<QString> known;
            for (const auto& item : allToolbarCommands()) known.insert(item.first);
            QStringList loaded;
            for (const QJsonValue& value : commandArray) {
                const QString command = value.toString();
                if (known.contains(command) && !loaded.contains(command)) loaded.append(command);
            }
            if (!loaded.isEmpty()) m_toolbarCommands = loaded;
        }
    }
    m_birthDate = QDate::fromString(root.value(QStringLiteral("birthDate")).toString(), QStringLiteral("yyyy-MM-dd"));

    m_sidebar->setSectionsVisible(m_showCalendar, m_showTags, m_showTree);
    m_editorPane->setFormatBarVisible(m_editorToolbar);
    m_editorPane->setOutlineVisible(m_outlineVisible);
    m_editorPane->markdownEditor()->setPreviewVisible(m_markdownPreview);
    m_editorPane->formatBar()->setCommands(m_toolbarCommands);
    m_editorPane->formatBar()->setStyleNames(DiaryUi::styleNames(m_styles));
    m_editorPane->formatBar()->setCurrentStyle(m_currentStyle);
    m_settingsPage->setWarmPaper(m_warmPaper);
}

void DiaryWindow::saveConfig() const {
    const QString path = configPath();
    if (path.isEmpty()) return;
    QJsonObject root;
    root.insert(QStringLiteral("configVersion"), 2);
    root.insert(QStringLiteral("skin"), DiarySkin::currentName());
    root.insert(QStringLiteral("autoSave"), m_autoSave);
    root.insert(QStringLiteral("railVisible"), m_railVisible);
    root.insert(QStringLiteral("showCalendar"), m_showCalendar);
    root.insert(QStringLiteral("showTags"), m_showTags);
    root.insert(QStringLiteral("showTree"), m_showTree);
    root.insert(QStringLiteral("editorToolbar"), m_editorToolbar);
    root.insert(QStringLiteral("autoTitle"), m_autoTitle);
    root.insert(QStringLiteral("doubleClickRename"), m_doubleClickRename);
    root.insert(QStringLiteral("rememberListStyle"), m_rememberListStyle);
    root.insert(QStringLiteral("markdownPreview"), m_markdownPreview);
    root.insert(QStringLiteral("warmPaper"), m_warmPaper);
    root.insert(QStringLiteral("outlineVisible"), m_outlineVisible);
    root.insert(QStringLiteral("zoom"), m_zoom);
    root.insert(QStringLiteral("syncFolder"), m_syncFolder);
    root.insert(QStringLiteral("lastSync"), m_lastSync);
    root.insert(QStringLiteral("weatherText"), m_weatherText);
    root.insert(QStringLiteral("defaultTemplate"), m_defaultTemplate);
    root.insert(QStringLiteral("defaultPaper"), m_defaultPaper);
    if (m_birthDate.isValid()) root.insert(QStringLiteral("birthDate"), m_birthDate.toString(QStringLiteral("yyyy-MM-dd")));
    QJsonArray templateArray;
    for (const DiaryTemplateDef& def : m_templates) {
        if (def.builtIn) continue;
        QJsonObject item;
        item.insert(QStringLiteral("name"), def.name);
        item.insert(QStringLiteral("description"), def.description);
        item.insert(QStringLiteral("content"), def.content);
        templateArray.append(item);
    }
    root.insert(QStringLiteral("templates"), templateArray);
    QJsonArray paperArray;
    for (const DiaryPaperDef& paper : m_papers) {
        if (paper.builtIn) continue;
        QJsonObject item;
        item.insert(QStringLiteral("name"), paper.name);
        item.insert(QStringLiteral("kind"), paper.kind);
        item.insert(QStringLiteral("baseColor"), paper.baseColor);
        item.insert(QStringLiteral("lineColor"), paper.lineColor);
        item.insert(QStringLiteral("spacing"), paper.spacing);
        paperArray.append(item);
    }
    root.insert(QStringLiteral("papers"), paperArray);
    QJsonArray styleArray;
    for (const DiaryStyleDef& style : m_styles) {
        if (style.builtIn) continue;
        QJsonObject item;
        item.insert(QStringLiteral("name"), style.name);
        item.insert(QStringLiteral("headingLevel"), style.headingLevel);
        item.insert(QStringLiteral("fontScale"), style.fontScale);
        item.insert(QStringLiteral("bold"), style.bold);
        item.insert(QStringLiteral("italic"), style.italic);
        item.insert(QStringLiteral("underline"), style.underline);
        item.insert(QStringLiteral("strikeOut"), style.strikeOut);
        item.insert(QStringLiteral("alignment"), style.alignment);
        item.insert(QStringLiteral("color"), style.color);
        item.insert(QStringLiteral("lineHeight"), style.lineHeight);
        item.insert(QStringLiteral("quote"), style.quote);
        item.insert(QStringLiteral("code"), style.code);
        styleArray.append(item);
    }
    root.insert(QStringLiteral("styles"), styleArray);
    QJsonArray commandArray;
    for (const QString& command : m_toolbarCommands) commandArray.append(command);
    root.insert(QStringLiteral("toolbarCommands"), commandArray);
    root.insert(QStringLiteral("geometry"), QString::fromLatin1(saveGeometry().toBase64()));
    QSaveFile file(path);
    if (!file.open(QIODevice::WriteOnly)) return;
    file.write(QJsonDocument(root).toJson(QJsonDocument::Indented));
    file.commit();
}

bool DiaryWindow::loadNotebook(const QString& path, bool createIfMissing, const QString& password) {
    const QFileInfo info(path);
    if (!info.absolutePath().isEmpty()) QDir().mkpath(info.absolutePath());
    DiaryNotebook loadedNotebook;
    QString loadedPassword;
    QString error;
    if (info.exists()) {
        const bool encrypted = DiaryNotebook::isEncryptedFile(path);
        if (encrypted && password.isEmpty()) {
            ElPlus::ElMessage::error(QStringLiteral("日记本已加密，请输入密码"), 2400, this);
            return false;
        }
        if (!DiaryNotebook::loadFromFile(path, &loadedNotebook, &error, password)) {
            showError(error);
            return false;
        }
        if (encrypted) loadedPassword = password;
    } else if (createIfMissing) {
        loadedNotebook = DiaryNotebook::createSample();
        if (!loadedNotebook.saveToFile(path, &error, QString())) {
            showError(error);
            return false;
        }
    } else {
        showError(QStringLiteral("未找到日记本文件：%1").arg(path));
        return false;
    }
    // 读取成功后再替换当前状态，失败时不会破坏用户正在编辑的日记本。
    m_dataPath = path;
    m_password = loadedPassword;
    m_notebook = loadedNotebook;
    m_notebook.filePath = path;
    if (m_notebook.entries.isEmpty()) {
        m_notebook.addEntry(QDate::currentDate(), QStringLiteral("欢迎使用 eDiary！"),
                            QStringLiteral("<p style=\"font-size:13px;\">开始记录今天吧。</p>"));
    }
    m_dirty = false;
    m_currentId.clear();
    m_zoom = 100;
    m_lastBackupTime = QDateTime();
    m_lastFindText.clear();
    m_cursorMemory.clear();
    m_scrollMemory.clear();
    m_saveTimer->stop();
    m_forceSaveTimer->stop();
    m_editorIdleTimer->stop();
    const QString baseDir = QFileInfo(path).absolutePath();
    m_editorPane->richText()->setBaseDirectory(baseDir);
    m_editorPane->markdownEditor()->setBaseDirectory(baseDir);
    m_editorPane->richText()->setZoomPercent(100);
    m_editorPane->markdownEditor()->setZoomPercent(100);
    m_sidebar->setFilterText(QString());
    m_searchText.clear();
    loadConfig();
    m_editorPane->richText()->setZoomPercent(m_zoom);
    m_editorPane->markdownEditor()->setZoomPercent(m_zoom);
    m_settingsPage->setCurrentSkin(DiarySkin::currentName());
    if (!m_syncFolder.isEmpty()) m_syncTimer->start();
    setFilterMode(DiaryTreeWidget::Mode::All);
    refreshAll();
    QString initialId;
    for (const DiaryEntry& entry : m_notebook.entries) {
        if (!entry.deleted && entry.title.contains(QStringLiteral("欢迎使用"))) {
            initialId = entry.id;
            break;
        }
    }
    if (initialId.isEmpty()) {
        const QList<const DiaryEntry*> sorted = m_notebook.sortedDiaryEntries();
        if (!sorted.isEmpty()) initialId = sorted.first()->id;
    }
    if (!initialId.isEmpty()) openEntry(initialId, true);
    m_statusBar->setLeftText(m_password.isEmpty() ? QStringLiteral("本地模式。(离线存储)")
                                                  : QStringLiteral("已加密。(本地存储)"));
    m_statusBar->setSaveState(QStringLiteral("已保存"));
    setPage(QStringLiteral("diary"));
    updateWindowTitle();
    focusEditor();
    m_memoTimer->start();
    checkDueMemos();
    return true;
}

void DiaryWindow::createNewNotebook() {
    if (m_dataPath.isEmpty()) return;
    if (QFile::exists(m_dataPath)) DiaryNotebook::createBackup(m_dataPath);
    m_notebook = DiaryNotebook();
    const QString id = m_notebook.addEntry(
        QDate::currentDate(), QStringLiteral("欢迎使用 eDiary！"),
        QStringLiteral("<p style=\"font-size:13px;\">这是一个新的日记本，开始记录今天吧。</p>"));
    m_notebook.filePath = m_dataPath;
    QString error;
    if (!m_notebook.saveToFile(m_dataPath, &error, m_password)) {
        showError(error);
        return;
    }
    m_currentId.clear();
    m_dirty = false;
    m_lastBackupTime = QDateTime();
    m_cursorMemory.clear();
    m_scrollMemory.clear();
    refreshAll();
    openEntry(id, true);
    m_statusBar->setSaveState(QStringLiteral("已保存"));
    updateWindowTitle();
}

bool DiaryWindow::saveNotebook(bool showMessage) {
    if (m_dataPath.isEmpty()) return false;
    syncCurrentEntryFromEditor();
    const bool hadFile = QFile::exists(m_dataPath);
    const QDateTime now = QDateTime::currentDateTime();
    // 自动保存不轮转备份；首次保存、手动保存（Ctrl+S）或距上次备份超过 5 分钟时保留一份历史快照。
    const bool shouldBackup = hadFile && (showMessage || !m_lastBackupTime.isValid()
                                          || m_lastBackupTime.secsTo(now) >= 300);
    if (shouldBackup) {
        if (!DiaryNotebook::createBackup(m_dataPath).isEmpty()) m_lastBackupTime = now;
    }
    QString error;
    if (!m_notebook.saveToFile(m_dataPath, &error, m_password)) {
        showError(error);
        return false;
    }
    m_notebook.filePath = m_dataPath;
    m_dirty = false;
    m_saveTimer->stop();
    m_forceSaveTimer->stop();
    m_titleBar->setDirty(false);
    m_statusBar->setSaveState(QStringLiteral("已保存"));
    m_statusBar->setLeftText(m_password.isEmpty() ? QStringLiteral("本地模式。(离线存储)")
                                                  : QStringLiteral("已加密。(本地存储)"));
    updateWindowTitle();
    updateAttachBar();
    if (showMessage) {
        refreshPages();
        saveConfig();
        ElMessage::success(QStringLiteral("已保存"), 1400, this);
    }
    return true;
}

bool DiaryWindow::setNotebookPassword(const QString& newPassword, QString* error) {
    if (m_dataPath.isEmpty()) return false;
    syncCurrentEntryFromEditor();
    if (QFile::exists(m_dataPath)) {
        if (!DiaryNotebook::createBackup(m_dataPath).isEmpty()) m_lastBackupTime = QDateTime::currentDateTime();
    }
    QString saveError;
    if (!m_notebook.saveToFile(m_dataPath, &saveError, newPassword)) {
        if (error) *error = saveError;
        showError(saveError);
        return false;
    }
    m_password = newPassword;
    m_dirty = false;
    m_titleBar->setDirty(false);
    m_statusBar->setLeftText(m_password.isEmpty() ? QStringLiteral("本地模式。(离线存储)")
                                                  : QStringLiteral("已加密。(本地存储)"));
    m_statusBar->setSaveState(QStringLiteral("已保存"));
    refreshPages();
    updateWindowTitle();
    saveConfig();
    return true;
}

void DiaryWindow::layoutChildren() {
    const int w = width();
    const int h = height();
    m_titleBar->setGeometry(0, 0, w, DiaryTitleBar::barHeight());
    m_menuBar->setGeometry(0, DiaryTitleBar::barHeight(), w, DiaryMenuBar::barHeight());
    const int bodyTop = DiaryTitleBar::barHeight() + DiaryMenuBar::barHeight();
    const int bodyH = qMax(80, h - bodyTop - DiaryStatusBar::barHeight());
    m_navRail->setGeometry(0, bodyTop, DiaryNavRail::railWidth(), bodyH);
    m_navRail->setVisible(m_railVisible);
    m_statusBar->setGeometry(0, h - DiaryStatusBar::barHeight(), w, DiaryStatusBar::barHeight());
    const int x = m_railVisible ? DiaryNavRail::railWidth() : 0;
    const bool diaryPage = m_page == QLatin1String("diary");
    m_sidebar->setVisible(diaryPage);
    m_editorPane->setVisible(diaryPage);
    m_sidebar->setGeometry(x, bodyTop, DiarySidebar::sidebarWidth(), bodyH);
    m_editorPane->setGeometry(x + DiarySidebar::sidebarWidth(), bodyTop,
                              qMax(100, w - x - DiarySidebar::sidebarWidth()), bodyH);

    const QList<QPair<QString, QWidget*>> pages = {
        {QStringLiteral("home"), m_homePage},
        {QStringLiteral("docs"), m_docsPage},
        {QStringLiteral("calendar"), m_calendarPage},
        {QStringLiteral("sync"), m_syncPage},
        {QStringLiteral("settings"), m_settingsPage},
        {QStringLiteral("account"), m_accountPage},
    };
    for (const auto& item : pages) {
        QWidget* page = item.second;
        page->setGeometry(x, bodyTop, qMax(100, w - x), bodyH);
        page->setVisible(!diaryPage && item.first == m_page);
    }
}

void DiaryWindow::resizeEvent(QResizeEvent* event) {
    QWidget::resizeEvent(event);
    layoutChildren();
}

void DiaryWindow::closeEvent(QCloseEvent* event) {
    if (m_dirty && !saveNotebook(false)) {
        event->ignore();
        return;
    }
    saveConfig();
    event->accept();
}

void DiaryWindow::refreshPages() {
    m_homePage->setNotebook(&m_notebook);
    m_homePage->setDataPath(m_dataPath);
    m_docsPage->setNotebook(&m_notebook);
    m_calendarPage->setNotebook(&m_notebook);
    m_syncPage->setDataPath(m_dataPath);
    m_syncPage->setSyncFolder(m_syncFolder);
    m_syncPage->setLastSync(m_lastSync);
    m_syncPage->setAutoSync(!m_syncFolder.isEmpty());
    m_syncPage->setStatus(m_syncFolder.isEmpty()
                              ? QStringLiteral("尚未配置同步文件夹（点击“选择同步文件夹”设置）")
                              : QStringLiteral("同步文件夹已配置：%1").arg(m_syncFolder));
    m_accountPage->setNotebook(&m_notebook);
    m_accountPage->setDataPath(m_dataPath);
    m_accountPage->setEncrypted(!m_password.isEmpty());
    m_accountPage->setFileSize(QFileInfo(m_dataPath).size());
    m_settingsPage->setCurrentSkin(DiarySkin::currentName());
    m_settingsPage->setAutoSave(m_autoSave);
    m_settingsPage->setEditorToolbar(m_editorToolbar);
    m_settingsPage->setAutoTitle(m_autoTitle);
    m_settingsPage->setDoubleClickRename(m_doubleClickRename);
    m_settingsPage->setRememberListStyle(m_rememberListStyle);
    m_settingsPage->setMarkdownPreview(m_markdownPreview);
    m_settingsPage->setWarmPaper(m_warmPaper);
    m_settingsPage->setPasswordEnabled(!m_password.isEmpty());
    m_settingsPage->setSyncFolder(m_syncFolder);
}

void DiaryWindow::refreshAll() {
    m_sidebar->setNotebook(&m_notebook);
    m_sidebar->tree()->refresh();
    m_sidebar->tags()->update();
    m_sidebar->calendar()->update();
    refreshPages();
    updateAttachBar();
    updateStatus();
    m_titleBar->update();
    m_menuBar->update();
    m_navRail->update();
    m_sidebar->update();
    m_editorPane->update();
    m_statusBar->update();
}

void DiaryWindow::updateWindowTitle() {
    const QString file = m_dataPath.isEmpty() ? QStringLiteral("我的日记本.db") : QFileInfo(m_dataPath).fileName();
    const QString title = QStringLiteral("eDiary - %1").arg(file);
    m_titleBar->setWindowTitleText(title);
    m_titleBar->setDirty(m_dirty);
    setWindowTitle(title);
}

QString DiaryWindow::currentEditorContent() const {
    if (m_editorPane->markdownMode()) {
        return m_editorPane->markdownEditor()->markdown();
    }
    if (m_editorPane->richText()->editor() != nullptr) return m_editorPane->richText()->html();
    const DiaryEntry* entry = m_notebook.findEntry(m_currentId);
    return entry != nullptr ? entry->html : QString();
}

void DiaryWindow::setEditorContent(const QString& content) {
    if (m_editorPane->markdownMode()) {
        m_editorPane->markdownEditor()->setMarkdown(content);
    } else if (m_editorPane->richText()->editor() != nullptr) {
        QSignalBlocker blocker(m_editorPane->richText());
        m_editorPane->richText()->setHtml(content);
        m_editorPane->richText()->syncImageResources();
    }
}

void DiaryWindow::syncCurrentEntryFromEditor() {
    if (m_loading || m_currentId.isEmpty()) return;
    DiaryEntry* entry = m_notebook.findEntry(m_currentId);
    if (entry == nullptr || entry->deleted) return;
    const QString content = currentEditorContent();
    if (entry->html == content) return;
    entry->html = content;
    entry->updated = QDateTime::currentDateTime();
    if (m_autoTitle) {
        QString plain = entry->markdown ? DiaryNotebook::markdownPlainText(content)
                                        : DiaryNotebook::plainText(content);
        QString firstLine = plain.section(QLatin1Char('\n'), 0, 0).trimmed();
        if (firstLine.size() > 24) firstLine = firstLine.left(24) + QStringLiteral("…");
        if (!firstLine.isEmpty() && (entry->title.isEmpty() || entry->title == QStringLiteral("无标题"))) {
            entry->title = firstLine;
            m_editorPane->tabBar()->setEntry(entry);
        }
    }
}

void DiaryWindow::saveEntryViewState(const QString& id) {
    if (id.isEmpty()) return;
    if (m_editorPane->markdownMode()) {
        QPlainTextEdit* source = m_editorPane->markdownEditor()->source();
        if (source == nullptr) return;
        m_cursorMemory.insert(id, source->textCursor().position());
        m_scrollMemory.insert(id, source->verticalScrollBar()->value());
    } else if (QTextEdit* editor = m_editorPane->richText()->editor()) {
        m_cursorMemory.insert(id, editor->textCursor().position());
        m_scrollMemory.insert(id, editor->verticalScrollBar()->value());
    }
}

void DiaryWindow::restoreEntryViewState(const QString& id) {
    if (id.isEmpty() || !m_cursorMemory.contains(id)) return;
    const int position = m_cursorMemory.value(id);
    const int scroll = m_scrollMemory.value(id, 0);
    if (m_editorPane->markdownMode()) {
        QPlainTextEdit* source = m_editorPane->markdownEditor()->source();
        if (source == nullptr) return;
        QTextCursor cursor = source->textCursor();
        cursor.setPosition(qBound(0, position, qMax(0, source->document()->characterCount() - 1)));
        source->setTextCursor(cursor);
        QTimer::singleShot(0, source, [source, scroll]() {
            source->verticalScrollBar()->setValue(scroll);
        });
    } else if (QTextEdit* editor = m_editorPane->richText()->editor()) {
        QTextCursor cursor = editor->textCursor();
        cursor.setPosition(qBound(0, position, qMax(0, editor->document()->characterCount() - 1)));
        editor->setTextCursor(cursor);
        QTimer::singleShot(0, editor, [editor, scroll]() {
            editor->verticalScrollBar()->setValue(scroll);
        });
    }
}

void DiaryWindow::flushEditorUpdates() {
    if (m_loading || m_currentId.isEmpty()) return;
    const DiaryEntry* entry = m_notebook.findEntry(m_currentId);
    if (entry == nullptr || entry->deleted) return;
    syncCurrentEntryFromEditor();
    updateStatus();
    updateAttachBar();
    if (DiaryEntry* current = m_notebook.findEntry(m_currentId)) {
        m_editorPane->outline()->setContent(current);
    }
}

void DiaryWindow::updateCursorStatus() {
    if (m_editorPane == nullptr) return;
    if (m_editorPane->markdownMode()) {
        m_editorPane->formatBar()->setFontControlsEnabled(false);
        QPlainTextEdit* source = m_editorPane->markdownEditor()->source();
        if (source == nullptr) return;
        const QTextCursor cursor = source->textCursor();
        m_statusBar->setLineColumn(cursor.blockNumber() + 1, cursor.positionInBlock() + 1);
    } else if (QTextEdit* editor = m_editorPane->richText()->editor()) {
        const QTextCursor cursor = editor->textCursor();
        m_statusBar->setLineColumn(cursor.blockNumber() + 1, cursor.positionInBlock() + 1);
        const QTextBlock block = cursor.block();
        const int heading = block.blockFormat().headingLevel();
        QString style = QStringLiteral("普通");
        if (heading > 0) style = QStringLiteral("标题 %1").arg(heading);
        else if (block.textList() != nullptr) {
            style = block.textList()->format().style() == QTextListFormat::ListDecimal
                ? QStringLiteral("有序列表") : QStringLiteral("无序列表");
        } else if (isQuoteBlock(block)) style = QStringLiteral("引用");
        else if (isCodeBlock(block)) style = QStringLiteral("代码块");
        m_statusBar->setStyleText(style);
        QString styleName = QStringLiteral("正文");
        if (heading >= 1 && heading <= 4) styleName = QStringLiteral("标题 %1").arg(heading);
        else if (block.textList() != nullptr) styleName = QStringLiteral("正文");
        else if (isQuoteBlock(block)) styleName = QStringLiteral("引用");
        else if (isCodeBlock(block)) styleName = QStringLiteral("代码块");
        if (findStyle(m_styles, styleName) != nullptr) {
            m_currentStyle = styleName;
            m_statusBar->setStyleText(styleName);
            m_editorPane->formatBar()->setCurrentStyle(styleName);
        }
        const QTextCharFormat charFormat = cursor.charFormat();
        QString family;
        if (charFormat.hasProperty(QTextFormat::FontFamilies)) {
            const QStringList families = charFormat.fontFamilies().toStringList();
            if (!families.isEmpty()) family = families.first();
        }
        if (family.isEmpty()) family = charFormat.font().family();
        if (family.isEmpty()) family = editor->font().family();
        m_editorPane->formatBar()->setCurrentFontFamily(fontFamilyDisplayName(family));
        double points = charFormat.fontPointSize();
        if (points <= 0.0) points = charFormat.font().pointSizeF();
        if (points <= 0.0) points = editor->font().pointSizeF();
        if (points <= 0.0) points = 12.0;
        m_editorPane->formatBar()->setCurrentFontSize(fontSizePresetNameForPoints(points));
        m_editorPane->formatBar()->setFontControlsEnabled(true);
    }
    m_statusBar->update();
}

void DiaryWindow::updateAttachBar() {
    DiaryEntry* entry = m_notebook.findEntry(m_currentId);
    if (entry == nullptr) {
        m_editorPane->setAttachCounts(0, 0, 0, 0);
        m_editorPane->setTagHint(QStringLiteral("(点击添加标签)"));
        return;
    }
    int links = 0;
    int comments = 0;
    for (const DiaryAttachment& attachment : entry->attachments) {
        if (attachment.kind == QLatin1String("comment")) ++comments;
        else ++links;
    }
    const QString text = entry->markdown ? DiaryNotebook::markdownPlainText(entry->html)
                                         : DiaryNotebook::plainText(entry->html);
    int todos = 0;
    for (const QString& line : text.split(QLatin1Char('\n'))) {
        bool done = false;
        if (parseTodoLine(line, &done) && !done) ++todos;
    }
    m_editorPane->setAttachCounts(links, comments, todos, entry->tags.size());
    m_editorPane->setTagHint(entry->tags.isEmpty() ? QStringLiteral("(点击添加标签)")
                                                   : entry->tags.join(QStringLiteral(" / ")));
}

void DiaryWindow::updateStatus() {
    if (m_editorPane == nullptr) return;
    if (m_editorPane->markdownMode()) {
        QPlainTextEdit* source = m_editorPane->markdownEditor()->source();
        if (source == nullptr) return;
        const QString plain = DiaryNotebook::markdownPlainText(source->toPlainText());
        m_statusBar->setWordCount(DiaryNotebook::plainWordCount(plain));
    } else {
        QTextEdit* editor = m_editorPane->richText()->editor();
        if (editor == nullptr) return;
        m_statusBar->setWordCount(DiaryNotebook::plainWordCount(editor->toPlainText()));
    }
    updateCursorStatus();
    m_statusBar->setZoomPercent(m_zoom);
    m_statusBar->update();
}

void DiaryWindow::openEntry(const QString& id, bool ensureVisible) {
    const DiaryEntry* entry = m_notebook.findEntry(id);
    if (entry == nullptr) return;
    if (!m_currentId.isEmpty() && m_currentId != id) {
        saveEntryViewState(m_currentId);
        if (m_dirty) saveNotebook(false);
    }
    if (m_page != QLatin1String("diary")) setPage(QStringLiteral("diary"));
    m_editorIdleTimer->stop();
    m_saveTimer->stop();
    m_forceSaveTimer->stop();
    m_currentId = id;
    m_loading = true;
    m_editorPane->setEntry(entry);
    if (!entry->paper.isEmpty() && findPaper(m_papers, entry->paper) != nullptr) {
        m_currentPaperName = entry->paper;
    } else {
        m_currentPaperName = findPaper(m_papers, m_defaultPaper) != nullptr
            ? m_defaultPaper
            : (m_papers.isEmpty() ? QStringLiteral("白色") : m_papers.first().name);
    }
    applyPaperStyle();
    m_currentStyle = QStringLiteral("正文");
    m_editorPane->formatBar()->setCurrentStyle(m_currentStyle);
    if (m_editorPane->richText()->editor() != nullptr) {
        m_editorPane->richText()->editor()->setReadOnly(entry->deleted);
    }
    if (m_editorPane->markdownEditor()->source() != nullptr) {
        m_editorPane->markdownEditor()->source()->setReadOnly(entry->deleted);
    }
    m_editorPane->outline()->setContent(entry);
    m_editorPane->markdownEditor()->setPreviewVisible(m_markdownPreview);
    m_loading = false;
    m_sidebar->setCurrentEntry(id);
    if (ensureVisible) {
        m_sidebar->calendar()->setMonth(entry->date().year(), entry->date().month());
        m_sidebar->setSelectedDate(entry->date());
        m_sidebar->tree()->ensureEntryVisible(id);
    }
    m_dirty = false;
    m_titleBar->setDirty(false);
    m_statusBar->setSaveState(entry->deleted ? QStringLiteral("已删除") : QStringLiteral("已保存"));
    m_statusBar->setLeftText(entry->deleted ? QStringLiteral("已删除（回收站）")
                             : (entry->markdown ? QStringLiteral("Markdown 编辑模式")
                                                : QStringLiteral("富文本编辑模式")));
    updateAttachBar();
    updateStatus();
    updateWindowTitle();
    restoreEntryViewState(id);
    if (m_editorPane->pageViewEnabled()) refreshPageView();
}

QString DiaryWindow::createEntry(const QDate& date, const QString& title, const QString& html) {
    if (m_dirty) saveNotebook(false);
    const QString id = m_notebook.addEntry(date, title.isEmpty() ? QStringLiteral("无标题") : title, html);
    setFilterMode(DiaryTreeWidget::Mode::All);
    refreshAll();
    openEntry(id, true);
    saveNotebook(false);
    return id;
}

QDate DiaryWindow::currentEntryDate() const {
    const DiaryEntry* entry = m_notebook.findEntry(m_currentId);
    return entry != nullptr ? entry->date() : QDate::currentDate();
}

void DiaryWindow::setPage(const QString& page) {
    static const QStringList pages = {QStringLiteral("diary"), QStringLiteral("home"), QStringLiteral("docs"),
                                      QStringLiteral("calendar"), QStringLiteral("sync"), QStringLiteral("settings"),
                                      QStringLiteral("account")};
    if (!pages.contains(page)) return;
    if (m_page == QLatin1String("diary") && page != QLatin1String("diary") && m_dirty) saveNotebook(false);
    m_page = page;
    m_navRail->setSelectedPage(page);
    if (page == QLatin1String("calendar")) {
        const QDate date = currentEntryDate();
        m_calendarPage->setMonth(date.year(), date.month());
        m_calendarPage->setSelectedDate(date);
    }
    if (page == QLatin1String("settings") || page == QLatin1String("account") || page == QLatin1String("sync")
        || page == QLatin1String("home") || page == QLatin1String("docs") || page == QLatin1String("calendar")) {
        refreshPages();
    }
    layoutChildren();
    update();
}

void DiaryWindow::applySkin(const QString& name) {
    DiarySkin::apply(name);
    m_settingsPage->setCurrentSkin(DiarySkin::currentName());
    applyPaperStyle();
    refreshAll();
    updateWindowTitle();
    saveConfig();
}

void DiaryWindow::setAutoSaveEnabled(bool enabled) {
    m_autoSave = enabled;
    if (!enabled) m_saveTimer->stop();
    m_settingsPage->setAutoSave(enabled);
    saveConfig();
}

void DiaryWindow::setEditorToolbarVisible(bool visible) {
    m_editorToolbar = visible;
    m_editorPane->setFormatBarVisible(visible);
    m_settingsPage->setEditorToolbar(visible);
    saveConfig();
}

void DiaryWindow::setOutlineVisible(bool visible) {
    m_outlineVisible = visible;
    m_editorPane->setOutlineVisible(visible);
    if (visible) {
        if (const DiaryEntry* entry = m_notebook.findEntry(m_currentId)) {
            m_editorPane->outline()->setContent(entry);
        }
    }
    saveConfig();
}

void DiaryWindow::setRailVisible(bool visible) {
    m_railVisible = visible;
    layoutChildren();
    saveConfig();
}

void DiaryWindow::setAlwaysOnTop(bool on) {
    m_alwaysOnTop = on;
    const bool wasVisible = isVisible();
    setWindowFlag(Qt::WindowStaysOnTopHint, on);
    if (wasVisible) show();
}

void DiaryWindow::toggleFullScreen() {
    m_fullscreen = !m_fullscreen;
    if (m_fullscreen) showFullScreen();
    else showNormal();
    layoutChildren();
}

void DiaryWindow::focusEditor() {
    if (m_editorPane == nullptr) return;
    const DiaryEntry* entry = m_notebook.findEntry(m_currentId);
    if (entry != nullptr && entry->deleted) return;
    if (m_editorPane->markdownMode()) {
        if (QPlainTextEdit* source = m_editorPane->markdownEditor()->source()) source->setFocus();
    } else if (QTextEdit* editor = m_editorPane->richText()->editor()) {
        editor->setFocus();
    }
}

void DiaryWindow::insertHtmlAtCursor(const QString& html) {
    if (m_editorPane->markdownMode()) {
        const QString markdown = DiaryNotebook::htmlToMarkdown(html);
        insertPlainTextAtCursor(markdown);
        return;
    }
    QTextEdit* editor = m_editorPane->richText()->editor();
    if (editor == nullptr) return;
    QTextCursor cursor = editor->textCursor();
    cursor.insertHtml(html);
    editor->setTextCursor(cursor);
    editor->setFocus();
}

void DiaryWindow::insertPlainTextAtCursor(const QString& text) {
    if (m_editorPane->markdownMode()) {
        if (QPlainTextEdit* source = m_editorPane->markdownEditor()->source()) {
            source->insertPlainText(text);
            source->setFocus();
        }
        return;
    }
    QTextEdit* editor = m_editorPane->richText()->editor();
    if (editor == nullptr) return;
    QTextCursor cursor = editor->textCursor();
    cursor.insertText(text);
    editor->setTextCursor(cursor);
    editor->setFocus();
}

bool DiaryWindow::isMarkdownMode() const {
    return m_editorPane != nullptr && m_editorPane->markdownMode();
}

bool DiaryWindow::outlineVisible() const {
    return m_editorPane != nullptr && m_editorPane->outlineVisible();
}

bool DiaryWindow::toggleMarkdownMode() {
    if (m_currentId.isEmpty()) return false;
    DiaryEntry* entry = m_notebook.findEntry(m_currentId);
    if (entry == nullptr || entry->deleted) return false;
    if (m_editorPane->pageViewEnabled()) setPageViewEnabled(false);
    const bool wasMarkdown = entry->markdown;
    if (wasMarkdown) {
        const QString markdown = m_editorPane->markdownEditor()->markdown();
        entry->html = DiaryNotebook::markdownToHtml(markdown);
        entry->markdown = false;
        m_editorPane->setMarkdownMode(false);
        if (m_editorPane->richText()->editor() != nullptr) {
            QSignalBlocker blocker(m_editorPane->richText());
            m_editorPane->richText()->setHtml(entry->html);
            m_editorPane->richText()->syncImageResources();
            m_editorPane->richText()->editor()->setReadOnly(false);
        }
    } else {
        const QString html = m_editorPane->richText()->html();
        entry->html = DiaryNotebook::htmlToMarkdown(html);
        entry->markdown = true;
        m_editorPane->setMarkdownMode(true, entry->html);
        if (m_editorPane->markdownEditor()->source() != nullptr) {
            m_editorPane->markdownEditor()->source()->setReadOnly(false);
        }
    }
    entry->updated = QDateTime::currentDateTime();
    m_editorPane->outline()->setContent(entry);
    m_dirty = true;
    m_titleBar->setDirty(true);
    m_editorIdleTimer->stop();
    updateStatus();
    updateAttachBar();
    m_statusBar->setLeftText(entry->markdown ? QStringLiteral("Markdown 编辑模式") : QStringLiteral("富文本编辑模式"));
    return entry->markdown;
}

bool DiaryWindow::toggleDocumentMode() {
    if (m_currentId.isEmpty()) return false;
    DiaryEntry* entry = m_notebook.findEntry(m_currentId);
    if (entry == nullptr) return false;
    syncCurrentEntryFromEditor();
    m_notebook.toggleDocument(entry->id);
    const bool document = entry->document;
    refreshAll();
    saveNotebook(false);
    ElMessage::info(document ? QStringLiteral("已移动为文档") : QStringLiteral("已移回日记"),
                    1300, this);
    return document;
}

bool DiaryWindow::exportPdfFile(const QString& path, const QString& entryId) {
    syncCurrentEntryFromEditor();
    QString error;
    if (m_notebook.exportPdf(path, entryId, &error)) {
        ElMessage::success(QStringLiteral("PDF 导出成功"), 1600, this);
        return true;
    }
    showError(error);
    return false;
}

bool DiaryWindow::exportMarkdownFile(const QString& path) {
    syncCurrentEntryFromEditor();
    QString error;
    if (writeTextFile(path, m_notebook.exportMarkdown(), &error)) {
        ElMessage::success(QStringLiteral("Markdown 导出成功"), 1600, this);
        return true;
    }
    showError(error);
    return false;
}

bool DiaryWindow::exportEntryImage(const QString& path, const QString& entryId) {
    syncCurrentEntryFromEditor();
    const QString id = entryId.isEmpty() ? m_currentId : entryId;
    QString error;
    if (m_notebook.exportEntryImage(id, path, &error)) {
        ElMessage::success(QStringLiteral("图片导出成功"), 1600, this);
        return true;
    }
    showError(error);
    return false;
}

bool DiaryWindow::setEditorFontFamily(const QString& family) {
    if (m_editorPane->markdownMode()) return false;
    QTextEdit* editor = m_editorPane->richText()->editor();
    if (editor == nullptr || family.trimmed().isEmpty()) return false;
    const QString display = fontFamilyDisplayName(family);
    QTextCharFormat format;
    format.setFontFamilies(fontFamilyResolve(display));
    editor->mergeCurrentCharFormat(format);
    editor->setFocus();
    m_editorPane->formatBar()->setCurrentFontFamily(display);
    return true;
}

bool DiaryWindow::setEditorFontSizePreset(const QString& presetName) {
    if (m_editorPane->markdownMode()) return false;
    QTextEdit* editor = m_editorPane->richText()->editor();
    if (editor == nullptr) return false;
    const double points = fontSizePresetPoints(presetName);
    if (points <= 0.0) return false;
    QTextCharFormat format;
    format.setFontPointSize(points);
    editor->mergeCurrentCharFormat(format);
    editor->setFocus();
    m_editorPane->formatBar()->setCurrentFontSize(presetName.trimmed());
    return true;
}

bool DiaryWindow::adjustEditorFontSize(int deltaPoints) {
    if (m_editorPane->markdownMode()) return false;
    QTextEdit* editor = m_editorPane->richText()->editor();
    if (editor == nullptr) return false;
    const QTextCharFormat current = editor->currentCharFormat();
    double points = current.fontPointSize();
    if (points <= 0.0) points = current.font().pointSizeF();
    if (points <= 0.0) points = editor->font().pointSizeF();
    if (points <= 0.0) points = 12.0;
    // A+ / A- 按 Word 中文号数档位逐档调节（八号 5pt → 初号 42pt），与字号下拉显示保持一致。
    static const double presets[] = {5.0, 5.5, 6.5, 7.5, 9.0, 10.5, 12.0, 14.0,
                                     15.0, 16.0, 18.0, 22.0, 24.0, 26.0, 36.0, 42.0};
    const int steps = qAbs(deltaPoints);
    const bool up = deltaPoints > 0;
    double next = points;
    for (int step = 0; step < steps; ++step) {
        bool found = false;
        if (up) {
            for (double preset : presets) {
                if (preset > next + 1e-6) { next = preset; found = true; break; }
            }
        } else {
            for (int i = int(sizeof(presets) / sizeof(presets[0])) - 1; i >= 0; --i) {
                if (presets[i] < next - 1e-6) { next = presets[i]; found = true; break; }
            }
        }
        if (!found) break;
    }
    QTextCharFormat format;
    format.setFontPointSize(next);
    editor->mergeCurrentCharFormat(format);
    editor->setFocus();
    m_editorPane->formatBar()->setCurrentFontSize(fontSizePresetNameForPoints(next));
    return true;
}

void DiaryWindow::applyFont(const QFont& font) {
    if (m_editorPane->markdownMode()) {
        ElMessage::info(QStringLiteral("Markdown 模式不支持字体设置，请切换回富文本模式"), 2000, this);
        return;
    }
    QTextEdit* editor = m_editorPane->richText()->editor();
    if (editor == nullptr) return;
    QTextCharFormat format;
    format.setFont(font);
    editor->mergeCurrentCharFormat(format);
    editor->setFocus();
}

void DiaryWindow::applyTextColor(const QColor& color) {
    if (m_editorPane->markdownMode()) {
        ElMessage::info(QStringLiteral("Markdown 模式不支持文字颜色，请切换回富文本模式"), 2000, this);
        return;
    }
    QTextEdit* editor = m_editorPane->richText()->editor();
    if (editor == nullptr) return;
    QTextCharFormat format;
    format.setForeground(color);
    editor->mergeCurrentCharFormat(format);
    editor->setFocus();
}

void DiaryWindow::applyBackgroundColor(const QColor& color) {
    if (m_editorPane->markdownMode()) {
        ElMessage::info(QStringLiteral("Markdown 模式不支持文字背景色，请切换回富文本模式"), 2000, this);
        return;
    }
    QTextEdit* editor = m_editorPane->richText()->editor();
    if (editor == nullptr) return;
    QTextCharFormat format;
    format.setBackground(color);
    editor->mergeCurrentCharFormat(format);
    editor->setFocus();
}

QString DiaryWindow::addLinkAttachment(const QString& name, const QString& target) {
    if (m_currentId.isEmpty()) return QString();
    const QString id = m_notebook.addAttachment(m_currentId, QStringLiteral("link"),
                                                name.trimmed().isEmpty() ? target : name, target);
    const QString label = name.trimmed().isEmpty() ? target : name.trimmed();
    if (m_editorPane->markdownMode()) {
        insertPlainTextAtCursor(QStringLiteral("[%1](%2)").arg(label, target));
    } else {
        insertHtmlAtCursor(QStringLiteral("<a href=\"%1\">%2</a>").arg(escapeHtml(target), escapeHtml(label)));
    }
    updateAttachBar();
    refreshPages();
    return id;
}

QString DiaryWindow::addCommentAttachment(const QString& text) {
    if (m_currentId.isEmpty()) return QString();
    const QString trimmed = text.trimmed();
    if (trimmed.isEmpty()) return QString();
    QString shortName = trimmed.section(QLatin1Char('\n'), 0, 0);
    if (shortName.size() > 20) shortName = shortName.left(20) + QStringLiteral("…");
    const QString id = m_notebook.addAttachment(m_currentId, QStringLiteral("comment"), shortName, trimmed);
    m_dirty = true;
    m_titleBar->setDirty(true);
    if (m_autoSave) m_saveTimer->start();
    updateAttachBar();
    return id;
}

QString DiaryWindow::attachFileToEntry(const QString& filePath) {
    if (m_currentId.isEmpty() || filePath.isEmpty()) return QString();
    const QFileInfo source(filePath);
    if (!source.exists()) return QString();
    const QString targetDir = QDir(attachmentsRoot()).filePath(m_currentId);
    QDir().mkpath(targetDir);
    QString targetName = source.fileName();
    QString targetAbs = QDir(targetDir).filePath(targetName);
    int suffix = 1;
    while (QFile::exists(targetAbs)) {
        targetName = QStringLiteral("%1-%2.%3").arg(source.completeBaseName()).arg(suffix++).arg(source.suffix());
        targetAbs = QDir(targetDir).filePath(targetName);
    }
    if (!QFile::copy(filePath, targetAbs)) return QString();
    const QString relative = QStringLiteral("%1/%2/%3")
                                 .arg(QFileInfo(attachmentsRoot()).fileName(), m_currentId, targetName);
    const QString kind = isImagePath(filePath) ? QStringLiteral("image") : QStringLiteral("file");
    m_notebook.addAttachment(m_currentId, kind, source.fileName(), relative, source.size());
    updateAttachBar();
    refreshPages();
    return relative;
}

QString DiaryWindow::addMemo(const QString& title, const QString& content, const QDateTime& when,
                             int repeat, int remindMinutes) {
    const QString id = m_notebook.addMemo(title, content, when, repeat, remindMinutes);
    refreshPages();
    if (!m_dataPath.isEmpty()) saveNotebook(false);
    return id;
}

QString DiaryWindow::backupNow() {
    if (m_dataPath.isEmpty()) return QString();
    if (m_dirty) saveNotebook(false);
    const QString path = DiaryNotebook::createBackup(m_dataPath);
    if (!path.isEmpty()) ElMessage::success(QStringLiteral("已创建备份：%1").arg(QFileInfo(path).fileName()), 1800, this);
    return path;
}

int DiaryWindow::mergeNotebookFile(const QString& path, const QString& password) {
    if (path.isEmpty()) return -1;
    DiaryNotebook other;
    QString error;
    if (!DiaryNotebook::loadFromFile(path, &other, &error, password)) {
        showError(error);
        return -1;
    }
    const QFileInfo otherInfo(path);
    const QString otherRoot = QDir(otherInfo.absolutePath())
                                  .filePath(otherInfo.completeBaseName() + QStringLiteral(".attachments"));
    mergeAttachmentDirectories(attachmentsRoot(), otherRoot);
    syncCurrentEntryFromEditor();
    if (QFile::exists(m_dataPath)) DiaryNotebook::createBackup(m_dataPath);
    const int merged = m_notebook.mergeFrom(other);
    refreshAll();
    saveNotebook(false);
    return merged;
}

QStringList DiaryWindow::splitNotebook(const QString& directory) {
    syncCurrentEntryFromEditor();
    QString error;
    const QStringList paths = m_notebook.splitByYear(directory, &error);
    if (!error.isEmpty()) showError(error);
    return paths;
}

int DiaryWindow::importDayOneFile(const QString& path) {
    QFile file(path);
    if (!file.open(QIODevice::ReadOnly)) {
        showError(QStringLiteral("无法读取 DayOne 文件"));
        return 0;
    }
    QString error;
    const int imported = m_notebook.importDayOne(file.readAll(), &error);
    if (imported > 0) {
        refreshAll();
        saveNotebook(false);
        if (!m_notebook.entries.isEmpty()) {
            const QList<const DiaryEntry*> sorted = m_notebook.sortedDiaryEntries();
            if (!sorted.isEmpty()) openEntry(sorted.first()->id, true);
        }
    } else if (!error.isEmpty()) {
        showError(error);
    }
    return imported;
}

int DiaryWindow::importBatchFiles(const QStringList& paths) {
    int imported = 0;
    for (const QString& path : paths) {
        QFile file(path);
        if (!file.open(QIODevice::ReadOnly)) continue;
        const QFileInfo info(path);
        m_notebook.importTextContent(info.completeBaseName(), file.readAll(), info.suffix());
        ++imported;
    }
    if (imported > 0) {
        refreshAll();
        saveNotebook(false);
        const QList<const DiaryEntry*> sorted = m_notebook.sortedDiaryEntries();
        if (!sorted.isEmpty()) openEntry(sorted.first()->id, true);
    }
    return imported;
}

void DiaryWindow::setSyncFolder(const QString& folder) {
    m_syncFolder = folder;
    if (!m_syncFolder.isEmpty()) m_syncTimer->start();
    else m_syncTimer->stop();
    refreshPages();
    saveConfig();
}

int DiaryWindow::syncToFolder() {
    if (m_syncFolder.isEmpty() || m_dataPath.isEmpty()) {
        showError(QStringLiteral("请先选择同步文件夹"));
        return -1;
    }
    QDir().mkpath(m_syncFolder);
    syncCurrentEntryFromEditor();
    const QString fileName = QFileInfo(m_dataPath).fileName();
    const QString remotePath = QDir(m_syncFolder).filePath(fileName);
    const QString localAttachments = attachmentsRoot();
    const QString remoteAttachments = QDir(m_syncFolder).filePath(QFileInfo(localAttachments).fileName());
    mergeAttachmentDirectories(localAttachments, remoteAttachments);
    int merged = 0;
    if (QFile::exists(remotePath)) {
        DiaryNotebook remote;
        QString error;
        if (!DiaryNotebook::loadFromFile(remotePath, &remote, &error, m_password)) {
            showError(QStringLiteral("同步失败：%1").arg(error));
            return -1;
        }
        if (QFile::exists(m_dataPath)) DiaryNotebook::createBackup(m_dataPath);
        merged = m_notebook.mergeFrom(remote);
        refreshAll();
    }
    if (!saveNotebook(false)) return -1;
    QSaveFile remoteFile(remotePath);
    if (!remoteFile.open(QIODevice::WriteOnly)) {
        showError(QStringLiteral("同步失败：无法写入同步文件夹"));
        return -1;
    }
    QFile localFile(m_dataPath);
    if (!localFile.open(QIODevice::ReadOnly)) {
        showError(QStringLiteral("同步失败：无法读取当前日记本"));
        remoteFile.cancelWriting();
        return -1;
    }
    const QByteArray bytes = localFile.readAll();
    localFile.close();
    if (remoteFile.write(bytes) != bytes.size() || !remoteFile.commit()) {
        showError(QStringLiteral("同步失败：写入同步文件夹不完整"));
        return -1;
    }
    m_lastSync = QDateTime::currentDateTime().toString(QStringLiteral("yyyy-MM-dd HH:mm:ss"));
    refreshPages();
    saveConfig();
    return merged;
}

int DiaryWindow::searchAndOpen(const QString& keyword) {
    m_searchText = keyword;
    m_sidebar->setFilterText(keyword);
    const QString trimmed = keyword.trimmed();
    if (trimmed.isEmpty()) {
        setFilterMode(DiaryTreeWidget::Mode::All);
        return 0;
    }
    setFilterMode(DiaryTreeWidget::Mode::Search, trimmed);
    const QList<const DiaryEntry*> result = m_notebook.search(trimmed);
    if (!result.isEmpty()) openEntry(result.first()->id, true);
    return result.size();
}

bool DiaryWindow::deleteCurrentEntry() {
    if (m_currentId.isEmpty()) return false;
    const QString id = m_currentId;
    if (!m_notebook.removeEntry(id)) return false;
    const QList<const DiaryEntry*> remaining = m_notebook.sortedDiaryEntries();
    refreshAll();
    if (!remaining.isEmpty()) openEntry(remaining.first()->id, true);
    else {
        m_currentId.clear();
        m_editorPane->setEntry(nullptr);
    }
    saveNotebook(false);
    return true;
}

bool DiaryWindow::renameCurrentEntry(const QString& title) {
    DiaryEntry* entry = m_notebook.findEntry(m_currentId);
    if (entry == nullptr) return false;
    syncCurrentEntryFromEditor();
    const QString html = entry->html;
    const QStringList tags = entry->tags;
    const bool starred = entry->starred;
    if (!m_notebook.updateEntry(entry->id, title, html, tags, starred)) return false;
    entry = m_notebook.findEntry(m_currentId);
    m_editorPane->tabBar()->setEntry(entry);
    refreshAll();
    saveNotebook(false);
    return true;
}

void DiaryWindow::onSearchTextChanged(const QString& text) {
    m_searchText = text;
    const QString trimmed = text.trimmed();
    if (trimmed.isEmpty()) setFilterMode(DiaryTreeWidget::Mode::All);
    else setFilterMode(DiaryTreeWidget::Mode::Search, trimmed);
}

void DiaryWindow::onSearchSubmitted(const QString& text) {
    m_searchText = text;
    const QString trimmed = text.trimmed();
    if (trimmed.isEmpty()) {
        setFilterMode(DiaryTreeWidget::Mode::All);
        return;
    }
    setFilterMode(DiaryTreeWidget::Mode::Search, trimmed);
    const QList<const DiaryEntry*> result = m_notebook.search(trimmed);
    if (!result.isEmpty()) openEntry(result.first()->id, true);
    else ElMessage::info(QStringLiteral("未找到匹配的日记"), 1600, this);
}

void DiaryWindow::onDateSelected(const QDate& date) {
    m_sidebar->setSelectedDate(date);
    const QList<const DiaryEntry*> entries = m_notebook.entriesForDate(date);
    if (!entries.isEmpty()) openEntry(entries.first()->id, false);
    else m_statusBar->setLeftText(QStringLiteral("该日期还没有日记"));
}

void DiaryWindow::onTagSelected(const QString& tag) {
    if (tag.isEmpty()) setFilterMode(DiaryTreeWidget::Mode::All);
    else setFilterMode(DiaryTreeWidget::Mode::Tag, tag);
}

void DiaryWindow::onEntryActivated(const QString& entryId) {
    openEntry(entryId, true);
}

void DiaryWindow::onEntryContextMenu(const QString& entryId, const QPoint& globalPos) {
    showEntryContextMenu(entryId, globalPos);
}

void DiaryWindow::onEditorTextChanged() {
    if (m_loading) return;
    const DiaryEntry* entry = m_notebook.findEntry(m_currentId);
    if (entry != nullptr && entry->deleted) return;
    m_dirty = true;
    m_titleBar->setDirty(true);
    m_statusBar->setSaveState(QStringLiteral("正在编辑..."));
    updateCursorStatus();
    if (m_editorIdleTimer != nullptr) m_editorIdleTimer->start();
    if (m_autoSave) {
        m_saveTimer->start();
        if (!m_forceSaveTimer->isActive()) m_forceSaveTimer->start();
    }
}

void DiaryWindow::onCursorPositionChanged() {
    updateCursorStatus();
}

void DiaryWindow::onZoomChanged(int percent) {
    const int clamped = qBound(50, percent, 200);
    if (m_syncingZoom) return;
    m_syncingZoom = true;
    m_zoom = clamped;
    m_statusBar->setZoomPercent(clamped);
    m_editorPane->setZoomPercent(clamped);
    m_statusBar->update();
    m_syncingZoom = false;
}

void DiaryWindow::setEditorZoom(int percent) {
    const int clamped = qBound(50, percent, 200);
    m_zoom = clamped;
    m_editorPane->setZoomPercent(clamped);
    m_statusBar->setZoomPercent(clamped);
    m_statusBar->update();
}

void DiaryWindow::onAutoSaveTimeout() {
    if (m_dirty) saveNotebook(false);
}

void DiaryWindow::onNavPageSelected(const QString& page) {
    setPage(page);
}

void DiaryWindow::onMoreRequested(const QPoint& globalPos) {
    showMoreMenu(globalPos);
}

void DiaryWindow::showMoreMenu(const QPoint& globalPos) {
    ElOverlayManager::instance().closeAll();
    m_moreMenu->showAt(QRect(globalPos, QSize(1, 1)));
}

void DiaryWindow::showEntryContextMenu(const QString& entryId, const QPoint& globalPos) {
    const DiaryEntry* entry = m_notebook.findEntry(entryId);
    if (entry == nullptr) return;
    m_contextEntryId = entryId;
    QList<ElDropdownItem> items;
    if (entry->deleted) {
        items.append(ElDropdownItem(QStringLiteral("恢复"), QStringLiteral("entry.restore")));
        items.append(ElDropdownItem(QStringLiteral("彻底删除"), QStringLiteral("entry.purge")));
        ElDropdownItem divider;
        divider.divided = true;
        items.append(divider);
        items.append(ElDropdownItem(QStringLiteral("导出为 HTML..."), QStringLiteral("entry.export")));
    } else {
        items.append(ElDropdownItem(QStringLiteral("打开"), QStringLiteral("entry.open")));
        items.append(ElDropdownItem(QStringLiteral("克隆文章"), QStringLiteral("entry.clone")));
        items.append(ElDropdownItem(entry->starred ? QStringLiteral("取消收藏") : QStringLiteral("收藏"),
                                    QStringLiteral("entry.star")));
        items.append(ElDropdownItem(QStringLiteral("重命名"), QStringLiteral("entry.rename")));
        items.append(ElDropdownItem(QStringLiteral("添加标签"), QStringLiteral("entry.tag")));
        items.append(ElDropdownItem(entry->document ? QStringLiteral("移回日记") : QStringLiteral("移动到文档"),
                                    QStringLiteral("entry.moveDocument")));
        items.append(ElDropdownItem(QStringLiteral("导出为 HTML..."), QStringLiteral("entry.export")));
        items.append(ElDropdownItem(QStringLiteral("导出为 PDF..."), QStringLiteral("entry.exportPdf")));
        ElDropdownItem divider;
        divider.divided = true;
        items.append(divider);
        items.append(ElDropdownItem(QStringLiteral("删除"), QStringLiteral("entry.delete")));
    }
    ElOverlayManager::instance().closeAll();
    m_contextMenu->setItemList(items);
    m_contextMenu->showAt(QRect(globalPos, QSize(1, 1)));
}

void DiaryWindow::onEntryCommand(const QString& command) {
    const QString id = m_contextEntryId;
    if (id.isEmpty()) return;
    DiaryEntry* entry = m_notebook.findEntry(id);
    if (entry == nullptr) return;
    if (command == QLatin1String("entry.open")) {
        openEntry(id, true);
    } else if (command == QLatin1String("entry.clone")) {
        const QString cloneId = m_notebook.cloneEntry(id);
        refreshAll();
        openEntry(cloneId, true);
        saveNotebook(false);
    } else if (command == QLatin1String("entry.star")) {
        m_notebook.toggleStar(id);
        refreshAll();
        if (id == m_currentId) saveNotebook(false);
    } else if (command == QLatin1String("entry.moveDocument")) {
        if (id == m_currentId) toggleDocumentMode();
        else {
            m_notebook.toggleDocument(id);
            refreshAll();
            saveNotebook(false);
        }
    } else if (command == QLatin1String("entry.rename")) {
        renameEntryDialog(id);
    } else if (command == QLatin1String("entry.tag")) {
        if (id != m_currentId) openEntry(id, true);
        addTagDialog();
    } else if (command == QLatin1String("entry.export")) {
        exportEntryHtmlDialog(id);
    } else if (command == QLatin1String("entry.exportPdf")) {
        exportEntryPdfDialog(id);
    } else if (command == QLatin1String("entry.delete")) {
        deleteEntry(id);
    } else if (command == QLatin1String("entry.restore")) {
        if (m_notebook.restoreEntry(id)) {
            setFilterMode(DiaryTreeWidget::Mode::All);
            refreshAll();
            openEntry(id, true);
            saveNotebook(false);
        }
    } else if (command == QLatin1String("entry.purge")) {
        auto* box = ElMessageBox::showConfirm(this, QStringLiteral("彻底删除"),
                                              QStringLiteral("彻底删除后无法恢复，确定继续吗？"),
                                              ElMessageType::Warning);
        connect(box, &ElMessageBox::confirmed, this, [this, id]() {
            if (m_notebook.purgeEntry(id)) {
                const QList<const DiaryEntry*> remaining = m_notebook.sortedDiaryEntries();
                refreshAll();
                if (m_currentId == id) {
                    if (!remaining.isEmpty()) openEntry(remaining.first()->id, true);
                    else {
                        m_currentId.clear();
                        m_editorPane->setEntry(nullptr);
                    }
                }
                saveNotebook(false);
            }
        });
    }
}

void DiaryWindow::deleteEntry(const QString& entryId) {
    auto* box = ElMessageBox::showConfirm(this, QStringLiteral("删除日记"),
                                          QStringLiteral("确定要将这篇日记移入回收站吗？"),
                                          ElMessageType::Warning);
    connect(box, &ElMessageBox::confirmed, this, [this, entryId]() {
        if (entryId == m_currentId) {
            deleteCurrentEntry();
        } else if (m_notebook.removeEntry(entryId)) {
            refreshAll();
            saveNotebook(false);
        }
    });
}

void DiaryWindow::renameEntryDialog(const QString& entryId) {
    DiaryEntry* entry = m_notebook.findEntry(entryId);
    if (entry == nullptr) return;
    auto* box = new ElMessageBox(QStringLiteral("重命名"), QStringLiteral("请输入新的标题："),
                                 ElMessageType::Info, this);
    box->setShowInput(true);
    box->setInputValue(entry->title);
    box->setShowCancelButton(true);
    box->setConfirmText(QStringLiteral("确定"));
    box->setCancelText(QStringLiteral("取消"));
    connect(box, &ElMessageBox::confirmed, this, [this, entryId](const QString& value) {
        const QString title = value.trimmed();
        if (title.isEmpty()) return;
        if (entryId == m_currentId) {
            renameCurrentEntry(title);
            return;
        }
        DiaryEntry* target = m_notebook.findEntry(entryId);
        if (target != nullptr && m_notebook.updateEntry(entryId, title, target->html, target->tags, target->starred)) {
            refreshAll();
            saveNotebook(false);
        }
    });
    connect(box, &ElOverlay::closed, box, &QObject::deleteLater);
    box->open(this);
}

void DiaryWindow::addTagDialog() {
    if (m_currentId.isEmpty()) return;
    syncCurrentEntryFromEditor();
    auto* box = new ElMessageBox(QStringLiteral("添加标签"), QStringLiteral("输入标签名称："),
                                 ElMessageType::Info, this);
    box->setShowInput(true);
    box->setInputPlaceholder(QStringLiteral("例如：生活杂记"));
    box->setShowCancelButton(true);
    box->setConfirmText(QStringLiteral("添加"));
    box->setCancelText(QStringLiteral("取消"));
    connect(box, &ElMessageBox::confirmed, this, [this](const QString& value) {
        const QString tag = value.trimmed();
        if (tag.isEmpty() || m_currentId.isEmpty()) return;
        syncCurrentEntryFromEditor();
        if (m_notebook.addTag(m_currentId, tag)) {
            refreshAll();
            saveNotebook(false);
        }
    });
    connect(box, &ElOverlay::closed, box, &QObject::deleteLater);
    box->open(this);
}

void DiaryWindow::insertLinkDialog() {
    if (m_currentId.isEmpty()) return;
    QString selected;
    if (m_editorPane->markdownMode()) {
        if (QPlainTextEdit* source = m_editorPane->markdownEditor()->source()) {
            selected = source->textCursor().selectedText();
            selected.replace(QChar::ParagraphSeparator, QLatin1Char(' '));
        }
    } else if (QTextEdit* editor = m_editorPane->richText()->editor()) {
        selected = editor->textCursor().selectedText();
        selected.replace(QChar::ParagraphSeparator, QLatin1Char(' '));
    }
    auto* content = new DiaryLinkContent();
    content->setText(selected.trimmed());
    content->setUrl(QString());
    auto* dialog = new ElDialog(QStringLiteral("插入超链接"), this);
    dialog->setDialogWidth(460);
    dialog->setContentWidget(content);
    connect(content, &DiaryLinkContent::accepted, this, [this, dialog](const QString& displayText, const QString& rawUrl) {
        const QString trimmedUrl = rawUrl.trimmed();
        if (trimmedUrl.isEmpty()) {
            showError(QStringLiteral("请输入链接地址"));
            return;
        }
        QString url = trimmedUrl;
        if (!url.contains(QStringLiteral("://")) && !url.startsWith(QStringLiteral("mailto:"), Qt::CaseInsensitive)
            && !url.startsWith(QStringLiteral("file:"), Qt::CaseInsensitive)
            && !url.startsWith(QLatin1Char('/')) && !QDir::isAbsolutePath(url)) {
            url.prepend(QStringLiteral("https://"));
        }
        dialog->closeOverlay();
        const QString text = displayText.trimmed().isEmpty() ? trimmedUrl : displayText.trimmed();
        const DiaryEntry* entry = m_notebook.findEntry(m_currentId);
        bool exists = false;
        if (entry != nullptr) {
            for (const DiaryAttachment& attachment : entry->attachments) {
                if (attachment.kind == QLatin1String("link") && attachment.target == url) {
                    exists = true;
                    break;
                }
            }
        }
        if (!exists) m_notebook.addAttachment(m_currentId, QStringLiteral("link"), text, url);
        if (m_editorPane->markdownMode()) {
            insertPlainTextAtCursor(QStringLiteral("[%1](%2)").arg(text, url));
        } else {
            insertHtmlAtCursor(QStringLiteral("<a href=\"%1\" style=\"color:%2; text-decoration:underline;\">%3</a>")
                                   .arg(escapeHtml(url), DiarySkin::current().linkColor.name(), escapeHtml(text)));
        }
        updateAttachBar();
    });
    connect(content, &DiaryLinkContent::cancelled, dialog, &ElOverlay::closeOverlay);
    connect(dialog, &ElOverlay::closed, dialog, &QObject::deleteLater);
    dialog->open(this);
}

void DiaryWindow::insertImageDialog() {
    const QString dir = QFileInfo(m_dataPath).absolutePath();
    const QString path = QFileDialog::getOpenFileName(this, QStringLiteral("插入图片"), dir,
                                                      QStringLiteral("图片 (*.png *.jpg *.jpeg *.bmp *.gif)"));
    if (path.isEmpty()) return;
    insertImageFile(path);
}

void DiaryWindow::insertImageFromClipboard() {
    const QClipboard* clipboard = QApplication::clipboard();
    if (clipboard == nullptr) return;
    const QImage image = clipboard->image();
    if (image.isNull() || m_currentId.isEmpty()) return;
    const QString dir = QDir(attachmentsRoot()).filePath(m_currentId);
    QDir().mkpath(dir);
    const QString baseName = QStringLiteral("paste-%1-%2")
                                 .arg(QDateTime::currentDateTime().toString(QStringLiteral("yyyyMMdd-HHmmss-zzz")))
                                 .arg(image.width());
    const QString abs = uniqueFilePath(dir, baseName, QStringLiteral("png"));
    const QString fileName = QFileInfo(abs).fileName();
    if (!image.save(abs)) {
        showError(QStringLiteral("无法保存剪贴板图片"));
        return;
    }
    const QString relative = QStringLiteral("%1/%2/%3")
                                 .arg(QFileInfo(attachmentsRoot()).fileName(), m_currentId, fileName);
    m_notebook.addAttachment(m_currentId, QStringLiteral("image"), fileName, relative, QFileInfo(abs).size());
    if (m_editorPane->markdownMode()) {
        insertPlainTextAtCursor(QStringLiteral("![图片](%1)").arg(relative));
    } else {
        QTextEdit* editor = m_editorPane->richText()->editor();
        if (editor != nullptr) {
            editor->document()->addResource(QTextDocument::ImageResource, QUrl(relative), image);
            QTextImageFormat format;
            format.setName(relative);
            if (image.width() > 480) format.setWidth(480);
            QTextCursor cursor = editor->textCursor();
            cursor.insertImage(format);
            editor->setTextCursor(cursor);
            editor->setFocus();
        }
    }
    updateAttachBar();
}

bool DiaryWindow::insertImageFile(const QString& path) {
    if (m_currentId.isEmpty() || path.isEmpty()) return false;
    DiaryEntry* entry = m_notebook.findEntry(m_currentId);
    if (entry == nullptr || entry->deleted) return false;
    const QImage image(path);
    if (image.isNull()) {
        showError(QStringLiteral("无法读取图片文件"));
        return false;
    }
    const QFileInfo source(path);
    const QString dir = QDir(attachmentsRoot()).filePath(m_currentId);
    QDir().mkpath(dir);
    const QString targetAbs = uniqueFilePath(dir, source.completeBaseName(), source.suffix().isEmpty() ? QStringLiteral("png") : source.suffix());
    const QString targetName = QFileInfo(targetAbs).fileName();
    if (!QFile::copy(source.absoluteFilePath(), targetAbs)) {
        showError(QStringLiteral("无法复制图片到附件目录"));
        return false;
    }
    const QString relative = QStringLiteral("%1/%2/%3")
                                 .arg(QFileInfo(attachmentsRoot()).fileName(), m_currentId, targetName);
    m_notebook.addAttachment(m_currentId, QStringLiteral("image"), source.fileName(), relative, QFileInfo(targetAbs).size());
    if (m_editorPane->markdownMode()) {
        insertPlainTextAtCursor(QStringLiteral("![%1](%2)").arg(source.completeBaseName(), relative));
    } else {
        QTextEdit* editor = m_editorPane->richText()->editor();
        if (editor != nullptr) {
            editor->document()->addResource(QTextDocument::ImageResource, QUrl(relative), image);
            QTextImageFormat format;
            format.setName(relative);
            if (image.width() > 480) format.setWidth(480);
            QTextCursor cursor = editor->textCursor();
            cursor.insertImage(format);
            editor->setTextCursor(cursor);
            editor->setFocus();
        }
    }
    updateAttachBar();
    return true;
}

int DiaryWindow::imageCountInEditor() const {
    if (m_editorPane->markdownMode()) {
        const QString markdown = m_editorPane->markdownEditor()->markdown();
        static const QRegularExpression imageRe(QStringLiteral("!\\[[^\\]]*\\]\\([^\\)]+\\)"));
        int count = 0;
        QRegularExpressionMatchIterator it = imageRe.globalMatch(markdown);
        while (it.hasNext()) {
            it.next();
            ++count;
        }
        return count;
    }
    QTextEdit* editor = m_editorPane->richText()->editor();
    if (editor == nullptr) return 0;
    int count = 0;
    QTextDocument* document = editor->document();
    for (QTextBlock block = document->begin(); block.isValid(); block = block.next()) {
        for (QTextBlock::iterator it = block.begin(); !it.atEnd(); ++it) {
            if (it.fragment().isValid() && it.fragment().charFormat().isImageFormat()) ++count;
        }
    }
    return count;
}

bool DiaryWindow::resizeImageAtCursor(int width) {
    if (m_editorPane->markdownMode()) return false;
    QTextEdit* editor = m_editorPane->richText()->editor();
    if (editor == nullptr) return false;
    const QTextCursor saved = editor->textCursor();
    const int position = m_contextImagePosition >= 0 ? m_contextImagePosition : saved.position();
    int fragmentStart = -1;
    const QTextFragment fragment = imageFragmentAt(editor->document(), position, &fragmentStart);
    if (!fragment.isValid() || fragmentStart < 0) return false;
    QTextImageFormat format = fragment.charFormat().toImageFormat();
    if (width <= 0) {
        format.clearProperty(QTextFormat::ImageWidth);
        format.clearProperty(QTextFormat::ImageHeight);
    } else {
        format.setWidth(qBound(40, width, 2000));
        format.clearProperty(QTextFormat::ImageHeight);
    }
    QTextCursor edit(editor->document());
    edit.setPosition(fragmentStart);
    edit.setPosition(fragmentStart + fragment.length(), QTextCursor::KeepAnchor);
    edit.setCharFormat(format);
    editor->setTextCursor(saved);
    m_contextImagePosition = -1;
    onEditorTextChanged();
    return true;
}

void DiaryWindow::showImageSizeDialog() {
    if (m_editorPane->markdownMode()) return;
    QTextEdit* editor = m_editorPane->richText()->editor();
    if (editor == nullptr) return;
    const int position = m_contextImagePosition >= 0 ? m_contextImagePosition : editor->textCursor().position();
    const QTextFragment fragment = imageFragmentAt(editor->document(), position);
    if (!fragment.isValid()) {
        ElMessage::info(QStringLiteral("请先把光标移到正文图片上，再调整图片大小"), 1800, this);
        return;
    }
    const QTextImageFormat format = fragment.charFormat().toImageFormat();
    int currentWidth = format.width() > 0 ? int(format.width()) : 0;
    if (currentWidth <= 0) {
        QString path = format.name();
        const QUrl url(path);
        if (url.isLocalFile()) path = url.toLocalFile();
        else if (!QDir::isAbsolutePath(path)) {
            const QString base = m_editorPane->richText()->baseDirectory();
            path = QDir(base).filePath(path);
        }
        const QImage image(path);
        if (!image.isNull()) currentWidth = image.width();
    }
    auto* content = new DiaryInputContent(
        QStringLiteral("图片显示宽度（像素，40–2000；留空或 0 恢复原始宽度）"),
        currentWidth > 0 ? QString::number(currentWidth) : QString(), false);
    content->setPlaceholder(QStringLiteral("例如：480"));
    auto* dialog = new ElDialog(QStringLiteral("图片大小"), this);
    dialog->setDialogWidth(440);
    dialog->setContentWidget(content);
    connect(content, &DiaryInputContent::accepted, this, [this, dialog](const QString& value) {
        dialog->closeOverlay();
        const QString trimmed = value.trimmed();
        int width = 0;
        if (!trimmed.isEmpty()) {
            bool ok = false;
            width = trimmed.toInt(&ok);
            if (!ok || width < 0) {
                showError(QStringLiteral("请输入有效的图片宽度（像素）"));
                return;
            }
        }
        if (!resizeImageAtCursor(width)) showError(QStringLiteral("当前光标位置没有图片"));
    });
    connect(content, &DiaryInputContent::cancelled, dialog, &ElOverlay::closeOverlay);
    connect(dialog, &ElOverlay::closed, dialog, &QObject::deleteLater);
    dialog->open(this);
}

void DiaryWindow::attachFileDialog() {
    const QString dir = QFileInfo(m_dataPath).absolutePath();
    const QString path = QFileDialog::getOpenFileName(this, QStringLiteral("插入附件"), dir);
    if (path.isEmpty() || m_currentId.isEmpty()) return;
    if (isImagePath(path)) {
        // 图片附件只需复制一次并登记一次，随后插入正文。
        insertImageFile(path);
        return;
    }
    const QString relative = attachFileToEntry(path);
    if (relative.isEmpty()) {
        showError(QStringLiteral("添加附件失败"));
        return;
    }
    const QFileInfo info(path);
    if (m_editorPane->markdownMode()) {
        insertPlainTextAtCursor(QStringLiteral("[附件：%1](%2)").arg(info.fileName(), relative));
    } else {
        const QString abs = QDir(QFileInfo(m_dataPath).absolutePath()).filePath(relative);
        insertHtmlAtCursor(QStringLiteral("<a href=\"%1\">附件：%2</a>")
                               .arg(escapeHtml(QUrl::fromLocalFile(abs).toString()), escapeHtml(info.fileName())));
    }
}

void DiaryWindow::addCommentDialog() {
    if (m_currentId.isEmpty()) return;
    auto* box = new ElMessageBox(QStringLiteral("添加批注"), QStringLiteral("输入批注内容："),
                                 ElMessageType::Info, this);
    box->setShowInput(true);
    box->setInputPlaceholder(QStringLiteral("这条日记的批注 / 说明"));
    box->setShowCancelButton(true);
    box->setConfirmText(QStringLiteral("添加"));
    box->setCancelText(QStringLiteral("取消"));
    connect(box, &ElMessageBox::confirmed, this, [this](const QString& value) {
        if (value.trimmed().isEmpty()) return;
        addCommentAttachment(value);
        ElMessage::success(QStringLiteral("已添加批注"), 1200, this);
    });
    connect(box, &ElOverlay::closed, box, &QObject::deleteLater);
    box->open(this);
}

void DiaryWindow::exportEntryHtmlDialog(const QString& entryId) {
    const DiaryEntry* entry = m_notebook.findEntry(entryId);
    if (entry == nullptr) return;
    const QString defaultPath = QDir(QFileInfo(m_dataPath).absolutePath())
                                    .filePath(safeFileName(entry->title) + QStringLiteral(".html"));
    const QString path = QFileDialog::getSaveFileName(this, QStringLiteral("导出为 HTML"), defaultPath,
                                                      QStringLiteral("HTML 文件 (*.html)"));
    if (path.isEmpty()) return;
    syncCurrentEntryFromEditor();
    QString error;
    if (m_notebook.exportEntryHtml(entryId, path, &error)) ElMessage::success(QStringLiteral("导出成功"), 1600, this);
    else showError(error);
}

void DiaryWindow::exportEntryPdfDialog(const QString& entryId) {
    const DiaryEntry* entry = m_notebook.findEntry(entryId);
    if (entry == nullptr) return;
    const QString defaultPath = QDir(QFileInfo(m_dataPath).absolutePath())
                                    .filePath(safeFileName(entry->title) + QStringLiteral(".pdf"));
    const QString path = QFileDialog::getSaveFileName(this, QStringLiteral("导出为 PDF"), defaultPath,
                                                      QStringLiteral("PDF 文件 (*.pdf)"));
    if (!path.isEmpty()) exportPdfFile(path, entryId);
}

void DiaryWindow::showTemplateDialog() {
    auto* dialog = new ElDialog(QStringLiteral("选择模板"), this);
    dialog->setDialogWidth(400);
    auto* picker = new DiaryTemplatePicker();
    QList<QPair<QString, QString>> items;
    for (const DiaryTemplateDef& def : m_templates) items.append({def.name, def.description});
    picker->setItems(items);
    dialog->setContentWidget(picker);
    connect(picker, &DiaryTemplatePicker::templateChosen, this, [this, dialog](int index) {
        dialog->closeOverlay();
        if (index < 0 || index >= m_templates.size()) return;
        insertTemplate(m_templates.at(index).name);
    });
    connect(dialog, &ElOverlay::closed, dialog, &QObject::deleteLater);
    dialog->open(this);
}

void DiaryWindow::showSkinDialog() {
    auto* dialog = new ElDialog(QStringLiteral("皮肤与主题"), this);
    dialog->setDialogWidth(380);
    auto* picker = new DiarySkinPicker();
    dialog->setContentWidget(picker);
    connect(picker, &DiarySkinPicker::skinChosen, this, [this, dialog](const QString& name) {
        dialog->closeOverlay();
        applySkin(name);
    });
    connect(dialog, &ElOverlay::closed, dialog, &QObject::deleteLater);
    dialog->open(this);
}

void DiaryWindow::onTemplateChosen(int index) {
    if (m_currentId.isEmpty()) createEntry(QDate::currentDate(), templateName(index), templateHtml(index));
    else insertHtmlAtCursor(templateHtml(index));
}

void DiaryWindow::onSkinChosen(const QString& name) {
    applySkin(name);
}

void DiaryWindow::showDialog(const QString& title, QWidget* content, int width) {
    auto* dialog = new ElDialog(title, this);
    dialog->setDialogWidth(width);
    dialog->setContentWidget(content);
    connect(dialog, &ElOverlay::closed, dialog, &QObject::deleteLater);
    dialog->open(this);
}

void DiaryWindow::showTimelineDialog() {
    QList<DiaryRow> rows;
    for (const DiaryEntry* entry : m_notebook.sortedDiaryEntries()) {
        DiaryRow row;
        row.id = entry->id;
        row.title = entry->title;
        row.subtitle = QStringLiteral("%1 · %2 字%3")
                           .arg(entry->created.toString(QStringLiteral("yyyy-MM-dd HH:mm")))
                           .arg(DiaryNotebook::entryWordCount(*entry))
                           .arg(entry->tags.isEmpty() ? QString() : QStringLiteral(" · ") + entry->tags.join(QStringLiteral(" / ")));
        row.right = entry->created.toString(QStringLiteral("yyyy"));
        rows.append(row);
    }
    if (rows.isEmpty()) {
        showInfo(QStringLiteral("日记时光轴"), QStringLiteral("暂无日记"));
        return;
    }
    auto* list = new DiaryRowList();
    list->setRows(rows);
    list->setEmptyText(QStringLiteral("暂无日记"));
    auto* dialog = new ElDialog(QStringLiteral("日记时光轴（%1 篇）").arg(rows.size()), this);
    dialog->setDialogWidth(560);
    dialog->setContentWidget(list);
    connect(list, &DiaryRowList::rowActivated, this, [this, dialog, list](int index) {
        const QList<DiaryRow>& source = list->rows();
        if (index < 0 || index >= source.size()) return;
        const QString id = source.at(index).id;
        dialog->closeOverlay();
        openEntry(id, true);
    });
    connect(dialog, &ElOverlay::closed, dialog, &QObject::deleteLater);
    dialog->open(this);
}

void DiaryWindow::showPastTodayDialog() {
    const QList<const DiaryEntry*> entries = m_notebook.pastTodayEntries(QDate::currentDate());
    if (entries.isEmpty()) {
        showInfo(QStringLiteral("往年今日"), QStringLiteral("往年今天还没有日记。"));
        return;
    }
    QList<DiaryRow> rows;
    for (const DiaryEntry* entry : entries) {
        DiaryRow row;
        row.id = entry->id;
        row.title = entry->title;
        row.subtitle = entry->created.toString(QStringLiteral("yyyy-MM-dd HH:mm"));
        row.right = QStringLiteral("%1 年前").arg(QDate::currentDate().year() - entry->date().year());
        rows.append(row);
    }
    auto* list = new DiaryRowList();
    list->setRows(rows);
    auto* dialog = new ElDialog(QStringLiteral("往年今日"), this);
    dialog->setDialogWidth(520);
    dialog->setContentWidget(list);
    connect(list, &DiaryRowList::rowActivated, this, [this, dialog, list](int index) {
        if (index < 0 || index >= list->rows().size()) return;
        const QString id = list->rows().at(index).id;
        dialog->closeOverlay();
        openEntry(id, true);
    });
    connect(dialog, &ElOverlay::closed, dialog, &QObject::deleteLater);
    dialog->open(this);
}

void DiaryWindow::showFavoritesDialog() {
    const QList<const DiaryEntry*> entries = m_notebook.starredEntries();
    if (entries.isEmpty()) {
        showInfo(QStringLiteral("收藏"), QStringLiteral("暂无收藏日记。"));
        return;
    }
    QList<DiaryRow> rows;
    for (const DiaryEntry* entry : entries) {
        DiaryRow row;
        row.id = entry->id;
        row.title = QStringLiteral("★ ") + entry->title;
        row.subtitle = entry->created.toString(QStringLiteral("yyyy-MM-dd HH:mm"));
        row.right = QStringLiteral("%1 字").arg(DiaryNotebook::entryWordCount(*entry));
        rows.append(row);
    }
    auto* list = new DiaryRowList();
    list->setRows(rows);
    auto* dialog = new ElDialog(QStringLiteral("我的收藏（%1）").arg(rows.size()), this);
    dialog->setDialogWidth(540);
    dialog->setContentWidget(list);
    connect(list, &DiaryRowList::rowActivated, this, [this, dialog, list](int index) {
        if (index < 0 || index >= list->rows().size()) return;
        const QString id = list->rows().at(index).id;
        dialog->closeOverlay();
        openEntry(id, true);
    });
    connect(dialog, &ElOverlay::closed, dialog, &QObject::deleteLater);
    dialog->open(this);
}

void DiaryWindow::showTodoSummaryDialog() {
    syncCurrentEntryFromEditor();
    QList<DiaryRow> rows;
    for (const DiaryTodoItem& item : m_notebook.todos()) {
        DiaryRow row;
        row.id = item.entryId;
        row.title = item.text;
        row.subtitle = QStringLiteral("%1 · %2").arg(item.date.toString(QStringLiteral("yyyy-MM-dd")), item.entryTitle);
        row.checkable = true;
        row.checked = item.done;
        row.done = item.done;
        rows.append(row);
    }
    if (rows.isEmpty()) {
        showInfo(QStringLiteral("待办汇总"), QStringLiteral("暂无待办事项。可在编辑器中通过“插入 -> 待办列表”添加。"));
        return;
    }
    auto* list = new DiaryRowList();
    list->setRows(rows);
    list->setActivateOnSingleClick(false);
    auto* dialog = new ElDialog(QStringLiteral("待办汇总（%1）").arg(rows.size()), this);
    dialog->setDialogWidth(560);
    dialog->setContentWidget(list);
    connect(list, &DiaryRowList::rowCheckToggled, this, [this, list, dialog](int index, bool checked) {
        const QList<DiaryRow>& source = list->rows();
        if (index < 0 || index >= source.size()) return;
        DiaryEntry* entry = m_notebook.findEntry(source.at(index).id);
        if (entry == nullptr) return;
        if (toggleTodoInEntry(entry, source.at(index).title, checked)) {
            refreshAll();
            if (m_currentId == entry->id) {
                QSignalBlocker blocker(m_editorPane->richText());
                if (entry->markdown) m_editorPane->markdownEditor()->setMarkdown(entry->html);
                else if (m_editorPane->richText()->editor() != nullptr) {
                    m_editorPane->richText()->setHtml(entry->html);
                    m_editorPane->richText()->syncImageResources();
                    m_editorPane->richText()->editor()->setReadOnly(false);
                }
                m_editorPane->outline()->setContent(entry);
                updateAttachBar();
                updateStatus();
            }
            saveNotebook(false);
            QList<DiaryRow> updated;
            for (const DiaryTodoItem& item : m_notebook.todos()) {
                DiaryRow row;
                row.id = item.entryId;
                row.title = item.text;
                row.subtitle = QStringLiteral("%1 · %2").arg(item.date.toString(QStringLiteral("yyyy-MM-dd")), item.entryTitle);
                row.checkable = true;
                row.checked = item.done;
                row.done = item.done;
                updated.append(row);
            }
            list->setRows(updated);
            dialog->setTitle(QStringLiteral("待办汇总（%1）").arg(updated.size()));
        }
    });
    connect(list, &DiaryRowList::rowActivated, this, [this, dialog, list](int index) {
        if (index < 0 || index >= list->rows().size()) return;
        const QString id = list->rows().at(index).id;
        dialog->closeOverlay();
        openEntry(id, true);
    });
    connect(dialog, &ElOverlay::closed, dialog, &QObject::deleteLater);
    dialog->open(this);
}

void DiaryWindow::showStatsDialog() {
    auto* content = new DiaryStatsContent();
    content->setNotebook(&m_notebook);
    showDialog(QStringLiteral("字数统计与图表"), content, 620);
}

void DiaryWindow::showAttachmentDialog() {
    DiaryEntry* entry = m_notebook.findEntry(m_currentId);
    if (entry == nullptr) return;
    syncCurrentEntryFromEditor();
    auto* manager = new DiaryAttachmentManager();
    manager->setAttachments(entry->attachments);
    manager->setEntryTitle(entry->title);
    auto* dialog = new ElDialog(QStringLiteral("附件管理"), this);
    dialog->setDialogWidth(540);
    dialog->setContentWidget(manager);
    const QString entryId = entry->id;
    auto refresh = [this, manager, entryId]() {
        const DiaryEntry* current = m_notebook.findEntry(entryId);
        if (current != nullptr) {
            manager->setAttachments(current->attachments);
            manager->setEntryTitle(current->title);
        }
    };
    connect(manager, &DiaryAttachmentManager::addFileRequested, this, [this, refresh]() {
        attachFileDialog();
        refresh();
    });
    connect(manager, &DiaryAttachmentManager::addLinkRequested, this, [this, refresh]() {
        insertLinkDialog();
        refresh();
    });
    connect(manager, &DiaryAttachmentManager::addCommentRequested, this, [this, refresh]() {
        addCommentDialog();
        refresh();
    });
    connect(manager, &DiaryAttachmentManager::openRequested, this, [this, refresh](const QString& attachmentId) {
        const DiaryEntry* current = m_notebook.findEntry(m_currentId);
        if (current == nullptr) return;
        for (const DiaryAttachment& attachment : current->attachments) {
            if (attachment.id != attachmentId) continue;
            if (attachment.kind == QLatin1String("link")) {
                QDesktopServices::openUrl(QUrl(attachment.target));
            } else if (attachment.kind == QLatin1String("comment")) {
                showInfo(QStringLiteral("批注 - %1").arg(attachment.name), attachment.target);
            } else {
                const QString abs = QFileInfo(attachment.target).isAbsolute()
                    ? attachment.target
                    : QDir(QFileInfo(m_dataPath).absolutePath()).filePath(attachment.target);
                if (isImagePath(abs)) showImageViewer(abs);
                else QDesktopServices::openUrl(QUrl::fromLocalFile(abs));
            }
            return;
        }
        refresh();
    });
    connect(manager, &DiaryAttachmentManager::deleteRequested, this, [this, manager, refresh](const QString& attachmentId) {
        if (m_notebook.removeAttachment(m_currentId, attachmentId)) {
            refresh();
            saveNotebook(false);
        }
    });
    connect(dialog, &ElOverlay::closed, dialog, &QObject::deleteLater);
    dialog->open(this);
}

void DiaryWindow::showSearchDialog() {
    auto* content = new DiaryInputContent(QStringLiteral("全局搜索（空格分隔多个关键词为 AND，“|” 为 OR）"), m_searchText, false);
    content->setPlaceholder(QStringLiteral("例如：项目 复盘 | 旅行"));
    auto* dialog = new ElDialog(QStringLiteral("全局搜索"), this);
    dialog->setDialogWidth(500);
    dialog->setContentWidget(content);
    connect(content, &DiaryInputContent::accepted, this, [this, dialog](const QString& value) {
        dialog->closeOverlay();
        const QString keyword = value.trimmed();
        if (keyword.isEmpty()) return;
        const QList<DiarySearchHit> hits = m_notebook.searchWithSnippets(keyword);
        if (hits.isEmpty()) {
            showInfo(QStringLiteral("全局搜索"), QStringLiteral("未找到包含“%1”的日记。").arg(keyword));
            return;
        }
        QList<DiaryRow> rows;
        for (const DiarySearchHit& hit : hits) {
            DiaryRow row;
            row.id = hit.id;
            row.title = hit.title;
            row.subtitle = hit.snippet;
            row.right = hit.created.toString(QStringLiteral("yyyy-MM-dd"));
            rows.append(row);
        }
        auto* list = new DiaryRowList();
        list->setRows(rows);
        auto* resultDialog = new ElDialog(QStringLiteral("搜索结果：%1（%2 篇）").arg(keyword).arg(rows.size()), this);
        resultDialog->setDialogWidth(620);
        resultDialog->setContentWidget(list);
        connect(list, &DiaryRowList::rowActivated, this, [this, resultDialog, list](int index) {
            if (index < 0 || index >= list->rows().size()) return;
            const QString id = list->rows().at(index).id;
            resultDialog->closeOverlay();
            openEntry(id, true);
        });
        connect(resultDialog, &ElOverlay::closed, resultDialog, &QObject::deleteLater);
        resultDialog->open(this);
    });
    connect(content, &DiaryInputContent::cancelled, dialog, &ElOverlay::closeOverlay);
    connect(dialog, &ElOverlay::closed, dialog, &QObject::deleteLater);
    dialog->open(this);
}

void DiaryWindow::showAiDialog() {
    syncCurrentEntryFromEditor();
    auto* content = new DiaryAiContent();
    const DiaryEntry* entry = m_notebook.findEntry(m_currentId);
    content->setScopeText(entry != nullptr ? QStringLiteral("当前范围：%1（%2）").arg(entry->title, entry->date().toString(QStringLiteral("yyyy-MM-dd")))
                                           : QStringLiteral("当前范围：整个日记本"));
    connect(content, &DiaryAiContent::actionRequested, this, [this, content](const QString& action) {
        const DiaryEntry* current = m_notebook.findEntry(m_currentId);
        content->setResult(aiResponse(action, m_notebook, action == QLatin1String("weekly")
                                                            || action == QLatin1String("monthly")
                                                            || action == QLatin1String("yearly") ? nullptr : current));
    });
    connect(content, &DiaryAiContent::actionRequested, this, [this](const QString&) {
        Q_UNUSED(this);
    });
    showDialog(QStringLiteral("AI 写作助手（本地离线）"), content, 580);
}

void DiaryWindow::showMemoDialog(const DiaryMemo* memo, const QDate& presetDate) {
    auto* form = new DiaryMemoForm();
    if (memo != nullptr) {
        form->setMemo(*memo);
    } else {
        form->reset();
        if (presetDate.isValid()) form->setDate(presetDate);
    }
    const QString memoId = memo != nullptr ? memo->id : QString();
    auto* dialog = new ElDialog(memoId.isEmpty() ? QStringLiteral("新建日历备忘") : QStringLiteral("编辑日历备忘"), this);
    dialog->setDialogWidth(460);
    dialog->setContentWidget(form);
    connect(form, &DiaryMemoForm::saveRequested, this, [this, form, dialog, memoId]() {
        const QDateTime when(form->date(), form->time());
        if (memoId.isEmpty()) {
            m_notebook.addMemo(form->title(), form->content(), when, form->repeat(), form->remindMinutes());
        } else {
            m_notebook.updateMemo(memoId, form->title(), form->content(), when, form->repeat(),
                                  form->remindMinutes(), form->enabled());
        }
        dialog->closeOverlay();
        refreshPages();
        saveNotebook(false);
        m_calendarPage->update();
    });
    connect(form, &DiaryMemoForm::deleteRequested, this, [this, dialog, memoId]() {
        if (!memoId.isEmpty()) m_notebook.removeMemo(memoId);
        dialog->closeOverlay();
        refreshPages();
        saveNotebook(false);
        m_calendarPage->update();
    });
    connect(form, &DiaryMemoForm::cancelled, dialog, &ElOverlay::closeOverlay);
    connect(dialog, &ElOverlay::closed, dialog, &QObject::deleteLater);
    dialog->open(this);
}

void DiaryWindow::onMemoRequested(const QDate& date) {
    showMemoDialog(nullptr, date);
}

void DiaryWindow::showBackupDialog() {
    QList<DiaryRow> rows;
    const QString base = m_dataPath + QStringLiteral(".bak");
    QStringList candidates;
    candidates << base << base + QStringLiteral("1") << base + QStringLiteral("2");
    for (const QString& path : candidates) {
        if (!QFile::exists(path)) continue;
        const QFileInfo info(path);
        DiaryRow row;
        row.id = path;
        row.title = info.fileName();
        row.subtitle = QStringLiteral("%1 · %2").arg(formatSize(info.size()), info.lastModified().toString(QStringLiteral("yyyy-MM-dd HH:mm")));
        row.right = QStringLiteral("可恢复");
        rows.append(row);
    }
    auto* container = new QWidget();
    auto* layout = new QVBoxLayout(container);
    layout->setContentsMargins(0, 0, 0, 0);
    auto* list = new DiaryRowList(container);
    list->setRows(rows);
    list->setActivateOnSingleClick(false);
    list->setEmptyText(QStringLiteral("暂无备份文件（保存日记本时会自动生成 .bak 备份）"));
    list->setMinimumHeight(240);
    layout->addWidget(list);
    auto* buttons = new QHBoxLayout();
    auto* restore = new ElButton(QStringLiteral("从所选备份恢复"), container);
    restore->setButtonType(ElButtonType::Primary);
    auto* backupNowButton = new ElButton(QStringLiteral("立即备份"), container);
    auto* closeButton = new ElButton(QStringLiteral("关闭"), container);
    buttons->addWidget(restore);
    buttons->addWidget(backupNowButton);
    buttons->addStretch(1);
    buttons->addWidget(closeButton);
    layout->addLayout(buttons);
    auto* dialog = new ElDialog(QStringLiteral("备份与恢复"), this);
    dialog->setDialogWidth(520);
    dialog->setContentWidget(container);
    connect(restore, &ElButton::clicked, this, [this, dialog, list]() {
        const int index = list->selectedIndex();
        if (index < 0 || index >= list->rows().size()) return;
        const QString backupPath = list->rows().at(index).id;
        auto* box = ElMessageBox::showConfirm(this, QStringLiteral("从备份恢复"),
                                              QStringLiteral("当前日记本会先保存为 .before-restore，再用所选备份覆盖。确定继续吗？"),
                                              ElMessageType::Warning);
        connect(box, &ElMessageBox::confirmed, this, [this, dialog, backupPath]() {
            dialog->closeOverlay();
            QString error;
            if (!DiaryNotebook::restoreBackup(backupPath, m_dataPath, &error)) {
                showError(error);
                return;
            }
            if (loadNotebook(m_dataPath, false, m_password)) {
                ElMessage::success(QStringLiteral("已从备份恢复"), 1800, this);
            }
        });
    });
    connect(backupNowButton, &ElButton::clicked, this, [this, list]() {
        backupNow();
        QList<DiaryRow> updated;
        const QString base = m_dataPath + QStringLiteral(".bak");
        for (const QString& path : {base, base + QStringLiteral("1"), base + QStringLiteral("2")}) {
            if (!QFile::exists(path)) continue;
            const QFileInfo info(path);
            DiaryRow row;
            row.id = path;
            row.title = info.fileName();
            row.subtitle = QStringLiteral("%1 · %2").arg(formatSize(info.size()), info.lastModified().toString(QStringLiteral("yyyy-MM-dd HH:mm")));
            row.right = QStringLiteral("可恢复");
            updated.append(row);
        }
        list->setRows(updated);
    });
    connect(closeButton, &ElButton::clicked, dialog, &ElOverlay::closeOverlay);
    connect(dialog, &ElOverlay::closed, dialog, &QObject::deleteLater);
    dialog->open(this);
}

void DiaryWindow::showSplitMergeDialog() {
    auto* container = new QWidget();
    auto* layout = new QVBoxLayout(container);
    layout->setContentsMargins(0, 0, 0, 0);
    auto* split = new ElButton(QStringLiteral("按年份导出分卷（拆分）"), container);
    auto* merge = new ElButton(QStringLiteral("合并其他日记本（合并）"), container);
    auto* hint = new ElButton(QStringLiteral("关闭"), container);
    layout->addWidget(split);
    layout->addWidget(merge);
    layout->addWidget(hint);
    auto* dialog = new ElDialog(QStringLiteral("拆分与合并"), this);
    dialog->setDialogWidth(420);
    dialog->setContentWidget(container);
    connect(split, &ElButton::clicked, this, [this, dialog]() {
        const QString dir = QFileDialog::getExistingDirectory(this, QStringLiteral("选择分卷输出目录"),
                                                              QFileInfo(m_dataPath).absolutePath());
        if (dir.isEmpty()) return;
        dialog->closeOverlay();
        const QStringList paths = splitNotebook(dir);
        if (!paths.isEmpty()) {
            ElMessage::success(QStringLiteral("已导出 %1 个分卷").arg(paths.size()), 2000, this);
        }
    });
    connect(merge, &ElButton::clicked, this, [this, dialog]() {
        const QString path = QFileDialog::getOpenFileName(this, QStringLiteral("选择要合并的日记本"),
                                                          QFileInfo(m_dataPath).absolutePath(),
                                                          QStringLiteral("ElDiary 日记本 (*.db)"));
        if (path.isEmpty()) return;
        dialog->closeOverlay();
        const int merged = mergeNotebookFile(path, m_password);
        if (merged >= 0) {
            ElMessage::success(merged > 0 ? QStringLiteral("已合并 %1 篇日记").arg(merged)
                                          : QStringLiteral("没有需要合并的新日记"), 2000, this);
        }
    });
    connect(hint, &ElButton::clicked, dialog, &ElOverlay::closeOverlay);
    connect(dialog, &ElOverlay::closed, dialog, &QObject::deleteLater);
    dialog->open(this);
}

bool DiaryWindow::findNextInEditor(const QString& text, bool caseSensitive, bool backwards, bool* wrapped) {
    if (wrapped != nullptr) *wrapped = false;
    if (text.isEmpty()) return false;
    m_lastFindText = text;
    m_lastFindCase = caseSensitive;
    QTextDocument* document = nullptr;
    QPlainTextEdit* source = nullptr;
    QTextEdit* editor = nullptr;
    if (m_editorPane->markdownMode()) {
        source = m_editorPane->markdownEditor()->source();
        if (source != nullptr) document = source->document();
    } else {
        editor = m_editorPane->richText()->editor();
        if (editor != nullptr) document = editor->document();
    }
    if (document == nullptr) return false;
    const QTextCursor current = source != nullptr ? source->textCursor() : editor->textCursor();
    QTextDocument::FindFlags flags;
    if (caseSensitive) flags |= QTextDocument::FindCaseSensitively;
    if (backwards) flags |= QTextDocument::FindBackward;
    const int start = current.hasSelection()
        ? (backwards ? current.selectionStart() : current.selectionEnd()) : current.position();
    QTextCursor searchCursor(document);
    searchCursor.setPosition(qBound(0, start, qMax(0, document->characterCount() - 1)));
    QTextCursor found = document->find(text, searchCursor, flags);
    bool didWrap = false;
    if (found.isNull()) {
        QTextCursor wrapCursor(document);
        wrapCursor.movePosition(backwards ? QTextCursor::End : QTextCursor::Start);
        found = document->find(text, wrapCursor, flags);
        didWrap = !found.isNull();
    }
    if (wrapped != nullptr) *wrapped = didWrap;
    if (found.isNull()) return false;
    if (source != nullptr) {
        source->setTextCursor(found);
        source->ensureCursorVisible();
        source->setFocus();
    } else {
        editor->setTextCursor(found);
        editor->ensureCursorVisible();
        editor->setFocus();
    }
    return true;
}

int DiaryWindow::replaceAllInEditor(const QString& find, const QString& replace, bool caseSensitive) {
    if (find.isEmpty()) return 0;
    m_lastFindText = find;
    m_lastFindCase = caseSensitive;
    QTextDocument* document = nullptr;
    QPlainTextEdit* source = nullptr;
    QTextEdit* editor = nullptr;
    if (m_editorPane->markdownMode()) {
        source = m_editorPane->markdownEditor()->source();
        if (source != nullptr) document = source->document();
    } else {
        editor = m_editorPane->richText()->editor();
        if (editor != nullptr) document = editor->document();
    }
    if (document == nullptr) return 0;
    const QTextCursor saved = source != nullptr ? source->textCursor() : editor->textCursor();
    const int savedAnchor = saved.anchor();
    const int savedPosition = saved.position();
    QTextDocument::FindFlags flags;
    if (caseSensitive) flags |= QTextDocument::FindCaseSensitively;
    QTextCursor edit(document);
    edit.beginEditBlock();
    QTextCursor search(document);
    int count = 0;
    while (true) {
        const QTextCursor found = document->find(find, search, flags);
        if (found.isNull()) break;
        QTextCursor replaceCursor(document);
        replaceCursor.setPosition(found.selectionStart());
        replaceCursor.setPosition(found.selectionEnd(), QTextCursor::KeepAnchor);
        replaceCursor.insertText(replace);
        ++count;
        search.setPosition(replaceCursor.position());
    }
    edit.endEditBlock();
    if (count > 0) {
        const int maxPos = qMax(0, document->characterCount() - 1);
        const int anchor = qBound(0, savedAnchor, maxPos);
        const int position = qBound(0, savedPosition, maxPos);
        QTextCursor restored(document);
        restored.setPosition(anchor);
        restored.setPosition(position, QTextCursor::KeepAnchor);
        if (source != nullptr) {
            source->setTextCursor(restored);
            source->ensureCursorVisible();
        } else {
            editor->setTextCursor(restored);
            editor->ensureCursorVisible();
        }
        if (!m_dirty) onEditorTextChanged();
    }
    return count;
}

void DiaryWindow::showFindDialog() {
    auto* content = new DiaryFindContent();
    QString initial = m_lastFindText;
    if (initial.isEmpty()) {
        if (m_editorPane->markdownMode()) {
            QPlainTextEdit* source = m_editorPane->markdownEditor()->source();
            if (source != nullptr) initial = source->textCursor().selectedText();
        } else if (QTextEdit* editor = m_editorPane->richText()->editor()) {
            initial = editor->textCursor().selectedText();
        }
    }
    if (!initial.isEmpty()) content->setFindText(initial);
    auto* dialog = new ElDialog(QStringLiteral("查找与替换"), this);
    dialog->setDialogWidth(500);
    dialog->setContentWidget(content);
    auto findForward = [this, content](const QString& text, bool caseSensitive) {
        if (text.isEmpty()) return;
        bool wrapped = false;
        if (findNextInEditor(text, caseSensitive, false, &wrapped)) {
            content->setStatus(wrapped ? QStringLiteral("已回到开头继续查找：%1").arg(text)
                                       : QStringLiteral("已找到：%1").arg(text));
        } else {
            content->setStatus(QStringLiteral("未找到：%1").arg(text));
        }
    };
    auto findBackward = [this, content](const QString& text, bool caseSensitive) {
        if (text.isEmpty()) return;
        bool wrapped = false;
        if (findNextInEditor(text, caseSensitive, true, &wrapped)) {
            content->setStatus(wrapped ? QStringLiteral("已回到末尾继续查找：%1").arg(text)
                                       : QStringLiteral("已找到：%1").arg(text));
        } else {
            content->setStatus(QStringLiteral("未找到：%1").arg(text));
        }
    };
    auto replaceOne = [this, content, findForward](const QString& find, const QString& replace, bool caseSensitive) {
        if (find.isEmpty()) return;
        QTextDocument* document = nullptr;
        QPlainTextEdit* source = nullptr;
        QTextEdit* editor = nullptr;
        if (m_editorPane->markdownMode()) {
            source = m_editorPane->markdownEditor()->source();
            if (source != nullptr) document = source->document();
        } else {
            editor = m_editorPane->richText()->editor();
            if (editor != nullptr) document = editor->document();
        }
        if (document == nullptr) return;
        QTextCursor cursor = source != nullptr ? source->textCursor() : editor->textCursor();
        if (cursor.hasSelection()
            && QString::compare(cursor.selectedText(), find, caseSensitive ? Qt::CaseSensitive : Qt::CaseInsensitive) == 0) {
            cursor.insertText(replace);
            if (source != nullptr) source->setTextCursor(cursor);
            else editor->setTextCursor(cursor);
            if (!m_dirty) onEditorTextChanged();
            content->setStatus(QStringLiteral("已替换 1 处"));
        }
        findForward(find, caseSensitive);
    };
    auto replaceAll = [this, content](const QString& find, const QString& replace, bool caseSensitive) {
        if (find.isEmpty()) return;
        const int count = replaceAllInEditor(find, replace, caseSensitive);
        content->setStatus(QStringLiteral("已替换 %1 处").arg(count));
    };
    connect(content, &DiaryFindContent::findPreviousRequested, this, findBackward);
    connect(content, &DiaryFindContent::findNextRequested, this, findForward);
    connect(content, &DiaryFindContent::replaceRequested, this, replaceOne);
    connect(content, &DiaryFindContent::replaceAllRequested, this, replaceAll);
    connect(dialog, &ElOverlay::closed, dialog, &QObject::deleteLater);
    dialog->open(this);
}

void DiaryWindow::showHelpDialog() {
    const QString text = QStringLiteral(
        "ElDiary · eDiary 4.4.4 复刻版操作说明\n\n"
        "【日记与文档】\n"
        "• 左侧目录树按年 / 月 / 日浏览，右键可打开、克隆、收藏、重命名、添加标签、移动到文档、导出、删除。\n"
        "• 日历显示有日记的日期（粗体）与备忘（圆点），双击日期或点击“添加备忘”可新建备忘。\n"
        "• 搜索框支持空格分隔的多关键词（AND）与“|”或匹配（OR），也可通过“编辑 -> 全局搜索”查看上下文片段。\n\n"
        "【编辑】\n"
        "• 富文本支持加粗 / 斜体 / 下划线 / 删除线 / 上标下标 / 标题 1-4 / 正文 / 引用 / 代码块 / 对齐 / 列表 / 表格 / 字体 / 颜色 / 背景色 / 行距 / 缩进。\n"
        "• “格式 -> 切换 Markdown 模式”可在富文本与 Markdown 之间双向转换；Markdown 模式左侧源码带行号与语法高亮、右侧实时预览。\n"
        "• 支持插入图片（可拖放 / 粘贴剪贴板图片，双击图片可调整显示宽度）、超链接（Ctrl+点击打开）、待办、分割线、表格（Tab 切换单元格）与附件。\n"
        "• 编辑器右键菜单提供撤销重做、剪切 / 复制 / 粘贴 / 粘贴为纯文本、加粗 / 斜体 / 下划线、查找替换、插入链接 / 图片、朗读、独立窗口阅读、导出 PDF / 图片。\n"
        "• 快捷键：Ctrl+S 保存、Ctrl+Shift+S 另存为、Ctrl+N 新建、Ctrl+O 打开、Ctrl+F 查找与替换、Ctrl+H 替换、Ctrl+Shift+F 全局搜索、F3 / Shift+F3 查找下一个 / 上一个、Ctrl+B/I/U 加粗斜体下划线、Ctrl+K 插入链接、Ctrl+E/L/R 居中 / 左对齐 / 右对齐、Ctrl+= / Ctrl+- / Ctrl+0 缩放（也可 Ctrl+滚轮 50%-200%）、Alt+1~4 标题。\n\n"
        "【数据与安全】\n"
        "• 每个日记本对应一个 SQLite 数据库文件（默认 data/我的日记本.db），首次保存、手动保存或距上次超过 5 分钟时自动保留 3 份 .bak 备份。\n"
        "• 设置页可启用访问密码：启用后标题、正文、标签、附件与备忘以字段级加密写入 SQLite，打开加密日记本时需输入密码。\n"
        "• 同步页可配置同步文件夹（网盘映射目录 / 共享目录），按条目 id 合并并保留较新版本，同时合并附件目录。\n"
        "• 文件菜单支持导入 txt / md / html、从 DayOne 导入、导出 HTML / TXT / Markdown / PDF、拆分与合并、备份与恢复。\n\n"
        "【工具】\n"
        "• 日记时光轴 / 往年今日 / 查看收藏 / 待办汇总 / 字数统计与图表 / 本地写作助手（离线摘要、关键词、周月年总结）。");
    auto* content = new QWidget();
    auto* layout = new QVBoxLayout(content);
    layout->setContentsMargins(0, 0, 0, 0);
    auto* view = new ElInput(QString(), content);
    view->setInputType(ElInputType::TextArea);
    view->setReadOnly(true);
    view->setRows(16);
    view->setText(text);
    layout->addWidget(view);
    showDialog(QStringLiteral("使用帮助"), content, 620);
}

void DiaryWindow::showAboutDialog() {
    showInfo(QStringLiteral("关于 eDiary"),
             QStringLiteral("ElDiary 1.1\n"
                            "基于 ElPlus.QtCpp（Qt %1 / C++17）构建\n"
                            "1:1 复刻 eDiary 4.4.4 界面与本地功能\n"
                            "本地存储优先；数据保存为标准 SQLite 数据库（.db），支持读取旧版 ELDIARY-EDF 文本格式。")
                 .arg(QString::fromLatin1(qVersion())));
}

void DiaryWindow::showReaderWindow(const QString& entryId) {
    const DiaryEntry* entry = m_notebook.findEntry(entryId);
    if (entry == nullptr) return;
    syncCurrentEntryFromEditor();
    entry = m_notebook.findEntry(entryId);
    if (entry == nullptr) return;
    auto* reader = new DiaryReaderWindow(this);
    reader->setAttribute(Qt::WA_DeleteOnClose, true);
    reader->setBaseDirectory(QFileInfo(m_dataPath).absolutePath());
    reader->setEntry(*entry);
    reader->setZoomPercent(m_zoom);
    connect(reader, &DiaryReaderWindow::exportPdfRequested, this, [this](const QString& id) {
        exportEntryPdfDialog(id);
    });
    reader->show();
}

void DiaryWindow::showImageViewer(const QString& path) {
    auto* viewer = new DiaryImageViewer(this);
    viewer->setAttribute(Qt::WA_DeleteOnClose, true);
    if (!viewer->loadImage(path)) {
        viewer->deleteLater();
        showError(QStringLiteral("无法打开图片：%1").arg(path));
        return;
    }
    viewer->show();
}

void DiaryWindow::showEditorContextMenu(const QPoint& globalPos) {
    QTextEdit* editor = m_editorPane->richText()->editor();
    bool hasSelection = false;
    bool canUndo = false;
    if (m_editorPane->markdownMode() && m_editorPane->markdownEditor()->source() != nullptr) {
        QPlainTextEdit* source = m_editorPane->markdownEditor()->source();
        hasSelection = source->textCursor().hasSelection();
        canUndo = source->document()->isUndoAvailable();
    } else if (editor != nullptr) {
        hasSelection = editor->textCursor().hasSelection();
        canUndo = editor->document()->isUndoAvailable();
    }
    QList<ElDropdownItem> items;
    items.append(ElDropdownItem(QStringLiteral("撤销"), QStringLiteral("edit.undo")));
    items.append(ElDropdownItem(QStringLiteral("重做"), QStringLiteral("edit.redo")));
    ElDropdownItem divider;
    divider.divided = true;
    items.append(divider);
    items.append(ElDropdownItem(QStringLiteral("剪切"), QStringLiteral("edit.cut")));
    items.append(ElDropdownItem(QStringLiteral("复制"), QStringLiteral("edit.copy")));
    items.append(ElDropdownItem(QStringLiteral("粘贴"), QStringLiteral("edit.paste")));
    items.append(ElDropdownItem(QStringLiteral("粘贴为纯文本"), QStringLiteral("edit.pastePlain")));
    items.append(ElDropdownItem(QStringLiteral("全选"), QStringLiteral("edit.selectAll")));
    items.append(divider);
    items.append(ElDropdownItem(QStringLiteral("加粗"), QStringLiteral("format.bold")));
    items.append(ElDropdownItem(QStringLiteral("斜体"), QStringLiteral("format.italic")));
    items.append(ElDropdownItem(QStringLiteral("下划线"), QStringLiteral("format.underline")));
    items.append(ElDropdownItem(QStringLiteral("格式刷"), QStringLiteral("format.painter")));
    items.append(ElDropdownItem(QStringLiteral("清除格式"), QStringLiteral("format.clear")));
    items.append(divider);
    items.append(ElDropdownItem(QStringLiteral("转为繁体"), QStringLiteral("format.toTraditional")));
    items.append(ElDropdownItem(QStringLiteral("转为简体"), QStringLiteral("format.toSimplified")));
    items.append(divider);
    items.append(ElDropdownItem(QStringLiteral("查找与替换..."), QStringLiteral("edit.find")));
    items.append(ElDropdownItem(QStringLiteral("插入链接..."), QStringLiteral("insert.link")));
    items.append(ElDropdownItem(QStringLiteral("插入图片..."), QStringLiteral("insert.image")));
    items.append(ElDropdownItem(QStringLiteral("插入待办"), QStringLiteral("insert.todo")));
    items.append(ElDropdownItem(QStringLiteral("插入日期时间"), QStringLiteral("insert.datetime")));
    if (!m_contextLinkUrl.isEmpty()) {
        items.append(ElDropdownItem(QStringLiteral("打开链接"), QStringLiteral("editor.openLink")));
        items.append(ElDropdownItem(QStringLiteral("复制链接地址"), QStringLiteral("editor.copyLink")));
    }
    if (!m_contextImagePath.isEmpty()) {
        items.append(ElDropdownItem(QStringLiteral("编辑图片..."), QStringLiteral("editor.imageEdit")));
        items.append(ElDropdownItem(QStringLiteral("图片大小..."), QStringLiteral("editor.imageSize")));
        items.append(ElDropdownItem(QStringLiteral("浏览图片..."), QStringLiteral("editor.image")));
    }
    items.append(divider);
    items.append(ElDropdownItem(QStringLiteral("朗读文章"), QStringLiteral("editor.read")));
    items.append(ElDropdownItem(QStringLiteral("在独立窗口中阅读"), QStringLiteral("editor.reader")));
    items.append(ElDropdownItem(QStringLiteral("导出为 PDF..."), QStringLiteral("editor.pdf")));
    items.append(ElDropdownItem(QStringLiteral("导出为图片..."), QStringLiteral("editor.png")));
    Q_UNUSED(hasSelection); Q_UNUSED(canUndo);
    ElOverlayManager::instance().closeAll();
    m_editorMenu->setItemList(items);
    m_editorMenu->showAt(QRect(globalPos, QSize(1, 1)));
}

void DiaryWindow::setFilterMode(DiaryTreeWidget::Mode mode, const QString& value) {
    m_sidebar->setTreeMode(mode, value);
    m_sidebar->setSelectedTag(mode == DiaryTreeWidget::Mode::Tag ? value : QString());
    if (!m_currentId.isEmpty()) {
        m_sidebar->setCurrentEntry(m_currentId);
        if (mode == DiaryTreeWidget::Mode::All) m_sidebar->tree()->ensureEntryVisible(m_currentId);
    }
    m_sidebar->tree()->refresh();
}

void DiaryWindow::navigateDay(int delta) {
    const QDate target = currentEntryDate().addDays(delta);
    const QList<const DiaryEntry*> entries = m_notebook.entriesForDate(target);
    if (!entries.isEmpty()) openEntry(entries.first()->id, true);
    else createEntry(target, QStringLiteral("无标题"), QStringLiteral("<p> </p>"));
}

void DiaryWindow::newTodayEntry() {
    const QDate today = QDate::currentDate();
    const QList<const DiaryEntry*> existing = m_notebook.entriesForDate(today);
    if (!existing.isEmpty()) {
        openEntry(existing.first()->id, true);
        return;
    }
    createEntry(today, QStringLiteral("无标题"), QStringLiteral("<p> </p>"));
    focusEditor();
}

void DiaryWindow::insertTodo() {
    if (m_editorPane->markdownMode()) insertPlainTextAtCursor(QStringLiteral("- [ ] "));
    else insertPlainTextAtCursor(QStringLiteral("☐ "));
}

void DiaryWindow::insertTable(int rows, int columns) {
    if (m_editorPane->markdownMode()) {
        QStringList lines;
        QStringList header;
        QStringList divider;
        for (int c = 0; c < columns; ++c) {
            header << QStringLiteral("列%1").arg(c + 1);
            divider << QStringLiteral("---");
        }
        lines << QStringLiteral("| %1 |").arg(header.join(QStringLiteral(" | ")));
        lines << QStringLiteral("| %1 |").arg(divider.join(QStringLiteral(" | ")));
        for (int r = 1; r < rows; ++r) {
            QStringList empty;
            for (int c = 0; c < columns; ++c) empty << QStringLiteral(" ");
            lines << QStringLiteral("| %1 |").arg(empty.join(QStringLiteral(" | ")));
        }
        insertPlainTextAtCursor(lines.join(QLatin1Char('\n')) + QStringLiteral("\n"));
        return;
    }
    QTextEdit* editor = m_editorPane->richText()->editor();
    if (editor == nullptr) return;
    QTextCursor cursor = editor->textCursor();
    QTextTableFormat format;
    format.setBorder(0.5);
    format.setBorderBrush(QColor(0, 0, 0, 70));
    format.setBorderStyle(QTextFrameFormat::BorderStyle_Solid);
    format.setCellPadding(6);
    format.setCellSpacing(0);
    format.setWidth(QTextLength(QTextLength::PercentageLength, 100));
    QTextTable* table = cursor.insertTable(rows, columns, format);
    editor->setTextCursor(cursor);
    if (table != nullptr && rows > 0) {
        for (int col = 0; col < columns; ++col) {
            const QTextTableCell cell = table->cellAt(0, col);
            if (!cell.isValid()) continue;
            QTextCursor cellCursor = cell.firstCursorPosition();
            QTextCharFormat headerFormat;
            headerFormat.setFontWeight(QFont::Bold);
            cellCursor.mergeCharFormat(headerFormat);
        }
    }
    editor->setFocus();
}

void DiaryWindow::applyFormat(const QString& command) {
    if (m_editorPane->markdownMode()) {
        if (command == QLatin1String("format.font") || command == QLatin1String("format.color")
            || command == QLatin1String("format.highlight") || command == QLatin1String("format.superscript")
            || command == QLatin1String("format.subscript")) {
            ElMessage::info(QStringLiteral("Markdown 模式请使用 Markdown 语法（如 **粗体**、> 引用、``` 代码块）"), 2200, this);
            return;
        }
        if (command == QLatin1String("format.alignLeft") || command == QLatin1String("format.alignCenter")
            || command == QLatin1String("format.alignRight") || command.startsWith(QLatin1String("format.lineHeight"))
            || command == QLatin1String("format.indent") || command == QLatin1String("format.outdent")
            || command == QLatin1String("format.firstLineIndent")) {
            return;
        }
        applyMarkdownFormat(m_editorPane->markdownEditor()->source(), command);
        updateCursorStatus();
        return;
    }
    QTextEdit* editor = m_editorPane->richText()->editor();
    if (editor == nullptr) return;
    const DiaryEntry* entry = m_notebook.findEntry(m_currentId);
    if (entry != nullptr && entry->deleted) return;
    if (command == QLatin1String("format.bold")) {
        QTextCharFormat format = editor->currentCharFormat();
        format.setFontWeight(format.fontWeight() >= QFont::Bold ? QFont::Normal : QFont::Bold);
        editor->mergeCurrentCharFormat(format);
    } else if (command == QLatin1String("format.italic")) {
        QTextCharFormat format = editor->currentCharFormat();
        format.setFontItalic(!format.fontItalic());
        editor->mergeCurrentCharFormat(format);
    } else if (command == QLatin1String("format.underline")) {
        QTextCharFormat format = editor->currentCharFormat();
        format.setFontUnderline(!format.fontUnderline());
        editor->mergeCurrentCharFormat(format);
    } else if (command == QLatin1String("format.strike")) {
        QTextCharFormat format = editor->currentCharFormat();
        format.setFontStrikeOut(!format.fontStrikeOut());
        editor->mergeCurrentCharFormat(format);
    } else if (command == QLatin1String("format.h1") || command == QLatin1String("format.h2")
               || command == QLatin1String("format.h3") || command == QLatin1String("format.h4")
               || command == QLatin1String("format.body")) {
        const int level = command == QLatin1String("format.h1") ? 1
            : (command == QLatin1String("format.h2") ? 2
               : (command == QLatin1String("format.h3") ? 3
                  : (command == QLatin1String("format.h4") ? 4 : 0)));
        applyHeadingToBlocks(editor, level);
    } else if (command == QLatin1String("format.quote")) {
        toggleQuoteOnBlocks(editor);
    } else if (command == QLatin1String("format.code")) {
        toggleCodeOnBlocks(editor);
    } else if (command == QLatin1String("format.alignLeft")) {
        applyAlignmentToBlocks(editor, Qt::AlignLeft);
    } else if (command == QLatin1String("format.alignCenter")) {
        applyAlignmentToBlocks(editor, Qt::AlignHCenter);
    } else if (command == QLatin1String("format.alignRight")) {
        applyAlignmentToBlocks(editor, Qt::AlignRight);
    } else if (command == QLatin1String("format.ul") || command == QLatin1String("format.ol")) {
        toggleListOnBlocks(editor, command == QLatin1String("format.ol"));
    } else if (command == QLatin1String("format.superscript") || command == QLatin1String("format.subscript")) {
        QTextCharFormat format = editor->currentCharFormat();
        const QTextCharFormat::VerticalAlignment target = command == QLatin1String("format.superscript")
            ? QTextCharFormat::AlignSuperScript : QTextCharFormat::AlignSubScript;
        format.setVerticalAlignment(format.verticalAlignment() == target
                                        ? QTextCharFormat::AlignNormal : target);
        editor->mergeCurrentCharFormat(format);
    } else if (command.startsWith(QLatin1String("format.lineHeight"))) {
        const int percent = command.endsWith(QLatin1String("150")) ? 150
            : (command.endsWith(QLatin1String("200")) ? 200 : 100);
        QTextCursor cursor = editor->textCursor();
        const QTextBlock first = editor->document()->findBlock(cursor.selectionStart());
        const QTextBlock last = editor->document()->findBlock(cursor.selectionEnd());
        QTextCursor edit(first);
        edit.beginEditBlock();
        for (QTextBlock block = first; block.isValid(); block = block.next()) {
            QTextBlockFormat blockFormat = block.blockFormat();
            blockFormat.setLineHeight(percent, QTextBlockFormat::ProportionalHeight);
            QTextCursor blockCursor(block);
            blockCursor.mergeBlockFormat(blockFormat);
            if (block == last) break;
        }
        edit.endEditBlock();
    } else if (command == QLatin1String("format.indent") || command == QLatin1String("format.outdent")
               || command == QLatin1String("format.firstLineIndent")) {
        QTextCursor cursor = editor->textCursor();
        const QTextBlock first = editor->document()->findBlock(cursor.selectionStart());
        const QTextBlock last = editor->document()->findBlock(cursor.selectionEnd());
        QTextCursor edit(first);
        edit.beginEditBlock();
        for (QTextBlock block = first; block.isValid(); block = block.next()) {
            QTextBlockFormat blockFormat = block.blockFormat();
            if (command == QLatin1String("format.indent")) {
                blockFormat.setLeftMargin(blockFormat.leftMargin() + 24);
            } else if (command == QLatin1String("format.outdent")) {
                blockFormat.setLeftMargin(qMax(0.0, blockFormat.leftMargin() - 24));
            } else {
                blockFormat.setTextIndent(blockFormat.textIndent() > 0 ? 0 : 26);
            }
            QTextCursor blockCursor(block);
            blockCursor.mergeBlockFormat(blockFormat);
            if (block == last) break;
        }
        edit.endEditBlock();
    } else if (command == QLatin1String("format.clear")) {
        clearFormattingOnBlocks(editor);
    }
    if (command == QLatin1String("format.code") || command == QLatin1String("format.clear")
        || command == QLatin1String("format.body") || command == QLatin1String("format.quote")) {
        m_editorPane->richText()->refreshCodeHighlight();
    }
    editor->setFocus();
    updateCursorStatus();
}

void DiaryWindow::applyTableCommand(const QString& command) {
    if (m_editorPane->markdownMode()) {
        if (command == QLatin1String("table.insert")) insertTable(3, 3);
        return;
    }
    QTextEdit* editor = m_editorPane->richText()->editor();
    if (editor == nullptr) return;
    QTextCursor cursor = editor->textCursor();
    QTextTable* table = cursor.currentTable();
    if (table == nullptr) {
        if (command == QLatin1String("table.insert")) insertTable(3, 3);
        return;
    }
    const QTextTableCell cell = table->cellAt(cursor);
    if (!cell.isValid()) return;
    const int row = cell.row();
    const int column = cell.column();
    if (command == QLatin1String("table.rowBefore")) table->insertRows(row, 1);
    else if (command == QLatin1String("table.rowAfter")) table->insertRows(row + 1, 1);
    else if (command == QLatin1String("table.rowDelete")) table->removeRows(row, 1);
    else if (command == QLatin1String("table.colBefore")) table->insertColumns(column, 1);
    else if (command == QLatin1String("table.colAfter")) table->insertColumns(column + 1, 1);
    else if (command == QLatin1String("table.colDelete")) table->removeColumns(column, 1);
    editor->setFocus();
}

void DiaryWindow::showFontDialog() {
    if (m_editorPane->markdownMode()) {
        ElMessage::info(QStringLiteral("Markdown 模式不支持字体设置，请切换回富文本模式"), 2000, this);
        return;
    }
    QTextEdit* editor = m_editorPane->richText()->editor();
    if (editor == nullptr) return;
    bool ok = false;
    QFont initial = editor->currentCharFormat().font();
    if (!editor->currentCharFormat().hasProperty(QTextFormat::FontFamily)) initial = editor->font();
    const QFont font = QFontDialog::getFont(&ok, initial, this, QStringLiteral("选择字体"));
    if (ok) applyFont(font);
}

void DiaryWindow::showColorDialog(bool background) {
    if (m_editorPane->markdownMode()) {
        ElMessage::info(QStringLiteral("Markdown 模式不支持颜色设置，请切换回富文本模式"), 2000, this);
        return;
    }
    QTextEdit* editor = m_editorPane->richText()->editor();
    if (editor == nullptr) return;
    const QColor initial = background ? editor->textBackgroundColor() : editor->textColor();
    const QColor color = QColorDialog::getColor(initial, this,
                                                background ? QStringLiteral("选择文字背景色")
                                                           : QStringLiteral("选择文字颜色"),
                                                QColorDialog::ShowAlphaChannel);
    if (!color.isValid()) return;
    if (background) applyBackgroundColor(color);
    else applyTextColor(color);
}

void DiaryWindow::showSymbolDialog() {
    if (m_currentId.isEmpty()) return;
    auto* content = new DiaryInputContent(QStringLiteral("插入符号 / 表情（可一次输入多个）"), QString(), false);
    content->setPlaceholder(QStringLiteral("例如：★ ☆ ♥ ☺ ※ ℃ ① → ←"));
    auto* dialog = new ElDialog(QStringLiteral("插入符号"), this);
    dialog->setDialogWidth(440);
    dialog->setContentWidget(content);
    connect(content, &DiaryInputContent::accepted, this, [this, dialog](const QString& value) {
        dialog->closeOverlay();
        if (!value.isEmpty()) insertPlainTextAtCursor(value);
    });
    connect(content, &DiaryInputContent::cancelled, dialog, &ElOverlay::closeOverlay);
    connect(dialog, &ElOverlay::closed, dialog, &QObject::deleteLater);
    dialog->open(this);
}

void DiaryWindow::insertCodeBlock() {
    if (m_editorPane->markdownMode()) {
        QPlainTextEdit* source = m_editorPane->markdownEditor()->source();
        if (source == nullptr) return;
        QTextCursor cursor = source->textCursor();
        cursor.insertText(QStringLiteral("```\n\n```"));
        cursor.movePosition(QTextCursor::Up);
        cursor.movePosition(QTextCursor::EndOfBlock);
        source->setTextCursor(cursor);
        source->setFocus();
        return;
    }
    applyFormat(QStringLiteral("format.code"));
}

void DiaryWindow::indentMarkdown(bool outdent) {
    QPlainTextEdit* source = m_editorPane->markdownEditor()->source();
    if (source == nullptr) return;
    QTextCursor cursor = source->textCursor();
    const QTextBlock first = source->document()->findBlock(cursor.selectionStart());
    const QTextBlock last = source->document()->findBlock(cursor.selectionEnd());
    if (!first.isValid() || !last.isValid()) return;
    const int beginPos = first.position();
    const int endPos = last.position() + last.length() - 1;
    QTextCursor edit(source->document());
    edit.setPosition(beginPos);
    edit.setPosition(endPos, QTextCursor::KeepAnchor);
    QStringList lines = edit.selectedText().split(QChar::ParagraphSeparator);
    for (QString& line : lines) {
        if (outdent) {
            if (line.startsWith(QLatin1Char('\t'))) {
                line.remove(0, 1);
            } else {
                int spaces = 0;
                while (spaces < 4 && line.mid(spaces, 1) == QLatin1String(" ")) ++spaces;
                if (spaces > 0) line.remove(0, spaces);
            }
        } else {
            line.prepend(QStringLiteral("    "));
        }
    }
    edit.insertText(lines.join(QLatin1Char('\n')));
    source->setTextCursor(edit);
    source->ensureCursorVisible();
    source->setFocus();
}

bool DiaryWindow::handleMarkdownReturn() {
    QPlainTextEdit* source = m_editorPane->markdownEditor()->source();
    if (source == nullptr) return false;
    QTextCursor cursor = source->textCursor();
    if (cursor.hasSelection()) return false;
    const QTextBlock block = cursor.block();
    const QString text = block.text();
    static const QRegularExpression listRe(
        QStringLiteral("^(\\s*)([-*+]\\s+\\[[ xX]\\]\\s+|[-*+]\\s+|(\\d+)([.)])\\s+|>\\s?)(.*)$"));
    const QRegularExpressionMatch match = listRe.match(text);
    if (!match.hasMatch()) return false;
    if (match.captured(5).trimmed().isEmpty()) {
        QTextCursor edit(block);
        edit.setPosition(block.position());
        edit.setPosition(block.position() + match.capturedLength(2), QTextCursor::KeepAnchor);
        edit.removeSelectedText();
        source->setTextCursor(edit);
        return true;
    }
    QString prefix = match.captured(2);
    if (!match.captured(3).isEmpty()) {
        const int number = match.captured(3).toInt() + 1;
        prefix = QString::number(number) + match.captured(4) + QStringLiteral(" ");
    }
    cursor.insertText(QStringLiteral("\n") + match.captured(1) + prefix);
    source->setTextCursor(cursor);
    source->ensureCursorVisible();
    return true;
}

double DiaryWindow::evaluateExpression(const QString& expression, bool* ok) const {
    QString text = expression;
    text.replace(QStringLiteral("×"), QStringLiteral("*"));
    text.replace(QStringLiteral("÷"), QStringLiteral("/"));
    text.replace(QStringLiteral("（"), QStringLiteral("("));
    text.replace(QStringLiteral("）"), QStringLiteral(")"));
    text.remove(QRegularExpression(QStringLiteral("\\s+")));
    int pos = 0;
    std::function<double()> parseExpr;
    std::function<double()> parseTerm;
    std::function<double()> parseFactor;
    parseExpr = [&]() {
        double value = parseTerm();
        while (pos < text.size() && (text.at(pos) == QLatin1Char('+') || text.at(pos) == QLatin1Char('-'))) {
            const QChar op = text.at(pos++);
            const double right = parseTerm();
            value = op == QLatin1Char('+') ? value + right : value - right;
        }
        return value;
    };
    parseTerm = [&]() {
        double value = parseFactor();
        while (pos < text.size() && (text.at(pos) == QLatin1Char('*') || text.at(pos) == QLatin1Char('/')
                                     || text.at(pos) == QLatin1Char('%'))) {
            const QChar op = text.at(pos++);
            const double right = parseFactor();
            if (op == QLatin1Char('*')) value *= right;
            else if (op == QLatin1Char('/')) value = right == 0.0 ? std::nan("") : value / right;
            else value = right == 0.0 ? std::nan("") : std::fmod(value, right);
        }
        return value;
    };
    parseFactor = [&]() -> double {
        if (pos >= text.size()) return std::nan("");
        if (text.at(pos) == QLatin1Char('(')) {
            ++pos;
            const double value = parseExpr();
            if (pos < text.size() && text.at(pos) == QLatin1Char(')')) ++pos;
            return value;
        }
        if (text.at(pos) == QLatin1Char('-')) { ++pos; return -parseFactor(); }
        if (text.at(pos) == QLatin1Char('+')) { ++pos; return parseFactor(); }
        const int start = pos;
        while (pos < text.size() && (text.at(pos).isDigit() || text.at(pos) == QLatin1Char('.'))) ++pos;
        if (pos == start) return std::nan("");
        bool numberOk = false;
        const double value = text.mid(start, pos - start).toDouble(&numberOk);
        return numberOk ? value : std::nan("");
    };
    const double result = parseExpr();
    if (ok) *ok = pos == text.size() && !text.isEmpty() && !std::isnan(result) && !std::isinf(result);
    return result;
}

void DiaryWindow::showCalculatorDialog() {
    auto* content = new DiaryInputContent(QStringLiteral("输入数学表达式（+ - * / % 与括号，支持 × ÷）"), QString(), false);
    content->setPlaceholder(QStringLiteral("例如：(12 + 8) * 3 / 5"));
    auto* dialog = new ElDialog(QStringLiteral("数学表达式计算"), this);
    dialog->setDialogWidth(460);
    dialog->setContentWidget(content);
    connect(content, &DiaryInputContent::accepted, this, [this, dialog](const QString& value) {
        dialog->closeOverlay();
        bool ok = false;
        const double result = evaluateExpression(value, &ok);
        if (!ok) {
            ElMessage::error(QStringLiteral("表达式无效：%1").arg(value), 2200, this);
            return;
        }
        ElMessage::success(QStringLiteral("%1 = %2").arg(value.trimmed(),
                                                        QString::number(result, 'g', 12)), 3200, this);
    });
    connect(content, &DiaryInputContent::cancelled, dialog, &ElOverlay::closeOverlay);
    connect(dialog, &ElOverlay::closed, dialog, &QObject::deleteLater);
    dialog->open(this);
}

void DiaryWindow::printEntry(bool preview) {
    syncCurrentEntryFromEditor();
    const DiaryEntry* entry = m_notebook.findEntry(m_currentId);
    if (entry == nullptr) return;
    const QString body = entry->markdown ? DiaryNotebook::markdownToHtml(entry->html) : entry->html;
    const QString html = QStringLiteral(
        "<h1 style=\"font-size:20px;\">%1</h1><p style=\"font-size:11px; color:#666;\">%2</p>%3")
        .arg(entry->title.toHtmlEscaped(),
             entry->created.toString(QStringLiteral("yyyy-MM-dd HH:mm")), body);
    QTextDocument document;
    const QString baseDir = QFileInfo(m_dataPath).absolutePath();
    DiaryNotebook::prepareDocumentImages(document, baseDir);
    document.setDocumentMargin(48);
    document.setHtml(html);
    DiaryNotebook::prepareDocumentImages(document, baseDir);
    QPrinter printer(QPrinter::HighResolution);
    printer.setDocName(entry->title);
    if (preview) {
        QPrintPreviewDialog dialog(&printer, this);
        connect(&dialog, &QPrintPreviewDialog::paintRequested, this,
                [&document](QPrinter* target) { document.print(target); });
        dialog.exec();
    } else {
        QPrintDialog dialog(&printer, this);
        dialog.setWindowTitle(QStringLiteral("打印日记"));
        if (dialog.exec() == QDialog::Accepted) document.print(&printer);
    }
}

void DiaryWindow::applyPaperStyle() {
    const DiaryPaperDef paper = currentPaperDef();
    m_currentPaperName = paper.name;
    m_warmPaper = paper.name == QStringLiteral("护眼暖纸");
    m_editorPane->setPaper(paper);
    if (m_settingsPage != nullptr) m_settingsPage->setWarmPaper(m_warmPaper);
    refreshPageView();
}

void DiaryWindow::toggleMarkdownPreview() {
    m_markdownPreview = !m_markdownPreview;
    m_editorPane->markdownEditor()->setPreviewVisible(m_markdownPreview);
    m_settingsPage->setMarkdownPreview(m_markdownPreview);
    saveConfig();
}

void DiaryWindow::readAloud(const QString& text) {
    const QString content = text.trimmed().isEmpty() ? QStringLiteral("没有可朗读的内容。") : text.trimmed();
#ifdef Q_OS_WIN
    const QString encoded = QString::fromLatin1(content.toUtf8().toBase64());
    const QString script = QStringLiteral(
        "Add-Type -AssemblyName System.Speech; "
        "$text = [Text.Encoding]::UTF8.GetString([Convert]::FromBase64String('%1')); "
        "$s = New-Object System.Speech.Synthesis.SpeechSynthesizer; $s.Speak($text)").arg(encoded);
    QProcess::startDetached(QStringLiteral("powershell"),
                            {QStringLiteral("-NoProfile"), QStringLiteral("-WindowStyle"), QStringLiteral("Hidden"),
                             QStringLiteral("-Command"), script});
#else
    Q_UNUSED(content);
    ElMessage::info(QStringLiteral("当前平台不支持系统语音朗读"), 1800, this);
#endif
}

void DiaryWindow::onOutlineHeadingActivated(const QString& text, int line) {
    Q_UNUSED(text);
    if (m_editorPane->markdownMode()) {
        QPlainTextEdit* source = m_editorPane->markdownEditor()->source();
        if (source == nullptr) return;
        const QTextBlock block = source->document()->findBlockByNumber(qMax(0, line - 1));
        if (!block.isValid()) return;
        QTextCursor cursor(block);
        source->setTextCursor(cursor);
        source->ensureCursorVisible();
    } else if (QTextEdit* editor = m_editorPane->richText()->editor()) {
        const QTextBlock block = editor->document()->findBlockByNumber(qMax(0, line));
        if (!block.isValid()) return;
        QTextCursor cursor(block);
        editor->setTextCursor(cursor);
        editor->ensureCursorVisible();
    }
}

void DiaryWindow::passwordDialog() {
    auto* content = new DiaryInputContent(QStringLiteral("输入新密码（留空表示清除加密）"), QString(), true);
    content->setConfirmMode(true);
    content->setPlaceholder(QStringLiteral("访问密码"));
    auto* dialog = new ElDialog(QStringLiteral("设置 / 修改访问密码"), this);
    dialog->setDialogWidth(430);
    dialog->setContentWidget(content);
    connect(content, &DiaryInputContent::accepted, this, [this, dialog](const QString& value) {
        dialog->closeOverlay();
        QString error;
        if (!setNotebookPassword(value, &error)) {
            showError(error.isEmpty() ? QStringLiteral("设置密码失败") : error);
            return;
        }
        ElMessage::success(value.isEmpty() ? QStringLiteral("已清除密码，加密已关闭")
                                           : QStringLiteral("密码已设置，日记本已加密保存"),
                          2000, this);
    });
    connect(content, &DiaryInputContent::cancelled, dialog, &ElOverlay::closeOverlay);
    connect(dialog, &ElOverlay::closed, dialog, &QObject::deleteLater);
    dialog->open(this);
}

void DiaryWindow::chooseSyncFolderDialog() {
    const QString start = m_syncFolder.isEmpty() ? QFileInfo(m_dataPath).absolutePath() : m_syncFolder;
    const QString dir = QFileDialog::getExistingDirectory(this, QStringLiteral("选择同步文件夹"), start);
    if (dir.isEmpty()) return;
    setSyncFolder(dir);
    ElMessage::success(QStringLiteral("同步文件夹已设置为：%1").arg(dir), 1800, this);
}

void DiaryWindow::importFilesDialog() {
    const QString dir = QFileInfo(m_dataPath).absolutePath();
    const QStringList paths = QFileDialog::getOpenFileNames(
        this, QStringLiteral("导入文件（可多选）"), dir,
        QStringLiteral("文本 / Markdown / HTML (*.txt *.md *.markdown *.html *.htm)"));
    if (paths.isEmpty()) return;
    const int imported = importBatchFiles(paths);
    if (imported > 0) ElMessage::success(QStringLiteral("已导入 %1 篇").arg(imported), 1800, this);
}

void DiaryWindow::importDayOneDialog() {
    const QString dir = QFileInfo(m_dataPath).absolutePath();
    const QString path = QFileDialog::getOpenFileName(this, QStringLiteral("从 DayOne 导入"), dir,
                                                      QStringLiteral("DayOne JSON (*.json)"));
    if (path.isEmpty()) return;
    const int imported = importDayOneFile(path);
    if (imported > 0) ElMessage::success(QStringLiteral("已从 DayOne 导入 %1 篇日记").arg(imported), 2000, this);
}

void DiaryWindow::exportAllDialog(const QString& kind) {
    const QString dir = QFileInfo(m_dataPath).absolutePath();
    QString filter;
    QString fileName;
    if (kind == QLatin1String("html")) {
        filter = QStringLiteral("HTML 文件 (*.html)");
        fileName = m_notebook.name + QStringLiteral(".html");
    } else if (kind == QLatin1String("txt")) {
        filter = QStringLiteral("文本文件 (*.txt)");
        fileName = m_notebook.name + QStringLiteral(".txt");
    } else if (kind == QLatin1String("md")) {
        filter = QStringLiteral("Markdown 文件 (*.md)");
        fileName = m_notebook.name + QStringLiteral(".md");
    } else {
        filter = QStringLiteral("PDF 文件 (*.pdf)");
        fileName = m_notebook.name + QStringLiteral(".pdf");
    }
    const QString path = QFileDialog::getSaveFileName(this, QStringLiteral("导出"), QDir(dir).filePath(fileName), filter);
    if (path.isEmpty()) return;
    if (kind == QLatin1String("pdf")) {
        exportPdfFile(path, QString());
        return;
    }
    syncCurrentEntryFromEditor();
    QString content;
    if (kind == QLatin1String("html")) content = m_notebook.exportHtml();
    else if (kind == QLatin1String("txt")) content = m_notebook.exportTxt();
    else content = m_notebook.exportMarkdown();
    QString error;
    if (writeTextFile(path, content, &error)) ElMessage::success(QStringLiteral("导出成功"), 1600, this);
    else showError(error);
}

void DiaryWindow::showInfo(const QString& title, const QString& message) {
    ElMessage::info(QStringLiteral("%1：%2").arg(title, message), 3200, this);
}

void DiaryWindow::showError(const QString& message) {
    ElMessage::error(message, 3000, this);
}

void DiaryWindow::checkDueMemos() {
    const QDateTime now = QDateTime::currentDateTime();
    for (const DiaryMemo& memo : m_notebook.memos) {
        if (!memo.enabled || memo.done || !memo.when.isValid()) continue;
        if (m_notifiedMemos.contains(memo.id)) continue;
        const QDateTime remindStart = memo.when.addSecs(-memo.remindMinutes * 60);
        if (now >= remindStart && now <= memo.when.addSecs(60)) {
            m_notifiedMemos.append(memo.id);
            ElMessage::info(QStringLiteral("备忘提醒：%1%2").arg(memo.title,
                                                             memo.content.isEmpty() ? QString() : QStringLiteral(" - ") + memo.content),
                            3500, this);
        }
    }
}

void DiaryWindow::handleCommand(const QString& command) {
    const QString dir = QFileInfo(m_dataPath).absolutePath();
    if (command == QLatin1String("file.save")) {
        saveNotebook(true);
    } else if (command == QLatin1String("file.saveAs")) {
        const QString path = QFileDialog::getSaveFileName(this, QStringLiteral("另存为"), m_dataPath,
                                                          QStringLiteral("ElDiary 日记本 (*.db)"));
        if (!path.isEmpty() && path != m_dataPath) {
            syncCurrentEntryFromEditor();
            const QString old = m_dataPath;
            const QString oldRoot = attachmentsRoot();
            const QString oldPrefix = QFileInfo(oldRoot).fileName();
            m_dataPath = path;
            const QString newRoot = attachmentsRoot();
            const QString newPrefix = QFileInfo(newRoot).fileName();
            copyDirectoryContents(oldRoot, newRoot);
            rewriteAttachmentPrefix(m_notebook, oldPrefix, newPrefix);
            m_notebook.filePath = path;
            m_editorPane->richText()->setBaseDirectory(QFileInfo(path).absolutePath());
            m_editorPane->markdownEditor()->setBaseDirectory(QFileInfo(path).absolutePath());
            m_lastBackupTime = QDateTime();
            if (saveNotebook(true)) {
                updateWindowTitle();
                saveConfig();
            } else {
                rewriteAttachmentPrefix(m_notebook, newPrefix, oldPrefix);
                m_dataPath = old;
                m_notebook.filePath = old;
                m_editorPane->richText()->setBaseDirectory(QFileInfo(old).absolutePath());
                m_editorPane->markdownEditor()->setBaseDirectory(QFileInfo(old).absolutePath());
            }
        }
    } else if (command == QLatin1String("file.open")) {
        const QString path = QFileDialog::getOpenFileName(this, QStringLiteral("打开日记本"), dir,
                                                          QStringLiteral("ElDiary 日记本 (*.db)"));
        if (path.isEmpty()) return;
        if (m_dirty) saveNotebook(false);
        if (DiaryNotebook::needsPassword(path)) {
            auto* content = new DiaryInputContent(QStringLiteral("请输入日记本密码"), QString(), true);
            auto* dialog = new ElDialog(QStringLiteral("打开加密日记本"), this);
            dialog->setDialogWidth(430);
            dialog->setContentWidget(content);
            connect(content, &DiaryInputContent::accepted, this, [this, dialog, path](const QString& pwd) {
                dialog->closeOverlay();
                loadNotebook(path, false, pwd);
            });
            connect(content, &DiaryInputContent::cancelled, dialog, &ElOverlay::closeOverlay);
            connect(dialog, &ElOverlay::closed, dialog, &QObject::deleteLater);
            dialog->open(this);
        } else {
            loadNotebook(path, false);
        }
    } else if (command == QLatin1String("file.newNotebook")) {
        createNewNotebook();
    } else if (command == QLatin1String("file.import")) {
        importFilesDialog();
    } else if (command == QLatin1String("file.importDayOne")) {
        importDayOneDialog();
    } else if (command == QLatin1String("file.exportHtml")) {
        exportAllDialog(QStringLiteral("html"));
    } else if (command == QLatin1String("file.exportTxt")) {
        exportAllDialog(QStringLiteral("txt"));
    } else if (command == QLatin1String("file.exportMd")) {
        exportAllDialog(QStringLiteral("md"));
    } else if (command == QLatin1String("file.exportPdf")) {
        exportAllDialog(QStringLiteral("pdf"));
    } else if (command == QLatin1String("file.exportPng")) {
        if (m_currentId.isEmpty()) return;
        syncCurrentEntryFromEditor();
        const DiaryEntry* entry = m_notebook.findEntry(m_currentId);
        if (entry == nullptr) return;
        const QString defaultPath = QDir(dir).filePath(safeFileName(entry->title) + QStringLiteral(".png"));
        const QString path = QFileDialog::getSaveFileName(this, QStringLiteral("导出为图片"), defaultPath,
                                                          QStringLiteral("PNG 图片 (*.png);;JPEG 图片 (*.jpg *.jpeg)"));
        if (!path.isEmpty()) exportEntryImage(path, m_currentId);
    } else if (command == QLatin1String("file.print")) {
        printEntry(false);
    } else if (command == QLatin1String("file.printPreview")) {
        printEntry(true);
    } else if (command == QLatin1String("file.backup")) {
        showBackupDialog();
    } else if (command == QLatin1String("file.splitMerge")) {
        showSplitMergeDialog();
    } else if (command == QLatin1String("file.exit")) {
        close();
    } else if (command.startsWith(QLatin1String("edit."))) {
        if (command == QLatin1String("edit.find")) {
            showFindDialog();
            return;
        }
        if (command == QLatin1String("edit.search")) {
            showSearchDialog();
            return;
        }
        if (command == QLatin1String("edit.pastePlain")) {
            const QClipboard* clipboard = QApplication::clipboard();
            const QString text = clipboard != nullptr ? clipboard->text() : QString();
            if (text.isEmpty()) return;
            if (m_editorPane->markdownMode()) {
                if (QPlainTextEdit* source = m_editorPane->markdownEditor()->source()) {
                    source->insertPlainText(text);
                    source->setFocus();
                }
            } else if (QTextEdit* editor = m_editorPane->richText()->editor()) {
                QTextCursor cursor = editor->textCursor();
                cursor.insertText(text);
                editor->setTextCursor(cursor);
                editor->setFocus();
            }
            return;
        }
        if (m_editorPane->markdownMode()) {
            QPlainTextEdit* source = m_editorPane->markdownEditor()->source();
            if (source == nullptr) return;
            if (command == QLatin1String("edit.undo")) source->undo();
            else if (command == QLatin1String("edit.redo")) source->redo();
            else if (command == QLatin1String("edit.cut")) source->cut();
            else if (command == QLatin1String("edit.copy")) source->copy();
            else if (command == QLatin1String("edit.paste")) source->paste();
            else if (command == QLatin1String("edit.selectAll")) source->selectAll();
            else if (command == QLatin1String("edit.delete")) {
                QTextCursor cursor = source->textCursor();
                if (cursor.hasSelection()) cursor.removeSelectedText();
                else cursor.deleteChar();
                source->setTextCursor(cursor);
            }
            return;
        }
        QTextEdit* editor = m_editorPane->richText()->editor();
        if (editor == nullptr) return;
        if (command == QLatin1String("edit.undo")) editor->undo();
        else if (command == QLatin1String("edit.redo")) editor->redo();
        else if (command == QLatin1String("edit.cut")) editor->cut();
        else if (command == QLatin1String("edit.copy")) editor->copy();
        else if (command == QLatin1String("edit.paste")) editor->paste();
        else if (command == QLatin1String("edit.selectAll")) editor->selectAll();
        else if (command == QLatin1String("edit.delete")) {
            QTextCursor cursor = editor->textCursor();
            if (cursor.hasSelection()) cursor.removeSelectedText();
            else cursor.deleteChar();
            editor->setTextCursor(cursor);
        }
    } else if (command == QLatin1String("view.rail")) {
        setRailVisible(!m_railVisible);
    } else if (command == QLatin1String("view.calendar")) {
        m_showCalendar = !m_showCalendar;
        m_sidebar->setSectionsVisible(m_showCalendar, m_showTags, m_showTree);
        saveConfig();
    } else if (command == QLatin1String("view.tags")) {
        m_showTags = !m_showTags;
        m_sidebar->setSectionsVisible(m_showCalendar, m_showTags, m_showTree);
        saveConfig();
    } else if (command == QLatin1String("view.tree")) {
        m_showTree = !m_showTree;
        m_sidebar->setSectionsVisible(m_showCalendar, m_showTags, m_showTree);
        saveConfig();
    } else if (command == QLatin1String("view.outline")) {
        setOutlineVisible(!m_outlineVisible);
    } else if (command == QLatin1String("view.toolbar")) {
        setEditorToolbarVisible(!m_editorToolbar);
    } else if (command == QLatin1String("view.markdownPreview")) {
        toggleMarkdownPreview();
    } else if (command == QLatin1String("view.warmPaper")) {
        applyPaper(m_warmPaper ? QStringLiteral("白色") : QStringLiteral("护眼暖纸"));
        saveConfig();
    } else if (command == QLatin1String("view.fullscreen")) {
        toggleFullScreen();
    } else if (command == QLatin1String("view.top")) {
        setAlwaysOnTop(!m_alwaysOnTop);
    } else if (command == QLatin1String("view.dark")) {
        applySkin(DiarySkin::currentName() == QLatin1String("Dark") ? QStringLiteral("Default") : QStringLiteral("Dark"));
    } else if (command == QLatin1String("view.markdown")) {
        toggleMarkdownMode();
    } else if (command == QLatin1String("view.pageView")) {
        setPageViewEnabled(!pageViewEnabled());
    } else if (command == QLatin1String("view.customizeToolbar")) {
        showToolbarCustomizeDialog();
    } else if (command == QLatin1String("diary.new")) {
        createEntry(QDate::currentDate(), QStringLiteral("无标题"), QStringLiteral("<p> </p>"));
        focusEditor();
    } else if (command == QLatin1String("diary.today")) {
        newTodayEntry();
    } else if (command == QLatin1String("diary.clone")) {
        if (m_currentId.isEmpty()) return;
        if (m_dirty) saveNotebook(false);
        syncCurrentEntryFromEditor();
        const QString id = m_notebook.cloneEntry(m_currentId);
        refreshAll();
        openEntry(id, true);
        saveNotebook(false);
    } else if (command == QLatin1String("diary.delete")) {
        if (!m_currentId.isEmpty()) deleteEntry(m_currentId);
    } else if (command == QLatin1String("diary.toggleDocument") || command == QLatin1String("entry.moveDocument")) {
        toggleDocumentMode();
    } else if (command == QLatin1String("diary.timeline") || command == QLatin1String("tools.timeline")) {
        showTimelineDialog();
    } else if (command == QLatin1String("diary.pastToday") || command == QLatin1String("tools.pastToday")) {
        showPastTodayDialog();
    } else if (command == QLatin1String("insert.datetime")) {
        insertPlainTextAtCursor(QDateTime::currentDateTime().toString(QStringLiteral("yyyy-MM-dd HH:mm")));
    } else if (command == QLatin1String("insert.date")) {
        insertPlainTextAtCursor(QDate::currentDate().toString(QStringLiteral("yyyy-MM-dd")));
    } else if (command == QLatin1String("insert.time")) {
        insertPlainTextAtCursor(QTime::currentTime().toString(QStringLiteral("HH:mm")));
    } else if (command == QLatin1String("insert.lunarDate")) {
        insertPlainTextAtCursor(DiaryLunar::fullText(QDate::currentDate()));
    } else if (command == QLatin1String("insert.codeBlock")) {
        insertCodeBlock();
    } else if (command == QLatin1String("insert.symbol")) {
        showSymbolDialog();
    } else if (command == QLatin1String("insert.image")) {
        insertImageDialog();
    } else if (command == QLatin1String("insert.link")) {
        insertLinkDialog();
    } else if (command == QLatin1String("insert.todo")) {
        insertTodo();
    } else if (command == QLatin1String("insert.divider")) {
        if (m_editorPane->markdownMode()) insertPlainTextAtCursor(QStringLiteral("\n---\n"));
        else insertHtmlAtCursor(QStringLiteral("<hr/>"));
    } else if (command == QLatin1String("insert.table")) {
        insertTable(3, 3);
    } else if (command == QLatin1String("attach.add")) {
        attachFileDialog();
    } else if (command == QLatin1String("attach.manage")) {
        showAttachmentDialog();
    } else if (command == QLatin1String("attach.addLink")) {
        insertLinkDialog();
    } else if (command == QLatin1String("attach.addComment")) {
        addCommentDialog();
    } else if (command == QLatin1String("format.font")) {
        showFontDialog();
    } else if (command == QLatin1String("format.fontIncrease")) {
        adjustEditorFontSize(1);
    } else if (command == QLatin1String("format.fontDecrease")) {
        adjustEditorFontSize(-1);
    } else if (command == QLatin1String("format.color")) {
        showColorDialog(false);
    } else if (command == QLatin1String("format.highlight")) {
        showColorDialog(true);
    } else if (command == QLatin1String("format.painter")) {
        if (m_painterActive) cancelFormatPainter();
        else startFormatPainter(false);
    } else if (command == QLatin1String("format.painterContinuous")) {
        if (m_painterActive) cancelFormatPainter();
        else startFormatPainter(true);
    } else if (command == QLatin1String("format.toTraditional")) {
        convertEditorText(true);
    } else if (command == QLatin1String("format.toSimplified")) {
        convertEditorText(false);
    } else if (command.startsWith(QLatin1String("format."))) {
        applyFormat(command);
    } else if (command.startsWith(QLatin1String("table."))) {
        applyTableCommand(command);
    } else if (command == QLatin1String("fav.toggle")) {
        if (m_currentId.isEmpty()) return;
        syncCurrentEntryFromEditor();
        m_notebook.toggleStar(m_currentId);
        refreshAll();
        saveNotebook(false);
    } else if (command == QLatin1String("fav.list") || command == QLatin1String("tools.favorites")) {
        showFavoritesDialog();
    } else if (command == QLatin1String("tools.wordCount")) {
        showStatsDialog();
    } else if (command == QLatin1String("tools.todoSummary")) {
        showTodoSummaryDialog();
    } else if (command == QLatin1String("tools.ai")) {
        showAiDialog();
    } else if (command == QLatin1String("tools.calculator")) {
        showCalculatorDialog();
    } else if (command == QLatin1String("tools.templates")) {
        showTemplateManager();
    } else if (command == QLatin1String("tools.papers")) {
        showPaperManager();
    } else if (command == QLatin1String("tools.styles")) {
        showStyleManager();
    } else if (command == QLatin1String("tools.lifeCalendar")) {
        showLifeCalendarDialog();
    } else if (command == QLatin1String("tools.skins")) {
        showSkinDialog();
    } else if (command == QLatin1String("tools.settings")) {
        setPage(QStringLiteral("settings"));
    } else if (command == QLatin1String("help.help")) {
        showHelpDialog();
    } else if (command == QLatin1String("help.about")) {
        showAboutDialog();
    } else if (command == QLatin1String("member")) {
        showInfo(QStringLiteral("会员服务"),
                 QStringLiteral("本地版无需登录与会员：数据保存在本地 SQLite 数据库（.db），可使用文件夹同步到网盘 / 共享目录；"
                                "AI 写作助手为本地离线规则实现，未上传任何内容。"));
    }
}


namespace {

int convertTextInRange(QTextDocument* document, int start, int end, bool toTraditional) {
    if (document == nullptr || end <= start) return 0;
    struct Segment {
        int pos;
        int len;
        QString replacement;
        QTextCharFormat format;
    };
    QList<Segment> segments;
    const int docEnd = qMax(0, document->characterCount() - 1);
    start = qBound(0, start, docEnd);
    end = qBound(0, end, docEnd);
    for (QTextBlock block = document->begin(); block.isValid(); block = block.next()) {
        if (block.position() >= end) break;
        for (QTextBlock::iterator it = block.begin(); !it.atEnd(); ++it) {
            const QTextFragment fragment = it.fragment();
            if (!fragment.isValid() || fragment.charFormat().isImageFormat()) continue;
            const int fragStart = fragment.position();
            const int fragEnd = fragStart + fragment.length();
            if (fragEnd <= start || fragStart >= end) continue;
            const int from = qMax(fragStart, start);
            const int to = qMin(fragEnd, end);
            const int offset = from - fragStart;
            const QString original = fragment.text().mid(offset, to - from);
            const QString converted = DiaryChinese::convert(original, toTraditional);
            if (converted != original) {
                segments.append({from, to - from, converted, fragment.charFormat()});
            }
        }
    }
    if (segments.isEmpty()) return end - start;
    QTextCursor cursor(document);
    cursor.beginEditBlock();
    for (int i = segments.size() - 1; i >= 0; --i) {
        const Segment& segment = segments.at(i);
        cursor.setPosition(segment.pos);
        cursor.setPosition(segment.pos + segment.len, QTextCursor::KeepAnchor);
        cursor.insertText(segment.replacement, segment.format);
    }
    cursor.endEditBlock();
    return end - start;
}

} // namespace

DiaryTemplateContext DiaryWindow::templateContext() const {
    DiaryTemplateContext context;
    context.notebookName = m_notebook.name;
    if (const DiaryEntry* entry = m_notebook.findEntry(m_currentId)) {
        context.title = entry->title;
        context.tags = entry->tags.join(QStringLiteral(" / "));
    }
    context.weather = m_weatherText;
    context.date = QDate::currentDate();
    context.now = QDateTime::currentDateTime();
    return context;
}

QStringList DiaryWindow::templateNames() const {
    QStringList names;
    for (const DiaryTemplateDef& def : m_templates) names.append(def.name);
    return names;
}

bool DiaryWindow::saveTemplate(const QString& name, const QString& description, const QString& content,
                               QString* error) {
    const QString trimmed = name.trimmed();
    if (trimmed.isEmpty()) {
        if (error != nullptr) *error = QStringLiteral("模板名称不能为空");
        return false;
    }
    for (DiaryTemplateDef& def : m_templates) {
        if (def.name != trimmed) continue;
        if (def.builtIn) {
            if (error != nullptr) *error = QStringLiteral("内置模板不可覆盖，请另起名称");
            return false;
        }
        def.description = description.trimmed();
        def.content = content;
        saveConfig();
        return true;
    }
    DiaryTemplateDef def;
    def.name = trimmed;
    def.description = description.trimmed();
    def.content = content;
    def.builtIn = false;
    m_templates.append(def);
    saveConfig();
    return true;
}

bool DiaryWindow::removeTemplate(const QString& name) {
    for (int i = 0; i < m_templates.size(); ++i) {
        if (m_templates.at(i).name != name) continue;
        if (m_templates.at(i).builtIn) return false;
        m_templates.removeAt(i);
        if (m_defaultTemplate == name) {
            m_defaultTemplate = m_templates.isEmpty() ? QString() : m_templates.first().name;
        }
        saveConfig();
        return true;
    }
    return false;
}

bool DiaryWindow::setDefaultTemplate(const QString& name) {
    if (findTemplate(m_templates, name) == nullptr) return false;
    m_defaultTemplate = name;
    saveConfig();
    return true;
}

bool DiaryWindow::insertTemplate(const QString& name) {
    const DiaryTemplateDef* def = findTemplate(m_templates, name);
    if (def == nullptr) return false;
    const QString html = expandTemplateMacros(def->content, templateContext());
    if (m_currentId.isEmpty()) {
        createEntry(QDate::currentDate(), def->name, html);
        focusEditor();
    } else {
        if (m_editorPane->pageViewEnabled()) setPageViewEnabled(false);
        insertHtmlAtCursor(html);
        onEditorTextChanged();
    }
    return true;
}

QStringList DiaryWindow::paperNames() const {
    QStringList names;
    for (const DiaryPaperDef& paper : m_papers) names.append(paper.name);
    return names;
}

bool DiaryWindow::savePaper(const DiaryPaperDef& paper, QString* error) {
    DiaryPaperDef def = paper;
    def.name = paper.name.trimmed();
    if (def.name.isEmpty()) {
        if (error != nullptr) *error = QStringLiteral("纸张名称不能为空");
        return false;
    }
    if (def.kind.isEmpty()) def.kind = QStringLiteral("plain");
    if (!QColor(def.baseColor).isValid()) def.baseColor = QStringLiteral("#FFFFFF");
    if (!QColor(def.lineColor).isValid()) def.lineColor = QStringLiteral("#D9E2EC");
    def.spacing = qBound(8, def.spacing, 64);
    def.builtIn = false;
    for (DiaryPaperDef& existing : m_papers) {
        if (existing.name != def.name) continue;
        if (existing.builtIn) {
            if (error != nullptr) *error = QStringLiteral("内置纸张不可覆盖，请另起名称");
            return false;
        }
        existing = def;
        saveConfig();
        if (m_currentPaperName == def.name) applyPaperStyle();
        return true;
    }
    m_papers.append(def);
    saveConfig();
    return true;
}

bool DiaryWindow::removePaper(const QString& name) {
    for (int i = 0; i < m_papers.size(); ++i) {
        if (m_papers.at(i).name != name) continue;
        if (m_papers.at(i).builtIn) return false;
        const bool wasCurrent = m_currentPaperName == name;
        m_papers.removeAt(i);
        if (m_defaultPaper == name) {
            m_defaultPaper = findPaper(m_papers, QStringLiteral("白色")) != nullptr
                ? QStringLiteral("白色")
                : (m_papers.isEmpty() ? QString() : m_papers.first().name);
        }
        if (wasCurrent) m_currentPaperName = m_defaultPaper;
        saveConfig();
        if (wasCurrent) applyPaperStyle();
        return true;
    }
    return false;
}

bool DiaryWindow::setDefaultPaper(const QString& name) {
    if (findPaper(m_papers, name) == nullptr) return false;
    m_defaultPaper = name;
    DiaryEntry* entry = m_notebook.findEntry(m_currentId);
    if (entry == nullptr || entry->paper.isEmpty()) {
        m_currentPaperName = name;
        applyPaperStyle();
    }
    saveConfig();
    return true;
}

bool DiaryWindow::applyPaper(const QString& name) {
    if (findPaper(m_papers, name) == nullptr) return false;
    m_currentPaperName = name;
    applyPaperStyle();
    if (DiaryEntry* entry = m_notebook.findEntry(m_currentId)) {
        entry->paper = name;
        m_dirty = true;
        m_titleBar->setDirty(true);
        saveNotebook(false);
    }
    saveConfig();
    return true;
}

QString DiaryWindow::currentPaperName() const {
    return currentPaperDef().name;
}

DiaryPaperDef DiaryWindow::currentPaperDef() const {
    if (!m_currentPaperName.isEmpty()) {
        if (const DiaryPaperDef* paper = findPaper(m_papers, m_currentPaperName)) return *paper;
    }
    if (const DiaryPaperDef* paper = findPaper(m_papers, m_defaultPaper)) return *paper;
    if (m_warmPaper) {
        if (const DiaryPaperDef* paper = findPaper(m_papers, QStringLiteral("护眼暖纸"))) return *paper;
    }
    return m_papers.isEmpty() ? defaultPapers().first() : m_papers.first();
}

void DiaryWindow::applyPaperToEntry(DiaryEntry* entry) const {
    if (entry != nullptr && entry->paper.isEmpty()) entry->paper = m_defaultPaper;
}

QStringList DiaryWindow::styleNames() const {
    QStringList names;
    for (const DiaryStyleDef& style : m_styles) names.append(style.name);
    return names;
}

bool DiaryWindow::saveStyle(const DiaryStyleDef& style, QString* error) {
    DiaryStyleDef def = style;
    def.name = style.name.trimmed();
    if (def.name.isEmpty()) {
        if (error != nullptr) *error = QStringLiteral("样式名称不能为空");
        return false;
    }
    def.headingLevel = qBound(0, def.headingLevel, 4);
    def.fontScale = qBound(0.6, def.fontScale, 3.0);
    def.alignment = qBound(0, def.alignment, 2);
    def.lineHeight = qBound(80.0, def.lineHeight, 300.0);
    def.builtIn = false;
    for (DiaryStyleDef& existing : m_styles) {
        if (existing.name != def.name) continue;
        if (existing.builtIn) {
            if (error != nullptr) *error = QStringLiteral("内置样式不可覆盖，请另起名称");
            return false;
        }
        existing = def;
        m_editorPane->formatBar()->setStyleNames(DiaryUi::styleNames(m_styles));
        saveConfig();
        return true;
    }
    m_styles.append(def);
    m_editorPane->formatBar()->setStyleNames(DiaryUi::styleNames(m_styles));
    saveConfig();
    return true;
}

bool DiaryWindow::removeStyle(const QString& name) {
    for (int i = 0; i < m_styles.size(); ++i) {
        if (m_styles.at(i).name != name) continue;
        if (m_styles.at(i).builtIn) return false;
        m_styles.removeAt(i);
        if (m_currentStyle == name) m_currentStyle = QStringLiteral("正文");
        m_editorPane->formatBar()->setStyleNames(DiaryUi::styleNames(m_styles));
        m_editorPane->formatBar()->setCurrentStyle(m_currentStyle);
        saveConfig();
        return true;
    }
    return false;
}

void DiaryWindow::applyParagraphStyle(const QString& name) {
    const DiaryStyleDef* style = findStyle(m_styles, name);
    if (style == nullptr) style = findStyle(m_styles, QStringLiteral("正文"));
    if (style == nullptr) return;
    m_currentStyle = style->name;
    m_editorPane->formatBar()->setCurrentStyle(style->name);
    if (m_editorPane->markdownMode()) {
        QPlainTextEdit* source = m_editorPane->markdownEditor()->source();
        if (source == nullptr) return;
        const QTextCursor cursor = source->textCursor();
        const QTextBlock firstBlock = source->document()->findBlock(cursor.selectionStart());
        const QString firstName = firstBlock.text();
        const bool isHeading = style->headingLevel > 0;
        if (isHeading) {
            const QString prefix = QString(style->headingLevel, QLatin1Char('#')) + QStringLiteral(" ");
            if (!firstName.startsWith(prefix)) {
                applyFormat(QStringLiteral("format.h%1").arg(style->headingLevel));
            }
        } else if (style->quote) {
            if (!firstName.startsWith(QStringLiteral("> "))) applyFormat(QStringLiteral("format.quote"));
        } else if (style->code) {
            if (!firstName.trimmed().startsWith(QStringLiteral("```"))) applyFormat(QStringLiteral("format.code"));
        } else {
            if (firstName.startsWith(QLatin1Char('#'))) applyFormat(QStringLiteral("format.body"));
            else if (firstName.startsWith(QStringLiteral("> "))) applyFormat(QStringLiteral("format.quote"));
            else if (firstName.trimmed().startsWith(QStringLiteral("```"))) applyFormat(QStringLiteral("format.code"));
        }
        updateStatus();
        return;
    }
    QTextEdit* editor = m_editorPane->richText()->editor();
    if (editor == nullptr) return;
    QTextDocument* document = editor->document();
    const QTextCursor saved = editor->textCursor();
    const QList<QTextBlock> blocks = selectedBlocks(document, saved);
    if (blocks.isEmpty()) return;
    QTextCursor edit(document);
    edit.beginEditBlock();
    for (const QTextBlock& block : blocks) {
        if (QTextList* list = block.textList()) list->remove(block);
        clearTextFragments(block);
        QTextCursor cursor(block);
        QTextBlockFormat blockFormat;
        blockFormat.setHeadingLevel(style->headingLevel);
        blockFormat.setLineHeight(style->lineHeight, QTextBlockFormat::ProportionalHeight);
        if (style->headingLevel > 0) {
            blockFormat.setTopMargin(8.0);
            blockFormat.setBottomMargin(4.0);
        }
        if (style->alignment == 1) blockFormat.setAlignment(Qt::AlignHCenter);
        else if (style->alignment == 2) blockFormat.setAlignment(Qt::AlignRight);
        else blockFormat.setAlignment(Qt::AlignLeft);
        if (style->quote) blockFormat.setLeftMargin(24.0);
        else if (style->code) blockFormat.setLeftMargin(12.0);
        cursor.setBlockFormat(blockFormat);
        QTextCharFormat charFormat;
        charFormat.setFontPointSize(14.0 * style->fontScale * 0.75);
        charFormat.setFontWeight(style->bold ? QFont::Bold : QFont::Normal);
        charFormat.setFontItalic(style->italic);
        charFormat.setFontUnderline(style->underline);
        charFormat.setFontStrikeOut(style->strikeOut);
        if (style->code) {
            charFormat.setFontFamilies({QStringLiteral("Consolas"), QStringLiteral("Courier New")});
            charFormat.setBackground(QColor(0, 0, 0, 16));
        }
        if (!style->color.isEmpty() && QColor(style->color).isValid()) {
            charFormat.setForeground(QColor(style->color));
        }
        if (!block.begin().atEnd()) mergeFormatOnTextFragments(block, charFormat);
        else cursor.mergeCharFormat(charFormat);
    }
    edit.endEditBlock();
    editor->setTextCursor(saved);
    m_editorPane->richText()->refreshCodeHighlight();
    editor->setFocus();
    onEditorTextChanged();
    updateCursorStatus();
}

void DiaryWindow::setToolbarCommands(const QStringList& commands) {
    QSet<QString> known;
    for (const auto& item : allToolbarCommands()) known.insert(item.first);
    QStringList valid;
    for (const QString& command : commands) {
        if (known.contains(command) && !valid.contains(command)) valid.append(command);
    }
    if (valid.isEmpty()) valid = defaultToolbarCommands();
    m_toolbarCommands = valid;
    m_editorPane->formatBar()->setCommands(valid);
    saveConfig();
}

QList<QPair<QString, QString>> DiaryWindow::availableToolbarCommands() const {
    return allToolbarCommands();
}

bool DiaryWindow::startFormatPainter(bool continuous) {
    if (m_editorPane->pageViewEnabled()) setPageViewEnabled(false);
    if (m_editorPane->markdownMode()) {
        QPlainTextEdit* source = m_editorPane->markdownEditor()->source();
        if (source == nullptr) return false;
        m_painterCharFormat = source->textCursor().charFormat();
        m_painterBlockFormat = source->textCursor().blockFormat();
        m_painterHasBlock = true;
    } else {
        QTextEdit* editor = m_editorPane->richText()->editor();
        if (editor == nullptr) return false;
        const QTextCursor cursor = editor->textCursor();
        m_painterCharFormat = cursor.charFormat();
        m_painterBlockFormat = cursor.blockFormat();
        m_painterHasBlock = true;
    }
    m_painterActive = true;
    m_painterContinuous = continuous;
    m_editorPane->formatBar()->setPainterActive(true);
    m_statusBar->setLeftText(continuous ? QStringLiteral("格式刷已开启（连续使用 · Esc 取消）")
                                        : QStringLiteral("格式刷已开启（选择目标后自动关闭）"));
    m_statusBar->update();
    return true;
}

bool DiaryWindow::applyFormatPainterToSelection() {
    if (!m_painterActive) return false;
    if (m_editorPane->markdownMode()) {
        QPlainTextEdit* source = m_editorPane->markdownEditor()->source();
        if (source == nullptr) return false;
        QTextCursor cursor = source->textCursor();
        if (!cursor.hasSelection()) cursor.setPosition(cursor.position(), QTextCursor::KeepAnchor);
        cursor.mergeCharFormat(m_painterCharFormat);
        if (m_painterHasBlock) cursor.mergeBlockFormat(m_painterBlockFormat);
        source->setTextCursor(cursor);
        source->setFocus();
    } else {
        QTextEdit* editor = m_editorPane->richText()->editor();
        if (editor == nullptr) return false;
        QTextCursor cursor = editor->textCursor();
        if (!cursor.hasSelection()) {
            cursor.select(QTextCursor::WordUnderCursor);
            if (!cursor.hasSelection()) {
                cursor.mergeCharFormat(m_painterCharFormat);
                if (m_painterHasBlock) cursor.mergeBlockFormat(m_painterBlockFormat);
                editor->setTextCursor(cursor);
                editor->setFocus();
                onEditorTextChanged();
                if (!m_painterContinuous) cancelFormatPainter();
                return true;
            }
        }
        cursor.mergeCharFormat(m_painterCharFormat);
        if (m_painterHasBlock) {
            QTextDocument* document = editor->document();
            const QList<QTextBlock> blocks = selectedBlocks(document, cursor);
            QTextCursor edit(document);
            edit.beginEditBlock();
            for (const QTextBlock& block : blocks) {
                if (!block.isValid()) continue;
                QTextCursor blockCursor(block);
                blockCursor.mergeBlockFormat(m_painterBlockFormat);
            }
            edit.endEditBlock();
        }
        editor->setTextCursor(cursor);
        editor->setFocus();
        onEditorTextChanged();
    }
    if (!m_painterContinuous) cancelFormatPainter();
    return true;
}

void DiaryWindow::cancelFormatPainter() {
    m_painterActive = false;
    m_painterContinuous = false;
    m_painterHasBlock = false;
    if (m_editorPane != nullptr) m_editorPane->formatBar()->setPainterActive(false);
    if (m_statusBar != nullptr) {
        const DiaryEntry* entry = m_notebook.findEntry(m_currentId);
        m_statusBar->setLeftText(entry != nullptr && entry->deleted ? QStringLiteral("已删除（回收站）")
                                : (m_editorPane != nullptr && m_editorPane->markdownMode()
                                       ? QStringLiteral("Markdown 编辑模式") : QStringLiteral("富文本编辑模式")));
        m_statusBar->update();
    }
}

int DiaryWindow::convertEditorText(bool toTraditional) {
    if (pageViewEnabled()) setPageViewEnabled(false);
    if (m_editorPane->markdownMode()) {
        QPlainTextEdit* source = m_editorPane->markdownEditor()->source();
        if (source == nullptr) return 0;
        QTextDocument* document = source->document();
        QTextCursor cursor = source->textCursor();
        const bool hadSelection = cursor.hasSelection();
        const int start = hadSelection ? cursor.selectionStart() : 0;
        const int end = hadSelection ? cursor.selectionEnd() : document->characterCount() - 1;
        const int processed = convertTextInRange(document, start, end, toTraditional);
        cursor.setPosition(start);
        if (hadSelection) cursor.setPosition(end, QTextCursor::KeepAnchor);
        source->setTextCursor(cursor);
        source->setFocus();
        onEditorTextChanged();
        return processed;
    }
    QTextEdit* editor = m_editorPane->richText()->editor();
    if (editor == nullptr) return 0;
    QTextDocument* document = editor->document();
    QTextCursor cursor = editor->textCursor();
    const bool hadSelection = cursor.hasSelection();
    const int start = hadSelection ? cursor.selectionStart() : 0;
    const int end = hadSelection ? cursor.selectionEnd() : document->characterCount() - 1;
    const int processed = convertTextInRange(document, start, end, toTraditional);
    cursor.setPosition(start);
    if (hadSelection) cursor.setPosition(end, QTextCursor::KeepAnchor);
    editor->setTextCursor(cursor);
    editor->setFocus();
    onEditorTextChanged();
    return processed;
}

bool DiaryWindow::pageViewEnabled() const {
    return m_editorPane != nullptr && m_editorPane->pageViewEnabled();
}

DiaryPageView* DiaryWindow::pageView() const {
    return m_editorPane != nullptr ? m_editorPane->pageView() : nullptr;
}

int DiaryWindow::pageCount() const {
    return pageView() != nullptr ? pageView()->pageCount() : 0;
}

void DiaryWindow::refreshPageView() {
    if (m_editorPane == nullptr || !m_editorPane->pageViewEnabled()) return;
    if (m_currentId.isEmpty()) return;
    QString html;
    if (m_editorPane->markdownMode()) {
        html = DiaryNotebook::markdownToHtml(m_editorPane->markdownEditor()->markdown());
    } else if (QTextEdit* editor = m_editorPane->richText()->editor()) {
        html = editor->toHtml();
    } else {
        html = currentEditorContent();
    }
    m_editorPane->setPageContent(html, QFileInfo(m_dataPath).absolutePath(), currentPaperDef());
}

void DiaryWindow::setPageViewEnabled(bool enabled) {
    if (enabled == pageViewEnabled()) return;
    if (enabled) {
        if (m_currentId.isEmpty()) return;
        if (m_editorIdleTimer != nullptr && m_editorIdleTimer->isActive()) flushEditorUpdates();
        QString html;
        if (m_editorPane->markdownMode()) {
            html = DiaryNotebook::markdownToHtml(m_editorPane->markdownEditor()->markdown());
        } else if (QTextEdit* editor = m_editorPane->richText()->editor()) {
            html = editor->toHtml();
        } else {
            html = currentEditorContent();
        }
        m_editorPane->setPageContent(html, QFileInfo(m_dataPath).absolutePath(), currentPaperDef());
        if (m_editorPane->pageView() != nullptr) m_editorPane->pageView()->setZoomPercent(m_zoom);
        m_editorPane->setPageViewEnabled(true);
        m_statusBar->setLeftText(QStringLiteral("分页视图（只读 · 双击页面返回编辑）"));
    } else {
        m_editorPane->setPageViewEnabled(false);
        const DiaryEntry* entry = m_notebook.findEntry(m_currentId);
        m_statusBar->setLeftText(entry != nullptr && entry->deleted ? QStringLiteral("已删除（回收站）")
                                : (m_editorPane->markdownMode() ? QStringLiteral("Markdown 编辑模式")
                                                                 : QStringLiteral("富文本编辑模式")));
        focusEditor();
    }
    m_statusBar->update();
}

void DiaryWindow::setBirthDate(const QDate& date) {
    m_birthDate = date;
    saveConfig();
}

void DiaryWindow::showLifeCalendarDialog() {
    auto* dialog = new ElDialog(QStringLiteral("人生月历"), this);
    dialog->setDialogWidth(840);
    auto* panel = new DiaryLifeCalendarPanel();
    panel->setBirthDate(m_birthDate.isValid() ? m_birthDate : QDate(1990, 1, 1));
    dialog->setContentWidget(panel);
    connect(panel, &DiaryLifeCalendarPanel::birthDateChanged, this, [this](const QDate& date) {
        setBirthDate(date);
    });
    connect(dialog, &ElOverlay::closed, dialog, &QObject::deleteLater);
    dialog->open(this);
}

void DiaryWindow::showImageEditor(const QString& path) {
    if (path.isEmpty() || !QFileInfo::exists(path)) {
        showError(QStringLiteral("图片文件不存在或已被移动"));
        return;
    }
    auto* dialog = new ElDialog(QStringLiteral("图片编辑器"), this);
    dialog->setDialogWidth(820);
    auto* editor = new DiaryImageEditor();
    if (!editor->loadImage(path)) {
        delete editor;
        dialog->deleteLater();
        showError(QStringLiteral("无法打开图片文件"));
        return;
    }
    dialog->setContentWidget(editor);
    connect(editor, &DiaryImageEditor::saved, this, [this, dialog](const QString& savedPath) {
        QTextEdit* richEditor = m_editorPane->richText()->editor();
        if (richEditor != nullptr) {
            const QImage updated(savedPath);
            if (!updated.isNull()) {
                QTextDocument* document = richEditor->document();
                for (QTextBlock block = document->begin(); block.isValid(); block = block.next()) {
                    for (QTextBlock::iterator it = block.begin(); !it.atEnd(); ++it) {
                        const QTextFragment fragment = it.fragment();
                        if (!fragment.isValid() || !fragment.charFormat().isImageFormat()) continue;
                        const QString name = fragment.charFormat().toImageFormat().name();
                        const QUrl url(name);
                        QString resolved;
                        if (url.isLocalFile()) resolved = url.toLocalFile();
                        else if (QDir::isAbsolutePath(name)) resolved = name;
                        else resolved = QDir(m_editorPane->richText()->baseDirectory()).filePath(name);
                        if (resolved == savedPath || name == savedPath) {
                            document->addResource(QTextDocument::ImageResource, QUrl(name), updated);
                        }
                    }
                }
            }
            m_editorPane->richText()->syncImageResources();
            richEditor->viewport()->update();
            onEditorTextChanged();
        }
        dialog->closeOverlay();
    });
    connect(editor, &DiaryImageEditor::cancelled, dialog, &ElOverlay::closeOverlay);
    connect(dialog, &ElOverlay::closed, dialog, &QObject::deleteLater);
    dialog->open(this);
}

void DiaryWindow::showTemplateManager() {
    auto* dialog = new ElDialog(QStringLiteral("模板管理"), this);
    dialog->setDialogWidth(780);
    auto* manager = new DiaryTemplateManager();
    auto refresh = [this, manager]() { manager->setTemplates(m_templates, m_defaultTemplate); };
    refresh();
    dialog->setContentWidget(manager);
    connect(manager, &DiaryTemplateManager::saveRequested, this,
            [this, refresh](const QString& name, const QString& description, const QString& content) {
                QString error;
                if (!saveTemplate(name, description, content, &error)) {
                    showError(error);
                    return;
                }
                refresh();
            });
    connect(manager, &DiaryTemplateManager::deleteRequested, this, [this, refresh](const QString& name) {
        if (const DiaryTemplateDef* def = findTemplate(m_templates, name); def != nullptr && def->builtIn) {
            showError(QStringLiteral("内置模板不可删除"));
            return;
        }
        removeTemplate(name);
        refresh();
    });
    connect(manager, &DiaryTemplateManager::applyRequested, this, [this, dialog](const QString& name) {
        insertTemplate(name);
        dialog->closeOverlay();
    });
    connect(manager, &DiaryTemplateManager::defaultRequested, this, [this, refresh](const QString& name) {
        setDefaultTemplate(name);
        refresh();
    });
    connect(dialog, &ElOverlay::closed, dialog, &QObject::deleteLater);
    dialog->open(this);
}

void DiaryWindow::showPaperManager() {
    auto* dialog = new ElDialog(QStringLiteral("纸张管理"), this);
    dialog->setDialogWidth(780);
    auto* manager = new DiaryPaperManager();
    auto refresh = [this, manager]() { manager->setPapers(m_papers, m_defaultPaper); };
    refresh();
    dialog->setContentWidget(manager);
    connect(manager, &DiaryPaperManager::saveRequested, this, [this, refresh](const DiaryPaperDef& paper) {
        QString error;
        if (!savePaper(paper, &error)) {
            showError(error);
            return;
        }
        refresh();
    });
    connect(manager, &DiaryPaperManager::deleteRequested, this, [this, refresh](const QString& name) {
        if (const DiaryPaperDef* def = findPaper(m_papers, name); def != nullptr && def->builtIn) {
            showError(QStringLiteral("内置纸张不可删除"));
            return;
        }
        removePaper(name);
        refresh();
    });
    connect(manager, &DiaryPaperManager::applyRequested, this, [this, dialog](const QString& name) {
        if (applyPaper(name)) {
            ElMessage::info(QStringLiteral("已应用纸张「%1」").arg(name), 1200, this);
            dialog->closeOverlay();
        }
    });
    connect(manager, &DiaryPaperManager::defaultRequested, this, [this, refresh](const QString& name) {
        setDefaultPaper(name);
        refresh();
    });
    connect(dialog, &ElOverlay::closed, dialog, &QObject::deleteLater);
    dialog->open(this);
}

void DiaryWindow::showStyleManager() {
    auto* dialog = new ElDialog(QStringLiteral("样式管理"), this);
    dialog->setDialogWidth(720);
    auto* manager = new DiaryStyleManager();
    auto refresh = [this, manager]() { manager->setStyles(m_styles); };
    refresh();
    dialog->setContentWidget(manager);
    connect(manager, &DiaryStyleManager::saveRequested, this, [this, refresh](const DiaryStyleDef& style) {
        QString error;
        if (!saveStyle(style, &error)) {
            showError(error);
            return;
        }
        refresh();
    });
    connect(manager, &DiaryStyleManager::deleteRequested, this, [this, refresh](const QString& name) {
        if (const DiaryStyleDef* def = findStyle(m_styles, name); def != nullptr && def->builtIn) {
            showError(QStringLiteral("内置样式不可删除"));
            return;
        }
        removeStyle(name);
        refresh();
    });
    connect(dialog, &ElOverlay::closed, dialog, &QObject::deleteLater);
    dialog->open(this);
}

void DiaryWindow::showToolbarCustomizeDialog() {
    auto* dialog = new ElDialog(QStringLiteral("自定义工具栏"), this);
    dialog->setDialogWidth(480);
    auto* content = new DiaryToolbarCustomize();
    content->setCommands(m_toolbarCommands);
    dialog->setContentWidget(content);
    connect(content, &DiaryToolbarCustomize::applied, this, [this, dialog](const QStringList& commands) {
        setToolbarCommands(commands);
        dialog->closeOverlay();
    });
    connect(dialog, &ElOverlay::closed, dialog, &QObject::deleteLater);
    dialog->open(this);
}

void DiaryWindow::keyPressEvent(QKeyEvent* event) {
    const Qt::KeyboardModifiers mods = event->modifiers();
    if (event->key() == Qt::Key_Escape && m_painterActive) {
        cancelFormatPainter();
        event->accept();
        return;
    }
    if (event->key() == Qt::Key_F11) {
        toggleFullScreen();
        event->accept();
        return;
    }
    if (event->key() == Qt::Key_Escape && m_fullscreen) {
        toggleFullScreen();
        event->accept();
        return;
    }
    if (event->key() == Qt::Key_F3 && !(mods & (Qt::ControlModifier | Qt::AltModifier))) {
        if (m_lastFindText.isEmpty()) showFindDialog();
        else findNextInEditor(m_lastFindText, m_lastFindCase, mods & Qt::ShiftModifier);
        event->accept();
        return;
    }
    if (mods & Qt::ControlModifier) {
        if (event->key() == Qt::Key_S) {
            handleCommand(mods & Qt::ShiftModifier ? QStringLiteral("file.saveAs") : QStringLiteral("file.save"));
            event->accept();
            return;
        }
        if (event->key() == Qt::Key_N) { handleCommand(QStringLiteral("diary.new")); event->accept(); return; }
        if (event->key() == Qt::Key_O) { handleCommand(QStringLiteral("file.open")); event->accept(); return; }
        if (event->key() == Qt::Key_F) {
            if (mods & Qt::ShiftModifier) showSearchDialog();
            else showFindDialog();
            event->accept();
            return;
        }
        if (event->key() == Qt::Key_H) { showFindDialog(); event->accept(); return; }
        if (event->key() == Qt::Key_Equal || event->key() == Qt::Key_Plus) {
            setEditorZoom(m_zoom + 10);
            event->accept();
            return;
        }
        if (event->key() == Qt::Key_Minus) { setEditorZoom(m_zoom - 10); event->accept(); return; }
        if (event->key() == Qt::Key_0) { setEditorZoom(100); event->accept(); return; }
        if (event->key() == Qt::Key_P && (mods & Qt::ShiftModifier)) {
            setPageViewEnabled(!pageViewEnabled());
            event->accept();
            return;
        }
    }
    QWidget::keyPressEvent(event);
}

bool DiaryWindow::eventFilter(QObject* watched, QEvent* event) {
    DiaryRichText* rich = m_editorPane->richText();
    QTextEdit* richEditor = rich != nullptr ? rich->editor() : nullptr;
    QPlainTextEdit* markdownSource = m_editorPane->markdownEditor()->source();
    const bool richTarget = richEditor != nullptr && (watched == richEditor || watched == richEditor->viewport());
    const bool markdownTarget = markdownSource != nullptr
        && (watched == markdownSource || watched == markdownSource->viewport());
    const bool editorTarget = richTarget || markdownTarget;

    if (event->type() == QEvent::ContextMenu && richTarget && watched == richEditor->viewport()) {
        auto* context = static_cast<QContextMenuEvent*>(event);
        m_contextImagePath.clear();
        m_contextLinkUrl.clear();
        m_contextImagePosition = -1;
        QTextCursor cursor = richEditor->cursorForPosition(context->pos());
        QTextCharFormat format = cursor.charFormat();
        if (!format.isImageFormat() && cursor.position() > 0) {
            QTextCursor probe(richEditor->document());
            probe.setPosition(cursor.position() - 1);
            if (probe.charFormat().isImageFormat()) format = probe.charFormat();
        }
        if (format.isImageFormat()) {
            m_contextImagePosition = cursor.position();
            const QString name = format.toImageFormat().name();
            const QUrl url(name);
            if (url.isLocalFile()) m_contextImagePath = url.toLocalFile();
            else if (QDir::isAbsolutePath(name)) m_contextImagePath = name;
            else m_contextImagePath = QDir(rich->baseDirectory()).filePath(name);
        } else if (format.isAnchor()) {
            m_contextLinkUrl = format.anchorHref();
        }
        showEditorContextMenu(context->globalPos());
        return true;
    }
    if (event->type() == QEvent::ContextMenu && markdownTarget) {
        auto* context = static_cast<QContextMenuEvent*>(event);
        m_contextImagePath.clear();
        m_contextLinkUrl.clear();
        m_contextImagePosition = -1;
        showEditorContextMenu(context->globalPos());
        return true;
    }
    if (event->type() == QEvent::MouseButtonDblClick && richTarget && watched == richEditor->viewport()) {
        auto* mouse = static_cast<QMouseEvent*>(event);
        if (mouse->button() == Qt::LeftButton) {
            QTextCursor cursor = richEditor->cursorForPosition(mouse->position().toPoint());
            QTextCharFormat format = cursor.charFormat();
            if (!format.isImageFormat() && cursor.position() > 0) {
                QTextCursor probe(richEditor->document());
                probe.setPosition(cursor.position() - 1);
                if (probe.charFormat().isImageFormat()) format = probe.charFormat();
            }
            if (format.isImageFormat()) {
                m_contextImagePosition = cursor.position();
                const QString name = format.toImageFormat().name();
                const QUrl url(name);
                if (url.isLocalFile()) m_contextImagePath = url.toLocalFile();
                else if (QDir::isAbsolutePath(name)) m_contextImagePath = name;
                else m_contextImagePath = QDir(rich->baseDirectory()).filePath(name);
                showImageEditor(m_contextImagePath);
                return true;
            }
            const QString anchor = richEditor->anchorAt(mouse->position().toPoint());
            if (!anchor.isEmpty()) {
                QDesktopServices::openUrl(QUrl(anchor));
                return true;
            }
        }
    }
    if (event->type() == QEvent::MouseButtonRelease && richTarget && watched == richEditor->viewport()) {
        auto* mouse = static_cast<QMouseEvent*>(event);
        if (mouse->button() == Qt::LeftButton && m_painterActive) {
            applyFormatPainterToSelection();
            return true;
        }
        if (mouse->button() == Qt::LeftButton && (mouse->modifiers() & Qt::ControlModifier)) {
            const QString anchor = richEditor->anchorAt(mouse->position().toPoint());
            if (!anchor.isEmpty()) {
                QDesktopServices::openUrl(QUrl(anchor));
                return true;
            }
        }
    }
    if (event->type() == QEvent::DragEnter && editorTarget) {
        auto* drag = static_cast<QDragEnterEvent*>(event);
        if (drag->mimeData() != nullptr && drag->mimeData()->hasUrls()) {
            for (const QUrl& url : drag->mimeData()->urls()) {
                if (url.isLocalFile() && QFileInfo(url.toLocalFile()).exists()) {
                    drag->acceptProposedAction();
                    return true;
                }
            }
        }
    }
    if (event->type() == QEvent::Drop && editorTarget) {
        auto* drop = static_cast<QDropEvent*>(event);
        if (drop->mimeData() != nullptr && drop->mimeData()->hasUrls()) {
            bool handled = false;
            for (const QUrl& url : drop->mimeData()->urls()) {
                if (!url.isLocalFile()) continue;
                const QString path = url.toLocalFile();
                if (!QFileInfo(path).exists()) continue;
                if (isImagePath(path)) {
                    handled = insertImageFile(path) || handled;
                } else {
                    const QString relative = attachFileToEntry(path);
                    if (!relative.isEmpty()) {
                        const QFileInfo info(path);
                        if (m_editorPane->markdownMode()) {
                            insertPlainTextAtCursor(QStringLiteral("[附件：%1](%2)").arg(info.fileName(), relative));
                        } else {
                            const QString abs = QDir(QFileInfo(m_dataPath).absolutePath()).filePath(relative);
                            insertHtmlAtCursor(QStringLiteral("<a href=\"%1\">附件：%2</a>")
                                                   .arg(escapeHtml(QUrl::fromLocalFile(abs).toString()),
                                                        escapeHtml(info.fileName())));
                        }
                        handled = true;
                    }
                }
            }
            if (handled) {
                drop->acceptProposedAction();
                return true;
            }
        }
    }
    if (event->type() == QEvent::KeyPress) {
        auto* key = static_cast<QKeyEvent*>(event);
        if (key->key() == Qt::Key_Escape && m_painterActive) {
            cancelFormatPainter();
            return true;
        }
        if (markdownTarget && watched == markdownSource
            && !(key->modifiers() & (Qt::ControlModifier | Qt::AltModifier))) {
            if (key->key() == Qt::Key_Return || key->key() == Qt::Key_Enter) {
                if (handleMarkdownReturn()) return true;
            } else if (key->key() == Qt::Key_Tab) {
                indentMarkdown(false);
                return true;
            } else if (key->key() == Qt::Key_Backtab) {
                indentMarkdown(true);
                return true;
            }
        }
        if (richTarget && watched == richEditor && !(key->modifiers() & (Qt::ControlModifier | Qt::AltModifier))) {
            if (key->key() == Qt::Key_Tab || key->key() == Qt::Key_Backtab) {
                QTextTable* table = richEditor->textCursor().currentTable();
                if (table != nullptr) {
                    const bool backwards = key->key() == Qt::Key_Backtab
                        || (key->modifiers() & Qt::ShiftModifier);
                    QTextCursor cursor = richEditor->textCursor();
                    if (backwards) {
                        cursor.movePosition(QTextCursor::PreviousCell);
                    } else if (!cursor.movePosition(QTextCursor::NextCell)) {
                        table->insertRows(table->rows(), 1);
                        const QTextTableCell newCell = table->cellAt(table->rows() - 1, 0);
                        if (newCell.isValid()) cursor = newCell.firstCursorPosition();
                    }
                    richEditor->setTextCursor(cursor);
                    return true;
                }
            }
        }
        if (key->key() == Qt::Key_F3 && !(key->modifiers() & (Qt::ControlModifier | Qt::AltModifier))) {
            if (m_lastFindText.isEmpty()) showFindDialog();
            else findNextInEditor(m_lastFindText, m_lastFindCase, key->modifiers() & Qt::ShiftModifier);
            return true;
        }
        if (key->modifiers() & Qt::ControlModifier) {
            if (key->key() == Qt::Key_S) {
                handleCommand(key->modifiers() & Qt::ShiftModifier ? QStringLiteral("file.saveAs")
                                                                   : QStringLiteral("file.save"));
                return true;
            }
            if (key->key() == Qt::Key_N) { handleCommand(QStringLiteral("diary.new")); return true; }
            if (key->key() == Qt::Key_O) { handleCommand(QStringLiteral("file.open")); return true; }
            if (key->key() == Qt::Key_F) {
                if (key->modifiers() & Qt::ShiftModifier) showSearchDialog();
                else showFindDialog();
                return true;
            }
            if (key->key() == Qt::Key_H) { showFindDialog(); return true; }
            if (key->key() == Qt::Key_Equal || key->key() == Qt::Key_Plus) {
                setEditorZoom(m_zoom + 10);
                return true;
            }
            if (key->key() == Qt::Key_Minus) { setEditorZoom(m_zoom - 10); return true; }
            if (key->key() == Qt::Key_0) { setEditorZoom(100); return true; }
            if (key->key() == Qt::Key_P && (key->modifiers() & Qt::ShiftModifier)) {
                setPageViewEnabled(!pageViewEnabled());
                return true;
            }
            if (key->key() == Qt::Key_V && (key->modifiers() & Qt::ShiftModifier)) {
                handleCommand(QStringLiteral("edit.pastePlain"));
                return true;
            }
            if (editorTarget) {
                if (key->key() == Qt::Key_B) { applyFormat(QStringLiteral("format.bold")); return true; }
                if (key->key() == Qt::Key_I) { applyFormat(QStringLiteral("format.italic")); return true; }
                if (key->key() == Qt::Key_U) { applyFormat(QStringLiteral("format.underline")); return true; }
                if (key->key() == Qt::Key_K) { insertLinkDialog(); return true; }
                if (!markdownTarget) {
                    if (key->key() == Qt::Key_E) { applyFormat(QStringLiteral("format.alignCenter")); return true; }
                    if (key->key() == Qt::Key_L) { applyFormat(QStringLiteral("format.alignLeft")); return true; }
                    if (key->key() == Qt::Key_R) { applyFormat(QStringLiteral("format.alignRight")); return true; }
                }
                if (key->key() == Qt::Key_V) {
                    const QClipboard* clipboard = QApplication::clipboard();
                    if (clipboard != nullptr && clipboard->mimeData() != nullptr
                        && clipboard->mimeData()->hasImage() && !clipboard->mimeData()->hasText()) {
                        insertImageFromClipboard();
                        return true;
                    }
                }
            }
        }
        if (editorTarget && key->modifiers() == Qt::AltModifier) {
            if (key->key() >= Qt::Key_1 && key->key() <= Qt::Key_4) {
                const int level = key->key() - Qt::Key_0;
                applyFormat(QStringLiteral("format.h%1").arg(level));
                return true;
            }
        }
        if (key->key() == Qt::Key_F11) { toggleFullScreen(); return true; }
        if (key->key() == Qt::Key_Escape && m_fullscreen) { toggleFullScreen(); return true; }
    }
    return QWidget::eventFilter(watched, event);
}

} // namespace DiaryUi
