using System.Text.RegularExpressions;

namespace ElPlus.WinForms.Tests;

public class StandardsGuardTests
{
    private static readonly string Root = FindRoot();

    [Fact]
    public void Core_ShouldNotReferenceWpfOrWinForms()
    {
        var project = File.ReadAllText(Path.Combine(Root, "src/ElPlus.Core/ElPlus.Core.csproj"));
        Assert.DoesNotContain("<UseWPF>", project, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("<UseWindowsForms>", project, StringComparison.OrdinalIgnoreCase);

        foreach (var file in Directory.GetFiles(Path.Combine(Root, "src/ElPlus.Core"), "*.cs", SearchOption.AllDirectories))
        {
            var text = StripComments(File.ReadAllText(file));
            Assert.DoesNotMatch(new Regex(@"using\s+System\.Windows(?!\.Forms)"), text);
            Assert.DoesNotContain("PresentationFramework", text, StringComparison.Ordinal);
            Assert.DoesNotContain("PresentationCore", text, StringComparison.Ordinal);
            Assert.DoesNotContain("System.Windows.Forms", text, StringComparison.Ordinal);
            Assert.DoesNotContain("WindowsFormsIntegration", text, StringComparison.Ordinal);
        }
    }

    [Fact]
    public void WinForms_ShouldNotReferenceWpf()
    {
        var project = File.ReadAllText(Path.Combine(Root, "src/ElPlus.WinForms/ElPlus.WinForms.csproj"));
        Assert.DoesNotContain("<UseWPF>", project, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain(@"ElPlus.Wpf", project, StringComparison.OrdinalIgnoreCase);

        foreach (var file in Directory.GetFiles(Path.Combine(Root, "src/ElPlus.WinForms"), "*.cs", SearchOption.AllDirectories))
        {
            var text = StripComments(File.ReadAllText(file));
            Assert.DoesNotMatch(new Regex(@"using\s+System\.Windows(?!\.Forms(\.Integration)?\b)"), text);
            Assert.DoesNotContain("PresentationFramework", text, StringComparison.Ordinal);
            Assert.DoesNotContain("PresentationCore", text, StringComparison.Ordinal);
            Assert.DoesNotContain("WindowsFormsIntegration", text, StringComparison.Ordinal);
        }
    }

    [Fact]
    public void WinFormsControls_ShouldNotHardcodeColors()
    {
        var pattern = new Regex(@"Color\s*\.\s*FromArgb|Color\s*\.\s*(White|Black|Red|Green|Blue|Gray|Yellow)|Brushes\s*\.", RegexOptions.Compiled);
        foreach (var file in Directory.GetFiles(Path.Combine(Root, "src/ElPlus.WinForms/Controls"), "*.cs"))
        {
            var text = StripComments(File.ReadAllText(file));
            Assert.False(pattern.IsMatch(text), $"{Path.GetFileName(file)} 中出现硬编码颜色");
        }
    }

    [Fact]
    public void WinFormsControls_ShouldNotHardcodeFontSizes()
    {
        // 字号只能来自 ElTokenKeys.FontSize* 令牌；CreateFont 的第一个实参写数字等于绕过令牌，主题换肤时不会跟随。
        var pattern = new Regex(@"CreateFont\s*\(\s*\d", RegexOptions.Compiled);
        foreach (var directory in new[] { "src/ElPlus.WinForms/Controls", "src/ElPlus.WinForms/Overlay" })
        {
            foreach (var file in Directory.GetFiles(Path.Combine(Root, directory), "*.cs"))
            {
                var text = StripComments(File.ReadAllText(file));
                Assert.False(
                    pattern.IsMatch(text),
                    $"{Path.GetFileName(file)} 用数字字面量作为字号，应改为 theme.Scalar(ElTokenKeys.FontSizeXxx)");
            }
        }
    }

    [Fact]
    public void WinFormsOverlays_ShouldUseManagerInsteadOfAdHocForms()
    {
        var pattern = new Regex(@"new\s+Form\s*\(|MessageBox\s*\.\s*Show\s*\(|new\s+Popup", RegexOptions.Compiled);
        foreach (var file in Directory.GetFiles(Path.Combine(Root, "src/ElPlus.WinForms/Controls"), "*.cs"))
        {
            var text = StripComments(File.ReadAllText(file));
            Assert.False(pattern.IsMatch(text), $"{Path.GetFileName(file)} 绕过了 ElWinOverlayManager");
        }

        Assert.True(File.Exists(Path.Combine(Root, "src/ElPlus.WinForms/Overlay/ElWinOverlayManager.cs")));
        Assert.True(File.Exists(Path.Combine(Root, "src/ElPlus.WinForms/Overlay/TooltipForm.cs")));
        Assert.True(File.Exists(Path.Combine(Root, "src/ElPlus.WinForms/Overlay/DropdownForm.cs")));
        Assert.True(File.Exists(Path.Combine(Root, "src/ElPlus.WinForms/Overlay/PopoverForm.cs")));
        Assert.True(File.Exists(Path.Combine(Root, "src/ElPlus.WinForms/Overlay/MessageForm.cs")));
        Assert.True(File.Exists(Path.Combine(Root, "src/ElPlus.WinForms/Overlay/NotificationForm.cs")));
    }

    [Fact]
    public void WinFormsControls_ShouldHaveTestsAndDemoPages()
    {
        var required = new[]
        {
            "src/ElPlus.WinForms/Controls/ElButton.cs",
            "src/ElPlus.WinForms/Controls/ElTag.cs",
            "src/ElPlus.WinForms/Controls/ElInput.cs",
            "src/ElPlus.WinForms/Controls/ElTooltip.cs",
            "src/ElPlus.WinForms/Controls/ElLink.cs",
            "src/ElPlus.WinForms/Controls/ElCard.cs",
            "src/ElPlus.WinForms/Controls/ElAlert.cs",
            "src/ElPlus.WinForms/Controls/ElProgress.cs",
            "src/ElPlus.WinForms/Controls/ElSegmented.cs",
            "src/ElPlus.WinForms/Controls/ElSwitch.cs",
            "src/ElPlus.WinForms/Controls/ElCheckbox.cs",
            "src/ElPlus.WinForms/Controls/ElCheckboxGroup.cs",
            "src/ElPlus.WinForms/Controls/ElRadio.cs",
            "src/ElPlus.WinForms/Controls/ElRadioGroup.cs",
            "src/ElPlus.WinForms/Controls/ElSlider.cs",
            "src/ElPlus.WinForms/Controls/ElRate.cs",
            "src/ElPlus.WinForms/Controls/ElInputNumber.cs",
            "src/ElPlus.WinForms/Controls/ElInputTag.cs",
            "src/ElPlus.WinForms/Controls/ElSelect.cs",
            "src/ElPlus.WinForms/Controls/ElForm.cs",
            "src/ElPlus.WinForms/Controls/ElFormItem.cs",
            "src/ElPlus.WinForms/Controls/ElMessage.cs",
            "src/ElPlus.WinForms/Controls/ElNotification.cs",
            "src/ElPlus.WinForms/Controls/ElPopover.cs",
            "src/ElPlus.WinForms/Controls/ElPopconfirm.cs",
            "src/ElPlus.WinForms/Controls/ElDropdown.cs",
            "src/ElPlus.WinForms/Controls/ElCollapse.cs",
            "src/ElPlus.WinForms/Controls/ElTabs.cs",
            "src/ElPlus.WinForms/Controls/ElPagination.cs",
            "src/ElPlus.WinForms/Controls/ElTimeline.cs",
            "src/ElPlus.WinForms/Controls/ElSteps.cs",
            "src/ElPlus.WinForms/Controls/ElDescriptions.cs",
            "src/ElPlus.WinForms/Controls/ElTable.cs",
            "src/ElPlus.WinForms/Controls/ElTree.cs",
            "src/ElPlus.WinForms/Controls/ElDatePicker.cs",
            "src/ElPlus.WinForms/Controls/ElDateTimePicker.cs",
            "src/ElPlus.WinForms/Controls/ElTimePicker.cs",
            "src/ElPlus.WinForms/Controls/ElColorPicker.cs",
            "src/ElPlus.WinForms/Controls/ElCascader.cs",
            "src/ElPlus.WinForms/Controls/ElUpload.cs",
            "src/ElPlus.WinForms/Controls/ElTransfer.cs",
            "src/ElPlus.WinForms/Controls/ElMenu.cs",
            "src/ElPlus.WinForms/Controls/ElBreadcrumb.cs",
            "src/ElPlus.WinForms/Controls/ElStatistic.cs",
            "src/ElPlus.WinForms/Controls/ElCalendar.cs",
            "src/ElPlus.WinForms/Controls/ElTimeSelect.cs",
            "src/ElPlus.WinForms/Controls/ElAutoComplete.cs",
            "src/ElPlus.WinForms/Controls/ElButtonGroup.cs",
            "src/ElPlus.WinForms/Controls/ElAnchor.cs",
            "src/ElPlus.WinForms/Controls/ElBacktop.cs",
            "src/ElPlus.WinForms/Controls/ElCarousel.cs",
            "src/ElPlus.WinForms/Controls/ElSplitter.cs",
            "src/ElPlus.WinForms/Controls/ElMention.cs",
            "src/ElPlus.WinForms/Controls/ElTreeSelect.cs",
            "src/ElPlus.WinForms/Controls/ElRichText.cs",
            "src/ElPlus.WinForms/Controls/ElMarkdown.cs",
            "src/ElPlus.WinForms/Controls/ElAffix.cs",
            "src/ElPlus.WinForms/Controls/ElTour.cs",
            "src/ElPlus.WinForms/Controls/ElLoading.cs",
            "src/ElPlus.WinForms/Controls/ElMessageBox.cs",
            "src/ElPlus.WinForms/Controls/ElDrawer.cs",
            "src/ElPlus.WinForms/Models/ElExtraModels.cs",
            "src/ElPlus.WinForms/Models/ElPhase8Models.cs",
            "src/ElPlus.WinForms/Overlay/DrawerForm.cs",
            "src/ElPlus.WinForms/Native/ElDialog.cs",
            "src/ElPlus.WinForms.Demo/Pages/OverviewPage.cs",
            "src/ElPlus.WinForms.Demo/Pages/ControlsPage.cs",
            "src/ElPlus.WinForms.Demo/Pages/DisplayPage.cs",
            "src/ElPlus.WinForms.Demo/Pages/FormPage.cs",
            "src/ElPlus.WinForms.Demo/Pages/OverlayPage.cs",
            "src/ElPlus.WinForms.Demo/Pages/DataPage.cs",
            "src/ElPlus.WinForms.Demo/Pages/AdvancedPage.cs",
            "src/ElPlus.WinForms.Demo/Pages/NavigationPage.cs",
            "src/ElPlus.WinForms.Demo/Pages/Phase7Page.cs",
            "src/ElPlus.WinForms.Demo/Pages/Phase8Page.cs",
            "tests/ElPlus.WinForms.Tests/ControlTests.cs",
            "tests/ElPlus.WinForms.Tests/OverlayTests.cs",
            "tests/ElPlus.WinForms.Tests/Phase2ControlTests.cs",
            "tests/ElPlus.WinForms.Tests/Phase3ControlTests.cs",
            "tests/ElPlus.WinForms.Tests/Phase4ControlTests.cs",
            "tests/ElPlus.WinForms.Tests/Phase5ControlTests.cs",
            "tests/ElPlus.WinForms.Tests/Phase6ControlTests.cs",
            "tests/ElPlus.WinForms.Tests/Phase7ControlTests.cs",
            "tests/ElPlus.WinForms.Tests/Phase8ControlTests.cs",
        };
        foreach (var relative in required)
        {
            Assert.True(File.Exists(Path.Combine(Root, relative)), $"缺少 WinForms 交付文件 {relative}");
        }
    }

    private static string StripComments(string source)
    {
        var noBlock = Regex.Replace(source, @"/\*.*?\*/", string.Empty, RegexOptions.Singleline);
        return Regex.Replace(noBlock, @"//.*$", string.Empty, RegexOptions.Multiline);
    }

    private static string FindRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "ElPlus.sln")))
        {
            dir = dir.Parent;
        }

        return dir?.FullName ?? throw new InvalidOperationException("无法定位仓库根目录。");
    }
}
