#include "ElPlus/ElColor.h"

#include <algorithm>
#include <cmath>
#include <stdexcept>

namespace ElPlus {

namespace {
int clampChannel(int value) { return std::max(0, std::min(255, value)); }
int clamp01(int value) { return std::max(0, std::min(255, value)); }
} // namespace

ElColor::ElColor(int alpha, int red, int green, int blue)
    : a(clampChannel(alpha)), r(clampChannel(red)), g(clampChannel(green)), b(clampChannel(blue)) {}

ElColor ElColor::fromHex(const QString& value) {
    ElColor result;
    if (!tryFromHex(value, &result)) {
        throw std::invalid_argument(QStringLiteral("无法解析颜色: %1").arg(value).toStdString());
    }
    return result;
}

bool ElColor::tryFromHex(const QString& value, ElColor* out) {
    QString raw = value.trimmed();
    if (raw.startsWith(QLatin1Char('#'))) {
        raw.remove(0, 1);
    }
    if (raw.size() == 6) {
        raw.prepend(QStringLiteral("FF"));
    }
    if (raw.size() != 8) {
        return false;
    }
    bool ok = false;
    const uint number = raw.toUInt(&ok, 16);
    if (!ok) {
        return false;
    }
    if (out != nullptr) {
        *out = ElColor(static_cast<int>((number >> 24) & 0xFF),
                       static_cast<int>((number >> 16) & 0xFF),
                       static_cast<int>((number >> 8) & 0xFF),
                       static_cast<int>(number & 0xFF));
    }
    return true;
}

QString ElColor::toHex(bool includeAlpha) const {
    if (includeAlpha) {
        return QStringLiteral("#%1%2%3%4")
            .arg(clamp01(a), 2, 16, QLatin1Char('0'))
            .arg(clamp01(r), 2, 16, QLatin1Char('0'))
            .arg(clamp01(g), 2, 16, QLatin1Char('0'))
            .arg(clamp01(b), 2, 16, QLatin1Char('0'))
            .toUpper();
    }
    return QStringLiteral("#%1%2%3")
        .arg(clamp01(r), 2, 16, QLatin1Char('0'))
        .arg(clamp01(g), 2, 16, QLatin1Char('0'))
        .arg(clamp01(b), 2, 16, QLatin1Char('0'))
        .toUpper();
}

QColor ElColor::toQColor() const {
    return QColor(clamp01(r), clamp01(g), clamp01(b), clamp01(a));
}

ElColor ElColor::withAlpha(int alpha) const {
    return ElColor(alpha, r, g, b);
}

ElColor ElColor::mix(const ElColor& first, const ElColor& second, double weightOfFirst) {
    const double weight = std::max(0.0, std::min(1.0, weightOfFirst));
    auto blend = [weight](int ca, int cb) {
        const double mixed = ca * weight + cb * (1.0 - weight);
        // 与 .NET Math.Round(..., MidpointRounding.AwayFromZero) 一致的四舍五入
        return static_cast<int>(std::floor(mixed + 0.5));
    };
    return ElColor(255, blend(first.r, second.r), blend(first.g, second.g), blend(first.b, second.b));
}

bool ElColor::operator==(const ElColor& other) const {
    return a == other.a && r == other.r && g == other.g && b == other.b;
}

} // namespace ElPlus
