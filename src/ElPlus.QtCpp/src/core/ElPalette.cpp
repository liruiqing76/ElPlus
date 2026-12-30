#include "ElPlus/ElPalette.h"

namespace ElPlus {

namespace {

const ElColor kWhite(255, 255, 255, 255);
const ElColor kBlack(255, 0, 0, 0);
const ElColor kDarkMixBase = ElColor::fromHex(QStringLiteral("#141414"));

ElColor parseColorOrThrow(const QString& text) {
    ElColor color;
    if (text.isEmpty() || !ElColor::tryFromHex(text, &color)) {
        throw ElTokenError(QStringLiteral("无法解析颜色: %1").arg(text));
    }
    return color;
}

void addType(QHash<QString, ElColor>& colors, const QString& name, const ElColor& base,
             const ElColor& lightMixBase, const ElColor& darkMixBase) {
    colors.insert(name, base);
    for (int step : {3, 5, 7, 8, 9}) {
        colors.insert(name + QStringLiteral("Light%1").arg(step),
                      ElColor::mix(lightMixBase, base, step / 10.0));
    }
    colors.insert(name + QStringLiteral("Dark2"), ElColor::mix(darkMixBase, base, 0.2));
}

} // namespace

QString ElPalette::normalizeMode(const QString& mode) {
    const QString text = mode.trimmed().toLower();
    if (text == QLatin1String("light")) return QStringLiteral("Light");
    if (text == QLatin1String("dark")) return QStringLiteral("Dark");
    throw ElTokenError(QStringLiteral("未知主题模式: %1").arg(mode));
}

ElPalette ElPalette::create(const QString& mode,
                            const ElColor& primary,
                            const ElColor& success,
                            const ElColor& warning,
                            const ElColor& danger,
                            const ElColor& info) {
    const QString normalized = normalizeMode(mode);
    const bool light = normalized == QLatin1String("Light");

    QHash<QString, QString> neutrals;
    if (light) {
        neutrals = {
            {QStringLiteral("TextPrimary"), QStringLiteral("#303133")},
            {QStringLiteral("TextRegular"), QStringLiteral("#606266")},
            {QStringLiteral("TextSecondary"), QStringLiteral("#909399")},
            {QStringLiteral("TextPlaceholder"), QStringLiteral("#A8ABB2")},
            {QStringLiteral("TextDisabled"), QStringLiteral("#C0C4CC")},
            {QStringLiteral("Border"), QStringLiteral("#DCDFE6")},
            {QStringLiteral("BorderLight"), QStringLiteral("#E4E7ED")},
            {QStringLiteral("BorderLighter"), QStringLiteral("#EBEEF5")},
            {QStringLiteral("BorderExtraLight"), QStringLiteral("#F2F6FC")},
            {QStringLiteral("Fill"), QStringLiteral("#F0F2F5")},
            {QStringLiteral("FillLight"), QStringLiteral("#F5F7FA")},
            {QStringLiteral("FillLighter"), QStringLiteral("#FAFAFA")},
            {QStringLiteral("FillExtraLight"), QStringLiteral("#FAFCFF")},
            {QStringLiteral("FillDark"), QStringLiteral("#EBEDF0")},
            {QStringLiteral("BgPage"), QStringLiteral("#F2F3F5")},
            {QStringLiteral("BgBase"), QStringLiteral("#FFFFFF")},
            {QStringLiteral("BgOverlay"), QStringLiteral("#FFFFFF")},
            {QStringLiteral("DisabledBg"), QStringLiteral("#F5F7FA")},
            {QStringLiteral("DisabledText"), QStringLiteral("#A8ABB2")},
            {QStringLiteral("DisabledBorder"), QStringLiteral("#E4E7ED")},
            {QStringLiteral("Mask"), QStringLiteral("#E6FFFFFF")},
            {QStringLiteral("Overlay"), QStringLiteral("#80000000")},
        };
    } else {
        neutrals = {
            {QStringLiteral("TextPrimary"), QStringLiteral("#E5EAF3")},
            {QStringLiteral("TextRegular"), QStringLiteral("#CFD3DC")},
            {QStringLiteral("TextSecondary"), QStringLiteral("#A3A6AD")},
            {QStringLiteral("TextPlaceholder"), QStringLiteral("#8D9095")},
            {QStringLiteral("TextDisabled"), QStringLiteral("#6C6E72")},
            {QStringLiteral("Border"), QStringLiteral("#4C4D4F")},
            {QStringLiteral("BorderLight"), QStringLiteral("#414243")},
            {QStringLiteral("BorderLighter"), QStringLiteral("#363637")},
            {QStringLiteral("BorderExtraLight"), QStringLiteral("#2B2B2C")},
            {QStringLiteral("Fill"), QStringLiteral("#303030")},
            {QStringLiteral("FillLight"), QStringLiteral("#262727")},
            {QStringLiteral("FillLighter"), QStringLiteral("#1D1D1D")},
            {QStringLiteral("FillExtraLight"), QStringLiteral("#191919")},
            {QStringLiteral("FillDark"), QStringLiteral("#424243")},
            {QStringLiteral("BgPage"), QStringLiteral("#0A0A0A")},
            {QStringLiteral("BgBase"), QStringLiteral("#141414")},
            {QStringLiteral("BgOverlay"), QStringLiteral("#1D1E1F")},
            {QStringLiteral("DisabledBg"), QStringLiteral("#262727")},
            {QStringLiteral("DisabledText"), QStringLiteral("#6C6E72")},
            {QStringLiteral("DisabledBorder"), QStringLiteral("#414243")},
            {QStringLiteral("Mask"), QStringLiteral("#CC000000")},
            {QStringLiteral("Overlay"), QStringLiteral("#80000000")},
        };
    }

    QHash<QString, ElColor> colors;
    colors.insert(QStringLiteral("White"), kWhite);
    colors.insert(QStringLiteral("Black"), kBlack);
    for (auto it = neutrals.begin(); it != neutrals.end(); ++it) {
        colors.insert(it.key(), ElColor::fromHex(it.value()));
    }

    const ElColor lightMixBase = light ? kWhite : kDarkMixBase;
    const ElColor darkMixBase = light ? kBlack : kWhite;
    addType(colors, QStringLiteral("Primary"), primary, lightMixBase, darkMixBase);
    addType(colors, QStringLiteral("Success"), success, lightMixBase, darkMixBase);
    addType(colors, QStringLiteral("Warning"), warning, lightMixBase, darkMixBase);
    addType(colors, QStringLiteral("Danger"), danger, lightMixBase, darkMixBase);
    addType(colors, QStringLiteral("Info"), info, lightMixBase, darkMixBase);

    ElPalette palette;
    palette.m_mode = normalized;
    palette.m_primary = primary;
    palette.m_success = success;
    palette.m_warning = warning;
    palette.m_danger = danger;
    palette.m_info = info;
    palette.m_colors = colors;
    return palette;
}

ElPalette ElPalette::createFromStrings(const QString& mode,
                                       const QString& primary,
                                       const QString& success,
                                       const QString& warning,
                                       const QString& danger,
                                       const QString& info) {
    return create(mode,
                  parseColorOrThrow(primary),
                  parseColorOrThrow(success),
                  parseColorOrThrow(warning),
                  parseColorOrThrow(danger),
                  parseColorOrThrow(info));
}

ElColor ElPalette::color(const QString& token) const {
    const auto it = m_colors.constFind(token);
    if (it == m_colors.constEnd()) {
        throw ElTokenError(QStringLiteral("未知的颜色令牌: %1").arg(token));
    }
    return it.value();
}

void ElPalette::setColor(const QString& token, const ElColor& value) {
    if (!m_colors.contains(token)) {
        throw ElTokenError(QStringLiteral("未知的颜色令牌: %1").arg(token));
    }
    m_colors.insert(token, value);
}

} // namespace ElPlus
