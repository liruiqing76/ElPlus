# ElQT 与 WPF 控件覆盖对照

> 本文件由 `python tools/elqt_coverage.py` 生成，请勿手工修改。

- WPF 控件类（去重，按基类判定真实控件，排除模型 / 静态服务 / EventArgs）：**121**
- WPF 非控件类型（单列）：**11** 个
- ElQT 已实现同名类 / 别名：**121**（100%）
- ElQT 额外提供（含模型 / 静态服务 / 事件参数）：ElAnchorLink, ElBreadcrumbItem, ElCarouselItem, ElChartSeries, ElCollapseItem, ElCommand, ElCommandGroup, ElCommandPaletteExecutedEventArgs, ElCommandPaletteItem, ElDatePickerType, ElDateShortcut, ElDescriptionsItem, ElDropdownItem, ElFormRule, ElFormTrigger, ElFormValidateResult, ElLoading, ElLoadingHandle, ElMentionOption, ElMenuItem, ElMessage, ElMessageBox, ElMessageBoxOptions, ElMessageHandle, ElNotification, ElNotificationHandle, ElNotificationItem, ElOverlay, ElOverlayManager, ElPieSlice, ElRadarSeries, ElSelectOption, ElStep, ElSubMenu, ElTabPane, ElTableColumn, ElTimelineItem, ElTreeNode, ElUploadFile, ElValidationState

## 已覆盖

| WPF 控件 | 来源文件 | ElQT 模块 |
|---|---|---|
| ElAffix | `ElAffix.cs` | `navigation.py` |
| ElAgentPlan | `ElAgentPlan.cs` | `ai_widgets.py` |
| ElAgentTree | `ElAgentTree.cs` | `ai_widgets.py` |
| ElAlert | `ElAlert.cs` | `card.py` |
| ElAnchor | `ElAnchor.cs` | `navigation.py` |
| ElApprovalCard | `ElApprovalCard.cs` | `ai_widgets.py` |
| ElArtifactCard | `ElArtifactCard.cs` | `ai_widgets.py` |
| ElAside | `ElLayout.cs` | `layout.py` |
| ElAutoComplete | `ElAutoComplete.cs` | `select.py` |
| ElAvatar | `ElAvatar.cs` | `tag.py` |
| ElBacktop | `ElBacktop.cs` | `navigation.py` |
| ElBadge | `ElBadge.cs` | `tag.py` |
| ElBattery | `ElIndustrial.cs` | `industrial.py` |
| ElBreadcrumb | `ElBreadcrumb.cs` | `navigation.py` |
| ElButton | `ElButton.cs` | `button.py` |
| ElButtonGroup | `ElButtonGroup.cs` | `button.py` |
| ElCalendar | `ElCalendar.cs` | `date_time.py` |
| ElCard | `ElCard.cs` | `card.py` |
| ElCarousel | `ElCarousel.cs` | `data_display.py` |
| ElCascader | `ElCascader.cs` | `inputs_extra.py` |
| ElChart | `ElChart.cs` | `charts.py` |
| ElChatStream | `ElChatStream.cs` | `ai_widgets.py` |
| ElCheckbox | `ElCheckbox.cs` | `selection.py` |
| ElCheckboxButton | `ElCheckboxButton.cs` | `selection.py` |
| ElCheckboxGroup | `ElCheckboxGroup.cs` | `selection.py` |
| ElCitationList | `ElCitationList.cs` | `ai_widgets.py` |
| ElCol | `ElLayout.cs` | `layout.py` |
| ElCollapse | `ElCollapse.cs` | `navigation.py` |
| ElColorPicker | `ElColorPicker.cs` | `inputs_extra.py` |
| ElCommandPalette | `ElCommandPalette.cs` | `misc.py` |
| ElContainer | `ElLayout.cs` | `layout.py` |
| ElContextMeter | `ElContextMeter.cs` | `ai_widgets.py` |
| ElDatePicker | `ElDatePicker.cs` | `date_time.py` |
| ElDescriptions | `ElDescriptions.cs` | `data_display.py` |
| ElDialog | `ElDialog.cs` | `feedback.py` |
| ElDiffView | `ElDiffView.cs` | `ai_widgets.py` |
| ElDivider | `ElDivider.cs` | `typography.py` |
| ElDrawer | `ElDrawer.cs` | `feedback.py` |
| ElDropdown | `ElDropdown.cs` | `overlay.py` |
| ElEmpty | `ElEmpty.cs` | `card.py` |
| ElFooter | `ElLayout.cs` | `layout.py` |
| ElForm | `ElForm.cs` | `form.py` |
| ElFormItem | `ElFormItem.cs` | `form.py` |
| ElGauge | `ElIndustrial.cs` | `industrial.py` |
| ElHeader | `ElLayout.cs` | `layout.py` |
| ElIcon | `ElIcon.cs` | `icon.py` |
| ElImage | `ElImage.cs` | `data_display.py` |
| ElImageCropper | `ElImageCropper.cs` | `image_cropper.py` |
| ElInlineAiToolbar | `ElInlineAiToolbar.cs` | `ai_widgets.py` |
| ElInput | `ElInput.cs` | `input.py` |
| ElInputNumber | `ElInputNumber.cs` | `input.py` |
| ElInputTag | `ElInputTag.cs` | `inputs_extra.py` |
| ElKbd | `ElKbd.cs` | `typography.py` |
| ElLedLabel | `ElIndustrial.cs` | `industrial.py` |
| ElLink | `ElLink.cs` | `typography.py` |
| ElListBox | `ElListBox.cs` | `misc.py` |
| ElMain | `ElLayout.cs` | `layout.py` |
| ElMarkdown | `ElMarkdown.cs` | `document.py` |
| ElMention | `ElMention.cs` | `misc.py` |
| ElMenu | `ElMenu.cs` | `navigation.py` |
| ElModelPicker | `ElModelPicker.cs` | `ai_widgets.py` |
| ElNoticeBar | `ElNoticeBar.cs` | `card.py` |
| ElNotificationCenter | `ElNotificationCenter.cs` | `misc.py` |
| ElPagination | `ElPagination.cs` | `navigation.py` |
| ElParagraph | `ElParagraph.cs` | `typography.py` |
| ElPathPicker | `ElPathPicker.cs` | `misc.py` |
| ElPieChart | `ElPieChart.cs` | `charts.py` |
| ElPinBox | `ElPinBox.cs` | `input.py` |
| ElPopconfirm | `ElPopconfirm.cs` | `overlay.py` |
| ElPopover | `ElPopover.cs` | `overlay.py` |
| ElProgress | `ElProgress.cs` | `progress.py` |
| ElPromptComposer | `ElPromptComposer.cs` | `ai_widgets.py` |
| ElRadarChart | `ElRadarChart.cs` | `charts.py` |
| ElRadio | `ElRadio.cs` | `selection.py` |
| ElRadioButton | `ElRadioButton.cs` | `selection.py` |
| ElRadioGroup | `ElRadioGroup.cs` | `selection.py` |
| ElRate | `ElRate.cs` | `slider.py` |
| ElReasoningTrace | `ElReasoningTrace.cs` | `ai_widgets.py` |
| ElResult | `ElResult.cs` | `card.py` |
| ElRichText | `ElRichText.cs` | `document.py` |
| ElRow | `ElLayout.cs` | `layout.py` |
| ElScrollbar | `ElScrollbar.cs` | `misc.py` |
| ElSearchBox | `ElSearchBox.cs` | `misc.py` |
| ElSegmented | `ElSegmented.cs` | `progress.py` |
| ElSegmentedItem | `ElSegmentedItem.cs` | `progress.py` |
| ElSelect | `ElSelect.cs` | `select.py` |
| ElSelectV2 | `ElSelectV2.cs` | `select.py` |
| ElSidePanel | `ElSidePanel.cs` | `misc.py` |
| ElSignal | `ElIndustrial.cs` | `industrial.py` |
| ElSkeleton | `ElSkeleton.cs` | `progress.py` |
| ElSkeletonItem | `ElSkeletonItem.cs` | `progress.py` |
| ElSlider | `ElSlider.cs` | `slider.py` |
| ElSpace | `ElSpace.cs` | `typography.py` |
| ElSplitter | `ElSplitter.cs` | `misc.py` |
| ElStatistic | `ElStatistic.cs` | `typography.py` |
| ElStatusBar | `ElStatusBar.cs` | `misc.py` |
| ElSteps | `ElSteps.cs` | `navigation.py` |
| ElSuggestionChips | `ElSuggestionChips.cs` | `ai_widgets.py` |
| ElSwitch | `ElSwitch.cs` | `selection.py` |
| ElTable | `ElTable.Commands.cs` | `data_display.py` |
| ElTableRow | `ElTableRow.cs` | `data_display.py` |
| ElTableV2 | `ElTableV2.cs` | `data_display.py` |
| ElTabs | `ElTabs.cs` | `navigation.py` |
| ElTag | `ElTag.cs` | `tag.py` |
| ElTerminalView | `ElTerminalView.cs` | `ai_widgets.py` |
| ElText | `ElText.cs` | `typography.py` |
| ElTimePicker | `ElTimePicker.cs` | `date_time.py` |
| ElTimeSelect | `ElTimeSelect.cs` | `date_time.py` |
| ElTimeline | `ElTimeline.cs` | `data_display.py` |
| ElTitle | `ElTitle.cs` | `typography.py` |
| ElToolBar | `ElToolBar.cs` | `misc.py` |
| ElToolCallCard | `ElToolCallCard.cs` | `ai_widgets.py` |
| ElTooltip | `ElTooltip.cs` | `overlay.py` |
| ElTour | `ElTour.cs` | `misc.py` |
| ElTransfer | `ElTransfer.cs` | `inputs_extra.py` |
| ElTree | `ElTree.cs` | `data_display.py` |
| ElTreeSelect | `ElTreeSelect.cs` | `inputs_extra.py` |
| ElTreeV2 | `ElTreeV2.cs` | `data_display.py` |
| ElUpload | `ElUpload.cs` | `inputs_extra.py` |
| ElWatermark | `ElWatermark.cs` | `misc.py` |
| ElWizard | `ElWizard.cs` | `misc.py` |

## 未覆盖 / 待补齐

无。

## 说明

- ElQT 为 **Qt（PySide6）原生自绘重写**，不是对 WPF/WinForms 实现的封装；类名、属性 / 信号语义与令牌来源对齐 ElPlus。
- WPF 中的同一控件可能拆分为多个 partial / 部件文件（如 `ElDatePicker.Panel`、`ElTable.Header`），已按控件主类合并统计；模型 / 静态服务 / 事件参数不计入控件数。
- 详见 `src/ElPlus.Qt/README.md` 与各模块文档字符串中的简化 / 取舍说明。
