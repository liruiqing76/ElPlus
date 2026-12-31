#include <ElPlus/ElColor.h>
#include <ElPlus/ElConfig.h>
#include <ElPlus/ElIcons.h>
#include <ElPlus/ElLocale.h>
#include <ElPlus/ElOverlay.h>
#include <ElPlus/ElPainting.h>
#include <ElPlus/ElTheme.h>
#include <ElPlus/ElTokens.h>

#include <QJsonObject>
#include <QtTest>

using namespace ElPlus;

class TestCore : public QObject {
    Q_OBJECT
private slots:
    void colorParsingAndMix();
    void tokenDatabaseLoaded();
    void paletteMatchesElementPlusDerivation();
    void builtInThemesAndAliases();
    void themeSwitchEmitsAndFailsAtomically();
    void localeResolution();
    void iconsResolveAndRender();
    void overlayPositionCompute();
};

void TestCore::colorParsingAndMix() {
    const ElColor color = ElColor::fromHex(QStringLiteral("#409EFF"));
    QCOMPARE(color.a, 255);
    QCOMPARE(color.r, 0x40);
    QCOMPARE(color.g, 0x9E);
    QCOMPARE(color.b, 0xFF);
    QCOMPARE(color.toHex(), QStringLiteral("#409EFF"));
    QCOMPARE(color.toHex(true), QStringLiteral("#FF409EFF"));
    QVERIFY(!ElColor::tryFromHex(QStringLiteral("nope"), nullptr));
    QVERIFY(!ElColor::tryFromHex(QStringLiteral("#12"), nullptr));

    const ElColor mixed = ElColor::mix(ElColor(255, 255, 255, 255),
                                       ElColor(255, 0, 0, 0), 0.5);
    QCOMPARE(mixed.r, 128);
    QCOMPARE(mixed.g, 128);
    QCOMPARE(mixed.b, 128);
    QCOMPARE(mixed.toQColor().alpha(), 255);
}

void TestCore::tokenDatabaseLoaded() {
    const auto& tokens = ElTokens::instance();
    QVERIFY(!tokens.generatedBy().isEmpty());
    QVERIFY(tokens.defaults().size() > 800);
    QVERIFY(tokens.kinds().size() > 1300);
    QVERIFY(tokens.kinds().contains(QStringLiteral("ElButtonHeightDefault")));
    QCOMPARE(tokens.kinds().value(QStringLiteral("ElButtonHeightDefault")), ElTokenKind::Number);
    QCOMPARE(tokens.kinds().value(QStringLiteral("ElButtonPaddingDefault")), ElTokenKind::Thickness);
    QCOMPARE(tokens.kinds().value(QStringLiteral("ElButtonShadow")), ElTokenKind::Shadow);
    QCOMPARE(tokens.tokenKeys().value(QStringLiteral("CornerRadiusBase")),
             QStringLiteral("ElCornerRadiusBase"));
    QVERIFY_THROWS_EXCEPTION(ElTokenError, tokens.normalizeValue(QStringLiteral("NoSuchToken"), 1));
}

void TestCore::paletteMatchesElementPlusDerivation() {
    const ElPalette light = ElPalette::create(QStringLiteral("Light"));
    QCOMPARE(light.mode(), QStringLiteral("Light"));
    QCOMPARE(light.color(QStringLiteral("Primary")), ElColor::fromHex(QStringLiteral("#409EFF")));
    QCOMPARE(light.color(QStringLiteral("PrimaryLight3")), ElColor::fromHex(QStringLiteral("#79BBFF")));
    QCOMPARE(light.color(QStringLiteral("PrimaryDark2")),
             ElColor::fromHex(QStringLiteral("#337ECC")));
    QCOMPARE(light.color(QStringLiteral("BgBase")), ElColor::fromHex(QStringLiteral("#FFFFFF")));
    QCOMPARE(light.color(QStringLiteral("TextPrimary")), ElColor::fromHex(QStringLiteral("#303133")));

    const ElPalette dark = ElPalette::create(QStringLiteral("Dark"));
    QCOMPARE(dark.color(QStringLiteral("BgBase")), ElColor::fromHex(QStringLiteral("#141414")));
    QCOMPARE(dark.color(QStringLiteral("TextPrimary")), ElColor::fromHex(QStringLiteral("#E5EAF3")));
    QVERIFY_THROWS_EXCEPTION(ElTokenError, light.color(QStringLiteral("NoSuchColor")));
    QVERIFY_THROWS_EXCEPTION(ElTokenError, ElPalette::create(QStringLiteral("Blue")));
}

void TestCore::builtInThemesAndAliases() {
    ElTheme::apply(QStringLiteral("Light"));
    QVERIFY(ElTheme::isApplied());
    QCOMPARE(ElBuiltInThemes::all().size(), 13);
    QCOMPARE(ElTheme::mode(), ElThemeMode::Light);
    QCOMPARE(ElTheme::number(QStringLiteral("ElButtonHeightDefault")), 32.0);
    QCOMPARE(ElTheme::number(QStringLiteral("ElButtonHeightSmall")), 24.0);
    QCOMPARE(ElTheme::number(QStringLiteral("ElButtonHeightLarge")), 40.0);
    QCOMPARE(ElTheme::thickness(QStringLiteral("ElButtonPaddingDefault")),
             ElThickness(15, 0, 15, 0));
    QCOMPARE(ElTheme::shadow(QStringLiteral("ElCardShadow")).blur, 24.0);
    QCOMPARE(ElTheme::shadow(QStringLiteral("ElDialogShadow")).blur, 40.0);
    QCOMPARE(ElTheme::number(QStringLiteral("ElHighlightOpacity")), 0.18);
    QVERIFY(ElTheme::font(QStringLiteral("ElFontFamily")).contains(QStringLiteral("Segoe UI")));

    // 主题序列化往返
    const QJsonObject json = ElTheme::serialize(ElTheme::currentTheme());
    const ElThemeSpec restored = ElTheme::deserialize(json);
    QCOMPARE(restored.name(), QStringLiteral("Light"));

    // 派生主题：主色覆盖与 ColorOverrides
    ElThemeSpec custom = ElThemeSpec::create(QStringLiteral("Custom"), QStringLiteral("Light"))
        .withPrimary(ElColor::fromHex(QStringLiteral("#722ED1")))
        .withColor(QStringLiteral("BgBase"), ElColor::fromHex(QStringLiteral("#FAFAFA")));
    ElTheme::apply(custom);
    ElTheme::apply(QStringLiteral("Midnight"));
    QCOMPARE(ElTheme::mode(), ElThemeMode::Dark);
    QCOMPARE(ElTheme::color(QStringLiteral("Primary")), QColor(0x6C, 0x8C, 0xFF));
    QCOMPARE(ElTheme::color(QStringLiteral("BgPage")), QColor(0x0A, 0x0F, 0x1F));
    QCOMPARE(ElTheme::number(QStringLiteral("ElControlHeightDefault")), 34.0);

    ElTheme::apply(QStringLiteral("Material"));
    QCOMPARE(ElTheme::mode(), ElThemeMode::Light);
    QCOMPARE(ElTheme::color(QStringLiteral("Primary")), QColor(0x67, 0x50, 0xA4));
    QCOMPARE(ElTheme::color(QStringLiteral("Success")), QColor(0x14, 0x6C, 0x2E));
    QCOMPARE(ElTheme::color(QStringLiteral("BgPage")), QColor(0xF3, 0xED, 0xF7));
    QCOMPARE(ElTheme::number(QStringLiteral("ElControlHeightDefault")), 40.0);
    QVERIFY(ElTheme::font(QStringLiteral("ElFontFamily")).contains(QStringLiteral("Roboto")));

    ElTheme::apply(QStringLiteral("Carbon"));
    QCOMPARE(ElTheme::mode(), ElThemeMode::Light);
    QCOMPARE(ElTheme::color(QStringLiteral("Primary")), QColor(0x0F, 0x62, 0xFE));
    QCOMPARE(ElTheme::color(QStringLiteral("BgPage")), QColor(0xF4, 0xF4, 0xF4));
    QCOMPARE(ElTheme::number(QStringLiteral("ElCornerRadiusBase")), 2.0);
    QVERIFY(ElTheme::font(QStringLiteral("ElFontFamily")).contains(QStringLiteral("IBM Plex Sans")));

    ElTheme::apply(QStringLiteral("Nord"));
    QCOMPARE(ElTheme::mode(), ElThemeMode::Dark);
    QCOMPARE(ElTheme::color(QStringLiteral("Primary")), QColor(0x5E, 0x81, 0xAC));
    QCOMPARE(ElTheme::color(QStringLiteral("BgBase")), QColor(0x3B, 0x42, 0x52));
    QCOMPARE(ElTheme::number(QStringLiteral("ElControlHeightDefault")), 34.0);

    ElTheme::apply(QStringLiteral("Catppuccin"));
    QCOMPARE(ElTheme::mode(), ElThemeMode::Dark);
    QCOMPARE(ElTheme::color(QStringLiteral("Primary")), QColor(0x72, 0x87, 0xFD));
    QCOMPARE(ElTheme::color(QStringLiteral("Success")), QColor(0x40, 0xA0, 0x2B));
    QCOMPARE(ElTheme::color(QStringLiteral("BgPage")), QColor(0x18, 0x18, 0x25));
    QCOMPARE(ElTheme::number(QStringLiteral("ElControlHeightDefault")), 36.0);
    QCOMPARE(ElTheme::number(QStringLiteral("ElCornerRadiusLarge")), 14.0);
    ElTheme::apply(custom);
    QCOMPARE(ElTheme::color(QStringLiteral("Primary")), QColor(0x72, 0x2E, 0xD1));
    QCOMPARE(ElTheme::color(QStringLiteral("BgBase")), QColor(0xFA, 0xFA, 0xFA));
    ElTheme::apply(QStringLiteral("Light"));
}

void TestCore::themeSwitchEmitsAndFailsAtomically() {
    ElTheme::apply(QStringLiteral("Light"));
    QSignalSpy spy(ElTheme::notifier(), &ElThemeNotifier::changed);
    ElTheme::setMode(ElThemeMode::Dark);
    QCOMPARE(spy.count(), 1);
    QCOMPARE(ElTheme::mode(), ElThemeMode::Dark);
    QCOMPARE(ElTheme::color(QStringLiteral("BgBase")), QColor(0x14, 0x14, 0x14));

    const ElThemeSpec before = ElTheme::currentTheme();
    const QColor beforeBg = ElTheme::color(QStringLiteral("BgBase"));
    QVERIFY_THROWS_EXCEPTION(ElTokenError, ElTheme::setToken(QStringLiteral("UnknownToken"), 3.0));
    QVERIFY_THROWS_EXCEPTION(ElTokenError, ElTheme::setToken(QStringLiteral("ElButtonHeightDefault"),
                                                             ElTokenValue::fromFont(QStringLiteral("bad"))));
    QVERIFY_THROWS_EXCEPTION(ElTokenError, ElTheme::apply(before.withColor(QStringLiteral("NoColor"),
                                                                           ElColor(255, 0, 0, 0))));
    QCOMPARE(ElTheme::currentTheme().name(), before.name());
    QCOMPARE(ElTheme::currentTheme().mode(), before.mode());
    QCOMPARE(ElTheme::color(QStringLiteral("BgBase")), beforeBg);
    QCOMPARE(spy.count(), 1); // 失败不触发 changed

    // 别名环检测
    ElThemeSpec cyclic = before
        .withTokenRef(QStringLiteral("ElButtonHeightDefault"), QStringLiteral("ElButtonHeightSmall"))
        .withTokenRef(QStringLiteral("ElButtonHeightSmall"), QStringLiteral("ElButtonHeightDefault"));
    QVERIFY_THROWS_EXCEPTION(ElTokenError, ElTheme::apply(cyclic));

    // 切回浅色并清理自定义令牌
    ElTheme::apply(QStringLiteral("Light"));
    ElTheme::setToken(QStringLiteral("ElButtonHeightDefault"), 36.0);
    QCOMPARE(ElTheme::number(QStringLiteral("ElButtonHeightDefault")), 36.0);
    ElTheme::clearToken(QStringLiteral("ElButtonHeightDefault"));
    QCOMPARE(ElTheme::number(QStringLiteral("ElButtonHeightDefault")), 32.0);
}

void TestCore::localeResolution() {
    QCOMPARE(ElLocale::names().size(), 8);
    const ElLocale zh = ElLocale::fromName(QStringLiteral("zh-CN"));
    QCOMPARE(zh.text(QStringLiteral("el.common.confirm")), QStringLiteral("确定"));
    QCOMPARE(ElLocale::fromName(QStringLiteral("en-US")).text(QStringLiteral("el.common.confirm")),
             QStringLiteral("OK"));
    QCOMPARE(ElLocale::fromName(QStringLiteral("zh-Hant-HK")).name(), QStringLiteral("zh-TW"));
    QCOMPARE(ElLocale::fromName(QStringLiteral("en-GB")).name(), QStringLiteral("en-US"));
    QCOMPARE(ElLocale::fromName(QStringLiteral("xx-YY")).name(), QStringLiteral("zh-CN"));
    QCOMPARE(zh.text(QStringLiteral("missing.key"), QStringLiteral("fallback")),
             QStringLiteral("fallback"));
    QCOMPARE(zh.text(QStringLiteral("missing.key")), QStringLiteral("missing.key"));

    ElConfig::reset();
    ElConfig::setDefaultLocale(QStringLiteral("en-US"));
    QCOMPARE(ElLocale::current().name(), QStringLiteral("en-US"));
    ElConfig::reset();
}

void TestCore::iconsResolveAndRender() {
    QVERIFY(ElIcons::names().size() >= 290);
    QVERIFY(ElIcons::has(QStringLiteral("Search")));
    QCOMPARE(ElIcons::canonicalName(QStringLiteral("Search")), QStringLiteral("search"));
    QCOMPARE(ElIcons::canonicalName(QStringLiteral("arrow_down")), QStringLiteral("arrow-down"));
    QVERIFY(!ElIcons::has(QStringLiteral("no-such-icon")));
    QVERIFY_THROWS_EXCEPTION(ElTokenError, ElIcons::canonicalName(QStringLiteral("no-such-icon")));
    QVERIFY(!ElIcons::svgBytes(QStringLiteral("search")).isEmpty());
    const QPixmap pixmap = ElIcons::renderPixmap(QStringLiteral("search"),
                                                  ElColor::fromHex(QStringLiteral("#409EFF")), 16);
    QCOMPARE(pixmap.size(), QSize(16, 16));
    QVERIFY(!pixmap.isNull());
}

void TestCore::overlayPositionCompute() {
    const QRect anchor(400, 300, 100, 40);
    const QSize size(200, 100);
    const QRect viewport(0, 0, 1000, 800);

    QCOMPARE(parseOverlayPlacement(QStringLiteral("bottom-start")), ElOverlayPlacement::BottomStart);
    QCOMPARE(parseOverlayPlacement(QStringLiteral("ViewportBottomEdge")),
             ElOverlayPlacement::ViewportBottomEdge);
    QCOMPARE(overlayPlacementName(ElOverlayPlacement::TopEnd), QStringLiteral("TopEnd"));
    QVERIFY_THROWS_EXCEPTION(ElTokenError, parseOverlayPlacement(QStringLiteral("nope")));

    const ElOverlayPosition bottom = computeOverlayPosition(anchor, size, ElOverlayPlacement::Bottom, 0, viewport);
    QCOMPARE(bottom.x, 350);
    QCOMPARE(bottom.y, 340);
    QCOMPARE(bottom.width, 200);
    QCOMPARE(bottom.height, 100);
    QCOMPARE(bottom.resolvedPlacement, ElOverlayPlacement::Bottom);

    const ElOverlayPosition bottomStart = computeOverlayPosition(anchor, size, ElOverlayPlacement::BottomStart, 8, viewport);
    QCOMPARE(bottomStart.x, 400);
    QCOMPARE(bottomStart.y, 348);

    const ElOverlayPosition flippedTop = computeOverlayPosition(
        QRect(400, 760, 100, 40), size, ElOverlayPlacement::Bottom, 0, viewport);
    QCOMPARE(flippedTop.resolvedPlacement, ElOverlayPlacement::Top);
    QCOMPARE(flippedTop.y, 660);
    QCOMPARE(flippedTop.width, 200);
    QCOMPARE(flippedTop.height, 100);

    const ElOverlayPosition clamped = computeOverlayPosition(
        QRect(0, 0, 20, 20), QSize(400, 300), ElOverlayPlacement::BottomStart, 0, viewport);
    QCOMPARE(clamped.x, 8);
    QCOMPARE(clamped.y, 20);

    const ElOverlayPosition center = computeOverlayPosition(anchor, size, ElOverlayPlacement::ViewportCenter, 0, viewport);
    QCOMPARE(center.x, 400);
    QCOMPARE(center.y, 350);
    QCOMPARE(center.width, 200);
    QCOMPARE(center.height, 100);

    const ElOverlayPosition leftEdge = computeOverlayPosition(anchor, size, ElOverlayPlacement::ViewportLeftEdge, 0, viewport);
    QCOMPARE(leftEdge.x, 0);
    QCOMPARE(leftEdge.y, 0);
    QCOMPARE(leftEdge.width, 200);
    QCOMPARE(leftEdge.height, 800);
    const ElOverlayPosition rightEdge = computeOverlayPosition(anchor, size, ElOverlayPlacement::ViewportRightEdge, 0, viewport);
    QCOMPARE(rightEdge.x, 800);
    QCOMPARE(rightEdge.width, 200);
    QCOMPARE(rightEdge.height, 800);
    const ElOverlayPosition topEdge = computeOverlayPosition(anchor, size, ElOverlayPlacement::ViewportTopEdge, 0, viewport);
    QCOMPARE(topEdge.x, 0);
    QCOMPARE(topEdge.y, 0);
    QCOMPARE(topEdge.width, 1000);
    QCOMPARE(topEdge.height, 100);
    const ElOverlayPosition bottomEdge = computeOverlayPosition(anchor, size, ElOverlayPlacement::ViewportBottomEdge, 0, viewport);
    QCOMPARE(bottomEdge.x, 0);
    QCOMPARE(bottomEdge.y, 700);
    QCOMPARE(bottomEdge.width, 1000);
    QCOMPARE(bottomEdge.height, 100);
}

QTEST_MAIN(TestCore)
#include "test_core.moc"
