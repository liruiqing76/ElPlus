#include <ElPlus/ElPlus.h>

#include <QApplication>
#include <QClipboard>
#include <QDir>
#include <QDropEvent>
#include <QFontMetricsF>
#include <QImage>
#include <QLabel>
#include <QLineEdit>
#include <QMimeData>
#include <QPalette>
#include <QSignalSpy>
#include <QTemporaryDir>
#include <QTextBlock>
#include <QTextCharFormat>
#include <QTextCursor>
#include <QTextDocument>
#include <QTextEdit>
#include <QTextLayout>
#include <QUrl>
#include <QWheelEvent>
#include <QtTest>

using namespace ElPlus;

class TestBehavior : public QObject {
    Q_OBJECT
private slots:
    void initTestCase();
    void overlayPlacementAndFlip();
    void overlayManagerLifecycle();
    void themeSpecRoundTripAndAtomicFailure();
    void configLocaleIcons();
    void selectionSignals();
    void formValidation();
    void basicWidgets();
    void newBasicWidgets();
    void layoutWidgets();
    void tabsStepsAndBreadcrumb();
    void menuCollapsePagination();
    void inputBehaviours();
    void selectAndPickerBehaviours();
    void dateTimeBehaviours();
    void tableAndTreeInteractions();
    void listAndCarouselInteractions();
    void feedbackDialogAndMessageBox();
    void feedbackMessageNotificationLoading();
    void chartsBehaviours();
    void markdownAndRichText();
    void richTextCodeHighlightAndImages();
    void imageCropperTerminalAndWatermark();
    void tourWizardAndCommandPalette();
    void aiChatAndComposer();
    void aiCardsAndAgent();
    void aiDiffAndArtifacts();
};

void TestBehavior::initTestCase() {
    ElTheme::apply(QStringLiteral("light"));
}

void TestBehavior::overlayPlacementAndFlip() {
    QCOMPARE(parseOverlayPlacement(QStringLiteral("bottom-start")), ElOverlayPlacement::BottomStart);
    QCOMPARE(parseOverlayPlacement(QStringLiteral("TopEnd")), ElOverlayPlacement::TopEnd);
    QCOMPARE(parseOverlayPlacement(QStringLiteral("viewport_center")), ElOverlayPlacement::ViewportCenter);
    QCOMPARE(overlayPlacementName(ElOverlayPlacement::LeftEnd), QStringLiteral("LeftEnd"));
    bool threw = false;
    try {
        parseOverlayPlacement(QStringLiteral("not-a-placement"));
    } catch (const ElTokenError&) {
        threw = true;
    }
    QVERIFY(threw);

    const QRect anchor(400, 300, 100, 40);
    const QSize size(200, 100);
    const QRect viewport(0, 0, 1000, 800);
    auto bottom = computeOverlayPosition(anchor, size, ElOverlayPlacement::Bottom, 0, viewport);
    QCOMPARE(bottom.x, 350);
    QCOMPARE(bottom.y, 340);
    QCOMPARE(bottom.resolvedPlacement, ElOverlayPlacement::Bottom);
    auto bottomStart = computeOverlayPosition(anchor, size, ElOverlayPlacement::BottomStart, 8, viewport);
    QCOMPARE(bottomStart.x, 400);
    QCOMPARE(bottomStart.y, 348);
    auto bottomEnd = computeOverlayPosition(anchor, size, ElOverlayPlacement::BottomEnd, 0, viewport);
    QCOMPARE(bottomEnd.x, 300);
    auto top = computeOverlayPosition(anchor, size, ElOverlayPlacement::Top, 0, viewport);
    QCOMPARE(top.y, 200);
    auto rightStart = computeOverlayPosition(anchor, size, ElOverlayPlacement::RightStart, 0, viewport);
    QCOMPARE(rightStart.x, 500);
    QCOMPARE(rightStart.y, 300);
    auto leftEnd = computeOverlayPosition(anchor, size, ElOverlayPlacement::LeftEnd, 0, viewport);
    QCOMPARE(leftEnd.x, 200);
    QCOMPARE(leftEnd.y, 240);

    // 自动翻转：底部溢出翻到顶部，顶部溢出翻到底部，右侧溢出翻到左侧
    auto flippedTop = computeOverlayPosition(QRect(400, 760, 100, 40), size,
                                             ElOverlayPlacement::Bottom, 0, viewport);
    QCOMPARE(flippedTop.resolvedPlacement, ElOverlayPlacement::Top);
    QCOMPARE(flippedTop.y, 660);
    auto flippedBottom = computeOverlayPosition(QRect(400, 10, 100, 40), size,
                                                ElOverlayPlacement::Top, 0, viewport);
    QCOMPARE(flippedBottom.resolvedPlacement, ElOverlayPlacement::Bottom);
    QCOMPARE(flippedBottom.y, 50);
    auto flippedLeft = computeOverlayPosition(QRect(900, 300, 100, 40), size,
                                              ElOverlayPlacement::RightStart, 0, viewport);
    QCOMPARE(flippedLeft.resolvedPlacement, ElOverlayPlacement::LeftStart);
    QCOMPARE(flippedLeft.x, 700);

    // 视口收敛：靠边时保留 8px 边距
    auto clamped = computeOverlayPosition(QRect(0, 0, 20, 20), QSize(400, 300),
                                          ElOverlayPlacement::BottomStart, 0, viewport);
    QCOMPARE(clamped.x, 8);
    QCOMPARE(clamped.y, 20);

    // 视口定位
    auto center = computeOverlayPosition(anchor, size, ElOverlayPlacement::ViewportCenter, 0, viewport);
    QCOMPARE(center.x, 400);
    QCOMPARE(center.y, 350);
    auto bottomEndVp = computeOverlayPosition(anchor, size, ElOverlayPlacement::ViewportBottomEnd, 16, viewport);
    QCOMPARE(bottomEndVp.x, 784);
    QCOMPARE(bottomEndVp.y, 684);

    // 视口边缘定位：宽度 / 高度必须随边缘拉伸生效
    auto leftEdge = computeOverlayPosition(anchor, size, ElOverlayPlacement::ViewportLeftEdge, 0, viewport);
    QCOMPARE(leftEdge.x, 0);
    QCOMPARE(leftEdge.y, 0);
    QCOMPARE(leftEdge.width, 200);
    QCOMPARE(leftEdge.height, 800);
    auto rightEdge = computeOverlayPosition(anchor, size, ElOverlayPlacement::ViewportRightEdge, 0, viewport);
    QCOMPARE(rightEdge.x, 800);
    QCOMPARE(rightEdge.width, 200);
    QCOMPARE(rightEdge.height, 800);
    auto topEdge = computeOverlayPosition(anchor, size, ElOverlayPlacement::ViewportTopEdge, 0, viewport);
    QCOMPARE(topEdge.x, 0);
    QCOMPARE(topEdge.y, 0);
    QCOMPARE(topEdge.width, 1000);
    QCOMPARE(topEdge.height, 100);
    auto bottomEdge = computeOverlayPosition(anchor, size, ElOverlayPlacement::ViewportBottomEdge, 0, viewport);
    QCOMPARE(bottomEdge.x, 0);
    QCOMPARE(bottomEdge.y, 700);
    QCOMPARE(bottomEdge.width, 1000);
    QCOMPARE(bottomEdge.height, 100);

    ElDropdown dropdown({QStringLiteral("编辑"), QStringLiteral("-"), QStringLiteral("删除")});
    QCOMPARE(dropdown.items().size(), 3);
    QVERIFY(dropdown.items().at(1).divided);
    QSignalSpy commandSpy(&dropdown, &ElDropdown::command);
    dropdown.showAt(QRect(200, 200, 80, 30));
    QCoreApplication::processEvents();
    QVERIFY(dropdown.isOpen());
    const ElThickness dropPad = dropdown.tokenThickness(QStringLiteral("ElDropdownMenuPadding"));
    const double dropRowH = dropdown.tokenNumber(QStringLiteral("ElDropdownItemHeight"));
    QTest::mouseClick(&dropdown, Qt::LeftButton, {},
                      QPoint(qRound(dropPad.left + 10), qRound(dropPad.top + dropRowH / 2.0)));
    QCOMPARE(commandSpy.count(), 1);
    QCOMPARE(commandSpy.at(0).at(0).toString(), QStringLiteral("编辑"));
    QVERIFY(!dropdown.isOpen());

    ElPopover popover(QStringLiteral("标题"), QStringLiteral("正文内容"));
    popover.setPreferredWidth(240);
    popover.setShowArrow(true);
    QSignalSpy popoverClosed(&popover, &ElOverlay::closed);
    popover.showAt(QRect(100, 100, 80, 30));
    QCoreApplication::processEvents();
    QVERIFY(popover.isOpen());
    QVERIFY(popover.width() >= 240);
    popover.closeOverlay();
    QVERIFY(!popover.isOpen());
    QCOMPARE(popoverClosed.count(), 1);

    ElPopconfirm confirm(QStringLiteral("确认删除？"));
    confirm.setConfirmText(QStringLiteral("删除"));
    confirm.setCancelText(QStringLiteral("取消"));
    QCOMPARE(confirm.title(), QStringLiteral("确认删除？"));
    QCOMPARE(confirm.confirmText(), QStringLiteral("删除"));
    QCOMPARE(confirm.cancelText(), QStringLiteral("取消"));
    QSignalSpy confirmedSpy(&confirm, &ElPopconfirm::confirmed);
    QSignalSpy cancelledSpy(&confirm, &ElPopconfirm::cancelled);
    confirm.showAt(QRect(200, 300, 80, 30));
    QCoreApplication::processEvents();
    const ElThickness popPad = confirm.tokenThickness(QStringLiteral("ElPopoverPadding"));
    const double arrow = confirm.tokenNumber(QStringLiteral("ElPopupArrowSize"))
        + confirm.tokenNumber(QStringLiteral("ElPopupArrowStrokeThickness"));
    const double bodyW = confirm.width() - popPad.left - popPad.right - arrow * 2.0;
    const double bodyH = confirm.height() - popPad.top - popPad.bottom - arrow * 2.0;
    const double buttonH = confirm.tokenNumber(QStringLiteral("ElButtonHeightSmall"));
    const ElThickness buttonPad = confirm.tokenThickness(QStringLiteral("ElButtonPaddingSmall"));
    const QFont buttonFont = confirm.makePixelFont(confirm.tokenNumber(QStringLiteral("ElButtonFontSizeSmall")));
    const QFontMetricsF metrics(buttonFont);
    const double confirmW = buttonPad.left + buttonPad.right + metrics.horizontalAdvance(QStringLiteral("删除"));
    const double cancelW = buttonPad.left + buttonPad.right + metrics.horizontalAdvance(QStringLiteral("取消"));
    const double buttonGap = confirm.tokenThickness(QStringLiteral("ElPopconfirmButtonGap")).left;
    const double confirmRight = popPad.left + bodyW;
    const double confirmBottom = popPad.top + bodyH;
    QTest::mouseClick(&confirm, Qt::LeftButton, {},
                      QPoint(qRound(confirmRight - confirmW / 2.0),
                             qRound(confirmBottom - buttonH / 2.0)));
    QCOMPARE(confirmedSpy.count(), 1);
    QVERIFY(!confirm.isOpen());
    confirm.showAt(QRect(200, 300, 80, 30));
    QCoreApplication::processEvents();
    QTest::mouseClick(&confirm, Qt::LeftButton, {},
                      QPoint(qRound(confirmRight - confirmW - buttonGap - cancelW / 2.0),
                             qRound(confirmBottom - buttonH / 2.0)));
    QCOMPARE(cancelledSpy.count(), 1);
    QVERIFY(!confirm.isOpen());
}

void TestBehavior::overlayManagerLifecycle() {
    ElTooltip tip(QStringLiteral("提示内容"));
    tip.setPlacement(ElOverlayPlacement::Bottom);
    QSignalSpy closedSpy(&tip, &ElOverlay::closed);
    tip.showAt(QRect(100, 100, 60, 30));
    QVERIFY(tip.isOpen());
    QVERIFY(ElOverlayManager::instance().activeOverlays().contains(&tip));
    QCOMPARE(tip.resolvedPlacement(), ElOverlayPlacement::Bottom);
    ElTooltip unnamed;
    unnamed.showAt(QRect(200, 200, 80, 30));
    QVERIFY(ElOverlayManager::instance().activeOverlays().contains(&unnamed));
    ElOverlayManager::instance().closeAll();
    QVERIFY(!tip.isOpen());
    QVERIFY(!unnamed.isOpen());
    QCOMPARE(closedSpy.count(), 1);
    QVERIFY(!ElOverlayManager::instance().activeOverlays().contains(&tip));

    // 弹层由宿主拥有，关闭后按 WA_DeleteOnClose 延迟释放；宿主析构清理子弹层
    ElSelect select;
    select.resize(200, 32);
    select.setOptions({ElSelectOption(QStringLiteral("A")),
                       ElSelectOption(QStringLiteral("B"))});
    select.openPopup();
    QVERIFY(select.isPopupOpen());
    QPointer<ElOverlay> firstPopup = select.findChild<ElOverlay*>();
    QVERIFY(!firstPopup.isNull());
    QVERIFY(ElOverlayManager::instance().activeOverlays().contains(firstPopup.data()));
    select.closePopup();
    QCoreApplication::sendPostedEvents(nullptr, QEvent::DeferredDelete);
    QVERIFY(firstPopup.isNull());
    QVERIFY(ElOverlayManager::instance().activeOverlays().isEmpty());

    auto* owned = new ElSelect;
    owned->resize(200, 32);
    owned->setOptions({ElSelectOption(QStringLiteral("A"))});
    owned->openPopup();
    QPointer<ElOverlay> ownedPopup = owned->findChild<ElOverlay*>();
    QVERIFY(!ownedPopup.isNull());
    delete owned;
    QCoreApplication::sendPostedEvents(nullptr, QEvent::DeferredDelete);
    QVERIFY(ownedPopup.isNull());
    QVERIFY(ElOverlayManager::instance().activeOverlays().isEmpty());
}

void TestBehavior::themeSpecRoundTripAndAtomicFailure() {
    const ElThemeSpec original = ElTheme::currentTheme();
    ElThemeSpec spec = ElThemeSpec::create(QStringLiteral("qt-test-theme"), QStringLiteral("Light"))
                           .withPrimary(QStringLiteral("#7C3AED"))
                           .withToken(QStringLiteral("ElButtonHeightDefault"), 44.0);
    ElTheme::apply(spec);
    QCOMPARE(ElTheme::currentTheme().name(), QStringLiteral("qt-test-theme"));
    QCOMPARE(ElTheme::number(QStringLiteral("ElButtonHeightDefault")), 44.0);
    QCOMPARE(ElTheme::primaryColor().toHex().toUpper(), QStringLiteral("#7C3AED"));

    const QJsonObject json = ElTheme::serialize(spec);
    const ElThemeSpec restored = ElTheme::deserialize(json);
    QCOMPARE(restored.name(), spec.name());
    QCOMPARE(restored.mode(), spec.mode());

    bool threw = false;
    try {
        ElThemeSpec bad = ElThemeSpec::create(QStringLiteral("bad-theme"), QStringLiteral("Light"))
                              .withTokenRef(QStringLiteral("ElButtonHeightDefault"),
                                            QStringLiteral("NoSuchTokenForAtomicity"));
        ElTheme::apply(bad);
    } catch (const ElTokenError&) {
        threw = true;
    }
    QVERIFY(threw);
    QCOMPARE(ElTheme::currentTheme().name(), QStringLiteral("qt-test-theme"));
    QCOMPARE(ElTheme::number(QStringLiteral("ElButtonHeightDefault")), 44.0);

    ElTheme::apply(original);
}

void TestBehavior::configLocaleIcons() {
    ElConfig::reset();
    QCOMPARE(ElConfig::defaultSize(), ElSize::Default);
    ElConfig::setDefaultSize(ElSize::Small);
    QCOMPARE(ElConfig::defaultSize(), ElSize::Small);
    QCOMPARE(sizeName(ElSize::Large), QStringLiteral("Large"));
    QCOMPARE(parseSize(QStringLiteral("small")), ElSize::Small);

    ElConfig::setDefaultLocale(QStringLiteral("en-US"));
    QCOMPARE(ElConfig::defaultLocale(), QStringLiteral("en-US"));
    const ElLocale zh = ElLocale::fromName(QStringLiteral("zh-CN"));
    QVERIFY(zh.contains(QStringLiteral("el.common.confirm")));
    QCOMPARE(zh.text(QStringLiteral("missing.key"), QStringLiteral("fallback")), QStringLiteral("fallback"));
    QVERIFY(!ElLocale::names().isEmpty());

    QVERIFY(ElIcons::has(QStringLiteral("setting")));
    QCOMPARE(ElIcons::canonicalName(QStringLiteral("setting")), QStringLiteral("setting"));
    QVERIFY(!ElIcons::renderPixmap(QStringLiteral("setting"), ElColor(255, 100, 100, 255), 16).isNull());
    QVERIFY(ElIcons::svgBytes(QStringLiteral("setting")).contains("<svg"));
    ElConfig::reset();
}

void TestBehavior::selectionSignals() {
    ElCheckbox check(QStringLiteral("同意"));
    QSignalSpy checkSpy(&check, &ElCheckbox::toggled);
    check.setChecked(true);
    QVERIFY(check.isChecked());
    QCOMPARE(checkSpy.count(), 1);
    check.setChecked(true);
    QCOMPARE(checkSpy.count(), 1);

    ElCheckboxGroup group;
    auto* a = group.add(new ElCheckbox(QStringLiteral("A")));
    auto* b = group.add(new ElCheckbox(QStringLiteral("B")));
    a->setValue(QStringLiteral("a"));
    b->setValue(QStringLiteral("b"));
    group.setValue({QStringLiteral("b")});
    QVERIFY(!a->isChecked());
    QVERIFY(b->isChecked());
    QCOMPARE(group.value(), QStringList{QStringLiteral("b")});

    ElRadioGroup radios;
    auto* r1 = radios.add(new ElRadio(QStringLiteral("一")));
    auto* r2 = radios.add(new ElRadio(QStringLiteral("二")));
    r1->setValue(QStringLiteral("1"));
    r2->setValue(QStringLiteral("2"));
    QSignalSpy radioSpy(&radios, &ElRadioGroup::valueChanged);
    radios.setValue(QStringLiteral("2"));
    QVERIFY(r2->isChecked());
    QCOMPARE(radios.value(), QStringLiteral("2"));

    ElSwitch sw;
    QSignalSpy switchSpy(&sw, &ElSwitch::toggled);
    sw.setChecked(true);
    QVERIFY(sw.isChecked());
    QCOMPARE(switchSpy.count(), 1);

    ElSlider slider(10, 0, 100);
    QSignalSpy sliderSpy(&slider, &ElSlider::valueChanged);
    slider.setValue(60);
    QCOMPARE(slider.value(), 60);
    QCOMPARE(sliderSpy.count(), 1);
    slider.setValue(999);
    QCOMPARE(slider.value(), 100);
    slider.setStep(5);
    QCOMPARE(slider.step(), 5);

    ElRate rate(5);
    rate.setAllowHalf(true);
    QSignalSpy rateSpy(&rate, &ElRate::valueChanged);
    rate.setValue(3.5);
    QCOMPARE(rate.value(), 3.5);
    QCOMPARE(rateSpy.count(), 1);
    rate.setValue(9.0);
    QCOMPARE(rate.value(), 5.0);

    ElCheckboxButton checkboxButton(QStringLiteral("记住"), false);
    QSignalSpy checkboxButtonSpy(&checkboxButton, &ElCheckbox::toggled);
    checkboxButton.resize(checkboxButton.sizeHint());
    QTest::mouseClick(&checkboxButton, Qt::LeftButton);
    QVERIFY(checkboxButton.isChecked());
    QCOMPARE(checkboxButtonSpy.count(), 1);
    checkboxButton.setIndeterminate(true);
    QVERIFY(checkboxButton.isIndeterminate());

    ElRadioButton radioButton(QStringLiteral("选项"), false);
    QSignalSpy radioButtonSpy(&radioButton, &ElRadio::toggled);
    radioButton.resize(radioButton.sizeHint());
    QTest::mouseClick(&radioButton, Qt::LeftButton);
    QVERIFY(radioButton.isChecked());
    QCOMPARE(radioButtonSpy.count(), 1);
    radioButton.setChecked(false);
    QCOMPARE(radioButtonSpy.count(), 2);
}

void TestBehavior::formValidation() {
    ElForm form;
    auto* input = new ElInput;
    ElFormItem* item = form.addField(QStringLiteral("name"), QStringLiteral("姓名"), input,
                                     {ElFormRule().setRequired(true).setMessage(QStringLiteral("请输入姓名")),
                                      ElFormRule().setLength(2, 8).setTrigger(ElFormTrigger::Change)
                                          .setMessage(QStringLiteral("长度不符"))});
    QVERIFY(!form.validate().valid());
    QCOMPARE(item->errorMessage(), QStringLiteral("请输入姓名"));
    QCOMPARE(item->validationState(), ElValidationState::Error);
    input->setText(QStringLiteral("张三"));
    QVERIFY(form.validate().valid());
    QCOMPARE(item->validationState(), ElValidationState::Valid);
    form.clearValidate();
    QCOMPARE(item->validationState(), ElValidationState::Idle);

    ElFormRule patternRule;
    patternRule.setPattern(QStringLiteral("^[0-9]+$")).setMessage(QStringLiteral("仅数字"));
    QVERIFY(!patternRule.validate(QStringLiteral("abc")).valid());
    QVERIFY(patternRule.validate(QStringLiteral("123")).valid());
    ElFormRule rangeRule;
    rangeRule.setRange(1, 5);
    QVERIFY(!rangeRule.validate(QStringLiteral("8")).valid());
    QVERIFY(rangeRule.validate(QStringLiteral("3")).valid());
}

void TestBehavior::newBasicWidgets() {
    ElKbd kbd(QStringLiteral("K"));
    QCOMPARE(kbd.sizeHint().height(), 22);
    kbd.setElSize(ElSize::Small);
    QCOMPARE(kbd.sizeHint().height(), 18);
    kbd.setElSize(ElSize::Large);
    QCOMPARE(kbd.sizeHint().height(), 26);
    kbd.setText(QStringLiteral("Ctrl"));
    QVERIFY(kbd.sizeHint().width() > 20);

    ElNoticeBar bar(QStringLiteral("公告"), ElAlertType::Warning);
    bar.resize(360, 32);
    QCOMPARE(bar.noticeType(), ElAlertType::Warning);
    QVERIFY(bar.showIcon());
    bar.setClosable(true);
    QSignalSpy closeSpy(&bar, &ElNoticeBar::closed);
    bar.show();
    const ElThickness pad = bar.tokenThickness(QStringLiteral("ElNoticeBarPaddingDefault"));
    const double closeSize = bar.tokenNumber(QStringLiteral("ElNoticeBarCloseSize"));
    const double closeGap = bar.tokenThickness(QStringLiteral("ElNoticeBarCloseGap")).left;
    const QPointF closePoint(bar.width() - pad.right - closeSize - closeGap + closeSize / 2.0, bar.height() / 2.0);
    QTest::mouseClick(&bar, Qt::LeftButton, Qt::NoModifier, closePoint.toPoint());
    QCoreApplication::processEvents();
    QCOMPARE(closeSpy.count(), 1);
    QVERIFY(bar.isHidden());
    bar.setElSize(ElSize::Small);
    QCOMPARE(bar.sizeHint().height(), 24);
    bar.setElSize(ElSize::Large);
    QCOMPARE(bar.sizeHint().height(), 40);

    ElPinBox pin(QString(), 4);
    QSignalSpy changedSpy(&pin, &ElPinBox::valueChanged);
    QSignalSpy completedSpy(&pin, &ElPinBox::completed);
    pin.inputText(QStringLiteral("a1b2"));
    QCOMPARE(pin.value(), QStringLiteral("12"));
    QCOMPARE(changedSpy.count(), 1);
    QCOMPARE(completedSpy.count(), 0);
    pin.inputText(QStringLiteral("345"));
    QCOMPARE(pin.value(), QStringLiteral("1234"));
    QCOMPARE(completedSpy.count(), 1);
    pin.inputText(QStringLiteral("abc"));
    QCOMPARE(pin.value(), QStringLiteral("1234"));
    QGuiApplication::clipboard()->setText(QStringLiteral("a8b9"));
    pin.setValue(QStringLiteral("12"));
    QVERIFY(pin.paste());
    QCOMPARE(pin.value(), QStringLiteral("1289"));
    pin.setValue(QStringLiteral("12"));
    QTest::keyClick(&pin, Qt::Key_V, Qt::ControlModifier);
    QCOMPARE(pin.value(), QStringLiteral("1289"));
    pin.setValue(QStringLiteral("9x8y7z6w5"));
    QCOMPARE(pin.value(), QStringLiteral("9876"));
    pin.show();
    pin.setFocus();
    QTest::keyClick(&pin, Qt::Key_Backspace);
    QCOMPARE(pin.value(), QStringLiteral("987"));
    QTest::keyClick(&pin, Qt::Key_Left);
    pin.inputText(QStringLiteral("5"));
    QCOMPARE(pin.value(), QStringLiteral("985"));
    pin.setLength(2);
    QCOMPARE(pin.value(), QStringLiteral("98"));
    pin.setMask(true);
    QImage image(pin.sizeHint(), QImage::Format_ARGB32);
    image.fill(Qt::transparent);
    pin.resize(pin.sizeHint());
    pin.render(&image);
    QTest::keyClick(&pin, Qt::Key_Home);
    QTest::keyClick(&pin, Qt::Key_Right);
    QTest::keyClick(&pin, Qt::Key_Backspace);
    QCOMPARE(pin.value(), QStringLiteral("9"));
}

void TestBehavior::basicWidgets() {
    ElButton button(QStringLiteral("提交"));
    button.resize(120, 36);
    QSignalSpy clickSpy(&button, &ElButton::clicked);
    QTest::mouseClick(&button, Qt::LeftButton);
    QCOMPARE(clickSpy.count(), 1);
    button.setLoading(true);
    QTest::mouseClick(&button, Qt::LeftButton);
    QCOMPARE(clickSpy.count(), 1);

    ElBadge badge;
    badge.setMaxValue(99);
    badge.setValue(200);
    QCOMPARE(badge.displayValue(), QStringLiteral("99+"));
    badge.setDot(true);
    QVERIFY(badge.isDot());

    ElStatistic stat(1234.5, 2);
    stat.setPrefix(QStringLiteral("¥"));
    stat.setSuffix(QStringLiteral("元"));
    QCOMPARE(stat.displayValue(), QStringLiteral("1234.50"));
    QCOMPARE(stat.prefix(), QStringLiteral("¥"));
    QCOMPARE(stat.suffix(), QStringLiteral("元"));

    ElProgress progress(45.0);
    progress.setPercentage(120.0);
    QCOMPARE(progress.percentage(), 100.0);
    QCOMPARE(progress.displayText(), QStringLiteral("100%"));
    progress.resize(200, 24);
    progress.show();
    QCoreApplication::processEvents();
    const QImage normalProgress = progress.grab().toImage();
    progress.setIndeterminate(true);
    QVERIFY(progress.isIndeterminate());
    QCoreApplication::processEvents();
    const QImage indeterminateProgress = progress.grab().toImage();
    QVERIFY(normalProgress != indeterminateProgress);
    progress.hide();

    ElSlider slider(10, 0, 100);
    slider.resize(300, 32);
    slider.setShowInput(true);
    QVERIFY(slider.showInput());
    auto* sliderInput = slider.findChild<QLineEdit*>();
    QVERIFY(sliderInput != nullptr);
    QVERIFY(!sliderInput->isHidden());
    sliderInput->setText(QStringLiteral("55"));
    QMetaObject::invokeMethod(sliderInput, "editingFinished", Qt::DirectConnection);
    QCOMPARE(slider.value(), 55);

    ElSegmented segmented({QStringLiteral("日"), QStringLiteral("周"), QStringLiteral("月")});
    QSignalSpy segSpy(&segmented, &ElSegmented::selectionChanged);
    segmented.setSelectedIndex(2);
    QCOMPARE(segmented.selectedIndex(), 2);
    QCOMPARE(segSpy.count(), 1);

    ElTag tag(QStringLiteral("标签"), ElTagType::Success);
    tag.setEffect(ElTagEffect::Light);
    QCOMPARE(tag.text(), QStringLiteral("标签"));
    QCOMPARE(tag.tagType(), ElTagType::Success);

    ElText text(QStringLiteral("可复制"));
    text.setCopyable(true);
    text.copy();
    QVERIFY(QGuiApplication::clipboard() != nullptr);
    QCOMPARE(QGuiApplication::clipboard()->text(), QStringLiteral("可复制"));

    ElCard card(QStringLiteral("标题"));
    card.add(new ElText(QStringLiteral("内容")));
    QCOMPARE(card.header(), QStringLiteral("标题"));

    ElAlert alert(QStringLiteral("提醒"), ElAlertType::Warning);
    alert.setDescription(QStringLiteral("描述"));
    alert.setEffect(ElAlertEffect::Dark);
    alert.setShowIcon(true);
    alert.setClosable(true);
    alert.setCloseText(QStringLiteral("关闭"));
    QCOMPARE(alert.alertType(), ElAlertType::Warning);
    QCOMPARE(alert.effect(), ElAlertEffect::Dark);
    QCOMPARE(alert.closeText(), QStringLiteral("关闭"));
    alert.resize(320, 64);
    alert.show();
    QCoreApplication::processEvents();
    QSignalSpy alertClosed(&alert, &ElAlert::closed);
    const ElThickness alertPad = alert.tokenThickness(QStringLiteral("ElAlertPadding"));
    const double alertCloseSize = alert.tokenNumber(QStringLiteral("ElAlertCloseSize"));
    const ElThickness alertCloseGap = alert.tokenThickness(QStringLiteral("ElAlertCloseGap"));
    QTest::mouseClick(&alert, Qt::LeftButton, {},
                      QPoint(qRound(alert.width() - alertPad.right - alertCloseSize - alertCloseGap.left
                                     + alertCloseSize / 2.0),
                             qRound(alertPad.top + alertCloseSize / 2.0)));
    QCOMPARE(alertClosed.count(), 1);
    QVERIFY(alert.isHidden());

    ElAvatar avatar(QStringLiteral("A"));
    avatar.setShape(ElAvatarShape::Square);
    avatar.setIcon(QStringLiteral("user"));
    QCOMPARE(avatar.shape(), ElAvatarShape::Square);
    QCOMPARE(avatar.icon(), QStringLiteral("user"));
    QVERIFY(avatar.sizeHint().width() > 0);

    ElButtonGroup buttonGroup;
    buttonGroup.addButton(new ElButton(QStringLiteral("一")));
    buttonGroup.addButton(new ElButton(QStringLiteral("二")));
    QCOMPARE(buttonGroup.buttons().size(), 2);
    QVERIFY(buttonGroup.sizeHint().width() > 0);

    ElDivider divider(QStringLiteral("分组"));
    divider.setDirection(ElDirection::Vertical);
    divider.setContentPosition(ElContentPosition::Left);
    QCOMPARE(divider.content(), QStringLiteral("分组"));
    QCOMPARE(divider.direction(), ElDirection::Vertical);
    QCOMPARE(divider.contentPosition(), ElContentPosition::Left);
    QVERIFY(divider.sizeHint().height() > 0);

    ElEmpty empty(QStringLiteral("暂无"));
    empty.setDescription(QStringLiteral("没有数据"));
    empty.setImageIcon(QStringLiteral("search"));
    QCOMPARE(empty.description(), QStringLiteral("没有数据"));
    QCOMPARE(empty.imageIcon(), QStringLiteral("search"));
    QVERIFY(empty.sizeHint().height() > 0);

    ElIcon icon(QStringLiteral("search"));
    QVERIFY(!icon.name().isEmpty());
    icon.setIconSize(20);
    QCOMPARE(icon.sizeHint(), QSize(20, 20));
    QCOMPARE(icon.effectiveIconSize(), 20.0);
    icon.setCustomColor(ElColor(255, 0, 0, 255));
    QVERIFY(icon.customColor().has_value());
    icon.setSpin(true);
    QVERIFY(icon.spin());
    icon.show();
    QCoreApplication::processEvents();
    icon.hide();

    ElLink link(QStringLiteral("链接"), QStringLiteral("https://example.com"));
    link.setLinkType(ElLinkType::Success);
    link.setUnderline(true);
    QCOMPARE(link.href(), QStringLiteral("https://example.com"));
    QCOMPARE(link.linkType(), ElLinkType::Success);
    QVERIFY(link.isUnderline());
    link.resize(link.sizeHint());
    QSignalSpy linkSpy(&link, &ElLink::clicked);
    QTest::mouseClick(&link, Qt::LeftButton);
    QCOMPARE(linkSpy.count(), 1);

    ElParagraph paragraph(QStringLiteral("段落"));
    paragraph.setText(QStringLiteral("新段落"));
    paragraph.setTextType(ElTextType::Success);
    QCOMPARE(paragraph.text(), QStringLiteral("新段落"));
    QVERIFY(paragraph.textType().has_value());
    QCOMPARE(*paragraph.textType(), ElTextType::Success);

    ElResult result(QStringLiteral("成功"));
    result.setSubTitle(QStringLiteral("已保存"));
    result.setIcon(QStringLiteral("success-filled"));
    QCOMPARE(result.title(), QStringLiteral("成功"));
    QCOMPARE(result.subTitle(), QStringLiteral("已保存"));
    QCOMPARE(result.icon(), QStringLiteral("success-filled"));

    ElTitle title(QStringLiteral("标题"), 2);
    title.setLevel(4);
    title.setText(QStringLiteral("新标题"));
    QCOMPARE(title.level(), 4);
    QCOMPARE(title.text(), QStringLiteral("新标题"));
    QVERIFY(title.sizeHint().height() > 0);

    ElSkeleton skeleton(3);
    skeleton.setRows(5);
    QCOMPARE(skeleton.rows(), 5);
    QVERIFY(skeleton.sizeHint().height() > 0);

    ElSkeletonItem skeletonItem(ElSkeletonItem::Variant::H1);
    skeletonItem.setVariant(ElSkeletonItem::Variant::Circle);
    QCOMPARE(skeletonItem.variant(), ElSkeletonItem::Variant::Circle);
    QVERIFY(skeletonItem.sizeHint().width() > 0);

    ElSegmentedItem segmentedItem(QStringLiteral("标签"));
    segmentedItem.setSelected(true);
    segmentedItem.setItemDisabled(true);
    QVERIFY(segmentedItem.isSelected());
    QVERIFY(segmentedItem.isItemDisabled());
    QVERIFY(segmentedItem.sizeHint().width() > 0);

    ElSpace space;
    space.add(new ElText(QStringLiteral("甲")));
    space.add(new ElText(QStringLiteral("乙")));
    QCOMPARE(space.widgets().size(), 2);
    space.setWrap(false);
    QVERIFY(!space.wrap());
    space.addStretch();
    space.resize(200, 40);
    QVERIFY(!space.grab().isNull());
}

void TestBehavior::layoutWidgets() {
    ElRow row(16);
    ElCol* col = row.addWidget(new ElText(QStringLiteral("A")), 12);
    QCOMPARE(col->span(), 12);
    row.addWidget(new ElText(QStringLiteral("B")), 12);
    col->setSpan(8);
    QCOMPARE(col->span(), 8);

    ElContainer container(ElDirection::Horizontal);
    container.add(new ElText(QStringLiteral("侧栏")));
    container.setDirection(ElDirection::Vertical);
    QCOMPARE(container.direction(), ElDirection::Vertical);

    ElSplitter splitter(ElDirection::Horizontal);
    splitter.add(new ElText(QStringLiteral("左")));
    splitter.add(new ElText(QStringLiteral("右")));
    splitter.resize(400, 200);
    QSignalSpy resizedSpy(&splitter, &ElSplitter::resized);
    splitter.setRatio(0.7);
    QCOMPARE(splitter.ratio(), 0.7);
    splitter.setRatio(5.0);
    QVERIFY(splitter.ratio() <= 1.0);
    Q_UNUSED(resizedSpy);

    ElScrollbar scrollbar(Qt::Vertical);
    QSignalSpy scrollSpy(&scrollbar, &ElScrollbar::valueChanged);
    scrollbar.setMaximum(200);
    scrollbar.setPageStep(50);
    scrollbar.setValue(80);
    QCOMPARE(scrollbar.value(), 80);
    QCOMPARE(scrollSpy.count(), 1);
    scrollbar.setValue(500);
    QCOMPARE(scrollbar.value(), 150);

    ElAffix affix;
    QSignalSpy affixSpy(&affix, &ElAffix::change);
    affix.setFixed(true);
    QCOMPARE(affixSpy.count(), 1);
    QVERIFY(affix.isFixed());
    affix.setFixed(true);
    QCOMPARE(affixSpy.count(), 1);
    affix.setFixed(false);
    QCOMPARE(affixSpy.count(), 2);

    QWidget host;
    host.resize(600, 400);
    auto* panel = new ElSidePanel(QStringLiteral("面板"));
    panel->open(&host);
    QVERIFY(panel->isOpen());
    panel->closePanel();
    QVERIFY(!panel->isOpen());

    ElHeader header;
    header.add(new ElText(QStringLiteral("头部")));
    QVERIFY(header.sizeHint().height() > 0);
    header.resize(200, qMax(1, header.sizeHint().height()));
    QVERIFY(!header.grab().isNull());

    ElFooter footer;
    footer.add(new ElText(QStringLiteral("底部")));
    QVERIFY(footer.sizeHint().height() > 0);
    footer.resize(200, qMax(1, footer.sizeHint().height()));
    QVERIFY(!footer.grab().isNull());

    ElAside aside;
    aside.add(new ElText(QStringLiteral("侧栏")));
    QVERIFY(aside.sizeHint().width() > 0);
    aside.resize(qMax(1, aside.sizeHint().width()), 200);
    QVERIFY(!aside.grab().isNull());

    ElMain mainArea;
    mainArea.add(new ElText(QStringLiteral("主区")));
    QVERIFY(mainArea.sizeHint().height() > 0);
    mainArea.resize(320, 180);
    QVERIFY(!mainArea.grab().isNull());

    ElToolBar toolBar;
    toolBar.add(new ElText(QStringLiteral("工具")));
    toolBar.addSeparator();
    toolBar.addStretch();
    QVERIFY(toolBar.sizeHint().height() > 0);
    toolBar.resize(260, qMax(1, toolBar.sizeHint().height()));
    QVERIFY(!toolBar.grab().isNull());

    ElStatusBar statusBar;
    statusBar.add(new ElText(QStringLiteral("就绪")));
    statusBar.addSeparator();
    statusBar.addStretch();
    QVERIFY(statusBar.sizeHint().height() > 0);
    statusBar.resize(260, qMax(1, statusBar.sizeHint().height()));
    QVERIFY(!statusBar.grab().isNull());

    ElBacktop backtop;
    backtop.setVisibilityHeight(120);
    QCOMPARE(backtop.visibilityHeight(), 120.0);
    backtop.resize(backtop.sizeHint());
    backtop.show();
    QCoreApplication::processEvents();
    QSignalSpy backtopSpy(&backtop, &ElBacktop::clicked);
    QTest::mouseClick(&backtop, Qt::LeftButton);
    QCOMPARE(backtopSpy.count(), 1);
    backtop.hide();
}

void TestBehavior::tabsStepsAndBreadcrumb() {
    ElTabs tabs;
    tabs.resize(480, 240);
    tabs.addTab(QStringLiteral("概览"), QStringLiteral("overview"));
    tabs.addTab(QStringLiteral("配置"), QStringLiteral("config"));
    tabs.addTab(QStringLiteral("日志"), QStringLiteral("logs"));
    QCOMPARE(tabs.panes().size(), 3);
    QCOMPARE(tabs.activeIndex(), 0);
    QSignalSpy indexSpy(&tabs, &ElTabs::activeIndexChanged);
    QSignalSpy nameSpy(&tabs, &ElTabs::activeNameChanged);
    tabs.setActiveName(QStringLiteral("config"));
    QCOMPARE(tabs.activeIndex(), 1);
    QCOMPARE(tabs.activeName(), QStringLiteral("config"));
    QCOMPARE(indexSpy.count(), 1);
    QCOMPARE(nameSpy.count(), 1);
    QSignalSpy removedSpy(&tabs, &ElTabs::tabRemoved);
    QVERIFY(tabs.removeTab(1));
    QCOMPARE(tabs.panes().size(), 2);
    QCOMPARE(removedSpy.count(), 1);
    QCOMPARE(removedSpy.at(0).at(0).toString(), QStringLiteral("config"));
    tabs.setClosable(true);
    tabs.setEditable(true);
    tabs.setTabsType(QStringLiteral("card"));
    QVERIFY(tabs.closable());
    QVERIFY(tabs.editable());
    QCOMPARE(tabs.tabsType(), QStringLiteral("card"));

    ElSteps steps;
    steps.addStep(QStringLiteral("填写"), QStringLiteral("基础信息"));
    steps.addStep(QStringLiteral("确认"));
    steps.addStep(QStringLiteral("完成"));
    QSignalSpy stepSpy(&steps, &ElSteps::activeChanged);
    steps.setActive(2);
    QCOMPARE(steps.active(), 2);
    QCOMPARE(stepSpy.count(), 1);
    steps.setDirection(ElDirection::Vertical);
    steps.setSimple(true);
    QVERIFY(steps.simple());

    ElBreadcrumb crumb;
    crumb.addItem(QStringLiteral("首页"), QStringLiteral("/"));
    crumb.addItem(QStringLiteral("组件"));
    QCOMPARE(crumb.items().size(), 2);
    crumb.setSeparator(QStringLiteral(">"));
    QCOMPARE(crumb.separator(), QStringLiteral(">"));
    crumb.setAlignment(Qt::AlignRight);
    QCOMPARE(crumb.alignment(), Qt::AlignRight);
    crumb.setSeparatorIcon(QStringLiteral("arrow-right"));
    QCOMPARE(crumb.separatorIcon(), QStringLiteral("arrow-right"));
}

void TestBehavior::menuCollapsePagination() {
    ElMenu menu;
    menu.addItem(QStringLiteral("home"), QStringLiteral("首页"), QStringLiteral("house"));
    ElSubMenu* sub = menu.addSubmenu(QStringLiteral("system"), QStringLiteral("系统管理"), QStringLiteral("setting"));
    QVERIFY(sub != nullptr);
    sub->addItem(QStringLiteral("user"), QStringLiteral("用户管理"));
    QCOMPARE(menu.items().size(), 2);
    QVERIFY(menu.items().at(1)->isSubMenu());
    menu.setMode(QStringLiteral("horizontal"));
    menu.setCollapse(false);
    QCOMPARE(menu.mode(), QStringLiteral("horizontal"));
    menu.setActiveIndex(QStringLiteral("user"));
    QCOMPARE(menu.activeIndex(), QStringLiteral("user"));

    ElCollapse collapse;
    collapse.addItem(QStringLiteral("一"), QStringLiteral("one"), QStringLiteral("内容一"));
    collapse.addItem(QStringLiteral("二"), QStringLiteral("two"), QStringLiteral("内容二"));
    collapse.resize(400, 300);
    QSignalSpy collapseSpy(&collapse, &ElCollapse::change);
    collapse.setActiveNames({QStringLiteral("one")});
    QCOMPARE(collapse.activeNames(), QStringList{QStringLiteral("one")});
    QCOMPARE(collapseSpy.count(), 1);
    collapse.setAccordion(true);
    collapse.setActiveNames({QStringLiteral("one"), QStringLiteral("two")});
    QCOMPARE(collapse.activeNames().size(), 1);
    QCOMPARE(collapse.activeNames().first(), QStringLiteral("one"));
    QVERIFY(collapse.removeItem(QStringLiteral("two")));
    QCOMPARE(collapse.items().size(), 1);

    ElPagination pagination(105, 10);
    pagination.setPageSizes({10, 20, 50, 100});
    QCOMPARE(pagination.pageCount(), 11);
    QSignalSpy pageSpy(&pagination, &ElPagination::currentChange);
    pagination.setCurrentPage(4);
    QCOMPARE(pagination.currentPage(), 4);
    QCOMPARE(pageSpy.count(), 1);
    pagination.setCurrentPage(999);
    QCOMPARE(pagination.currentPage(), 11);
    pagination.setPageSize(20);
    QCOMPARE(pagination.pageCount(), 6);

    ElAnchor anchor;
    anchor.addLink(QStringLiteral("第一节"), QStringLiteral("#one"));
    anchor.addLink(QStringLiteral("第二节"), QStringLiteral("#two"));
    QCOMPARE(anchor.links().size(), 2);
    QCOMPARE(anchor.activeHref(), QStringLiteral("#one"));
    anchor.resize(anchor.sizeHint());
    QSignalSpy anchorClickSpy(&anchor, &ElAnchor::linkClick);
    QSignalSpy anchorActiveSpy(&anchor, &ElAnchor::activeChanged);
    const ElThickness anchorPad = anchor.tokenThickness(QStringLiteral("ElAnchorPadding"));
    const double anchorItemH = anchor.tokenNumber(QStringLiteral("ElAnchorItemHeight"));
    QTest::mouseClick(&anchor, Qt::LeftButton, {},
                      QPoint(anchor.width() / 2, qRound(anchorPad.top + anchorItemH * 1.5)));
    QCOMPARE(anchorClickSpy.count(), 1);
    QCOMPARE(anchorClickSpy.at(0).at(0).toString(), QStringLiteral("#two"));
    QCOMPARE(anchor.activeHref(), QStringLiteral("#two"));
    QCOMPARE(anchorActiveSpy.count(), 1);

    ElNotificationCenter center;
    center.addNotification(ElNotificationItem(QStringLiteral("新消息"), QStringLiteral("内容"),
                                              QStringLiteral("10:00"), false));
    center.addNotification(ElNotificationItem(QStringLiteral("已读消息"), QStringLiteral("内容"),
                                              QStringLiteral("09:00"), true));
    QCOMPARE(center.unreadCount(), 1);
    center.resize(center.sizeHint());
    QSignalSpy centerClickSpy(&center, &ElNotificationCenter::itemClicked);
    const ElThickness centerPad = center.tokenThickness(QStringLiteral("ElNotificationCenterPadding"));
    const double centerHeaderH = center.tokenNumber(QStringLiteral("ElNotificationCenterHeaderHeight"));
    const double centerItemH = center.tokenNumber(QStringLiteral("ElNotificationCenterItemHeight"));
    QTest::mouseClick(&center, Qt::LeftButton, {},
                      QPoint(center.width() / 2, qRound(centerPad.top + centerHeaderH + centerItemH / 2.0)));
    QCOMPARE(centerClickSpy.count(), 1);
    QCOMPARE(centerClickSpy.at(0).at(0).toInt(), 0);
    QCOMPARE(center.unreadCount(), 0);
    center.markAllRead();
    QCOMPARE(center.unreadCount(), 0);
    QSignalSpy clearedSpy(&center, &ElNotificationCenter::cleared);
    center.clear();
    QVERIFY(center.items().isEmpty());
    QCOMPARE(clearedSpy.count(), 1);
}

void TestBehavior::inputBehaviours() {
    ElInput input(QStringLiteral("初始"));
    QSignalSpy inputSpy(&input, &ElInput::textChanged);
    input.setText(QStringLiteral("新值"));
    QCOMPARE(input.text(), QStringLiteral("新值"));
    QCOMPARE(inputSpy.count(), 1);
    input.setMaxLength(3);
    input.setText(QStringLiteral("abcdef"));
    QCOMPARE(input.text(), QStringLiteral("abc"));
    input.resize(200, 32);
    const QColor lightEditorText = input.editorWidget()->palette().color(QPalette::Text);
    ElTheme::apply(QStringLiteral("Dark"));
    const QColor darkEditorText = input.editorWidget()->palette().color(QPalette::Text);
    QVERIFY(lightEditorText != darkEditorText);
    QCOMPARE(darkEditorText, ElTheme::color(QStringLiteral("TextRegular")));
    ElTheme::apply(QStringLiteral("Light"));
    input.setPlaceholder(QStringLiteral("请输入"));
    input.setClearable(true);
    input.setInputType(ElInputType::Password);
    input.setShowPassword(true);
    QCOMPARE(input.inputType(), ElInputType::Password);
    QVERIFY(input.editorWidget() != nullptr);

    ElInputNumber number(3);
    QSignalSpy numberSpy(&number, &ElInputNumber::valueChanged);
    number.setStep(2);
    number.increment();
    QCOMPARE(number.value(), 5.0);
    QCOMPARE(numberSpy.count(), 1);
    number.setPrecision(2);
    QCOMPARE(number.valueText(), QStringLiteral("5.00"));
    number.setMinimum(0);
    number.setMaximum(4);
    number.setValue(10);
    QCOMPARE(number.value(), 4.0);
    number.decrement();
    QCOMPARE(number.value(), 2.0);
    number.setValueText(QStringLiteral("3.5"));
    QCOMPARE(number.value(), 3.5);

    ElSelect select;
    select.setOptions({ElSelectOption(QStringLiteral("北京"), QStringLiteral("bj")),
                       ElSelectOption(QStringLiteral("上海"), QStringLiteral("sh"))});
    QSignalSpy selectSpy(&select, &ElSelect::valueChanged);
    select.setValue(QStringLiteral("sh"));
    QCOMPARE(select.value(), QStringLiteral("sh"));
    QCOMPARE(select.selectedLabel(), QStringLiteral("上海"));
    QCOMPARE(selectSpy.count(), 1);
    select.openPopup();
    QVERIFY(select.isPopupOpen());
    select.closePopup();
    QVERIFY(!select.isPopupOpen());

    ElSelectV2 selectV2;
    selectV2.setFilterable(true);
    QVERIFY(selectV2.filterable());

    ElAutoComplete autoComplete({QStringLiteral("ElPlus"), QStringLiteral("ElQT"), QStringLiteral("Element")});
    QSignalSpy autoSpy(&autoComplete, &ElAutoComplete::textChanged);
    autoComplete.setText(QStringLiteral("El"));
    QCOMPARE(autoComplete.text(), QStringLiteral("El"));
    QCOMPARE(autoSpy.count(), 1);
    QVERIFY(autoComplete.suggestions().size() == 3);

    ElInputTag tagInput({QStringLiteral("Vue"), QStringLiteral("Qt")});
    QSignalSpy tagSpy(&tagInput, &ElInputTag::tagsChanged);
    tagInput.addTag(QStringLiteral("C++"));
    QCOMPARE(tagInput.tags().size(), 3);
    QCOMPARE(tagSpy.count(), 1);
    tagInput.removeTag(QStringLiteral("Vue"));
    QCOMPARE(tagInput.tags().size(), 2);

    ElSearchBox search;
    QSignalSpy searchSpy(&search, &ElSearchBox::search);
    search.setSearchText(QStringLiteral("组件"));
    QMetaObject::invokeMethod(&search, "search", Qt::DirectConnection,
                              Q_ARG(QString, QStringLiteral("组件")));
    QCOMPARE(searchSpy.count(), 1);
    QCOMPARE(search.searchText(), QStringLiteral("组件"));
    search.resize(220, 32);
    searchSpy.clear();
    const QPoint prefixCenter(qRound(search.tokenThickness(QStringLiteral("ElInputPaddingDefault")).left
                                     + search.tokenNumber(QStringLiteral("ElInputIconSize")) / 2.0),
                              16);
    QTest::mouseClick(&search, Qt::LeftButton, {}, prefixCenter);
    QCOMPARE(searchSpy.count(), 1);
    QCOMPARE(searchSpy.at(0).at(0).toString(), QStringLiteral("组件"));

    ElMention mention({ElMentionOption(QStringLiteral("alice")), ElMentionOption(QStringLiteral("bob"))});
    mention.setText(QStringLiteral("@al"));
    QCOMPARE(mention.text(), QStringLiteral("@al"));
    QCOMPARE(mention.options().size(), 2);

    ElPathPicker picker(QStringLiteral("D:/data"));
    QSignalSpy pathSpy(&picker, &ElPathPicker::pathChanged);
    picker.setPath(QStringLiteral("D:/data/notes"));
    QCOMPARE(picker.path(), QStringLiteral("D:/data/notes"));
    QCOMPARE(pathSpy.count(), 1);
    picker.setButtonText(QStringLiteral("选择"));
    QCOMPARE(picker.buttonText(), QStringLiteral("选择"));

    ElModelPicker modelPicker({ElModelPickerItem(QStringLiteral("el-plus-1"), QStringLiteral("128k")),
                               ElModelPickerItem(QStringLiteral("el-plus-2"), QStringLiteral("256k"))});
    QSignalSpy modelSpy(&modelPicker, &ElModelPicker::modelChanged);
    modelPicker.setCurrentIndex(1);
    QCOMPARE(modelPicker.currentModel(), QStringLiteral("el-plus-2"));
    QCOMPARE(modelSpy.count(), 1);
}

void TestBehavior::selectAndPickerBehaviours() {
    ElCascader cascader;
    ElCascaderOption guide(QStringLiteral("指南"));
    ElCascaderOption install(QStringLiteral("安装"), QStringLiteral("install"));
    ElCascaderOption start(QStringLiteral("开始"), QStringLiteral("start"));
    guide.children = {install, start};
    cascader.setOptions({guide});
    cascader.setValuePath({QStringLiteral("guide"), QStringLiteral("install")});
    QCOMPARE(cascader.valuePath().size(), 2);
    QCOMPARE(cascader.value(), QStringLiteral("install"));
    cascader.setValue(QStringLiteral("start"));
    QCOMPARE(cascader.valuePath().size(), 2);
    QCOMPARE(cascader.valuePath().at(0), QStringLiteral("指南"));
    QCOMPARE(cascader.valuePath().at(1), QStringLiteral("start"));

    ElTreeSelect treeSelect;
    ElTreeSelectNode root(QStringLiteral("根"));
    root.children = {ElTreeSelectNode(QStringLiteral("子一"), QStringLiteral("c1")),
                     ElTreeSelectNode(QStringLiteral("子二"), QStringLiteral("c2"))};
    treeSelect.setNodes({root});
    treeSelect.setValue(QStringLiteral("c2"));
    QCOMPARE(treeSelect.value(), QStringLiteral("c2"));
    QSignalSpy treeValueSpy(&treeSelect, &ElTreeSelect::valueChanged);
    treeSelect.resize(220, 32);
    QTest::mouseClick(&treeSelect, Qt::LeftButton, {}, QPoint(20, 16));
    QCoreApplication::processEvents();
    auto* treePopup = treeSelect.findChild<ElOverlay*>();
    QVERIFY(treePopup != nullptr);
    QTest::mouseClick(treePopup, Qt::LeftButton, {}, QPoint(20, 18));
    QCOMPARE(treeValueSpy.count(), 1);
    QCOMPARE(treeSelect.value(), QStringLiteral("根"));

    ElColorPicker picker(QStringLiteral("#409EFF"));
    QSignalSpy colorSpy(&picker, &ElColorPicker::colorChanged);
    picker.setColor(QStringLiteral("#FF0000"));
    QCOMPARE(picker.colorHex(), QStringLiteral("#FF0000"));
    QCOMPARE(colorSpy.count(), 1);
    picker.setPresets({QStringLiteral("#409EFF"), QStringLiteral("#67C23A")});
    QCOMPARE(picker.presets().size(), 2);

    ElTransfer transfer({ElTransferItem(QStringLiteral("a"), QStringLiteral("选项 A")),
                         ElTransferItem(QStringLiteral("b"), QStringLiteral("选项 B")),
                         ElTransferItem(QStringLiteral("c"), QStringLiteral("选项 C"))});
    QSignalSpy transferSpy(&transfer, &ElTransfer::valueChanged);
    transfer.setValue({QStringLiteral("b"), QStringLiteral("c")});
    QCOMPARE(transfer.value(), (QStringList{QStringLiteral("b"), QStringLiteral("c")}));
    QCOMPARE(transferSpy.count(), 1);

    ElUpload upload(QStringLiteral(".png,.jpg"));
    QSignalSpy uploadSpy(&upload, &ElUpload::fileAdded);
    upload.addFile(ElUploadFile(QStringLiteral("photo.png"), 2048));
    QCOMPARE(upload.files().size(), 1);
    QCOMPARE(uploadSpy.count(), 1);
    upload.removeFile(QStringLiteral("photo.png"));
    QVERIFY(upload.files().isEmpty());
    upload.setMultiple(true);
    QVERIFY(upload.isMultiple());

    QMimeData dropMime;
    dropMime.setUrls({QUrl::fromLocalFile(QStringLiteral("C:/tmp/a.png")),
                      QUrl::fromLocalFile(QStringLiteral("C:/tmp/b.txt")),
                      QUrl::fromLocalFile(QStringLiteral("C:/tmp/c.jpg"))});
    upload.show();
    QCoreApplication::processEvents();
    QDragEnterEvent dragEnter(QPoint(10, 10), Qt::CopyAction, &dropMime,
                              Qt::LeftButton, Qt::NoModifier);
    QCoreApplication::sendEvent(&upload, &dragEnter);
    QDropEvent dropEvent(QPointF(10, 10), Qt::CopyAction, &dropMime,
                         Qt::LeftButton, Qt::NoModifier);
    QCoreApplication::sendEvent(&upload, &dropEvent);
    QCOMPARE(upload.files().size(), 2);
    QCOMPARE(upload.files().at(0).name, QStringLiteral("a.png"));
    QCOMPARE(upload.files().at(1).name, QStringLiteral("c.jpg"));

    upload.setMultiple(false);
    upload.removeFile(QStringLiteral("a.png"));
    upload.removeFile(QStringLiteral("c.jpg"));
    QDragEnterEvent singleDragEnter(QPoint(10, 10), Qt::CopyAction, &dropMime,
                                    Qt::LeftButton, Qt::NoModifier);
    QCoreApplication::sendEvent(&upload, &singleDragEnter);
    QDropEvent singleDrop(QPointF(10, 10), Qt::CopyAction, &dropMime,
                          Qt::LeftButton, Qt::NoModifier);
    QCoreApplication::sendEvent(&upload, &singleDrop);
    QCOMPARE(upload.files().size(), 1);
    QCOMPARE(upload.files().at(0).name, QStringLiteral("a.png"));
}

void TestBehavior::dateTimeBehaviours() {
    ElDatePicker datePicker(QDate(2026, 12, 30));
    QSignalSpy dateSpy(&datePicker, &ElDatePicker::dateChanged);
    datePicker.setDate(QDate(2026, 1, 15));
    QCOMPARE(datePicker.date(), QDate(2026, 1, 15));
    QCOMPARE(datePicker.valueText(), QStringLiteral("2026-01-15"));
    QCOMPARE(dateSpy.count(), 1);
    datePicker.setValueText(QStringLiteral("2026-02-01"));
    QCOMPARE(datePicker.date(), QDate(2026, 2, 1));
    datePicker.setPickerType(ElDatePickerType::Month);
    QCOMPARE(datePicker.pickerType(), ElDatePickerType::Month);
    datePicker.setDate(QDate(2026, 5, 9));
    QCOMPARE(datePicker.valueText(), QStringLiteral("2026-05"));
    datePicker.setValueText(QStringLiteral("2027-03"));
    QCOMPARE(datePicker.date(), QDate(2027, 3, 1));
    datePicker.setPickerType(ElDatePickerType::Year);
    QCOMPARE(datePicker.valueText(), QStringLiteral("2027"));
    datePicker.setValueText(QStringLiteral("2028"));
    QCOMPARE(datePicker.date(), QDate(2028, 1, 1));
    datePicker.setPickerType(ElDatePickerType::Date);
    QCOMPARE(datePicker.valueText(), QStringLiteral("2028-01-01"));
    datePicker.setShortcuts({ElDateShortcut(QStringLiteral("今天"), QDate(2026, 12, 30))});
    QCOMPARE(datePicker.shortcuts().size(), 1);

    ElTimePicker timePicker(QTime(9, 30));
    QSignalSpy timeSpy(&timePicker, &ElTimePicker::timeChanged);
    timePicker.setTime(QTime(14, 45, 20));
    QCOMPARE(timePicker.valueText(), QStringLiteral("14:45"));
    QCOMPARE(timeSpy.count(), 1);
    timePicker.setWithSeconds(true);
    QCOMPARE(timePicker.valueText(), QStringLiteral("14:45:20"));
    timePicker.setValueText(QStringLiteral("08:05:10"));
    QCOMPARE(timePicker.time(), QTime(8, 5, 10));
    timePicker.resize(200, 32);
    timePicker.show();
    QEvent enterEvent(QEvent::Enter);
    QCoreApplication::sendEvent(&timePicker, &enterEvent);
    timePicker.grab();
    QSignalSpy clearTimeSpy(&timePicker, &ElTimePicker::cleared);
    const double tpBox = timePicker.tokenNumber(QStringLiteral("ElTimePickerClearBoxSize"));
    const double tpCx = timePicker.width()
        - timePicker.tokenThickness(QStringLiteral("ElTimePickerPaddingDefault")).right
        - timePicker.tokenNumber(QStringLiteral("ElTimePickerIconSize"))
        - timePicker.tokenThickness(QStringLiteral("ElTimePickerIconGap")).left
        - tpBox + tpBox / 2.0;
    QTest::mouseClick(&timePicker, Qt::LeftButton, {}, QPoint(qRound(tpCx), 16));
    QCOMPARE(clearTimeSpy.count(), 1);
    QVERIFY(!timePicker.time().isValid());
    timePicker.hide();

    ElTimeSelect timeSelect(QStringLiteral("09:00"));
    QSignalSpy selectSpy(&timeSelect, &ElTimeSelect::valueChanged);
    timeSelect.setValue(QStringLiteral("10:30"));
    QCOMPARE(timeSelect.value(), QStringLiteral("10:30"));
    QCOMPARE(selectSpy.count(), 1);
    timeSelect.setOptions({QStringLiteral("09:00"), QStringLiteral("10:30")});
    QCOMPARE(timeSelect.options().size(), 2);
    timeSelect.resize(200, 32);
    timeSelect.show();
    QCoreApplication::sendEvent(&timeSelect, &enterEvent);
    timeSelect.grab();
    selectSpy.clear();
    const double tsBox = timeSelect.tokenNumber(QStringLiteral("ElTimeSelectClearBoxSize"));
    const double tsCx = timeSelect.width()
        - timeSelect.tokenThickness(QStringLiteral("ElTimeSelectPaddingDefault")).right
        - timeSelect.tokenNumber(QStringLiteral("ElTimeSelectIconSize"))
        - timeSelect.tokenThickness(QStringLiteral("ElTimeSelectIconGap")).left
        - tsBox + tsBox / 2.0;
    QTest::mouseClick(&timeSelect, Qt::LeftButton, {}, QPoint(qRound(tsCx), 16));
    QCOMPARE(selectSpy.count(), 1);
    QVERIFY(timeSelect.value().isEmpty());
    timeSelect.hide();

    ElCalendar calendar(QDate(2026, 12, 30));
    QSignalSpy selectedSpy(&calendar, &ElCalendar::dateSelected);
    calendar.setSelectedDate(QDate(2026, 12, 31));
    QCOMPARE(calendar.selectedDate(), QDate(2026, 12, 31));
    QCOMPARE(selectedSpy.count(), 1);
    QSignalSpy monthSpy(&calendar, &ElCalendar::monthChanged);
    calendar.setMonth(2027, 1);
    QCOMPARE(calendar.currentDate().year(), 2027);
    QCOMPARE(calendar.currentDate().month(), 1);
    QCOMPARE(monthSpy.count(), 1);
}

void TestBehavior::tableAndTreeInteractions() {
    ElTable table;
    table.setColumns({ElTableColumn(QStringLiteral("姓名"), QStringLiteral("name"), -1, true),
                      ElTableColumn(QStringLiteral("年龄"), QStringLiteral("age"), 100)});
    table.setRows({ElTableRow({QStringLiteral("Charlie"), QStringLiteral("35")}),
                   ElTableRow({QStringLiteral("Alice"), QStringLiteral("28")}),
                   ElTableRow({QStringLiteral("Bob"), QStringLiteral("41")})});
    table.resize(520, 260);
    QSignalSpy sortSpy(&table, &ElTable::sortChanged);
    const double headerH = table.tokenNumber(QStringLiteral("ElTableHeaderHeight"));
    QTest::mouseClick(&table, Qt::LeftButton, {}, QPoint(20, qRound(headerH / 2.0)));
    QCOMPARE(sortSpy.count(), 1);
    QCOMPARE(table.rows().at(0).cells.at(0), QStringLiteral("Alice"));
    QTest::mouseClick(&table, Qt::LeftButton, {}, QPoint(20, qRound(headerH / 2.0)));
    QCOMPARE(sortSpy.count(), 2);
    QCOMPARE(table.rows().at(0).cells.at(0), QStringLiteral("Charlie"));

    QSignalSpy rowSpy(&table, &ElTable::rowClicked);
    const double rowH = table.tokenNumber(QStringLiteral("ElTableRowHeight") + table.sizeVariant());
    QTest::mouseClick(&table, Qt::LeftButton, {}, QPoint(50, qRound(headerH + rowH / 2.0)));
    QCOMPARE(rowSpy.count(), 1);
    QCOMPARE(table.currentRow(), 0);
    table.setCurrentRow(1);
    QCOMPARE(table.currentRow(), 1);

    ElTable scrollTable;
    scrollTable.setColumns({ElTableColumn(QStringLiteral("值"), QStringLiteral("v"))});
    QList<ElTableRow> manyRows;
    for (int i = 0; i < 30; ++i) {
        manyRows.append(ElTableRow({QString::number(i)}));
    }
    scrollTable.setRows(manyRows);
    scrollTable.resize(300, 160);
    const double tableRowH = scrollTable.tokenNumber(QStringLiteral("ElTableRowHeight")
                                                     + scrollTable.sizeVariant());
    scrollTable.setScrollOffset(tableRowH * 5.0);
    QCOMPARE(scrollTable.scrollOffset(), tableRowH * 5.0);
    scrollTable.setScrollOffset(1e9);
    QVERIFY(scrollTable.scrollOffset() > 0.0);
    scrollTable.setScrollOffset(0.0);
    QCOMPARE(scrollTable.scrollOffset(), 0.0);
    QWheelEvent tableWheel(QPointF(30, 100), QPointF(30, 100), QPoint(),
                           QPoint(0, -120), Qt::NoButton, Qt::NoModifier,
                           Qt::NoScrollPhase, false);
    QCoreApplication::sendEvent(&scrollTable, &tableWheel);
    QVERIFY(scrollTable.scrollOffset() > 0.0);

    ElTree scrollTree;
    ElTreeNode scrollRoot(QStringLiteral("根"), QStringLiteral("sroot"));
    for (int i = 0; i < 20; ++i) {
        scrollRoot.children.append(ElTreeNode(QStringLiteral("子%1").arg(i),
                                              QStringLiteral("s%1").arg(i)));
    }
    scrollRoot.expanded = true;
    scrollTree.setNodes({scrollRoot});
    scrollTree.resize(260, 140);
    const double treeRowH = scrollTree.tokenNumber(QStringLiteral("ElTreeNodeHeight")
                                                   + scrollTree.sizeVariant());
    scrollTree.setScrollOffset(treeRowH * 4.0);
    QCOMPARE(scrollTree.scrollOffset(), treeRowH * 4.0);
    QWheelEvent treeWheel(QPointF(30, 80), QPointF(30, 80), QPoint(),
                          QPoint(0, -120), Qt::NoButton, Qt::NoModifier,
                          Qt::NoScrollPhase, false);
    QCoreApplication::sendEvent(&scrollTree, &treeWheel);
    QVERIFY(scrollTree.scrollOffset() > treeRowH * 4.0);

    ElTree tree;
    ElTreeNode root(QStringLiteral("根"), QStringLiteral("root"));
    root.children = {ElTreeNode(QStringLiteral("子一"), QStringLiteral("c1")),
                     ElTreeNode(QStringLiteral("子二"), QStringLiteral("c2"))};
    tree.setNodes({root});
    tree.setShowCheckbox(true);
    tree.setCheckedKeys({QStringLiteral("c1"), QStringLiteral("c2")});
    QVERIFY(tree.checkedKeys().contains(QStringLiteral("c1")));
    QVERIFY(tree.checkedKeys().contains(QStringLiteral("c2")));
    QVERIFY(!tree.checkedKeys().contains(QStringLiteral("root")));

    ElDescriptions descriptions(2);
    descriptions.addItem(QStringLiteral("名称"), QStringLiteral("ElPlus"));
    descriptions.addItem(QStringLiteral("语言"), QStringLiteral("C++"), 1);
    QCOMPARE(descriptions.items().size(), 2);
    descriptions.setColumns(3);
    QCOMPARE(descriptions.columns(), 3);

    ElTimeline timeline;
    timeline.addItem(QStringLiteral("创建"));
    timeline.addItem(ElTimelineItem(QStringLiteral("发布"), QStringLiteral("2026-12-30"), true));
    QCOMPARE(timeline.items().size(), 2);
    QVERIFY(timeline.items().at(1).success);

    ElImage image;
    image.setAlt(QStringLiteral("示意图"));
    image.setSrc(QStringLiteral(":/no-such-image.png"));
    image.setFit(ElImageFit::Contain);
    QCOMPARE(image.alt(), QStringLiteral("示意图"));
    QCOMPARE(image.fit(), ElImageFit::Contain);

    ElTableV2 tableV2;
    tableV2.setData({{QStringLiteral("A"), QStringLiteral("1")},
                     {QStringLiteral("B"), QStringLiteral("2")}});
    QCOMPARE(tableV2.rows().size(), 2);
    tableV2.resize(280, 160);
    QSignalSpy v2RowSpy(&tableV2, &ElTable::rowClicked);
    const double v2HeaderH = tableV2.tokenNumber(QStringLiteral("ElTableHeaderHeight"));
    const double v2RowH = tableV2.tokenNumber(QStringLiteral("ElTableRowHeight") + tableV2.sizeVariant());
    QTest::mouseClick(&tableV2, Qt::LeftButton, {}, QPoint(30, qRound(v2HeaderH + v2RowH / 2.0)));
    QCOMPARE(v2RowSpy.count(), 1);
    QCOMPARE(tableV2.currentRow(), 0);

    ElTreeV2 treeV2;
    ElTreeNode v2Root(QStringLiteral("根"), QStringLiteral("vroot"));
    v2Root.expanded = true;
    v2Root.children = {ElTreeNode(QStringLiteral("子"), QStringLiteral("vchild"))};
    treeV2.setNodes({v2Root});
    QCOMPARE(treeV2.nodes().size(), 1);
    treeV2.setShowCheckbox(true);
    treeV2.setCheckedKeys({QStringLiteral("vchild")});
    QVERIFY(treeV2.checkedKeys().contains(QStringLiteral("vchild")));
    treeV2.resize(280, 160);
    QSignalSpy v2NodeSpy(&treeV2, &ElTree::nodeClicked);
    const double v2TreeRowH = treeV2.tokenNumber(QStringLiteral("ElTreeNodeHeight") + treeV2.sizeVariant());
    QTest::mouseClick(&treeV2, Qt::LeftButton, {}, QPoint(120, qRound(v2TreeRowH * 1.5)));
    QCOMPARE(v2NodeSpy.count(), 1);
    QCOMPARE(v2NodeSpy.at(0).at(0).toString(), QStringLiteral("vchild"));
}

void TestBehavior::listAndCarouselInteractions() {
    ElListBox list({QStringLiteral("Alpha"), QStringLiteral("Beta"), QStringLiteral("Gamma")});
    list.resize(220, 160);
    QSignalSpy clickSpy(&list, &ElListBox::itemClicked);
    QSignalSpy selectSpy(&list, &ElListBox::selectionChanged);
    QTest::mouseClick(&list, Qt::LeftButton, {}, QPoint(20, 12));
    QCOMPARE(clickSpy.count(), 1);
    QCOMPARE(selectSpy.count(), 1);
    QCOMPARE(list.currentIndex(), 0);
    QCOMPARE(list.value(), QStringList{QStringLiteral("Alpha")});
    list.setMultiple(true);
    list.setValue({QStringLiteral("Beta"), QStringLiteral("Gamma")});
    QCOMPARE(list.value().size(), 2);

    ElCarousel carousel;
    QCOMPARE(carousel.addItem(QStringLiteral("第一屏")), 0);
    QCOMPARE(carousel.addItem(QStringLiteral("第二屏")), 1);
    QCOMPARE(carousel.addItem(QStringLiteral("第三屏")), 2);
    QCOMPARE(carousel.count(), 3);
    QSignalSpy carouselSpy(&carousel, &ElCarousel::indexChanged);
    carousel.setCurrentIndex(2);
    QCOMPARE(carousel.currentIndex(), 2);
    QCOMPARE(carouselSpy.count(), 1);
    carousel.setCurrentIndex(3);
    QCOMPARE(carousel.currentIndex(), 0);
    carousel.setAutoplay(false);
    QVERIFY(!carousel.autoplay());
}

void TestBehavior::feedbackDialogAndMessageBox() {
    ElDialog dialog(QStringLiteral("编辑笔记"));
    dialog.setDialogWidth(360);
    dialog.setContentWidget(new ElText(QStringLiteral("对话框内容")));
    dialog.resize(900, 600);
    QSignalSpy openedSpy(&dialog, &ElDialog::opened);
    QSignalSpy closedSpy(&dialog, &ElOverlay::closed);
    dialog.open();
    QVERIFY(dialog.isOpen());
    QCOMPARE(openedSpy.count(), 1);
    QVERIFY(ElOverlayManager::instance().activeOverlays().contains(&dialog));
    dialog.closeOverlay();
    QVERIFY(!dialog.isOpen());
    QCOMPARE(closedSpy.count(), 1);

    ElDrawer drawer(QStringLiteral("详情"));
    drawer.setDirection(ElDrawerDirection::Right);
    drawer.setDrawerSize(300);
    QSignalSpy drawerOpened(&drawer, &ElDrawer::opened);
    drawer.open();
    QVERIFY(drawer.isOpen());
    QCOMPARE(drawerOpened.count(), 1);
    drawer.closeOverlay();
    QVERIFY(!drawer.isOpen());

    ElMessageBox box(QStringLiteral("确认删除"), QStringLiteral("删除后不可恢复"),
                     ElMessageType::Warning);
    box.setShowInput(true);
    box.setInputPlaceholder(QStringLiteral("输入原因"));
    box.setInputValue(QStringLiteral("清理回收站"));
    box.open();
    QVERIFY(box.isOpen());
    QSignalSpy confirmedSpy(&box, &ElMessageBox::confirmed);
    QSignalSpy cancelledSpy(&box, &ElMessageBox::cancelled);
    box.confirm();
    QCOMPARE(confirmedSpy.count(), 1);
    QCOMPARE(confirmedSpy.at(0).at(0).toString(), QStringLiteral("清理回收站"));
    QVERIFY(!box.isOpen());
    box.open();
    box.cancel();
    QCOMPARE(cancelledSpy.count(), 1);
    QVERIFY(!box.isOpen());
}

void TestBehavior::feedbackMessageNotificationLoading() {
    ElMessage message(QStringLiteral("保存成功"), ElMessageType::Success, 0);
    QSignalSpy clickSpy(&message, &ElMessage::clicked);
    message.open();
    QVERIFY(message.isOpen());
    message.clicked();
    QCOMPARE(clickSpy.count(), 1);
    ElMessage::closeAll();
    QVERIFY(!message.isOpen());

    ElNotification note(QStringLiteral("提示"), QStringLiteral("后台任务已完成"),
                        ElMessageType::Info, 0);
    note.setPosition(ElNotificationPosition::TopRight);
    note.open();
    QVERIFY(note.isOpen());
    note.setMessage(QStringLiteral("已更新"));
    QCOMPARE(note.message(), QStringLiteral("已更新"));
    ElNotification::closeAll();
    QVERIFY(!note.isOpen());

    QWidget target;
    target.resize(240, 160);
    ElLoading* loading = ElLoading::showFor(&target, QStringLiteral("加载中"));
    QVERIFY(loading != nullptr);
    QVERIFY(loading->isOpen());
    QCOMPARE(loading->target(), &target);
    ElLoading::hideFor(&target);
    QVERIFY(!loading->isOpen());
}

void TestBehavior::chartsBehaviours() {
    ElChart chart;
    chart.setChartType(QStringLiteral("Line"));
    chart.setTitle(QStringLiteral("访问量"));
    chart.setCategories({QStringLiteral("周一"), QStringLiteral("周二")});
    chart.setSeries({ElChartSeries(QStringLiteral("Web"), {12, 18}),
                     ElChartSeries(QStringLiteral("App"), {8, 15})});
    QCOMPARE(chart.series().size(), 2);
    QCOMPARE(chart.categories().size(), 2);
    chart.addSeries(QStringLiteral("Mini"), {3, 5});
    QCOMPARE(chart.series().size(), 3);
    chart.setStack(true);
    QVERIFY(chart.stack());
    chart.resize(480, 280);

    ElPieChart pie;
    pie.setDonut(true);
    pie.setInnerRatio(0.6);
    pie.setCenterText(QStringLiteral("总计"));
    pie.setData({ElPieSlice(QStringLiteral("A"), 60), ElPieSlice(QStringLiteral("B"), 40)});
    QCOMPARE(pie.data().size(), 2);
    QCOMPARE(pie.centerText(), QStringLiteral("总计"));
    pie.addSlice(QStringLiteral("C"), 10);
    QCOMPARE(pie.data().size(), 3);
    pie.resize(320, 240);

    ElRadarChart radar;
    radar.setIndicators({QStringLiteral("性能"), QStringLiteral("易用"), QStringLiteral("体积")});
    radar.setSeries({ElRadarSeries(QStringLiteral("旧版"), {80, 60, 70}),
                     ElRadarSeries(QStringLiteral("新版"), {90, 85, 75})});
    QCOMPARE(radar.indicators().size(), 3);
    QCOMPARE(radar.series().size(), 2);
    radar.setLevels(4);
    QCOMPARE(radar.levels(), 4);

    ElGauge gauge(72, 100);
    gauge.setTitle(QStringLiteral("CPU"));
    gauge.setUnit(QStringLiteral("%"));
    gauge.setWarnValue(80);
    gauge.setValue(120);
    QCOMPARE(gauge.value(), 100.0);
    QCOMPARE(gauge.unit(), QStringLiteral("%"));

    ElBattery battery(75);
    battery.setCharging(true);
    battery.setWarnThreshold(15);
    QCOMPARE(battery.level(), 75.0);
    QVERIFY(battery.charging());

    ElSignal signal(4);
    signal.setLevel(8);
    QCOMPARE(signal.level(), 5);

    ElLedLabel led(QStringLiteral("运行中"), true);
    led.setLedColor(QStringLiteral("Success"));
    led.setOn(false);
    QVERIFY(!led.isOn());
    QCOMPARE(led.ledColor(), QStringLiteral("Success"));
}

void TestBehavior::markdownAndRichText() {
    ElMarkdown markdown(QStringLiteral("# 标题\n\n你好 **ElPlus**\n\n- 第一项\n- 第二项"));
    const QString html = markdown.exportHtml();
    QVERIFY(html.contains(QStringLiteral("标题")));
    QVERIFY(html.contains(QStringLiteral("ElPlus")));
    QVERIFY(html.contains(QStringLiteral("font-weight:600")));
    markdown.appendText(QStringLiteral("\n\n追加段落"));
    QVERIFY(markdown.text().contains(QStringLiteral("追加段落")));
    markdown.setStreaming(true);
    QVERIFY(markdown.streaming());
    markdown.copyMarkdown();
    QSignalSpy copiedSpy(&markdown, &ElMarkdown::copied);
    markdown.copyMarkdown();
    QCOMPARE(copiedSpy.count(), 1);
    markdown.clear();
    QVERIFY(markdown.text().isEmpty());

    // 代码块语法高亮：语言归一化 / 自动探测 / Token 化 / ElMarkdown 预览 HTML。
    QCOMPARE(elSyntaxNormalizeLanguage(QStringLiteral("hpp")), QStringLiteral("cpp"));
    QCOMPARE(elSyntaxNormalizeLanguage(QStringLiteral("py")), QStringLiteral("python"));
    QCOMPARE(elSyntaxDetectLanguage(QStringLiteral("#include <vector>\nint main() {}")),
             QStringLiteral("cpp"));
    const QList<ElSyntaxToken> pyTokens = elSyntaxTokenizeLine(QStringLiteral("def run(x): # 注释"),
                                                               QStringLiteral("python"));
    QVERIFY(pyTokens.size() >= 2);
    QCOMPARE(pyTokens.first().kind, ElSyntaxKind::Keyword);
    QCOMPARE(pyTokens.first().start, 0);
    QCOMPARE(pyTokens.first().length, 3);
    bool hasPythonComment = false;
    for (const ElSyntaxToken& token : pyTokens) {
        if (token.kind == ElSyntaxKind::Comment) hasPythonComment = true;
    }
    QVERIFY(hasPythonComment);
    ElMarkdown codeMarkdown(QStringLiteral("```cpp\nint main() {\n  // 注释\n  return 0;\n}\n```"));
    const QString codeHtml = codeMarkdown.exportHtml();
    QVERIFY(codeHtml.contains(QStringLiteral("Consolas")));
    QVERIFY(codeHtml.contains(QStringLiteral("font-weight:600")));
    QVERIFY(codeHtml.contains(QStringLiteral("font-style:italic")));
    QVERIFY(codeHtml.contains(QStringLiteral("color:")));
    QVERIFY(codeHtml.contains(QStringLiteral("cpp")));

    ElRichText rich(QStringLiteral("初始文本"));
    QCOMPARE(rich.text(), QStringLiteral("初始文本"));
    rich.setText(QStringLiteral("修改后的文本"));
    QCOMPARE(rich.text(), QStringLiteral("修改后的文本"));
    QVERIFY(rich.html().contains(QStringLiteral("修改后的文本")));
    rich.setHtml(QStringLiteral("<p><b>加粗</b></p>"));
    QVERIFY(rich.html().contains(QStringLiteral("加粗")));
    rich.editor()->selectAll();
    rich.setBold(true);
    QVERIFY(rich.isBoldActive());
    rich.setItalic(true);
    QVERIFY(rich.isItalicActive());
    rich.setUnderline(true);
    QVERIFY(rich.isUnderlineActive());
    rich.clearFormat();
    rich.setAlignment(Qt::AlignCenter);
    rich.setPlaceholder(QStringLiteral("写点什么"));
    QCOMPARE(rich.placeholder(), QStringLiteral("写点什么"));
    rich.clear();
    QVERIFY(rich.text().isEmpty());
}

void TestBehavior::richTextCodeHighlightAndImages() {
    ElRichText rich;
    rich.resize(520, 320);
    QTextEdit* editor = rich.editor();
    QVERIFY(editor != nullptr);
    QVERIFY(rich.codeHighlightEnabled());
    editor->setPlainText(QStringLiteral("int main() {\n  // 注释\n  return 0;\n}"));
    QTextCursor select(editor->document());
    select.select(QTextCursor::Document);
    QTextCharFormat codeFormat;
    codeFormat.setFontFamilies({QStringLiteral("Consolas"), QStringLiteral("Courier New")});
    select.mergeCharFormat(codeFormat);
    rich.refreshCodeHighlight();
    QCoreApplication::processEvents();

    auto blockHasForeground = [editor](int blockNumber) {
        const QTextBlock block = editor->document()->findBlockByNumber(blockNumber);
        for (const QTextLayout::FormatRange& range : block.layout()->formats()) {
            if (range.format.foreground().style() != Qt::NoBrush) return true;
        }
        return false;
    };
    auto blockHasItalic = [editor](int blockNumber) {
        const QTextBlock block = editor->document()->findBlockByNumber(blockNumber);
        for (const QTextLayout::FormatRange& range : block.layout()->formats()) {
            if (range.format.fontItalic()) return true;
        }
        return false;
    };
    QVERIFY(blockHasForeground(0));
    QVERIFY(blockHasItalic(1));

    // 关闭代码高亮后不再叠加语法格式，重新开启恢复。
    rich.setCodeHighlightEnabled(false);
    QCoreApplication::processEvents();
    QVERIFY(!blockHasForeground(0));
    rich.setCodeHighlightEnabled(true);
    QCoreApplication::processEvents();
    QVERIFY(blockHasForeground(0));

    // 相对路径图片：设置基准目录后解析并注册 QTextDocument 图片资源。
    QTemporaryDir dir;
    QVERIFY(dir.isValid());
    QImage image(32, 24, QImage::Format_ARGB32);
    image.fill(QColor(64, 128, 192));
    QVERIFY(image.save(QDir(dir.path()).filePath(QStringLiteral("pic.png"))));
    rich.setBaseDirectory(dir.path());
    QCOMPARE(rich.baseDirectory(), dir.path());
    rich.setHtml(QStringLiteral("<p><img src=\"pic.png\" /></p>"));
    const QVariant resource = editor->document()->resource(QTextDocument::ImageResource,
                                                          QUrl(QStringLiteral("pic.png")));
    QVERIFY(resource.canConvert<QImage>());
    QVERIFY(!resource.value<QImage>().isNull());
    QCOMPARE(resource.value<QImage>().size(), QSize(32, 24));

    // 再次 setHtml 时仍按当前基准目录自动重新解析图片。
    rich.setHtml(QStringLiteral("<p><img src=\"pic.png\" /></p><p>更新</p>"));
    const QVariant resourceAfter = editor->document()->resource(QTextDocument::ImageResource,
                                                               QUrl(QStringLiteral("pic.png")));
    QVERIFY(!resourceAfter.value<QImage>().isNull());
    rich.setBaseDirectory(QString());
    QVERIFY(rich.baseDirectory().isEmpty());
}

void TestBehavior::imageCropperTerminalAndWatermark() {
    ElImageCropper cropper;
    QImage source(200, 120, QImage::Format_ARGB32);
    source.fill(QColor(80, 160, 240));
    QVERIFY(cropper.setImage(source));
    QVERIFY(cropper.hasImage());
    cropper.resize(420, 280);
    cropper.setOutputWidth(80);
    cropper.setOutputHeight(60);
    QImage cropped = cropper.croppedImage();
    QVERIFY(!cropped.isNull());
    QCOMPARE(cropped.width(), 80);
    QCOMPARE(cropped.height(), 60);
    cropper.setAspectRatio(1.0);
    QVERIFY(cropper.cropRect().width() > 0);
    cropper.zoomIn();
    QVERIFY(cropper.zoom() > 1.0);
    cropper.reset();
    QCOMPARE(cropper.zoom(), 1.0);
    cropper.clear();
    QVERIFY(!cropper.hasImage());

    ElTerminalView terminal(QStringLiteral("终端"));
    terminal.appendLine(QStringLiteral("$ elplus --version"), QStringLiteral("input"));
    terminal.appendLine(QStringLiteral("1.0.0"), QStringLiteral("stdout"));
    terminal.appendLine(QStringLiteral("warn"), QStringLiteral("stderr"));
    QCOMPARE(terminal.lines().size(), 3);
    QVERIFY(terminal.text().contains(QStringLiteral("1.0.0")));
    terminal.clear();
    QVERIFY(terminal.lines().isEmpty());

    ElWatermark watermark(QStringLiteral("内部资料"));
    watermark.setFontSize(18);
    watermark.setRotate(-20);
    watermark.setGapX(120);
    watermark.setGapY(90);
    watermark.setOpacity(0.3);
    watermark.setContent(new ElText(QStringLiteral("正文")));
    QCOMPARE(watermark.watermarkText(), QStringLiteral("内部资料"));
    QCOMPARE(watermark.opacity(), 0.3);
    QVERIFY(watermark.content() != nullptr);
}

void TestBehavior::tourWizardAndCommandPalette() {
    QWidget host;
    host.resize(640, 400);
    QWidget target1;
    target1.setParent(&host);
    target1.setGeometry(20, 20, 80, 30);
    QWidget target2;
    target2.setParent(&host);
    target2.setGeometry(120, 20, 80, 30);
    ElTour tour;
    tour.addStep(&target1, QStringLiteral("第一步"), QStringLiteral("说明一"));
    tour.addStep(&target2, QStringLiteral("第二步"));
    QCOMPARE(tour.stepCount(), 2);
    QSignalSpy stepSpy(&tour, &ElTour::stepChanged);
    QSignalSpy stopSpy(&tour, &ElTour::stopped);
    tour.start(&host);
    QVERIFY(tour.isActive());
    QCOMPARE(tour.current(), 0);
    tour.next();
    QCOMPARE(tour.current(), 1);
    tour.prev();
    QCOMPARE(tour.current(), 0);
    tour.stop();
    QVERIFY(!tour.isActive());
    QVERIFY(stepSpy.count() >= 2);
    QCOMPARE(stopSpy.count(), 1);

    ElWizard wizard;
    wizard.resize(600, 400);
    wizard.addStep(QStringLiteral("基础"), new ElText(QStringLiteral("第一步")), QStringLiteral("填写基础信息"));
    wizard.addStep(QStringLiteral("确认"));
    wizard.addStep(QStringLiteral("完成"));
    QCOMPARE(wizard.stepCount(), 3);
    QSignalSpy wizardSpy(&wizard, &ElWizard::currentChanged);
    QSignalSpy finishSpy(&wizard, &ElWizard::finished);
    wizard.next();
    QCOMPARE(wizard.current(), 1);
    wizard.next();
    QCOMPARE(wizard.current(), 2);
    wizard.next();
    QCOMPARE(finishSpy.count(), 1);
    wizard.prev();
    QCOMPARE(wizard.current(), 1);
    QCOMPARE(wizardSpy.count(), 3);
    wizard.setCurrent(99);
    QCOMPARE(wizard.current(), 2);

    ElCommandPalette palette;
    QCOMPARE(palette.addCommand(QStringLiteral("打开文件"), QStringLiteral("Ctrl+O"), QStringLiteral("文件")), 0);
    QCOMPARE(palette.addCommand(QStringLiteral("切换主题"), QStringLiteral("Ctrl+T"), QStringLiteral("视图")), 1);
    QCOMPARE(palette.items().size(), 2);
    palette.setFilterText(QStringLiteral("主题"));
    QCOMPARE(palette.visibleCommands().size(), 1);
    QCOMPARE(palette.visibleCommands().first().title, QStringLiteral("切换主题"));
    palette.setFilterText(QString());
    QCOMPARE(palette.visibleCommands().size(), 2);
    palette.resize(800, 600);
    palette.open();
    QVERIFY(palette.isOpen());
    palette.closePalette();
    QVERIFY(!palette.isOpen());
}

void TestBehavior::aiChatAndComposer() {
    ElChatStream stream;
    QSignalSpy addedSpy(&stream, &ElChatStream::messageAdded);
    QSignalSpy changeSpy(&stream, &ElChatStream::changed);
    QCOMPARE(stream.addMessage(QStringLiteral("user"), QStringLiteral("你好")), 0);
    QCOMPARE(stream.messageCount(), 1);
    QVERIFY(!stream.messages().at(0).streaming);
    stream.addMessage(QStringLiteral("assistant"), QStringLiteral("正在"), QString(), QString(), true);
    QCOMPARE(stream.appendChunk(QStringLiteral("回答")), 1);
    QCOMPARE(stream.messages().at(1).content, QStringLiteral("正在回答"));
    QCOMPARE(addedSpy.count(), 2);
    QVERIFY(changeSpy.count() >= 1);
    stream.finishStreaming();
    QVERIFY(!stream.messages().at(1).streaming);
    stream.clear();
    QCOMPARE(stream.messageCount(), 0);

    ElPromptComposer composer(QStringLiteral("输入问题"));
    composer.setModels({QStringLiteral("el-plus-1"), QStringLiteral("el-plus-2")});
    composer.setModel(QStringLiteral("el-plus-2"));
    QCOMPARE(composer.model(), QStringLiteral("el-plus-2"));
    composer.setText(QStringLiteral("解释一下 Qt 信号槽"));
    QCOMPARE(composer.text(), QStringLiteral("解释一下 Qt 信号槽"));
    QSignalSpy submitSpy(&composer, &ElPromptComposer::submitted);
    QTest::keyClick(composer.editor(), Qt::Key_Return);
    QCOMPARE(submitSpy.count(), 1);
    QCOMPARE(submitSpy.at(0).at(0).toString(), QStringLiteral("解释一下 Qt 信号槽"));
    composer.setLoading(true);
    QTest::keyClick(composer.editor(), Qt::Key_Return);
    QCOMPARE(submitSpy.count(), 1);
    composer.setDisabled(true);
    QVERIFY(composer.isDisabled());

    ElReasoningTrace trace(QStringLiteral("推理过程"));
    trace.setStreaming(true);
    trace.addStep(QStringLiteral("分析需求"), QStringLiteral("拆解子任务"));
    trace.addStep(QStringLiteral("检索资料"));
    QCOMPARE(trace.steps().size(), 2);
    QCOMPARE(trace.steps().at(0).status, QStringLiteral("running"));
    QSignalSpy toggleSpy(&trace, &ElReasoningTrace::toggled);
    QVERIFY(trace.isExpanded());
    trace.toggle();
    QVERIFY(!trace.isExpanded());
    trace.toggle();
    QVERIFY(trace.isExpanded());
    QCOMPARE(toggleSpy.count(), 2);
    trace.setStreaming(false);
    trace.clear();
    QVERIFY(trace.steps().isEmpty());

    ElToolCallCard tool(QStringLiteral("search_docs"));
    tool.setArguments(QStringLiteral("{\"query\":\"Qt\"}"));
    tool.setResult(QStringLiteral("2 results"), QStringLiteral("Success"));
    tool.setDurationMs(320);
    QCOMPARE(tool.status(), QStringLiteral("Success"));
    QSignalSpy toolSpy(&tool, &ElToolCallCard::toggled);
    QVERIFY(tool.isExpanded());
    tool.toggle();
    QVERIFY(!tool.isExpanded());
    tool.toggle();
    QVERIFY(tool.isExpanded());
    QCOMPARE(toolSpy.count(), 2);

    ElContextMeter meter(750, 1000);
    QCOMPARE(meter.ratio(), 0.75);
    meter.setUsed(1200);
    QCOMPARE(meter.used(), 1200.0);
    QVERIFY(qFuzzyCompare(meter.ratio(), 1.0));
    meter.setRatio(0.4);
    QCOMPARE(meter.used(), 400.0);

    ElSuggestionChips chips(QStringLiteral("试试这些"));
    chips.addSuggestion(QStringLiteral("总结"), QStringLiteral("summarize"));
    chips.setSuggestions({QStringLiteral("翻译"), QStringLiteral("解释")});
    QCOMPARE(chips.suggestions().size(), 2);
    chips.clear();
    QVERIFY(chips.suggestions().isEmpty());

    ElInlineAiToolbar toolbar;
    toolbar.setActions({QStringLiteral("润色"), QStringLiteral("翻译")});
    toolbar.addAction(QStringLiteral("续写"), QStringLiteral("AI"));
    QCOMPARE(toolbar.actions().size(), 3);
    toolbar.resize(toolbar.sizeHint());
    toolbar.show();
    QTest::mouseClick(&toolbar, Qt::LeftButton, {}, QPoint(20, toolbar.height() / 2));
    Q_UNUSED(addedSpy);
}

void TestBehavior::aiCardsAndAgent() {
    ElApprovalCard approval(QStringLiteral("费用报销审批"));
    approval.setDescription(QStringLiteral("出差费用报销"));
    approval.setRequester(QStringLiteral("张三"));
    approval.setAmount(1280.0);
    approval.setDetails({{QStringLiteral("部门"), QStringLiteral("研发部")}});
    QCOMPARE(approval.status(), QStringLiteral("Pending"));
    QSignalSpy approvedSpy(&approval, &ElApprovalCard::approved);
    QSignalSpy rejectedSpy(&approval, &ElApprovalCard::rejected);
    approval.approve();
    QCOMPARE(approval.status(), QStringLiteral("Approved"));
    QCOMPARE(approvedSpy.count(), 1);
    approval.reject();
    QCOMPARE(rejectedSpy.count(), 0);
    approval.setStatus(QStringLiteral("Pending"));
    approval.reject();
    QCOMPARE(approval.status(), QStringLiteral("Rejected"));
    QCOMPARE(rejectedSpy.count(), 1);

    ElAgentPlan plan(QStringLiteral("发布计划"));
    plan.addStep(QStringLiteral("构建"), QStringLiteral("编译全部目标"));
    plan.addStep(QStringLiteral("测试"));
    QCOMPARE(plan.steps().size(), 2);
    QSignalSpy statusSpy(&plan, &ElAgentPlan::statusChanged);
    QVERIFY(plan.updateStatus(0, QStringLiteral("running")));
    QCOMPARE(plan.steps().at(0).status, QStringLiteral("running"));
    QVERIFY(plan.updateStatus(1, QStringLiteral("done")));
    QCOMPARE(statusSpy.count(), 2);
    QVERIFY(!plan.updateStatus(99, QStringLiteral("done")));

    ElAgentTree tree(QStringLiteral("Agent 任务树"));
    tree.setTree({ElAgentNode(QStringLiteral("规划"),
                              QStringLiteral("done"),
                              QString(),
                              120,
                              {ElAgentNode(QStringLiteral("检索资料"), QStringLiteral("running")),
                               ElAgentNode(QStringLiteral("整理结论"), QStringLiteral("pending"))})});
    QCOMPARE(tree.agents().size(), 1);
    tree.expandAll();
    tree.collapseAll();
    QSignalSpy toggleSpy(&tree, &ElAgentTree::toggled);
    tree.togglePath({0});
    QCOMPARE(toggleSpy.count(), 1);
    tree.expandAll();
    tree.show();
    QTest::mouseClick(&tree, Qt::LeftButton, {}, QPoint(30, 20));
    Q_UNUSED(tree.selectedAgent());
    Q_UNUSED(tree.selectedNode());

    ElCitationList citations;
    citations.addCitation(ElCitation(QStringLiteral("Qt 文档"),
                                     QStringLiteral("Signals and Slots"),
                                     QStringLiteral("doc.qt.io"),
                                     QStringLiteral("https://doc.qt.io")));
    QCOMPARE(citations.citations().size(), 1);
    QCOMPARE(citations.citations().first().domain, QStringLiteral("doc.qt.io"));
    citations.clear();
    QVERIFY(citations.citations().isEmpty());
}

void TestBehavior::aiDiffAndArtifacts() {
    ElDiffView diff;
    diff.setDiff({QStringLiteral("alpha"), QStringLiteral("beta")},
                 {QStringLiteral("alpha"), QStringLiteral("gamma")});
    QCOMPARE(diff.addedCount(), 1);
    QCOMPARE(diff.removedCount(), 1);
    QVERIFY(!diff.diffLines().isEmpty());
    diff.setUnified(true);
    QVERIFY(diff.unified());
    diff.setFilename(QStringLiteral("notes.md"));
    QCOMPARE(diff.filename(), QStringLiteral("notes.md"));
    diff.show();

    ElArtifactCard artifact;
    artifact.setArtifact(QStringLiteral("实验报告"), QStringLiteral("report.pdf"),
                         QStringLiteral("pdf"), 204800, QStringLiteral("包含测试结果"));
    artifact.setActions({QStringLiteral("打开"), QStringLiteral("下载")});
    QCOMPARE(artifact.title(), QStringLiteral("实验报告"));
    QCOMPARE(artifact.sizeBytes(), 204800);
    QCOMPARE(artifact.actions().size(), 2);
    artifact.show();
    QTest::mouseClick(&artifact, Qt::LeftButton, {}, QPoint(20, 20));
}

QTEST_MAIN(TestBehavior)
#include "test_behavior.moc"
