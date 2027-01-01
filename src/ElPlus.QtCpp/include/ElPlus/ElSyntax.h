#pragma once

#include <QList>
#include <QString>
#include <QStringList>

namespace ElPlus {

/** @brief 代码语法高亮 Token 种类。 */
enum class ElSyntaxKind {
    Keyword,       ///< 关键字（if / return / def 等）
    Type,          ///< 内置类型（int / QString / str 等）
    String,        ///< 字符串 / 字符字面量
    Comment,       ///< 单行或块注释
    Number,        ///< 数字字面量
    Preprocessor,  ///< 预处理指令（#include / #define 等）
};

/** @brief 代码语法高亮 Token：单行文本内的字符区间。 */
struct ElSyntaxToken {
    int start = 0;                                          ///< 起始字符下标（从 0 开始）
    int length = 0;                                         ///< 字符长度（> 0）
    ElSyntaxKind kind = ElSyntaxKind::Keyword;              ///< Token 种类
};

/** @brief 逐行 Token 化时跨行维护的状态（块注释、多行字符串）。 */
struct ElSyntaxState {
    QString blockCommentEnd;        ///< 当前块注释结束标记；空表示不在块注释中
    QString blockStringDelimiter;   ///< 当前跨行字符串定界符；空表示不在跨行字符串中
};

/** @brief 语法高亮输出配色（空字符串表示该种类不着色）。 */
struct ElSyntaxColors {
    QString keyword;        ///< 关键字颜色（CSS 颜色字符串）
    QString type;           ///< 类型颜色
    QString string;         ///< 字符串颜色
    QString comment;        ///< 注释颜色（会额外使用斜体）
    QString number;         ///< 数字颜色
    QString preprocessor;   ///< 预处理指令颜色
};

/**
 * @brief 规范化代码语言标识。
 *
 * 例如 `c++` / `hpp` / `cc` 归一为 `cpp`，`py` 归一为 `python`，`ts` 归一为 `typescript`；
 * 空字符串或未知语言返回空字符串（调用方按 `generic` 处理）。
 */
QString elSyntaxNormalizeLanguage(const QString& language);

/** @brief 返回支持语法高亮的规范化语言列表（首项固定为 `generic`）。 */
QStringList elSyntaxLanguages();

/**
 * @brief 根据代码内容自动探测语言。
 *
 * 识别常见语言（cpp / csharp / java / javascript / typescript / python / rust / go / sql /
 * bash / html / css / json）；无法判断时返回空字符串。
 */
QString elSyntaxDetectLanguage(const QString& code);

/**
 * @brief 对单行代码做轻量级 Token 化。
 *
 * @param line     要分析的代码行（不含换行符）。
 * @param language 语言标识；为空或未知时按 `generic` 处理。
 * @param state    跨行状态；传入上一行调用后的状态，返回本行处理后的状态；可为 nullptr。
 * @return 按起始位置升序排列且互不重叠的 Token 列表。
 */
QList<ElSyntaxToken> elSyntaxTokenizeLine(const QString& line, const QString& language,
                                          ElSyntaxState* state = nullptr);

/**
 * @brief 把整段代码转换为带内联样式的 HTML 片段（用于 ElMarkdown 预览 / 导出）。
 *
 * 文本会做 HTML 转义；空白与换行保持原样，适合放入 `<pre><code>` 中。
 * 语言为空或未知时会先尝试自动探测。
 */
QString elSyntaxToHtml(const QString& code, const QString& language, const ElSyntaxColors& colors);

} // namespace ElPlus
