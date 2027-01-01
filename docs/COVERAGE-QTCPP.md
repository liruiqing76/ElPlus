# ElPlus.QtCpp 与 WPF 控件覆盖对照

> 本文件由 `python -X utf8 tools/elqt_cpp_coverage.py` 生成，请勿手工修改。

- WPF 对照控件（按基类判定真实控件，规则同 docs/COVERAGE.md）：**121**
- WPF 非控件类型（模型 / 静态服务 / 事件参数，单列不计入控件表）：**11** 个
- ElPlus.QtCpp 同名类 / 枚举：**121**（100%）
- Demo 页面显式覆盖：**121** / 121
- 渲染测试工厂覆盖：**121** / 121
- 行为测试引用：**121** / 121
- C++ 额外提供类型（含枚举 / 配置 / 辅助数据类）：**94** 个
- 测试函数：**37** 个（QtTest 汇总含每套 `initTestCase` / `cleanupTestCase` 共 43 项）

## 已覆盖

| WPF 控件 | 来源文件 | C++ 头文件 | Demo | 渲染测试 | 行为测试 |
|---|---|---|---|---|---|
| ElAffix | `ElAffix.cs` | `ElLayout.h` | ✓ | ✓ | ✓ |
| ElAgentPlan | `ElAgentPlan.cs` | `ElAi.h` | ✓ | ✓ | ✓ |
| ElAgentTree | `ElAgentTree.cs` | `ElAi.h` | ✓ | ✓ | ✓ |
| ElAlert | `ElAlert.cs` | `ElBasic.h` | ✓ | ✓ | ✓ |
| ElAnchor | `ElAnchor.cs` | `ElNavigation.h` | ✓ | ✓ | ✓ |
| ElApprovalCard | `ElApprovalCard.cs` | `ElAi.h` | ✓ | ✓ | ✓ |
| ElArtifactCard | `ElArtifactCard.cs` | `ElAi.h` | ✓ | ✓ | ✓ |
| ElAside | `ElLayout.cs` | `ElLayout.h` | ✓ | ✓ | ✓ |
| ElAutoComplete | `ElAutoComplete.cs` | `ElInputs.h` | ✓ | ✓ | ✓ |
| ElAvatar | `ElAvatar.cs` | `ElBasic.h` | ✓ | ✓ | ✓ |
| ElBacktop | `ElBacktop.cs` | `ElLayout.h` | ✓ | ✓ | ✓ |
| ElBadge | `ElBadge.cs` | `ElBasic.h` | ✓ | ✓ | ✓ |
| ElBattery | `ElIndustrial.cs` | `ElCharts.h` | ✓ | ✓ | ✓ |
| ElBreadcrumb | `ElBreadcrumb.cs` | `ElNavigation.h` | ✓ | ✓ | ✓ |
| ElButton | `ElButton.cs` | `ElBasic.h` | ✓ | ✓ | ✓ |
| ElButtonGroup | `ElButtonGroup.cs` | `ElBasic.h` | ✓ | ✓ | ✓ |
| ElCalendar | `ElCalendar.cs` | `ElDateTime.h` | ✓ | ✓ | ✓ |
| ElCard | `ElCard.cs` | `ElBasic.h` | ✓ | ✓ | ✓ |
| ElCarousel | `ElCarousel.cs` | `ElData.h` | ✓ | ✓ | ✓ |
| ElCascader | `ElCascader.cs` | `ElInputs.h` | ✓ | ✓ | ✓ |
| ElChart | `ElChart.cs` | `ElCharts.h` | ✓ | ✓ | ✓ |
| ElChatStream | `ElChatStream.cs` | `ElAi.h` | ✓ | ✓ | ✓ |
| ElCheckbox | `ElCheckbox.cs` | `ElSelection.h` | ✓ | ✓ | ✓ |
| ElCheckboxButton | `ElCheckboxButton.cs` | `ElSelection.h` | ✓ | ✓ | ✓ |
| ElCheckboxGroup | `ElCheckboxGroup.cs` | `ElSelection.h` | ✓ | ✓ | ✓ |
| ElCitationList | `ElCitationList.cs` | `ElAi.h` | ✓ | ✓ | ✓ |
| ElCol | `ElLayout.cs` | `ElLayout.h` | ✓ | ✓ | ✓ |
| ElCollapse | `ElCollapse.cs` | `ElNavigation.h` | ✓ | ✓ | ✓ |
| ElColorPicker | `ElColorPicker.cs` | `ElInputs.h` | ✓ | ✓ | ✓ |
| ElCommandPalette | `ElCommandPalette.cs` | `ElDocument.h` | ✓ | ✓ | ✓ |
| ElContainer | `ElLayout.cs` | `ElLayout.h` | ✓ | ✓ | ✓ |
| ElContextMeter | `ElContextMeter.cs` | `ElAi.h` | ✓ | ✓ | ✓ |
| ElDatePicker | `ElDatePicker.cs` | `ElDateTime.h` | ✓ | ✓ | ✓ |
| ElDescriptions | `ElDescriptions.cs` | `ElData.h` | ✓ | ✓ | ✓ |
| ElDialog | `ElDialog.cs` | `ElFeedback.h` | ✓ | ✓ | ✓ |
| ElDiffView | `ElDiffView.cs` | `ElAi.h` | ✓ | ✓ | ✓ |
| ElDivider | `ElDivider.cs` | `ElBasic.h` | ✓ | ✓ | ✓ |
| ElDrawer | `ElDrawer.cs` | `ElFeedback.h` | ✓ | ✓ | ✓ |
| ElDropdown | `ElDropdown.cs` | `ElOverlay.h` | ✓ | ✓ | ✓ |
| ElEmpty | `ElEmpty.cs` | `ElBasic.h` | ✓ | ✓ | ✓ |
| ElFooter | `ElLayout.cs` | `ElLayout.h` | ✓ | ✓ | ✓ |
| ElForm | `ElForm.cs` | `ElForm.h` | ✓ | ✓ | ✓ |
| ElFormItem | `ElFormItem.cs` | `ElForm.h` | ✓ | ✓ | ✓ |
| ElGauge | `ElIndustrial.cs` | `ElCharts.h` | ✓ | ✓ | ✓ |
| ElHeader | `ElLayout.cs` | `ElLayout.h` | ✓ | ✓ | ✓ |
| ElIcon | `ElIcon.cs` | `ElBasic.h` | ✓ | ✓ | ✓ |
| ElImage | `ElImage.cs` | `ElData.h` | ✓ | ✓ | ✓ |
| ElImageCropper | `ElImageCropper.cs` | `ElDocument.h` | ✓ | ✓ | ✓ |
| ElInlineAiToolbar | `ElInlineAiToolbar.cs` | `ElAi.h` | ✓ | ✓ | ✓ |
| ElInput | `ElInput.cs` | `ElFeedback.h` | ✓ | ✓ | ✓ |
| ElInputNumber | `ElInputNumber.cs` | `ElInputs.h` | ✓ | ✓ | ✓ |
| ElInputTag | `ElInputTag.cs` | `ElInputs.h` | ✓ | ✓ | ✓ |
| ElKbd | `ElKbd.cs` | `ElBasic.h` | ✓ | ✓ | ✓ |
| ElLedLabel | `ElIndustrial.cs` | `ElCharts.h` | ✓ | ✓ | ✓ |
| ElLink | `ElLink.cs` | `ElBasic.h` | ✓ | ✓ | ✓ |
| ElListBox | `ElListBox.cs` | `ElData.h` | ✓ | ✓ | ✓ |
| ElMain | `ElLayout.cs` | `ElLayout.h` | ✓ | ✓ | ✓ |
| ElMarkdown | `ElMarkdown.cs` | `ElDocument.h` | ✓ | ✓ | ✓ |
| ElMention | `ElMention.cs` | `ElInputs.h` | ✓ | ✓ | ✓ |
| ElMenu | `ElMenu.cs` | `ElNavigation.h` | ✓ | ✓ | ✓ |
| ElModelPicker | `ElModelPicker.cs` | `ElInputs.h` | ✓ | ✓ | ✓ |
| ElNoticeBar | `ElNoticeBar.cs` | `ElBasic.h` | ✓ | ✓ | ✓ |
| ElNotificationCenter | `ElNotificationCenter.cs` | `ElNavigation.h` | ✓ | ✓ | ✓ |
| ElPagination | `ElPagination.cs` | `ElNavigation.h` | ✓ | ✓ | ✓ |
| ElParagraph | `ElParagraph.cs` | `ElBasic.h` | ✓ | ✓ | ✓ |
| ElPathPicker | `ElPathPicker.cs` | `ElInputs.h` | ✓ | ✓ | ✓ |
| ElPieChart | `ElPieChart.cs` | `ElCharts.h` | ✓ | ✓ | ✓ |
| ElPinBox | `ElPinBox.cs` | `ElInputs.h` | ✓ | ✓ | ✓ |
| ElPopconfirm | `ElPopconfirm.cs` | `ElOverlay.h` | ✓ | ✓ | ✓ |
| ElPopover | `ElPopover.cs` | `ElOverlay.h` | ✓ | ✓ | ✓ |
| ElProgress | `ElProgress.cs` | `ElBasic.h` | ✓ | ✓ | ✓ |
| ElPromptComposer | `ElPromptComposer.cs` | `ElAi.h` | ✓ | ✓ | ✓ |
| ElRadarChart | `ElRadarChart.cs` | `ElCharts.h` | ✓ | ✓ | ✓ |
| ElRadio | `ElRadio.cs` | `ElSelection.h` | ✓ | ✓ | ✓ |
| ElRadioButton | `ElRadioButton.cs` | `ElSelection.h` | ✓ | ✓ | ✓ |
| ElRadioGroup | `ElRadioGroup.cs` | `ElSelection.h` | ✓ | ✓ | ✓ |
| ElRate | `ElRate.cs` | `ElSelection.h` | ✓ | ✓ | ✓ |
| ElReasoningTrace | `ElReasoningTrace.cs` | `ElAi.h` | ✓ | ✓ | ✓ |
| ElResult | `ElResult.cs` | `ElBasic.h` | ✓ | ✓ | ✓ |
| ElRichText | `ElRichText.cs` | `ElDocument.h` | ✓ | ✓ | ✓ |
| ElRow | `ElLayout.cs` | `ElLayout.h` | ✓ | ✓ | ✓ |
| ElScrollbar | `ElScrollbar.cs` | `ElLayout.h` | ✓ | ✓ | ✓ |
| ElSearchBox | `ElSearchBox.cs` | `ElInputs.h` | ✓ | ✓ | ✓ |
| ElSegmented | `ElSegmented.cs` | `ElBasic.h` | ✓ | ✓ | ✓ |
| ElSegmentedItem | `ElSegmentedItem.cs` | `ElBasic.h` | ✓ | ✓ | ✓ |
| ElSelect | `ElSelect.cs` | `ElInputs.h` | ✓ | ✓ | ✓ |
| ElSelectV2 | `ElSelectV2.cs` | `ElInputs.h` | ✓ | ✓ | ✓ |
| ElSidePanel | `ElSidePanel.cs` | `ElLayout.h` | ✓ | ✓ | ✓ |
| ElSignal | `ElIndustrial.cs` | `ElCharts.h` | ✓ | ✓ | ✓ |
| ElSkeleton | `ElSkeleton.cs` | `ElBasic.h` | ✓ | ✓ | ✓ |
| ElSkeletonItem | `ElSkeletonItem.cs` | `ElBasic.h` | ✓ | ✓ | ✓ |
| ElSlider | `ElSlider.cs` | `ElSelection.h` | ✓ | ✓ | ✓ |
| ElSpace | `ElSpace.cs` | `ElBasic.h` | ✓ | ✓ | ✓ |
| ElSplitter | `ElSplitter.cs` | `ElLayout.h` | ✓ | ✓ | ✓ |
| ElStatistic | `ElStatistic.cs` | `ElBasic.h` | ✓ | ✓ | ✓ |
| ElStatusBar | `ElStatusBar.cs` | `ElLayout.h` | ✓ | ✓ | ✓ |
| ElSteps | `ElSteps.cs` | `ElNavigation.h` | ✓ | ✓ | ✓ |
| ElSuggestionChips | `ElSuggestionChips.cs` | `ElAi.h` | ✓ | ✓ | ✓ |
| ElSwitch | `ElSwitch.cs` | `ElSelection.h` | ✓ | ✓ | ✓ |
| ElTable | `ElTable.Commands.cs` | `ElData.h` | ✓ | ✓ | ✓ |
| ElTableRow | `ElTableRow.cs` | `ElData.h` | ✓ | ✓ | ✓ |
| ElTableV2 | `ElTableV2.cs` | `ElData.h` | ✓ | ✓ | ✓ |
| ElTabs | `ElTabs.cs` | `ElNavigation.h` | ✓ | ✓ | ✓ |
| ElTag | `ElTag.cs` | `ElBasic.h` | ✓ | ✓ | ✓ |
| ElTerminalView | `ElTerminalView.cs` | `ElDocument.h` | ✓ | ✓ | ✓ |
| ElText | `ElText.cs` | `ElBasic.h` | ✓ | ✓ | ✓ |
| ElTimePicker | `ElTimePicker.cs` | `ElDateTime.h` | ✓ | ✓ | ✓ |
| ElTimeSelect | `ElTimeSelect.cs` | `ElDateTime.h` | ✓ | ✓ | ✓ |
| ElTimeline | `ElTimeline.cs` | `ElData.h` | ✓ | ✓ | ✓ |
| ElTitle | `ElTitle.cs` | `ElBasic.h` | ✓ | ✓ | ✓ |
| ElToolBar | `ElToolBar.cs` | `ElLayout.h` | ✓ | ✓ | ✓ |
| ElToolCallCard | `ElToolCallCard.cs` | `ElAi.h` | ✓ | ✓ | ✓ |
| ElTooltip | `ElTooltip.cs` | `ElOverlay.h` | ✓ | ✓ | ✓ |
| ElTour | `ElTour.cs` | `ElDocument.h` | ✓ | ✓ | ✓ |
| ElTransfer | `ElTransfer.cs` | `ElInputs.h` | ✓ | ✓ | ✓ |
| ElTree | `ElTree.cs` | `ElData.h` | ✓ | ✓ | ✓ |
| ElTreeSelect | `ElTreeSelect.cs` | `ElInputs.h` | ✓ | ✓ | ✓ |
| ElTreeV2 | `ElTreeV2.cs` | `ElData.h` | ✓ | ✓ | ✓ |
| ElUpload | `ElUpload.cs` | `ElInputs.h` | ✓ | ✓ | ✓ |
| ElWatermark | `ElWatermark.cs` | `ElDocument.h` | ✓ | ✓ | ✓ |
| ElWizard | `ElWizard.cs` | `ElDocument.h` | ✓ | ✓ | ✓ |

## 额外类型

`ElAgentNode`, `ElAgentPlanStep`, `ElAlertEffect`, `ElAlertType`, `ElAnchorLink`, `ElAvatarShape`, `ElBadgeType`, `ElBreadcrumbItem`, `ElBuiltInThemes`, `ElButtonType`, `ElCardShadow`, `ElCarouselItem`, `ElCascaderOption`, `ElChartSeries`, `ElChatMessage`, `ElCitation`, `ElCollapseItem`, `ElColor`, `ElCommand`, `ElCommandGroup`, `ElCommandPaletteExecutedEventArgs`, `ElCommandPaletteItem`, `ElConfig`, `ElConfigScope`, `ElContentPosition`, `ElDatePickerType`, `ElDateShortcut`, `ElDescriptionsItem`, `ElDirection`, `ElDrawerDirection`, `ElDropdownItem`, `ElFormRule`, `ElFormTrigger`, `ElFormValidateResult`, `ElIcons`, `ElImageFit`, `ElInputType`, `ElLinkType`, `ElLoading`, `ElLocale`, `ElMentionOption`, `ElMenuItem`, `ElMessage`, `ElMessageBox`, `ElMessageType`, `ElModelPickerItem`, `ElNotification`, `ElNotificationItem`, `ElNotificationPosition`, `ElOverlay`, `ElOverlayManager`, `ElOverlayPlacement`, `ElOverlayPosition`, `ElOverlayTrigger`, `ElPalette`, `ElPieSlice`, `ElProgressStatus`, `ElProgressType`, `ElRadarSeries`, `ElReasoningStep`, `ElResolvedTheme`, `ElSelectOption`, `ElShadow`, `ElSize`, `ElSizeScope`, `ElStep`, `ElSubMenu`, `ElSyntaxColors`, `ElSyntaxKind`, `ElSyntaxState`, `ElSyntaxToken`, `ElTabPane`, `ElTableColumn`, `ElTagEffect`, `ElTagType`, `ElTextType`, `ElTheme`, `ElThemeError`, `ElThemeMode`, `ElThemeNotifier`, `ElThemeSpec`, `ElThickness`, `ElTimelineItem`, `ElTokenError`, `ElTokenKeys`, `ElTokenKind`, `ElTokenValue`, `ElTokens`, `ElTransferItem`, `ElTreeNode`, `ElTreeSelectNode`, `ElUploadFile`, `ElValidationState`, `ElWidget`

## 说明

- ElPlus.QtCpp 为 Qt 6 C++17 原生自绘实现，令牌 / 语言 / 图标数据复用 `src/ElPlus.Qt/elqt/data`（由 `tools/elqt_export.py` 导出）。
- 对照控件按基类判定真实控件（121 个），与 WPF / Python ElQT 口径一致；`ElHeader`、`ElInput`、`ElSidePanel` 等均为真实控件并已纳入统计与渲染测试。
- “同名类 / 枚举”反映类型存在与渲染覆盖；行为覆盖见 `行为测试引用` 列，不等同于逐属性行为等价。
- Demo 共 24 页（`src/ElPlus.QtCpp/demo/DemoPages.cpp`），另有独立浮层展示图（`overlay-showcase-*`）。
- 复现验证：`dotnet` 与 CMake 说明见 `src/ElPlus.QtCpp/README.md`。
