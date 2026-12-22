using System.Windows;
using System.Windows.Media;

namespace ElPlus;

/// <summary>
/// 组件级令牌（第三级令牌）的默认定义。
/// <para>命名约定：<c>El{组件}{属性}</c>，模板里一律用 <c>DynamicResource</c> 引用，不写死任何颜色 / 尺寸数字。</para>
/// <para>
/// 默认值优先写成别名（<see cref="ElTokenRef"/>）指向第二级 / 第一级令牌，
/// 例如 <c>ElButtonRadius → ElCornerRadiusBase</c>：全局圆角一改，所有组件跟随；
/// 某个主题也可以直接覆盖 <c>ElButtonRadius</c> 单独改按钮，不影响其它组件。
/// </para>
/// </summary>
public static class ElComponentTokens
{
    /// <summary>全部组件级令牌的默认定义（未展开别名）。</summary>
    public static IReadOnlyDictionary<string, object?> Defaults { get; } = Build();

    private static ElTokenRef Ref(string key) => ElTokenRef.To(key);

    private static Dictionary<string, object?> Build() => new(StringComparer.Ordinal)
    {
        // ── Button ──────────────────────────────────────────────
        ["ElButtonHeightSmall"] = Ref("ElControlHeightSmall"),
        ["ElButtonHeightDefault"] = Ref("ElControlHeightDefault"),
        ["ElButtonHeightLarge"] = Ref("ElControlHeightLarge"),
        ["ElButtonPaddingSmall"] = new Thickness(11, 5, 11, 5),
        ["ElButtonPaddingDefault"] = new Thickness(15, 8, 15, 8),
        ["ElButtonPaddingLarge"] = new Thickness(19, 12, 19, 12),
        ["ElButtonFontSizeSmall"] = Ref("ElFontSizeExtraSmall"),
        ["ElButtonFontSizeDefault"] = Ref("ElFontSizeBase"),
        ["ElButtonFontSizeLarge"] = Ref("ElFontSizeMedium"),
        ["ElButtonIconGap"] = new Thickness(0, 0, 6, 0),
        ["ElButtonFontWeight"] = FontWeights.Medium,
        ["ElButtonRadius"] = Ref("ElCornerRadiusBase"),
        ["ElButtonRadiusRound"] = Ref("ElCornerRadiusRound"),
        ["ElButtonRadiusCircle"] = Ref("ElCornerRadiusCircle"),
        ["ElButtonBorderWidth"] = new Thickness(1),

        // ── Tag ─────────────────────────────────────────────────
        // Element Plus Tag 专属尺寸体系（与控件高度档位无关）：高度 20 / 24 / 32，内边距 8 / 10 / 12 减去 1px 边框
        ["ElTagHeightSmall"] = 20d,
        ["ElTagHeightDefault"] = 24d,
        ["ElTagHeightLarge"] = 32d,
        ["ElTagPaddingSmall"] = new Thickness(7, 0, 7, 0),
        ["ElTagPaddingDefault"] = new Thickness(9, 0, 9, 0),
        ["ElTagPaddingLarge"] = new Thickness(11, 0, 11, 0),
        // 可关闭时右侧内边距 = 关闭图标间距 - 1px 边框
        ["ElTagClosablePaddingSmall"] = new Thickness(7, 0, 3, 0),
        ["ElTagClosablePaddingDefault"] = new Thickness(9, 0, 5, 0),
        ["ElTagClosablePaddingLarge"] = new Thickness(11, 0, 7, 0),
        ["ElTagCloseGapSmall"] = new Thickness(4, 0, 0, 0),
        ["ElTagCloseGapDefault"] = new Thickness(6, 0, 0, 0),
        ["ElTagCloseGapLarge"] = new Thickness(8, 0, 0, 0),
        ["ElTagCloseBoxSizeSmall"] = 12d,
        ["ElTagCloseBoxSizeDefault"] = 14d,
        ["ElTagCloseBoxSizeLarge"] = 16d,
        // 关闭字形大小：Element Plus 图标盒 12 / 14 / 16、字形再减 2px（small 另缩放 0.8，这里取 10 保可读性）
        ["ElTagCloseIconSizeSmall"] = 10d,
        ["ElTagCloseIconSizeDefault"] = 12d,
        ["ElTagCloseIconSizeLarge"] = 14d,
        ["ElTagFontSize"] = Ref("ElFontSizeExtraSmall"),
        ["ElTagRadius"] = Ref("ElCornerRadiusBase"),
        ["ElTagRadiusRound"] = Ref("ElCornerRadiusCircle"),
        ["ElTagBorderWidth"] = new Thickness(1),

        // ── Link ────────────────────────────────────────────────
        // Element Plus Link 的字号档位：12 / 14 / 16，无固定高度（行内文字链接）
        ["ElLinkFontSizeSmall"] = Ref("ElFontSizeExtraSmall"),
        ["ElLinkFontSizeDefault"] = Ref("ElFontSizeBase"),
        ["ElLinkFontSizeLarge"] = Ref("ElFontSizeMedium"),
        ["ElLinkFontWeight"] = FontWeights.Medium,
        ["ElLinkIconGap"] = new Thickness(0, 0, 4, 0),
        ["ElLinkUnderlineHeight"] = 1d,
        // 负下边距让 1px 下划线贴在文字基线下方，而不是被行高底部撑开
        ["ElLinkUnderlineMargin"] = new Thickness(0, 0, 0, -1),

        // ── Input ───────────────────────────────────────────────
        ["ElInputHeightSmall"] = Ref("ElControlHeightSmall"),
        ["ElInputHeightDefault"] = Ref("ElControlHeightDefault"),
        ["ElInputHeightLarge"] = Ref("ElControlHeightLarge"),
        ["ElInputPadding"] = new Thickness(11, 0, 11, 0),
        ["ElInputPaddingSmall"] = new Thickness(7, 0, 7, 0),
        ["ElInputPaddingDefault"] = new Thickness(11, 0, 11, 0),
        ["ElInputPaddingLarge"] = new Thickness(15, 0, 15, 0),
        ["ElInputFontSize"] = Ref("ElFontSizeBase"),
        ["ElInputFontSizeSmall"] = Ref("ElFontSizeExtraSmall"),
        ["ElInputFontSizeDefault"] = Ref("ElFontSizeBase"),
        ["ElInputFontSizeLarge"] = Ref("ElFontSizeMedium"),
        ["ElInputTextAreaMinHeightSmall"] = 48d,
        ["ElInputTextAreaMinHeightDefault"] = 56d,
        ["ElInputTextAreaMinHeightLarge"] = 64d,
        ["ElInputTextAreaPadding"] = new Thickness(11, 6, 11, 6),
        ["ElInputIconSize"] = 14d,
        ["ElInputIconGap"] = new Thickness(6, 0, 6, 0),
        ["ElInputClearBoxSize"] = 16d,
        ["ElInputWordLimitFontSize"] = Ref("ElFontSizeExtraSmall"),
        ["ElInputWordLimitGap"] = new Thickness(8, 0, 0, 0),
        ["ElInputRadius"] = Ref("ElCornerRadiusBase"),
        ["ElInputBorderWidth"] = new Thickness(1),

        // ── Form / FormItem ─────────────────────────────────────
        ["ElFormLabelFontSize"] = Ref("ElFontSizeBase"),
        ["ElFormLabelFontWeight"] = FontWeights.Normal,
        ["ElFormItemMargin"] = new Thickness(0, 0, 0, 18),
        ["ElFormItemLabelMargin"] = new Thickness(0, 0, 12, 0),
        ["ElFormItemTopLabelMargin"] = new Thickness(0, 0, 0, 6),
        ["ElFormItemRequiredGap"] = new Thickness(0, 0, 4, 0),
        ["ElFormItemErrorFontSize"] = Ref("ElFontSizeExtraSmall"),
        ["ElFormItemErrorMargin"] = new Thickness(0, 4, 0, 0),

        // ── InputNumber ─────────────────────────────────────────
        ["ElInputNumberHeightSmall"] = Ref("ElControlHeightSmall"),
        ["ElInputNumberHeightDefault"] = Ref("ElControlHeightDefault"),
        ["ElInputNumberHeightLarge"] = Ref("ElControlHeightLarge"),
        ["ElInputNumberFontSizeSmall"] = Ref("ElFontSizeExtraSmall"),
        ["ElInputNumberFontSizeDefault"] = Ref("ElFontSizeBase"),
        ["ElInputNumberFontSizeLarge"] = Ref("ElFontSizeMedium"),
        ["ElInputNumberPaddingSmall"] = new Thickness(7, 0, 7, 0),
        ["ElInputNumberPaddingDefault"] = new Thickness(11, 0, 11, 0),
        ["ElInputNumberPaddingLarge"] = new Thickness(15, 0, 15, 0),
        ["ElInputNumberRadius"] = Ref("ElCornerRadiusBase"),
        ["ElInputNumberBorderWidth"] = new Thickness(1),
        ["ElInputNumberButtonWidth"] = 24d,
        ["ElInputNumberButtonFontSize"] = 12d,

        // ── Radio / RadioButton ─────────────────────────────────
        ["ElRadioHeightSmall"] = Ref("ElControlHeightSmall"),
        ["ElRadioHeightDefault"] = Ref("ElControlHeightDefault"),
        ["ElRadioHeightLarge"] = Ref("ElControlHeightLarge"),
        ["ElRadioFontSizeSmall"] = Ref("ElFontSizeExtraSmall"),
        ["ElRadioFontSizeDefault"] = Ref("ElFontSizeBase"),
        ["ElRadioFontSizeLarge"] = Ref("ElFontSizeMedium"),
        ["ElRadioSizeSmall"] = 12d,
        ["ElRadioSizeDefault"] = 14d,
        ["ElRadioSizeLarge"] = 16d,
        ["ElRadioGap"] = new Thickness(8, 0, 0, 0),
        ["ElRadioInnerSize"] = 6d,
        ["ElRadioRadius"] = Ref("ElCornerRadiusCircle"),
        ["ElRadioButtonRadius"] = Ref("ElCornerRadiusBase"),
        ["ElRadioBorderWidth"] = new Thickness(1),
        ["ElRadioGroupGap"] = 24d,
        ["ElRadioButtonPaddingSmall"] = new Thickness(11, 5, 11, 5),
        ["ElRadioButtonPaddingDefault"] = new Thickness(15, 8, 15, 8),
        ["ElRadioButtonPaddingLarge"] = new Thickness(19, 12, 19, 12),

        // ── Checkbox / CheckboxButton ───────────────────────────
        ["ElCheckboxHeightSmall"] = Ref("ElControlHeightSmall"),
        ["ElCheckboxHeightDefault"] = Ref("ElControlHeightDefault"),
        ["ElCheckboxHeightLarge"] = Ref("ElControlHeightLarge"),
        ["ElCheckboxFontSizeSmall"] = Ref("ElFontSizeExtraSmall"),
        ["ElCheckboxFontSizeDefault"] = Ref("ElFontSizeBase"),
        ["ElCheckboxFontSizeLarge"] = Ref("ElFontSizeMedium"),
        ["ElCheckboxSizeSmall"] = 12d,
        ["ElCheckboxSizeDefault"] = 14d,
        ["ElCheckboxSizeLarge"] = 16d,
        ["ElCheckboxIconSizeSmall"] = 8d,
        ["ElCheckboxIconSizeDefault"] = 10d,
        ["ElCheckboxIconSizeLarge"] = 12d,
        ["ElCheckboxGap"] = new Thickness(8, 0, 0, 0),
        ["ElCheckboxRadius"] = Ref("ElCornerRadiusSmall"),
        ["ElCheckboxButtonRadius"] = Ref("ElCornerRadiusBase"),
        ["ElCheckboxBorderWidth"] = new Thickness(1),
        ["ElCheckboxGroupGap"] = 24d,
        ["ElCheckboxButtonPaddingSmall"] = new Thickness(11, 5, 11, 5),
        ["ElCheckboxButtonPaddingDefault"] = new Thickness(15, 8, 15, 8),
        ["ElCheckboxButtonPaddingLarge"] = new Thickness(19, 12, 19, 12),

        // ── Switch ──────────────────────────────────────────────
        ["ElSwitchWidthSmall"] = 34d,
        ["ElSwitchWidthDefault"] = 40d,
        ["ElSwitchWidthLarge"] = 46d,
        ["ElSwitchHeightSmall"] = 18d,
        ["ElSwitchHeightDefault"] = 20d,
        ["ElSwitchHeightLarge"] = 22d,
        ["ElSwitchThumbSizeSmall"] = 14d,
        ["ElSwitchThumbSizeDefault"] = 16d,
        ["ElSwitchThumbSizeLarge"] = 18d,
        ["ElSwitchFontSizeSmall"] = Ref("ElFontSizeExtraSmall"),
        ["ElSwitchFontSizeDefault"] = Ref("ElFontSizeBase"),
        ["ElSwitchFontSizeLarge"] = Ref("ElFontSizeMedium"),
        ["ElSwitchRadius"] = Ref("ElCornerRadiusCircle"),
        ["ElSwitchThumbMargin"] = new Thickness(2),
        ["ElSwitchTextGap"] = new Thickness(8, 0, 0, 0),
        ["ElSwitchTextGapLeft"] = new Thickness(0, 0, 8, 0),

        // ── Select ──────────────────────────────────────────────
        ["ElSelectHeightSmall"] = Ref("ElControlHeightSmall"),
        ["ElSelectHeightDefault"] = Ref("ElControlHeightDefault"),
        ["ElSelectHeightLarge"] = Ref("ElControlHeightLarge"),
        ["ElSelectFontSizeSmall"] = Ref("ElFontSizeExtraSmall"),
        ["ElSelectFontSizeDefault"] = Ref("ElFontSizeBase"),
        ["ElSelectFontSizeLarge"] = Ref("ElFontSizeMedium"),
        ["ElSelectPaddingSmall"] = new Thickness(7, 0, 7, 0),
        ["ElSelectPaddingDefault"] = new Thickness(11, 0, 11, 0),
        ["ElSelectPaddingLarge"] = new Thickness(15, 0, 15, 0),
        ["ElSelectRadius"] = Ref("ElCornerRadiusBase"),
        ["ElSelectBorderWidth"] = new Thickness(1),
        ["ElSelectIconSize"] = 14d,
        ["ElSelectIconGap"] = new Thickness(6, 0, 0, 0),
        ["ElSelectDropdownPadding"] = new Thickness(6),
        ["ElSelectDropdownOffset"] = 4d,
        ["ElSelectDropdownMaxHeight"] = 274d,
        ["ElSelectOptionHeight"] = 34d,
        ["ElSelectOptionPadding"] = new Thickness(8, 0, 8, 0),
        ["ElSelectOptionFontSize"] = Ref("ElFontSizeBase"),
        ["ElSelectOptionRadius"] = Ref("ElCornerRadiusBase"),
        ["ElSelectOptionGap"] = new Thickness(6, 0, 0, 0),
        ["ElSelectOptionGroupHeight"] = 28d,
        ["ElSelectOptionGroupFontSize"] = Ref("ElFontSizeExtraSmall"),
        ["ElSelectOptionGroupFontWeight"] = FontWeights.SemiBold,
        ["ElSelectTagMargin"] = new Thickness(0, 2, 4, 2),
        ["ElSelectClearBoxSize"] = 16d,
        ["ElSelectEmptyFontSize"] = Ref("ElFontSizeBase"),

        // ── Slider ──────────────────────────────────────────────
        ["ElSliderHeightSmall"] = Ref("ElControlHeightSmall"),
        ["ElSliderHeightDefault"] = Ref("ElControlHeightDefault"),
        ["ElSliderHeightLarge"] = Ref("ElControlHeightLarge"),
        ["ElSliderThumbSizeSmall"] = 14d,
        ["ElSliderThumbSizeDefault"] = 18d,
        ["ElSliderThumbSizeLarge"] = 22d,
        ["ElSliderTrackHeightSmall"] = 4d,
        ["ElSliderTrackHeightDefault"] = 6d,
        ["ElSliderTrackHeightLarge"] = 8d,
        ["ElSliderRadius"] = Ref("ElCornerRadiusCircle"),
        ["ElSliderThumbRadius"] = Ref("ElCornerRadiusCircle"),
        ["ElSliderThumbBorderWidth"] = new Thickness(2),

        // ── Rate ────────────────────────────────────────────────
        ["ElRateStarSizeSmall"] = 16d,
        ["ElRateStarSizeDefault"] = 20d,
        ["ElRateStarSizeLarge"] = 26d,
        ["ElRateFontSizeSmall"] = Ref("ElFontSizeExtraSmall"),
        ["ElRateFontSizeDefault"] = Ref("ElFontSizeBase"),
        ["ElRateFontSizeLarge"] = Ref("ElFontSizeMedium"),
        ["ElRateGap"] = new Thickness(4, 0, 0, 0),
        ["ElRateScoreGap"] = new Thickness(8, 0, 0, 0),

        // ── Card ────────────────────────────────────────────────
        ["ElCardRadius"] = Ref("ElCornerRadiusLarge"),
        ["ElCardPadding"] = new Thickness(20, 18, 20, 18),
        ["ElCardBorderWidth"] = new Thickness(1),
        ["ElCardHeaderPadding"] = new Thickness(20, 16, 20, 16),
        ["ElCardHeaderBorderThickness"] = new Thickness(0, 0, 0, 1),
        ["ElCardHeaderFontSize"] = Ref("ElFontSizeMedium"),
        ["ElCardHeaderFontWeight"] = FontWeights.SemiBold,
        ["ElCardShadow"] = Ref("ElShadowLight"),
        ["ElCardShadowHover"] = Ref("ElShadowBase"),

        // ── Divider ─────────────────────────────────────────────
        ["ElDividerBorderWidth"] = 1d,
        ["ElDividerHorizontalMargin"] = new Thickness(0, 24, 0, 24),
        ["ElDividerVerticalMargin"] = new Thickness(8, 0, 8, 0),
        ["ElDividerVerticalWidth"] = 1d,
        // 文字两侧留白，同时作为遮住分割线的底色区域宽度
        ["ElDividerContentPadding"] = new Thickness(20, 0, 20, 0),
        ["ElDividerFontSize"] = Ref("ElFontSizeBase"),

        // ── Space（间距沿用间距阶梯，方便 Compact 等主题统一收紧） ──
        ["ElSpaceGapSmall"] = Ref("ElSpacingSm"),
        ["ElSpaceGapDefault"] = Ref("ElSpacingMd"),
        ["ElSpaceGapLarge"] = Ref("ElSpacingLg"),

        // ── Typography（Text / Title / Paragraph） ───────────────
        ["ElTextFontSizeSmall"] = Ref("ElFontSizeSmall"),
        ["ElTextFontSizeDefault"] = Ref("ElFontSizeBase"),
        ["ElTextFontSizeLarge"] = Ref("ElFontSizeLarge"),
        // 标题 1~6 级：20 / 18 / 16 / 14 / 13 / 12
        ["ElTitleFontSize1"] = Ref("ElFontSizeExtraLarge"),
        ["ElTitleFontSize2"] = Ref("ElFontSizeLarge"),
        ["ElTitleFontSize3"] = Ref("ElFontSizeMedium"),
        ["ElTitleFontSize4"] = Ref("ElFontSizeBase"),
        ["ElTitleFontSize5"] = Ref("ElFontSizeSmall"),
        ["ElTitleFontSize6"] = Ref("ElFontSizeExtraSmall"),
        ["ElTitleFontWeight"] = FontWeights.SemiBold,
        ["ElParagraphFontSizeSmall"] = Ref("ElFontSizeSmall"),
        ["ElParagraphFontSizeDefault"] = Ref("ElFontSizeBase"),
        ["ElParagraphFontSizeLarge"] = Ref("ElFontSizeLarge"),

        // ── Badge ───────────────────────────────────────────────
        ["ElBadgeHeight"] = 18d,
        ["ElBadgeMinWidth"] = 18d,
        ["ElBadgePadding"] = new Thickness(6, 0, 6, 0),
        ["ElBadgeFontSize"] = Ref("ElFontSizeExtraSmall"),
        ["ElBadgeRadius"] = Ref("ElCornerRadiusCircle"),
        ["ElBadgeDotSize"] = 8d,
        // 右上角浮标：负的上 / 右边距把角标推出去半格，压在被包裹内容的角上
        ["ElBadgeOverlayMargin"] = new Thickness(0, -6, -6, 0),

        // ── Avatar ──────────────────────────────────────────────
        ["ElAvatarSizeSmall"] = 24d,
        ["ElAvatarSizeDefault"] = 40d,
        ["ElAvatarSizeLarge"] = 56d,
        ["ElAvatarFontSizeSmall"] = 12d,
        ["ElAvatarFontSizeDefault"] = 18d,
        ["ElAvatarFontSizeLarge"] = 24d,
        ["ElAvatarRadiusCircle"] = Ref("ElCornerRadiusCircle"),
        ["ElAvatarRadiusSquare"] = Ref("ElCornerRadiusBase"),

        // ── Alert ───────────────────────────────────────────────
        ["ElAlertPadding"] = new Thickness(16, 8, 16, 8),
        ["ElAlertRadius"] = Ref("ElCornerRadiusBase"),
        ["ElAlertFontSize"] = Ref("ElFontSizeBase"),
        ["ElAlertDescriptionFontSize"] = Ref("ElFontSizeExtraSmall"),
        ["ElAlertIconSize"] = 16d,
        ["ElAlertIconGap"] = new Thickness(0, 2, 8, 0),
        ["ElAlertDescriptionGap"] = new Thickness(0, 4, 0, 0),
        ["ElAlertCloseSize"] = 14d,
        ["ElAlertCloseGap"] = new Thickness(8, 0, 0, 0),

        // ── Empty ───────────────────────────────────────────────
        ["ElEmptyPadding"] = new Thickness(0, 40, 0, 40),
        ["ElEmptyImageSize"] = 160d,
        ["ElEmptyIllustrationSize"] = 112d,
        ["ElEmptyIllustrationIconSize"] = 44d,
        ["ElEmptyDescriptionFontSize"] = Ref("ElFontSizeBase"),
        ["ElEmptyDescriptionGap"] = new Thickness(0, 12, 0, 0),
        ["ElEmptyExtraGap"] = new Thickness(0, 20, 0, 0),

        // ── Result ──────────────────────────────────────────────
        ["ElResultPadding"] = new Thickness(40, 40, 40, 40),
        ["ElResultIconSize"] = 64d,
        ["ElResultTitleFontSize"] = Ref("ElFontSizeExtraLarge"),
        ["ElResultTitleGap"] = new Thickness(0, 20, 0, 0),
        ["ElResultSubtitleFontSize"] = Ref("ElFontSizeBase"),
        ["ElResultSubtitleGap"] = new Thickness(0, 8, 0, 0),
        ["ElResultExtraGap"] = new Thickness(0, 20, 0, 0),

        // ── Progress ────────────────────────────────────────────
        ["ElProgressRadius"] = Ref("ElCornerRadiusCircle"),
        ["ElProgressFontSize"] = Ref("ElFontSizeBase"),
        ["ElProgressInnerFontSize"] = Ref("ElFontSizeExtraSmall"),
        ["ElProgressCircleFontSize"] = Ref("ElFontSizeLarge"),
        ["ElProgressIconSize"] = Ref("ElFontSizeMedium"),
        ["ElProgressTextMinWidth"] = 50d,
        ["ElProgressTextMargin"] = new Thickness(6, 0, 0, 0),
        ["ElProgressCircleSize"] = 126d,

        // ── Skeleton ────────────────────────────────────────────
        ["ElSkeletonLineHeight"] = 16d,
        ["ElSkeletonLineMargin"] = new Thickness(0, 16, 0, 0),
        ["ElSkeletonRadius"] = Ref("ElCornerRadiusBase"),
        ["ElSkeletonCircleSize"] = 40d,
        ["ElSkeletonCircleRadius"] = Ref("ElCornerRadiusCircle"),
        ["ElSkeletonButtonWidth"] = 64d,
        ["ElSkeletonButtonHeight"] = 40d,
        ["ElSkeletonButtonRadius"] = Ref("ElCornerRadiusBase"),
        ["ElSkeletonImageRadius"] = new CornerRadius(0),
        ["ElSkeletonImageIconSize"] = 24d,
        ["ElSkeletonTextHeight"] = Ref("ElFontSizeSmall"),
        ["ElSkeletonCaptionHeight"] = Ref("ElFontSizeExtraSmall"),
        ["ElSkeletonH1Height"] = Ref("ElFontSizeExtraLarge"),
        ["ElSkeletonH3Height"] = Ref("ElFontSizeLarge"),
        ["ElSkeletonH5Height"] = Ref("ElFontSizeMedium"),
        // 脉动一次的单程时长（毫秒）：Element Plus 扫光动画 1.4s 一个循环，这里单向 700ms 往返
        ["ElSkeletonPulseDuration"] = 700d,

        // ── Segmented ───────────────────────────────────────────
        ["ElSegmentedHeightSmall"] = Ref("ElControlHeightSmall"),
        ["ElSegmentedHeightDefault"] = Ref("ElControlHeightDefault"),
        ["ElSegmentedHeightLarge"] = Ref("ElControlHeightLarge"),
        ["ElSegmentedFontSizeSmall"] = Ref("ElFontSizeBase"),
        ["ElSegmentedFontSizeDefault"] = Ref("ElFontSizeBase"),
        ["ElSegmentedFontSizeLarge"] = Ref("ElFontSizeMedium"),
        ["ElSegmentedPadding"] = new Thickness(2),
        ["ElSegmentedRadius"] = Ref("ElCornerRadiusBase"),
        ["ElSegmentedItemRadius"] = Ref("ElCornerRadiusSmall"),
        ["ElSegmentedItemPaddingSmall"] = new Thickness(7, 0, 7, 0),
        ["ElSegmentedItemPaddingDefault"] = new Thickness(11, 0, 11, 0),
        ["ElSegmentedItemPaddingLarge"] = new Thickness(11, 0, 11, 0),
        ["ElSegmentedVerticalPaddingSmall"] = new Thickness(7, 7, 7, 7),
        ["ElSegmentedVerticalPaddingDefault"] = new Thickness(11, 11, 11, 11),
        ["ElSegmentedVerticalPaddingLarge"] = new Thickness(11, 11, 11, 11),

        // ── Icon ────────────────────────────────────────────────
        // Element Plus 图标默认 1em；这里按 Size 三档给字形边长（小 14 / 默认 16 / 大 18）
        ["ElIconSizeSmall"] = 14d,
        ["ElIconSizeDefault"] = 16d,
        ["ElIconSizeLarge"] = 18d,
        // Spin 旋转一圈的时长（毫秒），别名到循环动效时长
        ["ElIconSpinDuration"] = Ref("ElDurationSlow"),

        // ── Popup（Tooltip / Popover / Dropdown / Select 面板共用表面） ──
        ["ElPopupRadius"] = Ref("ElCornerRadiusBase"),
        ["ElPopupPadding"] = new Thickness(12),
        ["ElPopupShadow"] = Ref("ElShadowLight"),
        ["ElPopupBorderWidth"] = new Thickness(1),
    };
}
